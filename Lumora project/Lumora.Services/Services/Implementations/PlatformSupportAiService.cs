using Lumora.Core.DTOs.Ai;
using Lumora.Core.Services.Interfaces;
using Lumora.Models.Enums;
using Lumora.Repositories.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using System.Globalization;
using System.Text;

namespace Lumora.Services.Services.Implementations
{
    public class PlatformSupportAiService : IPlatformSupportAiService
    {
        private const string PlatformContextCacheKey = "Lumora:AiSupport:PublicPlatformContext";
        private static readonly TimeSpan ContextCacheDuration = TimeSpan.FromMinutes(3);

        private readonly IUnitOfWork _unitOfWork;
        private readonly IAiService _aiService;
        private readonly IMemoryCache _memoryCache;

        public PlatformSupportAiService(
            IUnitOfWork unitOfWork,
            IAiService aiService,
            IMemoryCache memoryCache)
        {
            _unitOfWork = unitOfWork;
            _aiService = aiService;
            _memoryCache = memoryCache;
        }

        public async Task<AiChatResultDto> AskSupportAsync(
            string question,
            CancellationToken cancellationToken = default)
        {
            var trimmedQuestion = question?.Trim();
            if (string.IsNullOrWhiteSpace(trimmedQuestion))
                return AiChatResultDto.Fail(400, "Please type your question first.");

            if (trimmedQuestion.Length > 500)
                return AiChatResultDto.Fail(400, "Question must be 500 characters or fewer.");

            var platformContext = await GetOrBuildPublicContextAsync();
            return await _aiService.AskPlatformSupportAsync(platformContext, trimmedQuestion, cancellationToken);
        }

        private async Task<string> GetOrBuildPublicContextAsync()
        {
            if (_memoryCache.TryGetValue(PlatformContextCacheKey, out string? cached) &&
                !string.IsNullOrWhiteSpace(cached))
            {
                return cached;
            }

            var nowUtc = DateTime.UtcNow;

            // Read-only public data ONLY (never private user accounts, emails, orders, payments, or unpublished courses)
            var publishedCourses = await _unitOfWork.Courses.GetPublishedCoursesAsync();
            var categories = await _unitOfWork.Categories.GetAllAsync();
            var tags = await _unitOfWork.Tags.GetAllAsync();
            var activeCoupons = await _unitOfWork.Coupons.FindAsync(
                c => c.Status == CouponStatus.Active && c.ValidFrom <= nowUtc && c.ValidTo >= nowUtc);

            var sb = new StringBuilder();

            sb.AppendLine("## About LUMORA — Learn Beyond Limits");
            sb.AppendLine("- LUMORA is an enterprise e-learning platform focused on software architecture, cloud distributed systems, .NET engineering, AI, cybersecurity, DevOps, and practical technical mastery.");
            sb.AppendLine("- Key Platform Pages:");
            sb.AppendLine("  - Home / Landing Page: [Home](/)");
            sb.AppendLine("  - Full Course Catalog: [Explore Courses](/Catalog)");
            sb.AppendLine("  - Create a New Account (Student or Instructor): [Create Account](/Account/Register)");
            sb.AppendLine("  - Sign In: [Sign In](/Account/Login)");
            sb.AppendLine("  - Shopping Cart & Checkout (supports promo codes): [Checkout](/Checkout)");
            sb.AppendLine("  - Public Certificate Verification (by code + PDF download): [Verify Certificate](/Verification)");
            sb.AppendLine("  - Policies: [Privacy Policy](/Home/Privacy), [Terms of Service](/Home/Terms), [Honor Code](/Home/HonorCode), [Security & Compliance](/Home/Security)");
            sb.AppendLine("- How Enrollment Works: Browse courses in [Explore Courses](/Catalog), open a course page, add it to your cart, optionally apply an active promo code at [Checkout](/Checkout), and complete checkout. Once enrolled, access lectures, notes, bookmarks, quizzes, and the built-in Lesson AI Assistant from the Student Portal.");
            sb.AppendLine("- Certificates: Students who complete all lessons and required quizzes in an enrolled course automatically earn a verifiable PDF certificate with a unique verification code that anyone can verify at [Verify Certificate](/Verification).");
            sb.AppendLine("- Becoming an Instructor: Visitors can register an Instructor account at [Create Account](/Account/Register) to build courses, upload videos/quizzes, and submit courses for admin review and publishing.");
            sb.AppendLine();

            sb.AppendLine($"## Public Platform Summary (Live)");
            sb.AppendLine($"- Total Published Courses: {publishedCourses.Count}");
            sb.AppendLine($"- Categories ({categories.Count}): {(categories.Any() ? string.Join(", ", categories.OrderBy(c => c.Name).Select(c => c.Name)) : "None")}");
            sb.AppendLine($"- Tags ({tags.Count}): {(tags.Any() ? string.Join(", ", tags.OrderBy(t => t.Name).Select(t => t.Name)) : "None")}");
            sb.AppendLine();

            sb.AppendLine("## Active Promo Codes / Coupons (Live)");
            if (!activeCoupons.Any())
            {
                sb.AppendLine("- No active public promo codes at the moment.");
            }
            else
            {
                foreach (var coupon in activeCoupons.OrderBy(c => c.ValidTo))
                {
                    var discountLabel = coupon.DiscountType == DiscountType.Percentage
                        ? $"{coupon.DiscountValue.ToString("0.##", CultureInfo.InvariantCulture)}% off"
                        : $"${coupon.DiscountValue.ToString("0.##", CultureInfo.InvariantCulture)} off";

                    sb.AppendLine($"- Code: **{coupon.Code}** | Discount: {discountLabel} | Valid Until: {coupon.ValidTo:yyyy-MM-dd} (Apply at [Checkout](/Checkout))");
                }
            }
            sb.AppendLine();

            sb.AppendLine("## Published Courses Catalog (Live)");
            if (!publishedCourses.Any())
            {
                sb.AppendLine("- No published courses are currently available.");
            }
            else
            {
                var orderedCourses = publishedCourses
                    .OrderByDescending(c => c.Enrollments.Count(e => e.Status != EnrollmentStatus.Cancelled))
                    .ThenByDescending(c => c.Reviews.Count > 0 ? c.Reviews.Average(r => r.Rating) : 0.0)
                    .ThenBy(c => c.Title);

                foreach (var course in orderedCourses)
                {
                    var finalPrice = Math.Max(0m, course.Price - course.Discount);
                    string priceText;
                    if (finalPrice <= 0m)
                    {
                        priceText = "Free";
                    }
                    else if (course.Discount > 0m)
                    {
                        priceText = $"${finalPrice.ToString("0.##", CultureInfo.InvariantCulture)} (Original: ${course.Price.ToString("0.##", CultureInfo.InvariantCulture)}, Save ${course.Discount.ToString("0.##", CultureInfo.InvariantCulture)})";
                    }
                    else
                    {
                        priceText = $"${course.Price.ToString("0.##", CultureInfo.InvariantCulture)}";
                    }

                    var ratingText = course.Reviews.Count > 0
                        ? $"{Math.Round(course.Reviews.Average(r => r.Rating), 2).ToString("0.##", CultureInfo.InvariantCulture)}/5 ({course.Reviews.Count} reviews)"
                        : "New (no reviews yet)";

                    var instructorName = course.Instructor?.FullName ?? "Lumora Instructor";
                    var catNames = course.CourseCategories
                        .Select(cc => cc.Category?.Name)
                        .Where(n => !string.IsNullOrWhiteSpace(n))
                        .ToList();
                    var tagNames = course.CourseTags
                        .Select(ct => ct.Tag?.Name)
                        .Where(n => !string.IsNullOrWhiteSpace(n))
                        .ToList();

                    var description = string.IsNullOrWhiteSpace(course.Description)
                        ? "Structured curriculum with video lessons and certificate."
                        : course.Description.Trim();
                    if (description.Length > 200)
                        description = description[..197] + "...";

                    sb.AppendLine($"- **[{course.Title}](/Catalog/Details/{course.CourseId})**");
                    sb.AppendLine($"  - Link: /Catalog/Details/{course.CourseId}");
                    sb.AppendLine($"  - Price: {priceText} | Level: {course.Difficulty} | Lessons: {course.Lessons.Count} | Rating: {ratingText} | Instructor: {instructorName}");
                    if (catNames.Any())
                        sb.AppendLine($"  - Categories: {string.Join(", ", catNames)}");
                    if (tagNames.Any())
                        sb.AppendLine($"  - Tags: {string.Join(", ", tagNames)}");
                    sb.AppendLine($"  - Summary: {description}");
                }
            }

            var contextText = sb.ToString();
            _memoryCache.Set(PlatformContextCacheKey, contextText, ContextCacheDuration);
            return contextText;
        }
    }
}
