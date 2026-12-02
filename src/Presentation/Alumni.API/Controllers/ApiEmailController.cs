using System.Net;
using Alumni.Application.DTOs.Email;
using Alumni.Application.Interfaces;
using Alumni.Infrastructure.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Alumni.API.Controllers
{
    /// <summary>
    /// Mailtrap HTTP API (Out Service) durum kontrolü ve test gönderimi uç noktaları (Yalnızca Admin).
    /// </summary>
    [ApiController]
    [Route("api/email")]
    [Tags("Email (Mailtrap Out Service)")]
    public class ApiEmailController : ControllerBase
    {
        private readonly IEmailService _emailService;
        private readonly MailtrapOptions _mailtrapOptions;

        public ApiEmailController(
            IEmailService emailService,
            IOptions<MailtrapOptions> mailtrapOptions)
        {
            _emailService = emailService;
            _mailtrapOptions = mailtrapOptions.Value;
        }

        /// <summary>
        /// GET /api/email/status
        /// Mailtrap yapılandırmasının durumunu döner (API Token asla ifşa edilmez).
        /// </summary>
        [HttpGet("status")]
        public IActionResult GetStatus()
        {
            return Ok(new
            {
                provider = "Mailtrap HTTP API",
                enabled = _mailtrapOptions.Enabled,
                configured = _mailtrapOptions.IsConfigured,
                mode = _mailtrapOptions.IsSandboxUrl ? "Sandbox (Email Testing)" : "Live Sending",
                inboxId = string.IsNullOrWhiteSpace(_mailtrapOptions.InboxId) ? null : _mailtrapOptions.InboxId,
                endpoint = _mailtrapOptions.IsConfigured ? _mailtrapOptions.BuildSendEndpoint() : null,
                fromEmail = _mailtrapOptions.FromEmail,
                fromName = _mailtrapOptions.FromName
            });
        }

        /// <summary>
        /// POST /api/email/test
        /// Mailtrap Sandbox API üzerinden anlık test e-postası gönderir (Yalnızca Admin).
        /// </summary>
        [HttpPost("test")]
        public async Task<IActionResult> SendTestEmail(
            [FromBody] SendTestEmailRequest? request,
            CancellationToken cancellationToken)
        {
            var payload = request ?? new SendTestEmailRequest();
            if (string.IsNullOrWhiteSpace(payload.ToEmail))
            {
                return BadRequest(new { error = "Alıcı e-posta adresi (toEmail) zorunludur." });
            }

            var safeMessage = WebUtility.HtmlEncode(payload.Message ?? string.Empty);

            var result = await _emailService.SendEmailAsync(new EmailMessage
            {
                ToEmail = payload.ToEmail.Trim(),
                ToName = string.IsNullOrWhiteSpace(payload.ToName) ? "Test Alıcı" : payload.ToName.Trim(),
                Subject = string.IsNullOrWhiteSpace(payload.Subject)
                    ? "Alumni Tracking System — Mailtrap API Testi"
                    : payload.Subject.Trim(),
                TextBody = payload.Message ?? "Mailtrap Sandbox API test iletisi.",
                HtmlBody =
                    "<div style=\"font-family:Arial,sans-serif;max-width:560px;margin:0 auto;border:1px solid #E2E8F0;border-radius:10px;overflow:hidden;\">" +
                    "<div style=\"background:#1E3A8A;color:#fff;padding:18px 24px;border-bottom:4px solid #D97706;\"><strong>Alumni Tracking System — Mailtrap Test</strong></div>" +
                    $"<div style=\"padding:24px;color:#1E293B;line-height:1.6;\"><p>{safeMessage}</p></div>" +
                    "</div>",
                Category = "ApiTest"
            }, cancellationToken);

            if (result.Success)
            {
                return Ok(new
                {
                    success = true,
                    statusCode = result.StatusCode,
                    message = result.Message,
                    toEmail = payload.ToEmail.Trim(),
                    inboxId = _mailtrapOptions.InboxId
                });
            }

            if (result.Skipped)
            {
                return BadRequest(new
                {
                    success = false,
                    skipped = true,
                    error = result.Message
                });
            }

            return StatusCode(StatusCodes.Status502BadGateway, new
            {
                success = false,
                statusCode = result.StatusCode,
                error = result.Message
            });
        }
    }
}
