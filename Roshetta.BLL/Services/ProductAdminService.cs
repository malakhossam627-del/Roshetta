using Microsoft.EntityFrameworkCore;
using Roshetta.BLL.ViewModels;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Catalog;
using Rosetta.DAL.Entites.Pharmacy;

namespace Roshetta.BLL.Services
{
    public class ProductAdminService : IProductAdminService
    {
        private readonly RoshettaDbContext _context;

        public ProductAdminService(RoshettaDbContext context)
        {
            _context = context;
        }

        private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        // Same demo fallback as the pharmacy dashboard: the first active pharmacy
        private async Task<int?> GetDefaultPharmacyIdAsync()
        {
            return await _context.Set<PharmacyModel>()
                .Where(p => p.IsActive)
                .OrderBy(p => p.PharmacyId)
                .Select(p => (int?)p.PharmacyId)
                .FirstOrDefaultAsync();
        }

        public async Task<(bool Success, string? Error)> SetActiveAsync(int productId, bool active)
        {
            var product = await _context.Set<Product>().FindAsync(productId);
            if (product == null) return (false, "Product not found.");

            product.IsActive = active;
            await _context.SaveChangesAsync();
            return (true, null);
        }

        public async Task<ProductAdminListViewModel?> GetByMedicineAsync(int medicineId)
        {
            var medicine = await _context.Set<Medicine>().AsNoTracking()
                .Where(m => m.MedicineId == medicineId)
                .Select(m => new { m.MedicineId, m.NameEn })
                .FirstOrDefaultAsync();
            if (medicine == null) return null;

            var items = await _context.Set<Product>().AsNoTracking()
                .Where(p => p.MedicineId == medicineId)
                .OrderBy(p => p.BrandNameEn)
                .Select(p => new ProductAdminListItemViewModel
                {
                    ProductId = p.ProductId,
                    BrandNameEn = p.BrandNameEn,
                    BrandNameAr = p.BrandNameAr,
                    Strength = p.Strength,
                    DosageForm = p.DosageForm,
                    PackSize = p.PackSize,
                    SKU = p.SKU,
                    IsActive = p.IsActive,
                    ImageUrl = p.ImageUrl
                })
                .ToListAsync();

            return new ProductAdminListViewModel
            {
                MedicineId = medicine.MedicineId,
                MedicineName = medicine.NameEn,
                Items = items
            };
        }

        public async Task<ProductFormViewModel?> GetForCreateAsync(int medicineId)
        {
            var name = await _context.Set<Medicine>().AsNoTracking()
                .Where(m => m.MedicineId == medicineId)
                .Select(m => m.NameEn)
                .FirstOrDefaultAsync();
            if (name == null) return null;

            return new ProductFormViewModel { MedicineId = medicineId, MedicineName = name };
        }

        public async Task<ProductFormViewModel?> GetForEditAsync(int productId)
        {
            var vm = await _context.Set<Product>().AsNoTracking()
                .Where(p => p.ProductId == productId)
                .Select(p => new ProductFormViewModel
                {
                    ProductId = p.ProductId,
                    MedicineId = p.MedicineId,
                    MedicineName = p.Medicine.NameEn,
                    BrandNameEn = p.BrandNameEn,
                    BrandNameAr = p.BrandNameAr,
                    Strength = p.Strength,
                    DosageForm = p.DosageForm,
                    PackSize = p.PackSize,
                    SKU = p.SKU ?? string.Empty,
                    IsActive = p.IsActive,
                    ImageUrl = p.ImageUrl
                })
                .FirstOrDefaultAsync();

            if (vm == null) return null;

            var pharmacyId = await GetDefaultPharmacyIdAsync();
            if (pharmacyId.HasValue)
            {
                var inv = await _context.Set<Inventory>().AsNoTracking()
                    .Where(i => i.ProductId == productId && i.PharmacyId == pharmacyId.Value)
                    .Select(i => new { i.UnitPrice, i.StockQuantity })
                    .FirstOrDefaultAsync();

                if (inv != null)
                {
                    vm.Price = inv.UnitPrice;
                    vm.StockQuantity = inv.StockQuantity;
                }
            }

            return vm;
        }

        public async Task<(bool Success, string? Error)> CreateAsync(ProductFormViewModel vm)
        {
            var sku = vm.SKU.Trim();

            if (!await _context.Set<Medicine>().AnyAsync(m => m.MedicineId == vm.MedicineId))
                return (false, "Medicine not found.");

            if (await _context.Set<Product>().AnyAsync(p => p.SKU == sku))
                return (false, "This SKU is already used by another product.");

            var product = new Product
            {
                MedicineId = vm.MedicineId,
                BrandNameEn = Clean(vm.BrandNameEn),
                BrandNameAr = Clean(vm.BrandNameAr),
                Strength = Clean(vm.Strength),
                DosageForm = Clean(vm.DosageForm),
                PackSize = Clean(vm.PackSize),
                SKU = sku,
                IsActive = vm.IsActive,
                ImageUrl = vm.ImageUrl
            };

            if (vm.Price.HasValue)
            {
                var pharmacyId = await GetDefaultPharmacyIdAsync();
                if (pharmacyId == null)
                    return (false, "No active pharmacy found to hold the price and stock.");

                product.Inventories.Add(new Inventory
                {
                    PharmacyId = pharmacyId.Value,
                    UnitPrice = vm.Price.Value,
                    StockQuantity = vm.StockQuantity ?? 0,
                    UpdatedAt = DateTime.UtcNow
                });
            }

            _context.Set<Product>().Add(product);
            await _context.SaveChangesAsync();
            return (true, null);
        }

        public async Task<(bool Success, string? Error)> UpdateAsync(ProductFormViewModel vm)
        {
            var product = await _context.Set<Product>().FindAsync(vm.ProductId);
            if (product == null) return (false, "Product not found.");

            var sku = vm.SKU.Trim();
            if (await _context.Set<Product>().AnyAsync(p => p.SKU == sku && p.ProductId != vm.ProductId))
                return (false, "This SKU is already used by another product.");

            product.BrandNameEn = Clean(vm.BrandNameEn);
            product.BrandNameAr = Clean(vm.BrandNameAr);
            product.Strength = Clean(vm.Strength);
            product.DosageForm = Clean(vm.DosageForm);
            product.PackSize = Clean(vm.PackSize);
            product.SKU = sku;
            product.IsActive = vm.IsActive;
            product.ImageUrl = vm.ImageUrl;

            if (vm.Price.HasValue)
            {
                var pharmacyId = await GetDefaultPharmacyIdAsync();
                if (pharmacyId == null)
                    return (false, "No active pharmacy found to hold the price and stock.");

                var inv = await _context.Set<Inventory>()
                    .FirstOrDefaultAsync(i => i.ProductId == product.ProductId && i.PharmacyId == pharmacyId.Value);

                if (inv == null)
                {
                    _context.Set<Inventory>().Add(new Inventory
                    {
                        ProductId = product.ProductId,
                        PharmacyId = pharmacyId.Value,
                        UnitPrice = vm.Price.Value,
                        StockQuantity = vm.StockQuantity ?? 0,
                        UpdatedAt = DateTime.UtcNow
                    });
                }
                else
                {
                    inv.UnitPrice = vm.Price.Value;
                    if (vm.StockQuantity.HasValue) inv.StockQuantity = vm.StockQuantity.Value;
                    inv.UpdatedAt = DateTime.UtcNow;
                }
            }

            await _context.SaveChangesAsync();
            return (true, null);
        }

        public async Task<(bool Success, string? Error)> DeleteAsync(int productId)
        {
            var info = await _context.Set<Product>()
                .Where(p => p.ProductId == productId)
                .Select(p => new { Linked = p.Inventories.Any() || p.PlanItems.Any() })
                .FirstOrDefaultAsync();

            if (info == null) return (false, "Product not found.");

            if (info.Linked)
                return (false, "Cannot delete: this product has inventory or medication plan records. Uncheck 'Active' instead to hide it from the catalogue.");

            var product = await _context.Set<Product>().FindAsync(productId);
            _context.Set<Product>().Remove(product!);
            await _context.SaveChangesAsync();
            return (true, null);
        }
    }
}
