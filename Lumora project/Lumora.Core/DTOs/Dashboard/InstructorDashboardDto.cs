using Lumora.Models.Enums;

namespace Lumora.Core.DTOs.Dashboard
{
    public class InstructorDashboardDto
    {
        public string InstructorName { get; set; } = string.Empty;

        // KPIs
        public decimal TotalPayouts { get; set; }
        public decimal? RevenueGrowthPercent { get; set; }
        public int EnrolledStudents { get; set; }
        public int NewEnrollmentsThisWeek { get; set; }
        public decimal AverageRating { get; set; }
        public int TotalReviews { get; set; }
        public int PendingQuestions { get; set; }

        // Chart
        public List<InstructorMonthlyDataDto> MonthlyData { get; set; } = new();

        // Courses table
        public List<InstructorDashboardCourseDto> Courses { get; set; } = new();
    }

    public class InstructorMonthlyDataDto
    {
        public string Month { get; set; } = string.Empty;
        public decimal Revenue { get; set; }
        public int Enrollments { get; set; }
    }

    public class InstructorDashboardCourseDto
    {
        public string CourseId { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public string? CourseImageUrl { get; set; }
        public string Category { get; set; } = string.Empty;
        public int Enrollments { get; set; }
        public decimal Revenue { get; set; }
        public CourseStatus Status { get; set; }
        public int LessonsCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
