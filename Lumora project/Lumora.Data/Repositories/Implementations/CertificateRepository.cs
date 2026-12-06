using Lumora.Data;
using Lumora.Models;
using Lumora.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Lumora.Repositories.Implementations
{
    public class CertificateRepository : GenericRepository<Certificate>, ICertificateRepository
    {
        public CertificateRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<Certificate?> GetByVerificationIdAsync(string verificationId)
        {
            return await _dbSet.AsNoTracking()
                .Include(c => c.Student)
                .Include(c => c.Course)
                    .ThenInclude(course => course.Instructor)
                .FirstOrDefaultAsync(c => c.VerificationId == verificationId);
        }

        public async Task<IReadOnlyList<Certificate>> GetCertificatesByStudentAsync(string studentId)
        {
            return await _dbSet.AsNoTracking()
                .Where(c => c.StudentId == studentId)
                .Include(c => c.Course)
                .OrderByDescending(c => c.IssuedAt)
                .ToListAsync();
        }
        public async Task<IReadOnlyList<Certificate>> GetRecentCertificatesAsync(int take = 5)
        {
            return await _context.Certificates
                .Include(c => c.Student)
                .Include(c => c.Course)
                .OrderByDescending(c => c.IssuedAt)
                .Take(take)
                .AsNoTracking()
                .ToListAsync();
        }
    }
}
