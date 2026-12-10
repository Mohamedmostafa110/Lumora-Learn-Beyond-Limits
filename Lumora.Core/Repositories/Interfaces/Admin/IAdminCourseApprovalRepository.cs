using Lumora.Core.DTOs.Admin;
using Lumora.Models.Enums;

namespace Lumora.Core.Repositories;

public interface IAdminCourseApprovalRepository
{
    Task<int> GetPendingCoursesCountAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PendingCourseReviewDto>> GetPendingCoursesAsync(
        CancellationToken cancellationToken = default);

    Task<PendingCourseReviewDto?> GetCourseForReviewByIdAsync(
        string courseId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<HistoricalApprovalEventDto>> GetHistoricalEventsAsync(
        int take = 20,
        CancellationToken cancellationToken = default);

    Task<bool> ApplyDecisionAsync(
        string courseId,
        string adminId,
        ApprovalDecision decision,
        CourseStatus newStatus,
        string? notes = null,
        CancellationToken cancellationToken = default);
    Task<string?> GetAdminIdByUserIdAsync(string userId, CancellationToken cancellationToken = default);
}