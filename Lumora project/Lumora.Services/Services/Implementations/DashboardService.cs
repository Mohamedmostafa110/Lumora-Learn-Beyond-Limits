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
    }
}
