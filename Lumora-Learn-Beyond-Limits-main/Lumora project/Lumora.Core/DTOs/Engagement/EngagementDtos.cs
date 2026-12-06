using System;
using System.Collections.Generic;

namespace Lumora.Core.DTOs.Engagement
{
    public class EngagementCourseListItemDto
    {
        public string CourseId { get; set; } = null!;
        public string Title { get; set; } = null!;
        public int StudentCount { get; set; }
    }

    public class EngagementAnswerDto
    {
        public string AnswerId { get; set; } = null!;
        public string Body { get; set; } = null!;
        public string InstructorName { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
    }

    public class EngagementThreadDto
    {
        public string QuestionThreadId { get; set; } = null!;
        public string StudentName { get; set; } = null!;
        public string StudentInitials { get; set; } = null!;
        public string CourseTitle { get; set; } = null!;
        public string Body { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public string CreatedAtDisplay { get; set; } = null!;
        public bool IsAnswered { get; set; }
        public List<EngagementAnswerDto> Answers { get; set; } = new();
    }

    public class EngagementQuizAttemptDto
    {
        public string QuizAttemptId { get; set; } = null!;
        public string StudentName { get; set; } = null!;
        public string QuizTitle { get; set; } = null!;
        public decimal Score { get; set; }
        public bool IsPassed { get; set; }
        public DateTime AttemptedAt { get; set; }
    }

    public class EngagementDashboardDto
    {
        public List<EngagementThreadDto> Threads { get; set; } = new();
        public List<EngagementQuizAttemptDto> RecentAttempts { get; set; } = new();
        public List<EngagementCourseListItemDto> Courses { get; set; } = new();
        public int UnansweredCount { get; set; }
        public int TotalThreads { get; set; }
    }

    public class AnswerFormDto
    {
        public string QuestionThreadId { get; set; } = null!;
        public string Body { get; set; } = null!;
    }

    public class AnnouncementFormDto
    {
        public string CourseId { get; set; } = null!;
        public string Title { get; set; } = null!;
        public string Body { get; set; } = null!;
        public bool SendEmail { get; set; }
    }
}
