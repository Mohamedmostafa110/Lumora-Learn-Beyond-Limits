using System.Text.Json;
using System.Threading.RateLimiting;
using Lumora.Core.Services.Interfaces;
using Lumora.Data;
using Lumora.Data.Identity;
using Lumora.Identity;
using Lumora.Infrastructure.Email;
using Lumora.Repositories.Interfaces;
using Lumora.Services.Implementations;
using Lumora.Services.Interfaces;
using Lumora.Services.Services.Implementations;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Lumora.Extensions
{
    /// <summary>
    /// Presentation-tier DI registrations: MVC, Upload Limits, Session, Identity, Rate Limiting, External HTTP Clients, and DB Startup.
    /// </summary>
    public static class WebServiceExtensions
    {
        private const long MaxUploadSizeBytes = 104_857_600; // 100 MB

        public static WebApplicationBuilder AddLumoraPresentation(this WebApplicationBuilder builder)
        {
            builder.WebHost.ConfigureKestrel(options =>
            {
                options.Limits.MaxRequestBodySize = MaxUploadSizeBytes;
            });

            builder.Services.Configure<FormOptions>(options =>
            {
                options.MultipartBodyLengthLimit = MaxUploadSizeBytes;
            });

            builder.Services.AddControllersWithViews();
            builder.Services.AddMemoryCache();
            builder.Services.AddDistributedMemoryCache();

            builder.Services.AddSession(options =>
            {
                options.Cookie.Name = "Lumora.Cart";
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
                options.IdleTimeout = TimeSpan.FromDays(7);
            });

            return builder;
        }

        public static IServiceCollection AddLumoraIdentityAndSecurity(
            this IServiceCollection services,
            IWebHostEnvironment environment)
        {
            services.AddIdentity<ApplicationUser, IdentityRole>(options =>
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

            services.Configure<DataProtectionTokenProviderOptions>(options =>
            {
                options.TokenLifespan = TimeSpan.FromMinutes(30);
            });

            services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>, LumoraClaimsPrincipalFactory>();

            services.ConfigureApplicationCookie(options =>
            {
                options.Cookie.Name = "Lumora.Auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = environment.IsDevelopment()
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

            services.AddRateLimiter(options =>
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

            return services;
        }

        public static IServiceCollection AddLumoraExternalHttpClients(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            // Brevo Transactional Email API
            services.Configure<EmailSettings>(configuration.GetSection(EmailSettings.SectionName));
            services.AddHttpClient<IEmailService, BrevoEmailService>(client =>
            {
                client.BaseAddress = new Uri("https://api.brevo.com/");
                client.Timeout = TimeSpan.FromSeconds(15);
            });

            // OpenRouter AI & Lesson Assistant HTTP Clients
            services.AddHttpClient<IAiService, OpenRouterAiService>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(45);
            });
            services.AddHttpClient<ILessonAiChatService, LessonAiChatService>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(20);
            });

            return services;
        }

        public static async Task InitializeLumoraDatabaseAsync(this WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var services = scope.ServiceProvider;
            var context = services.GetRequiredService<AppDbContext>();
            await context.Database.MigrateAsync();

            var uow = services.GetRequiredService<IUnitOfWork>();
            await DbSeeder.SeedAsync(uow);

            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            await DbSeeder.SeedIdentityAsync(userManager, roleManager, context);
        }
    }
}
