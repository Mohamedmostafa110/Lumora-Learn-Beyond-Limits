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
            // Sequential awaits are required because a single scoped AppDbContext is not thread-safe.
            var totalStudents         = await _unitOfWork.Students.CountAsync();
            var totalInstructors      = await _unitOfWork.Instructors.CountAsync();
            var totalEnrollments      = await _unitOfWork.Enrollments.CountAsync();
            var certificatesIssued    = await _unitOfWork.Certificates.CountAsync();
            var pendingApprovalCount  = await _unitOfWork.Courses.CountAsync(c => c.Status == CourseStatus.PendingApproval);
            var totalPublishedCourses = await _unitOfWork.Courses.CountAsync(c => c.Status == CourseStatus.Published);

            var recentOrders          = await _unitOfWork.Orders.GetRecentOrdersAsync(take: 10);
            var topCourses            = await _unitOfWork.Courses.GetTopCoursesByEnrollmentAsync(take: 5);
            var recentEnrollments     = await _unitOfWork.Enrollments.GetRecentEnrollmentsAsync(take: 10);
            var monthlyRevenue        = await _unitOfWork.Orders.GetMonthlyRevenueAsync(months: 6);
            var totalRevenue          = await _unitOfWork.Orders.GetTotalRevenueAsync();

            return new DashboardDto
            {
                TotalStudents         = totalStudents,
                TotalInstructors      = totalInstructors,
                TotalEnrollments      = totalEnrollments,
                CertificatesIssued    = certificatesIssued,
                PendingApprovalCount  = pendingApprovalCount,
                TotalPublishedCourses = totalPublishedCourses,
                TotalRevenue          = totalRevenue,
                RecentOrders          = recentOrders,
                TopCourses            = topCourses,
                RecentEnrollments     = recentEnrollments,
                MonthlyRevenue        = monthlyRevenue,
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

            var thisMonth = paidItems.Where(oi => oi.Order.CreatedAt >= monthStart).Sum(oi => oi.PriceAtPurchase);
            var lastMonth = paidItems
                .Where(oi => oi.Order.CreatedAt >= monthStart.AddMonths(-1) && oi.Order.CreatedAt < monthStart)
                .Sum(oi => oi.PriceAtPurchase);
            decimal? growth = lastMonth > 0 ? Math.Round((thisMonth - lastMonth) / lastMonth * 100, 1) : null;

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
                        CourseImageUrl = c.CourseImageUrl,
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

        public async Task DeleteDraftCourseAsync(string courseId, string instructorId)
        {
            var course = await _unitOfWork.Courses.GetCourseForDeletionAsync(courseId)
                ?? throw new InvalidOperationException("Course not found.");

            if (!string.Equals(course.InstructorId, instructorId, StringComparison.Ordinal))
                throw new UnauthorizedAccessException("You are not authorized to delete this course.");

            if (course.Status != CourseStatus.Draft)
                throw new InvalidOperationException("Only draft courses can be deleted.");

            if (course.Enrollments.Any() || course.OrderItems.Any())
                throw new InvalidOperationException("This course already has enrollments or orders.");

            var mediaAssets = course.Lessons.SelectMany(l => l.MediaAssets).ToList();
            if (mediaAssets.Any())
                _unitOfWork.Repository<MediaAsset>().DeleteRange(mediaAssets);

            var questions = course.Quizzes.SelectMany(q => q.Questions).ToList();
            var options = questions.SelectMany(q => q.Options).ToList();
            if (options.Any())
                _unitOfWork.Repository<QuestionOption>().DeleteRange(options);
            if (questions.Any())
                _unitOfWork.Repository<Question>().DeleteRange(questions);

            if (course.ApprovalEvents.Any())
                _unitOfWork.Repository<ApprovalEvent>().DeleteRange(course.ApprovalEvents);

            if (course.Announcements.Any())
                _unitOfWork.Repository<Announcement>().DeleteRange(course.Announcements);

            _unitOfWork.Repository<Lesson>().DeleteRange(course.Lessons);
            _unitOfWork.Repository<Quiz>().DeleteRange(course.Quizzes);
            _unitOfWork.Repository<Section>().DeleteRange(course.Sections);
            _unitOfWork.Repository<CourseCategory>().DeleteRange(course.CourseCategories);
            _unitOfWork.Repository<CourseTag>().DeleteRange(course.CourseTags);
            _unitOfWork.Courses.Delete(course);

            await _unitOfWork.CompleteAsync();
        }
    }
}
