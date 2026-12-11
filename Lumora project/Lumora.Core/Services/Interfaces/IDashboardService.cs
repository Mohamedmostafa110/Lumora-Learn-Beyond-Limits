using Lumora.Core.DTOs.Dashboard;
using Lumora.DTOs.Dashboard;

namespace Lumora.Services.Interfaces
{
    public interface IDashboardService
    {
        Task<DashboardDto> GetDashboardAsync();
        Task<StudentDashboardDto> GetStudentDashboardAsync(string studentId);
        Task<InstructorDashboardDto> GetInstructorDashboardAsync(string instructorId);
        Task DeleteDraftCourseAsync(string courseId, string instructorId);
    }
}
