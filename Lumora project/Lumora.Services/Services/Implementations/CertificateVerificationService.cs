using Lumora.DTOs.Certificates;
using Lumora.Infrastructure.Pdf;
using Lumora.Repositories.Interfaces;
using Lumora.Services.Interfaces;

namespace Lumora.Services.Implementations
{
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
}
