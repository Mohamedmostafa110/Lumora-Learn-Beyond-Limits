using Lumora.Common.Constants;
using Lumora.Core.Services.Interfaces;
using Lumora.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Lumora.Core.DTOs.Admin;
namespace Lumora.Web.Controllers;

[Authorize(Roles = PlatformRoles.Admin)]
public class AdminDashboardController : Controller
{
    private readonly IAdminDashboardService _dashboardService;

    public AdminDashboardController(IAdminDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        var page = await _dashboardService.GetDashboardAsync(cancellationToken);

        var vm = new AdminDashboardViewModel
        {
            Summary = page.Summary,
            MonthlyGrowth = page.MonthlyGrowth,
            RoleDistribution = page.RoleDistribution,
            RecentAuditLogs = page.RecentAuditLogs
        };

        return View("~/Views/Admin/Dashboard.cshtml", vm);
    }
}