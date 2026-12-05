using Lumora.Models;

namespace Lumora.Repositories.Interfaces
{
    public interface IEngagementRepository : IGenericRepository<QuestionThread>
    {
        Task<IReadOnlyList<QuestionThread>> GetThreadsByInstructorAsync(string instructorId);
        Task<QuestionThread?> GetThreadWithCourseAsync(string threadId);
        Task<IReadOnlyList<QuizAttempt>> GetRecentAttemptsByInstructorAsync(string instructorId, int take);
    }
}
