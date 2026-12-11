namespace Lumora.Services.Interfaces
{
    /// <summary>
    /// Abstraction for sending transactional platform emails via Brevo.
    /// </summary>
    public interface IEmailService
    {
        /// <summary>
        /// Indicates whether the email provider credentials and sender email are configured.
        /// </summary>
        bool IsConfigured { get; }

        /// <summary>
        /// Sends an HTML email message to the specified recipient.
        /// </summary>
        Task<bool> SendEmailAsync(
            string toEmail,
            string subject,
            string htmlBody,
            string? toName = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Sends a branded password-reset email containing the verification link.
        /// </summary>
        Task<bool> SendPasswordResetEmailAsync(
            string toEmail,
            string recipientName,
            string resetUrl,
            int expiryMinutes = 30,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Sends a branded email-verification message containing the confirmation link.
        /// </summary>
        Task<bool> SendEmailConfirmationAsync(
            string toEmail,
            string recipientName,
            string confirmationUrl,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Sends a branded one-time verification code (OTP) email to confirm a checkout payment.
        /// </summary>
        Task<bool> SendPaymentOtpEmailAsync(
            string toEmail,
            string recipientName,
            string otpCode,
            decimal totalAmount,
            string currency,
            int courseCount,
            int expiryMinutes = 5,
            CancellationToken cancellationToken = default);
    }
}
