
using System;
using System.Collections.Generic;

namespace Lumora.Web.ViewModels
{
    public class StudentEngagementViewModel
    {
        public List<StudentEngagementCourseViewModel> Courses { get; set; } = new();
        public List<StudentQuestionViewModel> Questions { get; set; } = new();
        public List<StudentAnnouncementViewModel> Announcements { get; set; } = new();
        public string? SelectedCourseId { get; set; }
    }

    public class StudentEngagementCourseViewModel
    {
        public string CourseId { get; set; } = "";
        public string CourseTitle { get; set; } = "";
    }

    public class StudentQuestionViewModel
    {
        public string QuestionThreadId { get; set; } = "";
        public string CourseTitle { get; set; } = "";
        public string Body { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public List<StudentAnswerViewModel> Answers { get; set; } = new();
    }

    public class StudentAnswerViewModel
    {
        public string Body { get; set; } = "";
        public string InstructorName { get; set; } = "";
        public DateTime CreatedAt { get; set; }
    }

    public class StudentAnnouncementViewModel
    {
        public string Title { get; set; } = "";
        public string Body { get; set; } = "";
        public string CourseTitle { get; set; } = "";
        public string InstructorName { get; set; } = "";
        public DateTime PublishedAt { get; set; }
    }
}
