namespace Lumora.Core.DTOs.Ai
{
    public class AiChatResultDto
    {
        public bool Success { get; init; }
        public string? Answer { get; init; }
        public string? ErrorMessage { get; init; }
        public int StatusCode { get; init; }

        public static AiChatResultDto Ok(string answer) => new()
        {
            Success = true,
            Answer = answer,
            StatusCode = 200
        };

        public static AiChatResultDto Fail(int statusCode, string errorMessage) => new()
        {
            Success = false,
            ErrorMessage = errorMessage,
            StatusCode = statusCode
        };
    }
}
