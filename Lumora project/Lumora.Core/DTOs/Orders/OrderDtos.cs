using Lumora.DTOs.Courses;

namespace Lumora.DTOs.Orders
{
    public class CheckoutRequestDto
    {
        public string StudentId { get; set; } = string.Empty;
        public List<string> CourseIds { get; set; } = new();
        public string? CouponCode { get; set; }
        public string PaymentProvider { get; set; } = "Stripe (Test Mode)";
        public string? VerificationEmail { get; set; }
        public string? OtpCode { get; set; }
    }

    public class CheckoutPageDto
    {
        public string StudentEmail { get; set; } = string.Empty;
        public List<CourseCardDto> Items { get; set; } = new();
        public decimal OriginalTotal => Items.Sum(i => i.Price);
        public decimal CourseDiscountTotal => Items.Sum(i => Math.Min(i.Price, i.Discount));
        public decimal SubTotal => Items.Sum(i => i.FinalPrice);
        public List<string> AlreadyEnrolledCourseTitles { get; set; } = new();
    }

    public class CouponValidationResultDto
    {
        public bool IsValid { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? CouponCode { get; set; }
        public decimal SubTotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalTotal { get; set; }
    }

    public class OrderSummaryDto
    {
        public string OrderId { get; set; } = string.Empty;
        public decimal SubTotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public string Currency { get; set; } = "USD";
        public OrderStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public string PaymentProvider { get; set; } = "Simulated Payment (Test Mode)";
        public string? PaymentReference { get; set; }
        public string? CouponCode { get; set; }
        public List<string> CourseTitles { get; set; } = new();
    }
}
