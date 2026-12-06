using Lumora.Core.DTOs.MediaQuizzes;

namespace Lumora.Core.DTOs.Admin;

public class PendingCourseReviewDto
{
    public string CourseId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string InstructorName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int SectionsCount { get; set; }
    public int LessonsCount { get; set; }
    public int QuizzesCount { get; set; }
    public string? SampleLessonTitle { get; set; }
    public DateTime SubmittedAt { get; set; }
    public string? SampleLessonId { get; set; }
    public LessonVideoDto? SampleVideo { get; set; }
}

public class HistoricalApprovalEventDto
{
    public string ApprovalEventId { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string InstructorName { get; set; } = string.Empty;
    public string Decision { get; set; } = string.Empty;
    public string AuditedBy { get; set; } = string.Empty;
    public DateTime ReviewedAt { get; set; }
}