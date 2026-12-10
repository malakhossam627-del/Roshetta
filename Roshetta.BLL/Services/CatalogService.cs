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
                .Where(p => p.IsActive)
                .Select(p => new CatalogItemViewModel
                {
                    ProductId = p.ProductId,
                    MedicineId = p.MedicineId,
                    NameEn = p.Medicine.NameEn,
                    NameAr = p.Medicine.NameAr,
                    BrandNameEn = p.BrandNameEn,
                    BrandNameAr = p.BrandNameAr,
                    IntendedUse = p.Medicine.IntendedUse,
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
                .Where(p => p.IsActive && p.ProductId == productId)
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
            var all = await GetAllAsync();
            return Filter(all, term);
        }

        /// <summary>
        /// Narrows a catalogue list to the medicines matching every word of the search, in English or
        /// in Arabic and whichever way the name is spelled. A blank search returns the list unchanged,
        /// so the catalogue keeps showing its medicines without one.
        /// </summary>
        public static List<CatalogItemViewModel> Filter(IEnumerable<CatalogItemViewModel> items, string? term)
        {
            var tokens = MedicineSearch.Tokenize(term);
            if (tokens.Length == 0) return items.ToList();

            return items.Where(i => MedicineSearch.Matches(i.SearchText, tokens)).ToList();
        }
    }
}
