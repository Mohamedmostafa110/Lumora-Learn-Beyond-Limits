using Lumora.DTOs.Student;

namespace Lumora.Services.Interfaces
{
    public interface IStudentLearningService
    {
        Task<StudentCoursePlayerDto?> GetCoursePlayerAsync(
            string studentId,
            string courseId,
            string? lessonId = null);

        Task<bool> AddNoteAsync(
            string studentId,
            string courseId,
            string lessonId,
            string content);

        Task<bool> AddBookmarkAsync(
            string studentId,
            string courseId,
            string lessonId,
            int position);

        Task<bool> MarkLessonCompleteAsync(
            string studentId,
            string courseId,
            string lessonId);
    }
}
