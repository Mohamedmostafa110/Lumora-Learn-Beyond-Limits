using Lumora.Core.DTOs.Admin;
using Lumora.Core.Repositories;
using Lumora.Core.Repositories.Interfaces;
using Lumora.Data;
using Lumora.Models;
using Microsoft.EntityFrameworkCore;

namespace Lumora.Data.Repositories.Implementations;

public class AdminDashboardRepository : IAdminDashboardRepository
{
    private readonly AppDbContext _context;

    public AdminDashboardRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<AdminDashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var currentMonthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var previousMonthStart = currentMonthStart.AddMonths(-1);

        var totalLearners = await _context.Students
            .AsNoTracking()
            .CountAsync(cancellationToken);

        var currentMonthLearners = await _context.Students
            .AsNoTracking()
            .CountAsync(s => s.CreatedAt >= currentMonthStart, cancellationToken);

        var previousMonthLearners = await _context.Students
            .AsNoTracking()
            .CountAsync(s => s.CreatedAt >= previousMonthStart && s.CreatedAt < currentMonthStart, cancellationToken);

        double growthPercentage = previousMonthLearners > 0
            ? Math.Round(((double)(currentMonthLearners - previousMonthLearners) / previousMonthLearners) * 100, 1)
            : 0;

        
        var liveCurriculaCount = await _context.Courses
            .AsNoTracking()
            .CountAsync(c => c.Status == CourseStatus.Published, cancellationToken);

        var pendingQaQueueCount = await _context.Courses
            .AsNoTracking()
            .CountAsync(c => c.Status == CourseStatus.PendingApproval, cancellationToken);

        var tracksCount = await _context.Categories
            .AsNoTracking()
            .CountAsync(cancellationToken);

        var verifiableCertsCount = await _context.Certificates
            .AsNoTracking()
            .CountAsync(cancellationToken);

        return new AdminDashboardSummaryDto
        {
            TotalLearners = totalLearners,
            NewLearnersThisMonth = currentMonthLearners,
            LearnersGrowthPercentage = growthPercentage,
            LiveCurriculaCount = liveCurriculaCount,
            TracksCount = tracksCount,
            VerifiableCertsCount = verifiableCertsCount,
            PendingQaQueueCount = pendingQaQueueCount
        };
    }

    public async Task<IReadOnlyList<MonthlyGrowthPointDto>> GetMonthlyGrowthAsync(
        int monthsCount = 7,
        CancellationToken cancellationToken = default)
    {
        if (monthsCount < 1) monthsCount = 7;

        var now = DateTime.UtcNow;
        var startDate = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc)
            .AddMonths(-(monthsCount - 1));

        var learnersGrouped = await _context.Students
            .AsNoTracking()
            .Where(s => s.CreatedAt >= startDate)
            .GroupBy(s => new { s.CreatedAt.Year, s.CreatedAt.Month })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

        var certsGrouped = await _context.Certificates
            .AsNoTracking()
            .Where(c => c.IssuedAt >= startDate)
            .GroupBy(c => new { c.IssuedAt.Year, c.IssuedAt.Month })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

        var result = new List<MonthlyGrowthPointDto>(monthsCount);

        for (int i = monthsCount - 1; i >= 0; i--)
        {
            var monthDate = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-i);

            var learnersCount = learnersGrouped
                .FirstOrDefault(x => x.Year == monthDate.Year && x.Month == monthDate.Month)?.Count ?? 0;

            var certsCount = certsGrouped
                .FirstOrDefault(x => x.Year == monthDate.Year && x.Month == monthDate.Month)?.Count ?? 0;

            result.Add(new MonthlyGrowthPointDto
            {
                MonthLabel = monthDate.ToString("MMM"),
                ActiveLearners = learnersCount,
                IssuedCertificates = certsCount
            });
        }

        return result;
    }

    public async Task<IReadOnlyList<RoleDistributionItemDto>> GetUsersByRoleAsync(CancellationToken cancellationToken = default)
    {
        var studentsCount = await _context.Students.AsNoTracking().CountAsync(cancellationToken);
        var instructorsCount = await _context.Instructors.AsNoTracking().CountAsync(cancellationToken);
        var adminsCount = await _context.Admins.AsNoTracking().CountAsync(cancellationToken);

        var total = studentsCount + instructorsCount + adminsCount;
        if (total == 0) return [];

        var items = new List<(string RoleName, int Count)>
        {
            ("Students", studentsCount),
            ("Instructors", instructorsCount),
            ("Admins", adminsCount)
        };

        return items.Select(item => new RoleDistributionItemDto
        {
            RoleName = item.RoleName,
            Count = item.Count,
            Percentage = Math.Round((double)item.Count * 100 / total, 1)
        }).ToList();
    }

    public async Task<IReadOnlyList<GovernanceAuditLogItemDto>> GetRecentAuditLogsAsync(
        int take = 10,
        CancellationToken cancellationToken = default)
    {
        if (take < 1) take = 10;

        var approvalEvents = await _context.ApprovalEvents
            .AsNoTracking()
            .OrderByDescending(e => e.ReviewedAt)
            .Take(take)
            .Select(e => new
            {
                e.CourseId,
                e.Decision,
                CourseTitle = e.Course.Title,
                AdminName = e.Admin != null ? e.Admin.FullName : "Admin",
                e.ReviewedAt
            })
            .ToListAsync(cancellationToken);

        var certificateEvents = await _context.Certificates
            .AsNoTracking()
            .OrderByDescending(c => c.IssuedAt)
            .Take(take)
            .Select(c => new
            {
                c.VerificationId,
                StudentName = c.Student.FullName,
                CourseTitle = c.Course.Title,
                c.IssuedAt
            })
            .ToListAsync(cancellationToken);

        static string ShortId(string id) => (id.Length <= 8 ? id : id[..8]).ToUpperInvariant();

        return approvalEvents
            .Select(e => new GovernanceAuditLogItemDto
            {
                EventId = "APV-" + ShortId(e.CourseId),
                ActionType = "COURSE_" + e.Decision.ToString().ToUpperInvariant(),
                TargetResource = e.CourseTitle,
                Actor = string.IsNullOrWhiteSpace(e.AdminName) ? "Admin" : e.AdminName,
                Timestamp = e.ReviewedAt,
                Status = "COMMITTED"
            })
            .Concat(certificateEvents.Select(c => new GovernanceAuditLogItemDto
            {
                EventId = c.VerificationId,
                ActionType = "CERTIFICATE_STAMPED",
                TargetResource = $"{c.StudentName} · {c.CourseTitle}",
                Actor = "Certificate Engine",
                Timestamp = c.IssuedAt,
                Status = "COMMITTED"
            }))
            .OrderByDescending(x => x.Timestamp)
            .Take(take)
            .ToList();
    }
}