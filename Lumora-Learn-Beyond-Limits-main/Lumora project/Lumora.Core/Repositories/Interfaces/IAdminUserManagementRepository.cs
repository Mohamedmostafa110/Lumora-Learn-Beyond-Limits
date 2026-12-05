using Lumora.Core.DTOs.Admin;
using Lumora.Models.Enums;

namespace Lumora.Core.Repositories;

public interface IAdminUserManagementRepository
{
    Task<int> GetTotalRegisteredAccountsCountAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PlatformUserListItemDto>> GetUsersAsync(
        AdminUserFilterDto? filter = null,
        CancellationToken cancellationToken = default);

    Task<bool> UpdateUserStatusAsync(
        string userId,
        AccountStatus newStatus,
        CancellationToken cancellationToken = default);
}