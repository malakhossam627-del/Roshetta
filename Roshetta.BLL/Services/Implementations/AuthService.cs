using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Roshetta.BLL.DTOs;
using Roshetta.BLL.Services.Interfaces;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Core;

namespace Roshetta.BLL.Services.Implementations
{
    public class AuthService : IAuthService
    {
        private readonly RoshettaDbContext _db;
        private readonly PasswordHasher<AppUser> _hasher = new();

        public AuthService(RoshettaDbContext db)
        {
            _db = db;
        }

        public async Task<AuthResult> RegisterAsync(RegisterDto dto)
        {
            var email = dto.Email.Trim().ToLowerInvariant();

            var exists = await _db.Set<AppUser>()
                .AnyAsync(u => u.Email.ToLower() == email);
            if (exists)
                return AuthResult.Fail("An account with this email already exists");

            var user = new AppUser
            {
                FullName = dto.FullName.Trim(),
                Email = email,
                Phone = dto.Phone?.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            user.PasswordHash = _hasher.HashPassword(user, dto.Password);
            // Every new account starts as a Customer
            const string defaultRole = "Customer";
            var role = await _db.Set<AppRole>().FirstOrDefaultAsync(r => r.Name == defaultRole);
            if (role == null)
            {
                role = new AppRole { Name = defaultRole };
                _db.Set<AppRole>().Add(role);
            }
            user.UserRoles.Add(new UserRole { Role = role });

            _db.Set<AppUser>().Add(user);
            await _db.SaveChangesAsync();

            return AuthResult.Ok(await ToDtoAsync(user));
        }

        public async Task<AuthResult> LoginAsync(LoginDto dto)
        {
            var email = dto.Email.Trim().ToLowerInvariant();
            const string invalid = "Invalid email or password";

            var user = await _db.Set<AppUser>()
                .FirstOrDefaultAsync(u => u.Email.ToLower() == email);

            if (user == null || !user.IsActive || string.IsNullOrEmpty(user.PasswordHash))
                return AuthResult.Fail(invalid);

            var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password);
            if (result == PasswordVerificationResult.Failed)
                return AuthResult.Fail(invalid);

            return AuthResult.Ok(await ToDtoAsync(user));
        }

        public async Task<AuthResult> ChangePasswordAsync(int userId, ChangePasswordDto dto)
        {
            var user = await _db.Set<AppUser>().FirstOrDefaultAsync(u => u.UserId == userId);
            if (user == null) return AuthResult.Fail("Account not found.");

            if (string.IsNullOrEmpty(user.PasswordHash))
                return AuthResult.Fail("This account has no password set yet.");

            var check = _hasher.VerifyHashedPassword(user, user.PasswordHash, dto.CurrentPassword);
            if (check == PasswordVerificationResult.Failed)
                return AuthResult.Fail("Your current password is not correct.");

            user.PasswordHash = _hasher.HashPassword(user, dto.NewPassword);
            await _db.SaveChangesAsync();
            return AuthResult.Ok(await ToDtoAsync(user));
        }

        private async Task<AuthUserDto> ToDtoAsync(AppUser user)
        {
            var roles = await _db.Set<UserRole>()
                .Where(ur => ur.UserId == user.UserId)
                .Select(ur => ur.Role.Name)
                .ToListAsync();

            return new AuthUserDto
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Email = user.Email,
                Roles = roles
            };
        }
    }
}