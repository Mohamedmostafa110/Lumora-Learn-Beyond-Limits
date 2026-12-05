using Lumora.Core.DTOs.Admin;

namespace Lumora.Core.Services.Interfaces
{
    public interface IAdminDashboardService
    {
        Task<AdminDashboardPageDto> GetDashboardAsync(CancellationToken cancellationToken = default);
    }
}