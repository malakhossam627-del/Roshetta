using Microsoft.EntityFrameworkCore;
using Rosetta.DAL.Data;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Data.Seed;
using Microsoft.AspNetCore.Authentication.Cookies;
using Roshetta.BLL.Services;
using Microsoft.AspNetCore.Authorization;
using Roshetta.BLL.Services.Implementations;
using Roshetta.BLL.Services.Interfaces;
using Roshetta.BLL.Services.DataSeeder;
using Roshetta.PL.Services;
using Roshetta.BLL.Services.Safety;
using Roshetta.BLL.Services.Access;
using Roshetta.BLL.DependencyInjection;

namespace Roshetta.PL
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews();
            builder.Services.AddHttpContextAccessor();

            // Configure DbContext with smart fallback for macOS / development
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
            builder.Services.AddDbContext<RoshettaDbContext>(options =>
            {
                var forceSqlServer = builder.Configuration.GetValue<bool>("ForceSqlServer", false) ||
                                     Environment.GetEnvironmentVariable("FORCE_SQL_SERVER") == "true";

                if (forceSqlServer && !string.IsNullOrEmpty(connectionString))
                {
                    options.UseSqlServer(connectionString);
                }
                else
                {
                    // InMemory database ensures smooth execution on macOS and for live demos without local SQL Server
                    options.UseInMemoryDatabase("RoshettaDB");
                }
            });

            // Medicine Catalogue (Mahmoud)
            builder.Services.AddScoped<ICatalogService, CatalogService>();
            builder.Services.AddScoped<IMedicineAdminService, MedicineAdminService>();
            builder.Services.AddScoped<IProductAdminService, ProductAdminService>();
            builder.Services.AddScoped<IProductImageStorage, ProductImageStorage>();

            // Authentication & User Management (Malak)
            builder.Services.AddScoped<IAuthService, AuthService>();
            builder.Services.AddScoped<IProfileService, ProfileService>();
            builder.Services.AddScoped<IAddressService, AddressService>();
            builder.Services.AddScoped<IConsentService, ConsentService>();

            // Application Business Services (Task 3: Fady Maged - Cart, Checkout, Orders)
            builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
            builder.Services.AddScoped<ICartService, CartService>();
            builder.Services.AddScoped<IOrderService, OrderService>();

            builder.Services
          .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
         .AddCookie(options =>
          {
              options.LoginPath = "/Account/Login";
              options.LogoutPath = "/Account/Logout";
              options.AccessDeniedPath = "/Account/AccessDenied";
              options.ExpireTimeSpan = TimeSpan.FromDays(14);
              options.SlidingExpiration = true;
              // Module 1: a deactivated account stops working on its next request, not when the cookie expires.
              options.Events = new ActiveUserCookieEvents();
          });

            // Every page requires a signed-in user unless it is marked [AllowAnonymous]
            // (landing page, login, register, error). Anonymous visitors go to /Account/Login.
            builder.Services.AddAuthorization(options =>
            {
                options.FallbackPolicy = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .Build();
            });


            // Application Business Services (Task 4: Nourhan Gamal - Pharmacy Dashboard & Inventory)
            builder.Services.AddScoped<IPharmacyScopeService, PharmacyScopeService>();
            builder.Services.AddScoped<IPharmacyDashboardService, PharmacyDashboardService>();
            builder.Services.AddScoped<IInventoryService, InventoryService>();
            builder.Services.AddScoped<IPharmacistOrderService, PharmacistOrderService>();
            builder.Services.AddScoped<IMedicineReviewService, MedicineReviewService>();

            // Medication Plans & Reminders (Yahya)
            builder.Services.AddMedicationModule();

            // Module 6: AI Assistant & Medication Safety
            builder.Services.AddSafetyModule(builder.Configuration);

            // Module 1: Roles, Access & Audit Log
            builder.Services.AddAccessModule();

            var app = builder.Build();

            // Initialize Database Schema & Seed Demonstration Data
            try
            {
                using var scope = app.Services.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<RoshettaDbContext>();
                dbContext.Database.EnsureCreated();
                // EnsureCreated never alters an existing database, so repair the columns it is missing
                // before the seeders and the pages run. No-op on the in-memory provider.
                SchemaGuard.EnsureColumnsAsync(dbContext, app.Logger).GetAwaiter().GetResult();
                DemoDataSeeder.SeedAsync(dbContext).GetAwaiter().GetResult();
                AccessSeeder.SeedAsync(dbContext).GetAwaiter().GetResult();
                SafetyModuleSeeder.SeedAsync(dbContext).GetAwaiter().GetResult();
                PharmacyModuleSeeder.SeedAsync(dbContext).GetAwaiter().GetResult();
                CatalogSeeder.Seed(dbContext); // runs only if no medicines were seeded above
                ProductImageLinker.Link(dbContext, app.Environment.WebRootPath);
                MedicationDemoSeeder.SeedAsync(dbContext).GetAwaiter().GetResult(); // demo plans + dose history
            }
            catch (Exception ex)
            {
                app.Logger.LogWarning(ex, "Database auto-seeding error: {Message}", ex.Message);
            }

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets().AllowAnonymous(); // CSS/JS/images must load on the login page too
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}


