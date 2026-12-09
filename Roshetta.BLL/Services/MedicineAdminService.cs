using Microsoft.EntityFrameworkCore;
using Roshetta.BLL.ViewModels;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Catalog;
using Rosetta.DAL.Entites.Pharmacy;

namespace Roshetta.BLL.Services
{
    public class MedicineAdminService : IMedicineAdminService
    {
        private readonly RoshettaDbContext _context;

        public MedicineAdminService(RoshettaDbContext context)
        {
            _context = context;
        }

        // Normalizes text so line-ending differences do not count as edits
        private static string N(string? s) => (s ?? string.Empty).Replace("\r\n", "\n").Trim();

        public async Task<List<MedicineAdminListItemViewModel>> GetAllAsync(string? term)
        {
            var query = _context.Set<Medicine>().AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(term))
            {
                var t = term.Trim().ToLower();
                query = query.Where(m => m.NameEn.ToLower().Contains(t) || m.NameAr.Contains(t));
            }

            return await query
                .OrderBy(m => m.NameEn)
                .Select(m => new MedicineAdminListItemViewModel
                {
                    MedicineId = m.MedicineId,
                    NameEn = m.NameEn,
                    NameAr = m.NameAr,
                    PrescriptionType = m.PrescriptionType,
                    ContentStatus = m.ContentStatus,
                    ContentVersion = m.ContentVersion,
                    ProductsCount = m.Products.Count,
                    ActiveProductsCount = m.Products.Count(p => p.IsActive)
                })
                .ToListAsync();
        }

        public async Task<MedicineAdminDetailsViewModel?> GetByIdAsync(int id)
        {
            return await _context.Set<Medicine>()
                .AsNoTracking()
                .Where(m => m.MedicineId == id)
                .Select(m => new MedicineAdminDetailsViewModel
                {
                    MedicineId = m.MedicineId,
                    NameEn = m.NameEn,
                    NameAr = m.NameAr,
                    IntendedUse = m.IntendedUse,
                    SideEffects = m.SideEffects,
                    Warnings = m.Warnings,
                    PrescriptionType = m.PrescriptionType ?? "OTC",
                    ContentStatus = m.ContentStatus,
                    ContentVersion = m.ContentVersion,
                    ReviewedAt = m.ReviewedAt,
                    ProductsCount = m.Products.Count,
                    ActiveProductsCount = m.Products.Count(p => p.IsActive)
                })
                .FirstOrDefaultAsync();
        }

        public async Task<MedicineFormViewModel?> GetForEditAsync(int id)
        {
            var vm = await _context.Set<Medicine>()
                .AsNoTracking()
                .Where(m => m.MedicineId == id)
                .Select(m => new MedicineFormViewModel
                {
                    MedicineId = m.MedicineId,
                    NameEn = m.NameEn,
                    NameAr = m.NameAr,
                    IntendedUse = m.IntendedUse,
                    SideEffects = m.SideEffects,
                    Warnings = m.Warnings,
                    PrescriptionType = m.PrescriptionType ?? "OTC",
                    ContentStatus = m.ContentStatus,
                    ContentVersion = m.ContentVersion
                })
                .FirstOrDefaultAsync();

            if (vm == null) return null;

            var products = await _context.Set<Product>()
                .AsNoTracking()
                .Where(p => p.MedicineId == id)
                .Select(p => new { p.ProductId, p.ImageUrl })
                .ToListAsync();

            vm.ProductCount = products.Count;
            if (products.Count == 1)
            {
                vm.SingleProductId = products[0].ProductId;
                vm.ImageUrl = products[0].ImageUrl;
            }

            return vm;
        }

        public async Task<int> CreateAsync(MedicineFormViewModel vm)
        {
            var medicine = new Medicine
            {
                NameEn = vm.NameEn.Trim(),
                NameAr = vm.NameAr.Trim(),
                IntendedUse = vm.IntendedUse,
                SideEffects = vm.SideEffects,
                Warnings = vm.Warnings,
                PrescriptionType = vm.PrescriptionType,
                ContentStatus = "Draft",
                ContentVersion = vm.ContentVersion
            };

            _context.Set<Medicine>().Add(medicine);
            await _context.SaveChangesAsync();
            return medicine.MedicineId;
        }

        public async Task<(bool Success, string? Error)> CreateWithProductAsync(MedicineCreateViewModel vm)
        {
            static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

            var sku = Clean(vm.SKU);

            if (sku != null && await _context.Set<Product>().AnyAsync(p => p.SKU == sku))
                return (false, "This SKU is already used by another product.");

            var medicine = new Medicine
            {
                NameEn = vm.NameEn.Trim(),
                NameAr = vm.NameAr.Trim(),
                IntendedUse = vm.IntendedUse,
                SideEffects = vm.SideEffects,
                Warnings = vm.Warnings,
                PrescriptionType = vm.PrescriptionType,
                ContentStatus = "Draft",
                ContentVersion = vm.ContentVersion
            };

            if (sku != null)
            {
                var product = new Product
                {
                    BrandNameEn = Clean(vm.BrandNameEn),
                    BrandNameAr = Clean(vm.BrandNameAr),
                    Strength = Clean(vm.Strength),
                    DosageForm = Clean(vm.DosageForm),
                    PackSize = Clean(vm.PackSize),
                    SKU = sku,
                    IsActive = true,
                    ImageUrl = vm.ImageUrl
                };

                if (vm.Price.HasValue)
                {
                    // Same demo fallback as the pharmacy dashboard: the first active pharmacy
                    var pharmacyId = await _context.Set<PharmacyModel>()
                        .Where(p => p.IsActive)
                        .OrderBy(p => p.PharmacyId)
                        .Select(p => (int?)p.PharmacyId)
                        .FirstOrDefaultAsync();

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

                medicine.Products.Add(product);
            }

            _context.Set<Medicine>().Add(medicine);
            await _context.SaveChangesAsync();   // medicine + product + inventory saved together
            return (true, null);
        }

        public async Task<(bool Success, bool ResetToDraft)> UpdateAsync(MedicineFormViewModel vm)
        {
            var medicine = await _context.Set<Medicine>().FindAsync(vm.MedicineId);
            if (medicine == null) return (false, false);

            var contentChanged =
                N(medicine.NameEn) != N(vm.NameEn) ||
                N(medicine.NameAr) != N(vm.NameAr) ||
                N(medicine.IntendedUse) != N(vm.IntendedUse) ||
                N(medicine.SideEffects) != N(vm.SideEffects) ||
                N(medicine.Warnings) != N(vm.Warnings) ||
                N(medicine.PrescriptionType) != N(vm.PrescriptionType);

            var current = MedicineStatus.Text(medicine.ContentStatus);
            var reset = false;
            if (contentChanged && (current == "Approved" || current == "Rejected"))
            {
                medicine.ContentStatus = "Draft";   // reviewed content changed: it must be reviewed again
                reset = true;
            }

            medicine.NameEn = vm.NameEn.Trim();
            medicine.NameAr = vm.NameAr.Trim();
            medicine.IntendedUse = vm.IntendedUse;
            medicine.SideEffects = vm.SideEffects;
            medicine.Warnings = vm.Warnings;
            medicine.PrescriptionType = vm.PrescriptionType;
            medicine.ContentVersion = vm.ContentVersion;

            // Image of the medicine's only product (the controller sets SingleProductId from the DB)
            if (vm.SingleProductId.HasValue)
            {
                var product = await _context.Set<Product>()
                    .FirstOrDefaultAsync(p => p.ProductId == vm.SingleProductId.Value
                                           && p.MedicineId == vm.MedicineId);
                if (product != null) product.ImageUrl = vm.ImageUrl;
            }

            await _context.SaveChangesAsync();
            return (true, reset);
        }

        public async Task<(bool Success, string? Error)> SubmitForReviewAsync(int id)
        {
            var medicine = await _context.Set<Medicine>().FindAsync(id);
            if (medicine == null) return (false, "Medicine not found.");

            var status = MedicineStatus.Text(medicine.ContentStatus);
            if (status == "Pending") return (false, "This medicine is already waiting for review.");
            if (status == "Approved") return (false, "This medicine is already approved.");

            if (string.IsNullOrWhiteSpace(medicine.IntendedUse))
                return (false, "Add the intended use before submitting for review.");

            medicine.ContentStatus = "Pending";
            await _context.SaveChangesAsync();
            return (true, null);
        }

        // Medicine has no IsActive: this shows or hides all of its products in the catalogue
        public async Task<(bool Success, string? Error)> SetActiveAsync(int id, bool active)
        {
            if (!await _context.Set<Medicine>().AnyAsync(m => m.MedicineId == id))
                return (false, "Medicine not found.");

            var products = await _context.Set<Product>().Where(p => p.MedicineId == id).ToListAsync();
            if (products.Count == 0)
                return (false, "This medicine has no products to " + (active ? "activate." : "deactivate."));

            foreach (var p in products) p.IsActive = active;
            await _context.SaveChangesAsync();
            return (true, null);
        }

        public async Task<(bool Success, string? Error)> DeleteAsync(int id)
        {
            var info = await _context.Set<Medicine>()
                .Where(m => m.MedicineId == id)
                .Select(m => new
                {
                    HasRelated = m.Products.Any()
                              || m.MedicineIngredients.Any()
                              || m.PlanItems.Any()
                              || m.InteractionCheckItems.Any()
                })
                .FirstOrDefaultAsync();

            if (info == null)
                return (false, "Medicine not found.");

            if (info.HasRelated)
                return (false, "Cannot delete: this medicine is linked to products, ingredients, plans or interaction checks. Open its Details page and use Deactivate to hide it from the catalogue.");

            var medicine = await _context.Set<Medicine>().FindAsync(id);
            _context.Set<Medicine>().Remove(medicine!);
            await _context.SaveChangesAsync();
            return (true, null);
        }
    }
}