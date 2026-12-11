using Lumora.DTOs.Orders;

namespace Lumora.Services.Interfaces
{
    public interface ICheckoutService
    {
        Task<CheckoutPageDto> GetCheckoutPageAsync(string studentId, IReadOnlyList<string> courseIds);
        Task<CouponValidationResultDto> ValidateCouponAsync(string couponCode, IReadOnlyList<string> courseIds);
        Task<OrderSummaryDto> ProcessCheckoutAsync(CheckoutRequestDto request);
        Task<OrderSummaryDto?> GetOrderConfirmationAsync(string orderId, string studentId);
    }
}
