using Lumora.Common.Constants;
using Lumora.Extensions;
using Lumora.Repositories.Interfaces;
using Lumora.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lumora.Controllers
{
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
}
