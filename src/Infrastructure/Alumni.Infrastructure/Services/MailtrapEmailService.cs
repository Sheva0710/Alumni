using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Alumni.Application.DTOs.Email;
using Alumni.Application.Interfaces;
using Alumni.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Alumni.Infrastructure.Services
{
    /// <summary>
    /// Mailtrap HTTP API v2 (https://api-docs.mailtrap.io/) adaptörü.
    /// Fail-safe tasarım: Mailtrap erişilemez veya yapılandırılmamış olsa dahi
    /// uygulamanın ana iş akışını (kayıt, başvuru vb.) kesintiye uğratmaz.
    /// </summary>
    public class MailtrapEmailService : IEmailService
    {
        private static readonly SemaphoreSlim LogFileLock = new(1, 1);
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private readonly HttpClient _httpClient;
        private readonly MailtrapOptions _options;
        private readonly ILogger<MailtrapEmailService> _logger;

        public MailtrapEmailService(
            HttpClient httpClient,
            IOptions<MailtrapOptions> options,
            ILogger<MailtrapEmailService> logger)
        {
            _httpClient = httpClient;
            _options = options.Value;
            _logger = logger;
        }

        public async Task<EmailSendResult> SendEmailAsync(
            EmailMessage message,
            CancellationToken cancellationToken = default)
        {
            if (message == null || string.IsNullOrWhiteSpace(message.ToEmail))
            {
                return EmailSendResult.Fail("Geçerli bir alıcı e-posta adresi belirtilmelidir.");
            }

            if (!_options.Enabled)
            {
                _logger.LogInformation(
                    "Mailtrap devre dışı (Mailtrap:Enabled=false). E-posta atlandı -> Alıcı: {ToEmail} | Konu: {Subject}",
                    message.ToEmail, message.Subject);
                return EmailSendResult.Skip("Mailtrap gönderimi devre dışı (Mailtrap:Enabled=false).");
            }

            if (!_options.IsConfigured)
            {
                const string reason = "Mailtrap yapılandırması eksik (Mailtrap:ApiToken veya Mailtrap:InboxId tanımlı değil).";
                _logger.LogWarning("{Reason} Alıcı: {ToEmail}", reason, message.ToEmail);
                await AppendErrorLogAsync("MAILTRAP_CONFIG", reason, $"To={message.ToEmail}; Subject={message.Subject}");
                return EmailSendResult.Skip(reason);
            }

            var endpoint = _options.BuildSendEndpoint();

            var payload = new MailtrapSendPayload
            {
                From = new MailtrapAddress
                {
                    Email = _options.FromEmail,
                    Name = _options.FromName
                },
                To =
                [
                    new MailtrapAddress
                    {
                        Email = message.ToEmail.Trim(),
                        Name = string.IsNullOrWhiteSpace(message.ToName) ? null : message.ToName.Trim()
                    }
                ],
                Subject = string.IsNullOrWhiteSpace(message.Subject) ? "Alumni Tracking System Bildirimi" : message.Subject.Trim(),
                Text = string.IsNullOrWhiteSpace(message.TextBody) ? "Alumni Tracking System bildirimi." : message.TextBody,
                Html = string.IsNullOrWhiteSpace(message.HtmlBody) ? null : message.HtmlBody,
                Category = string.IsNullOrWhiteSpace(message.Category) ? "AlumniNotifications" : message.Category
            };

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiToken.Trim());
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var json = JsonSerializer.Serialize(payload, JsonOptions);
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");

                using var response = await _httpClient.SendAsync(request, cancellationToken);
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation(
                        "Mailtrap API e-posta gönderimi başarılı ({StatusCode}) -> Alıcı: {ToEmail} | Konu: {Subject}",
                        (int)response.StatusCode, message.ToEmail, message.Subject);
                    return EmailSendResult.Ok(
                        (int)response.StatusCode,
                        "E-posta Mailtrap üzerinden başarıyla gönderildi.",
                        responseBody);
                }

                var failReason = $"Mailtrap API başarısız yanıt döndürdü (HTTP {(int)response.StatusCode}).";
                _logger.LogWarning("{Reason} Yanıt: {Body}", failReason, responseBody);
                await AppendErrorLogAsync(
                    "MAILTRAP_API_ERROR",
                    failReason,
                    $"Endpoint={endpoint} | To={message.ToEmail} | Response={responseBody}",
                    (int)response.StatusCode);

                return EmailSendResult.Fail(failReason, (int)response.StatusCode, responseBody);
            }
            catch (Exception ex)
            {
                var errorReason = $"Mailtrap API çağrısı sırasında beklenmeyen hata oluştu: {ex.Message}";
                _logger.LogError(ex, "Mailtrap API hatası -> Alıcı: {ToEmail}", message.ToEmail);
                await AppendErrorLogAsync(
                    "MAILTRAP_EXCEPTION",
                    errorReason,
                    $"Endpoint={endpoint} | To={message.ToEmail} | Exception={ex}");

                return EmailSendResult.Fail(errorReason);
            }
        }

        public Task<EmailSendResult> SendWelcomeEmailAsync(
            string toEmail,
            string fullName,
            CancellationToken cancellationToken = default)
        {
            var safeName = string.IsNullOrWhiteSpace(fullName) ? "Değerli Mezunumuz" : fullName.Trim();
            var encodedName = WebUtility.HtmlEncode(safeName);

            var textBody =
                $"Merhaba {safeName},\n\n" +
                "Alumni Tracking System (Mezun Takip Sistemi) hesabınız başarıyla oluşturuldu.\n" +
                "Artık profilinizi güncelleyebilir, iş ve staj ilanlarını inceleyip başvuru yapabilirsiniz.\n\n" +
                "Başarılar dileriz,\nAlumni Tracking System";

            var htmlBody = BuildBrandEmailHtml(
                badge: "HOŞ GELDİNİZ",
                heading: $"Aramıza Hoş Geldiniz, {encodedName}!",
                bodyHtml:
                    "<p><strong>Alumni Tracking System (Mezun Takip Sistemi)</strong> hesabınız başarıyla oluşturuldu.</p>" +
                    "<p>Platform üzerinden mezun profilinizi tamamlayabilir, güncel iş &amp; staj ilanlarını takip edebilir ve başvurularınızı yönetebilirsiniz.</p>",
                footerNote: "Bu e-posta yeni hesap kaydınız üzerine otomatik olarak gönderilmiştir.");

            return SendEmailAsync(new EmailMessage
            {
                ToEmail = toEmail,
                ToName = safeName,
                Subject = "Alumni Tracking System — Hoş Geldiniz!",
                TextBody = textBody,
                HtmlBody = htmlBody,
                Category = "Registration"
            }, cancellationToken);
        }

        public async Task<EmailSendResult> SendJobApplicationSubmittedEmailAsync(
            string applicantEmail,
            string applicantName,
            string jobTitle,
            string company,
            string? posterEmail = null,
            string? posterName = null,
            CancellationToken cancellationToken = default)
        {
            var safeApplicant = string.IsNullOrWhiteSpace(applicantName) ? "Aday" : applicantName.Trim();
            var encodedApplicant = WebUtility.HtmlEncode(safeApplicant);
            var encodedJob = WebUtility.HtmlEncode(jobTitle);
            var encodedCompany = WebUtility.HtmlEncode(company);

            var applicantResult = await SendEmailAsync(new EmailMessage
            {
                ToEmail = applicantEmail,
                ToName = safeApplicant,
                Subject = $"Başvurunuz Alındı: {jobTitle} ({company})",
                TextBody =
                    $"Merhaba {safeApplicant},\n\n" +
                    $"{company} bünyesindeki \"{jobTitle}\" ilanına yaptığınız başvuru başarıyla kaydedildi.\n" +
                    "Başvuru durumunuz güncellendiğinde sizi tekrar bilgilendireceğiz.\n\n" +
                    "Alumni Tracking System",
                HtmlBody = BuildBrandEmailHtml(
                    badge: "BAŞVURU ONAYI",
                    heading: "Başvurunuz Başarıyla Alındı",
                    bodyHtml:
                        $"<p>Merhaba <strong>{encodedApplicant}</strong>,</p>" +
                        $"<p><strong>{encodedCompany}</strong> bünyesindeki <strong>{encodedJob}</strong> ilanına yaptığınız başvuru sisteme kaydedildi.</p>" +
                        "<p>Başvuru durumunuz (<em>Reviewing, Interview, Accepted, Rejected</em>) güncellendiğinde e-posta ile bilgilendirileceksiniz.</p>",
                    footerNote: "Başvurularınızı platform üzerindeki Başvurularım sayfasından takip edebilirsiniz."),
                Category = "JobApplication"
            }, cancellationToken);

            // İlan sahibinin e-postası varsa ve adaydan farklıysa bilgilendirme gönder
            if (!string.IsNullOrWhiteSpace(posterEmail) &&
                !string.Equals(posterEmail.Trim(), applicantEmail.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                var safePoster = string.IsNullOrWhiteSpace(posterName) ? "İlan Sahibi" : posterName.Trim();
                var encodedPoster = WebUtility.HtmlEncode(safePoster);

                await SendEmailAsync(new EmailMessage
                {
                    ToEmail = posterEmail,
                    ToName = safePoster,
                    Subject = $"Yeni Başvuru: {jobTitle} — {safeApplicant}",
                    TextBody =
                        $"Merhaba {safePoster},\n\n" +
                        $"Yayınladığınız \"{jobTitle}\" ({company}) ilanına {safeApplicant} ({applicantEmail}) tarafından yeni bir başvuru yapıldı.\n\n" +
                        "Alumni Tracking System",
                    HtmlBody = BuildBrandEmailHtml(
                        badge: "YENİ ADAY BAŞVURUSU",
                        heading: "İlanınıza Yeni Bir Başvuru Geldi",
                        bodyHtml:
                            $"<p>Merhaba <strong>{encodedPoster}</strong>,</p>" +
                            $"<p>Yayınladığınız <strong>{encodedJob}</strong> ({encodedCompany}) ilanına <strong>{encodedApplicant}</strong> ({WebUtility.HtmlEncode(applicantEmail)}) başvuru yaptı.</p>",
                        footerNote: "Aday listesini ilan detay sayfasından inceleyebilirsiniz."),
                    Category = "JobApplicationOwnerNotice"
                }, cancellationToken);
            }

            return applicantResult;
        }

        public Task<EmailSendResult> SendApplicationStatusUpdatedEmailAsync(
            string applicantEmail,
            string applicantName,
            string jobTitle,
            string company,
            string newStatus,
            CancellationToken cancellationToken = default)
        {
            var safeApplicant = string.IsNullOrWhiteSpace(applicantName) ? "Aday" : applicantName.Trim();
            var encodedApplicant = WebUtility.HtmlEncode(safeApplicant);
            var encodedJob = WebUtility.HtmlEncode(jobTitle);
            var encodedCompany = WebUtility.HtmlEncode(company);
            var encodedStatus = WebUtility.HtmlEncode(newStatus);

            var statusLabel = newStatus switch
            {
                "Reviewing" => "İnceleniyor (Reviewing)",
                "Interview" => "Mülakat Aşamasında (Interview)",
                "Accepted" => "Kabul Edildi (Accepted)",
                "Rejected" => "Olumsuz Sonuçlandı (Rejected)",
                _ => newStatus
            };

            return SendEmailAsync(new EmailMessage
            {
                ToEmail = applicantEmail,
                ToName = safeApplicant,
                Subject = $"Başvuru Durumu Güncellendi: {jobTitle} — {newStatus}",
                TextBody =
                    $"Merhaba {safeApplicant},\n\n" +
                    $"{company} — \"{jobTitle}\" ilanına yaptığınız başvurunun durumu \"{statusLabel}\" olarak güncellendi.\n\n" +
                    "Alumni Tracking System",
                HtmlBody = BuildBrandEmailHtml(
                    badge: "DURUM GÜNCELLEMESİ",
                    heading: $"Başvuru Durumunuz: {WebUtility.HtmlEncode(statusLabel)}",
                    bodyHtml:
                        $"<p>Merhaba <strong>{encodedApplicant}</strong>,</p>" +
                        $"<p><strong>{encodedCompany}</strong> bünyesindeki <strong>{encodedJob}</strong> ilanına yaptığınız başvurunun yeni durumu:</p>" +
                        $"<p style=\"display:inline-block;padding:8px 14px;border-radius:8px;background:#EFF6FF;color:#1E3A8A;font-weight:700;border:1px solid #BFDBFE;\">{encodedStatus}</p>",
                    footerNote: "Detayları Alumni Tracking System hesabınızdan görüntüleyebilirsiniz."),
                Category = "ApplicationStatus"
            }, cancellationToken);
        }

        public Task<EmailSendResult> SendPasswordResetEmailAsync(
            string toEmail,
            string fullName,
            string resetToken,
            string resetUrl,
            int expiresInMinutes,
            CancellationToken cancellationToken = default)
        {
            var safeName = string.IsNullOrWhiteSpace(fullName) ? "Değerli Kullanıcımız" : fullName.Trim();
            var encodedName = WebUtility.HtmlEncode(safeName);
            var encodedUrl = WebUtility.HtmlEncode(resetUrl);
            var encodedToken = WebUtility.HtmlEncode(resetToken);

            var textBody =
                $"Merhaba {safeName},\n\n" +
                "Alumni Tracking System hesabınız için şifre sıfırlama talebi alındı.\n" +
                $"Şifrenizi sıfırlamak için aşağıdaki bağlantıya tıklayın (geçerlilik süresi: {expiresInMinutes} dakika):\n" +
                $"{resetUrl}\n\n" +
                $"Sıfırlama Kodu (Token): {resetToken}\n\n" +
                "Bu talebi siz oluşturmadıysanız bu e-postayı güvenle yok sayabilirsiniz.\n\n" +
                "Alumni Tracking System";

            var htmlBody = BuildBrandEmailHtml(
                badge: "ŞİFRE SIFIRLAMA",
                heading: "Şifrenizi Sıfırlayın",
                bodyHtml:
                    $"<p>Merhaba <strong>{encodedName}</strong>,</p>" +
                    "<p>Alumni Tracking System hesabınız için bir şifre sıfırlama talebi aldık. Yeni şifrenizi belirlemek için aşağıdaki butona tıklayabilirsiniz:</p>" +
                    $"<p style=\"margin:24px 0;\"><a href=\"{encodedUrl}\" style=\"display:inline-block;padding:12px 22px;background:#1E3A8A;color:#FFFFFF;text-decoration:none;border-radius:8px;font-weight:700;\">Şifremi Sıfırla</a></p>" +
                    "<p style=\"font-size:13px;color:#475569;margin-bottom:8px;\">Veya sıfırlama formunda / API isteğinde kullanabileceğiniz tek kullanımlık kodunuz:</p>" +
                    $"<div style=\"padding:12px 14px;background:#F8FAFC;border:1px solid #CBD5E1;border-radius:8px;font-family:'JetBrains Mono',Consolas,monospace;font-size:13px;word-break:break-all;color:#1E293B;\">{encodedToken}</div>" +
                    $"<p style=\"font-size:13px;color:#64748B;margin-top:16px;\">Bu bağlantı ve kod <strong>{expiresInMinutes} dakika</strong> boyunca geçerlidir ve yalnızca bir kez kullanılabilir.</p>",
                footerNote: "Bu talebi siz oluşturmadıysanız hesabınız güvendedir; bu e-postayı dikkate almayabilirsiniz.");

            return SendEmailAsync(new EmailMessage
            {
                ToEmail = toEmail,
                ToName = safeName,
                Subject = "Alumni Tracking System — Şifre Sıfırlama Bağlantısı",
                TextBody = textBody,
                HtmlBody = htmlBody,
                Category = "PasswordReset"
            }, cancellationToken);
        }

        public Task<EmailSendResult> SendPasswordChangedEmailAsync(
            string toEmail,
            string fullName,
            CancellationToken cancellationToken = default)
        {
            var safeName = string.IsNullOrWhiteSpace(fullName) ? "Değerli Kullanıcımız" : fullName.Trim();
            var encodedName = WebUtility.HtmlEncode(safeName);

            var textBody =
                $"Merhaba {safeName},\n\n" +
                "Alumni Tracking System hesabınızın şifresi başarıyla güncellendi.\n" +
                "Artık yeni şifrenizle giriş yapabilirsiniz. Bu işlemi siz gerçekleştirmediyseniz lütfen sistem yöneticisiyle iletişime geçin.\n\n" +
                "Alumni Tracking System";

            var htmlBody = BuildBrandEmailHtml(
                badge: "GÜVENLİK BİLDİRİMİ",
                heading: "Şifreniz Başarıyla Güncellendi",
                bodyHtml:
                    $"<p>Merhaba <strong>{encodedName}</strong>,</p>" +
                    "<p>Alumni Tracking System hesabınızın şifresi başarıyla güncellendi. Yeni şifreniz BCrypt ile güvenli şekilde şifrelenerek kaydedildi.</p>" +
                    "<p style=\"font-size:13px;color:#475569;\">Bu değişikliği siz yapmadıysanız lütfen en kısa sürede sistem yöneticisi ile iletişime geçin.</p>",
                footerNote: "Bu e-posta hesap güvenliğiniz için otomatik olarak gönderilmiştir.");

            return SendEmailAsync(new EmailMessage
            {
                ToEmail = toEmail,
                ToName = safeName,
                Subject = "Alumni Tracking System — Şifreniz Güncellendi",
                TextBody = textBody,
                HtmlBody = htmlBody,
                Category = "PasswordChanged"
            }, cancellationToken);
        }

        private static string BuildBrandEmailHtml(string badge, string heading, string bodyHtml, string footerNote)
        {
            return $$"""
                <!DOCTYPE html>
                <html lang="tr">
                <head>
                    <meta charset="UTF-8" />
                    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
                </head>
                <body style="margin:0;padding:24px;background-color:#F8FAFC;font-family:'Inter',Arial,sans-serif;color:#1E293B;">
                    <div style="max-width:600px;margin:0 auto;background:#FFFFFF;border:1px solid #E2E8F0;border-radius:12px;overflow:hidden;">
                        <div style="background:#1E3A8A;padding:24px 28px;border-bottom:4px solid #D97706;">
                            <div style="font-size:12px;letter-spacing:0.08em;font-weight:700;color:#FCD34D;margin-bottom:6px;">{{badge}}</div>
                            <div style="font-size:20px;font-weight:700;color:#FFFFFF;">Alumni Tracking System</div>
                        </div>
                        <div style="padding:28px;line-height:1.65;font-size:15px;color:#1E293B;">
                            <h1 style="margin:0 0 16px;font-size:20px;color:#1E3A8A;">{{heading}}</h1>
                            {{bodyHtml}}
                        </div>
                        <div style="padding:16px 28px;background:#F8FAFC;border-top:1px solid #E2E8F0;font-size:12px;color:#64748B;">
                            {{WebUtility.HtmlEncode(footerNote)}}
                        </div>
                    </div>
                </body>
                </html>
                """;
        }

        private static async Task AppendErrorLogAsync(string level, string reason, string details, int statusCode = 502)
        {
            await LogFileLock.WaitAsync();
            try
            {
                var logsDir = ResolveLogsDirectory();
                var filePath = Path.Combine(logsDir, "error.logs");
                var entry = new StringBuilder()
                    .AppendLine("================================================================================")
                    .AppendLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level} {statusCode}]")
                    .AppendLine("Method: OUTBOUND | Route: Mailtrap.API")
                    .AppendLine($"Reason: {reason}")
                    .AppendLine($"Details: {details}")
                    .AppendLine("================================================================================")
                    .AppendLine()
                    .ToString();

                await File.AppendAllTextAsync(filePath, entry, Encoding.UTF8);
            }
            catch
            {
                // Log dosyasına yazma hatası asla ana akışı bozmamalıdır.
            }
            finally
            {
                LogFileLock.Release();
            }
        }

        private static string ResolveLogsDirectory()
        {
            var current = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (current != null)
            {
                if (File.Exists(Path.Combine(current.FullName, "Alumni.slnx")) ||
                    Directory.Exists(Path.Combine(current.FullName, ".git")) ||
                    File.Exists(Path.Combine(current.FullName, "docker-compose.yml")))
                {
                    var dir = Path.Combine(current.FullName, "logs");
                    Directory.CreateDirectory(dir);
                    return dir;
                }
                current = current.Parent;
            }

            var fallback = Path.Combine(Directory.GetCurrentDirectory(), "logs");
            Directory.CreateDirectory(fallback);
            return fallback;
        }

        private sealed class MailtrapSendPayload
        {
            public MailtrapAddress From { get; set; } = new();
            public List<MailtrapAddress> To { get; set; } = [];
            public string Subject { get; set; } = string.Empty;
            public string Text { get; set; } = string.Empty;
            public string? Html { get; set; }
            public string? Category { get; set; }
        }

        private sealed class MailtrapAddress
        {
            public string Email { get; set; } = string.Empty;
            public string? Name { get; set; }
        }
    }
}
