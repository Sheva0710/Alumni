using Alumni.Application.DTOs.Email;

namespace Alumni.Application.Interfaces
{
    /// <summary>
    /// Çıkış e-posta servisi (Out Service) sözleşmesi.
    /// Core katmanı sağlayıcı (Mailtrap/SMTP) detayını bilmez; yalnızca bu arayüzü çağırır.
    /// </summary>
    public interface IEmailService
    {
        Task<EmailSendResult> SendEmailAsync(EmailMessage message, CancellationToken cancellationToken = default);

        Task<EmailSendResult> SendWelcomeEmailAsync(
            string toEmail,
            string fullName,
            CancellationToken cancellationToken = default);

        Task<EmailSendResult> SendJobApplicationSubmittedEmailAsync(
            string applicantEmail,
            string applicantName,
            string jobTitle,
            string company,
            string? posterEmail = null,
            string? posterName = null,
            CancellationToken cancellationToken = default);

        Task<EmailSendResult> SendApplicationStatusUpdatedEmailAsync(
            string applicantEmail,
            string applicantName,
            string jobTitle,
            string company,
            string newStatus,
            CancellationToken cancellationToken = default);

        Task<EmailSendResult> SendPasswordResetEmailAsync(
            string toEmail,
            string fullName,
            string resetToken,
            string resetUrl,
            int expiresInMinutes,
            CancellationToken cancellationToken = default);

        Task<EmailSendResult> SendPasswordChangedEmailAsync(
            string toEmail,
            string fullName,
            CancellationToken cancellationToken = default);
    }
}
