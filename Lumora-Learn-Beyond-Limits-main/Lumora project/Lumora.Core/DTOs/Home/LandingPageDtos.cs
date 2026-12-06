using Lumora.Models.Enums;

namespace Lumora.DTOs.Home
{
    public class LandingPageDto
    {
        public int TotalStudents { get; set; }
        public int TotalInstructors { get; set; }
        public int TotalPublishedCourses { get; set; }
        public int TotalCertificates { get; set; }
        public double CompletionRatePercent { get; set; }

        public LandingCourseDto? HeroCourse { get; set; }
        public List<LandingCourseDto> FeaturedCourses { get; set; } = new();
        public List<LandingCategoryDto> Categories { get; set; } = new();
        public List<LandingInstructorDto> TopInstructors { get; set; } = new();
        public List<string> SampleCertificateCodes { get; set; } = new();
    }

    public class LandingCourseDto
    {
        public string CourseId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? CourseImageUrl { get; set; }
        public string InstructorName { get; set; } = string.Empty;
        public Difficulty Difficulty { get; set; }
        public decimal Price { get; set; }
        public decimal Discount { get; set; }
        public decimal FinalPrice => Math.Max(0, Price - Discount);
        public double AverageRating { get; set; }
        public int TotalReviews { get; set; }
        public int EnrolledCount { get; set; }
        public int LessonsCount { get; set; }
        public double CompletionRatePercent { get; set; }
        public bool IsBestseller { get; set; }
        public List<string> CategoryIds { get; set; } = new();
        public List<string> CategoryNames { get; set; } = new();
    }

    public class LandingCategoryDto
    {
        public string CategoryId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int PublishedCoursesCount { get; set; }
    }

    public class LandingInstructorDto
    {
        public string InstructorId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public int PublishedCoursesCount { get; set; }
        public int TotalStudents { get; set; }
        public double AverageRating { get; set; }
    }
}
