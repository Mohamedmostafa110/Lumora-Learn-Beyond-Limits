using Lumora.Core.DTOs.Admin;
using Lumora.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Lumora.Core.Repositories.Interfaces
{
    public interface IAdminDashboardRepository
    {
        Task<AdminDashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<MonthlyGrowthPointDto>> GetMonthlyGrowthAsync(int monthsCount = 7, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<RoleDistributionItemDto>> GetUsersByRoleAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<GovernanceAuditLogItemDto>> GetRecentAuditLogsAsync(int take = 10, CancellationToken cancellationToken = default);
    }
}
