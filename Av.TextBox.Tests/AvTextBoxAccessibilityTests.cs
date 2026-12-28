using Avalonia.Automation;
using Avalonia.Headless.XUnit;
using Av.TextBox.Controls;
using Xunit;

namespace Av.TextBox.Tests;

/// <summary>
/// AvTextBox 无障碍名称与键盘可聚焦性测试（M12）。
/// </summary>
[Collection("Avalonia")]
public class AvTextBoxAccessibilityTests
{
    [AvaloniaFact]
    public void Automation_Name_Defaults_To_Placeholder_And_Syncs()
    {
        var box = new AvTextBox { Placeholder = "用户名" };
        Assert.Equal("用户名", AutomationProperties.GetName(box));

        box.Placeholder = "邮箱";
        Assert.Equal("邮箱", AutomationProperties.GetName(box));
    }

    [AvaloniaFact]
    public void Automation_Name_Falls_Back_To_Base_PlaceholderText()
    {
        var box = new AvTextBox { PlaceholderText = "请输入搜索关键字" };
        Assert.Equal("请输入搜索关键字", AutomationProperties.GetName(box));
    }

    [AvaloniaFact]
    public void Explicit_Automation_Name_Is_Not_Overwritten()
    {
        var box = new AvTextBox { Placeholder = "用户名" };
        AutomationProperties.SetName(box, "登录用户名");

        box.Placeholder = "邮箱";
        Assert.Equal("登录用户名", AutomationProperties.GetName(box));
    }

    [AvaloniaFact]
    public void TextBox_Is_Focusable_And_Tab_Stop()
    {
        var box = new AvTextBox();
        Assert.True(box.Focusable);
        Assert.True(box.IsTabStop);
    }
}
