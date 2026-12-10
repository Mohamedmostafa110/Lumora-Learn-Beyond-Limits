using Lumora.Core.DTOs.Ai;

namespace Lumora.Core.Services.Interfaces
{
    public interface IAiService
    {
        Task<AiChatResultDto> AskAboutLessonAsync(string transcript, string studentQuestion, CancellationToken cancellationToken = default);
        Task<AiChatResultDto> AskPlatformSupportAsync(string platformContext, string visitorQuestion, CancellationToken cancellationToken = default);
    }
}
