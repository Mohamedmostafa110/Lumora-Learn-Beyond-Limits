using System.Security.Claims;
using Lumora.Common.Constants;
using Lumora.Core.Services.Interfaces;
using Lumora.Models.Enums;
using Lumora.Repositories.Interfaces;
using Lumora.Services.Interfaces;
using Lumora.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lumora.Web.Controllers;

[Authorize(Roles = PlatformRoles.Admin)]
public class AdminCourseApprovalsController : Controller
{
    private readonly IAdminCourseApprovalService _courseApprovalService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEmailService _emailService;
    private readonly ILogger<AdminCourseApprovalsController> _logger;

    public AdminCourseApprovalsController(
        IAdminCourseApprovalService courseApprovalService,
        IUnitOfWork unitOfWork,
        IEmailService emailService,
        ILogger<AdminCourseApprovalsController> logger)
    {
        _courseApprovalService = courseApprovalService;
        _unitOfWork = unitOfWork;
        _emailService = emailService;
        _logger = logger;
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

        if (ok)
        {
            await NotifyInstructorDecisionAsync(
                courseId, isApproved: true, changesRequested: false, feedback: null, cancellationToken);
        }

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

        if (ok)
        {
            await NotifyInstructorDecisionAsync(
                courseId, isApproved: false, changesRequested: true, feedback: "Changes requested by administrator.", cancellationToken);
        }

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

        var combinedNotes = string.IsNullOrWhiteSpace(feedback)
            ? reason
            : string.IsNullOrWhiteSpace(reason) ? feedback : $"{reason}: {feedback}";

        var ok = await _courseApprovalService.RecordDecisionAsync(
            courseId, adminId, ApprovalDecision.Rejected,
            returnToDraft: false, notes: combinedNotes, cancellationToken);

        if (ok)
        {
            await NotifyInstructorDecisionAsync(
                courseId, isApproved: false, changesRequested: false, feedback: combinedNotes, cancellationToken);
        }

        SetResult(ok, "Course submission rejected.");
        return RedirectToAction(nameof(Index));
    }

    private async Task NotifyInstructorDecisionAsync(
        string courseId,
        bool isApproved,
        bool changesRequested,
        string? feedback,
        CancellationToken cancellationToken)
    {
        try
        {
            var course = await _unitOfWork.Courses.GetByIdAsync(courseId);
            if (course == null) return;

            var instructor = await _unitOfWork.Instructors.GetByIdAsync(course.InstructorId);
            if (instructor == null || string.IsNullOrWhiteSpace(instructor.Email)) return;

            var actionUrl = isApproved
                ? Url.Action("Details", "Catalog", new { id = courseId }, Request.Scheme)
                : Url.Action("CourseBuilder", "Instructor", new { CourseId = courseId }, Request.Scheme);

            await _emailService.SendCourseReviewDecisionEmailAsync(
                toEmail: instructor.Email,
                instructorName: instructor.FullName,
                courseTitle: course.Title,
                isApproved: isApproved,
                changesRequested: changesRequested,
                feedback: feedback,
                actionUrl: actionUrl ?? $"{Request.Scheme}://{Request.Host}/Catalog/Details/{courseId}",
                cancellationToken: cancellationToken);
        }
        catch (Exception emailEx)
        {
            _logger.LogWarning(emailEx, "Admin review decision recorded for course {CourseId}, but sending instructor notification email failed.", courseId);
        }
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