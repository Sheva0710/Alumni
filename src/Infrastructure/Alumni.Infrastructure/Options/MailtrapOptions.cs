namespace Alumni.Infrastructure.Options
{
    /// <summary>
    /// Mailtrap HTTP API (Sandbox / Live Sending) yapılandırma seçenekleri.
    /// Değerler appsettings.json ve .env (Mailtrap__*) üzerinden okunur.
    /// </summary>
    public class MailtrapOptions
    {
        public const string SectionName = "Mailtrap";

        /// <summary>
        /// E-posta gönderiminin aktif olup olmadığını belirler.
        /// </summary>
        public bool Enabled { get; set; } = false;

        /// <summary>
        /// Mailtrap API temel adresi.
        /// Sandbox (Email Testing): https://sandbox.api.mailtrap.io
        /// Live Sending:            https://send.api.mailtrap.io
        /// </summary>
        public string BaseUrl { get; set; } = "https://sandbox.api.mailtrap.io";

        /// <summary>
        /// Mailtrap Email Testing Sandbox / Inbox ID (örn. 5066654).
        /// Sandbox endpoint'i: POST {BaseUrl}/api/send/{InboxId}
        /// </summary>
        public string InboxId { get; set; } = string.Empty;

        /// <summary>
        /// Mailtrap API Token (Authorization: Bearer &lt;ApiToken&gt;).
        /// Asla kaynak koda gömülmez; .env üzerinden sağlanır.
        /// </summary>
        public string ApiToken { get; set; } = string.Empty;

        /// <summary>
        /// Gönderen (From) e-posta adresi.
        /// </summary>
        public string FromEmail { get; set; } = "noreply@alumni.edu.tr";

        /// <summary>
        /// Gönderen (From) görünen adı.
        /// </summary>
        public string FromName { get; set; } = "Alumni Tracking System";

        /// <summary>
        /// Yapılandırmanın gönderim için yeterli olup olmadığını kontrol eder.
        /// </summary>
        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(ApiToken) &&
            !ApiToken.Contains("YOUR_", StringComparison.OrdinalIgnoreCase) &&
            !ApiToken.Contains("BURAYA_", StringComparison.OrdinalIgnoreCase) &&
            (!IsSandboxUrl || !string.IsNullOrWhiteSpace(InboxId));

        public bool IsSandboxUrl =>
            BaseUrl.Contains("sandbox.api.mailtrap.io", StringComparison.OrdinalIgnoreCase);

        public string BuildSendEndpoint()
        {
            var trimmedBase = BaseUrl.TrimEnd('/');
            return IsSandboxUrl
                ? $"{trimmedBase}/api/send/{InboxId.Trim()}"
                : $"{trimmedBase}/api/send";
        }
    }
}
