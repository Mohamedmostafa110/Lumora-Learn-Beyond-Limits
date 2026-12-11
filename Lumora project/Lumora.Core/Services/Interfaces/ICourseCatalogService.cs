using Lumora.DTOs.Courses;
using Lumora.DTOs.Home;

namespace Lumora.Services.Interfaces
{
    public interface ICourseCatalogService
    {
        Task<IReadOnlyList<CourseCardDto>> GetCatalogCoursesAsync(string? categoryId = null, Difficulty? difficulty = null, string? searchTerm = null);
        Task<IReadOnlyList<CatalogCategoryFilterDto>> GetCatalogCategoriesAsync();
        Task<CourseDetailDto?> GetCourseDetailsAsync(string courseId, string? currentStudentId = null);
        Task<(bool Success, string Message)> SubmitReviewAsync(string studentId, string courseId, int rating, string? body);
        Task<(bool Success, int HelpfulCount, int NotHelpfulCount)> VoteReviewAsync(string studentId, string reviewId, bool helpful);
        Task<LandingPageDto> GetLandingPageAsync();
    }
}
