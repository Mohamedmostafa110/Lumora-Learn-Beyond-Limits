using System;

namespace Lumora.Models
{
    public class QuestionOption
    {
        public string QuestionOptionId { get; set; }
        public string Text { get; set; } = null!;
        public bool IsCorrect { get; set; }
        public int SortOrder { get; set; }
        public string QuestionId { get; set; } = null!;
        public Question Question { get; set; } = null!;
    }
}
