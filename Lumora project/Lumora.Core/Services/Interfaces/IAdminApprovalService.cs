using Lumora.DTOs.Courses;

namespace Lumora.Services.Interfaces
{
    public interface IAdminApprovalService
    {
        Task<IReadOnlyList<CourseCardDto>> GetPendingApprovalCoursesAsync();
        Task ApproveCourseAsync(string adminId, string courseId);
        Task RejectCourseAsync(string adminId, string courseId, string feedback);
    }
}
