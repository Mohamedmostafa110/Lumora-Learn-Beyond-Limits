namespace Lumora.Infrastructure.Payments
{
    public class StripePaymentGateway : IPaymentGateway
    {
        private readonly ILogger<StripePaymentGateway> _logger;

        public StripePaymentGateway(ILogger<StripePaymentGateway> logger)
        {
            _logger = logger;
        }

        public async Task<string> CreatePaymentIntentAsync(decimal amount, string currency, string orderId)
        {
            _logger.LogInformation("Creating Stripe test payment intent for Order #{OrderId}, Amount: {Amount} {Currency}", orderId, amount, currency);
            await Task.Delay(50);
            return $"pi_test_{Guid.NewGuid():N}";
        }

        public async Task<bool> VerifyPaymentWebhookSignatureAsync(string payload, string signature)
        {
            await Task.Delay(10);
            return true;
        }
    }
}
