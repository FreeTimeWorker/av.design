using Avalonia.Automation;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Av.RadioButton.Controls;
using Xunit;

namespace Av.RadioButton.Tests;

/// <summary>
/// AvRadioButton 无障碍名称/状态与键盘选择测试（M12）。
/// </summary>
[Collection("Avalonia")]
public class AvRadioButtonAccessibilityTests
{
    private static void PressSpace(AvRadioButton radioButton)
    {
        radioButton.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = Key.Space,
            Source = radioButton,
        });
        radioButton.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyUpEvent,
            Key = Key.Space,
            Source = radioButton,
        });
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Automation_Name_Defaults_To_Label_Or_Content_And_Syncs()
    {
        var withLabel = new AvRadioButton { Label = "男" };
        Assert.Equal("男", AutomationProperties.GetName(withLabel));

        withLabel.Label = "女";
        Assert.Equal("女", AutomationProperties.GetName(withLabel));

        var withContent = new AvRadioButton { Content = "其他" };
        Assert.Equal("其他", AutomationProperties.GetName(withContent));
    }

    [AvaloniaFact]
    public void Explicit_Automation_Name_Is_Not_Overwritten()
    {
        var radioButton = new AvRadioButton { Label = "男" };
        AutomationProperties.SetName(radioButton, "性别-男");

        radioButton.Label = "女";
        Assert.Equal("性别-男", AutomationProperties.GetName(radioButton));
    }

    [AvaloniaFact]
    public void ItemStatus_Reflects_IsChecked()
    {
        var radioButton = new AvRadioButton();
        Assert.Equal("未选中", AutomationProperties.GetItemStatus(radioButton));

        radioButton.IsChecked = true;
        Assert.Equal("已选中", AutomationProperties.GetItemStatus(radioButton));
    }

    [AvaloniaFact]
    public void Space_Selects_RadioButton()
    {
        var radioButton = new AvRadioButton();
        var window = new Avalonia.Controls.Window { Content = radioButton };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        radioButton.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.False(radioButton.IsChecked);

        PressSpace(radioButton);
        Assert.True(radioButton.IsChecked);
        window.Close();
    }
}
