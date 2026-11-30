using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Av.Form.Controls;
using Av.Form.Enums;
using Av.Form.Models;
using Av.FormItem.Controls;
using Av.FormItem.Enums;
using Av.FormItem.Services;
using Xunit;

namespace Av.Form.Tests;

/// <summary>
/// Form 校验 FieldValue 反射取值测试用的数据模型。
/// </summary>
public sealed class FormTestModel
{
    public string Name { get; set; } = string.Empty;
}

/// <summary>
/// Form 默认值与属性校验（Coerce）测试。
/// <para>规格：<c>Av.Form.md</c> §2 属性表；<c>Columns</c> 取值范围 1-24（代码 ValidateColumns，Form.cs）。</para>
/// </summary>
[Collection("Avalonia")]
public class FormDefaultsTests
{
    [AvaloniaFact]
    public void Defaults_Are_Correct()
    {
        var form = new Av.Form.Controls.Form();

        Assert.Equal(GridLength.Auto, form.LabelWidth);
        Assert.Equal(FormItemLayoutMode.Horizontal, form.LayoutMode);
        Assert.Equal(ValidationTiming.OnInput, form.ValidationTiming);
        Assert.Equal(1, form.Columns);
        Assert.Equal(string.Empty, form.ResponsiveColumns); // 默认固定列模式：响应式仅在显式提供 ResponsiveColumns 时启用
        Assert.Equal(ResponsiveBreakpoint.MD, form.CurrentBreakpoint);
        Assert.Equal(1, form.CurrentColumns);
        Assert.NotNull(form.Items);
        Assert.Empty(form.Items);
    }

    [AvaloniaFact]
    public void Alignment_Defaults_Are_Correct()
    {
        var form = new Av.Form.Controls.Form();
        Assert.Equal(HorizontalAlignment.Left, form.LabelHorizontalAlignment);
        Assert.Equal(VerticalAlignment.Center, form.LabelVerticalAlignment);
        Assert.Equal(HorizontalAlignment.Stretch, form.ContentHorizontalAlignment);
        Assert.Equal(VerticalAlignment.Stretch, form.ContentVerticalAlignment);
    }

    [AvaloniaFact]
    public void Columns_Rejects_Values_Below_One()
    {
        var form = new Av.Form.Controls.Form();

        // Avalonia 12：validate 回调失败时抛出 ArgumentException，属性保留旧值
        Assert.Throws<ArgumentException>(() => form.Columns = 0);
        Assert.Equal(1, form.Columns);

        Assert.Throws<ArgumentException>(() => form.Columns = -5);
        Assert.Equal(1, form.Columns);
    }

    [AvaloniaFact]
    public void Columns_Rejects_Values_Above_24()
    {
        var form = new Av.Form.Controls.Form();

        Assert.Throws<ArgumentException>(() => form.Columns = 25);
        Assert.Equal(1, form.Columns);

        Assert.Throws<ArgumentException>(() => form.Columns = 100);
        Assert.Equal(1, form.Columns);
    }

    [AvaloniaFact]
    public void Columns_Accepts_Valid_Range()
    {
        var form = new Av.Form.Controls.Form();

        form.Columns = 3;
        Assert.Equal(3, form.Columns);

        form.Columns = 24;
        Assert.Equal(24, form.Columns);

        // 非法值抛异常且保留上一次合法值
        Assert.Throws<ArgumentException>(() => form.Columns = 25);
        Assert.Equal(24, form.Columns);
    }

    [AvaloniaFact]
    public void ResponsiveColumns_Can_Be_Set()
    {
        var form = new Av.Form.Controls.Form { ResponsiveColumns = "XS=1,SM=1,MD=2" };
        Assert.Equal("XS=1,SM=1,MD=2", form.ResponsiveColumns);
    }

    [AvaloniaFact]
    public void GetCurrentBreakpointDisplayName_And_Range_Default_To_MD()
    {
        var form = new Av.Form.Controls.Form();
        Assert.Equal("中屏", form.GetCurrentBreakpointDisplayName());
        Assert.Equal("768px - 991px", form.GetCurrentBreakpointRange());
    }
}

/// <summary>
/// Form 校验聚合 API 测试：Validate / ValidateAsync / ValidationCompleted 事件 / FieldName / FieldValue。
/// </summary>
[Collection("Avalonia")]
public class FormValidationApiTests
{
    private static void UseEnglish() => LocalizationService.SetCulture(new CultureInfo("en-US"));

    [AvaloniaFact]
    public void Validate_Empty_Form_Returns_Valid()
    {
        var form = new Av.Form.Controls.Form();
        var result = form.Validate();

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        Assert.Equal(0, result.ValidatedItemsCount);
        Assert.Null(result.FirstErrorMessage);
    }

    [AvaloniaFact]
    public void Validate_All_Valid_Items_Returns_Valid()
    {
        UseEnglish();
        var form = new Av.Form.Controls.Form();
        form.Items.Add(new Av.FormItem.Controls.FormItem());
        form.Items.Add(new Av.FormItem.Controls.FormItem());

        var result = form.Validate();

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        Assert.Equal(2, result.ValidatedItemsCount);
    }

    [AvaloniaFact]
    public void Validate_Collects_Errors_From_Invalid_Items()
    {
        UseEnglish();
        var form = new Av.Form.Controls.Form();
        form.Items.Add(new Av.FormItem.Controls.FormItem { Label = "用户名", CustomValidator = _ => "用户名不能为空" });
        form.Items.Add(new Av.FormItem.Controls.FormItem { Label = "邮箱", CustomValidator = _ => "邮箱格式错误" });

        var result = form.Validate();

        Assert.False(result.IsValid);
        Assert.Equal(2, result.Errors.Count);
        Assert.Equal(2, result.ValidatedItemsCount);
        Assert.Equal("用户名", result.Errors[0].FieldName);
        Assert.Equal("用户名不能为空", result.Errors[0].ErrorMessage);
        Assert.Equal("邮箱", result.Errors[1].FieldName);
        Assert.Equal("邮箱格式错误", result.Errors[1].ErrorMessage);
        Assert.Equal("用户名不能为空", result.FirstErrorMessage);
        Assert.True(result.HasError("用户名"));
        Assert.False(result.HasError("不存在"));
    }

    [AvaloniaFact]
    public void Validate_Mixed_Valid_And_Invalid_Items()
    {
        UseEnglish();
        var form = new Av.Form.Controls.Form();
        form.Items.Add(new Av.FormItem.Controls.FormItem()); // 有效
        form.Items.Add(new Av.FormItem.Controls.FormItem { Label = "年龄", CustomValidator = _ => "年龄不合法" }); // 无效

        var result = form.Validate();

        Assert.False(result.IsValid);
        Assert.Single(result.Errors);
        Assert.Equal(2, result.ValidatedItemsCount);
        Assert.Equal("年龄", result.Errors[0].FieldName);
    }

    [AvaloniaFact]
    public void Validate_FieldName_Uses_Label_First_Then_Name()
    {
        UseEnglish();
        var form = new Av.Form.Controls.Form();
        form.Items.Add(new Av.FormItem.Controls.FormItem { Label = "标签名", Name = "fieldName", CustomValidator = _ => "err" });

        var withLabel = form.Validate();
        Assert.Equal("标签名", withLabel.Errors[0].FieldName);

        var form2 = new Av.Form.Controls.Form();
        form2.Items.Add(new Av.FormItem.Controls.FormItem { Name = "onlyName", CustomValidator = _ => "err" });

        var withName = form2.Validate();
        Assert.Equal("onlyName", withName.Errors[0].FieldName);
    }

    [AvaloniaFact]
    public void Validate_FieldValue_From_DataContext_Binding()
    {
        UseEnglish();
        var model = new FormTestModel { Name = "abc" };
        var form = new Av.Form.Controls.Form();
        form.Items.Add(new Av.FormItem.Controls.FormItem
        {
            Label = "名称",
            DataContext = model,
            BindingPath = nameof(FormTestModel.Name),
            CustomValidator = _ => "err"
        });

        var result = form.Validate();

        Assert.Equal("abc", result.Errors[0].FieldValue);
    }

    [AvaloniaFact]
    public void Validate_FieldValue_From_Content_Control()
    {
        UseEnglish();
        var form = new Av.Form.Controls.Form();
        form.Items.Add(new Av.FormItem.Controls.FormItem
        {
            Label = "内容",
            Content = new Avalonia.Controls.TextBox { Text = "hello" },
            CustomValidator = _ => "err"
        });

        var result = form.Validate();

        // GetValueFromContent：TextBox → Text
        Assert.Equal("hello", result.Errors[0].FieldValue);
    }

    [AvaloniaFact]
    public void Validate_Raises_ValidationCompleted_With_Sync_Flag()
    {
        UseEnglish();
        var form = new Av.Form.Controls.Form();
        form.Items.Add(new Av.FormItem.Controls.FormItem());
        ValidationCompletedEventArgs? captured = null;
        form.ValidationCompleted += (_, e) => captured = e;

        var result = form.Validate();

        Assert.NotNull(captured);
        Assert.Same(result, captured!.Result);
        Assert.False(captured.IsAsyncValidation);
        Assert.True(captured.CompletedTime <= DateTime.Now);
    }

    [AvaloniaFact]
    public async Task ValidateAsync_Valid_Form_Returns_Valid()
    {
        UseEnglish();
        var form = new Av.Form.Controls.Form();
        form.Items.Add(new Av.FormItem.Controls.FormItem());
        form.Items.Add(new Av.FormItem.Controls.FormItem());

        var result = await form.ValidateAsync();

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        Assert.Equal(2, result.ValidatedItemsCount);
    }

    [AvaloniaFact]
    public async Task ValidateAsync_Collects_All_Errors_Concurrently()
    {
        UseEnglish();
        var form = new Av.Form.Controls.Form();
        form.Items.Add(new Av.FormItem.Controls.FormItem { Label = "A", CustomValidator = _ => "errA" });
        form.Items.Add(new Av.FormItem.Controls.FormItem { Label = "B" }); // 有效
        form.Items.Add(new Av.FormItem.Controls.FormItem { Label = "C", CustomValidator = _ => "errC" });

        var result = await form.ValidateAsync();

        Assert.False(result.IsValid);
        Assert.Equal(2, result.Errors.Count);
        Assert.Equal(3, result.ValidatedItemsCount);
        Assert.Equal("A", result.Errors[0].FieldName);
        Assert.Equal("C", result.Errors[1].FieldName);
    }

    [AvaloniaFact]
    public async Task ValidateAsync_Raises_ValidationCompleted_With_Async_Flag()
    {
        UseEnglish();
        var form = new Av.Form.Controls.Form();
        form.Items.Add(new Av.FormItem.Controls.FormItem());
        ValidationCompletedEventArgs? captured = null;
        form.ValidationCompleted += (_, e) => captured = e;

        var result = await form.ValidateAsync();

        Assert.NotNull(captured);
        Assert.Same(result, captured!.Result);
        Assert.True(captured.IsAsyncValidation);
    }
}

/// <summary>
/// Form 集合查询 API 测试：GetFormItems / GetFormItem。
/// </summary>
[Collection("Avalonia")]
public class FormItemsQueryTests
{
    [AvaloniaFact]
    public void GetFormItems_Filters_Out_Non_FormItem_Controls()
    {
        var form = new Av.Form.Controls.Form();
        form.Items.Add(new Av.FormItem.Controls.FormItem());
        form.Items.Add(new Avalonia.Controls.Button());
        form.Items.Add(new Av.FormItem.Controls.FormItem());

        var items = form.GetFormItems().ToList();

        Assert.Equal(2, items.Count);
        Assert.All(items, i => Assert.IsType<Av.FormItem.Controls.FormItem>(i));
    }

    [AvaloniaFact]
    public void GetFormItem_Finds_By_Name_Case_Insensitive()
    {
        var form = new Av.Form.Controls.Form();
        var item = new Av.FormItem.Controls.FormItem { Name = "MyField" };
        form.Items.Add(item);

        Assert.Same(item, form.GetFormItem("myfield"));
        Assert.Same(item, form.GetFormItem("MYFIELD"));
        Assert.Null(form.GetFormItem("nope"));
    }
}
