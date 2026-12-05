using Lumora.Common.Constants;
using Lumora.Core.Services.Interfaces;
using Lumora.Models.Enums;
using Lumora.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lumora.Web.Controllers;

[Authorize(Roles = PlatformRoles.Admin)]
public class AdminTaxonomyAndCouponsController : Controller
{
    private readonly IAdminTaxonomyCouponService _taxonomyCouponService;

    public AdminTaxonomyAndCouponsController(IAdminTaxonomyCouponService taxonomyCouponService)
    {
        _taxonomyCouponService = taxonomyCouponService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        var page = await _taxonomyCouponService.GetTaxonomyAndCouponsPageAsync(cancellationToken);

        var vm = new TaxonomyAndCouponsViewModel
        {
            Categories = page.Categories,
            Tags = page.Tags,
            Coupons = page.Coupons
        };

        return View("~/Views/Admin/TaxonomyAndCoupons.cshtml", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCategory(
        string? categoryName,
        string? description,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(categoryName))
        {
            TempData["ErrorMessage"] = "Track name is required.";
            return RedirectToAction(nameof(Index));
        }

        await _taxonomyCouponService.AddCategoryAsync(categoryName, description, cancellationToken);
        TempData["SuccessMessage"] = "New category track added successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTag(
        string? tagName,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(tagName))
        {
            TempData["ErrorMessage"] = "Tag name is required.";
            return RedirectToAction(nameof(Index));
        }

        await _taxonomyCouponService.AddTagAsync(tagName, cancellationToken);
        TempData["SuccessMessage"] = "Skill tag added to search indexing.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCoupon(
        string code,
        DiscountType discountType,
        decimal discountValue,
        DateTime? validFrom,
        DateTime validTo,
        CancellationToken cancellationToken = default)
    {
        var startDate = validFrom ?? DateTime.UtcNow;

        if (string.IsNullOrWhiteSpace(code) || discountValue <= 0 || validTo <= startDate)
        {
            TempData["ErrorMessage"] = "Please enter valid coupon details and a future expiration date.";
            return RedirectToAction(nameof(Index));
        }

        var created = await _taxonomyCouponService.CreateCouponAsync(
            code, discountType, discountValue, startDate, validTo, cancellationToken);

        TempData[created ? "SuccessMessage" : "ErrorMessage"] = created
            ? "Promotional voucher deployed successfully."
            : "Coupon code already exists or could not be saved.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleCouponStatus(
        string couponId,
        CouponStatus newStatus,
        CancellationToken cancellationToken = default)
    {
        var updated = await _taxonomyCouponService.ToggleCouponStatusAsync(couponId, newStatus, cancellationToken);
        TempData[updated ? "SuccessMessage" : "ErrorMessage"] = updated
            ? "Coupon status updated."
            : "Unable to update coupon status.";

        return RedirectToAction(nameof(Index));
    }
}