using Lumora.DTOs.Quizzes;

namespace Lumora.Web.ViewModels.Student
{
    public class StudentQuizCardViewModel
    {
        public string QuizId { get; set; } = "";
        public string Title { get; set; } = "";
        public string CourseTitle { get; set; } = "";
        public string SectionTitle { get; set; } = "";
        public decimal PassingScore { get; set; }
        public int AttemptsCount { get; set; }
        public decimal? BestScore { get; set; }
        public bool IsPassed { get; set; }
    }

    public class TakeQuizViewModel
    {
        public string QuizId { get; set; } = "";
        public string Title { get; set; } = "";
        public decimal PassingScore { get; set; }
        public List<StudentQuestionViewModel> Questions { get; set; } = new();
    }

    public class StudentQuestionViewModel
    {
        public string QuestionId { get; set; } = "";
        public string Prompt { get; set; } = "";
        public string Type { get; set; } = "";
        public decimal Points { get; set; }
        public List<StudentOptionViewModel> Options { get; set; } = new();
    }

    public class StudentOptionViewModel
    {
        public string Id { get; set; } = "";
        public string Text { get; set; } = "";
    }

    public class QuizResultViewModel
    {
        public string QuizTitle { get; set; } = "";
        public decimal Score { get; set; }
        public decimal PassingScore { get; set; }
        public bool IsPassed { get; set; }
        public List<QuestionFeedbackDto> Feedback { get; set; } = new();
    }

    public class QuizHistoryViewModel
    {
        public string QuizTitle { get; set; } = "";
        public string QuizId { get; set; } = "";
        public decimal Score { get; set; }
        public bool IsPassed { get; set; }
        public DateTime AttemptedAt { get; set; }
    }

    public class StudentCertificateViewModel
    {
        public string CertificateId { get; set; } = "";
        public string CourseTitle { get; set; } = "";
        public DateTime IssuedAt { get; set; }
        public string VerificationId { get; set; } = "";
        public string PdfReference { get; set; } = "";
    }
}
