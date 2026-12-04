using Lumora.Data;
using Lumora.Models;
using Lumora.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Lumora.Repositories.Implementations
{
    public class EngagementRepository : GenericRepository<QuestionThread>, IEngagementRepository
    {
        public EngagementRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<IReadOnlyList<QuestionThread>> GetThreadsByInstructorAsync(string instructorId)
        {
            return await _context.QuestionThreads.AsNoTracking()
                .Where(t => t.Course.InstructorId == instructorId)
                .Include(t => t.Student)
                .Include(t => t.Course)
                .Include(t => t.Answers)
                    .ThenInclude(a => a.Instructor)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();
        }

        public async Task<QuestionThread?> GetThreadWithCourseAsync(string threadId)
        {
            return await _context.QuestionThreads
                .Include(t => t.Course)
                .FirstOrDefaultAsync(t => t.QuestionThreadId == threadId);
        }

        public async Task<IReadOnlyList<QuizAttempt>> GetRecentAttemptsByInstructorAsync(string instructorId, int take)
        {
            return await _context.QuizAttempts.AsNoTracking()
                .Where(a => a.Quiz.Course.InstructorId == instructorId)
                .Include(a => a.Student)
                .Include(a => a.Quiz)
                .OrderByDescending(a => a.AttemptedAt)
                .Take(take)
                .ToListAsync();
        }
    }
}
