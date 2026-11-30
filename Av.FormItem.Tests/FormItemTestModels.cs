using System.ComponentModel.DataAnnotations;

namespace Av.FormItem.Tests;

/// <summary>
/// FormItem 校验 / 可空性推导测试用的数据模型。
/// 属性命名与可空性注解（项目 <c>Nullable</c> 已启用）会被 FormItem 通过反射
/// （<c>NullabilityInfoContext</c>）读取，用于 ActualIsRequired 与 Validate 的推断。
/// </summary>
public sealed class FormItemTestModel
{
    public string? NullableName { get; set; }

    public string NonNullableName { get; set; } = string.Empty;

    public int? NullableAge { get; set; }

    public int Age { get; set; }

    [Required]
    public string RequiredName { get; set; } = string.Empty;

    [Required(ErrorMessage = "CustomRequiredMessage")]
    public string CustomRequiredName { get; set; } = string.Empty;

    [Required]
    [Display(Name = "必填显示名")]
    public string DisplayRequired { get; set; } = string.Empty;

    [StringLength(10)]
    public string MaxLen { get; set; } = string.Empty;

    [StringLength(10, MinimumLength = 3)]
    public string MinMaxLen { get; set; } = string.Empty;

    [Range(18, 65)]
    public int RangeAge { get; set; }

    [Range(1, 10, ErrorMessage = "自定义范围错误")]
    public int CustomRangeAge { get; set; }

    [RegularExpression("^[A-Z]+$")]
    public string Code { get; set; } = string.Empty;

    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Phone]
    public string Phone { get; set; } = string.Empty;

    [Url]
    public string Website { get; set; } = string.Empty;

    [MinLength(3)]
    public string MinLen { get; set; } = string.Empty;

    [MaxLength(5)]
    public string MaxLen5 { get; set; } = string.Empty;

    [CreditCard]
    public string CardNumber { get; set; } = string.Empty;

    [Compare(nameof(ConfirmPassword))]
    public string Password { get; set; } = string.Empty;

    public string ConfirmPassword { get; set; } = string.Empty;

    [Display(Name = "显示名称")]
    [Range(1, 10)]
    public int DisplayAge { get; set; }
}
