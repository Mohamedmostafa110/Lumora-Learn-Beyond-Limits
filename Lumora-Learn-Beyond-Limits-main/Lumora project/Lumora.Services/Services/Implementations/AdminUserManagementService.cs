using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Lumora.Core.DTOs.Admin;
using Lumora.Core.Repositories;
using Lumora.Core.Services.Interfaces;
using Lumora.Models.Enums;

namespace Lumora.Services;

public class AdminUserManagementService : IAdminUserManagementService
{
    private readonly IAdminUserManagementRepository _userRepository;

    public AdminUserManagementService(IAdminUserManagementRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public Task<int> GetTotalRegisteredAccountsAsync(CancellationToken cancellationToken = default)
        => _userRepository.GetTotalRegisteredAccountsCountAsync(cancellationToken);

    public async Task<IReadOnlyList<PlatformUserListItemDto>> GetUsersPageAsync(
        string? searchQuery = null,
        string? roleFilter = null,
        AccountStatus? statusFilter = null,
        CancellationToken cancellationToken = default)
    {
        var filter = new AdminUserFilterDto
        {
            SearchTerm = searchQuery?.Trim(),
            Role = roleFilter,
            Status = statusFilter?.ToString()
        };

        return await _userRepository.GetUsersAsync(filter, cancellationToken);
    }

    public Task<bool> UpdateUserStatusAsync(
        string userId,
        AccountStatus newStatus,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return Task.FromResult(false);

        return _userRepository.UpdateUserStatusAsync(userId, newStatus, cancellationToken);
    }
}