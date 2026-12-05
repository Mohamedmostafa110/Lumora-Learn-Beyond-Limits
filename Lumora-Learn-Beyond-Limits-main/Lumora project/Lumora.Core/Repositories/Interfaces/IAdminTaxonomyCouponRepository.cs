using Lumora.Core.DTOs.Admin;
using Lumora.Models.Enums;

namespace Lumora.Core.Repositories;

public interface IAdminTaxonomyCouponRepository
{
    Task<IReadOnlyList<CategoryDisciplineDto>> GetCategoriesWithCourseCountAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SkillTagDto>> GetAllTagsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PromotionalVoucherDto>> GetCouponsAsync(CancellationToken cancellationToken = default);

    Task<CategoryDisciplineDto> AddCategoryAsync(string name, CancellationToken cancellationToken = default);
    Task<SkillTagDto> AddTagAsync(string name, CancellationToken cancellationToken = default);
    Task<bool> CreateCouponAsync(
        string code,
        DiscountType discountType,
        decimal discountValue,
        DateTime validFrom,
        DateTime validTo,
        CouponStatus status,
        CancellationToken cancellationToken = default);
    Task<bool> ToggleCouponStatusAsync(string couponId, CouponStatus newStatus, CancellationToken cancellationToken = default);
}