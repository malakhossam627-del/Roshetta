using Microsoft.Extensions.DependencyInjection;

namespace Roshetta.BLL.Services.Access
{
    public static class AccessModuleServiceCollectionExtensions
    {
        /// <summary>Registers the Roles, Access &amp; Audit Log services. One line in Program.cs.</summary>
        public static IServiceCollection AddAccessModule(this IServiceCollection services)
        {
            services.AddScoped<IUserAdminService, UserAdminService>();
            services.AddScoped<IAuditLogService, AuditLogService>();
            return services;
        }
    }
}
