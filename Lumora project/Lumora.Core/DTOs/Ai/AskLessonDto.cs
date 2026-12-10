using System.ComponentModel.DataAnnotations;

namespace Lumora.Core.DTOs.Ai
{
    public class AskLessonDto
    {
        [Required(ErrorMessage = "LessonId is required.")]
        public string LessonId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter a question first.")]
        [StringLength(500, MinimumLength = 2, ErrorMessage = "Question must be between 2 and 500 characters.")]
        public string Question { get; set; } = string.Empty;
    }
}
