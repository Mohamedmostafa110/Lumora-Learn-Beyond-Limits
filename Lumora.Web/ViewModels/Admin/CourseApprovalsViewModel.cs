using Lumora.Core.DTOs.Admin;

namespace Lumora.Web.ViewModels.Admin;

public class CourseApprovalsViewModel
{
    public int PendingCount { get; set; }
    public IReadOnlyList<PendingCourseReviewDto> PendingCourses { get; set; } = [];
    public PendingCourseReviewDto? SelectedCourse { get; set; }
    public IReadOnlyList<HistoricalApprovalEventDto> HistoricalEvents { get; set; } = [];
}