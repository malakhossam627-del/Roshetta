using Microsoft.EntityFrameworkCore;
using Roshetta.BLL.DTOs.Access;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Core;

namespace Roshetta.BLL.Services.Access
{
    public class UserAdminService : IUserAdminService
    {
        private readonly RoshettaDbContext _db;

        public UserAdminService(RoshettaDbContext db)
        {
            _db = db;
        }

        public async Task<UserAdminIndexDto> GetIndexAsync(string? search, string? role, CancellationToken ct = default)
        {
            var roleFilter = AccessRoles.IsKnown(role) ? role! : "All";
            var term = search?.Trim().ToLowerInvariant();

            var users = await _db.Set<AppUser>().AsNoTracking()
                .OrderBy(u => u.FullName)
                .Select(u => new UserAdminRowDto
                {
                    UserId = u.UserId,
                    FullName = u.FullName,
                    Email = u.Email,
                    IsActive = u.IsActive,
                    CreatedAt = u.CreatedAt,
                    Roles = u.UserRoles.Select(ur => ur.Role.Name).ToList()
                })
                .ToListAsync(ct);

            var dto = new UserAdminIndexDto
            {
                Search = search,
                Role = roleFilter,
                TotalUsers = users.Count,
                ActiveUsers = users.Count(u => u.IsActive),
                Admins = users.Count(u => u.IsAdmin),
                Pharmacists = users.Count(u => u.IsPharmacist),
                Customers = users.Count(u => u.Roles.Contains(AccessRoles.Customer))
            };

            IEnumerable<UserAdminRowDto> filtered = users;
            if (!string.IsNullOrEmpty(term))
            {
                filtered = filtered.Where(u =>
                    u.FullName.ToLowerInvariant().Contains(term) ||
                    u.Email.ToLowerInvariant().Contains(term));
            }

            if (roleFilter != "All")
            {
                filtered = filtered.Where(u => u.Roles.Contains(roleFilter, StringComparer.OrdinalIgnoreCase));
            }

            dto.Users = filtered.ToList();
            return dto;
        }

        public async Task<AccessResult> ChangeRoleAsync(int userId, string role, int actorUserId, CancellationToken ct = default)
        {
            if (!AccessRoles.IsKnown(role))
                return AccessResult.Fail("Pick one of the three roles: Customer, Pharmacist or Admin.");

            var user = await _db.Set<AppUser>()
                .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.UserId == userId, ct);
            if (user == null) return AccessResult.Fail("That account no longer exists.");

            var target = AccessRoles.All.First(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase));

            if (user.UserRoles.Count == 1 &&
                string.Equals(user.UserRoles.First().Role.Name, target, StringComparison.OrdinalIgnoreCase))
            {
                return AccessResult.Ok($"{user.FullName} already has the {target} role.");
            }

            if (userId == actorUserId && target != AccessRoles.Admin)
                return AccessResult.Fail("You cannot remove your own admin role. Ask another admin to do it.");

            if (user.UserRoles.Any(ur => ur.Role.Name == AccessRoles.Admin) && target != AccessRoles.Admin)
            {
                var otherAdmins = await _db.Set<UserRole>()
                    .CountAsync(ur => ur.Role.Name == AccessRoles.Admin && ur.UserId != userId && ur.User.IsActive, ct);
                if (otherAdmins == 0)
                    return AccessResult.Fail("This is the last active admin. Give someone else the Admin role first.");
            }

            _db.Set<UserRole>().RemoveRange(user.UserRoles);
            user.UserRoles.Clear();

            var roleRow = await _db.Set<AppRole>().FirstOrDefaultAsync(r => r.Name == target, ct);
            if (roleRow == null)
            {
                roleRow = new AppRole { Name = target };
                _db.Set<AppRole>().Add(roleRow);
            }

            user.UserRoles.Add(new UserRole { UserId = user.UserId, Role = roleRow });

            _db.AuditLogs.Add(new AuditLog
            {
                ActorUserId = actorUserId,
                Action = "User.RoleChange",
                EntityType = "AppUser",
                EntityId = user.UserId,
                OccurredAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync(ct);
            return AccessResult.Ok($"{user.FullName} is now {target}. They must sign in again for the new role to apply.");
        }

        public async Task<AccessResult> DeactivateAsync(int userId, int actorUserId, CancellationToken ct = default)
        {
            var user = await _db.Set<AppUser>()
                .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.UserId == userId, ct);
            if (user == null) return AccessResult.Fail("That account no longer exists.");
            if (!user.IsActive) return AccessResult.Ok($"{user.FullName} is already deactivated.");
            if (userId == actorUserId) return AccessResult.Fail("You cannot deactivate your own account.");

            if (user.UserRoles.Any(ur => ur.Role.Name == AccessRoles.Admin))
            {
                var otherAdmins = await _db.Set<UserRole>()
                    .CountAsync(ur => ur.Role.Name == AccessRoles.Admin && ur.UserId != userId && ur.User.IsActive, ct);
                if (otherAdmins == 0)
                    return AccessResult.Fail("This is the last active admin. Give someone else the Admin role first.");
            }

            user.IsActive = false;
            _db.AuditLogs.Add(new AuditLog
            {
                ActorUserId = actorUserId,
                Action = "User.Deactivate",
                EntityType = "AppUser",
                EntityId = user.UserId,
                OccurredAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync(ct);
            return AccessResult.Ok($"{user.FullName} is deactivated and can no longer sign in.");
        }
    }
}
