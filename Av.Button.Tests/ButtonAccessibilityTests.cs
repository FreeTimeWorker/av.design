using System;
using System.Windows.Input;
using Avalonia.Automation;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Av.Button.Controls;
using Xunit;

namespace Av.Button.Tests;

/// <summary>
/// AvButton 无障碍名称与键盘激活测试（M12）。
/// </summary>
[Collection("Avalonia")]
public class ButtonAccessibilityTests
{
    private sealed class CountingCommand : ICommand
    {
        public int ExecuteCount { get; private set; }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => ExecuteCount++;
        public event EventHandler? CanExecuteChanged { add { } remove { } }
    }

    private static KeyEventArgs Press(AvButton button, Key key)
    {
        var args = new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = key,
            Source = button,
        };
        button.RaiseEvent(args);
        Dispatcher.UIThread.RunJobs();
        return args;
    }

    [AvaloniaFact]
    public void Automation_Name_Defaults_To_Content_And_Syncs()
    {
        var button = new AvButton { Content = "提交" };
        Assert.Equal("提交", AutomationProperties.GetName(button));

        button.Content = "保存";
        Assert.Equal("保存", AutomationProperties.GetName(button));
    }

    [AvaloniaFact]
    public void Explicit_Automation_Name_Is_Not_Overwritten()
    {
        var button = new AvButton { Content = "提交" };
        AutomationProperties.SetName(button, "自定义名称");

        button.Content = "保存";
        Assert.Equal("自定义名称", AutomationProperties.GetName(button));
    }

    [AvaloniaFact]
    public void Button_Is_Focusable_And_Tab_Stop()
    {
        var button = new AvButton { Content = "提交" };
        Assert.True(button.Focusable);
        Assert.True(button.IsTabStop);
    }

    [AvaloniaFact]
    public void Enter_And_Space_Raise_Click_And_Command()
    {
        var command = new CountingCommand();
        var button = new AvButton { Content = "提交", Command = command };
        int clicks = 0;
        button.Click += (_, _) => clicks++;

        var enterArgs = Press(button, Key.Enter);
        Assert.True(enterArgs.Handled);
        Assert.Equal(1, clicks);
        Assert.Equal(1, command.ExecuteCount);

        var spaceArgs = Press(button, Key.Space);
        Assert.True(spaceArgs.Handled);
        Assert.Equal(2, clicks);
        Assert.Equal(2, command.ExecuteCount);
    }

    [AvaloniaFact]
    public void Loading_Button_Does_Not_Handle_Keyboard_Activation()
    {
        var command = new CountingCommand();
        var button = new AvButton { Content = "提交", IsLoading = true, Command = command };

        var args = Press(button, Key.Enter);
        Assert.True(args.Handled);
        Assert.Equal(0, command.ExecuteCount);
    }
}
