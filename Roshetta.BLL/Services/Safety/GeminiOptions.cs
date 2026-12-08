namespace Roshetta.BLL.Services.Safety
{
    /// <summary>
    /// Configuration for the Gemini-backed answer service. Bound from the "Gemini" configuration section,
    /// so only non-secret values belong in appsettings.json.
    /// The API key comes from the environment (GEMINI_API_KEY or Gemini__ApiKey) or from user-secrets,
    /// and is never stored in a file that git tracks.
    /// </summary>
    public sealed class GeminiOptions
    {
        public const string SectionName = "Gemini";

        /// <summary>Turn the model off without a code change; the assistant then uses the template composer.</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>Base endpoint; the model name and ":generateContent" are appended.</summary>
        public string Endpoint { get; set; } = "https://generativelanguage.googleapis.com/v1beta/models";

        /// <summary>
        /// Gemini model id. Configurable so another model can be switched in from configuration;
        /// gemini-3.5-flash gives longer answers than the default flash-lite at a slower speed.
        /// </summary>
        public string Model { get; set; } = "gemini-3.5-flash-lite";

        /// <summary>Seconds to wait for the model before falling back to the template answer.</summary>
        public int TimeoutSeconds { get; set; } = 20;

        public int MaxOutputTokens { get; set; } = 2048;

        public double Temperature { get; set; } = 0.2;

        /// <summary>Optional thinking budget; left unset unless a model needs it set explicitly.</summary>
        public int? ThinkingBudget { get; set; }

        /// <summary>Secret. Supplied by the environment or user-secrets, never by appsettings.json.</summary>
        public string? ApiKey { get; set; }

        public bool HasApiKey => !string.IsNullOrWhiteSpace(ApiKey);

        public TimeSpan RequestTimeout => TimeSpan.FromSeconds(Math.Clamp(TimeoutSeconds, 5, 60));
    }
}
