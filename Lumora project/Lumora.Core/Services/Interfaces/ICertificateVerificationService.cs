using Lumora.DTOs.Certificates;

namespace Lumora.Services.Interfaces
{
    public interface ICertificateVerificationService
    {
        Task<CertificateVerificationResultDto> VerifyCertificateAsync(string verificationId);
        Task<byte[]?> GenerateCertificatePdfAsync(string verificationId);
    }
}
