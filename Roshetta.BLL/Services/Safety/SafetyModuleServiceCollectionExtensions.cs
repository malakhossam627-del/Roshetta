using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Roshetta.BLL.Services.Safety
{
    public static class SafetyModuleServiceCollectionExtensions
    {
        /// <summary>
        /// Registers every Module 6 service. One line in Program.cs:
        /// <c>builder.Services.AddSafetyModule(builder.Configuration);</c>
        /// </summary>
        public static IServiceCollection AddSafetyModule(this IServiceCollection services, IConfiguration? configuration = null)
        {
            services.AddScoped<IInteractionService, InteractionService>();
            services.AddScoped<IAssistantService, AssistantService>();
            services.AddScoped<IKnowledgeBaseService, KnowledgeBaseService>();
            services.AddScoped<ISafetyFlagService, SafetyFlagService>();

            // Gemini answer service. Only the non-secret settings come from configuration; the key is read
            // from the environment (GEMINI_API_KEY or Gemini__ApiKey) or from user-secrets, never from a
            // file that git tracks. Without a key the service declines and the assistant uses its template.
            services.AddOptions<GeminiOptions>();
            if (configuration != null)
            {
                services.Configure<GeminiOptions>(configuration.GetSection(GeminiOptions.SectionName));
                services.PostConfigure<GeminiOptions>(options =>
                {
                    if (string.IsNullOrWhiteSpace(options.ApiKey))
                    {
                        options.ApiKey = configuration["GEMINI_API_KEY"]
                                         ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY");
                    }
                });
            }
            else
            {
                services.PostConfigure<GeminiOptions>(options =>
                {
                    if (string.IsNullOrWhiteSpace(options.ApiKey))
                    {
                        options.ApiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
                    }
                });
            }

            services.AddHttpClient<IAssistantAnswerService, GeminiAssistantAnswerService>()
                .ConfigureHttpClient((provider, http) =>
                {
                    var options = provider.GetRequiredService<IOptions<GeminiOptions>>().Value;
                    // A hard stop slightly above the model timeout, so a dead connection cannot hang a request.
                    http.Timeout = options.RequestTimeout + TimeSpan.FromSeconds(5);
                });

            return services;
        }
    }
}
