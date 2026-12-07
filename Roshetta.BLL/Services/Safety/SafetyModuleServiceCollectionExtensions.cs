using Microsoft.Extensions.DependencyInjection;

namespace Roshetta.BLL.Services.Safety
{
    public static class SafetyModuleServiceCollectionExtensions
    {
        /// <summary>Registers every Module 6 service. One line in Program.cs.</summary>
        public static IServiceCollection AddSafetyModule(this IServiceCollection services)
        {
            services.AddScoped<IInteractionService, InteractionService>();
            services.AddScoped<IAssistantService, AssistantService>();
            services.AddScoped<IKnowledgeBaseService, KnowledgeBaseService>();
            services.AddScoped<ISafetyFlagService, SafetyFlagService>();
            return services;
        }
    }
}
