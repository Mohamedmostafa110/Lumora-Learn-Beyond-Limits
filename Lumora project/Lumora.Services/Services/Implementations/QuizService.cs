
using Lumora.DTOs.Quizzes;
using Lumora.Models;
using Lumora.Models.Enums;
using Lumora.Repositories.Interfaces;
using Lumora.Services.Interfaces;
using Lumora.Services.Observers;

namespace Lumora.Services.Services.Implementations
{
    public class QuizService : IQuizService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICourseCompletionObserver _courseCompletionObserver;

        public QuizService(
        IUnitOfWork unitOfWork,
        ICourseCompletionObserver courseCompletionObserver)
        {
            _unitOfWork = unitOfWork;
            _courseCompletionObserver = courseCompletionObserver;
        }

        public async Task<QuizEvaluationResultDto> SubmitQuizAttemptAsync(
            string studentId,
            QuizSubmissionDto submission)
        {
            if (string.IsNullOrWhiteSpace(studentId))
                throw new ArgumentException("Student ID is required.");

            if (submission == null)
                throw new ArgumentNullException(nameof(submission));

            if (string.IsNullOrWhiteSpace(submission.QuizId))
                throw new ArgumentException("Quiz ID is required.");

            // 1. Get quiz with its questions and options
            var quiz = await _unitOfWork.MediaQuizzes
                .GetQuizWithQuestionsAsync(submission.QuizId);

            if (quiz == null)
                throw new KeyNotFoundException("Quiz not found.");

            // 2. Verify student enrollment in the quiz course
            var enrollments = await _unitOfWork.Repository<Enrollment>()
                .FindAsync(e =>
                    e.StudentId == studentId &&
                    e.CourseId == quiz.CourseId);

            var validEnrollment = enrollments.Any(e =>
                e.Status != EnrollmentStatus.Cancelled);

            if (!validEnrollment)
                throw new UnauthorizedAccessException(
                    "You are not enrolled in this course.");

            // 3. Validate submitted question IDs
            var questions = quiz.Questions
                .OrderBy(q => q.SortOrder)
                .ToList();

            var questionIds = questions
                .Select(q => q.QuestionId)
                .ToHashSet();

            if (submission.Answers.Keys.Any(id => !questionIds.Contains(id)))
                throw new ArgumentException(
                    "Submission contains invalid question IDs.");

            // 4. Evaluate answers
            decimal totalPoints = questions.Sum(q => q.Points);
            decimal earnedPoints = 0;

            var feedback = new List<QuestionFeedbackDto>();
            var attemptAnswers = new List<AttemptAnswer>();

            foreach (var question in questions)
            {
                submission.Answers.TryGetValue(
                    question.QuestionId, out var response);

                response ??= string.Empty;

                bool isCorrect = EvaluateAnswer(question, response);

                if (isCorrect)
                    earnedPoints += question.Points;

                feedback.Add(new QuestionFeedbackDto
                {
                    QuestionId = question.QuestionId,
                    Prompt = question.Prompt,
                    UserResponse = response,
                    IsCorrect = isCorrect,
                    Explanation = question.Explanation
                });

                attemptAnswers.Add(new AttemptAnswer
                {
                    AttemptAnswerId = Guid.NewGuid().ToString(),
                    Response = response,
                    IsCorrect = isCorrect,
                    QuestionId = question.QuestionId
                });
            }

            // 5. Calculate percentage score
            decimal score = totalPoints > 0
                ? decimal.Round(
                    earnedPoints / totalPoints * 100m, 2)
                : 0m;

            bool isPassed = score >= quiz.PassingScore;

            // 6. Create quiz attempt
            var attemptId = Guid.NewGuid().ToString();

            var attempt = new QuizAttempt
            {
                QuizAttemptId = attemptId,
                QuizId = quiz.QuizId,
                StudentId = studentId,
                Score = score,
                IsPassed = isPassed,
                AttemptedAt = DateTime.UtcNow
            };

            // 7. Save attempt and answers together
            await _unitOfWork.BeginTransactionAsync();

            try
            {
                await _unitOfWork.QuizAttempts.AddAsync(attempt);

                foreach (var answer in attemptAnswers)
                {
                    answer.QuizAttemptId = attemptId;
                }

                await _unitOfWork.Repository<AttemptAnswer>()
                    .AddRangeAsync(attemptAnswers);

                await _unitOfWork.CommitTransactionAsync();
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }

            // Check certificate eligibility after a successful quiz
            if (isPassed)
            {
                await _courseCompletionObserver.OnCourseCompletedAsync(
                    studentId,
                    quiz.CourseId);
            }

            // 8. Return evaluation result
            return new QuizEvaluationResultDto
            {
                QuizAttemptId = attemptId,
                Score = score,
                PassingScore = quiz.PassingScore,
                IsPassed = isPassed,
                Feedback = feedback
            };
        }

        private static bool EvaluateAnswer(
            Question question,
            string response)
        {
            if (string.IsNullOrWhiteSpace(response))
                return false;

            var normalizedResponse = response.Trim();

            switch (question.Type)
            {
                case QuestionType.SingleChoice:
                    {
                        var selectedOption = question.Options
                            .FirstOrDefault(o =>
                                o.QuestionOptionId == normalizedResponse);

                        if (selectedOption != null)
                            return selectedOption.IsCorrect;

                        return question.Options.Count == 0 &&
                            string.Equals(
                                normalizedResponse,
                                question.CorrectAnswer?.Trim(),
                                StringComparison.OrdinalIgnoreCase);
                    }

                case QuestionType.MultipleChoice:
                    {
                        var selectedIds = normalizedResponse
                            .Split(
                                new[] { ',', ';', '|' },
                                StringSplitOptions.RemoveEmptyEntries |
                                StringSplitOptions.TrimEntries)
                            .ToHashSet(StringComparer.Ordinal);

                        var correctIds = question.Options
                            .Where(o => o.IsCorrect)
                            .Select(o => o.QuestionOptionId)
                            .ToHashSet(StringComparer.Ordinal);

                        return correctIds.Count > 0 &&
                            selectedIds.SetEquals(correctIds);
                    }

                case QuestionType.TrueFalse:
                    {
                        var selectedOption = question.Options
                            .FirstOrDefault(o =>
                                o.QuestionOptionId == normalizedResponse);

                        if (selectedOption != null)
                            return selectedOption.IsCorrect;

                        return string.Equals(
                            normalizedResponse,
                            question.CorrectAnswer?.Trim(),
                            StringComparison.OrdinalIgnoreCase);
                    }

                case QuestionType.ShortAnswer:
                    return string.Equals(
                        normalizedResponse,
                        question.CorrectAnswer?.Trim(),
                        StringComparison.OrdinalIgnoreCase);

                default:
                    return false;
            }
        }
    }
}
