using Lumora.Core.DTOs.Admin;
using Lumora.Core.Repositories;
using Lumora.Core.Services.Interfaces;
using Lumora.Models.Enums;

namespace Lumora.Services;

public class AdminCourseApprovalService : IAdminCourseApprovalService
{
    private readonly IAdminCourseApprovalRepository _approvalRepository;
    private readonly IMediaQuizService _mediaQuizService;

    public AdminCourseApprovalService(
        IAdminCourseApprovalRepository approvalRepository,
        IMediaQuizService mediaQuizService)
    {
        _approvalRepository = approvalRepository;
        _mediaQuizService = mediaQuizService;
    }

    public async Task<IReadOnlyList<PendingCourseReviewDto>> GetApprovalsPageAsync(
        string? selectedCourseId = null,
        CancellationToken cancellationToken = default)
    {
        var pendingCourses = await _approvalRepository.GetPendingCoursesAsync(cancellationToken);

        foreach (var course in pendingCourses)
        {
            if (!string.IsNullOrWhiteSpace(course.SampleLessonId))
            {
                course.SampleVideo = await _mediaQuizService.GetLessonVideoAsync(course.SampleLessonId);
            }
        }

        return pendingCourses;
    }

    public Task<IReadOnlyList<HistoricalApprovalEventDto>> GetHistoricalEventsAsync(
        int take = 20,
        CancellationToken cancellationToken = default)
        => _approvalRepository.GetHistoricalEventsAsync(take, cancellationToken);

    public async Task<bool> RecordDecisionAsync(
        string courseId,
        string adminId,
        ApprovalDecision decision,
        bool returnToDraft = false,
        string? notes = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(courseId) || string.IsNullOrWhiteSpace(adminId))
            return false;

        var realAdminId = await _approvalRepository.GetAdminIdByUserIdAsync(adminId, cancellationToken);
        if (realAdminId is null)
            return false;

        var newStatus = decision == ApprovalDecision.Approved
            ? CourseStatus.Published
            : (returnToDraft ? CourseStatus.Draft : CourseStatus.Archived);

        return await _approvalRepository.ApplyDecisionAsync(
            courseId, realAdminId, decision, newStatus, notes, cancellationToken);
    }
}