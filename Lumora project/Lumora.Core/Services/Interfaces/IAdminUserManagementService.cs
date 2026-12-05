using Lumora.Core.DTOs.Admin;
using Lumora.Models.Enums;

namespace Lumora.Core.Services.Interfaces;

public interface IAdminUserManagementService
{
    Task<int> GetTotalRegisteredAccountsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PlatformUserListItemDto>> GetUsersPageAsync(
        string? searchQuery = null,
        string? roleFilter = null,
        AccountStatus? statusFilter = null,
        CancellationToken cancellationToken = default);

    Task<bool> UpdateUserStatusAsync(
        string userId,
        AccountStatus newStatus,
        CancellationToken cancellationToken = default);
}