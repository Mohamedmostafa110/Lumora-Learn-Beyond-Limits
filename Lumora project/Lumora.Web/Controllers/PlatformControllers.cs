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
    }

    [AllowAnonymous]
    public class CatalogController : Controller
    {
        private readonly ICourseCatalogService _catalogService;

        public CatalogController(ICourseCatalogService catalogService)
        {
            _catalogService = catalogService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? categoryId, Difficulty? difficulty, string? searchTerm)
        {
            var courses = await _catalogService.GetCatalogCoursesAsync(categoryId, difficulty, searchTerm);
            return View(courses);
        }

        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            var course = await _catalogService.GetCourseDetailsAsync(id);
            if (course == null) return NotFound();
            return View(course);
        }
    }

    [Authorize(Roles = PlatformRoles.Student)]
    public class CheckoutController : Controller
    {
        private readonly ICheckoutService _checkoutService;
        private readonly ICourseCatalogService _catalogService;
        private readonly IUnitOfWork _unitOfWork;

        public CheckoutController(
            ICheckoutService checkoutService,
            ICourseCatalogService catalogService,
            IUnitOfWork unitOfWork)
        {
            _checkoutService = checkoutService;
            _catalogService = catalogService;
            _unitOfWork = unitOfWork;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? courseId)
        {
            CourseDetailDto? course = null;
            if (!string.IsNullOrEmpty(courseId))
            {
                course = await _catalogService.GetCourseDetailsAsync(courseId);
            }
            return View(course);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Process([FromForm] CheckoutRequestDto request)
        {
            var userId = User.GetUserId();
            var student = string.IsNullOrEmpty(userId)
                ? null
                : await _unitOfWork.Students.FirstOrDefaultAsync(s => s.UserId == userId);

            if (student == null)
            {
                return Forbid();
            }

            request.StudentId = student.StudentId;

            try
            {
                var summary = await _checkoutService.ProcessCheckoutAsync(request);
                return RedirectToAction("Confirmation", new { orderId = summary.OrderId });
            }
            catch (DuplicatePurchaseException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction("Index", "Catalog");
            }
            catch (InvalidCouponException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction("Index", "Catalog");
            }
        }

        [HttpGet]
        public IActionResult Confirmation(string orderId)
        {
            ViewBag.OrderId = orderId;
            return View();
        }
    }



    [Authorize(Roles = PlatformRoles.Student)]
    public class StudentController : Controller
    {
        private readonly IDashboardService _dashboard;
        private readonly IStudentPortalService _studentPortal;
        private readonly IStudentLearningService _studentLearning;
        private readonly IUnitOfWork _unitOfWork;

        public StudentController(
            IDashboardService dashboard,
            IStudentPortalService studentPortal,
            IStudentLearningService studentLearning,
            IUnitOfWork unitOfWork)
        {
            _dashboard = dashboard;
            _studentPortal = studentPortal;
            _studentLearning = studentLearning;
            _unitOfWork = unitOfWork;
        }

        private async Task<Lumora.Models.Student?> GetCurrentStudentAsync()
        {
            var userId = User.GetUserId();

            if (string.IsNullOrEmpty(userId))
                return null;

            return await _unitOfWork.Students
                .FirstOrDefaultAsync(s => s.UserId == userId);
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var student = await GetCurrentStudentAsync();

            if (student == null)
                return Forbid();

            var model = await _dashboard.GetStudentDashboardAsync(student.StudentId);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> MyCourses()
        {
            var student = await GetCurrentStudentAsync();

            if (student == null)
                return Forbid();

            var courses = await _studentPortal.GetMyCoursesAsync(student.StudentId);

            return View(courses);
        }

        [HttpGet]
        public async Task<IActionResult> ContinueLecture(
            string? courseId,
            string? lessonId)
        {
            if (string.IsNullOrWhiteSpace(courseId))
                return RedirectToAction(nameof(MyCourses));

            var student = await GetCurrentStudentAsync();

            if (student == null)
                return Forbid();

            var model = await _studentLearning.GetCoursePlayerAsync(
                student.StudentId,
                courseId,
                lessonId);

            if (model == null)
                return NotFound();

            return View("CoursePlayer", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddNote(
            string courseId,
            string lessonId,
            string content)
        {
            var student = await GetCurrentStudentAsync();

            if (student == null)
                return Forbid();

            var result = await _studentLearning.AddNoteAsync(
                student.StudentId,
                courseId,
                lessonId,
                content);

            TempData[result ? "Success" : "Error"] = result
                ? "Your note was saved successfully."
                : "Could not save your note.";

            return RedirectToAction(nameof(ContinueLecture), new
            {
                courseId,
                lessonId
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddBookmark(
            string courseId,
            string lessonId,
            int position)
        {
            var student = await GetCurrentStudentAsync();

            if (student == null)
                return Forbid();

            var result = await _studentLearning.AddBookmarkAsync(
                student.StudentId,
                courseId,
                lessonId,
                position);

            TempData[result ? "Success" : "Error"] = result
                ? "Bookmark saved successfully."
                : "Could not save bookmark.";

            return RedirectToAction(nameof(ContinueLecture), new
            {
                courseId,
                lessonId
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkLessonComplete(
            string courseId,
            string lessonId)
        {
            var student = await GetCurrentStudentAsync();

            if (student == null)
                return Forbid();

            var result = await _studentLearning.MarkLessonCompleteAsync(
                student.StudentId,
                courseId,
                lessonId);

            TempData[result ? "Success" : "Error"] = result
                ? "Lesson marked as completed."
                : "Could not update lesson progress.";

            return RedirectToAction(nameof(ContinueLecture), new
            {
                courseId,
                lessonId
            });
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
        public async Task<IActionResult> CourseBuilder(CourseBuilderViewModel vm)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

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
                TempData["Success"] = "Draft saved successfully.";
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
        public async Task<IActionResult> UploadMedia(string CourseId, string LessonId, IFormFile file)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null) return Forbid();

            try
            {
                if (file == null || file.Length == 0)
                    throw new ArgumentException("Choose a video file first.");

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
        public async Task<IActionResult> Dashboard()
        {
            ViewBag.PendingCourses = await _approvalService.GetPendingApprovalCoursesAsync();
            ViewBag.TotalOrders = await _unitOfWork.Orders.CountAsync();
            return View();
        }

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
        public async Task<IActionResult> CourseApprovals()
        {
            ViewBag.PendingCourses = await _approvalService.GetPendingApprovalCoursesAsync();
            return View();
        }

        [HttpGet]
        public IActionResult TaxonomyAndCoupons()
        {
            return View();
        }

        [HttpGet]
        public IActionResult UsersManagement()
        {
            return View();
        }
    }
}
