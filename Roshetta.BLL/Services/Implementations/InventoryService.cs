using Microsoft.EntityFrameworkCore;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Core;
using Rosetta.DAL.Entites.Pharmacy;
using Roshetta.BLL.DTOs;
using Roshetta.BLL.Services.Interfaces;

namespace Roshetta.BLL.Services.Implementations
{
    public class InventoryService : IInventoryService
    {
        private readonly RoshettaDbContext _context;
        private readonly IPharmacyScopeService _scope;

        public InventoryService(RoshettaDbContext context, IPharmacyScopeService scope)
        {
            _context = context;
            _scope = scope;
        }

        internal static InventoryItemDto ToDto(Inventory i) => new()
        {
            InventoryId = i.InventoryId,
            ProductId = i.ProductId,
            ProductName = i.Product.BrandNameEn ?? i.Product.Medicine.NameEn,
            ProductNameAr = i.Product.BrandNameAr ?? i.Product.Medicine.NameAr,
            Strength = i.Product.Strength,
            DosageForm = i.Product.DosageForm,
            PackSize = i.Product.PackSize,
            SKU = i.Product.SKU,
            PrescriptionType = i.Product.Medicine.PrescriptionType,
            StockQuantity = i.StockQuantity,
            UnitPrice = i.UnitPrice,
            UpdatedAt = i.UpdatedAt
        };

        public async Task<InventoryListDto> GetInventoryAsync(int userId, string? search, string? filter)
        {
            var result = new InventoryListDto { Search = search, Filter = filter ?? "All" };
            var pharmacyId = await _scope.GetPharmacyIdAsync(userId);
            if (pharmacyId == null) return result;

            var all = await _context.Inventories.AsNoTracking()
                .Include(i => i.Product).ThenInclude(p => p.Medicine)
                .Where(i => i.PharmacyId == pharmacyId && i.Product.IsActive)
                .ToListAsync();

            result.TotalCount = all.Count;
            result.LowCount = all.Count(i => i.StockQuantity > 0 && i.StockQuantity <= PharmacyDashboardService.LowStockThreshold);
            result.OutCount = all.Count(i => i.StockQuantity <= 0);

            IEnumerable<InventoryItemDto> items = all.Select(ToDto);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                items = items.Where(i =>
                    i.ProductName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (i.ProductNameAr?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (i.SKU?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            items = result.Filter switch
            {
                "Low" => items.Where(i => i.StockLevel == "Low"),
                "Out" => items.Where(i => i.StockLevel == "Out"),
                "Rx" => items.Where(i => i.IsRx),
                _ => items
            };

            result.Items = items.OrderBy(i => i.ProductName).ToList();
            return result;
        }

        // The restock queue: everything at or below the threshold, out-of-stock first.
        public async Task<InventoryListDto> GetLowStockAsync(int userId)
        {
            var result = new InventoryListDto { Filter = "Low" };
            var pharmacyId = await _scope.GetPharmacyIdAsync(userId);
            if (pharmacyId == null) return result;

            var all = await _context.Inventories.AsNoTracking()
                .Include(i => i.Product).ThenInclude(p => p.Medicine)
                .Where(i => i.PharmacyId == pharmacyId && i.Product.IsActive)
                .ToListAsync();

            result.TotalCount = all.Count;
            result.LowCount = all.Count(i => i.StockQuantity > 0 && i.StockQuantity <= PharmacyDashboardService.LowStockThreshold);
            result.OutCount = all.Count(i => i.StockQuantity <= 0);
            result.Items = all
                .Where(i => i.StockQuantity <= PharmacyDashboardService.LowStockThreshold)
                .Select(ToDto)
                .OrderBy(i => i.StockQuantity)
                .ThenBy(i => i.ProductName)
                .ToList();
            return result;
        }

        public async Task<InventoryItemDto?> GetItemAsync(int userId, int inventoryId)
        {
            var pharmacyId = await _scope.GetPharmacyIdAsync(userId);
            if (pharmacyId == null) return null;

            var inv = await _context.Inventories.AsNoTracking()
                .Include(i => i.Product).ThenInclude(p => p.Medicine)
                .FirstOrDefaultAsync(i => i.InventoryId == inventoryId && i.PharmacyId == pharmacyId);
            return inv == null ? null : ToDto(inv);
        }

        public async Task<(bool Success, string Message)> UpdateStockAsync(int userId, UpdateStockDto dto)
        {
            var pharmacyId = await _scope.GetPharmacyIdAsync(userId);
            var inv = await _context.Inventories
                .Include(i => i.Product).ThenInclude(p => p.Medicine)
                .FirstOrDefaultAsync(i => i.InventoryId == dto.InventoryId && i.PharmacyId == pharmacyId);
            if (inv == null) return (false, "Inventory item not found.");
            if (dto.StockQuantity < 0) return (false, "Stock cannot be negative.");

            var old = inv.StockQuantity;
            inv.StockQuantity = dto.StockQuantity;
            inv.UpdatedAt = DateTime.UtcNow;

            _context.AuditLogs.Add(new AuditLog
            {
                ActorUserId = userId,
                Action = $"StockUpdated:{old}->{dto.StockQuantity}",
                EntityType = nameof(Inventory),
                EntityId = inv.InventoryId
            });
            await _context.SaveChangesAsync();
            return (true, $"Stock for {ToDto(inv).ProductName} updated from {old} to {dto.StockQuantity}.");
        }

        public async Task<(bool Success, string Message)> UpdatePriceAsync(int userId, UpdatePriceDto dto)
        {
            var pharmacyId = await _scope.GetPharmacyIdAsync(userId);
            var inv = await _context.Inventories
                .Include(i => i.Product).ThenInclude(p => p.Medicine)
                .FirstOrDefaultAsync(i => i.InventoryId == dto.InventoryId && i.PharmacyId == pharmacyId);
            if (inv == null) return (false, "Inventory item not found.");
            if (dto.UnitPrice <= 0) return (false, "Price must be greater than zero.");

            var old = inv.UnitPrice;
            inv.UnitPrice = Math.Round(dto.UnitPrice, 2);
            inv.UpdatedAt = DateTime.UtcNow;

            _context.AuditLogs.Add(new AuditLog
            {
                ActorUserId = userId,
                Action = $"PriceUpdated:{old:0.00}->{inv.UnitPrice:0.00}",
                EntityType = nameof(Inventory),
                EntityId = inv.InventoryId
            });
            await _context.SaveChangesAsync();
            // Existing orders keep their price snapshot (UnitPriceSnapshot), so history is not affected.
            return (true, $"Price for {ToDto(inv).ProductName} updated from {old:0.00} to {inv.UnitPrice:0.00} EGP.");
        }
    }
}
