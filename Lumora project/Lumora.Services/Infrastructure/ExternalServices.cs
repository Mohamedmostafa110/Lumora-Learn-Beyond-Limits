using iTextSharp.text;
using iTextSharp.text.pdf;

namespace Lumora.Infrastructure.Payments
{
    public interface IPaymentGateway
    {
        Task<string> CreatePaymentIntentAsync(decimal amount, string currency, string orderId);
        Task<bool> VerifyPaymentWebhookSignatureAsync(string payload, string signature);
    }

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

namespace Lumora.Infrastructure.Pdf
{
    public interface IPdfCertificateGenerator
    {
        Task<byte[]> GenerateCertificatePdfAsync(string verificationId, string studentName, string courseTitle, string instructorName, DateTime issuedDate);
    }

    public class PdfCertificateGenerator : IPdfCertificateGenerator
    {
        private readonly ILogger<PdfCertificateGenerator> _logger;

        public PdfCertificateGenerator(ILogger<PdfCertificateGenerator> logger)
        {
            _logger = logger;
        }

        public Task<byte[]> GenerateCertificatePdfAsync(string verificationId, string studentName, string courseTitle, string instructorName, DateTime issuedDate)
        {
            _logger.LogInformation("Generating iTextSharp PDF certificate {VerificationId} for {StudentName}", verificationId, studentName);

            var midnightNavy = new BaseColor(13, 27, 42);
            var champagneGold = new BaseColor(184, 142, 62);
            var warmIvory = new BaseColor(252, 250, 245);
            var slateGray = new BaseColor(100, 116, 139);
            var subtleLine = new BaseColor(226, 218, 200);

            using var ms = new MemoryStream();
            var pageSize = PageSize.A4.Rotate();
            using (var document = new Document(pageSize, 64f, 64f, 56f, 52f))
            {
                var writer = PdfWriter.GetInstance(document, ms);
                document.Open();

                var w = pageSize.Width;
                var h = pageSize.Height;
                var bg = writer.DirectContentUnder;
                var cb = writer.DirectContent;

                // Ivory page background + frames drawn on DirectContentUnder so all body text sits clearly on top
                bg.SaveState();
                bg.SetColorFill(warmIvory);
                bg.Rectangle(0, 0, w, h);
                bg.Fill();

                bg.SetColorStroke(midnightNavy);
                bg.SetLineWidth(5f);
                bg.Rectangle(24f, 24f, w - 48f, h - 48f);
                bg.Stroke();

                bg.SetColorStroke(champagneGold);
                bg.SetLineWidth(1.5f);
                bg.Rectangle(34f, 34f, w - 68f, h - 68f);
                bg.Stroke();
                bg.RestoreState();

                var brandFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 20f, midnightNavy);
                var subBrandFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8.5f, champagneGold);
                var boardFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9.5f, midnightNavy);
                var metaFont = FontFactory.GetFont(FontFactory.COURIER_BOLD, 9f, slateGray);
                var badgeFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10.5f, champagneGold);
                var labelFont = FontFactory.GetFont(FontFactory.HELVETICA, 11.5f, slateGray);
                var recipientFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 28f, midnightNavy);
                var courseFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 18f, midnightNavy);
                var bodyFont = FontFactory.GetFont(FontFactory.HELVETICA, 10.5f, slateGray);
                var sigScriptFont = FontFactory.GetFont(FontFactory.TIMES_BOLDITALIC, 14f, midnightNavy);
                var sigNameFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f, midnightNavy);
                var sigTitleFont = FontFactory.GetFont(FontFactory.HELVETICA, 8.5f, slateGray);
                var sealGoldFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8.5f, champagneGold);
                var sealWhiteFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10f, BaseColor.White);

                // Header table
                var headerTable = new PdfPTable(2) { WidthPercentage = 100f };
                headerTable.SetWidths(new[] { 1f, 1f });

                var leftHeader = new PdfPCell { Border = Rectangle.NO_BORDER, PaddingBottom = 10f };
                leftHeader.AddElement(new Paragraph("LUMORA", brandFont));
                leftHeader.AddElement(new Paragraph("LEARN BEYOND LIMITS", subBrandFont));

                var rightHeader = new PdfPCell { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_RIGHT, PaddingBottom = 10f };
                var boardP = new Paragraph("LUMORA CERTIFICATION BOARD", boardFont) { Alignment = Element.ALIGN_RIGHT };
                var idP = new Paragraph($"ID: {verificationId}", metaFont) { Alignment = Element.ALIGN_RIGHT };
                rightHeader.AddElement(boardP);
                rightHeader.AddElement(idP);

                headerTable.AddCell(leftHeader);
                headerTable.AddCell(rightHeader);
                document.Add(headerTable);

                // Top divider line
                var divider = new PdfPTable(1) { WidthPercentage = 100f, SpacingAfter = 28f };
                divider.AddCell(new PdfPCell
                {
                    Border = Rectangle.BOTTOM_BORDER,
                    BorderColorBottom = subtleLine,
                    BorderWidthBottom = 1f,
                    FixedHeight = 4f
                });
                document.Add(divider);

                // Certificate body (drawn cleanly on top of DirectContentUnder)
                document.Add(new Paragraph("CERTIFICATE OF COMPLETION & ARCHITECTURAL MASTERY", badgeFont)
                {
                    Alignment = Element.ALIGN_CENTER,
                    SpacingAfter = 14f
                });

                document.Add(new Paragraph("This certifies that", labelFont)
                {
                    Alignment = Element.ALIGN_CENTER,
                    SpacingAfter = 10f
                });

                document.Add(new Paragraph(studentName, recipientFont)
                {
                    Alignment = Element.ALIGN_CENTER,
                    SpacingAfter = 14f
                });

                document.Add(new Paragraph("has successfully completed the comprehensive curriculum", labelFont)
                {
                    Alignment = Element.ALIGN_CENTER,
                    SpacingAfter = 10f
                });

                document.Add(new Paragraph(courseTitle, courseFont)
                {
                    Alignment = Element.ALIGN_CENTER,
                    SpacingAfter = 14f
                });

                document.Add(new Paragraph("demonstrating verified mastery across all curriculum modules, lectures, and assessments.", bodyFont)
                {
                    Alignment = Element.ALIGN_CENTER,
                    SpacingAfter = 16f
                });

                // Fixed-position bottom divider + signatures + centered gold/navy seal
                cb.SaveState();
                cb.SetColorStroke(subtleLine);
                cb.SetLineWidth(1f);
                cb.MoveTo(64f, 170f);
                cb.LineTo(w - 64f, 170f);
                cb.Stroke();

                // Left & Right signature underlines
                cb.SetColorStroke(midnightNavy);
                cb.SetLineWidth(0.8f);
                cb.MoveTo(100f, 124f);
                cb.LineTo(250f, 124f);
                cb.Stroke();

                cb.MoveTo(w - 250f, 124f);
                cb.LineTo(w - 100f, 124f);
                cb.Stroke();

                // Center Verified Seal (Navy disc + Champagne Gold double ring)
                var sealX = w / 2f;
                var sealY = 120f;
                cb.SetColorStroke(champagneGold);
                cb.SetLineWidth(1.6f);
                cb.Circle(sealX, sealY, 34f);
                cb.Stroke();

                cb.SetColorFill(midnightNavy);
                cb.Circle(sealX, sealY, 29f);
                cb.Fill();
                cb.RestoreState();

                // Left signature text
                ColumnText.ShowTextAligned(cb, Element.ALIGN_CENTER, new Phrase(instructorName, sigScriptFont), 175f, 130f, 0f);
                ColumnText.ShowTextAligned(cb, Element.ALIGN_CENTER, new Phrase(instructorName, sigNameFont), 175f, 111f, 0f);
                ColumnText.ShowTextAligned(cb, Element.ALIGN_CENTER, new Phrase("Principal Course Instructor", sigTitleFont), 175f, 98f, 0f);

                // Seal text inside disc + Issue Date below
                ColumnText.ShowTextAligned(cb, Element.ALIGN_CENTER, new Phrase("VERIFIED", sealGoldFont), sealX, sealY + 4f, 0f);
                ColumnText.ShowTextAligned(cb, Element.ALIGN_CENTER, new Phrase(issuedDate.Year.ToString(), sealWhiteFont), sealX, sealY - 10f, 0f);
                ColumnText.ShowTextAligned(cb, Element.ALIGN_CENTER, new Phrase($"Issued: {issuedDate:MMMM dd, yyyy}", sigNameFont), sealX, 70f, 0f);

                // Right signature text
                ColumnText.ShowTextAligned(cb, Element.ALIGN_CENTER, new Phrase("LUMORA Board", sigScriptFont), w - 175f, 130f, 0f);
                ColumnText.ShowTextAligned(cb, Element.ALIGN_CENTER, new Phrase("LUMORA Board", sigNameFont), w - 175f, 111f, 0f);
                ColumnText.ShowTextAligned(cb, Element.ALIGN_CENTER, new Phrase("Dean of Curriculum", sigTitleFont), w - 175f, 98f, 0f);

                // Bottom ledger verification note
                ColumnText.ShowTextAligned(
                    cb,
                    Element.ALIGN_CENTER,
                    new Phrase($"Official LUMORA Credential Ledger • Verification Code: {verificationId}", sigTitleFont),
                    w / 2f,
                    44f,
                    0f);

                document.Close();
            }

            return Task.FromResult(ms.ToArray());
        }
    }
}
