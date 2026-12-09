using Microsoft.EntityFrameworkCore;
using Roshetta.BLL.ViewModels;
using Rosetta.DAL.Data.Contexts;

namespace Roshetta.BLL.Services
{
    public class CatalogService : ICatalogService
    {
        private readonly RoshettaDbContext _context;

        public CatalogService(RoshettaDbContext context)
        {
            _context = context;
        }

        private IQueryable<CatalogItemViewModel> BaseQuery()
        {
            return _context.Set<Rosetta.DAL.Entites.Catalog.Product>()
                .AsNoTracking()
                .Where(p => p.IsActive && p.Medicine.ContentStatus == "Approved")
                .Select(p => new CatalogItemViewModel
                {
                    ProductId = p.ProductId,
                    MedicineId = p.MedicineId,
                    NameEn = p.Medicine.NameEn,
                    NameAr = p.Medicine.NameAr,
                    BrandNameEn = p.BrandNameEn,
                    Strength = p.Strength,
                    DosageForm = p.DosageForm,
                    PackSize = p.PackSize,
                    ImageUrl = p.ImageUrl,
                    PrescriptionType = p.Medicine.PrescriptionType,
                    MinPrice = p.Inventories.Any()
                        ? p.Inventories.Min(i => i.UnitPrice)
                        : (decimal?)null,
                    InStock = p.Inventories.Any(i => i.StockQuantity > 0)
                });
        }

        public async Task<List<CatalogItemViewModel>> GetAllAsync()
        {
            return await BaseQuery().ToListAsync();
        }

        public async Task<CatalogItemViewModel?> GetByIdAsync(int productId)
        {
            return await BaseQuery()
                .FirstOrDefaultAsync(x => x.ProductId == productId);
        }

        public async Task<CatalogDetailsViewModel?> GetDetailsAsync(int productId)
        {
            return await _context.Set<Rosetta.DAL.Entites.Catalog.Product>()
                .AsNoTracking()
                .Where(p => p.IsActive && p.Medicine.ContentStatus == "Approved" && p.ProductId == productId)
                .Select(p => new CatalogDetailsViewModel
                {
                    ProductId = p.ProductId,
                    MedicineId = p.MedicineId,
                    NameEn = p.Medicine.NameEn,
                    NameAr = p.Medicine.NameAr,
                    BrandNameEn = p.BrandNameEn,
                    BrandNameAr = p.BrandNameAr,
                    Strength = p.Strength,
                    DosageForm = p.DosageForm,
                    PackSize = p.PackSize,
                    SKU = p.SKU,
                    ImageUrl = p.ImageUrl,
                    IntendedUse = p.Medicine.IntendedUse,
                    SideEffects = p.Medicine.SideEffects,
                    Warnings = p.Medicine.Warnings,
                    PrescriptionType = p.Medicine.PrescriptionType,
                    MinPrice = p.Inventories.Any()
                        ? p.Inventories.Min(i => i.UnitPrice)
                        : (decimal?)null,
                    InStock = p.Inventories.Any(i => i.StockQuantity > 0)
                })
                .FirstOrDefaultAsync();
        }

        public async Task<List<CatalogItemViewModel>> SearchAsync(string term)
        {
            if (string.IsNullOrWhiteSpace(term))
                return await GetAllAsync();

            var t = term.Trim().ToLower();

            return await BaseQuery()
                .Where(x => x.NameEn.ToLower().Contains(t)
                         || x.NameAr.Contains(t)
                         || (x.BrandNameEn != null && x.BrandNameEn.ToLower().Contains(t)))
                .ToListAsync();
        }
    }
}

