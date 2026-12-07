using Roshetta.BLL.DTOs;
using Roshetta.BLL.Services.Interfaces;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Core;

namespace Roshetta.BLL.Services.Implementations
{
    public class ProfileService : IProfileService
    {
        private readonly RoshettaDbContext _db;

        public ProfileService(RoshettaDbContext db) { _db = db; }

        public async Task<ProfileDto?> GetAsync(int userId)
        {
            var u = await _db.Set<AppUser>().FindAsync(userId);
            if (u == null) return null;

            return new ProfileDto
            {
                Id = u.UserId,
                FullName = u.FullName,
                Email = u.Email,
                Phone = u.Phone,
                CreatedAt = u.CreatedAt,
                IsActive = u.IsActive,
            };
        }

        public async Task<bool> UpdateAsync(int userId, EditProfileDto dto)
        {
            var u = await _db.Set<AppUser>().FindAsync(userId);
            if (u == null) return false;

            u.FullName = dto.FullName.Trim();
            u.Phone = dto.Phone?.Trim();
            await _db.SaveChangesAsync();
            return true;
        }
    }
}