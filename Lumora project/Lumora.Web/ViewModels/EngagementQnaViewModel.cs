using Lumora.Core.DTOs.Engagement;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Lumora.Web.ViewModels
{
    public class EngagementQnaViewModel
    {
        public List<EngagementThreadDto> Threads { get; set; } = new();
        public List<EngagementQuizAttemptDto> RecentAttempts { get; set; } = new();
        public List<SelectListItem> Courses { get; set; } = new();
        public int UnansweredCount { get; set; }
        public int TotalThreads { get; set; }
        public bool OnlyUnanswered { get; set; }
    }
}
