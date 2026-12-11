namespace Lumora.Infrastructure.Pdf
{
    public interface IPdfCertificateGenerator
    {
        Task<byte[]> GenerateCertificatePdfAsync(string verificationId, string studentName, string courseTitle, string instructorName, DateTime issuedDate);
    }
}
