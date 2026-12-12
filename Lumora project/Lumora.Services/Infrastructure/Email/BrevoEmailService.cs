using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Lumora.Services.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Lumora.Infrastructure.Email
{
    /// <summary>
    /// Sends transactional emails over HTTPS using the Brevo v3 REST API.
    /// </summary>
    public class BrevoEmailService : IEmailService
    {
        private readonly HttpClient _httpClient;
        private readonly EmailSettings _settings;
        private readonly ILogger<BrevoEmailService> _logger;

        public BrevoEmailService(
            HttpClient httpClient,
            IOptions<EmailSettings> options,
            ILogger<BrevoEmailService> logger)
        {
            _httpClient = httpClient;
            _settings = options.Value;
            _logger = logger;
        }

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(_settings.ApiKey) &&
            !string.IsNullOrWhiteSpace(_settings.FromEmail);

        public async Task<bool> SendEmailAsync(
            string toEmail,
            string subject,
            string htmlBody,
            string? toName = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(toEmail))
            {
                return false;
            }

            if (!IsConfigured)
            {
                _logger.LogError(
                    "Brevo email delivery skipped for {Recipient}: EmailSettings:ApiKey or EmailSettings:FromEmail is not configured.",
                    toEmail);
                return false;
            }

            var payload = new BrevoSendEmailRequest
            {
                Sender = new BrevoEmailParty
                {
                    Name = string.IsNullOrWhiteSpace(_settings.FromName) ? "Lumora Learning Platform" : _settings.FromName,
                    Email = _settings.FromEmail.Trim()
                },
                To =
                [
                    new BrevoEmailParty
                    {
                        Email = toEmail.Trim(),
                        Name = string.IsNullOrWhiteSpace(toName) ? null : toName.Trim()
                    }
                ],
                Subject = subject,
                HtmlContent = htmlBody
            };

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, "v3/smtp/email");
                request.Headers.Add("accept", "application/json");
                request.Headers.Add("api-key", _settings.ApiKey.Trim());
                request.Content = JsonContent.Create(payload);

                using var response = await _httpClient.SendAsync(request, cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Brevo email '{Subject}' sent to {Recipient}.", subject, toEmail);
                    return true;
                }

                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError(
                    "Brevo API failed for {Recipient} with status {StatusCode}: {ResponseBody}",
                    toEmail,
                    (int)response.StatusCode,
                    errorBody);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send Brevo email '{Subject}' to {Recipient}.", subject, toEmail);
                return false;
            }
        }

        public Task<bool> SendPasswordResetEmailAsync(
            string toEmail,
            string recipientName,
            string resetUrl,
            int expiryMinutes = 30,
            CancellationToken cancellationToken = default)
        {
            var htmlBody = BuildBrandedActionEmailHtml(
                pageTitle: "Reset Your Lumora Password",
                heading: "Password Reset Request",
                recipientName: recipientName,
                introText: "We received a request to reset the password for your Lumora account. Click the button below to choose a new password:",
                actionLabel: "Reset Password",
                actionUrl: resetUrl,
                expiryNote: $"This link expires in <strong>{expiryMinutes} minutes</strong> and can only be used once.",
                footerNote: "If you did not request a password reset, you can safely ignore this email—your password has not been changed.");

            return SendEmailAsync(toEmail, "Reset your Lumora password", htmlBody, recipientName, cancellationToken);
        }

        public Task<bool> SendEmailConfirmationAsync(
            string toEmail,
            string recipientName,
            string confirmationUrl,
            CancellationToken cancellationToken = default)
        {
            var htmlBody = BuildBrandedActionEmailHtml(
                pageTitle: "Confirm Your Lumora Email",
                heading: "Verify Your Email Address",
                recipientName: recipientName,
                introText: "Welcome to LUMORA! Click the button below to verify your email address and confirm ownership of your account:",
                actionLabel: "Verify Email Address",
                actionUrl: confirmationUrl,
                expiryNote: "You can already sign in right away, or verify your email anytime for extra account recovery security.",
                footerNote: "If you did not create a Lumora account, you can safely ignore this message.");

            return SendEmailAsync(toEmail, "Verify your Lumora email address", htmlBody, recipientName, cancellationToken);
        }

        public Task<bool> SendPaymentOtpEmailAsync(
            string toEmail,
            string recipientName,
            string otpCode,
            decimal totalAmount,
            string currency,
            int courseCount,
            int expiryMinutes = 5,
            CancellationToken cancellationToken = default)
        {
            var formattedAmount = $"${totalAmount.ToString("N2", System.Globalization.CultureInfo.InvariantCulture)} {currency}";
            var courseLabel = courseCount == 1 ? "1 course" : $"{courseCount} courses";

            var htmlBody = BuildPaymentOtpEmailHtml(
                recipientName: recipientName,
                otpCode: otpCode,
                formattedAmount: formattedAmount,
                courseLabel: courseLabel,
                expiryMinutes: expiryMinutes);

            return SendEmailAsync(
                toEmail,
                $"Your Lumora payment verification code: {otpCode}",
                htmlBody,
                recipientName,
                cancellationToken);
        }

        public Task<bool> SendCourseEnrolledEmailAsync(
            string toEmail,
            string studentName,
            IReadOnlyList<string> courseTitles,
            string viewCourseUrl,
            CancellationToken cancellationToken = default)
        {
            var isSingle = courseTitles.Count == 1;
            var coursesSummary = courseTitles.Count > 0
                ? string.Join(", ", courseTitles)
                : "your new Lumora course";

            var intro = isSingle
                ? $"Congratulations! You are now officially enrolled in \"{coursesSummary}\". Click the button below to jump straight into your lessons:"
                : $"Congratulations! You are now officially enrolled in {courseTitles.Count} courses ({coursesSummary}). Click the button below to view your courses and start learning:";

            var subject = isSingle
                ? $"Enrollment confirmed: {coursesSummary}"
                : $"Enrollment confirmed for {courseTitles.Count} Lumora courses";

            var htmlBody = BuildBrandedActionEmailHtml(
                pageTitle: "Enrollment Confirmed — LUMORA",
                heading: "You're Enrolled!",
                recipientName: studentName,
                introText: intro,
                actionLabel: isSingle ? "View Course" : "View My Courses",
                actionUrl: viewCourseUrl,
                expiryNote: "You have immediate lifetime access to all course lectures, quizzes, and resources.",
                footerNote: "Happy learning! — The LUMORA Team");

            return SendEmailAsync(toEmail, subject, htmlBody, studentName, cancellationToken);
        }

        public Task<bool> SendCertificateIssuedEmailAsync(
            string toEmail,
            string studentName,
            string courseTitle,
            string verificationId,
            string certificateUrl,
            CancellationToken cancellationToken = default)
        {
            var safeVerificationId = WebUtility.HtmlEncode(verificationId);
            var htmlBody = BuildBrandedActionEmailHtml(
                pageTitle: "Your Lumora Certificate Is Ready",
                heading: "Congratulations! Your Certificate Is Ready",
                recipientName: studentName,
                introText: $"You have successfully completed \"{courseTitle}\" on LUMORA! Your official verifiable certificate has been issued and is ready to claim and download.",
                actionLabel: "Claim Your Certificate",
                actionUrl: certificateUrl,
                expiryNote: $"Official Verification Code: <strong>{safeVerificationId}</strong> — anyone can verify your credential on LUMORA anytime.",
                footerNote: "We're proud of your achievement! — The LUMORA Certification Board");

            return SendEmailAsync(
                toEmail,
                $"Your certificate for \"{courseTitle}\" is ready!",
                htmlBody,
                studentName,
                cancellationToken);
        }

        public Task<bool> SendCoursePendingApprovalEmailAsync(
            string toEmail,
            string adminName,
            string instructorName,
            string courseTitle,
            string reviewUrl,
            CancellationToken cancellationToken = default)
        {
            var safeInstructor = string.IsNullOrWhiteSpace(instructorName) ? "An instructor" : instructorName.Trim();
            var htmlBody = BuildBrandedActionEmailHtml(
                pageTitle: "New Course Pending Approval — LUMORA",
                heading: "Course Awaiting Admin Review",
                recipientName: adminName,
                introText: $"{safeInstructor} has submitted the course \"{courseTitle}\" for admin review and catalog publication. Click below to inspect the curriculum and record your decision:",
                actionLabel: "Review Pending Course",
                actionUrl: reviewUrl,
                expiryNote: "This course will remain hidden from the public catalog until an administrator approves it.",
                footerNote: "LUMORA Admin Governance Notification");

            return SendEmailAsync(
                toEmail,
                $"Action required: \"{courseTitle}\" is waiting for approval",
                htmlBody,
                adminName,
                cancellationToken);
        }

        public Task<bool> SendCourseReviewDecisionEmailAsync(
            string toEmail,
            string instructorName,
            string courseTitle,
            bool isApproved,
            bool changesRequested,
            string? feedback,
            string actionUrl,
            CancellationToken cancellationToken = default)
        {
            string heading;
            string subject;
            string intro;
            string actionLabel;
            string note;

            if (isApproved)
            {
                heading = "Your Course Has Been Approved!";
                subject = $"Approved & Published: \"{courseTitle}\"";
                intro = $"Great news! An administrator has reviewed and approved your course \"{courseTitle}\". It is now live and visible to students in the public catalog.";
                actionLabel = "View Course in Catalog";
                note = "Students can now discover, enroll in, and review your course immediately.";
            }
            else if (changesRequested)
            {
                heading = "Changes Requested for Your Course";
                subject = $"Changes requested: \"{courseTitle}\"";
                intro = $"An administrator reviewed your course \"{courseTitle}\" and returned it to Draft so you can apply a few updates before resubmitting.";
                actionLabel = "Open Course Builder";
                note = string.IsNullOrWhiteSpace(feedback)
                    ? "Please review your course details and curriculum, then submit it for review again."
                    : $"Reviewer notes: <strong>{WebUtility.HtmlEncode(feedback.Trim())}</strong>";
            }
            else
            {
                heading = "Course Submission Update";
                subject = $"Course submission rejected: \"{courseTitle}\"";
                intro = $"An administrator has reviewed your submission for \"{courseTitle}\" and was unable to approve it at this time.";
                actionLabel = "View in Course Builder";
                note = string.IsNullOrWhiteSpace(feedback)
                    ? "Please contact the governance team if you have questions about this decision."
                    : $"Reason & feedback: <strong>{WebUtility.HtmlEncode(feedback.Trim())}</strong>";
            }

            var htmlBody = BuildBrandedActionEmailHtml(
                pageTitle: heading,
                heading: heading,
                recipientName: instructorName,
                introText: intro,
                actionLabel: actionLabel,
                actionUrl: actionUrl,
                expiryNote: note,
                footerNote: "LUMORA Faculty Notification");

            return SendEmailAsync(toEmail, subject, htmlBody, instructorName, cancellationToken);
        }

        private static string BuildPaymentOtpEmailHtml(
            string recipientName,
            string otpCode,
            string formattedAmount,
            string courseLabel,
            int expiryMinutes)
        {
            var safeName = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(recipientName) ? "Learner" : recipientName);
            var safeOtp = WebUtility.HtmlEncode(otpCode);
            var safeAmount = WebUtility.HtmlEncode(formattedAmount);
            var safeCourses = WebUtility.HtmlEncode(courseLabel);

            return $"""
                <!DOCTYPE html>
                <html lang="en">
                <head>
                    <meta charset="utf-8" />
                    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
                    <title>Confirm Your Lumora Payment</title>
                </head>
                <body style="margin:0;padding:0;background-color:#F8F7F4;font-family:'Segoe UI',Arial,sans-serif;color:#0F172A;">
                    <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="padding:32px 16px;">
                        <tr>
                            <td align="center">
                                <table role="presentation" width="600" cellspacing="0" cellpadding="0" style="max-width:600px;width:100%;background-color:#FFFFFF;border-radius:12px;border:1px solid #E2E8F0;overflow:hidden;">
                                    <tr>
                                        <td style="background-color:#0F172A;padding:24px 32px;text-align:left;">
                                            <span style="color:#F8F7F4;font-size:20px;font-weight:700;letter-spacing:0.5px;">LUMORA</span>
                                            <span style="color:#C59B27;font-size:12px;display:block;margin-top:4px;">Learn Beyond Limits</span>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td style="padding:32px;">
                                            <h2 style="margin:0 0 12px 0;font-size:22px;color:#0F172A;">Payment Verification Code</h2>
                                            <p style="margin:0 0 16px 0;font-size:15px;line-height:1.6;color:#334155;">
                                                Hi {safeName},
                                            </p>
                                            <p style="margin:0 0 24px 0;font-size:15px;line-height:1.6;color:#334155;">
                                                Use the one-time verification code below to confirm your enrollment payment of <strong>{safeAmount}</strong> for <strong>{safeCourses}</strong> on LUMORA:
                                            </p>
                                            <div style="margin:0 0 24px 0;text-align:center;">
                                                <div style="display:inline-block;background-color:#F8F7F4;border:2px dashed #C59B27;border-radius:10px;padding:16px 32px;">
                                                    <span style="font-family:'Consolas','Courier New',monospace;font-size:32px;font-weight:700;letter-spacing:8px;color:#0F172A;">{safeOtp}</span>
                                                </div>
                                            </div>
                                            <p style="margin:0 0 12px 0;font-size:13px;line-height:1.5;color:#64748B;">
                                                This code expires in <strong>{expiryMinutes} minutes</strong> and can only be used once.
                                            </p>
                                            <hr style="border:none;border-top:1px solid #E2E8F0;margin:24px 0;" />
                                            <p style="margin:0;font-size:12px;line-height:1.5;color:#94A3B8;">
                                                Never share this code with anyone. If you did not initiate this checkout, you can safely ignore this email and no enrollment will be completed.
                                            </p>
                                        </td>
                                    </tr>
                                </table>
                            </td>
                        </tr>
                    </table>
                </body>
                </html>
                """;
        }

        private static string BuildBrandedActionEmailHtml(
            string pageTitle,
            string heading,
            string recipientName,
            string introText,
            string actionLabel,
            string actionUrl,
            string expiryNote,
            string footerNote)
        {
            var safeTitle = WebUtility.HtmlEncode(pageTitle);
            var safeHeading = WebUtility.HtmlEncode(heading);
            var safeName = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(recipientName) ? "Learner" : recipientName);
            var safeIntro = WebUtility.HtmlEncode(introText);
            var safeLabel = WebUtility.HtmlEncode(actionLabel);
            var safeUrl = WebUtility.HtmlEncode(actionUrl);
            var safeFooter = WebUtility.HtmlEncode(footerNote);

            return $"""
                <!DOCTYPE html>
                <html lang="en">
                <head>
                    <meta charset="utf-8" />
                    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
                    <title>{safeTitle}</title>
                </head>
                <body style="margin:0;padding:0;background-color:#F8F7F4;font-family:'Segoe UI',Arial,sans-serif;color:#0F172A;">
                    <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="padding:32px 16px;">
                        <tr>
                            <td align="center">
                                <table role="presentation" width="600" cellspacing="0" cellpadding="0" style="max-width:600px;width:100%;background-color:#FFFFFF;border-radius:12px;border:1px solid #E2E8F0;overflow:hidden;">
                                    <tr>
                                        <td style="background-color:#0F172A;padding:24px 32px;text-align:left;">
                                            <span style="color:#F8F7F4;font-size:20px;font-weight:700;letter-spacing:0.5px;">LUMORA</span>
                                            <span style="color:#C59B27;font-size:12px;display:block;margin-top:4px;">Learn Beyond Limits</span>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td style="padding:32px;">
                                            <h2 style="margin:0 0 12px 0;font-size:22px;color:#0F172A;">{safeHeading}</h2>
                                            <p style="margin:0 0 16px 0;font-size:15px;line-height:1.6;color:#334155;">
                                                Hi {safeName},
                                            </p>
                                            <p style="margin:0 0 24px 0;font-size:15px;line-height:1.6;color:#334155;">
                                                {safeIntro}
                                            </p>
                                            <p style="margin:0 0 24px 0;text-align:center;">
                                                <a href="{safeUrl}" style="display:inline-block;background-color:#0F172A;color:#FFFFFF;text-decoration:none;font-weight:600;font-size:15px;padding:12px 28px;border-radius:8px;border:1px solid #C59B27;">
                                                    {safeLabel}
                                                </a>
                                            </p>
                                            <p style="margin:0 0 12px 0;font-size:13px;line-height:1.5;color:#64748B;">
                                                {expiryNote}
                                            </p>
                                            <p style="margin:0 0 16px 0;font-size:13px;line-height:1.5;color:#64748B;">
                                                If the button doesn't work, copy and paste this link into your browser:<br />
                                                <a href="{safeUrl}" style="color:#0F172A;word-break:break-all;">{safeUrl}</a>
                                            </p>
                                            <hr style="border:none;border-top:1px solid #E2E8F0;margin:24px 0;" />
                                            <p style="margin:0;font-size:12px;line-height:1.5;color:#94A3B8;">
                                                {safeFooter}
                                            </p>
                                        </td>
                                    </tr>
                                </table>
                            </td>
                        </tr>
                    </table>
                </body>
                </html>
                """;
        }

        private sealed class BrevoSendEmailRequest
        {
            [JsonPropertyName("sender")]
            public required BrevoEmailParty Sender { get; init; }

            [JsonPropertyName("to")]
            public required List<BrevoEmailParty> To { get; init; }

            [JsonPropertyName("subject")]
            public required string Subject { get; init; }

            [JsonPropertyName("htmlContent")]
            public required string HtmlContent { get; init; }
        }

        private sealed class BrevoEmailParty
        {
            [JsonPropertyName("email")]
            public required string Email { get; init; }

            [JsonPropertyName("name")]
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public string? Name { get; init; }
        }
    }
}
