using Lumora.DTOs.Courses;

namespace Lumora.Services.Interfaces
{
    public interface IInstructorService
    {
        Task<string> CreateCourseDraftAsync(string instructorId, string title, string? description, decimal price, Difficulty difficulty);
        Task SubmitCourseForApprovalAsync(string courseId, string instructorId);
        Task<IReadOnlyList<CourseCardDto>> GetInstructorCoursesAsync(string instructorId);
    }
}
