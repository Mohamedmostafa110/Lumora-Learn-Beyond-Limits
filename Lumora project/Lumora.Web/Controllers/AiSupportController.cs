using Lumora.Core.DTOs.Ai;
using Lumora.Core.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Lumora.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [AllowAnonymous]
    [EnableRateLimiting("AiChatPolicy")]
    public class AiSupportController : ControllerBase
    {
        private readonly IPlatformSupportAiService _supportAiService;

        public AiSupportController(IPlatformSupportAiService supportAiService)
        {
            _supportAiService = supportAiService;
        }

        [HttpPost("ask")]
        public async Task<IActionResult> Ask([FromBody] AskSupportDto dto, CancellationToken cancellationToken)
        {
            var result = await _supportAiService.AskSupportAsync(dto.Question, cancellationToken);

            if (!result.Success)
                return StatusCode(result.StatusCode, new { error = result.ErrorMessage });

            return Ok(new { answer = result.Answer });
        }
    }
}
