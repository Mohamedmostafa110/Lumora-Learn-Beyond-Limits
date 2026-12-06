using Lumora.Common.Exceptions;
using Lumora.DTOs.Certificates;
using Lumora.DTOs.Courses;
using Lumora.DTOs.Home;
using Lumora.DTOs.Orders;
using Lumora.Infrastructure.Payments;
using Lumora.Infrastructure.Pdf;
using Lumora.Infrastructure.Storage;
using Lumora.Models;
using Lumora.Repositories.Interfaces;
using Lumora.Services.Interfaces;
using Lumora.Services.Strategies;
using Microsoft.Extensions.Logging;

namespace Lumora.Services.Implementations
{
    public class CourseCatalogService : ICourseCatalogService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICloudStorageService _cloudStorage;

        public CourseCatalogService(IUnitOfWork unitOfWork, ICloudStorageService cloudStorage)
        {
            _unitOfWork = unitOfWork;
            _cloudStorage = cloudStorage;
        }

        public async Task<IReadOnlyList<CourseCardDto>> GetCatalogCoursesAsync(string? categoryId = null, Difficulty? difficulty = null, string? searchTerm = null)
        {
            var courses = await _unitOfWork.Courses.GetPublishedCoursesAsync(categoryId, difficulty, searchTerm);
            return courses
                .Select(c => new CourseCardDto
                {
                    CourseId = c.CourseId,
                    Title = c.Title,
                    CourseImageUrl = c.CourseImageUrl,
                    InstructorName = c.Instructor?.FullName ?? "Lumora Instructor",
                    Difficulty = c.Difficulty,
                    Price = c.Price,
                    Discount = c.Discount,
                    AverageRating = c.Reviews.Count > 0 ? Math.Round(c.Reviews.Average(r => r.Rating), 2) : 0.0,
                    TotalReviews = c.Reviews.Count,
                    LessonsCount = c.Lessons.Count,
                    EnrolledCount = c.Enrollments.Count(e => e.Status != EnrollmentStatus.Cancelled),
                    CreatedAt = c.CreatedAt,
                    CategoryIds = c.CourseCategories.Select(cc => cc.CategoryId).ToList(),
                    Categories = c.CourseCategories.Select(cc => cc.Category.Name).ToList(),
                    Tags = c.CourseTags.Select(ct => ct.Tag.Name).ToList()
                })
                .OrderByDescending(c => c.EnrolledCount)
                .ThenByDescending(c => c.AverageRating)
                .ThenByDescending(c => c.CreatedAt)
                .ToList();
        }

        public async Task<IReadOnlyList<CatalogCategoryFilterDto>> GetCatalogCategoriesAsync()
        {
            var categories = await _unitOfWork.Categories.GetAllAsync();
            var publishedCourses = await _unitOfWork.Courses.GetPublishedCoursesForLandingAsync();

            return categories
                .Select(cat => new CatalogCategoryFilterDto
                {
                    CategoryId = cat.CategoryId,
                    Name = cat.Name,
                    PublishedCoursesCount = publishedCourses.Count(c => c.CourseCategories.Any(cc => cc.CategoryId == cat.CategoryId))
                })
                .OrderByDescending(c => c.PublishedCoursesCount)
                .ThenBy(c => c.Name)
                .ToList();
        }

        public async Task<CourseDetailDto?> GetCourseDetailsAsync(string courseId, string? currentStudentId = null)
        {
            var course = await _unitOfWork.Courses.GetCourseWithFullCurriculumAsync(courseId);
            if (course == null || course.Status != CourseStatus.Published)
            {
                return null;
            }

            var orderedSections = course.Sections.OrderBy(s => s.SortOrder).ToList();
            var orderedLessons = orderedSections
                .SelectMany(s => s.Lessons.OrderBy(l => l.SortOrder))
                .ToList();

            var previewAsset = orderedLessons
                .SelectMany(l => l.MediaAssets)
                .FirstOrDefault(m => m.ProcessingStatus == MediaProcessingStatus.Ready);

            var previewVideoUrl = previewAsset != null
                ? _cloudStorage.GenerateTemporarySignedStreamingUrl(previewAsset.StorageKey, TimeSpan.FromHours(1))
                : null;

            var activeEnrolledCount = course.Enrollments.Count(e => e.Status != EnrollmentStatus.Cancelled);
            var totalReviews = course.Reviews.Count;
            var averageRating = totalReviews > 0 ? Math.Round(course.Reviews.Average(r => r.Rating), 2) : 0.0;

            var breakdown = new Dictionary<int, int>();
            for (int stars = 5; stars >= 1; stars--)
            {
                var count = course.Reviews.Count(r => r.Rating == stars);
                breakdown[stars] = totalReviews > 0 ? (int)Math.Round(count * 100.0 / totalReviews) : 0;
            }

            var instructorCourses = await _unitOfWork.Courses.GetInstructorCoursesWithDetailsAsync(course.InstructorId);
            var instructorPublishedCourses = instructorCourses
                .Where(c => c.Status == CourseStatus.Published)
                .ToList();

            var instructorStudentsCount = instructorPublishedCourses
                .SelectMany(c => c.Enrollments)
                .Where(e => e.Status != EnrollmentStatus.Cancelled)
                .Select(e => e.StudentId)
                .Distinct()
                .Count();

            var instructorReviews = instructorPublishedCourses.SelectMany(c => c.Reviews).ToList();
            var instructorAvgRating = instructorReviews.Count > 0
                ? Math.Round(instructorReviews.Average(r => r.Rating), 2)
                : 0.0;

            var isEnrolled = !string.IsNullOrWhiteSpace(currentStudentId) &&
                course.Enrollments.Any(e => e.StudentId == currentStudentId && e.Status != EnrollmentStatus.Cancelled);

            var currentReview = !string.IsNullOrWhiteSpace(currentStudentId)
                ? course.Reviews.FirstOrDefault(r => r.StudentId == currentStudentId)
                : null;

            return new CourseDetailDto
            {
                CourseId = course.CourseId,
                Title = course.Title,
                Description = course.Description,
                CourseImageUrl = course.CourseImageUrl,
                PreviewVideoUrl = previewVideoUrl,
                InstructorName = course.Instructor?.FullName ?? "Lumora Instructor",
                Difficulty = course.Difficulty,
                Price = course.Price,
                Discount = course.Discount,
                CreatedAt = course.CreatedAt,
                AverageRating = averageRating,
                TotalReviews = totalReviews,
                LessonsCount = orderedLessons.Count,
                EnrolledCount = activeEnrolledCount,
                InstructorCoursesCount = instructorPublishedCourses.Count,
                InstructorStudentsCount = instructorStudentsCount,
                InstructorAverageRating = instructorAvgRating,
                IsCurrentStudentEnrolled = isEnrolled,
                HasCurrentStudentReviewed = currentReview != null,
                CurrentStudentRating = currentReview?.Rating,
                CurrentStudentReviewBody = currentReview?.Body,
                RatingBreakdownPercents = breakdown,
                CategoryIds = course.CourseCategories.Select(cc => cc.CategoryId).ToList(),
                Categories = course.CourseCategories.Select(cc => cc.Category.Name).ToList(),
                Tags = course.CourseTags.Select(ct => ct.Tag.Name).ToList(),
                Reviews = course.Reviews
                    .OrderByDescending(r => r.CreatedAt)
                    .Select(r => new CourseReviewDto
                    {
                        ReviewId = r.ReviewId,
                        StudentName = r.Student?.FullName ?? "Lumora Student",
                        Rating = r.Rating,
                        Body = r.Body,
                        CreatedAt = r.CreatedAt,
                        HelpfulCount = r.Votes.Count(v => v.Helpful),
                        NotHelpfulCount = r.Votes.Count(v => !v.Helpful)
                    })
                    .ToList(),
                Sections = orderedSections.Select(s => new SectionDetailDto
                {
                    SectionId = s.SectionId,
                    Title = s.Title,
                    SortOrder = s.SortOrder,
                    Lessons = s.Lessons.OrderBy(l => l.SortOrder).Select(l => new LessonSummaryDto
                    {
                        LessonId = l.LessonId,
                        Title = l.Title,
                        SortOrder = l.SortOrder,
                        HasVideo = l.MediaAssets.Any(m => m.ProcessingStatus == MediaProcessingStatus.Ready)
                    }).ToList()
                }).ToList()
            };
        }

        public async Task<(bool Success, string Message)> SubmitReviewAsync(string studentId, string courseId, int rating, string? body)
        {
            if (string.IsNullOrWhiteSpace(studentId) || string.IsNullOrWhiteSpace(courseId))
                return (false, "Invalid review request.");

            if (rating < 1 || rating > 5)
                return (false, "Rating must be between 1 and 5 stars.");

            var course = await _unitOfWork.Courses.GetByIdAsync(courseId);
            if (course == null || course.Status != CourseStatus.Published)
                return (false, "Course not found.");

            var enrollments = await _unitOfWork.Enrollments.FindAsync(e => e.StudentId == studentId && e.CourseId == courseId);
            if (!enrollments.Any(e => e.Status != EnrollmentStatus.Cancelled))
                return (false, "You must be enrolled in this course to submit a review.");

            var cleanBody = string.IsNullOrWhiteSpace(body) ? null : body.Trim();
            var existing = await _unitOfWork.Reviews.FirstOrDefaultAsync(r => r.StudentId == studentId && r.CourseId == courseId);
            if (existing != null)
            {
                existing.Rating = rating;
                existing.Body = cleanBody;
                existing.CreatedAt = DateTime.UtcNow;
                _unitOfWork.Reviews.Update(existing);
                await _unitOfWork.CompleteAsync();
                return (true, "Your course review has been updated.");
            }

            await _unitOfWork.Reviews.AddAsync(new Review
            {
                ReviewId = Guid.NewGuid().ToString(),
                StudentId = studentId,
                CourseId = courseId,
                Rating = rating,
                Body = cleanBody,
                CreatedAt = DateTime.UtcNow
            });

            await _unitOfWork.CompleteAsync();
            return (true, "Thank you! Your review has been published.");
        }

        public async Task<(bool Success, int HelpfulCount, int NotHelpfulCount)> VoteReviewAsync(string studentId, string reviewId, bool helpful)
        {
            if (string.IsNullOrWhiteSpace(studentId) || string.IsNullOrWhiteSpace(reviewId))
                return (false, 0, 0);

            var review = await _unitOfWork.Reviews.GetByIdAsync(reviewId);
            if (review == null)
                return (false, 0, 0);

            var voteRepo = _unitOfWork.Repository<ReviewVote>();
            var existingVote = await voteRepo.FirstOrDefaultAsync(v => v.StudentId == studentId && v.ReviewId == reviewId);
            if (existingVote != null)
            {
                existingVote.Helpful = helpful;
                existingVote.CreatedAt = DateTime.UtcNow;
                voteRepo.Update(existingVote);
            }
            else
            {
                await voteRepo.AddAsync(new ReviewVote
                {
                    ReviewVoteId = Guid.NewGuid().ToString(),
                    StudentId = studentId,
                    ReviewId = reviewId,
                    Helpful = helpful,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _unitOfWork.CompleteAsync();

            var allVotes = await voteRepo.FindAsync(v => v.ReviewId == reviewId);
            return (true, allVotes.Count(v => v.Helpful), allVotes.Count(v => !v.Helpful));
        }

        public async Task<LandingPageDto> GetLandingPageAsync()
        {
            // Sequential awaits are required because a single scoped AppDbContext is not thread-safe.
            var totalStudents = await _unitOfWork.Students.CountAsync();
            var totalInstructors = await _unitOfWork.Instructors.CountAsync();
            var totalCertificates = await _unitOfWork.Certificates.CountAsync();
            var allCertificates = await _unitOfWork.Certificates.GetAllAsync();
            var allCategories = await _unitOfWork.Categories.GetAllAsync();
            var publishedCourses = await _unitOfWork.Courses.GetPublishedCoursesForLandingAsync();

            var nonCancelledEnrollments = publishedCourses
                .SelectMany(c => c.Enrollments)
                .Where(e => e.Status != EnrollmentStatus.Cancelled)
                .ToList();

            var completionRate = nonCancelledEnrollments.Count > 0
                ? Math.Round(nonCancelledEnrollments.Count(e => e.Status == EnrollmentStatus.Completed) * 100.0 / nonCancelledEnrollments.Count, 1)
                : 0.0;

            var mappedCourses = publishedCourses
                .Select(c =>
                {
                    var activeEnrolls = c.Enrollments.Where(e => e.Status != EnrollmentStatus.Cancelled).ToList();
                    var courseCompletion = activeEnrolls.Count > 0
                        ? Math.Round(activeEnrolls.Count(e => e.Status == EnrollmentStatus.Completed) * 100.0 / activeEnrolls.Count, 0)
                        : 0.0;

                    return new LandingCourseDto
                    {
                        CourseId = c.CourseId,
                        Title = c.Title,
                        Description = c.Description,
                        CourseImageUrl = c.CourseImageUrl,
                        InstructorName = c.Instructor?.FullName ?? "Lumora Instructor",
                        Difficulty = c.Difficulty,
                        Price = c.Price,
                        Discount = c.Discount,
                        AverageRating = c.Reviews.Count > 0 ? Math.Round(c.Reviews.Average(r => r.Rating), 2) : 0.0,
                        TotalReviews = c.Reviews.Count,
                        EnrolledCount = activeEnrolls.Count,
                        LessonsCount = c.Lessons.Count,
                        CompletionRatePercent = courseCompletion,
                        CategoryIds = c.CourseCategories.Select(cc => cc.CategoryId).ToList(),
                        CategoryNames = c.CourseCategories.Select(cc => cc.Category.Name).ToList()
                    };
                })
                .OrderByDescending(c => c.EnrolledCount)
                .ThenByDescending(c => c.AverageRating)
                .ThenByDescending(c => c.LessonsCount)
                .ToList();

            for (int i = 0; i < mappedCourses.Count && i < 3; i++)
            {
                if (mappedCourses[i].EnrolledCount > 0)
                    mappedCourses[i].IsBestseller = true;
            }

            var categoryDtos = allCategories
                .Select(cat => new LandingCategoryDto
                {
                    CategoryId = cat.CategoryId,
                    Name = cat.Name,
                    PublishedCoursesCount = publishedCourses.Count(c => c.CourseCategories.Any(cc => cc.CategoryId == cat.CategoryId))
                })
                .OrderByDescending(c => c.PublishedCoursesCount)
                .ThenBy(c => c.Name)
                .ToList();

            var topInstructors = publishedCourses
                .Where(c => c.Instructor != null)
                .GroupBy(c => c.InstructorId)
                .Select(g =>
                {
                    var inst = g.First().Instructor;
                    var instReviews = g.SelectMany(c => c.Reviews).ToList();
                    var uniqueStudents = g.SelectMany(c => c.Enrollments)
                        .Where(e => e.Status != EnrollmentStatus.Cancelled)
                        .Select(e => e.StudentId)
                        .Distinct()
                        .Count();

                    return new LandingInstructorDto
                    {
                        InstructorId = inst.InstructorId,
                        FullName = inst.FullName,
                        PublishedCoursesCount = g.Count(),
                        TotalStudents = uniqueStudents,
                        AverageRating = instReviews.Count > 0 ? Math.Round(instReviews.Average(r => r.Rating), 2) : 0.0
                    };
                })
                .OrderByDescending(i => i.TotalStudents)
                .ThenByDescending(i => i.AverageRating)
                .Take(4)
                .ToList();

            var sampleCerts = allCertificates
                .OrderByDescending(c => c.IssuedAt)
                .Take(2)
                .Select(c => c.VerificationId)
                .ToList();

            return new LandingPageDto
            {
                TotalStudents = totalStudents,
                TotalInstructors = totalInstructors,
                TotalPublishedCourses = publishedCourses.Count,
                TotalCertificates = totalCertificates,
                CompletionRatePercent = completionRate,
                HeroCourse = mappedCourses.FirstOrDefault(),
                FeaturedCourses = mappedCourses.Take(9).ToList(),
                Categories = categoryDtos,
                TopInstructors = topInstructors,
                SampleCertificateCodes = sampleCerts
            };
        }
    }

    public class CheckoutService : ICheckoutService
    {
        private const string PlatformCurrency = "USD";

        private readonly IUnitOfWork _unitOfWork;
        private readonly IDiscountStrategyFactory _discountFactory;
        private readonly IPaymentGateway _paymentGateway;
        private readonly ILogger<CheckoutService> _logger;

        public CheckoutService(
            IUnitOfWork unitOfWork,
            IDiscountStrategyFactory discountFactory,
            IPaymentGateway paymentGateway,
            ILogger<CheckoutService> logger)
        {
            _unitOfWork = unitOfWork;
            _discountFactory = discountFactory;
            _paymentGateway = paymentGateway;
            _logger = logger;
        }

        private async Task<(List<Course> Courses, decimal SubTotal)> LoadValidCoursesAsync(IReadOnlyList<string> courseIds)
        {
            var distinctIds = courseIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            var published = await _unitOfWork.Courses.GetPublishedCoursesAsync();
            var byId = published.ToDictionary(c => c.CourseId, StringComparer.Ordinal);

            var courses = new List<Course>();
            decimal subTotal = 0;
            foreach (var cid in distinctIds)
            {
                if (byId.TryGetValue(cid, out var course))
                {
                    courses.Add(course);
                    subTotal += Math.Max(0, course.Price - course.Discount);
                }
            }

            return (courses, subTotal);
        }

        private async Task<(Coupon? Coupon, decimal DiscountAmount, string? ErrorMessage)> ResolveCouponAsync(string? couponCode, decimal subTotal)
        {
            if (string.IsNullOrWhiteSpace(couponCode))
                return (null, 0m, null);

            var normalized = couponCode.Trim();
            var coupon = await _unitOfWork.Coupons.FirstOrDefaultAsync(
                c => c.Code == normalized && c.Status == CouponStatus.Active);

            if (coupon == null || DateTime.UtcNow < coupon.ValidFrom || DateTime.UtcNow > coupon.ValidTo)
            {
                return (null, 0m, $"Coupon '{normalized}' is expired or does not exist.");
            }

            var strategy = _discountFactory.GetStrategy(coupon.DiscountType);
            var discount = Math.Min(subTotal, strategy.CalculateDiscount(subTotal, coupon.DiscountValue));
            return (coupon, discount, null);
        }

        public async Task<CheckoutPageDto> GetCheckoutPageAsync(string studentId, IReadOnlyList<string> courseIds)
        {
            var (courses, _) = await LoadValidCoursesAsync(courseIds);
            var enrollments = await _unitOfWork.Enrollments.FindAsync(
                e => e.StudentId == studentId && e.Status != EnrollmentStatus.Cancelled);
            var enrolledIds = enrollments.Select(e => e.CourseId).ToHashSet(StringComparer.Ordinal);

            var dto = new CheckoutPageDto();
            foreach (var c in courses)
            {
                if (enrolledIds.Contains(c.CourseId))
                {
                    dto.AlreadyEnrolledCourseTitles.Add(c.Title);
                    continue;
                }

                dto.Items.Add(new CourseCardDto
                {
                    CourseId = c.CourseId,
                    Title = c.Title,
                    CourseImageUrl = c.CourseImageUrl,
                    InstructorName = c.Instructor?.FullName ?? "Lumora Instructor",
                    Difficulty = c.Difficulty,
                    Price = c.Price,
                    Discount = c.Discount,
                    LessonsCount = c.Lessons.Count,
                    Categories = c.CourseCategories.Select(cc => cc.Category.Name).ToList()
                });
            }

            return dto;
        }

        public async Task<CouponValidationResultDto> ValidateCouponAsync(string couponCode, IReadOnlyList<string> courseIds)
        {
            if (string.IsNullOrWhiteSpace(couponCode))
            {
                return new CouponValidationResultDto
                {
                    IsValid = false,
                    Message = "Please enter a coupon code."
                };
            }

            var (_, subTotal) = await LoadValidCoursesAsync(courseIds);
            if (subTotal <= 0)
            {
                return new CouponValidationResultDto
                {
                    IsValid = false,
                    Message = "No chargeable courses in your cart."
                };
            }

            var (coupon, discountAmount, error) = await ResolveCouponAsync(couponCode, subTotal);
            if (coupon == null)
            {
                return new CouponValidationResultDto
                {
                    IsValid = false,
                    Message = error ?? "Invalid coupon code.",
                    SubTotal = subTotal,
                    DiscountAmount = 0m,
                    FinalTotal = subTotal
                };
            }

            var finalTotal = Math.Max(0, subTotal - discountAmount);
            return new CouponValidationResultDto
            {
                IsValid = true,
                Message = $"Coupon '{coupon.Code}' applied (-${discountAmount:N2}).",
                CouponCode = coupon.Code,
                SubTotal = subTotal,
                DiscountAmount = discountAmount,
                FinalTotal = finalTotal
            };
        }

        public async Task<OrderSummaryDto> ProcessCheckoutAsync(CheckoutRequestDto request)
        {
            var distinctCourseIds = request.CourseIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (!distinctCourseIds.Any())
            {
                throw new InvalidOperationException("Your cart is empty. Please add a course before checking out.");
            }

            // 1. Rule: Prevent duplicate purchase
            foreach (var courseId in distinctCourseIds)
            {
                if (await _unitOfWork.Enrollments.IsStudentEnrolledAsync(request.StudentId, courseId))
                {
                    throw new DuplicatePurchaseException(request.StudentId, courseId);
                }
            }

            // 2. Fetch courses & compute subtotal
            var (courses, subTotal) = await LoadValidCoursesAsync(distinctCourseIds);
            if (!courses.Any())
            {
                throw new InvalidOperationException("Selected courses are no longer available.");
            }

            // 3. Apply Coupon Discount via Strategy Pattern if provided
            var (coupon, discountAmount, couponError) = await ResolveCouponAsync(request.CouponCode, subTotal);
            if (!string.IsNullOrWhiteSpace(request.CouponCode) && coupon == null)
            {
                throw new InvalidCouponException(request.CouponCode, couponError ?? "Coupon is expired or does not exist.");
            }

            var finalTotal = Math.Max(0, subTotal - discountAmount);

            // Simulated payment intent (test mode only — no live payment gateway)
            var simulatedPaymentRef = await _paymentGateway.CreatePaymentIntentAsync(
                finalTotal,
                PlatformCurrency,
                Guid.NewGuid().ToString("N")[..8]);

            // 4. Atomic transaction using Unit of Work (Order + Payment + Enrollment)
            await _unitOfWork.BeginTransactionAsync();
            try
            {
                var order = new Order
                {
                    StudentId = request.StudentId,
                    TotalAmount = finalTotal,
                    Currency = PlatformCurrency,
                    Status = OrderStatus.Paid,
                    CreatedAt = DateTime.UtcNow
                };

                foreach (var c in courses)
                {
                    order.Items.Add(new OrderItem
                    {
                        CourseId = c.CourseId,
                        PriceAtPurchase = Math.Max(0, c.Price - c.Discount)
                    });
                }

                if (coupon != null && discountAmount > 0)
                {
                    order.OrderCoupons.Add(new OrderCoupon
                    {
                        CouponId = coupon.CouponId,
                        AppliedAmount = discountAmount
                    });
                }

                order.Payments.Add(new Payment
                {
                    ExternalId = simulatedPaymentRef,
                    Amount = finalTotal,
                    Currency = PlatformCurrency,
                    Status = PaymentStatus.Succeeded,
                    PaidAt = DateTime.UtcNow,
                    Provider = request.PaymentProvider
                });

                await _unitOfWork.Orders.AddAsync(order);
                await _unitOfWork.CompleteAsync();

                // Enroll student into courses
                foreach (var c in courses)
                {
                    await _unitOfWork.Enrollments.AddAsync(new Enrollment
                    {
                        StudentId = request.StudentId,
                        CourseId = c.CourseId,
                        Status = EnrollmentStatus.Active,
                        EnrolledAt = DateTime.UtcNow
                    });
                }

                await _unitOfWork.CompleteAsync();
                await _unitOfWork.CommitTransactionAsync();

                _logger.LogInformation("Simulated Order #{OrderId} processed atomically with total: {Total} {Currency}", order.OrderId, finalTotal, PlatformCurrency);

                return new OrderSummaryDto
                {
                    OrderId = order.OrderId,
                    SubTotal = subTotal,
                    DiscountAmount = discountAmount,
                    TotalAmount = finalTotal,
                    Currency = PlatformCurrency,
                    Status = OrderStatus.Paid,
                    CreatedAt = order.CreatedAt,
                    PaymentProvider = request.PaymentProvider,
                    PaymentReference = simulatedPaymentRef,
                    CouponCode = coupon?.Code,
                    CourseTitles = courses.Select(c => c.Title).ToList()
                };
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        public async Task<OrderSummaryDto?> GetOrderConfirmationAsync(string orderId, string studentId)
        {
            if (string.IsNullOrWhiteSpace(orderId) || string.IsNullOrWhiteSpace(studentId))
                return null;

            var order = await _unitOfWork.Orders.GetOrderWithDetailsAsync(orderId);
            if (order == null || order.StudentId != studentId)
                return null;

            var subTotal = order.Items.Sum(i => i.PriceAtPurchase);
            var discountAmount = order.OrderCoupons.Sum(oc => oc.AppliedAmount);
            var payment = order.Payments.OrderByDescending(p => p.PaidAt).FirstOrDefault();
            var couponCode = order.OrderCoupons.Select(oc => oc.Coupon?.Code).FirstOrDefault(c => !string.IsNullOrEmpty(c));

            return new OrderSummaryDto
            {
                OrderId = order.OrderId,
                SubTotal = subTotal,
                DiscountAmount = discountAmount,
                TotalAmount = order.TotalAmount,
                Currency = order.Currency,
                Status = order.Status,
                CreatedAt = order.CreatedAt,
                PaymentProvider = payment?.Provider ?? "Simulated Payment (Test Mode)",
                PaymentReference = payment?.ExternalId,
                CouponCode = couponCode,
                CourseTitles = order.Items.Select(i => i.Course?.Title ?? "Course").ToList()
            };
        }
    }

    public class CertificateVerificationService : ICertificateVerificationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPdfCertificateGenerator _pdfGenerator;

        public CertificateVerificationService(IUnitOfWork unitOfWork, IPdfCertificateGenerator pdfGenerator)
        {
            _unitOfWork = unitOfWork;
            _pdfGenerator = pdfGenerator;
        }

        public async Task<CertificateVerificationResultDto> VerifyCertificateAsync(string verificationId)
        {
            if (string.IsNullOrWhiteSpace(verificationId))
            {
                return new CertificateVerificationResultDto
                {
                    IsValid = false,
                    Message = "Please enter a valid certificate code."
                };
            }

            var certificate = await _unitOfWork.Certificates.GetByVerificationIdAsync(verificationId.Trim());
            if (certificate == null)
            {
                return new CertificateVerificationResultDto
                {
                    IsValid = false,
                    Message = $"No certificate matches verification code '{verificationId}'."
                };
            }

            return new CertificateVerificationResultDto
            {
                IsValid = true,
                VerificationId = certificate.VerificationId,
                StudentName = certificate.Student.FullName,
                CourseTitle = certificate.Course.Title,
                InstructorName = certificate.Course.Instructor.FullName,
                IssuedAt = certificate.IssuedAt,
                PdfUrl = $"/Verification/DownloadPdf?code={Uri.EscapeDataString(certificate.VerificationId)}",
                Message = "Certificate is authentic, verified, and officially issued by Lumora."
            };
        }

        public async Task<byte[]?> GenerateCertificatePdfAsync(string verificationId)
        {
            if (string.IsNullOrWhiteSpace(verificationId))
                return null;

            var certificate = await _unitOfWork.Certificates.GetByVerificationIdAsync(verificationId.Trim());
            if (certificate == null)
                return null;

            return await _pdfGenerator.GenerateCertificatePdfAsync(
                certificate.VerificationId,
                certificate.Student.FullName,
                certificate.Course.Title,
                certificate.Course.Instructor.FullName,
                certificate.IssuedAt);
        }
    }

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
