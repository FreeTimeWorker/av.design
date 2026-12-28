using Avalonia.Automation;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Av.CheckBox.Controls;
using Xunit;

namespace Av.CheckBox.Tests;

/// <summary>
/// AvCheckBox 无障碍名称/状态与键盘切换测试（M12）。
/// </summary>
[Collection("Avalonia")]
public class AvCheckBoxAccessibilityTests
{
    private static void PressSpace(AvCheckBox checkBox)
    {
        checkBox.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = Key.Space,
            Source = checkBox,
        });
        checkBox.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyUpEvent,
            Key = Key.Space,
            Source = checkBox,
        });
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Automation_Name_Defaults_To_Label_Or_Content_And_Syncs()
    {
        var withLabel = new AvCheckBox { Label = "同意协议" };
        Assert.Equal("同意协议", AutomationProperties.GetName(withLabel));

        withLabel.Label = "我已阅读";
        Assert.Equal("我已阅读", AutomationProperties.GetName(withLabel));

        var withContent = new AvCheckBox { Content = "记住我" };
        Assert.Equal("记住我", AutomationProperties.GetName(withContent));
    }

    [AvaloniaFact]
    public void Explicit_Automation_Name_Is_Not_Overwritten()
    {
        var checkBox = new AvCheckBox { Label = "同意协议" };
        AutomationProperties.SetName(checkBox, "服务条款");

        checkBox.Label = "我已阅读";
        Assert.Equal("服务条款", AutomationProperties.GetName(checkBox));
    }

    [AvaloniaFact]
    public void ItemStatus_Reflects_CheckState()
    {
        var checkBox = new AvCheckBox { IsThreeState = true };
        Assert.Equal("未选中", AutomationProperties.GetItemStatus(checkBox));

        checkBox.IsChecked = true;
        Assert.Equal("已选中", AutomationProperties.GetItemStatus(checkBox));

        checkBox.IsChecked = null;
        Assert.Equal("部分选中", AutomationProperties.GetItemStatus(checkBox));
    }

    [AvaloniaFact]
    public void Space_Toggles_IsChecked()
    {
        var checkBox = new AvCheckBox();
        var window = new Avalonia.Controls.Window { Content = checkBox };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        checkBox.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.False(checkBox.IsChecked);

        PressSpace(checkBox);
        Assert.True(checkBox.IsChecked);

        PressSpace(checkBox);
        Assert.False(checkBox.IsChecked);
        window.Close();
    }
}
