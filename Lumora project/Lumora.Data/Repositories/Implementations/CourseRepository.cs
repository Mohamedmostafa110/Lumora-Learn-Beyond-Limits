using Lumora.Data;
using Lumora.DTOs.Dashboard;
using Lumora.Models;
using Lumora.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Lumora.Repositories.Implementations
{
    public class CourseRepository : GenericRepository<Course>, ICourseRepository
    {
        public CourseRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<IReadOnlyList<Course>> GetPublishedCoursesAsync(
    string? categoryId = null, Difficulty? difficulty = null, string? searchTerm = null)
        {
            var query = _dbSet.AsNoTracking()
                .Where(c => c.Status == CourseStatus.Published)
                .Include(c => c.Instructor)
                .Include(c => c.CourseCategories).ThenInclude(cc => cc.Category)
                .Include(c => c.CourseTags).ThenInclude(ct => ct.Tag)
                .Include(c => c.Lessons)
                .Include(c => c.Enrollments)
                .Include(c => c.Reviews)
                .AsSplitQuery()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(categoryId))
            {
                query = query.Where(c => c.CourseCategories.Any(cc => cc.CategoryId == categoryId));
            }

            if (difficulty.HasValue)
            {
                query = query.Where(c => c.Difficulty == difficulty.Value);
            }

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();
                query = query.Where(c => c.Title.Contains(term) ||
                                         (c.Description != null && c.Description.Contains(term)) ||
                                         c.Instructor.FullName.Contains(term) ||
                                         c.CourseCategories.Any(cc => cc.Category.Name.Contains(term)));
            }

            return await query.ToListAsync();
        }

        public async Task<Course?> GetCourseWithFullCurriculumAsync(string courseId)
        {
            return await _dbSet.AsNoTracking()
                .Include(c => c.Instructor)
                .Include(c => c.CourseCategories).ThenInclude(cc => cc.Category)
                .Include(c => c.CourseTags).ThenInclude(ct => ct.Tag)
                .Include(c => c.Enrollments)
                .Include(c => c.Reviews)
                    .ThenInclude(r => r.Student)
                .Include(c => c.Reviews)
                    .ThenInclude(r => r.Votes)
                .Include(c => c.Sections.OrderBy(s => s.SortOrder))
                    .ThenInclude(s => s.Lessons.OrderBy(l => l.SortOrder))
                        .ThenInclude(l => l.MediaAssets)
                .Include(c => c.Sections)
                    .ThenInclude(s => s.Quizzes)
                .AsSplitQuery()
                .FirstOrDefaultAsync(c => c.CourseId == courseId);
        }

        public async Task<IReadOnlyList<Course>> GetCoursesByInstructorAsync(string instructorId)
        {
            return await _dbSet.AsNoTracking()
                .Where(c => c.InstructorId == instructorId)
                .Include(c => c.Enrollments)
                .Include(c => c.Reviews)
                .ToListAsync();
        }

        public async Task<Course?> GetCourseForDeletionAsync(string courseId)
        {
            return await _context.Courses
                .Include(c => c.Sections)
                .Include(c => c.Lessons)
                    .ThenInclude(l => l.MediaAssets)
                .Include(c => c.Quizzes)
                    .ThenInclude(q => q.Questions)
                        .ThenInclude(qq => qq.Options)
                .Include(c => c.CourseCategories)
                .Include(c => c.CourseTags)
                .Include(c => c.ApprovalEvents)
                .Include(c => c.Announcements)
                .Include(c => c.Enrollments)
                .Include(c => c.OrderItems)
                .AsSplitQuery()
                .FirstOrDefaultAsync(c => c.CourseId == courseId);
        }

        public async Task<IReadOnlyList<Course>> GetPendingApprovalCoursesAsync()
        {
            return await _dbSet.AsNoTracking()
                .Where(c => c.Status == CourseStatus.PendingApproval)
                .Include(c => c.Instructor)
                .Include(c => c.Sections)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();
        }

        public async Task<Course?> GetCourseWithReviewsAsync(string courseId)
        {
            return await _dbSet.AsNoTracking()
                .Include(c => c.Reviews)
                    .ThenInclude(r => r.Student)
                .Include(c => c.Reviews)
                    .ThenInclude(r => r.Votes)
                .FirstOrDefaultAsync(c => c.CourseId == courseId);
        }

        // ── Dashboard queries ──────────────────────────────────────────────

        public async Task<List<TopCourseDto>> GetTopCoursesByEnrollmentAsync(int take = 5)
        {
            return await _dbSet.AsNoTracking()
                .Where(c => c.Status == CourseStatus.Published)
                .OrderByDescending(c => c.Enrollments.Count)
                .Take(take)
                .Select(c => new TopCourseDto
                {
                    CourseId        = c.CourseId,
                    Title           = c.Title,
                    InstructorName  = c.Instructor.FullName,
                    EnrollmentCount = c.Enrollments.Count,
                    AverageRating   = c.Reviews.Count > 0
                                        ? c.Reviews.Average(r => r.Rating)
                                        : 0,
                    Revenue         = c.OrderItems.Sum(i => i.PriceAtPurchase)
                })
                .ToListAsync();
        }

        public async Task<IReadOnlyList<Course>> GetInstructorCoursesWithDetailsAsync(string instructorId)
        {
            return await _dbSet.AsNoTracking()
                .Where(c => c.InstructorId == instructorId)
                .Include(c => c.CourseCategories).ThenInclude(cc => cc.Category)
                .Include(c => c.Lessons)
                .Include(c => c.Enrollments)
                .Include(c => c.Reviews)
                .Include(c => c.OrderItems).ThenInclude(oi => oi.Order)
                .Include(c => c.QuestionThreads).ThenInclude(t => t.Answers)
                .AsSplitQuery()
                .ToListAsync();
        }

        public async Task<Course?> GetCourseWithCategoriesAsync(string courseId)
        {
            return await _dbSet
               .Include(c => c.CourseCategories)
               .FirstOrDefaultAsync(c => c.CourseId == courseId);
        }

        public async Task<IReadOnlyList<Course>> GetPublishedCoursesForLandingAsync()
        {
            return await _dbSet.AsNoTracking()
                .Where(c => c.Status == CourseStatus.Published)
                .Include(c => c.Instructor)
                .Include(c => c.CourseCategories).ThenInclude(cc => cc.Category)
                .Include(c => c.Lessons)
                .Include(c => c.Enrollments)
                .Include(c => c.Reviews)
                .AsSplitQuery()
                .ToListAsync();
        }
    }
}
