using Lumora.Core.DTOs.Ai;
using Lumora.Core.Services.Interfaces;
using Lumora.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;


namespace Lumora.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AiChatLessonController : ControllerBase
    {
        private readonly AppDbContext _context; 
        private readonly IAiService _aiService;
        private readonly HttpClient _httpClient;
        private readonly string _cloudName;

        public AiChatLessonController(
            AppDbContext context,
            IAiService aiService,
            IHttpClientFactory httpClientFactory,
            IConfiguration config)
        {
            _context = context;
            _aiService = aiService;
            _httpClient = httpClientFactory.CreateClient();
            _cloudName = config["Cloudinary:CloudName"]!; 
        }

        [HttpPost("ask")]

        public async Task<IActionResult> Ask([FromBody] AskLessonDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.LessonId))
                return BadRequest("LessonId is required.");

            if (string.IsNullOrWhiteSpace(dto.Question))
                return BadRequest("Please type question first");

            var lesson = await _context.Lessons.Include(l => l.MediaAssets).FirstOrDefaultAsync(l => l.LessonId == dto.LessonId);
            if (lesson is null)
                return NotFound("Lesson not found.");

            if (string.IsNullOrWhiteSpace(lesson.Transcript))
            {
                var videoAsset = lesson.MediaAssets
                    .Where(m => m.ContentType != null && m.ContentType.StartsWith("video/") && m.ProcessingStatus == MediaProcessingStatus.Ready)
                    .OrderByDescending(m => m.UploadedAt)
                    .FirstOrDefault();

                if (videoAsset is null || string.IsNullOrEmpty(videoAsset.StorageKey))
                    return BadRequest("No video found for this lesson.");

                var transcriptUrl = $"https://res.cloudinary.com/{_cloudName}/raw/upload/{videoAsset.StorageKey}.transcript";
                var response = await _httpClient.GetAsync(transcriptUrl);

                if (!response.IsSuccessStatusCode)
                    return BadRequest("Transcript is still processing. Please try again in a minute.");

                var rawJson = await response.Content.ReadAsStringAsync();
                var cleaned = TranscriptCleaner.Clean(rawJson);
                if (string.IsNullOrWhiteSpace(cleaned))
                    return BadRequest("Transcript is empty or unavailable for this lesson.");

                lesson.Transcript = cleaned;
                await _context.SaveChangesAsync();
            }

            var answer = await _aiService.AskAboutLessonAsync(lesson.Transcript, dto.Question);
            return Ok(new { answer });
        }
    }
}