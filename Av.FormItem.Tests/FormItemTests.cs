using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Av.FormItem.Controls;
using Av.FormItem.Enums;
using Av.FormItem.Services;
using Xunit;

namespace Av.FormItem.Tests;

/// <summary>
/// FormItem 默认值测试。
/// <para>规格来源：<c>Av.Form.md</c> §3 属性表；未覆盖处按代码实现（FormItem.cs 属性注册默认值）。</para>
/// </summary>
[Collection("Avalonia")]
public class FormItemDefaultsTests
{
    [AvaloniaFact]
    public void Defaults_Are_Correct()
    {
        var item = new Av.FormItem.Controls.FormItem();

        Assert.Null(item.Label);                                  // 未注册默认值 → null
        Assert.Equal(GridLength.Auto, item.LabelWidth);
        Assert.False(item.IsRequired);
        Assert.True(string.IsNullOrEmpty(item.ErrorMessage));     // 未注册默认值 → null（等价空串）
        Assert.Equal(FormItemLayoutMode.Horizontal, item.LayoutMode);
        Assert.Equal(ValidationTiming.OnInput, item.ValidationTiming);
        Assert.True(item.EnableValidation);
        Assert.Null(item.CustomValidator);
        Assert.Null(item.BindingPath);
        Assert.Null(item.ActualBinding);
        Assert.False(item.ActualIsRequired);
    }

    [AvaloniaFact]
    public void Alignment_Defaults_Are_Correct()
    {
        var item = new Av.FormItem.Controls.FormItem();
        Assert.Equal(HorizontalAlignment.Left, item.LabelHorizontalAlignment);
        Assert.Equal(VerticalAlignment.Center, item.LabelVerticalAlignment);
        Assert.Equal(HorizontalAlignment.Stretch, item.ContentHorizontalAlignment);
        Assert.Equal(VerticalAlignment.Stretch, item.ContentVerticalAlignment);
    }

    [AvaloniaFact]
    public void Label_Can_Be_Set_And_Read()
    {
        var item = new Av.FormItem.Controls.FormItem { Label = "用户名" };
        Assert.Equal("用户名", item.Label);
    }

    [AvaloniaFact]
    public void ErrorMessage_Default_Is_Empty()
    {
        var item = new Av.FormItem.Controls.FormItem();
        // 代码未注册默认值（AvaloniaProperty.Register 无 defaultValue），实际为 null，语义上等价空串。
        Assert.True(string.IsNullOrEmpty(item.ErrorMessage));
    }
}

/// <summary>
/// FormItem.ActualBinding（BindingPath → TwoWay Binding 的惰性构造）测试。
/// </summary>
[Collection("Avalonia")]
public class FormItemActualBindingTests
{
    [AvaloniaFact]
    public void ActualBinding_Is_Null_When_BindingPath_Not_Set()
    {
        var item = new Av.FormItem.Controls.FormItem();
        Assert.Null(item.ActualBinding);
    }

    [AvaloniaFact]
    public void ActualBinding_Creates_TwoWay_Binding_From_BindingPath()
    {
        var item = new Av.FormItem.Controls.FormItem { BindingPath = "Name" };
        var binding = Assert.IsType<Binding>(item.ActualBinding);
        Assert.Equal("Name", binding.Path);
        Assert.Equal(BindingMode.TwoWay, binding.Mode);
    }

    [AvaloniaFact]
    public void ActualBinding_Is_Recreated_When_BindingPath_Changes()
    {
        var item = new Av.FormItem.Controls.FormItem { BindingPath = "Name" };
        var first = item.ActualBinding;

        item.BindingPath = "Age";
        var second = item.ActualBinding;

        Assert.NotSame(first, second);
        Assert.Equal("Age", Assert.IsType<Binding>(second).Path);
    }

    [AvaloniaFact]
    public void ActualBinding_Is_Null_When_BindingPath_Is_Empty()
    {
        var item = new Av.FormItem.Controls.FormItem { BindingPath = "" };
        Assert.Null(item.ActualBinding);

        // 代码行为：仅 null/空串 视为无路径；空白串会被当作合法路径构造 Binding（不 Trim）。
        item.BindingPath = "   ";
        Assert.NotNull(item.ActualBinding);
        Assert.Equal("   ", Assert.IsType<Binding>(item.ActualBinding).Path);
    }
}

/// <summary>
/// FormItem.ActualIsRequired（IsRequired 或绑定属性可空性推导）测试。
/// <para>代码逻辑（FormItem.cs IsValueTypeNullable）：显式 IsRequired=true 恒为 true；
/// 否则绑定属性带可空注解（<c>string?</c>/<c>int?</c>）时为 true；<c>[Required]</c> 标注的属性
/// 在该路径下返回 false（视为"不可空"）。</para>
/// </summary>
[Collection("Avalonia")]
public class FormItemActualIsRequiredTests
{
    [AvaloniaFact]
    public void ActualIsRequired_False_By_Default()
    {
        var item = new Av.FormItem.Controls.FormItem();
        Assert.False(item.ActualIsRequired);
    }

    [AvaloniaFact]
    public void ActualIsRequired_True_When_IsRequired_Set()
    {
        var item = new Av.FormItem.Controls.FormItem { IsRequired = true };
        Assert.True(item.ActualIsRequired);
    }

    [AvaloniaFact]
    public void ActualIsRequired_True_For_Nullable_Reference_Property()
    {
        var model = new FormItemTestModel();
        var item = new Av.FormItem.Controls.FormItem
        {
            DataContext = model,
            BindingPath = nameof(FormItemTestModel.NullableName)
        };
        Assert.True(item.ActualIsRequired);
    }

    [AvaloniaFact]
    public void ActualIsRequired_False_For_NonNullable_Reference_Property()
    {
        var model = new FormItemTestModel();
        var item = new Av.FormItem.Controls.FormItem
        {
            DataContext = model,
            BindingPath = nameof(FormItemTestModel.NonNullableName)
        };
        Assert.False(item.ActualIsRequired);
    }

    [AvaloniaFact]
    public void ActualIsRequired_True_For_Nullable_Value_Property()
    {
        var model = new FormItemTestModel();
        var item = new Av.FormItem.Controls.FormItem
        {
            DataContext = model,
            BindingPath = nameof(FormItemTestModel.NullableAge)
        };
        Assert.True(item.ActualIsRequired);
    }

    [AvaloniaFact]
    public void ActualIsRequired_False_For_NonNullable_Value_Property()
    {
        var model = new FormItemTestModel();
        var item = new Av.FormItem.Controls.FormItem
        {
            DataContext = model,
            BindingPath = nameof(FormItemTestModel.Age)
        };
        Assert.False(item.ActualIsRequired);
    }

    [AvaloniaFact]
    public void ActualIsRequired_False_For_Required_Annotated_Property()
    {
        // 代码行为：IsValueTypeNullable 对带 [Required] 的属性直接返回 false（视为"不可空"），
        // 与 Validate 中 [Required] → 需要必填校验 的逻辑不一致。此测试按代码实际行为断言。
        var model = new FormItemTestModel();
        var item = new Av.FormItem.Controls.FormItem
        {
            DataContext = model,
            BindingPath = nameof(FormItemTestModel.RequiredName)
        };
        Assert.False(item.ActualIsRequired);
    }

    [AvaloniaFact]
    public void ActualIsRequired_False_When_DataContext_Missing()
    {
        var item = new Av.FormItem.Controls.FormItem { BindingPath = nameof(FormItemTestModel.NullableName) };
        Assert.False(item.ActualIsRequired);
    }

    [AvaloniaFact]
    public void ActualIsRequired_False_When_BindingPath_Missing()
    {
        var item = new Av.FormItem.Controls.FormItem { DataContext = new FormItemTestModel() };
        Assert.False(item.ActualIsRequired);
    }
}

/// <summary>
/// FormItem.Validate() 校验链测试：自定义校验器优先 → DataAnnotations → 可空性推断。
/// <para>规格：<c>Av.Form.md</c> §7；消息断言固定使用 en-US 文化以保证确定性。</para>
/// </summary>
[Collection("Avalonia")]
public class FormItemValidateTests
{
    private static void UseEnglish() => LocalizationService.SetCulture(new CultureInfo("en-US"));

    private static Av.FormItem.Controls.FormItem CreateItem(string bindingPath, FormItemTestModel model)
        => new() { DataContext = model, BindingPath = bindingPath };

    [AvaloniaFact]
    public void Validate_Returns_Null_When_No_Validator_And_No_Binding()
    {
        UseEnglish();
        var item = new Av.FormItem.Controls.FormItem { DataContext = new FormItemTestModel() };
        Assert.Null(item.Validate());
    }

    [AvaloniaFact]
    public void Validate_Returns_Null_When_EnableValidation_False()
    {
        UseEnglish();
        var item = new Av.FormItem.Controls.FormItem
        {
            DataContext = new FormItemTestModel { RequiredName = "" },
            BindingPath = nameof(FormItemTestModel.RequiredName),
            EnableValidation = false
        };
        Assert.Null(item.Validate());
    }

    [AvaloniaFact]
    public void Validate_CustomValidator_Receives_DataContext()
    {
        UseEnglish();
        var model = new FormItemTestModel();
        var item = new Av.FormItem.Controls.FormItem { DataContext = model };
        object? received = null;
        item.CustomValidator = v =>
        {
            received = v;
            return string.IsNullOrEmpty((v as FormItemTestModel)?.NonNullableName) ? "Name required" : null!;
        };

        Assert.Equal("Name required", item.Validate());
        Assert.Same(model, received);
    }

    [AvaloniaFact]
    public void Validate_CustomValidator_Error_Takes_Priority_Over_Annotations()
    {
        UseEnglish();
        var model = new FormItemTestModel { RequiredName = "" };
        var item = CreateItem(nameof(FormItemTestModel.RequiredName), model);
        item.CustomValidator = _ => "custom first";

        Assert.Equal("custom first", item.Validate());
    }

    [AvaloniaFact]
    public void Validate_CustomValidator_Passing_Falls_Through_To_Annotations()
    {
        UseEnglish();
        var model = new FormItemTestModel { RequiredName = "" };
        var item = CreateItem(nameof(FormItemTestModel.RequiredName), model);
        item.CustomValidator = _ => null!;

        Assert.Equal("RequiredName is required", item.Validate());
    }

    [AvaloniaFact]
    public void Validate_Required_On_Empty_String()
    {
        UseEnglish();
        var model = new FormItemTestModel { RequiredName = "" };
        var item = CreateItem(nameof(FormItemTestModel.RequiredName), model);

        Assert.Equal("RequiredName is required", item.Validate());
    }

    [AvaloniaFact]
    public void Validate_Required_Passes_When_Non_Empty()
    {
        UseEnglish();
        var model = new FormItemTestModel { RequiredName = "张三" };
        var item = CreateItem(nameof(FormItemTestModel.RequiredName), model);

        Assert.Null(item.Validate());
    }

    [AvaloniaFact]
    public void Validate_Required_Uses_Custom_ErrorMessage()
    {
        UseEnglish();
        var model = new FormItemTestModel { CustomRequiredName = "" };
        var item = CreateItem(nameof(FormItemTestModel.CustomRequiredName), model);

        Assert.Equal("CustomRequiredMessage", item.Validate());
    }

    [AvaloniaFact]
    public void Validate_Required_Uses_Display_Name_As_Field_Name()
    {
        UseEnglish();
        var model = new FormItemTestModel { DisplayRequired = "" };
        var item = CreateItem(nameof(FormItemTestModel.DisplayRequired), model);

        Assert.Equal("必填显示名 is required", item.Validate());
    }

    [AvaloniaFact]
    public void Validate_Label_Takes_Priority_Over_Display_Name()
    {
        UseEnglish();
        var model = new FormItemTestModel { DisplayRequired = "" };
        var item = CreateItem(nameof(FormItemTestModel.DisplayRequired), model);
        item.Label = "标签优先";

        Assert.Equal("标签优先 is required", item.Validate());
    }

    [AvaloniaFact]
    public void Validate_NonNullable_Reference_Is_Required_By_Default()
    {
        UseEnglish();
        var model = new FormItemTestModel { NonNullableName = "" };
        var item = CreateItem(nameof(FormItemTestModel.NonNullableName), model);

        // 代码意图：非空引用类型（NRT NotNull）在没有 [Required] 时也会触发必填校验。
        Assert.Equal("NonNullableName is required", item.Validate());
    }

    [AvaloniaFact]
    public void Validate_Nullable_Reference_Skips_Required_Check()
    {
        UseEnglish();
        var model = new FormItemTestModel { NullableName = null };
        var item = CreateItem(nameof(FormItemTestModel.NullableName), model);

        Assert.Null(item.Validate());
    }

    [AvaloniaFact]
    public void Validate_StringLength_Max_Exceeded()
    {
        UseEnglish();
        var model = new FormItemTestModel { MaxLen = "12345678901" };
        var item = CreateItem(nameof(FormItemTestModel.MaxLen), model);

        Assert.Equal("MaxLen cannot exceed 10 characters", item.Validate());
    }

    [AvaloniaFact]
    public void Validate_StringLength_Min_And_Max()
    {
        UseEnglish();
        var model = new FormItemTestModel { MinMaxLen = "ab" };
        var item = CreateItem(nameof(FormItemTestModel.MinMaxLen), model);

        Assert.Equal("MinMaxLen must be between 3 and 10 characters", item.Validate());
    }

    [AvaloniaFact]
    public void Validate_Range_Out_Of_Bounds()
    {
        UseEnglish();
        var model = new FormItemTestModel { RangeAge = 16 };
        var item = CreateItem(nameof(FormItemTestModel.RangeAge), model);

        Assert.Equal("RangeAge must be between 18 and 65", item.Validate());
    }

    [AvaloniaFact]
    public void Validate_Range_Passes_When_In_Bounds()
    {
        UseEnglish();
        var model = new FormItemTestModel { RangeAge = 30 };
        var item = CreateItem(nameof(FormItemTestModel.RangeAge), model);

        Assert.Null(item.Validate());
    }

    [AvaloniaFact]
    public void Validate_Range_Uses_Custom_ErrorMessage()
    {
        UseEnglish();
        var model = new FormItemTestModel { CustomRangeAge = 20 };
        var item = CreateItem(nameof(FormItemTestModel.CustomRangeAge), model);

        Assert.Equal("自定义范围错误", item.Validate());
    }

    [AvaloniaFact]
    public void Validate_RegularExpression_Mismatch()
    {
        UseEnglish();
        var model = new FormItemTestModel { Code = "abc" };
        var item = CreateItem(nameof(FormItemTestModel.Code), model);

        Assert.Equal("Code format is invalid", item.Validate());
    }

    [AvaloniaFact]
    public void Validate_RegularExpression_Passes_When_Match()
    {
        UseEnglish();
        var model = new FormItemTestModel { Code = "ABC" };
        var item = CreateItem(nameof(FormItemTestModel.Code), model);

        Assert.Null(item.Validate());
    }

    [AvaloniaFact]
    public void Validate_Email_Invalid()
    {
        UseEnglish();
        var model = new FormItemTestModel { Email = "not-an-email" };
        var item = CreateItem(nameof(FormItemTestModel.Email), model);

        // 代码细节：邮箱消息模板 {0} 填入的是"值"而非字段名。
        Assert.Equal("not-an-email is not a valid email address", item.Validate());
    }

    [AvaloniaFact]
    public void Validate_Email_Passes_When_Valid()
    {
        UseEnglish();
        var model = new FormItemTestModel { Email = "a@b.com" };
        var item = CreateItem(nameof(FormItemTestModel.Email), model);

        Assert.Null(item.Validate());
    }

    [AvaloniaFact]
    public void Validate_Phone_Invalid()
    {
        UseEnglish();
        // 注意：.NET 10 的 PhoneAttribute 只校验"纯数字+分隔符"形式、不校验长度，
        // "123" 会被判为合法；因此用含字母的值触发失败。
        var model = new FormItemTestModel { Phone = "abc" };
        var item = CreateItem(nameof(FormItemTestModel.Phone), model);

        Assert.Equal("Phone is not a valid phone number", item.Validate());
    }

    [AvaloniaFact]
    public void Validate_Url_Invalid()
    {
        UseEnglish();
        var model = new FormItemTestModel { Website = "not-a-url" };
        var item = CreateItem(nameof(FormItemTestModel.Website), model);

        Assert.Equal("Website is not a valid URL", item.Validate());
    }

    [AvaloniaFact]
    public void Validate_Url_Passes_When_Valid()
    {
        UseEnglish();
        var model = new FormItemTestModel { Website = "https://example.com" };
        var item = CreateItem(nameof(FormItemTestModel.Website), model);

        Assert.Null(item.Validate());
    }

    [AvaloniaFact]
    public void Validate_MinLength()
    {
        UseEnglish();
        var model = new FormItemTestModel { MinLen = "ab" };
        var item = CreateItem(nameof(FormItemTestModel.MinLen), model);

        Assert.Equal("MinLen must be at least 3 characters", item.Validate());
    }

    [AvaloniaFact]
    public void Validate_MaxLength()
    {
        UseEnglish();
        var model = new FormItemTestModel { MaxLen5 = "abcdef" };
        var item = CreateItem(nameof(FormItemTestModel.MaxLen5), model);

        Assert.Equal("MaxLen5 cannot exceed 5 characters", item.Validate());
    }

    [AvaloniaFact]
    public void Validate_CreditCard_Invalid()
    {
        UseEnglish();
        var model = new FormItemTestModel { CardNumber = "1234567890123456" };
        var item = CreateItem(nameof(FormItemTestModel.CardNumber), model);

        Assert.Equal("CardNumber is not a valid credit card number", item.Validate());
    }

    [AvaloniaFact]
    public void Validate_CreditCard_Passes_When_Valid()
    {
        UseEnglish();
        var model = new FormItemTestModel { CardNumber = "4111111111111111" };
        var item = CreateItem(nameof(FormItemTestModel.CardNumber), model);

        Assert.Null(item.Validate());
    }

    [AvaloniaFact]
    public void Validate_Compare_Mismatch_Is_Not_Detected_Without_ValidationContext()
    {
        UseEnglish();
        var model = new FormItemTestModel { Password = "a", ConfirmPassword = "b" };
        var item = CreateItem(nameof(FormItemTestModel.Password), model);

        // 组件问题：校验循环调用 attr.IsValid(value)（无 ValidationContext），
        // CompareAttribute 单参重载恒返回 true，导致 Compare 校验形同虚设。
        Assert.Null(item.Validate());
    }

    [AvaloniaFact]
    public void Validate_Display_Name_Used_In_Message()
    {
        UseEnglish();
        var model = new FormItemTestModel { DisplayAge = 20 };
        var item = CreateItem(nameof(FormItemTestModel.DisplayAge), model);

        Assert.Equal("显示名称 must be between 1 and 10", item.Validate());
    }

    [AvaloniaFact]
    public void Validate_BindingPath_To_Missing_Property_Returns_Null()
    {
        UseEnglish();
        var item = new Av.FormItem.Controls.FormItem
        {
            DataContext = new FormItemTestModel(),
            BindingPath = "NoSuchProperty"
        };

        Assert.Null(item.Validate());
    }
}

/// <summary>
/// FormItem.TriggerValidation / TriggerValidationAsync / ClearValidationError / SetValidationError 测试。
/// </summary>
[Collection("Avalonia")]
public class FormItemTriggerValidationTests
{
    private static void UseEnglish() => LocalizationService.SetCulture(new CultureInfo("en-US"));

    private static Av.FormItem.Controls.FormItem CreateInvalidItem()
    {
        UseEnglish();
        var model = new FormItemTestModel { RequiredName = "" };
        return new Av.FormItem.Controls.FormItem
        {
            DataContext = model,
            BindingPath = nameof(FormItemTestModel.RequiredName),
            Label = "名称"
        };
    }

    [AvaloniaFact]
    public void TriggerValidation_Returns_Valid_For_Good_Value()
    {
        var model = new FormItemTestModel { RequiredName = "x" };
        var item = new Av.FormItem.Controls.FormItem
        {
            DataContext = model,
            BindingPath = nameof(FormItemTestModel.RequiredName)
        };

        var (result, errorMsg) = item.TriggerValidation();

        Assert.True(result);
        Assert.Null(errorMsg);
        Assert.Equal(string.Empty, item.ErrorMessage);
        Assert.DoesNotContain("error", item.Classes);
    }

    [AvaloniaFact]
    public void TriggerValidation_Returns_Invalid_And_Sets_Error_Message()
    {
        var item = CreateInvalidItem();

        var (result, errorMsg) = item.TriggerValidation();

        Assert.False(result);
        Assert.Equal("名称 is required", errorMsg);
        Assert.Equal("名称 is required", item.ErrorMessage);
    }

    [AvaloniaFact]
    public void TriggerValidation_Adds_Error_Class()
    {
        var item = CreateInvalidItem();

        item.TriggerValidation();

        Assert.Contains("error", item.Classes);
    }

    [AvaloniaFact]
    public void TriggerValidation_Clears_Error_Class_After_Fix()
    {
        var item = CreateInvalidItem();
        item.TriggerValidation();
        Assert.Contains("error", item.Classes);

        ((FormItemTestModel)item.DataContext!).RequiredName = "ok";
        var (result, errorMsg) = item.TriggerValidation();

        Assert.True(result);
        Assert.Null(errorMsg);
        Assert.DoesNotContain("error", item.Classes);
        Assert.Equal(string.Empty, item.ErrorMessage);
    }

    [AvaloniaFact]
    public void TriggerValidation_Returns_True_When_EnableValidation_False()
    {
        var item = CreateInvalidItem();
        item.EnableValidation = false;

        var (result, errorMsg) = item.TriggerValidation();

        Assert.True(result);
        Assert.Null(errorMsg);
    }

    [AvaloniaFact]
    public async Task TriggerValidationAsync_Returns_Same_Result_As_TriggerValidation()
    {
        var item = CreateInvalidItem();

        var (result, errorMsg) = await item.TriggerValidationAsync();

        Assert.False(result);
        Assert.Equal("名称 is required", errorMsg);
        Assert.Equal("名称 is required", item.ErrorMessage);
    }

    [AvaloniaFact]
    public void SetValidationError_Sets_Message_And_Error_Class()
    {
        var item = new Av.FormItem.Controls.FormItem();

        item.SetValidationError("manual error");

        Assert.Equal("manual error", item.ErrorMessage);
        Assert.Contains("error", item.Classes);
    }

    [AvaloniaFact]
    public void SetValidationError_Null_Becomes_Empty()
    {
        var item = new Av.FormItem.Controls.FormItem();

        item.SetValidationError(null!);

        Assert.Equal(string.Empty, item.ErrorMessage);
        Assert.DoesNotContain("error", item.Classes);
    }

    [AvaloniaFact]
    public void ClearValidationError_Clears_Message_And_Error_Class()
    {
        var item = new Av.FormItem.Controls.FormItem();
        item.SetValidationError("oops");
        Assert.Contains("error", item.Classes);

        item.ClearValidationError();

        Assert.Equal(string.Empty, item.ErrorMessage);
        Assert.DoesNotContain("error", item.Classes);
    }

    [AvaloniaFact]
    public void ErrorMessage_Change_Updates_Error_Class_Directly()
    {
        var item = new Av.FormItem.Controls.FormItem();
        Assert.DoesNotContain("error", item.Classes);

        item.ErrorMessage = "直接设置";
        Assert.Contains("error", item.Classes);

        item.ErrorMessage = string.Empty;
        Assert.DoesNotContain("error", item.Classes);
    }
}

/// <summary>
/// 文化变更触发 FormItem 重新校验并更新错误消息的测试。
/// <para>规格：<c>Av.Form.md</c> §9 运行时语言切换。</para>
/// </summary>
[Collection("Avalonia")]
public class FormItemCultureChangeTests
{
    [AvaloniaFact]
    public void Culture_Change_Revalidates_And_Updates_Error_Message()
    {
        // 重置为默认本地化实例（en-US + zh-CN 均支持），避免受其他测试替换实例影响
        LocalizationService.Configure(new LocalizationOptions());
        LocalizationService.SetCulture(new CultureInfo("en-US"));
        var model = new FormItemTestModel { RequiredName = "" };
        var item = new Av.FormItem.Controls.FormItem
        {
            DataContext = model,
            BindingPath = nameof(FormItemTestModel.RequiredName),
            Label = "名称"
        };
        item.TriggerValidation();
        Assert.Equal("名称 is required", item.ErrorMessage);

        LocalizationService.SetCulture(new CultureInfo("zh-CN"));

        Assert.Equal("名称 为必填项", item.ErrorMessage);

        // 恢复默认文化，避免影响同集合后续测试
        LocalizationService.SetCulture(new CultureInfo("en-US"));
    }
}
