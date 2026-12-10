using Lumora.Core.DTOs.Ai;

namespace Lumora.Core.Services.Interfaces
{
    public interface IPlatformSupportAiService
    {
        Task<AiChatResultDto> AskSupportAsync(string question, CancellationToken cancellationToken = default);
    }
}
