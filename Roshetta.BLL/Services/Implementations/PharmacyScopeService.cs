using Microsoft.EntityFrameworkCore;
using Rosetta.DAL.Data.Contexts;
using Roshetta.BLL.Services.Interfaces;

namespace Roshetta.BLL.Services.Implementations
{
    public class PharmacyScopeService : IPharmacyScopeService
    {
        private readonly RoshettaDbContext _context;
        public PharmacyScopeService(RoshettaDbContext context) => _context = context;

        public async Task<int?> GetPharmacyIdAsync(int userId)
        {
            // 1) The pharmacy this user is active staff at
            var staffPharmacy = await _context.PharmacyStaff
                .Where(s => s.UserId == userId && s.IsActive && s.Pharmacy.IsActive)
                .Select(s => (int?)s.PharmacyId)
                .FirstOrDefaultAsync();
            if (staffPharmacy.HasValue) return staffPharmacy;

            // 2) Demo fallback until Identity/roles (Malak's module) are merged:
            //    use the first active pharmacy so the dashboard works with seeded data.
            return await _context.Pharmacies
                .Where(p => p.IsActive)
                .OrderBy(p => p.PharmacyId)
                .Select(p => (int?)p.PharmacyId)
                .FirstOrDefaultAsync();
        }
    }
}
