namespace Alumni.Application.DTOs.Email
{
    /// <summary>
    /// Dış e-posta servisi (IEmailService) üzerinden gönderilecek ileti modeli.
    /// </summary>
    public class EmailMessage
    {
        public string ToEmail { get; set; } = string.Empty;
        public string? ToName { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string TextBody { get; set; } = string.Empty;
        public string? HtmlBody { get; set; }
        public string? Category { get; set; }
    }

    /// <summary>
    /// E-posta gönderim girişiminin standart sonuç modeli (fail-safe).
    /// </summary>
    public class EmailSendResult
    {
        public bool Success { get; set; }
        public bool Skipped { get; set; }
        public int? StatusCode { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? ProviderResponse { get; set; }

        public static EmailSendResult Ok(int statusCode, string message, string? providerResponse = null) => new()
        {
            Success = true,
            StatusCode = statusCode,
            Message = message,
            ProviderResponse = providerResponse
        };

        public static EmailSendResult Skip(string reason) => new()
        {
            Success = false,
            Skipped = true,
            Message = reason
        };

        public static EmailSendResult Fail(string reason, int? statusCode = null, string? providerResponse = null) => new()
        {
            Success = false,
            StatusCode = statusCode,
            Message = reason,
            ProviderResponse = providerResponse
        };
    }

    /// <summary>
    /// POST /api/email/test uç noktası için test e-postası istek modeli.
    /// </summary>
    public class SendTestEmailRequest
    {
        public string ToEmail { get; set; } = "test@alumni.edu.tr";
        public string? ToName { get; set; } = "Test Mezun";
        public string Subject { get; set; } = "Alumni Tracking System — Mailtrap API Testi";
        public string Message { get; set; } = "Bu ileti Mailtrap Sandbox HTTP API entegrasyonunu doğrulamak için gönderilmiştir.";
    }
}
