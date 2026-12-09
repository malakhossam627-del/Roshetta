using Microsoft.EntityFrameworkCore;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Core;
using Rosetta.DAL.Entites.Order;
using Roshetta.BLL.DTOs;
using Roshetta.BLL.Services.Interfaces;

namespace Roshetta.BLL.Services.Implementations
{
    public class PharmacistOrderService : IPharmacistOrderService
    {
        // Status names must match what the customer-side OrderService/tracker uses.
        private static readonly Dictionary<string, string[]> Transitions = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Placed"] = new[] { "Confirmed", "Cancelled" },
            ["Confirmed"] = new[] { "Packed", "Cancelled" },
            ["Packed"] = new[] { "Out for delivery", "Cancelled" },
            ["Out for delivery"] = new[] { "Delivered" }
        };
        private static readonly string[] ClosedStatuses = { "Delivered", "Cancelled", "Rejected" };

        private readonly RoshettaDbContext _context;
        private readonly IPharmacyScopeService _scope;

        public PharmacistOrderService(RoshettaDbContext context, IPharmacyScopeService scope)
        {
            _context = context;
            _scope = scope;
        }

        public async Task<List<PharmacistOrderSummaryDto>> GetOrdersAsync(int userId, string? filter, string? search)
        {
            var pharmacyId = await _scope.GetPharmacyIdAsync(userId);
            if (pharmacyId == null) return new();

            var query = _context.CustomerOrders.AsNoTracking()
                .Include(o => o.CustomerUser)
                .Include(o => o.OrderItems)
                .Where(o => o.PharmacyId == pharmacyId);

            query = (filter ?? "All") switch
            {
                "Review" => query.Where(o => o.Status == "Pharmacist Review"),
                "Active" => query.Where(o => !ClosedStatuses.Contains(o.Status)),
                "Completed" => query.Where(o => o.Status == "Delivered"),
                "Closed" => query.Where(o => o.Status == "Cancelled" || o.Status == "Rejected"),
                _ => query
            };

            var orders = await query.OrderByDescending(o => o.CreatedAt).ToListAsync();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                orders = orders.Where(o =>
                    o.OrderNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    o.CustomerUser.FullName.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            return orders.Select(o => new PharmacistOrderSummaryDto
            {
                OrderId = o.OrderId,
                OrderNumber = o.OrderNumber,
                CustomerName = o.CustomerUser.FullName,
                Status = o.Status,
                RxReviewStatus = o.RxReviewStatus,
                TotalAmount = o.TotalAmount,
                ItemCount = o.OrderItems.Sum(i => i.Quantity),
                CreatedAt = o.CreatedAt
            }).ToList();
        }

        public async Task<PharmacistOrderDetailsDto?> GetDetailsAsync(int userId, int orderId)
        {
            var pharmacyId = await _scope.GetPharmacyIdAsync(userId);
            if (pharmacyId == null) return null;

            var order = await _context.CustomerOrders.AsNoTracking()
                .Include(o => o.CustomerUser)
                .Include(o => o.Payments)
                .Include(o => o.OrderItems).ThenInclude(i => i.Inventory).ThenInclude(inv => inv.Product).ThenInclude(p => p.Medicine)
                .Include(o => o.StatusHistory).ThenInclude(h => h.ChangedByUser)
                .FirstOrDefaultAsync(o => o.OrderId == orderId && o.PharmacyId == pharmacyId);
            if (order == null) return null;

            var payment = order.Payments.OrderByDescending(p => p.PaymentId).FirstOrDefault();

            return new PharmacistOrderDetailsDto
            {
                OrderId = order.OrderId,
                OrderNumber = order.OrderNumber,
                // The delivery the customer actually placed wins over the account name.
                CustomerName = order.DeliveryName ?? order.CustomerUser.FullName,
                CustomerPhone = order.DeliveryPhone ?? order.CustomerUser.Phone,
                Status = order.Status,
                RxReviewStatus = order.RxReviewStatus,
                TotalAmount = order.TotalAmount,
                PaymentMethod = payment?.Method,
                PaymentStatus = payment?.Status,
                CreatedAt = order.CreatedAt,
                Items = order.OrderItems.Select(i => new PharmacistOrderItemDto
                {
                    ProductName = i.ProductNameSnapshot ?? i.Inventory.Product.BrandNameEn ?? i.Inventory.Product.Medicine.NameEn,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPriceSnapshot,
                    LineTotal = i.LineTotal,
                    IsRx = string.Equals(i.Inventory.Product.Medicine.PrescriptionType, "Rx", StringComparison.OrdinalIgnoreCase)
                }).ToList(),
                History = order.StatusHistory.OrderBy(h => h.ChangedAt).Select(h => new OrderHistoryEntryDto
                {
                    Status = h.Status,
                    Notes = h.Notes,
                    ChangedBy = h.ChangedByUser?.FullName ?? "System",
                    ChangedAt = h.ChangedAt
                }).ToList(),
                AllowedNextStatuses = Transitions.TryGetValue(order.Status, out var next) ? next.ToList() : new()
            };
        }

        public async Task<(bool Success, string Message)> ApproveAsync(int userId, int orderId)
        {
            var order = await LoadOrderForUpdateAsync(userId, orderId);
            if (order == null) return (false, "Order not found.");
            if (order.Status != "Pharmacist Review")
                return (false, "Only orders waiting for pharmacist review can be approved.");

            order.Status = "Confirmed";
            order.RxReviewStatus = "Approved";
            order.ReviewedByUserId = userId;
            foreach (var rx in order.RxUploads) rx.ReviewStatus = "Approved";

            AddHistory(order, userId, "Confirmed", "Prescription verified and approved by pharmacist.");
            AddAudit(userId, "OrderApproved", order.OrderId);
            await _context.SaveChangesAsync();
            return (true, $"Order {order.OrderNumber} approved and confirmed.");
        }

        public async Task<(bool Success, string Message)> RejectAsync(int userId, int orderId, string reason)
        {
            var order = await LoadOrderForUpdateAsync(userId, orderId);
            if (order == null) return (false, "Order not found.");
            if (order.Status != "Pharmacist Review")
                return (false, "Only orders waiting for pharmacist review can be rejected.");
            if (string.IsNullOrWhiteSpace(reason))
                return (false, "A rejection reason is required.");

            order.Status = "Rejected";
            order.RxReviewStatus = "Rejected";
            order.ReviewedByUserId = userId;
            foreach (var rx in order.RxUploads) rx.ReviewStatus = "Rejected";

            Restock(order);
            AddHistory(order, userId, "Rejected", reason.Trim());
            AddAudit(userId, "OrderRejected", order.OrderId);
            await _context.SaveChangesAsync();
            return (true, $"Order {order.OrderNumber} rejected. Stock was returned to inventory.");
        }

        public async Task<(bool Success, string Message)> UpdateStatusAsync(int userId, int orderId, string newStatus, string? notes)
        {
            var order = await LoadOrderForUpdateAsync(userId, orderId);
            if (order == null) return (false, "Order not found.");

            if (!Transitions.TryGetValue(order.Status, out var allowed) ||
                !allowed.Contains(newStatus, StringComparer.OrdinalIgnoreCase))
            {
                return (false, $"An order that is \"{order.Status}\" cannot move to \"{newStatus}\".");
            }

            // Use the canonical spelling from the transition table
            var canonical = allowed.First(s => string.Equals(s, newStatus, StringComparison.OrdinalIgnoreCase));
            order.Status = canonical;

            if (canonical == "Cancelled") Restock(order);

            if (canonical == "Delivered")
            {
                // Cash on delivery is collected at hand-over
                var cod = order.Payments.FirstOrDefault(p => p.Status == "Pending");
                if (cod != null)
                {
                    cod.Status = "Completed";
                    cod.PaidAt = DateTime.UtcNow;
                }
            }

            AddHistory(order, userId, canonical, string.IsNullOrWhiteSpace(notes) ? null : notes.Trim());
            AddAudit(userId, $"OrderStatus:{canonical}", order.OrderId);
            await _context.SaveChangesAsync();
            return (true, $"Order {order.OrderNumber} is now \"{canonical}\".");
        }

        // ---------- helpers ----------
        private async Task<CustomerOrder?> LoadOrderForUpdateAsync(int userId, int orderId)
        {
            var pharmacyId = await _scope.GetPharmacyIdAsync(userId);
            if (pharmacyId == null) return null;
            return await _context.CustomerOrders
                .Include(o => o.OrderItems).ThenInclude(i => i.Inventory)
                .Include(o => o.Payments)
                .Include(o => o.RxUploads)
                .FirstOrDefaultAsync(o => o.OrderId == orderId && o.PharmacyId == pharmacyId);
        }

        // Stock is deducted when the order is placed, so a rejected/cancelled order returns it.
        private static void Restock(CustomerOrder order)
        {
            foreach (var item in order.OrderItems)
            {
                item.Inventory.StockQuantity += item.Quantity;
                item.Inventory.UpdatedAt = DateTime.UtcNow;
            }
        }

        private void AddHistory(CustomerOrder order, int userId, string status, string? notes)
        {
            _context.OrderStatusHistories.Add(new OrderStatusHistory
            {
                OrderId = order.OrderId,
                ChangedByUserId = userId,
                Status = status,
                Notes = notes,
                ChangedAt = DateTime.UtcNow
            });
        }

        private void AddAudit(int userId, string action, int orderId)
        {
            _context.AuditLogs.Add(new AuditLog
            {
                ActorUserId = userId,
                Action = action,
                EntityType = nameof(CustomerOrder),
                EntityId = orderId
            });
        }
    }
}
