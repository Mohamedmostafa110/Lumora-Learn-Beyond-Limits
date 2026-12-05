namespace Lumora.Core.DTOs.Admin;

public class CategoryDisciplineDto
{
    public string CategoryId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int CoursesCount { get; set; }
    public string Status { get; set; } = "ACTIVE";
}

public class SkillTagDto
{
    public string TagId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int TaggedCoursesCount { get; set; }
}

public class PromotionalVoucherDto
{
    public string CouponId { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string DiscountType { get; set; } = string.Empty;
    public decimal DiscountValue { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }
    public int UsedCount { get; set; }
    public string Status { get; set; } = string.Empty;
}