using Lumora.Core.DTOs.Admin;
using Lumora.Models.Enums;

namespace Lumora.Core.Services.Interfaces;

public interface IAdminTaxonomyCouponService
{
    Task<TaxonomyAndCouponsPageDto> GetTaxonomyAndCouponsPageAsync(
        CancellationToken cancellationToken = default);

    Task<CategoryDisciplineDto> AddCategoryAsync(
        string name,
        string? description = null,
        CancellationToken cancellationToken = default);

    Task<SkillTagDto> AddTagAsync(
        string name,
        CancellationToken cancellationToken = default);

    Task<bool> CreateCouponAsync(
        string code,
        DiscountType discountType,
        decimal discountValue,
        DateTime validFrom,
        DateTime validTo,
        CancellationToken cancellationToken = default);

    Task<bool> ToggleCouponStatusAsync(
        string couponId,
        CouponStatus newStatus,
        CancellationToken cancellationToken = default);
}