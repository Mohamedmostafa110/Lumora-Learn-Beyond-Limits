
namespace Lumora.DTOs.Student
{
    public class StudentCoursePlayerDto
    {
        public string CourseId { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;

        public string LessonId { get; set; } = string.Empty;
        public string LessonTitle { get; set; } = string.Empty;
        public string SectionTitle { get; set; } = string.Empty;

        public string? VideoUrl { get; set; }

        public bool IsCompleted { get; set; }

        public List<StudentLessonItemDto> Lessons { get; set; } = new();
        public List<StudentNoteDto> Notes { get; set; } = new();
        public List<StudentBookmarkDto> Bookmarks { get; set; } = new();

        public string? PreviousLessonId { get; set; }
        public string? NextLessonId { get; set; }
    }

    public class StudentLessonItemDto
    {
        public string LessonId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string SectionTitle { get; set; } = string.Empty;
        public bool IsCompleted { get; set; }
    }

    public class StudentNoteDto
    {
        public string NoteId { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class StudentBookmarkDto
    {
        public string BookmarkId { get; set; } = string.Empty;
        public int Position { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
