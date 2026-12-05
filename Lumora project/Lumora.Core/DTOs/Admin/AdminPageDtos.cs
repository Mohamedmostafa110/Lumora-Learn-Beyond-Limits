namespace Lumora.Core.DTOs.Admin;

public class AdminDashboardPageDto
{
    public AdminDashboardSummaryDto Summary { get; set; } = new();
    public IReadOnlyList<MonthlyGrowthPointDto> MonthlyGrowth { get; set; } = [];
    public IReadOnlyList<RoleDistributionItemDto> RoleDistribution { get; set; } = [];
    public IReadOnlyList<GovernanceAuditLogItemDto> RecentAuditLogs { get; set; } = [];
}

public class TaxonomyAndCouponsPageDto
{
    public IReadOnlyList<CategoryDisciplineDto> Categories { get; set; } = [];
    public IReadOnlyList<SkillTagDto> Tags { get; set; } = [];
    public IReadOnlyList<PromotionalVoucherDto> Coupons { get; set; } = [];
}