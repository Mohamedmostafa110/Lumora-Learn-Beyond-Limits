using Lumora.Core.DTOs.Admin;
using Lumora.Core.DTOs.Admin;

namespace Lumora.Web.ViewModels.Admin;

public class UsersManagementViewModel
{
    public int TotalRegisteredAccounts { get; set; }
    public AdminUserFilterDto Filter { get; set; } = new();
    public IReadOnlyList<PlatformUserListItemDto> Users { get; set; } = [];
}
