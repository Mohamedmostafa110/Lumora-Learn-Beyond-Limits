using Lumora.Core.DTOs.Dashboard;
using Lumora.DTOs.Dashboard;
using Lumora.Models;
using Lumora.Repositories.Interfaces;
using Lumora.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Lumora.Services.Implementations
{
    public class DashboardService : IDashboardService
    {
        private readonly IUnitOfWork _unitOfWork;

        public DashboardService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<DashboardDto> GetDashboardAsync()
        {
            var now = DateTime.UtcNow;
            var monthStart = new DateTime(now.Year, now.Month, 1);
            var windowStart = monthStart.AddMonths(-6);   // 7 شهور شاملة الحالي

            // كل الـ queries ورا بعض (الـ DbContext مينفعش يتشارك في أكتر من عملية في نفس الوقت)
            var totalStudents = await _unitOfWork.Students.CountAsync();
            var totalInstructors = await _unitOfWork.Instructors.CountAsync();
            var totalAdmins = await _unitOfWork.Admins.CountAsync();
            var totalCertificates = await _unitOfWork.Certificates.CountAsync();
            var categoriesCount = await _unitOfWork.Categories.CountAsync();
            var pendingCount = await _unitOfWork.Courses.CountAsync(c => c.Status == CourseStatus.PendingApproval);
            var publishedCount = await _unitOfWork.Courses.CountAsync(c => c.Status == CourseStatus.Published);

            var windowStudents = await _unitOfWork.Students.FindAsync(s => s.CreatedAt >= windowStart);
            var windowCertificates = await _unitOfWork.Certificates.FindAsync(c => c.IssuedAt >= windowStart);

            // ── Chart: آخر 7 شهور ───────────────────────────────────────────────
            var growth = Enumerable.Range(0, 7)
                .Select(i => monthStart.AddMonths(-(6 - i)))
                .Select(start =>
                {
                    var end = start.AddMonths(1);
                    return new PlatformMonthDto
                    {
                        Month = start.ToString("MMM"),
                        NewLearners = windowStudents.Count(s => s.CreatedAt >= start && s.CreatedAt < end),
                        CertificatesIssued = windowCertificates.Count(c => c.IssuedAt >= start && c.IssuedAt < end)
                    };
                })
                .ToList();

            // ── Audit events: موافقات الكورسات + الشهادات ──────────────────────
            var coursesWithEvents = await _unitOfWork.Courses.GetCoursesWithApprovalEventsAsync();
            var recentCertificates = await _unitOfWork.Certificates.GetRecentCertificatesAsync(take: 5);

            static string Short(string id) => (id.Length <= 8 ? id : id[..8]).ToUpperInvariant();

            var approvalEvents = coursesWithEvents.SelectMany(c => c.ApprovalEvents.Select(e => new AuditEventDto
            {
                Code = "APV-" + Short(c.CourseId),
                ActionType = "COURSE_" + e.Decision.ToString().ToUpperInvariant(),
                Target = c.Title,
                Actor = e.Admin?.FullName ?? "Admin",
                Timestamp = e.ReviewedAt
            }));

            var certificateEvents = recentCertificates.Select(c => new AuditEventDto
            {
                Code = c.VerificationId,
                ActionType = "CERTIFICATE_STAMPED",
                Target = $"{c.Student.FullName} · {c.Course.Title}",
                Actor = "Certificate Engine",
                Timestamp = c.IssuedAt
            });

            var auditEvents = approvalEvents
                .Concat(certificateEvents)
                .OrderByDescending(x => x.Timestamp)
                .Take(6)
                .ToList();

            return new DashboardDto
            {
                TotalStudents = totalStudents,
                TotalInstructors = totalInstructors,
                TotalAdmins = totalAdmins,
                TotalPublishedCourses = publishedCount,
                CertificatesIssued = totalCertificates,
                PendingApprovalCount = pendingCount,
                CategoriesCount = categoriesCount,
                NewLearnersThisMonth = windowStudents.Count(s => s.CreatedAt >= monthStart),
                PlatformGrowth = growth,
                AuditEvents = auditEvents
            };
        }
        public async Task<StudentDashboardDto> GetStudentDashboardAsync(string studentId)
        {
            var student = await _unitOfWork.Students.GetByIdAsync(studentId);
            var enrollments = await _unitOfWork.Enrollments.GetStudentEnrollmentsWithProgressAsync(studentId);
            var certificatesCount = await _unitOfWork.Certificates.CountAsync(c => c.StudentId == studentId);

            var courses = new List<EnrolledCourseDto>();
            var quizzes = new List<StudentQuizDto>();
            ContinueLearningDto? continueLearning = null;
            int totalLessons = 0, totalDone = 0;

            foreach (var e in enrollments.OrderByDescending(x => x.EnrolledAt))
            {
                var completedIds = e.LessonProgresses
                    .Where(p => p.IsCompleted)
                    .Select(p => p.LessonId)
                    .ToHashSet();

                var dto = new EnrolledCourseDto
                {
                    CourseId = e.CourseId,
                    Title = e.Course.Title,
                    TotalLessons = e.Course.Lessons.Count,
                    CompletedLessons = completedIds.Count
                };
                courses.Add(dto);

                totalLessons += dto.TotalLessons;
                totalDone += dto.CompletedLessons;

                if (dto.IsCompleted) continue;

                if (continueLearning is null)
                {
                    var next = e.Course.Lessons
                        .OrderBy(l => l.SortOrder)
                        .FirstOrDefault(l => !completedIds.Contains(l.LessonId));

                    continueLearning = new ContinueLearningDto
                    {
                        CourseId = e.CourseId,
                        CourseTitle = e.Course.Title,
                        NextLessonId = next?.LessonId,
                        NextLessonTitle = next?.Title,
                        ProgressPercent = dto.ProgressPercent
                    };
                }

                quizzes.AddRange(e.Course.Quizzes.Select(q => new StudentQuizDto
                {
                    QuizId = q.QuizId,
                    Title = q.Title,
                    CourseTitle = e.Course.Title,
                    PassingScore = q.PassingScore
                }));
            }

            return new StudentDashboardDto
            {
                StudentName = student?.FullName ?? "Student",
                EnrolledCount = courses.Count,
                InProgressCount = courses.Count(c => !c.IsCompleted),
                OverallCompletionPercent = totalLessons == 0 ? 0 : (int)Math.Round(totalDone * 100.0 / totalLessons),
                LessonsCompleted = totalDone,
                CertificatesCount = certificatesCount,
                ContinueLearning = continueLearning,
                Courses = courses,
                Quizzes = quizzes.Take(3).ToList()
            };

        }
        public async Task<InstructorDashboardDto> GetInstructorDashboardAsync(string instructorId)
        {
            var instructor = await _unitOfWork.Instructors.GetByIdAsync(instructorId);
            var courses = await _unitOfWork.Courses.GetInstructorCoursesWithDetailsAsync(instructorId);

            var now = DateTime.UtcNow;
            var monthStart = new DateTime(now.Year, now.Month, 1);

            var paidItems = courses
                .SelectMany(c => c.OrderItems)
                .Where(oi => oi.Order.Status == OrderStatus.Paid)
                .ToList();

            var enrollments = courses.SelectMany(c => c.Enrollments).ToList();
            var reviews = courses.SelectMany(c => c.Reviews).ToList();

            // Revenue growth (الشهر الحالي مقابل اللي قبله)
            var thisMonth = paidItems.Where(oi => oi.Order.CreatedAt >= monthStart).Sum(oi => oi.PriceAtPurchase);
            var lastMonth = paidItems
                .Where(oi => oi.Order.CreatedAt >= monthStart.AddMonths(-1) && oi.Order.CreatedAt < monthStart)
                .Sum(oi => oi.PriceAtPurchase);
            decimal? growth = lastMonth > 0 ? Math.Round((thisMonth - lastMonth) / lastMonth * 100, 1) : null;

            // آخر 6 شهور للـ chart
            var monthly = Enumerable.Range(0, 6)
                .Select(i => monthStart.AddMonths(-(5 - i)))
                .Select(start =>
                {
                    var end = start.AddMonths(1);
                    return new InstructorMonthlyDataDto
                    {
                        Month = start.ToString("MMM"),
                        Revenue = paidItems
                            .Where(oi => oi.Order.CreatedAt >= start && oi.Order.CreatedAt < end)
                            .Sum(oi => oi.PriceAtPurchase),
                        Enrollments = enrollments.Count(e => e.EnrolledAt >= start && e.EnrolledAt < end)
                    };
                })
                .ToList();

            return new InstructorDashboardDto
            {
                InstructorName = instructor?.FullName ?? "Instructor",
                TotalPayouts = paidItems.Sum(oi => oi.PriceAtPurchase),
                RevenueGrowthPercent = growth,
                EnrolledStudents = enrollments.Select(e => e.StudentId).Distinct().Count(),
                NewEnrollmentsThisWeek = enrollments.Count(e => e.EnrolledAt >= now.AddDays(-7)),
                AverageRating = reviews.Any() ? Math.Round(reviews.Average(r => (decimal)r.Rating), 2) : 0,
                TotalReviews = reviews.Count,
                PendingQuestions = courses.SelectMany(c => c.QuestionThreads).Count(t => !t.Answers.Any()),
                MonthlyData = monthly,
                Courses = courses
                    .OrderByDescending(c => c.CreatedAt)
                    .Select(c => new InstructorDashboardCourseDto
                    {
                        CourseId = c.CourseId,
                        CourseTitle = c.Title,
                        Category = c.CourseCategories.Select(cc => cc.Category.Name).FirstOrDefault() ?? "Uncategorized",
                        Enrollments = c.Enrollments.Count,
                        Revenue = c.OrderItems.Where(oi => oi.Order.Status == OrderStatus.Paid).Sum(oi => oi.PriceAtPurchase),
                        Status = c.Status,
                        LessonsCount = c.Lessons.Count,
                        CreatedAt = c.CreatedAt
                    })
                    .ToList()
            };
        }
    }
}
