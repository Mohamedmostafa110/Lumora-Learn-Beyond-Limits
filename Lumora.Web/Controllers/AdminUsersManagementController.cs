using Lumora.Common.Constants;
using Lumora.Core.DTOs.Admin;
using Lumora.Core.Services.Interfaces;
using Lumora.Models.Enums;
using Lumora.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lumora.Web.Controllers;

[Authorize(Roles = PlatformRoles.Admin)]
public class AdminUsersManagementController : Controller
{
    private readonly IAdminUserManagementService _userManagementService;

    public AdminUsersManagementController(IAdminUserManagementService userManagementService)
    {
        _userManagementService = userManagementService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? searchQuery = null,
        string? roleFilter = null,
        AccountStatus? statusFilter = null,
        CancellationToken cancellationToken = default)
    {
        var users = await _userManagementService.GetUsersPageAsync(
            searchQuery, roleFilter, statusFilter, cancellationToken);

        var vm = new UsersManagementViewModel
        {
            TotalRegisteredAccounts = await _userManagementService.GetTotalRegisteredAccountsAsync(cancellationToken),
            Filter = new AdminUserFilterDto
            {
                SearchTerm = searchQuery,
                Role = roleFilter,
                Status = statusFilter?.ToString()
            },
            Users = users
        };

        return View("~/Views/Admin/UsersManagement.cshtml", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(
        string userId,
        string? targetStatus,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return BadRequest(new { success = false, message = "Invalid user identifier." });

        var newStatus = string.Equals(targetStatus, "Suspended", StringComparison.OrdinalIgnoreCase)
            ? AccountStatus.Suspended
            : AccountStatus.Active;

        var updated = await _userManagementService.UpdateUserStatusAsync(
            userId, newStatus, cancellationToken);

        if (!updated)
            return NotFound(new { success = false, message = "User record was not found." });

        return Ok(new
        {
            success = true,
            userId = userId,
            status = newStatus.ToString().ToUpperInvariant()
        });
    }
}