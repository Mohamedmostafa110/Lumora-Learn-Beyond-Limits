using System;
using System.Collections.Generic;
using System.Text;

namespace Lumora.Models
{
    public class QuestionOption
    {
        public string QuestionOptionId { get; set; }
        public string Body { get; set; } = null!;
        public bool IsCorrect { get; set; }
        public int SortOrder { get; set; }
        public string QuestionId { get; set; }
        public Question Question { get; set; } = null!;
    }
}
