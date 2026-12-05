using System;
using System.Threading;
using System.Threading.Tasks;
using Lumora.Core.DTOs.Admin;
using Lumora.Core.Repositories;
using Lumora.Core.Services.Interfaces;
using Lumora.Models.Enums;

namespace Lumora.Services;

public class AdminTaxonomyCouponService : IAdminTaxonomyCouponService
{
    private readonly IAdminTaxonomyCouponRepository _taxonomyCouponRepository;

    public AdminTaxonomyCouponService(IAdminTaxonomyCouponRepository taxonomyCouponRepository)
    {
        _taxonomyCouponRepository = taxonomyCouponRepository;
    }

    public async Task<TaxonomyAndCouponsPageDto> GetTaxonomyAndCouponsPageAsync(
        CancellationToken cancellationToken = default)
    {
        return new TaxonomyAndCouponsPageDto
        {
            Categories = await _taxonomyCouponRepository.GetCategoriesWithCourseCountAsync(cancellationToken),
            Tags = await _taxonomyCouponRepository.GetAllTagsAsync(cancellationToken),
            Coupons = await _taxonomyCouponRepository.GetCouponsAsync(cancellationToken)
        };
    }

    public async Task<CategoryDisciplineDto> AddCategoryAsync(
        string name,
        string? description = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return await _taxonomyCouponRepository.AddCategoryAsync(name.Trim(), cancellationToken);
    }

    public async Task<SkillTagDto> AddTagAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return await _taxonomyCouponRepository.AddTagAsync(name.Trim(), cancellationToken);
    }

    public async Task<bool> CreateCouponAsync(
        string code,
        DiscountType discountType,
        decimal discountValue,
        DateTime validFrom,
        DateTime validTo,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code) || discountValue <= 0 || validTo <= validFrom)
            return false;

        var status = validTo <= DateTime.UtcNow ? CouponStatus.Expired : CouponStatus.Active;

        return await _taxonomyCouponRepository.CreateCouponAsync(
            code.Trim().ToUpperInvariant(),
            discountType,
            discountValue,
            validFrom,
            validTo,
            status,
            cancellationToken);
    }

    public async Task<bool> ToggleCouponStatusAsync(
        string couponId,
        CouponStatus newStatus,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(couponId) || !Enum.IsDefined(newStatus))
            return false;

        return await _taxonomyCouponRepository.ToggleCouponStatusAsync(couponId, newStatus, cancellationToken);
    }
}