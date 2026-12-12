using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Security.Cryptography;
using Lumora.Common.Constants;
using Lumora.Common.Exceptions;
using Lumora.DTOs.Orders;
using Lumora.Extensions;
using Lumora.Models;
using Lumora.Repositories.Interfaces;
using Lumora.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lumora.Controllers
{
    [Authorize(Roles = PlatformRoles.Student)]
    public class CheckoutController : Controller
    {
        private const int PaymentOtpExpiryMinutes = 5;
        private const int PaymentOtpMaxAttempts = 5;
        private const int PaymentOtpResendCooldownSeconds = 30;
        private static readonly EmailAddressAttribute EmailValidator = new();

        private readonly ICheckoutService _checkoutService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmailService _emailService;
        private readonly ILogger<CheckoutController> _logger;

        public CheckoutController(
            ICheckoutService checkoutService,
            IUnitOfWork unitOfWork,
            IEmailService emailService,
            ILogger<CheckoutController> logger)
        {
            _checkoutService = checkoutService;
            _unitOfWork = unitOfWork;
            _emailService = emailService;
            _logger = logger;
        }

        private async Task<Student?> GetCurrentStudentAsync()
        {
            var userId = User.GetUserId();
            if (string.IsNullOrEmpty(userId))
                return null;

            return await _unitOfWork.Students.FirstOrDefaultAsync(s => s.UserId == userId);
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? courseId)
        {
            var student = await GetCurrentStudentAsync();
            if (student == null) return Forbid();

            if (!string.IsNullOrWhiteSpace(courseId))
            {
                HttpContext.Session.AddCartCourseId(courseId);
            }

            var cartIds = HttpContext.Session.GetCartCourseIds();
            var model = await _checkoutService.GetCheckoutPageAsync(student.StudentId, cartIds);
            model.StudentEmail = !string.IsNullOrWhiteSpace(student.Email)
                ? student.Email
                : (User.FindFirstValue(ClaimTypes.Email) ?? string.Empty);

            // Keep only valid un-enrolled courses in the session cart
            HttpContext.Session.ReplaceCartCourseIds(model.Items.Select(i => i.CourseId));

            if (model.AlreadyEnrolledCourseTitles.Any() && TempData["ErrorMessage"] == null)
            {
                TempData["InfoMessage"] = $"Skipped already enrolled course(s): {string.Join(", ", model.AlreadyEnrolledCourseTitles)}.";
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyCoupon(string? couponCode)
        {
            var student = await GetCurrentStudentAsync();
            if (student == null) return Forbid();

            var cartIds = HttpContext.Session.GetCartCourseIds();
            var checkoutPage = await _checkoutService.GetCheckoutPageAsync(student.StudentId, cartIds);
            var validIds = checkoutPage.Items.Select(i => i.CourseId).ToList();

            var result = await _checkoutService.ValidateCouponAsync(couponCode ?? string.Empty, validIds);
            return Json(result);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendPaymentOtp(string? email, string? couponCode)
        {
            var student = await GetCurrentStudentAsync();
            if (student == null) return Forbid();

            var targetEmail = string.IsNullOrWhiteSpace(email)
                ? student.Email?.Trim()
                : email.Trim();

            if (string.IsNullOrWhiteSpace(targetEmail) || !EmailValidator.IsValid(targetEmail))
            {
                return Json(new
                {
                    success = false,
                    message = "Please enter a valid email address to receive your verification code."
                });
            }

            var normalizedEmail = targetEmail.ToLowerInvariant();
            var cartIds = HttpContext.Session.GetCartCourseIds();
            var checkoutPage = await _checkoutService.GetCheckoutPageAsync(student.StudentId, cartIds);
            var validIds = checkoutPage.Items.Select(i => i.CourseId).ToList();

            if (!validIds.Any())
            {
                return Json(new
                {
                    success = false,
                    message = "Your cart is empty. Please add a course before checking out."
                });
            }

            var now = DateTime.UtcNow;
            var existingChallenge = HttpContext.Session.GetPaymentOtpChallenge();
            if (existingChallenge != null
                && string.Equals(existingChallenge.StudentId, student.StudentId, StringComparison.Ordinal)
                && string.Equals(existingChallenge.Email, normalizedEmail, StringComparison.Ordinal))
            {
                var elapsed = now - existingChallenge.CreatedAtUtc;
                if (elapsed < TimeSpan.FromSeconds(PaymentOtpResendCooldownSeconds))
                {
                    var remainingSeconds = (int)Math.Ceiling(PaymentOtpResendCooldownSeconds - elapsed.TotalSeconds);
                    return Json(new
                    {
                        success = false,
                        retryAfterSeconds = remainingSeconds,
                        message = $"A verification code was just sent. Please wait {remainingSeconds} seconds before requesting a new one."
                    });
                }
            }

            var finalTotal = checkoutPage.SubTotal;
            if (!string.IsNullOrWhiteSpace(couponCode))
            {
                var couponResult = await _checkoutService.ValidateCouponAsync(couponCode, validIds);
                if (!couponResult.IsValid)
                {
                    return Json(new
                    {
                        success = false,
                        message = couponResult.Message
                    });
                }
                finalTotal = couponResult.FinalTotal;
            }

            var otpCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString("D6");
            var sent = await _emailService.SendPaymentOtpEmailAsync(
                toEmail: targetEmail,
                recipientName: student.FullName,
                otpCode: otpCode,
                totalAmount: finalTotal,
                currency: "USD",
                courseCount: validIds.Count,
                expiryMinutes: PaymentOtpExpiryMinutes);

            if (!sent)
            {
                _logger.LogWarning("Failed to send payment OTP email to {Email} for student {StudentId}.", targetEmail, student.StudentId);
                return Json(new
                {
                    success = false,
                    message = "We couldn't send the verification email right now. Please verify the email configuration or try again."
                });
            }

            var challenge = new PaymentOtpChallenge
            {
                StudentId = student.StudentId,
                Email = normalizedEmail,
                CodeHash = PaymentOtpSessionExtensions.HashOtpCode(student.StudentId, normalizedEmail, otpCode),
                CourseIdsSignature = PaymentOtpSessionExtensions.BuildCourseIdsSignature(validIds),
                CreatedAtUtc = now,
                ExpiresAtUtc = now.AddMinutes(PaymentOtpExpiryMinutes),
                FailedAttempts = 0
            };

            HttpContext.Session.SavePaymentOtpChallenge(challenge);

            return Json(new
            {
                success = true,
                email = targetEmail,
                expiryMinutes = PaymentOtpExpiryMinutes,
                cooldownSeconds = PaymentOtpResendCooldownSeconds,
                message = $"We sent a 6-digit verification code to {targetEmail}."
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Process([FromForm] CheckoutRequestDto request)
        {
            var isAjax = Request.Headers["X-Requested-With"] == "XMLHttpRequest";
            IActionResult FailCheckout(string message, bool requireNewOtp = false)
            {
                if (isAjax)
                    return Json(new { success = false, requireNewOtp, message });

                TempData["ErrorMessage"] = message;
                return RedirectToAction(nameof(Index));
            }

            var student = await GetCurrentStudentAsync();
            if (student == null) return Forbid();

            var sessionIds = HttpContext.Session.GetCartCourseIds();
            if (request.CourseIds == null || !request.CourseIds.Any())
            {
                request.CourseIds = sessionIds;
            }

            var challenge = HttpContext.Session.GetPaymentOtpChallenge();
            if (challenge == null || !string.Equals(challenge.StudentId, student.StudentId, StringComparison.Ordinal))
            {
                return FailCheckout("Please request an email verification code before completing payment.", requireNewOtp: true);
            }

            if (DateTime.UtcNow > challenge.ExpiresAtUtc)
            {
                HttpContext.Session.ClearPaymentOtpChallenge();
                return FailCheckout("Your verification code has expired. Please request a new code.", requireNewOtp: true);
            }

            if (challenge.FailedAttempts >= PaymentOtpMaxAttempts)
            {
                HttpContext.Session.ClearPaymentOtpChallenge();
                return FailCheckout("Too many incorrect verification attempts. Please request a new code.", requireNewOtp: true);
            }

            var submittedEmail = (request.VerificationEmail ?? string.Empty).Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(submittedEmail) || !string.Equals(submittedEmail, challenge.Email, StringComparison.Ordinal))
            {
                return FailCheckout("The verification email changed after the code was sent. Please request a new code.", requireNewOtp: true);
            }

            var currentCartSignature = PaymentOtpSessionExtensions.BuildCourseIdsSignature(request.CourseIds);
            if (!string.Equals(currentCartSignature, challenge.CourseIdsSignature, StringComparison.Ordinal))
            {
                HttpContext.Session.ClearPaymentOtpChallenge();
                return FailCheckout("Your cart items changed after the verification code was sent. Please request a new code.", requireNewOtp: true);
            }

            var submittedOtp = (request.OtpCode ?? string.Empty).Trim();
            if (!PaymentOtpSessionExtensions.VerifyOtpHash(challenge.CodeHash, student.StudentId, challenge.Email, submittedOtp))
            {
                challenge.FailedAttempts++;
                var remainingAttempts = PaymentOtpMaxAttempts - challenge.FailedAttempts;

                if (remainingAttempts <= 0)
                {
                    HttpContext.Session.ClearPaymentOtpChallenge();
                    return FailCheckout("Too many incorrect verification attempts. Please request a new code.", requireNewOtp: true);
                }

                HttpContext.Session.SavePaymentOtpChallenge(challenge);
                return FailCheckout($"Invalid verification code. You have {remainingAttempts} {(remainingAttempts == 1 ? "attempt" : "attempts")} remaining.");
            }

            request.StudentId = student.StudentId;
            request.PaymentProvider = "Simulated Card (OTP Verified)";

            try
            {
                var summary = await _checkoutService.ProcessCheckoutAsync(request);
                HttpContext.Session.ClearCart();
                HttpContext.Session.ClearPaymentOtpChallenge();

                // Notify student by email with a direct View Course link (never fail checkout if email fails)
                try
                {
                    var recipientEmail = !string.IsNullOrWhiteSpace(request.VerificationEmail)
                        ? request.VerificationEmail.Trim()
                        : student.Email;

                    if (!string.IsNullOrWhiteSpace(recipientEmail))
                    {
                        var viewCourseUrl = request.CourseIds.Count == 1
                            ? Url.Action("ContinueLecture", "Student", new { courseId = request.CourseIds[0] }, Request.Scheme)
                            : Url.Action("MyCourses", "Student", null, Request.Scheme);

                        await _emailService.SendCourseEnrolledEmailAsync(
                            toEmail: recipientEmail,
                            studentName: student.FullName,
                            courseTitles: summary.CourseTitles,
                            viewCourseUrl: viewCourseUrl ?? $"{Request.Scheme}://{Request.Host}/Student/MyCourses");
                    }
                }
                catch (Exception emailEx)
                {
                    _logger.LogWarning(emailEx, "Enrollment succeeded for order {OrderId}, but sending enrollment notification email failed.", summary.OrderId);
                }

                var redirectUrl = Url.Action(nameof(Confirmation), new { orderId = summary.OrderId });
                if (isAjax)
                    return Json(new { success = true, redirectUrl });

                return RedirectToAction(nameof(Confirmation), new { orderId = summary.OrderId });
            }
            catch (DuplicatePurchaseException ex)
            {
                return FailCheckout(ex.Message);
            }
            catch (InvalidCouponException ex)
            {
                return FailCheckout(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return FailCheckout(ex.Message);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Confirmation(string orderId)
        {
            var student = await GetCurrentStudentAsync();
            if (student == null) return Forbid();

            var summary = await _checkoutService.GetOrderConfirmationAsync(orderId, student.StudentId);
            if (summary == null) return NotFound();

            return View(summary);
        }
    }
}
