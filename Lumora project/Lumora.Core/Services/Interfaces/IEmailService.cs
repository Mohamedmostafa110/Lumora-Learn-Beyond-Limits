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

        /// <summary>
        /// Notifies a student after successfully enrolling in one or more courses.
        /// </summary>
        Task<bool> SendCourseEnrolledEmailAsync(
            string toEmail,
            string studentName,
            IReadOnlyList<string> courseTitles,
            string viewCourseUrl,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Notifies a student when a course is completed and their certificate is ready.
        /// </summary>
        Task<bool> SendCertificateIssuedEmailAsync(
            string toEmail,
            string studentName,
            string courseTitle,
            string verificationId,
            string certificateUrl,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Notifies an administrator that an instructor submitted a course for review.
        /// </summary>
        Task<bool> SendCoursePendingApprovalEmailAsync(
            string toEmail,
            string adminName,
            string instructorName,
            string courseTitle,
            string reviewUrl,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Notifies an instructor when an administrator approves, requests changes, or rejects a course.
        /// </summary>
        Task<bool> SendCourseReviewDecisionEmailAsync(
            string toEmail,
            string instructorName,
            string courseTitle,
            bool isApproved,
            bool changesRequested,
            string? feedback,
            string actionUrl,
            CancellationToken cancellationToken = default);
    }
}
