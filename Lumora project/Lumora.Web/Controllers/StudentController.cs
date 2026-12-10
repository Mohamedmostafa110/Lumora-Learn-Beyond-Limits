using Lumora.Common.Constants;
using Lumora.DTOs.Quizzes;
using Lumora.Extensions;
using Lumora.Models.Enums;
using Lumora.Repositories.Interfaces;
using Lumora.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lumora.Web.Controllers
{
    [Authorize(Roles = PlatformRoles.Student)]
    public class StudentController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDashboardService _dashboard;
        private readonly IStudentPortalService _studentPortal;
        private readonly IStudentLearningService _studentLearning;
        private readonly IQuizService _quizService;

        public StudentController(
            IUnitOfWork unitOfWork,
            IDashboardService dashboard,
            IStudentPortalService studentPortal,
            IStudentLearningService studentLearning,
            IQuizService quizService)
        {
            _unitOfWork = unitOfWork;
            _dashboard = dashboard;
            _studentPortal = studentPortal;
            _studentLearning = studentLearning;
            _quizService = quizService;
        }

        private async Task<string?> GetStudentIdAsync()
        {
            var userId = User.GetUserId();
            if (string.IsNullOrEmpty(userId))
                return null;

            var student = await _unitOfWork.Students
                .FirstOrDefaultAsync(s => s.UserId == userId);

            return student?.StudentId;
        }

        private async Task<bool> IsEnrolledAsync(string studentId, string courseId)
        {
            var enrollments = await _unitOfWork.Enrollments.FindAsync(
                e => e.StudentId == studentId && e.CourseId == courseId);

            return enrollments.Any(e => e.Status != EnrollmentStatus.Cancelled);
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var studentId = await GetStudentIdAsync();
            if (studentId == null)
                return Forbid();

            var model = await _dashboard.GetStudentDashboardAsync(studentId);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> MyCourses()
        {
            var studentId = await GetStudentIdAsync();
            if (studentId == null)
                return Forbid();

            var courses = await _studentPortal.GetMyCoursesAsync(studentId);
            return View(courses);
        }

        [HttpGet]
        public async Task<IActionResult> ContinueLecture(string? courseId, string? lessonId)
        {
            if (string.IsNullOrWhiteSpace(courseId))
                return RedirectToAction(nameof(MyCourses));

            var studentId = await GetStudentIdAsync();
            if (studentId == null)
                return Forbid();

            var model = await _studentLearning.GetCoursePlayerAsync(studentId, courseId, lessonId);
            if (model == null)
                return NotFound();

            return View("CoursePlayer", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddNote(string courseId, string lessonId, string content)
        {
            var studentId = await GetStudentIdAsync();
            if (studentId == null)
                return Forbid();

            var result = await _studentLearning.AddNoteAsync(studentId, courseId, lessonId, content);

            TempData[result ? "Success" : "Error"] = result
                ? "Your note was saved successfully."
                : "Could not save your note.";

            return RedirectToAction(nameof(ContinueLecture), new { courseId, lessonId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddBookmark(string courseId, string lessonId, int position)
        {
            var studentId = await GetStudentIdAsync();
            if (studentId == null)
                return Forbid();

            var result = await _studentLearning.AddBookmarkAsync(studentId, courseId, lessonId, position);

            TempData[result ? "Success" : "Error"] = result
                ? "Bookmark saved successfully."
                : "Could not save bookmark.";

            return RedirectToAction(nameof(ContinueLecture), new { courseId, lessonId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkLessonComplete(string courseId, string lessonId)
        {
            var studentId = await GetStudentIdAsync();
            if (studentId == null)
                return Forbid();

            var result = await _studentLearning.MarkLessonCompleteAsync(studentId, courseId, lessonId);

            TempData[result ? "Success" : "Error"] = result
                ? "Lesson marked as completed."
                : "Could not update lesson progress.";

            return RedirectToAction(nameof(ContinueLecture), new { courseId, lessonId });
        }

        [HttpGet]
        public Task<IActionResult> Quizzes() => MyQuizzes();

        // GET: /Student/MyQuizzes
        [HttpGet]
        public async Task<IActionResult> MyQuizzes()
        {
            var studentId = await GetStudentIdAsync();
            if (studentId == null)
                return Forbid();

            var enrollments = await _unitOfWork.Enrollments
                .FindAsync(e => e.StudentId == studentId);

            var model = new List<StudentQuizCardViewModel>();

            foreach (var enrollment in enrollments.Where(e => e.Status != EnrollmentStatus.Cancelled))
            {
                var course = await _unitOfWork.MediaQuizzes
                    .GetCourseWithMediaAndQuizzesAsync(enrollment.CourseId);

                if (course == null)
                    continue;

                foreach (var section in course.Sections.OrderBy(s => s.SortOrder))
                {
                    foreach (var quiz in section.Quizzes)
                    {
                        var attempts = await _unitOfWork.QuizAttempts
                            .FindAsync(a => a.StudentId == studentId && a.QuizId == quiz.QuizId);

                        model.Add(new StudentQuizCardViewModel
                        {
                            QuizId = quiz.QuizId,
                            Title = quiz.Title,
                            CourseTitle = course.Title,
                            SectionTitle = section.Title,
                            PassingScore = quiz.PassingScore,
                            AttemptsCount = attempts.Count,
                            BestScore = attempts.Count > 0 ? attempts.Max(a => a.Score) : null,
                            IsPassed = attempts.Any(a => a.IsPassed)
                        });
                    }
                }
            }

            return View("MyQuizzes", model.OrderBy(x => x.CourseTitle).ToList());
        }

        // GET: /Student/TakeQuiz/id
        [HttpGet]
        public async Task<IActionResult> TakeQuiz(string id)
        {
            var studentId = await GetStudentIdAsync();
            if (studentId == null)
                return Forbid();

            var quiz = await _unitOfWork.MediaQuizzes.GetQuizWithQuestionsAsync(id);
            if (quiz == null)
                return NotFound();

            if (!await IsEnrolledAsync(studentId, quiz.CourseId))
                return Forbid();

            var model = new TakeQuizViewModel
            {
                QuizId = quiz.QuizId,
                Title = quiz.Title,
                PassingScore = quiz.PassingScore,
                Questions = quiz.Questions
                    .OrderBy(q => q.SortOrder)
                    .Select(q => new StudentQuestionViewModel
                    {
                        QuestionId = q.QuestionId,
                        Prompt = q.Prompt,
                        Type = q.Type.ToString(),
                        Points = q.Points,
                        Options = q.Options
                            .OrderBy(o => o.SortOrder)
                            .Select(o => new StudentOptionViewModel
                            {
                                Id = o.QuestionOptionId,
                                Text = o.Text
                            }).ToList()
                    }).ToList()
            };

            return View(model);
        }

        // POST: /Student/SubmitQuiz
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitQuiz(QuizSubmissionDto submission)
        {
            var studentId = await GetStudentIdAsync();
            if (studentId == null)
                return Forbid();

            if (string.IsNullOrWhiteSpace(submission.QuizId))
                return BadRequest("Invalid quiz.");

            var quiz = await _unitOfWork.MediaQuizzes.GetQuizWithQuestionsAsync(submission.QuizId);
            if (quiz == null)
                return NotFound();

            if (!await IsEnrolledAsync(studentId, quiz.CourseId))
                return Forbid();

            try
            {
                var result = await _quizService.SubmitQuizAttemptAsync(studentId, submission);

                var model = new QuizResultViewModel
                {
                    QuizTitle = quiz.Title,
                    Score = result.Score,
                    PassingScore = result.PassingScore,
                    IsPassed = result.IsPassed,
                    Feedback = result.Feedback
                };

                return View("QuizResult", model);
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError("", ex.Message);
                return RedirectToAction(nameof(TakeQuiz), new { id = submission.QuizId });
            }
        }

        // GET: /Student/QuizHistory
        [HttpGet]
        public async Task<IActionResult> QuizHistory()
        {
            var studentId = await GetStudentIdAsync();
            if (studentId == null)
                return Forbid();

            var attempts = await _unitOfWork.QuizAttempts
                .FindAsync(a => a.StudentId == studentId);

            var model = new List<QuizHistoryViewModel>();

            foreach (var attempt in attempts.OrderByDescending(a => a.AttemptedAt))
            {
                var quiz = await _unitOfWork.Quizzes.GetByIdAsync(attempt.QuizId);

                model.Add(new QuizHistoryViewModel
                {
                    QuizTitle = quiz?.Title ?? "Quiz",
                    QuizId = attempt.QuizId,
                    Score = attempt.Score,
                    IsPassed = attempt.IsPassed,
                    AttemptedAt = attempt.AttemptedAt
                });
            }

            return View(model);
        }

        [HttpGet]
        public Task<IActionResult> Certificates() => MyCertificates();

        // GET: /Student/MyCertificates
        [HttpGet]
        public async Task<IActionResult> MyCertificates()
        {
            var studentId = await GetStudentIdAsync();
            if (studentId == null)
                return Forbid();

            var certificates = await _unitOfWork.Certificates
                .GetCertificatesByStudentAsync(studentId);

            var model = certificates.Select(c => new StudentCertificateViewModel
            {
                CertificateId = c.CertificateId,
                CourseTitle = c.Course?.Title ?? "Course",
                IssuedAt = c.IssuedAt,
                VerificationId = c.VerificationId,
                PdfReference = c.PdfReference
            }).ToList();

            return View("MyCertificates", model);
        }

        // GET: /Student/CertificateDetails/id
        [HttpGet]
        public async Task<IActionResult> CertificateDetails(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return BadRequest();

            var studentId = await GetStudentIdAsync();
            if (studentId == null)
                return Forbid();

            var certificates = await _unitOfWork.Certificates
                .GetCertificatesByStudentAsync(studentId);

            var certificate = certificates.FirstOrDefault(c => c.CertificateId == id);
            if (certificate == null)
                return NotFound();

            var model = new StudentCertificateViewModel
            {
                CertificateId = certificate.CertificateId,
                CourseTitle = certificate.Course?.Title ?? "Course",
                IssuedAt = certificate.IssuedAt,
                VerificationId = certificate.VerificationId,
                PdfReference = certificate.PdfReference
            };

            return View(model);
        }
    }

    public class StudentQuizCardViewModel
    {
        public string QuizId { get; set; } = "";
        public string Title { get; set; } = "";
        public string CourseTitle { get; set; } = "";
        public string SectionTitle { get; set; } = "";
        public decimal PassingScore { get; set; }
        public int AttemptsCount { get; set; }
        public decimal? BestScore { get; set; }
        public bool IsPassed { get; set; }
    }

    public class TakeQuizViewModel
    {
        public string QuizId { get; set; } = "";
        public string Title { get; set; } = "";
        public decimal PassingScore { get; set; }
        public List<StudentQuestionViewModel> Questions { get; set; } = new();
    }

    public class StudentQuestionViewModel
    {
        public string QuestionId { get; set; } = "";
        public string Prompt { get; set; } = "";
        public string Type { get; set; } = "";
        public decimal Points { get; set; }
        public List<StudentOptionViewModel> Options { get; set; } = new();
    }

    public class StudentOptionViewModel
    {
        public string Id { get; set; } = "";
        public string Text { get; set; } = "";
    }

    public class QuizResultViewModel
    {
        public string QuizTitle { get; set; } = "";
        public decimal Score { get; set; }
        public decimal PassingScore { get; set; }
        public bool IsPassed { get; set; }
        public List<QuestionFeedbackDto> Feedback { get; set; } = new();
    }

    public class QuizHistoryViewModel
    {
        public string QuizTitle { get; set; } = "";
        public string QuizId { get; set; } = "";
        public decimal Score { get; set; }
        public bool IsPassed { get; set; }
        public DateTime AttemptedAt { get; set; }
    }

    public class StudentCertificateViewModel
    {
        public string CertificateId { get; set; } = "";
        public string CourseTitle { get; set; } = "";
        public DateTime IssuedAt { get; set; }
        public string VerificationId { get; set; } = "";
        public string PdfReference { get; set; } = "";
    }
}
