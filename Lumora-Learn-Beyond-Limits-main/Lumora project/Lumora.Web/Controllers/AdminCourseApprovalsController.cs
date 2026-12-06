using Lumora.Common.Constants;
using Lumora.Core.DTOs.MediaQuizzes;
using Lumora.Core.Services.Interfaces;
using Lumora.Models.Enums;
using Lumora.Services.Services.Implementations;
using Lumora.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Lumora.Web.Controllers;

[Authorize(Roles = PlatformRoles.Admin)]
public class AdminCourseApprovalsController : Controller
{
    private readonly IAdminCourseApprovalService _courseApprovalService;
    private readonly IMediaQuizService _mediaQuizService;

    public AdminCourseApprovalsController(
     IAdminCourseApprovalService courseApprovalService,
     IMediaQuizService mediaQuizService)
    {
        _courseApprovalService = courseApprovalService;
        _mediaQuizService = mediaQuizService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
     string? selectedCourseId = null,
     CancellationToken cancellationToken = default)
    {
        var pendingCourses = await _courseApprovalService.GetApprovalsPageAsync(selectedCourseId, cancellationToken);
        var history = await _courseApprovalService.GetHistoricalEventsAsync(20, cancellationToken);

        var selectedCourse = !string.IsNullOrWhiteSpace(selectedCourseId)
            ? pendingCourses.FirstOrDefault(c => c.CourseId == selectedCourseId) ?? pendingCourses.FirstOrDefault()
            : pendingCourses.FirstOrDefault();

        var vm = new CourseApprovalsViewModel
        {
            PendingCount = pendingCourses.Count,
            PendingCourses = pendingCourses,
            SelectedCourse = selectedCourse,
            HistoricalEvents = history
        };

        return View("~/Views/Admin/CourseApprovals.cshtml", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(string courseId, CancellationToken cancellationToken)
    {
        var adminId = GetAdminId();
        if (adminId is null) return Forbid();

        var ok = await _courseApprovalService.RecordDecisionAsync(
            courseId, adminId, ApprovalDecision.Approved,
            returnToDraft: false, notes: null, cancellationToken);

        SetResult(ok, "Course approved and published to the public catalog.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestChanges(string courseId, CancellationToken cancellationToken)
    {
        var adminId = GetAdminId();
        if (adminId is null) return Forbid();

        // Recorded as a rejection, but the course goes back to Draft so the instructor can edit and resubmit.
        var ok = await _courseApprovalService.RecordDecisionAsync(
            courseId, adminId, ApprovalDecision.Rejected,
            returnToDraft: true, notes: "Changes requested", cancellationToken);

        SetResult(ok, "Course returned to the instructor for changes.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(
        string courseId,
        string reason,
        string feedback,
        CancellationToken cancellationToken)
    {
        var adminId = GetAdminId();
        if (adminId is null) return Forbid();

        var ok = await _courseApprovalService.RecordDecisionAsync(
            courseId, adminId, ApprovalDecision.Rejected,
            returnToDraft: false, notes: $"{reason}: {feedback}", cancellationToken);

        SetResult(ok, "Course submission rejected.");
        return RedirectToAction(nameof(Index));
    }

    // The Admin.AdminId in the database must equal this claim value, otherwise saving ApprovalEvent fails on the FK.
    private string? GetAdminId() => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private void SetResult(bool ok, string successMessage)
    {
        if (ok)
            TempData["Success"] = successMessage;
        else
            TempData["Error"] = "Action failed: the course was not found or is no longer pending approval.";
    }
    
}