using Lumora.Core.DTOs.Engagement;

namespace Lumora.Core.Services.Interfaces
{
    public interface IEngagementService
    {
        Task<EngagementDashboardDto> GetDashboardAsync(string instructorId, bool onlyUnanswered);
        Task PostAnswerAsync(AnswerFormDto dto, string instructorId);
        Task BroadcastAnnouncementAsync(AnnouncementFormDto dto, string instructorId);
    }
}
