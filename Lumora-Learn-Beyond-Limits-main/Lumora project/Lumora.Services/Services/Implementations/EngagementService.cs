using Lumora.Core.DTOs.Engagement;
using Lumora.Core.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Lumora.Services.Services.Implementations
{
    public class EngagementService : IEngagementService
    {
        public IUnitOfWork _unitOfWork;

        public EngagementService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<EngagementDashboardDto> GetDashboardAsync(string instructorId, bool onlyUnanswered)
        {
            var threads = await _unitOfWork.Engagement.GetThreadsByInstructorAsync(instructorId);
            var attempts = await _unitOfWork.Engagement.GetRecentAttemptsByInstructorAsync(instructorId, 10);
            var courses = await _unitOfWork.Courses.GetCoursesByInstructorAsync(instructorId);

            var totalThreads = threads.Count;
            var unansweredCount = threads.Count(t => !t.Answers.Any());
            var visibleThreads = onlyUnanswered
                ? threads.Where(t => !t.Answers.Any())
                : threads;

            return new EngagementDashboardDto
            {
                TotalThreads = totalThreads,
                UnansweredCount = unansweredCount,
                Threads = visibleThreads
                    .Select(t => new EngagementThreadDto
                    {
                        QuestionThreadId = t.QuestionThreadId,
                        StudentName = t.Student?.FullName ?? "Student",
                        StudentInitials = BuildInitials(t.Student?.FullName),
                        CourseTitle = t.Course?.Title ?? string.Empty,
                        Body = t.Body,
                        CreatedAt = t.CreatedAt,
                        CreatedAtDisplay = TimeAgo(t.CreatedAt),
                        IsAnswered = t.Answers.Any(),
                        Answers = t.Answers
                            .OrderBy(a => a.CreatedAt)
                            .Select(a => new EngagementAnswerDto
                            {
                                AnswerId = a.AnswerId,
                                Body = a.Body,
                                InstructorName = a.Instructor?.FullName ?? "Instructor",
                                CreatedAt = a.CreatedAt
                            })
                            .ToList()
                    })
                    .ToList(),
                RecentAttempts = attempts
                    .Select(a => new EngagementQuizAttemptDto
                    {
                        QuizAttemptId = a.QuizAttemptId,
                        StudentName = a.Student?.FullName ?? "Student",
                        QuizTitle = a.Quiz?.Title ?? "Quiz",
                        Score = a.Score,
                        IsPassed = a.IsPassed,
                        AttemptedAt = a.AttemptedAt
                    })
                    .ToList(),
                Courses = courses
                    .Select(c => new EngagementCourseListItemDto
                    {
                        CourseId = c.CourseId,
                        Title = c.Title,
                        StudentCount = c.Enrollments.Count
                    })
                    .ToList()
            };
        }

        public async Task PostAnswerAsync(AnswerFormDto dto, string instructorId)
        {
            if (string.IsNullOrWhiteSpace(dto.QuestionThreadId))
                throw new ArgumentException("Question thread is required.");
            if (string.IsNullOrWhiteSpace(dto.Body))
                throw new ArgumentException("Answer text is required.");

            var thread = await _unitOfWork.Engagement.GetThreadWithCourseAsync(dto.QuestionThreadId);
            if (thread == null) throw new KeyNotFoundException("Question thread not found.");
            if (thread.Course.InstructorId != instructorId)
                throw new UnauthorizedAccessException("You can only answer questions on your own courses.");

            var answer = new Answer
            {
                AnswerId = Guid.NewGuid().ToString(),
                Body = dto.Body.Trim(),
                CreatedAt = DateTime.UtcNow,
                QuestionThreadId = thread.QuestionThreadId,
                InstructorId = instructorId
            };
            await _unitOfWork.Answers.AddAsync(answer);
            await _unitOfWork.CompleteAsync();
        }

        public async Task BroadcastAnnouncementAsync(AnnouncementFormDto dto, string instructorId)
        {
            if (string.IsNullOrWhiteSpace(dto.CourseId))
                throw new ArgumentException("Select a course first.");
            if (string.IsNullOrWhiteSpace(dto.Title))
                throw new ArgumentException("Announcement title is required.");
            if (string.IsNullOrWhiteSpace(dto.Body))
                throw new ArgumentException("Announcement content is required.");
            if (dto.Title.Trim().Length > 250)
                throw new ArgumentException("Announcement title cannot exceed 250 characters.");

            var course = await _unitOfWork.Courses.GetByIdAsync(dto.CourseId);
            if (course == null) throw new KeyNotFoundException("Course not found.");
            if (course.InstructorId != instructorId)
                throw new UnauthorizedAccessException("You can only announce on your own courses.");

            var announcement = new Announcement
            {
                AnnouncementId = Guid.NewGuid().ToString(),
                Title = dto.Title.Trim(),
                Body = dto.Body.Trim(),
                PublishedAt = DateTime.UtcNow,
                CourseId = course.CourseId,
                InstructorId = instructorId
            };
            await _unitOfWork.Announcements.AddAsync(announcement);
            await _unitOfWork.CompleteAsync();
        }

        private static string TimeAgo(DateTime utc)
        {
            var span = DateTime.UtcNow - utc;
            if (span.TotalMinutes < 1) return "just now";
            if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes} minutes ago";
            if (span.TotalHours < 24) return $"{(int)span.TotalHours} hours ago";
            if (span.TotalDays < 2) return "Yesterday";
            if (span.TotalDays < 30) return $"{(int)span.TotalDays} days ago";
            return utc.ToString("MMM d, yyyy");
        }

        private static string BuildInitials(string? fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName)) return "ST";

            var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1)
                return parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpperInvariant();

            return (parts[0][0].ToString() + parts[^1][0]).ToUpperInvariant();
        }
    }
}
