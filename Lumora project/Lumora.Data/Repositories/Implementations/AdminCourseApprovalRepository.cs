using Lumora.Core.DTOs.Admin;
using Lumora.Core.Repositories;
using Lumora.Data;
using Lumora.Models;
using Lumora.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace Lumora.Data.Repositories.Implementations;

public class AdminCourseApprovalRepository : IAdminCourseApprovalRepository
{
    private readonly AppDbContext _context;

    public AdminCourseApprovalRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<int> GetPendingCoursesCountAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Courses
            .AsNoTracking()
            .CountAsync(c => c.Status == CourseStatus.PendingApproval, cancellationToken);
    }

    public async Task<IReadOnlyList<PendingCourseReviewDto>> GetPendingCoursesAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Courses
            .AsNoTracking()
            .Where(c => c.Status == CourseStatus.PendingApproval)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new PendingCourseReviewDto
            {
                CourseId = c.CourseId,
                Title = c.Title,
                CategoryName = c.CourseCategories
                    .Select(cc => cc.Category.Name)
                    .FirstOrDefault() ?? "General",
                InstructorName = c.Instructor.FullName,
                Price = c.Price,
                SectionsCount = c.Sections.Count,
                LessonsCount = c.Lessons.Count,
                QuizzesCount = c.Quizzes.Count,
                SampleLessonId = c.Lessons
                    .OrderBy(l => l.SortOrder)
                    .Select(l => l.LessonId)
                    .FirstOrDefault(),
                SampleLessonTitle = c.Lessons
                    .OrderBy(l => l.SortOrder)
                    .Select(l => l.Title)
                    .FirstOrDefault(),
                SubmittedAt = c.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<PendingCourseReviewDto?> GetCourseForReviewByIdAsync(
        string courseId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Courses
            .AsNoTracking()
            .Where(c => c.CourseId == courseId)
            .Select(c => new PendingCourseReviewDto
            {
                CourseId = c.CourseId,
                Title = c.Title,
                CategoryName = c.CourseCategories
                    .Select(cc => cc.Category.Name)
                    .FirstOrDefault() ?? "General",
                InstructorName = c.Instructor.FullName,
                Price = c.Price,
                SectionsCount = c.Sections.Count,
                LessonsCount = c.Lessons.Count,
                QuizzesCount = c.Quizzes.Count,
                SampleLessonId = c.Lessons
                    .OrderBy(l => l.SortOrder)
                    .Select(l => l.LessonId)
                    .FirstOrDefault(),
                SampleLessonTitle = c.Lessons
                    .OrderBy(l => l.SortOrder)
                    .Select(l => l.Title)
                    .FirstOrDefault(),
                SubmittedAt = c.CreatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<HistoricalApprovalEventDto>> GetHistoricalEventsAsync(
        int take = 20,
        CancellationToken cancellationToken = default)
    {
        if (take < 1) take = 20;

        return await _context.ApprovalEvents
            .AsNoTracking()
            .OrderByDescending(e => e.ReviewedAt)
            .Take(take)
            .Select(e => new HistoricalApprovalEventDto
            {
                ApprovalEventId = e.ApprovalEventId,
                CourseTitle = e.Course.Title,
                InstructorName = e.Course.Instructor.FullName,
                Decision = e.Decision.ToString(),
                AuditedBy = e.Admin.FullName,
                ReviewedAt = e.ReviewedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<string?> GetAdminIdByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return null;

        return await _context.Admins
            .AsNoTracking()
            .Where(a => a.UserId == userId || a.AdminId == userId)
            .Select(a => a.AdminId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> ApplyDecisionAsync(
        string courseId,
        string adminId,
        ApprovalDecision decision,
        CourseStatus newStatus,
        string? notes = null,
        CancellationToken cancellationToken = default)
    {
        var admin = await _context.Admins
            .FirstOrDefaultAsync(a => a.AdminId == adminId || a.UserId == adminId, cancellationToken);

        if (admin is null)
            return false;

        var course = await _context.Courses
            .FirstOrDefaultAsync(c => c.CourseId == courseId, cancellationToken);

        if (course is null || course.Status != CourseStatus.PendingApproval)
            return false;

        course.Status = newStatus;

        if (newStatus == CourseStatus.Published)
            course.PublishedAt = DateTime.UtcNow;

        var approvalEvent = new ApprovalEvent
        {
            ApprovalEventId = Guid.NewGuid().ToString(),
            CourseId = course.CourseId,
            AdminId = admin.AdminId,
            Decision = decision,
            ReviewedAt = DateTime.UtcNow
        };

        await _context.ApprovalEvents.AddAsync(approvalEvent, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}