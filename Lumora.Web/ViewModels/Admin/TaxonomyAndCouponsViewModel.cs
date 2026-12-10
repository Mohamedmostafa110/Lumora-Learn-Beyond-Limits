using System.ComponentModel.DataAnnotations;
using Lumora.Core.DTOs.Admin;
using Lumora.Models.Enums;

namespace Lumora.Web.ViewModels.Admin;

public class TaxonomyAndCouponsViewModel
{
    public IReadOnlyList<CategoryDisciplineDto> Categories { get; set; } = [];
    public IReadOnlyList<SkillTagDto> Tags { get; set; } = [];
    public IReadOnlyList<PromotionalVoucherDto> Coupons { get; set; } = [];

    [MaxLength(100, ErrorMessage = "Category name must not exceed 100 characters")]
    public string? NewCategoryName { get; set; }

    [MaxLength(500, ErrorMessage = "Description must not exceed 500 characters")]
    public string? NewCategoryDescription { get; set; }

    [MaxLength(50, ErrorMessage = "Tag name must not exceed 50 characters")]
    public string? NewTagName { get; set; }

    public CreateCouponFormViewModel NewCoupon { get; set; } = new();
}

public class CreateCouponFormViewModel
{
    [Required(ErrorMessage = "Voucher code is required")]
    [MaxLength(50, ErrorMessage = "Voucher code must not exceed 50 characters")]
    public string Code { get; set; } = string.Empty;

    [Required]
    public DiscountType DiscountType { get; set; } = DiscountType.Percentage;

    [Required]
    [Range(0.01, 100000, ErrorMessage = "Invalid discount value")]
    public decimal DiscountValue { get; set; }

    [Required]
    public DateTime ValidFrom { get; set; } = DateTime.UtcNow;

    [Required]
    public DateTime ValidTo { get; set; } = DateTime.UtcNow.AddMonths(1);
}