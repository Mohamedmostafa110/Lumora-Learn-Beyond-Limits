namespace Lumora.Infrastructure.Payments
{
    public interface IPaymentGateway
    {
        Task<string> CreatePaymentIntentAsync(decimal amount, string currency, string orderId);
        Task<bool> VerifyPaymentWebhookSignatureAsync(string payload, string signature);
    }
}
