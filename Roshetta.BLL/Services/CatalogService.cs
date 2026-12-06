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
                    Strength = p.Strength,
                    DosageForm = p.DosageForm,
                    PackSize = p.PackSize,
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

        public async Task<List<CatalogItemViewModel>> SearchAsync(string term)
        {
            if (string.IsNullOrWhiteSpace(term))
                return await GetAllAsync();

            term = term.Trim();

            return await BaseQuery()
                .Where(x => x.NameEn.Contains(term)
                         || x.NameAr.Contains(term)
                         || (x.BrandNameEn != null && x.BrandNameEn.Contains(term)))
                .ToListAsync();
        }
    }
}