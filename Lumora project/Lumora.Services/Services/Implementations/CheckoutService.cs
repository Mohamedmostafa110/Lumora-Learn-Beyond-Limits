using Lumora.Common.Exceptions;
using Lumora.DTOs.Courses;
using Lumora.DTOs.Orders;
using Lumora.Infrastructure.Payments;
using Lumora.Models;
using Lumora.Repositories.Interfaces;
using Lumora.Services.Interfaces;
using Lumora.Services.Strategies;
using Microsoft.Extensions.Logging;

namespace Lumora.Services.Implementations
{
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
}
