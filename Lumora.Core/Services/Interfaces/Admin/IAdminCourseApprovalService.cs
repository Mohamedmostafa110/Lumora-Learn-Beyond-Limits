using Lumora.Core.DTOs.Admin;
using Lumora.Models.Enums;

namespace Lumora.Core.Services.Interfaces;

public interface IAdminCourseApprovalService
{
    Task<IReadOnlyList<PendingCourseReviewDto>> GetApprovalsPageAsync(
        string? selectedCourseId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<HistoricalApprovalEventDto>> GetHistoricalEventsAsync(
        int take = 20,
        CancellationToken cancellationToken = default);

    Task<bool> RecordDecisionAsync(
        string courseId,
        string adminId,
        ApprovalDecision decision,
        bool returnToDraft = false,
        string? notes = null,
        CancellationToken cancellationToken = default);
}