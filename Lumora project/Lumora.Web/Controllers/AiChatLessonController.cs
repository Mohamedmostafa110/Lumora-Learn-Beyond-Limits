using Lumora.Common.Constants;
using Lumora.Core.DTOs.Ai;
using Lumora.Core.Services.Interfaces;
using Lumora.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Lumora.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [EnableRateLimiting("AiChatPolicy")]
    public class AiChatLessonController : ControllerBase
    {
        private readonly ILessonAiChatService _lessonAiChatService;

        public AiChatLessonController(ILessonAiChatService lessonAiChatService)
        {
            _lessonAiChatService = lessonAiChatService;
        }

        [HttpPost("ask")]
        public async Task<IActionResult> Ask([FromBody] AskLessonDto dto, CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized(new { error = "Please sign in to use the Lesson AI Assistant." });

            var result = await _lessonAiChatService.AskAboutLessonAsync(
                dto.LessonId,
                dto.Question,
                userId,
                isAdmin: User.IsInRole(PlatformRoles.Admin),
                isInstructor: User.IsInRole(PlatformRoles.Instructor),
                isStudent: User.IsInRole(PlatformRoles.Student),
                cancellationToken: cancellationToken);

            if (!result.Success)
                return StatusCode(result.StatusCode, new { error = result.ErrorMessage });

            return Ok(new { answer = result.Answer });
        }
    }
}
