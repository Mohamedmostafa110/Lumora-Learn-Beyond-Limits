using Lumora.DTOs.Quizzes;

namespace Lumora.Services.Interfaces
{
    public interface IQuizService
    {
        Task<QuizEvaluationResultDto> SubmitQuizAttemptAsync(
            string studentId,
            QuizSubmissionDto submission);
    }
}
