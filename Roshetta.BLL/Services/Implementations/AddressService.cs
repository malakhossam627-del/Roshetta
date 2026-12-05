using Microsoft.EntityFrameworkCore;
using Roshetta.BLL.DTOs;
using Roshetta.BLL.Services.Interfaces;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Core;

namespace Roshetta.BLL.Services.Implementations
{
    public class AddressService : IAddressService
    {
        private readonly RoshettaDbContext _db;

        public AddressService(RoshettaDbContext db) { _db = db; }

        public async Task<List<AddressDto>> GetAllAsync(int userId)
        {
            return await _db.Set<Address>()
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.IsDefault)
                .ThenByDescending(a => a.AddressId)
                .Select(a => new AddressDto
                {
                    AddressId = a.AddressId,
                    Governorate = a.Governorate,
                    City = a.City,
                    Street = a.Street,
                    Building = a.Building,
                    IsDefault = a.IsDefault
                })
                .ToListAsync();
        }

        public async Task<AddressFormDto?> GetFormAsync(int userId, int addressId)
        {
            var a = await _db.Set<Address>()
                .FirstOrDefaultAsync(x => x.AddressId == addressId && x.UserId == userId);
            if (a == null) return null;

            return new AddressFormDto
            {
                Governorate = a.Governorate,
                City = a.City,
                Street = a.Street,
                Building = a.Building,
                IsDefault = a.IsDefault
            };
        }

        public async Task CreateAsync(int userId, AddressFormDto dto)
        {
            // First address is always the default one
            var hasAny = await _db.Set<Address>().AnyAsync(a => a.UserId == userId);
            var makeDefault = dto.IsDefault || !hasAny;

            if (makeDefault) await ClearDefaultAsync(userId);

            _db.Set<Address>().Add(new Address
            {
                UserId = userId,
                Governorate = dto.Governorate?.Trim(),
                City = dto.City?.Trim(),
                Street = dto.Street?.Trim(),
                Building = dto.Building?.Trim(),
                IsDefault = makeDefault
            });
            await _db.SaveChangesAsync();
        }

        public async Task<bool> UpdateAsync(int userId, int addressId, AddressFormDto dto)
        {
            var a = await _db.Set<Address>()
                .FirstOrDefaultAsync(x => x.AddressId == addressId && x.UserId == userId);
            if (a == null) return false;

            if (dto.IsDefault && !a.IsDefault)
            {
                await ClearDefaultAsync(userId);
                a.IsDefault = true;
            }

            a.Governorate = dto.Governorate?.Trim();
            a.City = dto.City?.Trim();
            a.Street = dto.Street?.Trim();
            a.Building = dto.Building?.Trim();

            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteAsync(int userId, int addressId)
        {
            var a = await _db.Set<Address>()
                .FirstOrDefaultAsync(x => x.AddressId == addressId && x.UserId == userId);
            if (a == null) return false;

            var wasDefault = a.IsDefault;
            _db.Set<Address>().Remove(a);
            await _db.SaveChangesAsync();

            // If the default one was deleted, promote the newest remaining address
            if (wasDefault)
            {
                var next = await _db.Set<Address>()
                    .Where(x => x.UserId == userId)
                    .OrderByDescending(x => x.AddressId)
                    .FirstOrDefaultAsync();
                if (next != null)
                {
                    next.IsDefault = true;
                    await _db.SaveChangesAsync();
                }
            }
            return true;
        }

        private async Task ClearDefaultAsync(int userId)
        {
            var defaults = await _db.Set<Address>()
                .Where(a => a.UserId == userId && a.IsDefault)
                .ToListAsync();
            foreach (var d in defaults) d.IsDefault = false;
        }
    }
}