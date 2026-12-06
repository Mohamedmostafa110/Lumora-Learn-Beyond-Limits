using Lumora.Core.DTOs.Dashboard;
using Lumora.DTOs.Certificates;
using Lumora.DTOs.Courses;
using Lumora.DTOs.Dashboard;
using Lumora.DTOs.Home;
using Lumora.DTOs.Orders;
using Lumora.DTOs.Quizzes;
using Lumora.DTOs.Student;

namespace Lumora.Services.Interfaces
{
    public interface IDashboardService
    {
        Task<DashboardDto> GetDashboardAsync();                           // Admin
        Task<StudentDashboardDto> GetStudentDashboardAsync(string studentId); // Student
        Task<InstructorDashboardDto> GetInstructorDashboardAsync(string instructorId); // Instructor
    }

    public interface ICourseCatalogService
    {
        Task<IReadOnlyList<CourseCardDto>> GetCatalogCoursesAsync(string? categoryId = null, Difficulty? difficulty = null, string? searchTerm = null);
        Task<IReadOnlyList<CatalogCategoryFilterDto>> GetCatalogCategoriesAsync();
        Task<CourseDetailDto?> GetCourseDetailsAsync(string courseId, string? currentStudentId = null);
        Task<(bool Success, string Message)> SubmitReviewAsync(string studentId, string courseId, int rating, string? body);
        Task<(bool Success, int HelpfulCount, int NotHelpfulCount)> VoteReviewAsync(string studentId, string reviewId, bool helpful);
        Task<LandingPageDto> GetLandingPageAsync();
    }

    public interface ICheckoutService
    {
        Task<CheckoutPageDto> GetCheckoutPageAsync(string studentId, IReadOnlyList<string> courseIds);
        Task<CouponValidationResultDto> ValidateCouponAsync(string couponCode, IReadOnlyList<string> courseIds);
        Task<OrderSummaryDto> ProcessCheckoutAsync(CheckoutRequestDto request);
        Task<OrderSummaryDto?> GetOrderConfirmationAsync(string orderId, string studentId);
    }

    public interface IStudentLearningService
    {
        Task<StudentCoursePlayerDto?> GetCoursePlayerAsync(
            string studentId,
            string courseId,
            string? lessonId = null);

        Task<bool> AddNoteAsync(
            string studentId,
            string courseId,
            string lessonId,
            string content);

        Task<bool> AddBookmarkAsync(
            string studentId,
            string courseId,
            string lessonId,
            int position);

        Task<bool> MarkLessonCompleteAsync(
            string studentId,
            string courseId,
            string lessonId);
    }

    public interface IQuizService
    {
        Task<QuizEvaluationResultDto> SubmitQuizAttemptAsync(
            string studentId,
            QuizSubmissionDto submission);
    }

    public interface ICertificateVerificationService
    {
        Task<CertificateVerificationResultDto> VerifyCertificateAsync(string verificationId);
        Task<byte[]?> GenerateCertificatePdfAsync(string verificationId);
    }

    public interface IInstructorService
    {

        // return the courseId 
        Task<string> CreateCourseDraftAsync(string instructorId, string title, string? description, decimal price, Difficulty difficulty);
        Task SubmitCourseForApprovalAsync(string courseId, string instructorId);
        Task<IReadOnlyList<CourseCardDto>> GetInstructorCoursesAsync(string instructorId);
    }

    public interface IAdminApprovalService
    {
        Task<IReadOnlyList<CourseCardDto>> GetPendingApprovalCoursesAsync();
        Task ApproveCourseAsync(string adminId, string courseId);
        Task RejectCourseAsync(string adminId, string courseId, string feedback);
    }
}
