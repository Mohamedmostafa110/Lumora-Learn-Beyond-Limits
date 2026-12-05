using Lumora.Core.DTOs.MediaQuizzes;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Lumora.Core.Services.Interfaces
{
    public interface IMediaQuizService
    {
        Task<IReadOnlyList<MediaQuizCourseListItemDto>> GetInstructorCoursesAsync(string instructorId);
        Task<MediaQuizCourseDto?> GetBuilderDataAsync(string courseId, string instructorId);
        Task<LessonVideoDto?> GetLessonVideoAsync(string lessonId);

        Task<string> AddQuizAsync(QuizFormDto dto, string instructorId);
        Task UpdateQuizAsync(QuizFormDto dto, string instructorId);
        Task DeleteQuizAsync(string quizId, string instructorId);

        Task<string> AddQuestionAsync(QuestionFormDto dto, string instructorId);
        Task UpdateQuestionAsync(QuestionFormDto dto, string instructorId);
        Task DeleteQuestionAsync(string questionId, string instructorId);

        Task<string> AddMediaAsync(string lessonId, string fileName, string contentType, long sizeBytes, Stream fileStream, string instructorId);
        Task DeleteMediaAsync(string mediaAssetId, string instructorId);
    }
}
