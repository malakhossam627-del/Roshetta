using Microsoft.EntityFrameworkCore;
using Roshetta.BLL.ViewModels;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Catalog;

namespace Roshetta.BLL.Services
{
    public class MedicineAdminService : IMedicineAdminService
    {
        private readonly RoshettaDbContext _context;

        public MedicineAdminService(RoshettaDbContext context)
        {
            _context = context;
        }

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
                    ProductsCount = m.Products.Count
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
                    ContentStatus = m.ContentStatus ?? "Draft",
                    ContentVersion = m.ContentVersion,
                    ReviewedAt = m.ReviewedAt,
                    ProductsCount = m.Products.Count
                })
                .FirstOrDefaultAsync();
        }

        public async Task<MedicineFormViewModel?> GetForEditAsync(int id)
        {
            return await _context.Set<Medicine>()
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
                    ContentStatus = m.ContentStatus ?? "Draft",
                    ContentVersion = m.ContentVersion
                })
                .FirstOrDefaultAsync();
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
                ContentStatus = vm.ContentStatus,
                ContentVersion = vm.ContentVersion
            };

            _context.Set<Medicine>().Add(medicine);
            await _context.SaveChangesAsync();
            return medicine.MedicineId;
        }

        public async Task<bool> UpdateAsync(MedicineFormViewModel vm)
        {
            var medicine = await _context.Set<Medicine>().FindAsync(vm.MedicineId);
            if (medicine == null) return false;

            medicine.NameEn = vm.NameEn.Trim();
            medicine.NameAr = vm.NameAr.Trim();
            medicine.IntendedUse = vm.IntendedUse;
            medicine.SideEffects = vm.SideEffects;
            medicine.Warnings = vm.Warnings;
            medicine.PrescriptionType = vm.PrescriptionType;
            medicine.ContentStatus = vm.ContentStatus;
            medicine.ContentVersion = vm.ContentVersion;

            await _context.SaveChangesAsync();
            return true;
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
                return (false, "Cannot delete: this medicine is linked to products, ingredients, plans or interaction checks.");

            var medicine = await _context.Set<Medicine>().FindAsync(id);
            _context.Set<Medicine>().Remove(medicine!);
            await _context.SaveChangesAsync();
            return (true, null);
        }
    }
}