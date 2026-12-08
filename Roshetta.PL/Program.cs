using Microsoft.EntityFrameworkCore;
using Rosetta.DAL.Data.Contexts;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Roshetta.BLL.Services.Implementations;
using Roshetta.BLL.Services.Interfaces;
using Roshetta.BLL.Services.DataSeeder;
using Roshetta.PL.Services;
using Roshetta.BLL.Services.Safety;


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

            // Application Business Services (Task 3: Fady Maged - Cart, Checkout, Orders)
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
              options.AccessDeniedPath = "/Account/Login";
              options.ExpireTimeSpan = TimeSpan.FromDays(14);
              options.SlidingExpiration = true;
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
            // Module 6: AI Assistant & Medication Safety
            builder.Services.AddSafetyModule();


            var app = builder.Build();

            // Initialize Database Schema & Seed Demonstration Data
            try
            {
                using var scope = app.Services.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<RoshettaDbContext>();
                dbContext.Database.EnsureCreated();
                DemoDataSeeder.SeedAsync(dbContext).GetAwaiter().GetResult();
                SafetyModuleSeeder.SeedAsync(dbContext).GetAwaiter().GetResult();
                PharmacyModuleSeeder.SeedAsync(dbContext).GetAwaiter().GetResult();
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
