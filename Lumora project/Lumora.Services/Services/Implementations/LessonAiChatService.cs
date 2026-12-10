using Lumora.Core.DTOs.Ai;
using Lumora.Core.Services.Interfaces;
using Lumora.Models;
using Lumora.Models.Enums;
using Lumora.Repositories.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace Lumora.Services.Services.Implementations
{
    public class LessonAiChatService : ILessonAiChatService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAiService _aiService;
        private readonly HttpClient _httpClient;
        private readonly string? _cloudName;
        private readonly ILogger<LessonAiChatService> _logger;

        public LessonAiChatService(
            IUnitOfWork unitOfWork,
            IAiService aiService,
            HttpClient httpClient,
            IConfiguration config,
            ILogger<LessonAiChatService> logger)
        {
            _unitOfWork = unitOfWork;
            _aiService = aiService;
            _httpClient = httpClient;
            _cloudName = config["Cloudinary:CloudName"];
            _logger = logger;
        }

        public async Task<AiChatResultDto> AskAboutLessonAsync(
            string lessonId,
            string question,
            string userId,
            bool isAdmin,
            bool isInstructor,
            bool isStudent,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(lessonId))
                return AiChatResultDto.Fail(400, "LessonId is required.");

            var trimmedQuestion = question?.Trim();
            if (string.IsNullOrWhiteSpace(trimmedQuestion))
                return AiChatResultDto.Fail(400, "Please type your question first.");

            if (trimmedQuestion.Length > 500)
                return AiChatResultDto.Fail(400, "Question must be 500 characters or fewer.");

            var lesson = await _unitOfWork.MediaQuizzes.GetLessonWithMediaAsync(lessonId.Trim());
            if (lesson is null)
                return AiChatResultDto.Fail(404, "Lesson not found.");

            var hasAccess = await HasLessonAccessAsync(lesson.CourseId, userId, isAdmin, isInstructor, isStudent);
            if (!hasAccess)
                return AiChatResultDto.Fail(403, "You must be enrolled in this course to use the Lesson AI Assistant.");

            var transcript = lesson.Transcript;
            if (string.IsNullOrWhiteSpace(transcript))
            {
                var fetchResult = await FetchAndCacheTranscriptAsync(lesson, cancellationToken);
                if (!fetchResult.Success)
                    return fetchResult;

                transcript = fetchResult.Answer!;
            }

            return await _aiService.AskAboutLessonAsync(transcript, trimmedQuestion, cancellationToken);
        }

        private async Task<bool> HasLessonAccessAsync(
            string courseId,
            string userId,
            bool isAdmin,
            bool isInstructor,
            bool isStudent)
        {
            if (isAdmin)
                return true;

            if (string.IsNullOrWhiteSpace(userId))
                return false;

            if (isInstructor)
            {
                var instructor = await _unitOfWork.Instructors.FirstOrDefaultAsync(i => i.UserId == userId);
                if (instructor != null)
                {
                    var course = await _unitOfWork.Courses.GetByIdAsync(courseId);
                    if (course != null && course.InstructorId == instructor.InstructorId)
                        return true;
                }
            }

            if (isStudent)
            {
                var student = await _unitOfWork.Students.FirstOrDefaultAsync(s => s.UserId == userId);
                if (student != null)
                {
                    var enrollments = await _unitOfWork.Enrollments.FindAsync(
                        e => e.StudentId == student.StudentId && e.CourseId == courseId);

                    if (enrollments.Any(e => e.Status != EnrollmentStatus.Cancelled))
                        return true;
                }
            }

            return false;
        }

        private async Task<AiChatResultDto> FetchAndCacheTranscriptAsync(
            Lesson lesson,
            CancellationToken cancellationToken)
        {
            var videoAsset = lesson.MediaAssets
                .Where(m => m.ContentType != null &&
                            m.ContentType.StartsWith("video/", StringComparison.OrdinalIgnoreCase) &&
                            m.ProcessingStatus == MediaProcessingStatus.Ready)
                .OrderByDescending(m => m.UploadedAt)
                .FirstOrDefault();

            if (videoAsset is null || string.IsNullOrWhiteSpace(videoAsset.StorageKey))
                return AiChatResultDto.Fail(400, "No video is available for this lesson yet.");

            if (string.IsNullOrWhiteSpace(_cloudName))
            {
                _logger.LogError("Cloudinary:CloudName is not configured.");
                return AiChatResultDto.Fail(503, "Transcript service is temporarily unavailable.");
            }

            var transcriptUrl = $"https://res.cloudinary.com/{_cloudName}/raw/upload/{videoAsset.StorageKey}.transcript";

            string rawJson;
            try
            {
                using var response = await _httpClient.GetAsync(transcriptUrl, cancellationToken);
                if (!response.IsSuccessStatusCode)
                    return AiChatResultDto.Fail(400, "The lesson transcript is still processing. Please try again in a minute.");

                rawJson = await response.Content.ReadAsStringAsync(cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _logger.LogWarning(ex, "Failed to fetch transcript for lesson {LessonId}.", lesson.LessonId);
                return AiChatResultDto.Fail(503, "Unable to load the lesson transcript right now. Please try again shortly.");
            }

            string cleaned;
            try
            {
                cleaned = TranscriptCleaner.Clean(rawJson);
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Invalid transcript JSON for lesson {LessonId}.", lesson.LessonId);
                return AiChatResultDto.Fail(400, "The lesson transcript is not ready yet. Please try again shortly.");
            }

            if (string.IsNullOrWhiteSpace(cleaned))
                return AiChatResultDto.Fail(400, "Transcript is empty or unavailable for this lesson.");

            var trackedLesson = await _unitOfWork.Repository<Lesson>().GetByIdAsync(lesson.LessonId);
            if (trackedLesson != null)
            {
                trackedLesson.Transcript = cleaned;
                await _unitOfWork.CompleteAsync();
            }

            return AiChatResultDto.Ok(cleaned);
        }
    }
}
