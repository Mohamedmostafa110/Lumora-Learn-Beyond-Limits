using System.Text;
using Lumora.Common.Constants;
using Lumora.Data.Identity;
using Lumora.Repositories.Interfaces;
using Lumora.Services.Interfaces;
using Lumora.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;

namespace Lumora.Controllers
{
    public class AccountController : Controller
    {
        private const int ResetTokenExpiryMinutes = 30;

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmailService _emailService;
        private readonly ILogger<AccountController> _logger;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IUnitOfWork unitOfWork,
            IEmailService emailService,
            ILogger<AccountController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _unitOfWork = unitOfWork;
            _emailService = emailService;
            _logger = logger;
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser != null)
                {
                    return await RedirectToRoleDashboardAsync(currentUser, returnUrl);
                }
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var email = model.Email.Trim();
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid email address or password.");
                return View(model);
            }

            if (user.AccountStatus == AccountStatus.Suspended)
            {
                _logger.LogWarning("Suspended account {Email} attempted to sign in.", email);
                ModelState.AddModelError(string.Empty, "This account has been suspended. Please contact support.");
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                user,
                model.Password,
                isPersistent: model.RememberMe,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                _logger.LogInformation("User {Email} signed in successfully.", email);
                return await RedirectToRoleDashboardAsync(user, returnUrl);
            }

            if (result.IsLockedOut)
            {
                _logger.LogWarning("User {Email} locked out after repeated failed sign-in attempts.", email);
                ModelState.AddModelError(string.Empty, "Account temporarily locked due to repeated failed attempts. Please try again in 15 minutes.");
                return View(model);
            }

            ModelState.AddModelError(string.Empty, "Invalid email address or password.");
            return View(model);
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Register(string? role = "Student")
        {
            var normalizedRole = NormalizePublicRole(role);
            return View(new RegisterViewModel { Role = normalizedRole });
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            // Prevent privilege escalation: public registration is strictly limited to Student or Instructor.
            var assignedRole = NormalizePublicRole(model.Role);
            model.Role = assignedRole;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var email = model.Email.Trim();
            var fullName = model.FullName.Trim();

            var existingUser = await _userManager.FindByEmailAsync(email);
            if (existingUser != null)
            {
                ModelState.AddModelError(nameof(model.Email), "An account with this email address already exists.");
                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                AccountStatus = AccountStatus.Active,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(user, model.Password);
            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return View(model);
            }

            var roleResult = await _userManager.AddToRoleAsync(user, assignedRole);
            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);
                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return View(model);
            }

            try
            {
                await CreateDomainProfileAsync(user, assignedRole);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create domain profile for user {Email}. Rolling back Identity user.", email);
                await _userManager.DeleteAsync(user);
                ModelState.AddModelError(string.Empty, "Could not complete registration. Please verify your details and try again.");
                return View(model);
            }

            _logger.LogInformation("New user registered: {Email} with role {Role}.", email, assignedRole);

            var confirmationSent = await TrySendConfirmationEmailAsync(user);
            TempData["SuccessMessage"] = confirmationSent
                ? "Your account has been created! Please sign in. We also sent an optional verification email to your inbox."
                : "Your account has been created successfully! Please sign in.";

            return RedirectToAction(nameof(Login));
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> ConfirmEmail(string? userId, string? token)
        {
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
            {
                TempData["ErrorMessage"] = "Invalid email verification link.";
                return RedirectToAction(nameof(Login));
            }

            var user = await _userManager.FindByIdAsync(userId.Trim());
            if (user == null || !TryDecodeToken(token, out var decodedToken))
            {
                TempData["ErrorMessage"] = "This email verification link is invalid or has expired.";
                return RedirectToAction(nameof(Login));
            }

            if (user.EmailConfirmed)
            {
                TempData["SuccessMessage"] = "Your email address is already verified.";
                return User.Identity?.IsAuthenticated == true
                    ? RedirectToAction(nameof(ChangePassword))
                    : RedirectToAction(nameof(Login));
            }

            var result = await _userManager.ConfirmEmailAsync(user, decodedToken);
            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = "This email verification link is invalid or has expired.";
                return User.Identity?.IsAuthenticated == true
                    ? RedirectToAction(nameof(ChangePassword))
                    : RedirectToAction(nameof(Login));
            }

            var verifiedAt = DateTime.UtcNow;
            user.EmailVerifiedAt ??= verifiedAt;
            await _userManager.UpdateAsync(user);
            await SyncDomainEmailVerifiedAsync(user.Id, verifiedAt);

            _logger.LogInformation("Email verified for user {Email}.", user.Email);
            TempData["SuccessMessage"] = "Your email address has been verified successfully!";

            return User.Identity?.IsAuthenticated == true
                ? RedirectToAction(nameof(ChangePassword))
                : RedirectToAction(nameof(Login));
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("ForgotPasswordPolicy")]
        public async Task<IActionResult> ResendConfirmation()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Challenge();

            if (user.EmailConfirmed)
            {
                TempData["SuccessMessage"] = "Your email address is already verified.";
                return RedirectToAction(nameof(ChangePassword));
            }

            if (!_emailService.IsConfigured)
            {
                TempData["ErrorMessage"] = "Email service is not configured right now.";
                return RedirectToAction(nameof(ChangePassword));
            }

            var sent = await TrySendConfirmationEmailAsync(user);
            TempData[sent ? "SuccessMessage" : "ErrorMessage"] = sent
                ? $"A verification link has been sent to {user.Email}."
                : "Could not send verification email right now. Please try again later.";

            return RedirectToAction(nameof(ChangePassword));
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> ChangePassword()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Challenge();

            ViewBag.Email = user.Email;
            ViewBag.EmailConfirmed = user.EmailConfirmed;
            ViewBag.EmailServiceConfigured = _emailService.IsConfigured;
            return View(new ChangePasswordViewModel());
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Challenge();

            ViewBag.Email = user.Email;
            ViewBag.EmailConfirmed = user.EmailConfirmed;
            ViewBag.EmailServiceConfigured = _emailService.IsConfigured;

            if (!ModelState.IsValid)
                return View(model);

            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return View(model);
            }

            await _signInManager.RefreshSignInAsync(user);
            _logger.LogInformation("Password changed for user {Email}.", user.Email);
            TempData["SuccessMessage"] = "Your password has been updated successfully.";
            return RedirectToAction(nameof(ChangePassword));
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordViewModel());
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("ForgotPasswordPolicy")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (!_emailService.IsConfigured)
            {
                _logger.LogError("Cannot send password reset email because EmailSettings (ApiKey / FromEmail) are not configured.");
                ModelState.AddModelError(string.Empty, "Email service is not configured yet. Please configure Brevo EmailSettings (ApiKey and FromEmail).");
                return View(model);
            }

            var email = model.Email.Trim();
            var user = await _userManager.FindByEmailAsync(email);
            if (user != null && user.AccountStatus != AccountStatus.Suspended)
            {
                var rawToken = await _userManager.GeneratePasswordResetTokenAsync(user);
                var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(rawToken));
                var resetUrl = Url.Action(
                    nameof(ResetPassword),
                    "Account",
                    new { email = user.Email, token = encodedToken },
                    Request.Scheme);

                _logger.LogInformation("Password reset requested for {Email}.", email);

                if (!string.IsNullOrWhiteSpace(resetUrl))
                {
                    await _emailService.SendPasswordResetEmailAsync(
                        user.Email!,
                        user.FullName,
                        resetUrl,
                        ResetTokenExpiryMinutes,
                        HttpContext.RequestAborted);
                }
            }

            // Always show the same confirmation message to avoid revealing whether an email is registered.
            ViewBag.ResetSent = true;
            return View(model);
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> ResetPassword(string? email, string? token)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
            {
                TempData["ErrorMessage"] = "Invalid or incomplete password reset link. Please request a new one.";
                return RedirectToAction(nameof(ForgotPassword));
            }

            var normalizedEmail = email.Trim();
            var user = await _userManager.FindByEmailAsync(normalizedEmail);
            var isValidToken = user != null
                && user.AccountStatus != AccountStatus.Suspended
                && TryDecodeToken(token, out var decodedToken)
                && await _userManager.VerifyUserTokenAsync(
                    user,
                    _userManager.Options.Tokens.PasswordResetTokenProvider,
                    UserManager<ApplicationUser>.ResetPasswordTokenPurpose,
                    decodedToken);

            if (!isValidToken)
            {
                ViewBag.InvalidToken = true;
            }

            return View(new ResetPasswordViewModel
            {
                Email = normalizedEmail,
                Token = token
            });
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (user == null)
            {
                TempData["SuccessMessage"] = "If an account matches this email, your password has been reset. Please sign in.";
                return RedirectToAction(nameof(Login));
            }

            if (user.AccountStatus == AccountStatus.Suspended)
            {
                ModelState.AddModelError(string.Empty, "This account has been suspended. Please contact support.");
                return View(model);
            }

            if (!TryDecodeToken(model.Token, out var decodedToken))
            {
                ViewBag.InvalidToken = true;
                ModelState.AddModelError(string.Empty, "This password reset link is invalid or has expired. Please request a new one.");
                return View(model);
            }

            var result = await _userManager.ResetPasswordAsync(user, decodedToken, model.NewPassword);
            if (result.Succeeded)
            {
                if (await _userManager.IsLockedOutAsync(user))
                {
                    await _userManager.SetLockoutEndDateAsync(user, null);
                }
                await _userManager.ResetAccessFailedCountAsync(user);

                _logger.LogInformation("Password reset completed for {Email}.", user.Email);
                TempData["SuccessMessage"] = "Your password has been updated. Please sign in with your new password.";
                return RedirectToAction(nameof(Login));
            }

            foreach (var error in result.Errors)
            {
                if (string.Equals(error.Code, nameof(IdentityErrorDescriber.InvalidToken), StringComparison.Ordinal))
                {
                    ViewBag.InvalidToken = true;
                }
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            _logger.LogInformation("User signed out.");
            return RedirectToAction("Index", "Home");
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult AccessDenied(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        private static string NormalizePublicRole(string? role) =>
            string.Equals(role?.Trim(), PlatformRoles.Instructor, StringComparison.OrdinalIgnoreCase)
                ? PlatformRoles.Instructor
                : PlatformRoles.Student;

        private async Task CreateDomainProfileAsync(ApplicationUser user, string role)
        {
            if (role == PlatformRoles.Instructor)
            {
                var instructor = new Instructor
                {
                    UserId = user.Id,
                    FullName = user.FullName,
                    Email = user.Email!,
                    AccountStatus = user.AccountStatus,
                    EmailVerifiedAt = user.EmailVerifiedAt
                };
                await _unitOfWork.Instructors.AddAsync(instructor);
            }
            else
            {
                var student = new Student
                {
                    UserId = user.Id,
                    FullName = user.FullName,
                    Email = user.Email!,
                    AccountStatus = user.AccountStatus,
                    EmailVerifiedAt = user.EmailVerifiedAt,
                    CreatedAt = user.CreatedAt
                };
                await _unitOfWork.Students.AddAsync(student);
            }

            await _unitOfWork.CompleteAsync();
        }

        private async Task<IActionResult> RedirectToRoleDashboardAsync(ApplicationUser user, string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            var roles = await _userManager.GetRolesAsync(user);
            if (roles.Contains(PlatformRoles.Admin))
            {
                return RedirectToAction("Dashboard", "Admin");
            }
            if (roles.Contains(PlatformRoles.Instructor))
            {
                return RedirectToAction("Dashboard", "Instructor");
            }

            return RedirectToAction("Dashboard", "Student");
        }

        private async Task<bool> TrySendConfirmationEmailAsync(ApplicationUser user)
        {
            if (!_emailService.IsConfigured || string.IsNullOrWhiteSpace(user.Email))
                return false;

            try
            {
                var rawToken = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(rawToken));
                var confirmUrl = Url.Action(
                    nameof(ConfirmEmail),
                    "Account",
                    new { userId = user.Id, token = encodedToken },
                    Request.Scheme);

                if (string.IsNullOrWhiteSpace(confirmUrl))
                    return false;

                return await _emailService.SendEmailConfirmationAsync(
                    user.Email,
                    user.FullName,
                    confirmUrl,
                    HttpContext.RequestAborted);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Flexible email confirmation failed for {Email}; continuing normally.", user.Email);
                return false;
            }
        }

        private async Task SyncDomainEmailVerifiedAsync(string userId, DateTime verifiedAt)
        {
            var student = await _unitOfWork.Students.FirstOrDefaultAsync(s => s.UserId == userId);
            if (student != null)
            {
                student.EmailVerifiedAt ??= verifiedAt;
                _unitOfWork.Students.Update(student);
            }

            var instructor = await _unitOfWork.Instructors.FirstOrDefaultAsync(i => i.UserId == userId);
            if (instructor != null)
            {
                instructor.EmailVerifiedAt ??= verifiedAt;
                _unitOfWork.Instructors.Update(instructor);
            }

            var admin = await _unitOfWork.Admins.FirstOrDefaultAsync(a => a.UserId == userId);
            if (admin != null)
            {
                admin.EmailVerifiedAt ??= verifiedAt;
                _unitOfWork.Admins.Update(admin);
            }

            await _unitOfWork.CompleteAsync();
        }

        private static bool TryDecodeToken(string encodedToken, out string decodedToken)
        {
            try
            {
                var tokenBytes = WebEncoders.Base64UrlDecode(encodedToken);
                decodedToken = Encoding.UTF8.GetString(tokenBytes);
                return !string.IsNullOrWhiteSpace(decodedToken);
            }
            catch (FormatException)
            {
                decodedToken = string.Empty;
                return false;
            }
        }
    }
}
