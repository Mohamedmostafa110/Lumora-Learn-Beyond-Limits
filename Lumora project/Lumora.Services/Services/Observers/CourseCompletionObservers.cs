
using Lumora.Infrastructure.Email;
using Lumora.Models;
using Lumora.Models.Enums;
using Lumora.Repositories.Interfaces;
using Lumora.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace Lumora.Services.Observers
{
    public interface ICourseCompletionObserver
    {
        Task OnCourseCompletedAsync(string studentId, string courseId);
    }

    public class CertificateGenerationObserver : ICourseCompletionObserver
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmailService _emailService;
        private readonly EmailSettings _emailSettings;
        private readonly ILogger<CertificateGenerationObserver> _logger;

        public CertificateGenerationObserver(
            IUnitOfWork unitOfWork,
            IEmailService emailService,
            IOptions<EmailSettings> emailOptions,
            ILogger<CertificateGenerationObserver> logger)
        {
            _unitOfWork = unitOfWork;
            _emailService = emailService;
            _emailSettings = emailOptions.Value;
            _logger = logger;
        }

        public async Task OnCourseCompletedAsync(
            string studentId,
            string courseId)
        {
            // 1. Get student enrollment and lesson progress
            var enrollment = await _unitOfWork.Enrollments
                .GetEnrollmentWithLessonsProgressAsync(
                    studentId, courseId);

            if (enrollment == null ||
                enrollment.Status == EnrollmentStatus.Cancelled)
                return;

            // 2. Check that all lessons are completed
            var lessons = enrollment.Course.Sections
                .SelectMany(s => s.Lessons)
                .ToList();

            bool allLessonsCompleted = lessons.Count > 0 &&
                lessons.All(l => enrollment.LessonProgresses.Any(p =>
                    p.LessonId == l.LessonId && p.IsCompleted));

            if (!allLessonsCompleted)
                return;

            // 3. Get all quizzes in the course
            var course = await _unitOfWork.MediaQuizzes
                .GetCourseWithMediaAndQuizzesAsync(courseId);

            if (course == null)
                return;

            var quizIds = course.Sections
                .SelectMany(s => s.Quizzes)
                .Select(q => q.QuizId)
                .Distinct()
                .ToList();

            // 4. Check that every quiz has a passed attempt
            foreach (var quizId in quizIds)
            {
                var attempts = await _unitOfWork.QuizAttempts
                    .FindAsync(a =>
                        a.StudentId == studentId &&
                        a.QuizId == quizId);

                if (!attempts.Any(a => a.IsPassed))
                {
                    _logger.LogInformation(
                        "Certificate not issued: Quiz {QuizId} is not passed.",
                        quizId);

                    return;
                }
            }

            // 5. Mark enrollment as completed
            if (enrollment.Status != EnrollmentStatus.Completed)
            {
                enrollment.Status = EnrollmentStatus.Completed;
                enrollment.CompletedAt = DateTime.UtcNow;

                _unitOfWork.Enrollments.Update(enrollment);
                await _unitOfWork.CompleteAsync();
            }

            // 6. Prevent duplicate certificates
            var existing = await _unitOfWork.Certificates
                .FirstOrDefaultAsync(c =>
                    c.StudentId == studentId &&
                    c.CourseId == courseId);

            if (existing != null)
                return;

            // 7. Generate certificate
            var randomPart = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper();

            var verificationId = $"LUM-{DateTime.UtcNow.Year}-{randomPart}";

            var certificate = new Certificate
            {
                CertificateId = Guid.NewGuid().ToString(),
                StudentId = studentId,
                CourseId = courseId,
                VerificationId = verificationId,
                PdfReference =
                    $"/Verification/DownloadPdf?code={verificationId}",
                IssuedAt = DateTime.UtcNow
            };

            await _unitOfWork.Certificates.AddAsync(certificate);
            await _unitOfWork.CompleteAsync();

            _logger.LogInformation(
                "Certificate successfully created: {VerificationId}",
                verificationId);

            // Notify student that their certificate is ready to claim
            try
            {
                var student = await _unitOfWork.Students.GetByIdAsync(studentId);
                if (student != null && !string.IsNullOrWhiteSpace(student.Email))
                {
                    var baseUrl = string.IsNullOrWhiteSpace(_emailSettings.AppBaseUrl)
                        ? "http://localhost:5000"
                        : _emailSettings.AppBaseUrl.TrimEnd('/');

                    var certificateUrl = $"{baseUrl}/Student/CertificateDetails/{certificate.CertificateId}";

                    await _emailService.SendCertificateIssuedEmailAsync(
                        toEmail: student.Email,
                        studentName: student.FullName,
                        courseTitle: course.Title,
                        verificationId: verificationId,
                        certificateUrl: certificateUrl);
                }
            }
            catch (Exception emailEx)
            {
                _logger.LogWarning(emailEx, "Certificate {VerificationId} issued, but sending notification email failed.", verificationId);
            }
        }
    }
}
