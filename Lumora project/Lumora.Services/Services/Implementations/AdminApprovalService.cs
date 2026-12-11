using Lumora.DTOs.Courses;
using Lumora.Models;
using Lumora.Repositories.Interfaces;
using Lumora.Services.Interfaces;

namespace Lumora.Services.Implementations
{
    public class AdminApprovalService : IAdminApprovalService
    {
        private readonly IUnitOfWork _unitOfWork;

        public AdminApprovalService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IReadOnlyList<CourseCardDto>> GetPendingApprovalCoursesAsync()
        {
            var courses = await _unitOfWork.Courses.GetPendingApprovalCoursesAsync();
            return courses.Select(c => new CourseCardDto
            {
                CourseId = c.CourseId,
                Title = c.Title,
                InstructorName = c.Instructor.FullName,
                Difficulty = c.Difficulty,
                Price = c.Price
            }).ToList();
        }

        public async Task ApproveCourseAsync(string adminId, string courseId)
        {
            var course = await _unitOfWork.Courses.GetByIdAsync(courseId);
            if (course == null) return;

            course.Status = CourseStatus.Published;
            course.PublishedAt = DateTime.UtcNow;

            await _unitOfWork.ApprovalEvents.AddAsync(new ApprovalEvent
            {
                AdminId = adminId,
                CourseId = courseId,
                Decision = ApprovalDecision.Approved,
                ReviewedAt = DateTime.UtcNow
            });

            await _unitOfWork.CompleteAsync();
        }

        public async Task RejectCourseAsync(string adminId, string courseId, string feedback)
        {
            var course = await _unitOfWork.Courses.GetByIdAsync(courseId);
            if (course == null) return;

            course.Status = CourseStatus.Draft;

            await _unitOfWork.ApprovalEvents.AddAsync(new ApprovalEvent
            {
                AdminId = adminId,
                CourseId = courseId,
                Decision = ApprovalDecision.Rejected,
                ReviewedAt = DateTime.UtcNow
            });

            await _unitOfWork.CompleteAsync();
        }
    }
}
