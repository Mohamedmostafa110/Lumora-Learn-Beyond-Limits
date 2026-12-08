using Lumora.Core.DTOs.MediaQuizzes;
using Lumora.Core.Services.Interfaces;
using Lumora.Infrastructure.Storage;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Lumora.Services.Services.Implementations
{
    public class MediaQuizService : IMediaQuizService
    {
        public IUnitOfWork _unitOfWork;
        public ICloudStorageService _storage;

        public MediaQuizService(IUnitOfWork _unitOfWork, ICloudStorageService _storage)
        {
            this._unitOfWork = _unitOfWork;
            this._storage = _storage;
        }

        public async Task<IReadOnlyList<MediaQuizCourseListItemDto>> GetInstructorCoursesAsync(string instructorId)
        {
            var courses = await _unitOfWork.Courses.GetCoursesByInstructorAsync(instructorId);
            return courses
                .Select(c => new MediaQuizCourseListItemDto
                {
                    CourseId = c.CourseId,
                    Title = c.Title
                })
                .ToList();
        }

        public async Task<MediaQuizCourseDto?> GetBuilderDataAsync(string courseId, string instructorId)
        {
            var course = await _unitOfWork.MediaQuizzes.GetCourseWithMediaAndQuizzesAsync(courseId);
            if (course == null || course.InstructorId != instructorId) return null;

            return new MediaQuizCourseDto
            {
                CourseId = course.CourseId,
                Title = course.Title,
                Sections = course.Sections
                    .OrderBy(s => s.SortOrder)
                    .Select(s => new MediaQuizSectionDto
                    {
                        SectionId = s.SectionId,
                        Title = s.Title,
                        SortOrder = s.SortOrder,
                        Lessons = s.Lessons
                            .OrderBy(l => l.SortOrder)
                            .Select(l => new MediaQuizLessonDto
                            {
                                LessonId = l.LessonId,
                                Title = l.Title,
                                SortOrder = l.SortOrder,
                                MediaAssets = l.MediaAssets
                                    .Select(m => new MediaAssetDto
                                    {
                                        MediaAssetId = m.MediaAssetId,
                                        StorageKey = m.StorageKey,
                                        OriginalFileName = m.OriginalFileName,
                                        ContentType = m.ContentType,
                                        SizeBytes = m.SizeBytes,
                                        UploadedAt = m.UploadedAt,
                                        ProcessingStatus = m.ProcessingStatus
                                    })
                                    .ToList()
                            })
                            .ToList(),
                        Quizzes = s.Quizzes
                            .Select(q => new QuizAuthoringDto
                            {
                                QuizId = q.QuizId,
                                Title = q.Title,
                                PassingScore = q.PassingScore,
                                SectionId = q.SectionId,
                                Questions = q.Questions
                                    .OrderBy(qq => qq.SortOrder)
                                    .Select(qq => new QuestionAuthoringDto
                                    {
                                        QuestionId = qq.QuestionId,
                                        Prompt = qq.Prompt,
                                        Explanation = qq.Explanation,
                                        SortOrder = qq.SortOrder,
                                        Options = qq.Options
                                            .OrderBy(o => o.SortOrder)
                                            .Select(o => new QuestionOptionDto
                                            {
                                                OptionId = o.QuestionOptionId,
                                                Body = o.Text,
                                                IsCorrect = o.IsCorrect,
                                                SortOrder = o.SortOrder
                                            })
                                            .ToList()
                                    })
                                    .ToList()
                            })
                            .ToList()
                    })
                    .ToList()
            };
        }

        public async Task<LessonVideoDto?> GetLessonVideoAsync(string lessonId)
        {
            var lesson = await _unitOfWork.MediaQuizzes.GetLessonWithMediaAsync(lessonId);

            if (lesson == null) return null;

            var media = lesson.MediaAssets.Where(m => m.ProcessingStatus == MediaProcessingStatus.Ready)
                .OrderByDescending(m => m.UploadedAt)
                .FirstOrDefault();

            if (media == null) return null;

            var url = _storage.GenerateTemporarySignedStreamingUrl(
                media.StorageKey,
                TimeSpan.FromMinutes(30));

            return new LessonVideoDto
            {
                LessonId = lesson.LessonId,
                LessonTitle = lesson.Title,
                MediaAssetId = media.MediaAssetId,
                FileName = media.OriginalFileName ?? media.StorageKey,
                ContentType = media.ContentType ?? "video/mp4",
                SizeBytes = media.SizeBytes,
                UploadedAt = media.UploadedAt,
                Url = url
            };
        }

        public async Task<string> AddQuizAsync(QuizFormDto dto, string instructorId)
        {
            if (string.IsNullOrWhiteSpace(dto.Title))
                throw new ArgumentException("Quiz title is required.");
            ValidatePassingScore(dto.PassingScore);

            var section = await _unitOfWork.Repository<Section>().GetByIdAsync(dto.SectionId);
            if (section == null) throw new KeyNotFoundException("Section not found.");
            await GetOwnedCourseAsync(section.CourseId, instructorId);

            var quiz = new Quiz
            {
                QuizId = Guid.NewGuid().ToString(),
                Title = dto.Title,
                PassingScore = dto.PassingScore,
                CourseId = section.CourseId,
                SectionId = section.SectionId
            };
            await _unitOfWork.Quizzes.AddAsync(quiz);
            await _unitOfWork.CompleteAsync();
            return quiz.QuizId;
        }

        public async Task UpdateQuizAsync(QuizFormDto dto, string instructorId)
        {
            if (string.IsNullOrEmpty(dto.QuizId))
                throw new ArgumentException("Quiz is required.");
            if (string.IsNullOrWhiteSpace(dto.Title))
                throw new ArgumentException("Quiz title is required.");
            ValidatePassingScore(dto.PassingScore);

            var quiz = await _unitOfWork.Quizzes.GetByIdAsync(dto.QuizId);
            if (quiz == null) throw new KeyNotFoundException("Quiz not found.");
            await GetOwnedCourseAsync(quiz.CourseId, instructorId);

            quiz.Title = dto.Title;
            quiz.PassingScore = dto.PassingScore;
            await _unitOfWork.CompleteAsync();
        }

        public async Task DeleteQuizAsync(string quizId, string instructorId)
        {
            var quiz = await _unitOfWork.Quizzes.GetByIdAsync(quizId);
            if (quiz == null) throw new KeyNotFoundException("Quiz not found.");
            await GetOwnedCourseAsync(quiz.CourseId, instructorId);

            _unitOfWork.Quizzes.Delete(quiz);
            await _unitOfWork.CompleteAsync();
        }

        public async Task<string> AddQuestionAsync(QuestionFormDto dto, string instructorId)
        {
            var quiz = await _unitOfWork.Quizzes.GetByIdAsync(dto.QuizId);
            if (quiz == null) throw new KeyNotFoundException("Quiz not found.");
            await GetOwnedCourseAsync(quiz.CourseId, instructorId);

            var bodies = ValidateQuestion(dto);

            var questions = await _unitOfWork.Questions.FindAsync(q => q.QuizId == quiz.QuizId);
            var next = (questions.Any() ? questions.Max(q => q.SortOrder) : 0) + 1;

            var question = new Question
            {
                QuestionId = Guid.NewGuid().ToString(),
                QuizId = quiz.QuizId,
                Prompt = dto.Prompt,
                Explanation = dto.Explanation,
                Type = QuestionType.SingleChoice,
                SortOrder = next
            };
            await _unitOfWork.Questions.AddAsync(question);
            await AddOptionsAsync(question.QuestionId, bodies, dto.CorrectOptionIndex!.Value);
            await _unitOfWork.CompleteAsync();
            return question.QuestionId;
        }

        public async Task UpdateQuestionAsync(QuestionFormDto dto, string instructorId)
        {
            if (string.IsNullOrEmpty(dto.QuestionId))
                throw new ArgumentException("Question is required.");

            var question = await _unitOfWork.Questions.GetByIdAsync(dto.QuestionId);
            if (question == null) throw new KeyNotFoundException("Question not found.");

            var quiz = await _unitOfWork.Quizzes.GetByIdAsync(question.QuizId);
            if (quiz == null) throw new KeyNotFoundException("Quiz not found.");
            await GetOwnedCourseAsync(quiz.CourseId, instructorId);

            var bodies = ValidateQuestion(dto);

            question.Prompt = dto.Prompt;
            question.Explanation = dto.Explanation;

            var oldOptions = await _unitOfWork.Repository<QuestionOption>()
                .FindAsync(o => o.QuestionId == question.QuestionId);
            _unitOfWork.Repository<QuestionOption>().DeleteRange(oldOptions);
            await AddOptionsAsync(question.QuestionId, bodies, dto.CorrectOptionIndex!.Value);
            await _unitOfWork.CompleteAsync();
        }

        public async Task DeleteQuestionAsync(string questionId, string instructorId)
        {
            var question = await _unitOfWork.Questions.GetByIdAsync(questionId);
            if (question == null) throw new KeyNotFoundException("Question not found.");

            var quiz = await _unitOfWork.Quizzes.GetByIdAsync(question.QuizId);
            if (quiz == null) throw new KeyNotFoundException("Quiz not found.");
            await GetOwnedCourseAsync(quiz.CourseId, instructorId);

            _unitOfWork.Questions.Delete(question);
            await _unitOfWork.CompleteAsync();
        }

        public async Task<string> AddMediaAsync(string lessonId, string fileName, string contentType, long sizeBytes, Stream fileStream, string instructorId)
        {
            var lesson = await _unitOfWork.Repository<Lesson>().GetByIdAsync(lessonId);
            if (lesson == null) throw new KeyNotFoundException("Lesson not found.");
            await GetOwnedCourseAsync(lesson.CourseId, instructorId);

            var storageKey = await _storage.UploadVideoAsync(fileStream, fileName, contentType);
            var media = new MediaAsset
            {
                MediaAssetId = Guid.NewGuid().ToString(),
                LessonId = lesson.LessonId,
                StorageKey = storageKey,
                OriginalFileName = fileName,
                ContentType = contentType,
                SizeBytes = sizeBytes,
                UploadedAt = DateTime.UtcNow,
                ProcessingStatus = MediaProcessingStatus.Ready
            };
            await _unitOfWork.Repository<MediaAsset>().AddAsync(media);
            if (lesson.Transcript != null)
            {
                lesson.Transcript = null;
            }
            await _unitOfWork.CompleteAsync();
            return media.MediaAssetId;
        }

        public async Task DeleteMediaAsync(string mediaAssetId, string instructorId)
        {
            var media = await _unitOfWork.Repository<MediaAsset>().GetByIdAsync(mediaAssetId);
            if (media == null) throw new KeyNotFoundException("Media asset not found.");

            var lesson = await _unitOfWork.Repository<Lesson>().GetByIdAsync(media.LessonId);
            if (lesson == null) throw new KeyNotFoundException("Lesson not found.");
            await GetOwnedCourseAsync(lesson.CourseId, instructorId);

            await _storage.DeleteVideoAsync(media.StorageKey);
            _unitOfWork.Repository<MediaAsset>().Delete(media);
            if (lesson.Transcript != null)
            {
                lesson.Transcript = null;
            }
            await _unitOfWork.CompleteAsync();
        }

        private async Task AddOptionsAsync(string questionId, List<string> bodies, int correctIndex)
        {
            var options = bodies
                .Select((body, index) => new QuestionOption
                {
                    QuestionOptionId = Guid.NewGuid().ToString(),
                    QuestionId = questionId,
                    Text = body,
                    SortOrder = index + 1,
                    IsCorrect = index == correctIndex
                })
                .ToList();
            await _unitOfWork.Repository<QuestionOption>().AddRangeAsync(options);
        }

        private static List<string> ValidateQuestion(QuestionFormDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Prompt))
                throw new ArgumentException("Question text is required.");

            var bodies = (dto.OptionBodies ?? new List<string>())
                .Select(x => x?.Trim() ?? string.Empty)
                .ToList();

            if (bodies.Count < 2)
                throw new ArgumentException("Add at least two answer options.");
            if (bodies.Any(string.IsNullOrWhiteSpace))
                throw new ArgumentException("Answer options cannot be empty.");
            if (dto.CorrectOptionIndex == null ||
                dto.CorrectOptionIndex < 0 ||
                dto.CorrectOptionIndex >= bodies.Count)
                throw new ArgumentException("Select the correct answer option.");

            return bodies;
        }

        private static void ValidatePassingScore(decimal passingScore)
        {
            if (passingScore < 0 || passingScore > 100)
                throw new ArgumentException("Passing score must be between 0 and 100.");
        }

        private async Task<Course> GetOwnedCourseAsync(string courseId, string instructorId)
        {
            var course = await _unitOfWork.Courses.GetByIdAsync(courseId);
            if (course == null) throw new KeyNotFoundException("Course not found.");
            if (course.InstructorId != instructorId)
                throw new UnauthorizedAccessException("You can only edit your own courses.");
            return course;
        }
    }
}
