using Lumora.Core.DTOs.Ai;

namespace Lumora.Core.Services.Interfaces
{
    public interface ILessonAiChatService
    {
        Task<AiChatResultDto> AskAboutLessonAsync(
            string lessonId,
            string question,
            string userId,
            bool isAdmin,
            bool isInstructor,
            bool isStudent,
            CancellationToken cancellationToken = default);
    }
}
