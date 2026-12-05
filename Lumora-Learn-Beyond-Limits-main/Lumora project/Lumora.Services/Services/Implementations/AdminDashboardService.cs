using Lumora.Core.DTOs.Admin;
using Lumora.Core.Repositories.Interfaces;
using Lumora.Core.Services.Interfaces;

namespace Lumora.Services;

public class AdminDashboardService : IAdminDashboardService
{
    private readonly IAdminDashboardRepository _dashboardRepository;

    public AdminDashboardService(IAdminDashboardRepository dashboardRepository)
    {
        _dashboardRepository = dashboardRepository;
    }

    public async Task<AdminDashboardPageDto> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        
        return new AdminDashboardPageDto
        {
            Summary = await _dashboardRepository.GetSummaryAsync(cancellationToken),
            MonthlyGrowth = await _dashboardRepository.GetMonthlyGrowthAsync(7, cancellationToken),
            RoleDistribution = await _dashboardRepository.GetUsersByRoleAsync(cancellationToken),
            RecentAuditLogs = await _dashboardRepository.GetRecentAuditLogsAsync(10, cancellationToken)
        };
    }
}