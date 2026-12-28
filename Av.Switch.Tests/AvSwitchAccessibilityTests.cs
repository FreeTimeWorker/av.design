using Avalonia.Automation;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Av.Switch.Controls;
using Xunit;

namespace Av.Switch.Tests;

/// <summary>
/// AvSwitch 无障碍名称/状态与键盘切换测试（M12）。
/// </summary>
[Collection("Avalonia")]
public class AvSwitchAccessibilityTests
{
    private static void PressSpace(AvSwitch toggle)
    {
        toggle.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = Key.Space,
            Source = toggle,
        });
        toggle.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyUpEvent,
            Key = Key.Space,
            Source = toggle,
        });
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Automation_Name_Defaults_To_Label_Or_Content_And_Syncs()
    {
        var withLabel = new AvSwitch { Label = "启用通知" };
        Assert.Equal("启用通知", AutomationProperties.GetName(withLabel));

        withLabel.Label = "静音模式";
        Assert.Equal("静音模式", AutomationProperties.GetName(withLabel));

        var withContent = new AvSwitch { Content = "自动保存" };
        Assert.Equal("自动保存", AutomationProperties.GetName(withContent));
    }

    [AvaloniaFact]
    public void Explicit_Automation_Name_Is_Not_Overwritten()
    {
        var toggle = new AvSwitch { Label = "启用通知" };
        AutomationProperties.SetName(toggle, "通知开关");

        toggle.Label = "静音模式";
        Assert.Equal("通知开关", AutomationProperties.GetName(toggle));
    }

    [AvaloniaFact]
    public void ItemStatus_Reflects_IsChecked()
    {
        var toggle = new AvSwitch();
        Assert.Equal("关", AutomationProperties.GetItemStatus(toggle));

        toggle.IsChecked = true;
        Assert.Equal("开", AutomationProperties.GetItemStatus(toggle));
    }

    [AvaloniaFact]
    public void Space_Toggles_IsChecked()
    {
        var toggle = new AvSwitch();
        var window = new Avalonia.Controls.Window { Content = toggle };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        toggle.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.False(toggle.IsChecked);

        PressSpace(toggle);
        Assert.True(toggle.IsChecked);

        PressSpace(toggle);
        Assert.False(toggle.IsChecked);
        window.Close();
    }
}
