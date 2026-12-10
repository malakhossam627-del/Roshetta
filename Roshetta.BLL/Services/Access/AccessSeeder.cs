using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Roshetta.BLL.DTOs.Access;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Core;
using Rosetta.DAL.Entites.Pharmacy;

namespace Roshetta.BLL.Services.Access
{
    /// <summary>
    /// Demo accounts and the three roles. Runs on every start and only creates what is missing, so it is safe
    /// with EnsureCreated and the in-memory database: a fresh run gets the roles plus one Admin, one Pharmacist
    /// and a Customer that can sign in.
    /// </summary>
    public static class AccessSeeder
    {
        /// <summary>Password for every seeded demo account. Change it before anything real is stored.</summary>
        public const string DemoPassword = "Roshetta#2026";

        public const string AdminEmail = "admin@roshetta.local";
        public const string PharmacistEmail = "pharmacist@roshetta.local";
        public const string CustomerEmail = "customer@roshetta.local";

        public static async Task SeedAsync(RoshettaDbContext db, CancellationToken ct = default)
        {
            foreach (var name in AccessRoles.All)
            {
                var exists = await db.AppRoles.AnyAsync(r => r.Name == name, ct);
                if (!exists) db.AppRoles.Add(new AppRole { Name = name });
            }
            await db.SaveChangesAsync(ct);

            var admin = await EnsureUserAsync(db, "Roshetta Admin", AdminEmail, ct);
            await EnsureRoleAsync(db, admin, AccessRoles.Admin, ct);

            var pharmacist = await EnsureUserAsync(db, "Roshetta Pharmacist", PharmacistEmail, ct);
            await EnsureRoleAsync(db, pharmacist, AccessRoles.Pharmacist, ct);
            await EnsurePharmacyStaffAsync(db, pharmacist.UserId, ct);

            // One-time repair for databases created before the shared demo customer rename. Keep linked data intact.
            var legacyDemoCustomer = await db.AppUsers.FirstOrDefaultAsync(u => u.Email == "david.samir@roshetta.eg", ct);
            var currentDemoCustomerExists = await db.AppUsers.AnyAsync(u => u.Email == CustomerEmail, ct);
            if (legacyDemoCustomer != null && !currentDemoCustomerExists)
            {
                legacyDemoCustomer.FullName = "Demo Customer";
                legacyDemoCustomer.Email = CustomerEmail;
                await db.SaveChangesAsync(ct);
            }

            // The demo customer seeded by DemoDataSeeder owns the demo cart, orders, plans and safety data.
            // It was created without a password, so give it one (and the Customer role) to make the demo signable.
            var demoCustomer = await db.AppUsers
                .OrderBy(u => u.Email == CustomerEmail ? 0 : 1)
                .ThenBy(u => u.UserId)
                .FirstOrDefaultAsync(u => u.Email != AdminEmail && u.Email != PharmacistEmail, ct);

            if (demoCustomer != null)
            {
                if (string.IsNullOrEmpty(demoCustomer.PasswordHash))
                    demoCustomer.PasswordHash = new PasswordHasher<AppUser>().HashPassword(demoCustomer, DemoPassword);

                await EnsureRoleAsync(db, demoCustomer, AccessRoles.Customer, ct);
            }

            await db.SaveChangesAsync(ct);
        }

        private static async Task<AppUser> EnsureUserAsync(RoshettaDbContext db, string fullName, string email, CancellationToken ct)
        {
            var user = await db.AppUsers.FirstOrDefaultAsync(u => u.Email == email, ct);
            if (user != null)
            {
                if (!user.IsActive) user.IsActive = true;
                return user;
            }

            user = new AppUser
            {
                FullName = fullName,
                Email = email,
                IsActive = true,
                PreferredLanguage = "en",
                TimeZone = "Egypt Standard Time",
                CreatedAt = DateTime.UtcNow
            };
            user.PasswordHash = new PasswordHasher<AppUser>().HashPassword(user, DemoPassword);
            db.AppUsers.Add(user);
            await db.SaveChangesAsync(ct);
            return user;
        }

        private static async Task EnsureRoleAsync(RoshettaDbContext db, AppUser user, string roleName, CancellationToken ct)
        {
            var hasRole = await db.UserRoles
                .AnyAsync(ur => ur.UserId == user.UserId && ur.Role.Name == roleName, ct);
            if (hasRole) return;

            var role = await db.AppRoles.FirstAsync(r => r.Name == roleName, ct);
            db.UserRoles.Add(new UserRole { UserId = user.UserId, RoleId = role.RoleId });
            await db.SaveChangesAsync(ct);
        }

        /// <summary>Lets the seeded pharmacist open the pharmacy screens, which scope by PharmacyStaff.</summary>
        private static async Task EnsurePharmacyStaffAsync(RoshettaDbContext db, int userId, CancellationToken ct)
        {
            var pharmacyId = await db.Pharmacies
                .Where(p => p.IsActive)
                .OrderBy(p => p.PharmacyId)
                .Select(p => (int?)p.PharmacyId)
                .FirstOrDefaultAsync(ct);
            if (pharmacyId == null) return;

            var linked = await db.PharmacyStaff
                .AnyAsync(s => s.UserId == userId && s.PharmacyId == pharmacyId.Value, ct);
            if (linked) return;

            db.PharmacyStaff.Add(new PharmacyStaff
            {
                UserId = userId,
                PharmacyId = pharmacyId.Value,
                StaffRole = AccessRoles.Pharmacist,
                IsActive = true
            });
            await db.SaveChangesAsync(ct);
        }
    }
}
