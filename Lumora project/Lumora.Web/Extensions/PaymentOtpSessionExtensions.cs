using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Lumora.Extensions
{
    public sealed class PaymentOtpChallenge
    {
        public string StudentId { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string CodeHash { get; set; } = string.Empty;
        public string CourseIdsSignature { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
        public int FailedAttempts { get; set; }
    }

    public static class PaymentOtpSessionExtensions
    {
        private const string PaymentOtpSessionKey = "Lumora.PaymentOtp";

        public static PaymentOtpChallenge? GetPaymentOtpChallenge(this ISession session)
        {
            var raw = session.GetString(PaymentOtpSessionKey);
            if (string.IsNullOrWhiteSpace(raw))
                return null;

            try
            {
                return JsonSerializer.Deserialize<PaymentOtpChallenge>(raw);
            }
            catch
            {
                return null;
            }
        }

        public static void SavePaymentOtpChallenge(this ISession session, PaymentOtpChallenge challenge)
        {
            session.SetString(PaymentOtpSessionKey, JsonSerializer.Serialize(challenge));
        }

        public static void ClearPaymentOtpChallenge(this ISession session)
        {
            session.Remove(PaymentOtpSessionKey);
        }

        public static string BuildCourseIdsSignature(IEnumerable<string> courseIds)
        {
            return string.Join(
                ",",
                courseIds
                    .Where(id => !string.IsNullOrWhiteSpace(id))
                    .Select(id => id.Trim())
                    .Distinct(StringComparer.Ordinal)
                    .OrderBy(id => id, StringComparer.Ordinal));
        }

        public static string HashOtpCode(string studentId, string normalizedEmail, string otpCode)
        {
            var payload = $"{studentId}|{normalizedEmail}|{otpCode}";
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
            return Convert.ToHexString(bytes);
        }

        public static bool VerifyOtpHash(string storedHash, string studentId, string normalizedEmail, string candidateCode)
        {
            if (string.IsNullOrWhiteSpace(storedHash) || string.IsNullOrWhiteSpace(candidateCode))
                return false;

            var candidateHash = HashOtpCode(studentId, normalizedEmail, candidateCode);
            var storedBytes = Encoding.UTF8.GetBytes(storedHash);
            var candidateBytes = Encoding.UTF8.GetBytes(candidateHash);
            return storedBytes.Length == candidateBytes.Length
                && CryptographicOperations.FixedTimeEquals(storedBytes, candidateBytes);
        }
    }
}
