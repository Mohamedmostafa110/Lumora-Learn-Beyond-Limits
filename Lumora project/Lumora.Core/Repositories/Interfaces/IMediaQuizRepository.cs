using Lumora.Models;

namespace Lumora.Repositories.Interfaces
{
    public interface IMediaQuizRepository : IGenericRepository<Course>
    {
        Task<Course?> GetCourseWithMediaAndQuizzesAsync(string courseId);
        Task<Lesson?> GetLessonWithMediaAsync(string lessonId);
        Task<Quiz?> GetQuizWithQuestionsAsync(string quizId);
    }
}
