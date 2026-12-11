using Lumora.Core.Repositories;
using Lumora.Core.Repositories.Interfaces;
using Lumora.Data.Repositories.Implementations;
using Lumora.Repositories.Implementations;
using Lumora.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lumora.Data
{
    /// <summary>
    /// Registers Data Access Tier dependencies: EF Core DbContext, Unit of Work, and Repositories.
    /// </summary>
    public static class DependencyInjection
    {
        public static IServiceCollection AddLumoraData(this IServiceCollection services, string connectionString)
        {
            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(connectionString, sqlOptions =>
                    sqlOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

            // Core Unit of Work & Generic Repositories
            services.AddScoped<IUnitOfWork, UnitOfWork>();

            // Admin Area Repositories
            services.AddScoped<IAdminDashboardRepository, AdminDashboardRepository>();
            services.AddScoped<IAdminCourseApprovalRepository, AdminCourseApprovalRepository>();
            services.AddScoped<IAdminUserManagementRepository, AdminUserManagementRepository>();
            services.AddScoped<IAdminTaxonomyCouponRepository, AdminTaxonomyCouponRepository>();

            return services;
        }
    }
}
