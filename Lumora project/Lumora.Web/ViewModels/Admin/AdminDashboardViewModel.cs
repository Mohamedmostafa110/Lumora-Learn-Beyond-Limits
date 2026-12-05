using Lumora.Core.DTOs.Admin;

namespace Lumora.Web.ViewModels.Admin;

public class AdminDashboardViewModel
{
    public AdminDashboardSummaryDto Summary { get; set; } = new();
    public IReadOnlyList<MonthlyGrowthPointDto> MonthlyGrowth { get; set; } = [];
    public IReadOnlyList<RoleDistributionItemDto> RoleDistribution { get; set; } = [];
    public IReadOnlyList<GovernanceAuditLogItemDto> RecentAuditLogs { get; set; } = [];
}
