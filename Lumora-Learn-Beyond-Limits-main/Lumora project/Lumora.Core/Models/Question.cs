using System;
using System.Collections.Generic;
using System.Text;

namespace Lumora.Models
{
    public class Question
    {
        public string QuestionId { get; set; }
        public string Prompt { get; set; } = null!;
        public QuestionType Type { get; set; }
        public string? CorrectAnswer { get; set; }
        public string? Explanation { get; set; }
        public decimal Points { get; set; } = 1m;
        public int SortOrder { get; set; }
        public string QuizId { get; set; } = null!;
        public Quiz Quiz { get; set; } = null!;
        public ICollection<QuestionOption> Options { get; set; } = new List<QuestionOption>();
        public ICollection<AttemptAnswer> AttemptAnswers { get; set; } = new List<AttemptAnswer>();
    }
}
