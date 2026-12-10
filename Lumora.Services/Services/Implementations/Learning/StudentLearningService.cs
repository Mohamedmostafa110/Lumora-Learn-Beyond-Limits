using System;
using System.Collections.Generic;
using System.Text;

using Lumora.Services.Observers;
using Lumora.DTOs.Student;
using Lumora.Infrastructure.Storage;
using Lumora.Models;
using Lumora.Models.Enums;
using Lumora.Repositories.Interfaces;
using Lumora.Services.Interfaces;

namespace Lumora.Services.Services.Implementations
{
    public class StudentLearningService : IStudentLearningService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICloudStorageService _cloudStorage;
        private readonly ICourseCompletionObserver _courseCompletionObserver;
        public StudentLearningService(
        IUnitOfWork unitOfWork,
        ICloudStorageService cloudStorage,
         ICourseCompletionObserver courseCompletionObserver)
        {
            _unitOfWork = unitOfWork;
            _cloudStorage = cloudStorage;
            _courseCompletionObserver = courseCompletionObserver;
        }

        private async Task<Enrollment?> GetValidEnrollmentAsync(
            string studentId,
            string courseId)
        {
            if (string.IsNullOrWhiteSpace(studentId) ||
                string.IsNullOrWhiteSpace(courseId))
                return null;

            var enrollment = await _unitOfWork.Enrollments
                .GetEnrollmentWithLessonsProgressAsync(studentId, courseId);

            if (enrollment == null ||
                enrollment.Status == EnrollmentStatus.Cancelled)
                return null;

            return enrollment;
        }

        public async Task<StudentCoursePlayerDto?> GetCoursePlayerAsync(
            string studentId,
            string courseId,
            string? lessonId = null)
        {
            var enrollment = await GetValidEnrollmentAsync(studentId, courseId);

            if (enrollment == null)
                return null;

            var lessons = enrollment.Course.Sections
                .OrderBy(s => s.SortOrder)
                .SelectMany(section => section.Lessons
                    .OrderBy(lesson => lesson.SortOrder)
                    .Select(lesson => new StudentLessonItemDto
                    {
                        LessonId = lesson.LessonId,
                        Title = lesson.Title,
                        SectionTitle = section.Title,
                        IsCompleted = enrollment.LessonProgresses.Any(p =>
                            p.LessonId == lesson.LessonId && p.IsCompleted)
                    }))
                .ToList();

            if (!lessons.Any())
                return null;

            var currentIndex = lessonId == null
                ? 0
                : lessons.FindIndex(l => l.LessonId == lessonId);

            if (currentIndex < 0)
                return null;

            var currentLessonId = lessons[currentIndex].LessonId;

            var currentLesson = enrollment.Course.Sections
                .SelectMany(s => s.Lessons)
                .FirstOrDefault(l => l.LessonId == currentLessonId);

            if (currentLesson == null)
                return null;

            var readyMedia = currentLesson.MediaAssets
                .FirstOrDefault(m => m.ProcessingStatus == MediaProcessingStatus.Ready);

            string? videoUrl = readyMedia == null
                ? null
                : _cloudStorage.GenerateTemporarySignedStreamingUrl(
                    readyMedia.StorageKey,
                    TimeSpan.FromHours(2));

            var notes = await _unitOfWork.Notes.FindAsync(n =>
                n.StudentId == studentId &&
                n.LessonId == currentLessonId);

            var bookmarks = await _unitOfWork.Bookmarks.FindAsync(b =>
                b.StudentId == studentId &&
                b.LessonId == currentLessonId);

            return new StudentCoursePlayerDto
            {
                CourseId = courseId,
                CourseTitle = enrollment.Course.Title,

                LessonId = currentLesson.LessonId,
                LessonTitle = currentLesson.Title,
                SectionTitle = lessons[currentIndex].SectionTitle,

                VideoUrl = videoUrl,

                IsCompleted = lessons[currentIndex].IsCompleted,

                Lessons = lessons,

                Notes = notes
                    .OrderByDescending(n => n.CreatedAt)
                    .Select(n => new StudentNoteDto
                    {
                        NoteId = n.NoteId,
                        Content = n.Content,
                        CreatedAt = n.CreatedAt
                    })
                    .ToList(),

                Bookmarks = bookmarks
                    .OrderByDescending(b => b.CreatedAt)
                    .Select(b => new StudentBookmarkDto
                    {
                        BookmarkId = b.BookmarkId,
                        Position = b.Position,
                        CreatedAt = b.CreatedAt
                    })
                    .ToList(),

                PreviousLessonId = currentIndex > 0
                    ? lessons[currentIndex - 1].LessonId
                    : null,

                NextLessonId = currentIndex < lessons.Count - 1
                    ? lessons[currentIndex + 1].LessonId
                    : null
            };
        }

        public async Task<bool> AddNoteAsync(
            string studentId,
            string courseId,
            string lessonId,
            string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                return false;

            var enrollment = await GetValidEnrollmentAsync(studentId, courseId);

            if (enrollment == null ||
                !enrollment.Course.Sections
                    .SelectMany(s => s.Lessons)
                    .Any(l => l.LessonId == lessonId))
                return false;

            var note = new Note
            {
                NoteId = Guid.NewGuid().ToString(),
                Content = content.Trim(),
                CreatedAt = DateTime.UtcNow,
                StudentId = studentId,
                LessonId = lessonId
            };

            await _unitOfWork.Notes.AddAsync(note);
            await _unitOfWork.CompleteAsync();

            return true;
        }

        public async Task<bool> AddBookmarkAsync(
            string studentId,
            string courseId,
            string lessonId,
            int position)
        {
            if (position < 0)
                return false;

            var enrollment = await GetValidEnrollmentAsync(studentId, courseId);

            if (enrollment == null ||
                !enrollment.Course.Sections
                    .SelectMany(s => s.Lessons)
                    .Any(l => l.LessonId == lessonId))
                return false;

            var bookmark = new Bookmark
            {
                BookmarkId = Guid.NewGuid().ToString(),
                CreatedAt = DateTime.UtcNow,
                Position = position,
                StudentId = studentId,
                LessonId = lessonId
            };

            await _unitOfWork.Bookmarks.AddAsync(bookmark);
            await _unitOfWork.CompleteAsync();

            return true;
        }

        public async Task<bool> MarkLessonCompleteAsync(
    string studentId,
    string courseId,
    string lessonId)
        {
            var enrollment = await GetValidEnrollmentAsync(studentId, courseId);

            if (enrollment == null)
                return false;

            var courseLessons = enrollment.Course.Sections
                .SelectMany(s => s.Lessons)
                .ToList();

            if (!courseLessons.Any(l => l.LessonId == lessonId))
                return false;

            var progress = enrollment.LessonProgresses
                .FirstOrDefault(p => p.LessonId == lessonId);

            if (progress == null)
            {
                progress = new LessonProgress
                {
                    LessonProgressId = Guid.NewGuid().ToString(),
                    EnrollmentId = enrollment.EnrollmentId,
                    LessonId = lessonId,
                    IsCompleted = true,
                    CompletedAt = DateTime.UtcNow
                };

                await _unitOfWork.LessonProgresses.AddAsync(progress);
            }
            else if (!progress.IsCompleted)
            {
                progress.IsCompleted = true;
                progress.CompletedAt = DateTime.UtcNow;

                _unitOfWork.LessonProgresses.Update(progress);
            }

            // Count completed lessons, including the current lesson
            var completedLessonIds = enrollment.LessonProgresses
                .Where(p => p.IsCompleted)
                .Select(p => p.LessonId)
                .ToHashSet();

            completedLessonIds.Add(lessonId);

            var totalLessons = courseLessons
                .Select(l => l.LessonId)
                .Distinct()
                .Count();

            var completedLessons = completedLessonIds
                .Count(id => courseLessons.Any(l => l.LessonId == id));

            bool courseJustCompleted =
                totalLessons > 0 &&
                completedLessons == totalLessons &&
                enrollment.Status != EnrollmentStatus.Completed;

            if (courseJustCompleted)
            {
                enrollment.Status = EnrollmentStatus.Completed;
                enrollment.CompletedAt = DateTime.UtcNow;

                _unitOfWork.Enrollments.Update(enrollment);
            }

            await _unitOfWork.CompleteAsync();

            // Generate certificate only when the course becomes completed
            if (courseJustCompleted)
            {
                await _courseCompletionObserver.OnCourseCompletedAsync(
                    studentId,
                    courseId);
            }

            return true;
        }
    }
}
