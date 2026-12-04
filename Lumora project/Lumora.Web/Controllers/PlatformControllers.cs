using Lumora.Common.Exceptions;
using Lumora.Core.DTOs.Engagement;
using Lumora.Core.DTOs.MediaQuizzes;
using Lumora.Core.Services.Interfaces;
using Lumora.DTOs.Orders;
using Lumora.Repositories.Interfaces;
using Lumora.Services.Interfaces;
using Lumora.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Lumora.Controllers
{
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

    public class CheckoutController : Controller
    {
        private readonly ICheckoutService _checkoutService;

        public CheckoutController(ICheckoutService checkoutService)
        {
            _checkoutService = checkoutService;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Process([FromForm] CheckoutRequestDto request)
        {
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
        public IActionResult Confirmation(int orderId)
        {
            ViewBag.OrderId = orderId;
            return View();
        }
    }

    public class StudentController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;

        public StudentController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard(string studentId = "1")
        {
            var enrollments = await _unitOfWork.Enrollments.GetStudentEnrollmentsWithProgressAsync(studentId);
            var certificates = await _unitOfWork.Certificates.GetCertificatesByStudentAsync(studentId);
            ViewBag.Certificates = certificates;
            return View(enrollments);
        }
    }

    public class InstructorController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICourseBuilderService _courseBuilderService;
        private readonly IMediaQuizService _mediaQuizService;
        private readonly IEngagementService _engagementService;

        public InstructorController(IUnitOfWork unitOfWork , ICourseBuilderService _courseBuilderService, IMediaQuizService mediaQuizService, IEngagementService engagementService)
        {
            _unitOfWork = unitOfWork;
            this._courseBuilderService = _courseBuilderService;
            _mediaQuizService = mediaQuizService;
            _engagementService = engagementService;
        }
       

        [HttpGet]
        public async Task<IActionResult> Dashboard(string instructorId = "")
        {
            var courses = await _unitOfWork.Courses.GetCoursesByInstructorAsync(instructorId);
            return View(courses);
        }


        #region Habiba 
        private string CurrentInstructorId => "5cff5d2d-321e-456d-8ae2-31cf48685bb0";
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
            var vm = new CourseBuilderViewModel();
            if (!string.IsNullOrEmpty(CourseId))
            {
                var course = await _courseBuilderService.GetCourseAsync(CourseId, CurrentInstructorId);
                if (course == null) return NotFound();
                vm.Course = course;
            }
           await CategoriesDropdownsAsync(vm);
            return View(vm);
        }
        [HttpPost]
        public async Task<IActionResult> CourseBuilder(CourseBuilderViewModel vm )
        {
            if (!ModelState.IsValid)
            {
               await CategoriesDropdownsAsync(vm);
                return View(vm);
            }
            try
            {
                string CourseId;
                if (string.IsNullOrEmpty(vm.Course.CourseId)) // course is not created
                {
                    CourseId = await _courseBuilderService.CreateDraftAsync(vm.Course , CurrentInstructorId);
                }
                else // course is created already so you need to update it
                {
                    await _courseBuilderService.UpdateDraftAsync(vm.Course, CurrentInstructorId);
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
        public async Task<IActionResult> AddSection(string CourseId , string title )
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                TempData["Error"] = "Section title is required.";
            }
            else
            {
                try
                {
                    await _courseBuilderService.AddSectionAsync(CourseId, title, CurrentInstructorId);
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
            if (string.IsNullOrEmpty(title))
            {
                TempData["Error"] = "Section Title is Required";
            }
            else
            {
                try
                {
                    await _courseBuilderService.UpdateSectionTitleAsync(SectionId, title, CurrentInstructorId);
                }
                catch (Exception ex)
                {
                    TempData["Error"] = ex.Message;
                }
            }
            return RedirectToAction(nameof(CourseBuilder), new { CourseId });
        }
        [HttpPost]
        public async Task<IActionResult> AddLesson(string CourseId, string SectionId , string title)
        {
            if (string.IsNullOrEmpty(title))
            {
                TempData["Error"] = "Lesson Title is Required";
            }
            else
            {
                try
                {
                    await _courseBuilderService.AddLessonAsync(SectionId, title, CurrentInstructorId);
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
            try
            {
                await _courseBuilderService.SubmitForReviewAsync(CourseId, CurrentInstructorId);
                TempData["Success"] = "Course submitted for admin review.";
            }catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(CourseBuilder), new { CourseId });
        }
        [HttpGet]
        public async Task<IActionResult> EngagementQna(string? filter)
        {
            var onlyUnanswered = string.Equals(filter, "unanswered", StringComparison.OrdinalIgnoreCase);
            var data = await _engagementService.GetDashboardAsync(CurrentInstructorId, onlyUnanswered);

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
            try
            {
                await _engagementService.PostAnswerAsync(dto, CurrentInstructorId);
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
            try
            {
                await _engagementService.BroadcastAnnouncementAsync(dto, CurrentInstructorId);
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
            var vm = new MediaAndQuizBuilderViewModel();
            var courses = await _mediaQuizService.GetInstructorCoursesAsync(CurrentInstructorId);
            vm.Courses = courses
                .Select(c => new SelectListItem(c.Title, c.CourseId))
                .ToList();

            var selectedCourseId = string.IsNullOrEmpty(CourseId)
                ? courses.FirstOrDefault()?.CourseId
                : CourseId;

            if (!string.IsNullOrEmpty(selectedCourseId))
            {
                vm.SelectedCourseId = selectedCourseId;
                vm.Course = await _mediaQuizService.GetBuilderDataAsync(selectedCourseId, CurrentInstructorId);
            }

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> AddQuiz(QuizFormDto dto)
        {
            try
            {
                await _mediaQuizService.AddQuizAsync(dto, CurrentInstructorId);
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
            try
            {
                await _mediaQuizService.UpdateQuizAsync(dto, CurrentInstructorId);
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
            try
            {
                await _mediaQuizService.DeleteQuizAsync(quizId, CurrentInstructorId);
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
            try
            {
                NormalizeCorrectOption(dto);
                await _mediaQuizService.AddQuestionAsync(dto, CurrentInstructorId);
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
            try
            {
                NormalizeCorrectOption(dto);
                await _mediaQuizService.UpdateQuestionAsync(dto, CurrentInstructorId);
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
            try
            {
                await _mediaQuizService.DeleteQuestionAsync(questionId, CurrentInstructorId);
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
            try
            {
                if (file == null || file.Length == 0)
                    throw new ArgumentException("Choose a video file first.");

                using var stream = file.OpenReadStream();
                await _mediaQuizService.AddMediaAsync(LessonId, file.FileName, file.ContentType, file.Length, stream, CurrentInstructorId);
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
            try
            {
                await _mediaQuizService.DeleteMediaAsync(mediaAssetId, CurrentInstructorId);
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
      #endregion
    }
        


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
        public async Task<IActionResult> ApproveCourse(string adminId, string courseId)
        {
            await _approvalService.ApproveCourseAsync(adminId, courseId);
            return RedirectToAction(nameof(Dashboard));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectCourse(string adminId, string courseId, string feedback)
        {
            await _approvalService.RejectCourseAsync(adminId, courseId, feedback);
            return RedirectToAction(nameof(Dashboard));
        }
    }
}
