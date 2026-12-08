using Lumora.Common.Constants;
using Lumora.Common.Exceptions;
using Lumora.Core.DTOs.Engagement;
using Lumora.Core.DTOs.MediaQuizzes;
using Lumora.Core.Services.Interfaces;
using Lumora.DTOs.Courses;
using Lumora.DTOs.Orders;
using Lumora.Extensions;
using Lumora.Repositories.Interfaces;
using Lumora.Services.Interfaces;
using Lumora.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Lumora.Controllers
{
    [AllowAnonymous]
    public class VerificationController : Controller
    {
        private readonly ICertificateVerificationService _verificationService;

        public VerificationController(ICertificateVerificationService verificationService)
        {
            _verificationService = verificationService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return View();
            }

            var result = await _verificationService.VerifyCertificateAsync(code);
            return View(result);
        }

        [HttpGet]
        public async Task<IActionResult> DownloadPdf(string? code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return BadRequest("Certificate verification code is required.");

            var pdfBytes = await _verificationService.GenerateCertificatePdfAsync(code);
            if (pdfBytes == null || pdfBytes.Length == 0)
                return NotFound();

            var safeFileName = $"Lumora-Certificate-{code.Trim()}.pdf";
            return File(pdfBytes, "application/pdf", safeFileName);
        }
    }

    public class CatalogController : Controller
    {
        private readonly ICourseCatalogService _catalogService;
        private readonly IUnitOfWork _unitOfWork;

        public CatalogController(ICourseCatalogService catalogService, IUnitOfWork unitOfWork)
        {
            _catalogService = catalogService;
            _unitOfWork = unitOfWork;
        }

        private async Task<string?> GetCurrentStudentIdAsync()
        {
            if (User.Identity?.IsAuthenticated != true || !User.IsInRole(PlatformRoles.Student))
                return null;

            var userId = User.GetUserId();
            if (string.IsNullOrWhiteSpace(userId))
                return null;

            var student = await _unitOfWork.Students.FirstOrDefaultAsync(s => s.UserId == userId);
            return student?.StudentId;
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Index(string? categoryId, Difficulty? difficulty, string? searchTerm)
        {
            var courses = await _catalogService.GetCatalogCoursesAsync(null, difficulty, searchTerm);
            var categories = await _catalogService.GetCatalogCategoriesAsync();

            ViewBag.Categories = categories;
            ViewBag.SelectedCategoryId = categoryId;
            return View(courses);
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            var studentId = await GetCurrentStudentIdAsync();
            var course = await _catalogService.GetCourseDetailsAsync(id, studentId);
            if (course == null) return NotFound();
            return View(course);
        }

        [HttpPost]
        [Authorize(Roles = PlatformRoles.Student)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitReview(string courseId, int rating, string? body)
        {
            var studentId = await GetCurrentStudentIdAsync();
            if (studentId == null) return Forbid();

            var (success, message) = await _catalogService.SubmitReviewAsync(studentId, courseId, rating, body);
            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
            return RedirectToAction(nameof(Details), new { id = courseId });
        }

        [HttpPost]
        [Authorize(Roles = PlatformRoles.Student)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VoteReview(string courseId, string reviewId, bool helpful)
        {
            var studentId = await GetCurrentStudentIdAsync();
            if (studentId == null) return Forbid();

            var (success, helpfulCount, notHelpfulCount) = await _catalogService.VoteReviewAsync(studentId, reviewId, helpful);
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(new { success, helpfulCount, notHelpfulCount });
            }

            return RedirectToAction(nameof(Details), new { id = courseId });
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart(string courseId, string? returnUrl)
        {
            var isAjax = Request.Headers["X-Requested-With"] == "XMLHttpRequest";
            if (User.Identity?.IsAuthenticated == true && !User.IsInRole(PlatformRoles.Student))
            {
                const string roleMsg = "Shopping cart is only available for student accounts.";
                if (isAjax) return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = roleMsg });
                TempData["ErrorMessage"] = roleMsg;
                return RedirectToAction(nameof(Details), new { id = courseId });
            }

            var course = string.IsNullOrWhiteSpace(courseId)
                ? null
                : await _unitOfWork.Courses.GetByIdAsync(courseId);

            if (course == null || course.Status != CourseStatus.Published)
            {
                if (isAjax) return NotFound(new { success = false, message = "Course not found." });
                TempData["ErrorMessage"] = "Course not found.";
                return RedirectToAction(nameof(Index));
            }

            var studentId = await GetCurrentStudentIdAsync();
            if (studentId != null && await _unitOfWork.Enrollments.IsStudentEnrolledAsync(studentId, courseId))
            {
                const string enrolledMsg = "You are already enrolled in this course.";
                if (isAjax)
                    return Json(new { success = false, alreadyEnrolled = true, cartCount = HttpContext.Session.GetCartCount(), message = enrolledMsg });

                TempData["ErrorMessage"] = enrolledMsg;
                return RedirectToAction(nameof(Details), new { id = courseId });
            }

            var (added, count) = HttpContext.Session.AddCartCourseId(courseId);
            var msg = added ? $"'{course.Title}' added to your cart." : $"'{course.Title}' is already in your cart.";

            if (isAjax)
                return Json(new { success = true, added, cartCount = count, message = msg });

            TempData["SuccessMessage"] = msg;
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction(nameof(Details), new { id = courseId });
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RemoveFromCart(string courseId, string? returnUrl)
        {
            var count = HttpContext.Session.RemoveCartCourseId(courseId);
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(new { success = true, cartCount = count });

            TempData["SuccessMessage"] = "Course removed from cart.";
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Checkout");
        }
    }

    [Authorize(Roles = PlatformRoles.Student)]
    public class CheckoutController : Controller
    {
        private readonly ICheckoutService _checkoutService;
        private readonly IUnitOfWork _unitOfWork;

        public CheckoutController(
            ICheckoutService checkoutService,
            IUnitOfWork unitOfWork)
        {
            _checkoutService = checkoutService;
            _unitOfWork = unitOfWork;
        }

        private async Task<string?> GetCurrentStudentIdAsync()
        {
            var userId = User.GetUserId();
            if (string.IsNullOrEmpty(userId))
                return null;

            var student = await _unitOfWork.Students.FirstOrDefaultAsync(s => s.UserId == userId);
            return student?.StudentId;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? courseId)
        {
            var studentId = await GetCurrentStudentIdAsync();
            if (studentId == null) return Forbid();

            if (!string.IsNullOrWhiteSpace(courseId))
            {
                HttpContext.Session.AddCartCourseId(courseId);
            }

            var cartIds = HttpContext.Session.GetCartCourseIds();
            var model = await _checkoutService.GetCheckoutPageAsync(studentId, cartIds);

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
            var studentId = await GetCurrentStudentIdAsync();
            if (studentId == null) return Forbid();

            var cartIds = HttpContext.Session.GetCartCourseIds();
            var checkoutPage = await _checkoutService.GetCheckoutPageAsync(studentId, cartIds);
            var validIds = checkoutPage.Items.Select(i => i.CourseId).ToList();

            var result = await _checkoutService.ValidateCouponAsync(couponCode ?? string.Empty, validIds);
            return Json(result);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Process([FromForm] CheckoutRequestDto request)
        {
            var studentId = await GetCurrentStudentIdAsync();
            if (studentId == null) return Forbid();

            var sessionIds = HttpContext.Session.GetCartCourseIds();
            if (request.CourseIds == null || !request.CourseIds.Any())
            {
                request.CourseIds = sessionIds;
            }

            request.StudentId = studentId;
            request.PaymentProvider = "Simulated Card (Test Mode)";

            try
            {
                var summary = await _checkoutService.ProcessCheckoutAsync(request);
                HttpContext.Session.ClearCart();
                return RedirectToAction(nameof(Confirmation), new { orderId = summary.OrderId });
            }
            catch (DuplicatePurchaseException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidCouponException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> Confirmation(string orderId)
        {
            var studentId = await GetCurrentStudentIdAsync();
            if (studentId == null) return Forbid();

            var summary = await _checkoutService.GetOrderConfirmationAsync(orderId, studentId);
            if (summary == null) return NotFound();

            return View(summary);
        }
    }



    [Authorize(Roles = PlatformRoles.Instructor)]
    public class InstructorController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDashboardService _dashboard;
        private readonly ICourseBuilderService _courseBuilderService;
        private readonly IMediaQuizService _mediaQuizService;
        private readonly IEngagementService _engagementService;

        public InstructorController(
            IUnitOfWork unitOfWork,
            IDashboardService dashboard,
            ICourseBuilderService courseBuilderService,
            IMediaQuizService mediaQuizService,
            IEngagementService engagementService)
        {
            _unitOfWork = unitOfWork;
            _dashboard = dashboard;
            _courseBuilderService = courseBuilderService;
            _mediaQuizService = mediaQuizService;
            _engagementService = engagementService;
        }

        private async Task<string?> GetCurrentInstructorIdAsync()
        {
            var userId = User.GetUserId();
            if (string.IsNullOrEmpty(userId))
                return null;

            var instructor = await _unitOfWork.Instructors
                .FirstOrDefaultAsync(i => i.UserId == userId);

            return instructor?.InstructorId;
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null)
            {
                return Forbid();
            }

            var model = await _dashboard.GetInstructorDashboardAsync(instructorId);
            return View(model);
        }

        private async Task CategoriesDropdownsAsync(CourseBuilderViewModel vm)
        {
            var categories = await _unitOfWork.Categories.GetAllAsync();
            vm.Categories = categories
                .Select(c => new SelectListItem(c.Name, c.CategoryId))
                .ToList();
        }

        [HttpGet]
        public async Task<IActionResult> CourseBuilder(string? CourseId)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            var vm = new CourseBuilderViewModel();
            if (!string.IsNullOrEmpty(CourseId))
            {
                var course = await _courseBuilderService.GetCourseAsync(CourseId, instructorId);
                if (course == null) return NotFound();
                vm.Course = course;
            }
            await CategoriesDropdownsAsync(vm);
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> CourseBuilder(CourseBuilderViewModel vm, IFormFile? coverImage)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            var hasCover = coverImage != null && coverImage.Length > 0;
            if (hasCover)
            {
                if (coverImage!.Length > 5 * 1024 * 1024)
                    ModelState.AddModelError(string.Empty, "Cover image must be 5 MB or smaller.");
                else if (!coverImage.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                    ModelState.AddModelError(string.Empty, "Only image files are allowed for the course cover.");
            }

            if (!ModelState.IsValid)
            {
                await CategoriesDropdownsAsync(vm);
                return View(vm);
            }
            try
            {
                string CourseId;
                if (string.IsNullOrEmpty(vm.Course.CourseId))
                {
                    CourseId = await _courseBuilderService.CreateDraftAsync(vm.Course, instructorId);
                }
                else
                {
                    await _courseBuilderService.UpdateDraftAsync(vm.Course, instructorId);
                    CourseId = vm.Course.CourseId;
                }

                if (hasCover)
                {
                    using var stream = coverImage!.OpenReadStream();
                    await _courseBuilderService.UploadCourseImageAsync(CourseId, coverImage.FileName, stream, instructorId);
                }

                TempData["Success"] = hasCover ? "Draft and cover image saved successfully." : "Draft saved successfully.";
                return RedirectToAction(nameof(CourseBuilder), new { CourseId });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                await CategoriesDropdownsAsync(vm);
                return View(vm);
            }
        }

        [HttpPost]
        public async Task<IActionResult> AddSection(string CourseId, string title)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            if (string.IsNullOrWhiteSpace(title))
            {
                TempData["Error"] = "Section title is required.";
            }
            else
            {
                try
                {
                    await _courseBuilderService.AddSectionAsync(CourseId, title, instructorId);
                }
                catch (Exception ex)
                {
                    TempData["Error"] = ex.Message;
                }
            }
            return RedirectToAction(nameof(CourseBuilder), new { CourseId });
        }

        [HttpPost]
        public async Task<IActionResult> EditSectionTitle(string CourseId, string SectionId, string title)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            if (string.IsNullOrEmpty(title))
            {
                TempData["Error"] = "Section Title is Required";
            }
            else
            {
                try
                {
                    await _courseBuilderService.UpdateSectionTitleAsync(SectionId, title, instructorId);
                }
                catch (Exception ex)
                {
                    TempData["Error"] = ex.Message;
                }
            }
            return RedirectToAction(nameof(CourseBuilder), new { CourseId });
        }

        [HttpPost]
        public async Task<IActionResult> AddLesson(string CourseId, string SectionId, string title)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            if (string.IsNullOrEmpty(title))
            {
                TempData["Error"] = "Lesson Title is Required";
            }
            else
            {
                try
                {
                    await _courseBuilderService.AddLessonAsync(SectionId, title, instructorId);
                }
                catch (Exception ex)
                {
                    TempData["Error"] = ex.Message;
                }
            }
            return RedirectToAction(nameof(CourseBuilder), new { CourseId });
        }

        [HttpPost]
        public async Task<IActionResult> EditLessonTitle(string CourseId, string LessonId, string title)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            if (string.IsNullOrWhiteSpace(title))
            {
                TempData["Error"] = "Lesson Title is Required";
            }
            else
            {
                try
                {
                    await _courseBuilderService.UpdateLessonTitleAsync(LessonId, title, instructorId);
                    TempData["Success"] = "Lesson title updated.";
                }
                catch (Exception ex)
                {
                    TempData["Error"] = ex.Message;
                }
            }
            return RedirectToAction(nameof(CourseBuilder), new { CourseId });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteLesson(string CourseId, string LessonId)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            try
            {
                await _courseBuilderService.DeleteLessonAsync(LessonId, instructorId);
                TempData["Success"] = "Lesson deleted successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(CourseBuilder), new { CourseId });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteSection(string CourseId, string SectionId)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            try
            {
                await _courseBuilderService.DeleteSectionAsync(SectionId, instructorId);
                TempData["Success"] = "Section deleted successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(CourseBuilder), new { CourseId });
        }

        [HttpPost]
        public async Task<IActionResult> UploadCourseImage(string CourseId, IFormFile image)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            if (image == null || image.Length == 0)
            {
                TempData["Error"] = "Choose a cover image first.";
            }
            else if (image.Length > 5 * 1024 * 1024)
            {
                TempData["Error"] = "Cover image must be 5 MB or smaller.";
            }
            else if (!image.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Only image files are allowed.";
            }
            else
            {
                try
                {
                    using var stream = image.OpenReadStream();
                    await _courseBuilderService.UploadCourseImageAsync(CourseId, image.FileName, stream, instructorId);
                    TempData["Success"] = "Course cover updated successfully.";
                }
                catch (Exception ex)
                {
                    TempData["Error"] = ex.Message;
                }
            }
            return RedirectToAction(nameof(CourseBuilder), new { CourseId });
        }

        [HttpPost]
        public async Task<IActionResult> SubmitForReview(string CourseId)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            try
            {
                await _courseBuilderService.SubmitForReviewAsync(CourseId, instructorId);
                TempData["Success"] = "Course submitted for admin review.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(CourseBuilder), new { CourseId });
        }

        [HttpGet]
        public async Task<IActionResult> EngagementQna(string? filter)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            var onlyUnanswered = string.Equals(filter, "unanswered", StringComparison.OrdinalIgnoreCase);
            var data = await _engagementService.GetDashboardAsync(instructorId, onlyUnanswered);

            var vm = new EngagementQnaViewModel
            {
                Threads = data.Threads,
                RecentAttempts = data.RecentAttempts,
                UnansweredCount = data.UnansweredCount,
                TotalThreads = data.TotalThreads,
                OnlyUnanswered = onlyUnanswered,
                Courses = data.Courses
                    .Select(c => new SelectListItem($"{c.Title} ({c.StudentCount} Students)", c.CourseId))
                    .ToList()
            };

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> PostAnswer(AnswerFormDto dto)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            try
            {
                await _engagementService.PostAnswerAsync(dto, instructorId);
                TempData["Success"] = "Answer posted to student thread.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(EngagementQna));
        }

        [HttpPost]
        public async Task<IActionResult> BroadcastAnnouncement(AnnouncementFormDto dto)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            try
            {
                await _engagementService.BroadcastAnnouncementAsync(dto, instructorId);
                TempData["Success"] = "Announcement broadcasted to enrolled students.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(EngagementQna));
        }

        [HttpGet]
        public async Task<IActionResult> MediaAndQuizBuilder(string? CourseId)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            var vm = new MediaAndQuizBuilderViewModel();
            var courses = await _mediaQuizService.GetInstructorCoursesAsync(instructorId);
            vm.Courses = courses
                .Select(c => new SelectListItem(c.Title, c.CourseId))
                .ToList();

            var selectedCourseId = string.IsNullOrEmpty(CourseId)
                ? courses.FirstOrDefault()?.CourseId
                : CourseId;

            if (!string.IsNullOrEmpty(selectedCourseId))
            {
                vm.SelectedCourseId = selectedCourseId;
                vm.Course = await _mediaQuizService.GetBuilderDataAsync(selectedCourseId, instructorId);
            }

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> AddQuiz(QuizFormDto dto)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            try
            {
                await _mediaQuizService.AddQuizAsync(dto, instructorId);
                TempData["Success"] = "Quiz added successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(MediaAndQuizBuilder), new { CourseId = dto.CourseId });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateQuiz(QuizFormDto dto)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            try
            {
                await _mediaQuizService.UpdateQuizAsync(dto, instructorId);
                TempData["Success"] = "Quiz updated successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(MediaAndQuizBuilder), new { CourseId = dto.CourseId });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteQuiz(string quizId, string courseId)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            try
            {
                await _mediaQuizService.DeleteQuizAsync(quizId, instructorId);
                TempData["Success"] = "Quiz deleted successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(MediaAndQuizBuilder), new { CourseId = courseId });
        }

        [HttpPost]
        public async Task<IActionResult> AddQuestion(QuestionFormDto dto)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            try
            {
                NormalizeCorrectOption(dto);
                await _mediaQuizService.AddQuestionAsync(dto, instructorId);
                TempData["Success"] = "Question added successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(MediaAndQuizBuilder), new { CourseId = dto.CourseId });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateQuestion(QuestionFormDto dto)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            try
            {
                NormalizeCorrectOption(dto);
                await _mediaQuizService.UpdateQuestionAsync(dto, instructorId);
                TempData["Success"] = "Question updated successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(MediaAndQuizBuilder), new { CourseId = dto.CourseId });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteQuestion(string questionId, string courseId)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            try
            {
                await _mediaQuizService.DeleteQuestionAsync(questionId, instructorId);
                TempData["Success"] = "Question deleted successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(MediaAndQuizBuilder), new { CourseId = courseId });
        }

        [HttpPost]
        [RequestSizeLimit(104_857_600)]
        [RequestFormLimits(MultipartBodyLengthLimit = 104_857_600)]
        public async Task<IActionResult> UploadMedia(string CourseId, string LessonId, IFormFile file)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            try
            {
                if (file == null || file.Length == 0)
                    throw new ArgumentException("Choose a video file first.");

                const long maxCloudinaryVideoBytes = 104_857_600; // 100 MB
                if (file.Length > maxCloudinaryVideoBytes)
                    throw new ArgumentException("Video file exceeds the 100 MB limit.");

                using var stream = file.OpenReadStream();
                await _mediaQuizService.AddMediaAsync(LessonId, file.FileName, file.ContentType, file.Length, stream, instructorId);
                TempData["Success"] = "Media uploaded successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(MediaAndQuizBuilder), new { CourseId });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteMedia(string mediaAssetId, string courseId)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            try
            {
                await _mediaQuizService.DeleteMediaAsync(mediaAssetId, instructorId);
                TempData["Success"] = "Media deleted successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(MediaAndQuizBuilder), new { CourseId = courseId });
        }

        private static void NormalizeCorrectOption(QuestionFormDto dto)
        {
            if (dto.CorrectOptionIndex != null) return;
            if (string.IsNullOrWhiteSpace(dto.newQCorrect)) return;

            if (int.TryParse(dto.newQCorrect, out var index))
            {
                dto.CorrectOptionIndex = index;
                return;
            }

            dto.CorrectOptionIndex = dto.newQCorrect.Trim().ToLower() switch
            {
                "a" => 0,
                "b" => 1,
                "c" => 2,
                "d" => 3,
                _ => null
            };
        }
    }
        


    [Authorize(Roles = PlatformRoles.Admin)]
    public class AdminController : Controller
    {
        private readonly IAdminApprovalService _approvalService;
        private readonly IUnitOfWork _unitOfWork;

        public AdminController(IAdminApprovalService approvalService, IUnitOfWork unitOfWork)
        {
            _approvalService = approvalService;
            _unitOfWork = unitOfWork;
        }

        [HttpGet]
        public IActionResult Dashboard()
            => RedirectToAction("Index", "AdminDashboard");

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveCourse(string courseId)
        {
            var userId = User.GetUserId();
            var admin = string.IsNullOrEmpty(userId)
                ? null
                : await _unitOfWork.Admins.FirstOrDefaultAsync(a => a.UserId == userId);

            if (admin == null)
            {
                return Forbid();
            }

            await _approvalService.ApproveCourseAsync(admin.AdminId, courseId);
            return RedirectToAction(nameof(Dashboard));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectCourse(string courseId, string feedback)
        {
            var userId = User.GetUserId();
            var admin = string.IsNullOrEmpty(userId)
                ? null
                : await _unitOfWork.Admins.FirstOrDefaultAsync(a => a.UserId == userId);

            if (admin == null)
            {
                return Forbid();
            }

            await _approvalService.RejectCourseAsync(admin.AdminId, courseId, feedback);
            return RedirectToAction(nameof(Dashboard));
        }

        [HttpGet]
        public IActionResult CourseApprovals()
            => RedirectToAction("Index", "AdminCourseApprovals");

        [HttpGet]
        public IActionResult TaxonomyAndCoupons()
            => RedirectToAction("Index", "AdminTaxonomyAndCoupons");

        [HttpGet]
        public IActionResult UsersManagement()
            => RedirectToAction("Index", "AdminUsersManagement");
    }
}
