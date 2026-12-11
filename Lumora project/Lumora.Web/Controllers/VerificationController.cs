using Lumora.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lumora.Controllers
{
    [AllowAnonymous]
    public class VerificationController : Controller
    {
        private readonly ICertificateVerificationService _verificationService;

        public VerificationController(ICertificateVerificationService verificationService)
        {
            _verificationService = verificationService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return View();
            }

            var result = await _verificationService.VerifyCertificateAsync(code);
            return View(result);
        }

        [HttpGet]
        public async Task<IActionResult> DownloadPdf(string? code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return BadRequest("Certificate verification code is required.");

            var pdfBytes = await _verificationService.GenerateCertificatePdfAsync(code);
            if (pdfBytes == null || pdfBytes.Length == 0)
                return NotFound();

            var safeFileName = $"Lumora-Certificate-{code.Trim()}.pdf";
            return File(pdfBytes, "application/pdf", safeFileName);
        }
    }
}
