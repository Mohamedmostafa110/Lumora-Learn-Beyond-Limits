using Lumora.Core.Repositories;
using Lumora.Core.Repositories.Interfaces;
using Lumora.Core.Services.Interfaces;
using Lumora.Data;
using Lumora.Data.Identity;
using Lumora.Data.Repositories.Implementations;
using Lumora.Extensions;
using Lumora.Identity;
using Lumora.Infrastructure.Email;
using Lumora.Infrastructure.Payments;
using Lumora.Infrastructure.Pdf;
using Lumora.Infrastructure.Storage;
using Lumora.Repositories.Implementations;
using Lumora.Repositories.Interfaces;
using Lumora.Services;
using Lumora.Services.Implementations;
using Lumora.Services.Interfaces;
using Lumora.Services.Observers;
using Lumora.Services.Services.Implementations;
using Lumora.Services.Strategies;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 104_857_600; // 100 MB
});

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 104_857_600; // 100 MB
});

// 1. Presentation Tier: MVC Controllers, Razor Views & Session Cart
builder.Services.AddControllersWithViews();
builder.Services.AddMemoryCache();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddHttpClient<IAiService, OpenRouterAiService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(45);
});
builder.Services.AddHttpClient<ILessonAiChatService, LessonAiChatService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(20);
});
builder.Services.AddScoped<IPlatformSupportAiService, PlatformSupportAiService>();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = "Lumora.Cart";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.IdleTimeout = TimeSpan.FromDays(7);
});

// 2. Data Access Tier: DbContext & SQL Server (Configured dynamically from appsettings.json)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found in appsettings.json.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString, sqlOptions =>
        sqlOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

// 2b. Security & Identity Tier: ASP.NET Core Identity & Hardened Auth Cookie
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredLength = 8;

    options.User.RequireUniqueEmail = true;

    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
{
    options.TokenLifespan = TimeSpan.FromMinutes(30);
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("ForgotPasswordPolicy", limiterOptions =>
    {
        limiterOptions.PermitLimit = 5;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueLimit = 0;
    });
    options.AddPolicy("AiChatPolicy", httpContext =>
    {
        var userId = httpContext.User?.GetUserId();
        var partitionKey = !string.IsNullOrWhiteSpace(userId)
            ? $"ai-user:{userId}"
            : $"ai-ip:{httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";

        return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 6,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        });
    });
    options.OnRejected = async (context, cancellationToken) =>
    {
        if (context.HttpContext.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
        {
            context.HttpContext.Response.ContentType = "application/json; charset=utf-8";
            var payload = JsonSerializer.Serialize(new
            {
                error = "You're sending messages too fast. Please wait a minute and try again."
            });
            await context.HttpContext.Response.WriteAsync(payload, cancellationToken);
            return;
        }

        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await context.HttpContext.Response.WriteAsync(
            "Too many password reset requests. Please wait a minute and try again.",
            cancellationToken);
    };
});

builder.Services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>, LumoraClaimsPrincipalFactory>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "Lumora.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromDays(30);
    options.SlidingExpiration = true;
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// 3. Data Access Tier: Unit of Work & Repositories
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// 4. Business Logic Tier: Strategy Pattern for Discounts
builder.Services.AddScoped<IDiscountStrategy, PercentageDiscountStrategy>();
builder.Services.AddScoped<IDiscountStrategy, FixedAmountDiscountStrategy>();
builder.Services.AddScoped<IDiscountStrategyFactory, DiscountStrategyFactory>();

// 5. Business Logic Tier: Observer Pattern for Certification
builder.Services.AddScoped<ICourseCompletionObserver, CertificateGenerationObserver>();

// 6. Business Logic Tier: Core Application Services
builder.Services.AddScoped<ICourseCatalogService, CourseCatalogService>();
builder.Services.AddScoped<ICheckoutService, CheckoutService>();
builder.Services.AddScoped<ICertificateVerificationService, CertificateVerificationService>();
builder.Services.AddScoped<IAdminApprovalService, AdminApprovalService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IStudentPortalService, StudentPortalService>();
builder.Services.AddScoped<IStudentLearningService, StudentLearningService>();
builder.Services.AddScoped<IQuizService, QuizService>();

// 6b. Admin area: Repositories & Services
builder.Services.AddScoped<IAdminDashboardRepository, AdminDashboardRepository>();
builder.Services.AddScoped<IAdminCourseApprovalRepository, AdminCourseApprovalRepository>();
builder.Services.AddScoped<IAdminUserManagementRepository, AdminUserManagementRepository>();
builder.Services.AddScoped<IAdminTaxonomyCouponRepository, AdminTaxonomyCouponRepository>();
builder.Services.AddScoped<IAdminDashboardService, AdminDashboardService>();
builder.Services.AddScoped<IAdminCourseApprovalService, AdminCourseApprovalService>();
builder.Services.AddScoped<IAdminUserManagementService, AdminUserManagementService>();
builder.Services.AddScoped<IAdminTaxonomyCouponService, AdminTaxonomyCouponService>();

// 7. Infrastructure Tier: Cloud & External Services
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection(EmailSettings.SectionName));
builder.Services.AddHttpClient<IEmailService, BrevoEmailService>(client =>
{
    client.BaseAddress = new Uri("https://api.brevo.com/");
    client.Timeout = TimeSpan.FromSeconds(15);
});
builder.Services.AddScoped<ICloudStorageService, CloudinaryStorageService>();
builder.Services.AddScoped<IPaymentGateway, StripePaymentGateway>();
builder.Services.AddScoped<IPdfCertificateGenerator, PdfCertificateGenerator>();
builder.Services.AddScoped<ICourseBuilderService, CourseBuilderService>();
builder.Services.AddScoped<IMediaQuizService, MediaQuizService>();
builder.Services.AddScoped<IEngagementService, EngagementService>();




var app = builder.Build();

// Automatically seed initial platform data if empty
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<AppDbContext>();
    await context.Database.MigrateAsync();

    var uow = services.GetRequiredService<IUnitOfWork>();
    await DbSeeder.SeedAsync(uow);

    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    await DbSeeder.SeedIdentityAsync(userManager, roleManager, context);
}

// Configure HTTP Request Pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.UseRateLimiter();

// Map default route to Home/Index (Public Landing Page)
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
