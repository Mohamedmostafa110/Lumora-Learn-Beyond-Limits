using Lumora.Core.DTOs.Admin;
using Lumora.Core.Repositories;
using Lumora.Data;
using Lumora.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace Lumora.Data.Repositories.Implementations;

public class AdminUserManagementRepository : IAdminUserManagementRepository
{
    private readonly AppDbContext _context;

    public AdminUserManagementRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<int> GetTotalRegisteredAccountsCountAsync(CancellationToken cancellationToken = default)
    {
        var studentsCount = await _context.Students.AsNoTracking().CountAsync(cancellationToken);
        var instructorsCount = await _context.Instructors.AsNoTracking().CountAsync(cancellationToken);
        var adminsCount = await _context.Admins.AsNoTracking().CountAsync(cancellationToken);

        return studentsCount + instructorsCount + adminsCount;
    }

    public async Task<IReadOnlyList<PlatformUserListItemDto>> GetUsersAsync(
        AdminUserFilterDto? filter = null,
        CancellationToken cancellationToken = default)
    {
        var students = await _context.Students
            .AsNoTracking()
            .Select(s => new PlatformUserListItemDto
            {
                UserRecordId = s.StudentId,
                IdentityUserId = s.UserId,
                FullName = s.FullName,
                Email = s.Email,
                Role = "STUDENT",
                Affiliation = "Platform Learner",
                RegistrationDate = s.CreatedAt,
                Status = s.AccountStatus.ToString()
            })
            .ToListAsync(cancellationToken);

        var instructors = await _context.Instructors
            .AsNoTracking()
            .Select(i => new PlatformUserListItemDto
            {
                UserRecordId = i.InstructorId,
                IdentityUserId = i.UserId,
                FullName = i.FullName,
                Email = i.Email,
                Role = "INSTRUCTOR",
                Affiliation = "Faculty / Instructor",
                RegistrationDate = i.EmailVerifiedAt,
                Status = i.AccountStatus.ToString()
            })
            .ToListAsync(cancellationToken);

        var admins = await _context.Admins
            .AsNoTracking()
            .Select(a => new PlatformUserListItemDto
            {
                UserRecordId = a.AdminId,
                IdentityUserId = a.UserId,
                FullName = a.FullName,
                Email = a.Email,
                Role = "ADMIN",
                Affiliation = "Platform Governance",
                RegistrationDate = a.EmailVerifiedAt,
                Status = a.AccountStatus.ToString()
            })
            .ToListAsync(cancellationToken);

        var allUsers = students
            .Concat(instructors)
            .Concat(admins)
            .AsEnumerable();

        if (filter is not null)
        {
            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var term = filter.SearchTerm.Trim().ToLower();
                allUsers = allUsers.Where(u =>
                    u.FullName.ToLower().Contains(term) ||
                    u.Email.ToLower().Contains(term) ||
                    u.UserRecordId.ToLower().Contains(term));
            }

            if (!string.IsNullOrWhiteSpace(filter.Role) &&
                !filter.Role.Equals("All", StringComparison.OrdinalIgnoreCase))
            {
                allUsers = allUsers.Where(u =>
                    u.Role.Equals(filter.Role.Trim(), StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(filter.Status) &&
                !filter.Status.Equals("All", StringComparison.OrdinalIgnoreCase))
            {
                allUsers = allUsers.Where(u =>
                    u.Status.Equals(filter.Status.Trim(), StringComparison.OrdinalIgnoreCase));
            }
        }

        return allUsers
            .OrderByDescending(u => u.RegistrationDate ?? DateTime.MinValue)
            .ToList();
    }

    public async Task<bool> UpdateUserStatusAsync(
        string userId,
        AccountStatus newStatus,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return false;

        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.StudentId == userId || s.UserId == userId, cancellationToken);
        if (student is not null)
        {
            student.AccountStatus = newStatus;
            return await _context.SaveChangesAsync(cancellationToken) > 0;
        }

        var instructor = await _context.Instructors
            .FirstOrDefaultAsync(i => i.InstructorId == userId || i.UserId == userId, cancellationToken);
        if (instructor is not null)
        {
            instructor.AccountStatus = newStatus;
            return await _context.SaveChangesAsync(cancellationToken) > 0;
        }

        var admin = await _context.Admins
            .FirstOrDefaultAsync(a => a.AdminId == userId || a.UserId == userId, cancellationToken);
        if (admin is not null)
        {
            admin.AccountStatus = newStatus;
            return await _context.SaveChangesAsync(cancellationToken) > 0;
        }

        return false;
    }
}