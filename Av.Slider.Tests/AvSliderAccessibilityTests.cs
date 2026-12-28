using Avalonia.Automation;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Av.Slider.Controls;
using Xunit;

namespace Av.Slider.Tests;

/// <summary>
/// AvSlider / AvRangeSlider 无障碍名称/状态、焦点与方向键调值测试（M12）。
/// </summary>
[Collection("Avalonia")]
public class AvSliderAccessibilityTests
{
    [AvaloniaFact]
    public void Automation_Name_Defaults_To_Header_And_Syncs()
    {
        var slider = new AvSlider { Header = "音量", Value = 50 };
        Assert.Equal("音量", AutomationProperties.GetName(slider));

        slider.Header = "亮度";
        Assert.Equal("亮度", AutomationProperties.GetName(slider));
    }

    [AvaloniaFact]
    public void Automation_Name_Falls_Back_To_Value_Description()
    {
        var slider = new AvSlider { Value = 30 };
        Assert.Equal("滑块 30", AutomationProperties.GetName(slider));

        slider.Value = 40;
        Assert.Equal("滑块 40", AutomationProperties.GetName(slider));
    }

    [AvaloniaFact]
    public void Explicit_Automation_Name_Is_Not_Overwritten()
    {
        var slider = new AvSlider { Header = "音量", Value = 50 };
        AutomationProperties.SetName(slider, "主音量");

        slider.Header = "亮度";
        slider.Value = 60;
        Assert.Equal("主音量", AutomationProperties.GetName(slider));
    }

    [AvaloniaFact]
    public void ItemStatus_Tracks_Value()
    {
        var slider = new AvSlider { Value = 20 };
        Assert.Equal("当前值 20", AutomationProperties.GetItemStatus(slider));

        slider.Value = 80;
        Assert.Equal("当前值 80", AutomationProperties.GetItemStatus(slider));
    }

    [AvaloniaFact]
    public void Slider_Is_Focusable_And_Arrow_Keys_Change_Value()
    {
        var slider = new AvSlider { Min = 0, Max = 100, Step = 5, Value = 50 };
        Assert.True(slider.Focusable);
        Assert.True(slider.IsTabStop);

        var right = new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = Key.Right,
            Source = slider,
        };
        slider.RaiseEvent(right);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(55, slider.Value);
        Assert.True(right.Handled);

        slider.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = Key.Left,
            Source = slider,
        });
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(50, slider.Value);
    }

    [AvaloniaFact]
    public void RangeSlider_Automation_Name_Status_And_Arrow_Keys()
    {
        var slider = new AvRangeSlider { Min = 0, Max = 100, Step = 5, LowerValue = 20, UpperValue = 60 };
        Assert.Equal("范围滑块 20-60", AutomationProperties.GetName(slider));
        Assert.Equal("当前范围 20 - 60", AutomationProperties.GetItemStatus(slider));
        Assert.True(slider.Focusable);
        Assert.True(slider.IsTabStop);

        slider.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = Key.Right,
            Source = slider,
        });
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(65, slider.UpperValue);
        Assert.Equal("范围滑块 20-65", AutomationProperties.GetName(slider));
        Assert.Equal("当前范围 20 - 65", AutomationProperties.GetItemStatus(slider));
    }
}
