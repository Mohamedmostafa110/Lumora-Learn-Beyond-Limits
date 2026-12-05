using Lumora.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Lumora.Core.DTOs.MediaQuizzes
{
    public class MediaQuizCourseListItemDto
    {
        public string CourseId { get; set; } = null!;
        public string Title { get; set; } = null!;
    }

    public class MediaQuizCourseDto
    {
        public string CourseId { get; set; } = null!;
        public string Title { get; set; } = null!;
        public List<MediaQuizSectionDto> Sections { get; set; } = new();
    }

    public class MediaQuizSectionDto
    {
        public string SectionId { get; set; } = null!;
        public string Title { get; set; } = null!;
        public int SortOrder { get; set; }
        public List<MediaQuizLessonDto> Lessons { get; set; } = new();
        public List<QuizAuthoringDto> Quizzes { get; set; } = new();
    }

    public class MediaQuizLessonDto
    {
        public string LessonId { get; set; } = null!;
        public string Title { get; set; } = null!;
        public int SortOrder { get; set; }
        public List<MediaAssetDto> MediaAssets { get; set; } = new();
    }

    public class MediaAssetDto
    {
        public string MediaAssetId { get; set; } = null!;
        public string StorageKey { get; set; } = null!;
        public string? OriginalFileName { get; set; }
        public string? ContentType { get; set; }
        public long? SizeBytes { get; set; }
        public DateTime? UploadedAt { get; set; }
        public MediaProcessingStatus ProcessingStatus { get; set; }
    }

    public class QuizAuthoringDto
    {
        public string QuizId { get; set; } = null!;
        public string Title { get; set; } = null!;
        public decimal PassingScore { get; set; }
        public string SectionId { get; set; } = null!;
        public List<QuestionAuthoringDto> Questions { get; set; } = new();
    }

    public class QuestionAuthoringDto
    {
        public string QuestionId { get; set; } = null!;
        public string Prompt { get; set; } = null!;
        public string? Explanation { get; set; }
        public int SortOrder { get; set; }
        public List<QuestionOptionDto> Options { get; set; } = new();
    }

    public class QuestionOptionDto
    {
        public string OptionId { get; set; } = null!;
        public string Body { get; set; } = null!;
        public bool IsCorrect { get; set; }
        public int SortOrder { get; set; }
    }

    public class QuizFormDto
    {
        public string CourseId { get; set; } = null!;
        public string SectionId { get; set; } = null!;
        public string? QuizId { get; set; }
        [Required, StringLength(250)]
        public string Title { get; set; } = null!;
        [Range(0, 100, ErrorMessage = "Passing score must be between 0 and 100.")]
        public decimal PassingScore { get; set; } = 60;
    }

    public class QuestionFormDto
    {
        public string CourseId { get; set; } = null!;
        public string QuizId { get; set; } = null!;
        public string? QuestionId { get; set; }
        [Required, StringLength(1000)]
        public string Prompt { get; set; } = null!;
        [StringLength(2000)]
        public string? Explanation { get; set; }
        public List<string> OptionBodies { get; set; } = new();
        public int? CorrectOptionIndex { get; set; }
        public string? newQCorrect { get; set; }
    }

    public class LessonVideoDto
    {
        public string LessonId { get; set; } = null!;
        public string LessonTitle { get; set; } = null!;
        public string MediaAssetId { get; set; } = null!;
        public string FileName { get; set; } = null!;
        public string ContentType { get; set; } = null!;
        public long? SizeBytes { get; set; }
        public DateTime? UploadedAt { get; set; }
        public string Url { get; set; } = null!;
    }
}
