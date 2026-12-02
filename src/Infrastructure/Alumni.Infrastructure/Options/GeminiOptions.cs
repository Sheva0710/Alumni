namespace Alumni.Infrastructure.Options
{
    /// <summary>
    /// Google Gemini REST API (https://ai.google.dev/api) yapılandırma seçenekleri.
    /// Değerler appsettings.json ve .env (Gemini__*) üzerinden okunur.
    /// </summary>
    public class GeminiOptions
    {
        public const string SectionName = "Gemini";

        public bool Enabled { get; set; } = false;

        public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com";

        public string Model { get; set; } = "gemini-3.5-flash-lite";

        /// <summary>
        /// Google AI Studio API Anahtarı (x-goog-api-key başlığında gönderilir).
        /// Asla kaynak koda gömülmez; .env üzerinden sağlanır.
        /// </summary>
        public string ApiKey { get; set; } = string.Empty;

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(ApiKey) &&
            !ApiKey.Contains("YOUR_", StringComparison.OrdinalIgnoreCase) &&
            !ApiKey.Contains("BURAYA_", StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(Model);

        public string BuildGenerateContentEndpoint()
        {
            var trimmedBase = BaseUrl.TrimEnd('/');
            var cleanModel = Model.Trim();
            return $"{trimmedBase}/v1beta/models/{cleanModel}:generateContent";
        }
    }
}
