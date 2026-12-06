using Microsoft.Extensions.DependencyInjection;
using Roshetta.BLL.Services.Medication;

namespace Roshetta.BLL.DependencyInjection
{
    public static class MedicationModule
    {
        // Registers every service of the Medication Plans & Reminders module.
        public static IServiceCollection AddMedicationModule(this IServiceCollection services)
        {
            services.AddScoped<IMedicationPlanService, MedicationPlanService>();
            services.AddScoped<IMedicationScheduleService, MedicationScheduleService>();
            services.AddScoped<IDoseEventService, DoseEventService>();
            services.AddScoped<IRefillAlertService, RefillAlertService>();
            services.AddScoped<INotificationService, NotificationService>();
            return services;
        }
    }
}
