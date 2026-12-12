using Lumora.Common.Constants;
using Lumora.Core.DTOs.Engagement;
using Lumora.Core.DTOs.MediaQuizzes;
using Lumora.Core.Services.Interfaces;
using Lumora.Extensions;
using Lumora.Repositories.Interfaces;
using Lumora.Services.Interfaces;
using Lumora.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Lumora.Controllers
{
    [Authorize(Roles = PlatformRoles.Instructor)]
    public class InstructorController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDashboardService _dashboard;
        private readonly ICourseBuilderService _courseBuilderService;
        private readonly IMediaQuizService _mediaQuizService;
        private readonly IEngagementService _engagementService;
        private readonly IEmailService _emailService;
        private readonly ILogger<InstructorController> _logger;

        public InstructorController(
            IUnitOfWork unitOfWork,
            IDashboardService dashboard,
            ICourseBuilderService courseBuilderService,
            IMediaQuizService mediaQuizService,
            IEngagementService engagementService,
            IEmailService emailService,
            ILogger<InstructorController> logger)
        {
            _unitOfWork = unitOfWork;
            _dashboard = dashboard;
            _courseBuilderService = courseBuilderService;
            _mediaQuizService = mediaQuizService;
            _engagementService = engagementService;
            _emailService = emailService;
            _logger = logger;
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCourse(string courseId)
        {
            var instructorId = await GetCurrentInstructorIdAsync();
            if (instructorId == null)
            {
                return Forbid();
            }

            try
            {
                await _dashboard.DeleteDraftCourseAsync(courseId, instructorId);
                TempData["Success"] = "Draft deleted successfully.";
            }
            catch (Exception ex) when (ex is InvalidOperationException or UnauthorizedAccessException)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Dashboard));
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

                // Notify administrators that a new course is awaiting approval
                try
                {
                    var course = await _unitOfWork.Courses.GetByIdAsync(CourseId);
                    var instructor = await _unitOfWork.Instructors.GetByIdAsync(instructorId);
                    var admins = await _unitOfWork.Admins.GetAllAsync();
                    var reviewUrl = Url.Action("Index", "AdminCourseApprovals", new { selectedCourseId = CourseId }, Request.Scheme)
                        ?? $"{Request.Scheme}://{Request.Host}/AdminCourseApprovals";

                    if (course != null)
                    {
                        foreach (var admin in admins.Where(a => !string.IsNullOrWhiteSpace(a.Email)))
                        {
                            await _emailService.SendCoursePendingApprovalEmailAsync(
                                toEmail: admin.Email,
                                adminName: admin.FullName,
                                instructorName: instructor?.FullName ?? User.GetFullName(),
                                courseTitle: course.Title,
                                reviewUrl: reviewUrl);
                        }
                    }
                }
                catch (Exception emailEx)
                {
                    _logger.LogWarning(emailEx, "Course {CourseId} submitted for review, but sending admin notification email failed.", CourseId);
                }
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
}
