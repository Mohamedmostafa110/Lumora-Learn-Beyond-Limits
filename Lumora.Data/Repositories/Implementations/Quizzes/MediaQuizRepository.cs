using Lumora.Data;
using Lumora.Models;
using Lumora.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Lumora.Repositories.Implementations
{
    public class MediaQuizRepository : GenericRepository<Course>, IMediaQuizRepository
    {
        public MediaQuizRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<Course?> GetCourseWithMediaAndQuizzesAsync(string courseId)
        {
            return await _dbSet.AsNoTracking()
                .Include(c => c.Sections.OrderBy(s => s.SortOrder))
                    .ThenInclude(s => s.Lessons.OrderBy(l => l.SortOrder))
                        .ThenInclude(l => l.MediaAssets)
                .Include(c => c.Sections)
                    .ThenInclude(s => s.Quizzes)
                        .ThenInclude(q => q.Questions.OrderBy(q => q.SortOrder))
                            .ThenInclude(q => q.Options.OrderBy(o => o.SortOrder))
                .FirstOrDefaultAsync(c => c.CourseId == courseId);
        }

        public async Task<Lesson?> GetLessonWithMediaAsync(string lessonId)
        {
            return await _context.Lessons.AsNoTracking()
                .Include(l => l.MediaAssets)
                .FirstOrDefaultAsync(l => l.LessonId == lessonId);
        }

        public async Task<Quiz?> GetQuizWithQuestionsAsync(string quizId)
        {
            return await _context.Quizzes.AsNoTracking()
                .Include(q => q.Questions.OrderBy(qq => qq.SortOrder))
                    .ThenInclude(q => q.Options.OrderBy(o => o.SortOrder))
                .FirstOrDefaultAsync(q => q.QuizId == quizId);
        }
    }
}
