using Lumora.Core.DTOs.Admin;
using Lumora.Core.Repositories;
using Lumora.Data;
using Lumora.Models;
using Lumora.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace Lumora.Data.Repositories.Implementations;

public class AdminTaxonomyCouponRepository : IAdminTaxonomyCouponRepository
{
    private readonly AppDbContext _context;

    public AdminTaxonomyCouponRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<CategoryDisciplineDto>> GetCategoriesWithCourseCountAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDisciplineDto
            {
                CategoryId = c.CategoryId,
                Name = c.Name,
                CoursesCount = c.CourseCategories.Count,
                Status = "ACTIVE"
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SkillTagDto>> GetAllTagsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Tags
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new SkillTagDto
            {
                TagId = t.TagId,
                Name = t.Name,
                TaggedCoursesCount = t.CourseTags.Count
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PromotionalVoucherDto>> GetCouponsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Coupons
            .AsNoTracking()
            .OrderByDescending(cp => cp.ValidTo)
            .Select(cp => new PromotionalVoucherDto
            {
                CouponId = cp.CouponId,
                Code = cp.Code,
                DiscountType = cp.DiscountType.ToString(),
                DiscountValue = cp.DiscountValue,
                ValidFrom = cp.ValidFrom,
                ValidTo = cp.ValidTo,
                UsedCount = cp.OrderCoupons.Count,
                Status = cp.Status.ToString()
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<CategoryDisciplineDto> AddCategoryAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        var cleanName = name.Trim();

        var existing = await _context.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Name.ToLower() == cleanName.ToLower(), cancellationToken);

        if (existing is not null)
        {
            return new CategoryDisciplineDto
            {
                CategoryId = existing.CategoryId,
                Name = existing.Name,
                CoursesCount = existing.CourseCategories.Count,
                Status = "ACTIVE"
            };
        }

        var category = new Category
        {
            CategoryId = Guid.NewGuid().ToString(),
            Name = cleanName
        };

        _context.Categories.Add(category);
        await _context.SaveChangesAsync(cancellationToken);

        return new CategoryDisciplineDto
        {
            CategoryId = category.CategoryId,
            Name = category.Name,
            CoursesCount = 0,
            Status = "ACTIVE"
        };
    }

    public async Task<SkillTagDto> AddTagAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        var formattedName = name.Trim();
        if (!formattedName.StartsWith("#"))
        {
            formattedName = "#" + formattedName;
        }
        formattedName = formattedName.ToLowerInvariant().Replace(" ", "-");

        var existing = await _context.Tags
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Name.ToLower() == formattedName.ToLower(), cancellationToken);

        if (existing is not null)
        {
            return new SkillTagDto
            {
                TagId = existing.TagId,
                Name = existing.Name,
                TaggedCoursesCount = existing.CourseTags.Count
            };
        }

        var tag = new Tag
        {
            TagId = Guid.NewGuid().ToString(),
            Name = formattedName
        };

        _context.Tags.Add(tag);
        await _context.SaveChangesAsync(cancellationToken);

        return new SkillTagDto
        {
            TagId = tag.TagId,
            Name = tag.Name,
            TaggedCoursesCount = 0
        };
    }

    public async Task<bool> CreateCouponAsync(
        string code,
        DiscountType discountType,
        decimal discountValue,
        DateTime validFrom,
        DateTime validTo,
        CouponStatus status,
        CancellationToken cancellationToken = default)
    {
        var cleanCode = code.Trim().ToUpperInvariant();

        var alreadyExists = await _context.Coupons
            .AnyAsync(c => c.Code.ToUpper() == cleanCode, cancellationToken);

        if (alreadyExists)
            return false;

        var coupon = new Coupon
        {
            CouponId = Guid.NewGuid().ToString(),
            Code = cleanCode,
            DiscountType = discountType,
            DiscountValue = discountValue,
            ValidFrom = validFrom,
            ValidTo = validTo,
            Status = status
        };

        _context.Coupons.Add(coupon);
        return await _context.SaveChangesAsync(cancellationToken) > 0;
    }

    public async Task<bool> ToggleCouponStatusAsync(
        string couponId,
        CouponStatus newStatus,
        CancellationToken cancellationToken = default)
    {
        var coupon = await _context.Coupons
            .FirstOrDefaultAsync(c => c.CouponId == couponId, cancellationToken);

        if (coupon is null)
            return false;

        coupon.Status = newStatus;
        return await _context.SaveChangesAsync(cancellationToken) > 0;
    }
}