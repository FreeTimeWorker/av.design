using Avalonia.Headless.XUnit;
using Xunit;

namespace Av.FormItem.Tests;

/// <summary>
/// FormItem 错误态 → 内部 Av 输入控件 HasError 同步测试。
/// <para>替换 demo 内层控件为 Av 系列后，FormItem.error 需让 AvTextBox/AvNumberInput/AvDatePicker
/// 等进入自身错误视觉（:error 红框）；同步逻辑与模板无关，可直接断言属性。</para>
/// </summary>
public class FormItemErrorStateTests
{
    [AvaloniaFact]
    public void Error_Message_Sets_HasError_On_AvTextBox_Content()
    {
        var avtb = new Av.TextBox.Controls.AvTextBox();
        var item = new Av.FormItem.Controls.FormItem { Content = avtb };

        item.ErrorMessage = "必填";

        Assert.True(avtb.HasError);
        Assert.Contains("error", item.Classes);

        item.ErrorMessage = string.Empty;
        Assert.False(avtb.HasError);
        Assert.DoesNotContain("error", item.Classes);
    }

    [AvaloniaFact]
    public void Error_Message_Sets_HasError_On_AvNumberInput_Content()
    {
        var input = new Av.NumberInput.Controls.AvNumberInput();
        var item = new Av.FormItem.Controls.FormItem { Content = input };

        item.ErrorMessage = "超出范围";

        Assert.True(input.HasError);

        item.ErrorMessage = string.Empty;
        Assert.False(input.HasError);
    }

    [AvaloniaFact]
    public void Error_Does_Not_Throw_For_Controls_Without_HasError()
    {
        var combo = new Avalonia.Controls.ComboBox();
        var item = new Av.FormItem.Controls.FormItem { Content = combo };

        item.ErrorMessage = "报错";
        Assert.Contains("error", item.Classes);

        item.ErrorMessage = string.Empty;
        Assert.DoesNotContain("error", item.Classes);
    }
}
