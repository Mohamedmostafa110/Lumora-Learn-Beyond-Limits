namespace Lumora.DTOs.Courses
{
    public class CourseCardDto
    {
        public string CourseId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? CourseImageUrl { get; set; }
        public string InstructorName { get; set; } = string.Empty;
        public Difficulty Difficulty { get; set; }
        public decimal Price { get; set; }
        public decimal Discount { get; set; }
        public decimal FinalPrice => Math.Max(0, Price - Discount);
        public double AverageRating { get; set; }
        public int TotalReviews { get; set; }
        public int LessonsCount { get; set; }
        public int EnrolledCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<string> CategoryIds { get; set; } = new();
        public List<string> Categories { get; set; } = new();
        public List<string> Tags { get; set; } = new();
    }

    public class CatalogCategoryFilterDto
    {
        public string CategoryId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int PublishedCoursesCount { get; set; }
    }

    public class CourseDetailDto : CourseCardDto
    {
        public string? Description { get; set; }
        public string? PreviewVideoUrl { get; set; }
        public int InstructorCoursesCount { get; set; }
        public int InstructorStudentsCount { get; set; }
        public double InstructorAverageRating { get; set; }
        public bool IsCurrentStudentEnrolled { get; set; }
        public bool HasCurrentStudentReviewed { get; set; }
        public int? CurrentStudentRating { get; set; }
        public string? CurrentStudentReviewBody { get; set; }
        public Dictionary<int, int> RatingBreakdownPercents { get; set; } = new();
        public List<CourseReviewDto> Reviews { get; set; } = new();
        public List<SectionDetailDto> Sections { get; set; } = new();
    }

    public class CourseReviewDto
    {
        public string ReviewId { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public int Rating { get; set; }
        public string? Body { get; set; }
        public DateTime CreatedAt { get; set; }
        public int HelpfulCount { get; set; }
        public int NotHelpfulCount { get; set; }
    }

    public class SectionDetailDto
    {
        public string SectionId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int SortOrder { get; set; }
        public List<LessonSummaryDto> Lessons { get; set; } = new();
    }

    public class LessonSummaryDto
    {
        public string LessonId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int SortOrder { get; set; }
        public bool IsCompleted { get; set; }
        public bool HasVideo { get; set; }
    }
}
