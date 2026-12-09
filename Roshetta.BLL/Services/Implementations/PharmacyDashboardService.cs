using Microsoft.EntityFrameworkCore;
using Rosetta.DAL.Data.Contexts;
using Roshetta.BLL.DTOs;
using Roshetta.BLL.Services.Interfaces;

namespace Roshetta.BLL.Services.Implementations
{
    public class PharmacyDashboardService : IPharmacyDashboardService
    {
        public const int LowStockThreshold = 20;
        private static readonly string[] ClosedStatuses = { "Delivered", "Cancelled", "Rejected" };
        private static readonly string[] DeadStatuses = { "Cancelled", "Rejected" };

        private readonly RoshettaDbContext _context;
        private readonly IPharmacyScopeService _scope;

        public PharmacyDashboardService(RoshettaDbContext context, IPharmacyScopeService scope)
        {
            _context = context;
            _scope = scope;
        }

        public async Task<PharmacyDashboardDto?> GetDashboardAsync(int userId)
        {
            var pharmacyId = await _scope.GetPharmacyIdAsync(userId);
            if (pharmacyId == null) return null;

            var pharmacy = await _context.Pharmacies.AsNoTracking().FirstAsync(p => p.PharmacyId == pharmacyId);
            var today = DateTime.UtcNow.Date;

            var orders = _context.CustomerOrders.AsNoTracking().Where(o => o.PharmacyId == pharmacyId);
            var stock = _context.Inventories.AsNoTracking()
                .Where(i => i.PharmacyId == pharmacyId && i.Product.IsActive);

            var dto = new PharmacyDashboardDto
            {
                PharmacyName = pharmacy.Name,
                OrdersToday = await orders.CountAsync(o => o.CreatedAt >= today),
                PendingRxReviews = await orders.CountAsync(o => o.Status == "Pharmacist Review"),
                ActiveOrders = await orders.CountAsync(o => !ClosedStatuses.Contains(o.Status)),
                LowStockCount = await stock.CountAsync(i => i.StockQuantity > 0 && i.StockQuantity <= LowStockThreshold),
                OutOfStockCount = await stock.CountAsync(i => i.StockQuantity <= 0),
                PendingMedicineReviews = await _context.Medicines.CountAsync(m =>
                    m.ContentStatus == null || m.ContentStatus == "" || m.ContentStatus == "Pending"),
                OpenSafetyFlags = await _context.SafetyFlags.CountAsync(f => f.Status == "Open"),
                RevenueToday = (await orders
                    .Where(o => o.CreatedAt >= today && !DeadStatuses.Contains(o.Status))
                    .SumAsync(o => (decimal?)o.TotalAmount)) ?? 0m
            };

            var recent = await orders
                .Include(o => o.CustomerUser)
                .Include(o => o.OrderItems)
                .OrderByDescending(o => o.CreatedAt)
                .Take(5)
                .ToListAsync();
            dto.RecentOrders = recent.Select(o => new PharmacistOrderSummaryDto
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

            var low = await stock
                .Include(i => i.Product).ThenInclude(p => p.Medicine)
                .Where(i => i.StockQuantity <= LowStockThreshold)
                .OrderBy(i => i.StockQuantity)
                .Take(6)
                .ToListAsync();
            dto.LowStockItems = low.Select(InventoryService.ToDto).ToList();

            return dto;
        }
    }
}
