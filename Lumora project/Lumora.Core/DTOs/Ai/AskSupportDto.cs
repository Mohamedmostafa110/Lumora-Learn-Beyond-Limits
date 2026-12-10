using System.ComponentModel.DataAnnotations;

namespace Lumora.Core.DTOs.Ai
{
    public class AskSupportDto
    {
        [Required(ErrorMessage = "Please enter your question first.")]
        [StringLength(500, MinimumLength = 2, ErrorMessage = "Question must be between 2 and 500 characters.")]
        public string Question { get; set; } = string.Empty;
    }
}
