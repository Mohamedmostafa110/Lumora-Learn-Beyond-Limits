using Lumora.Core.Services.Interfaces;
using Lumora.Infrastructure.Payments;
using Lumora.Infrastructure.Pdf;
using Lumora.Infrastructure.Storage;
using Lumora.Services.Implementations;
using Lumora.Services.Interfaces;
using Lumora.Services.Observers;
using Lumora.Services.Services.Implementations;
using Lumora.Services.Strategies;
using Microsoft.Extensions.DependencyInjection;

namespace Lumora.Services
{
    /// <summary>
    /// Registers Business Logic and Infrastructure services for Lumora.
    /// </summary>
    public static class DependencyInjection
    {
        public static IServiceCollection AddLumoraServices(this IServiceCollection services)
        {
            // Strategy Pattern for Coupon Discounts
            services.AddScoped<IDiscountStrategy, PercentageDiscountStrategy>();
            services.AddScoped<IDiscountStrategy, FixedAmountDiscountStrategy>();
            services.AddScoped<IDiscountStrategyFactory, DiscountStrategyFactory>();

            // Observer Pattern for Course Completion & Certification
            services.AddScoped<ICourseCompletionObserver, CertificateGenerationObserver>();

            // Core, Student & Instructor Application Services
            services.AddScoped<ICourseCatalogService, CourseCatalogService>();
            services.AddScoped<ICheckoutService, CheckoutService>();
            services.AddScoped<ICertificateVerificationService, CertificateVerificationService>();
            services.AddScoped<IAdminApprovalService, AdminApprovalService>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<IStudentPortalService, StudentPortalService>();
            services.AddScoped<IStudentLearningService, StudentLearningService>();
            services.AddScoped<IQuizService, QuizService>();
            services.AddScoped<ICourseBuilderService, CourseBuilderService>();
            services.AddScoped<IMediaQuizService, MediaQuizService>();
            services.AddScoped<IEngagementService, EngagementService>();
            services.AddScoped<IPlatformSupportAiService, PlatformSupportAiService>();

            // Admin Area Services
            services.AddScoped<IAdminDashboardService, AdminDashboardService>();
            services.AddScoped<IAdminCourseApprovalService, AdminCourseApprovalService>();
            services.AddScoped<IAdminUserManagementService, AdminUserManagementService>();
            services.AddScoped<IAdminTaxonomyCouponService, AdminTaxonomyCouponService>();

            // Infrastructure Services
            services.AddScoped<ICloudStorageService, CloudinaryStorageService>();
            services.AddScoped<IPaymentGateway, StripePaymentGateway>();
            services.AddScoped<IPdfCertificateGenerator, PdfCertificateGenerator>();

            return services;
        }
    }
}
