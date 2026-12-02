using Lumora.Core.DTOs.Courses;
using System;
using System.Collections.Generic;
using System.Text;

namespace Lumora.Core.Services.Interfaces
{
    public interface ICourseBuilderService
    {
        Task<string> CreateDraftAsync(CourseBuilderDto courseBuilderDto, string instructorId);
        Task UpdateDraftAsync(CourseBuilderDto courseBuilderDto, string instructorId);
        Task<CourseBuilderDto> GetCourseAsync(string courseId, string instructorId);

        Task SubmitForReviewAsync(string courseId, string instructorId);

        Task<string> AddSectionAsync(string courseId, string title, string instructorId);
        Task UpdateSectionTitleAsync(string sectionId, string title, string instructorId);
        Task<string> AddLessonAsync(string sectionId, string title, string instructorId);
    }
}
