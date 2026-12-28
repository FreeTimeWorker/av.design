using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Av.NumberInput.Controls;
using Av.TextBox.Controls;
using Xunit;

namespace Av.NumberInput.Tests;

/// <summary>
/// AvNumberInput 无障碍名称与键盘调值测试（M12）。
/// </summary>
[Collection("Avalonia")]
public class AvNumberInputAccessibilityTests
{
    [AvaloniaFact]
    public void Automation_Name_Defaults_To_Placeholder_And_Syncs()
    {
        var input = new AvNumberInput { Placeholder = "数量" };
        Assert.Equal("数量", AutomationProperties.GetName(input));

        input.Placeholder = "单价";
        Assert.Equal("单价", AutomationProperties.GetName(input));
    }

    [AvaloniaFact]
    public void Explicit_Automation_Name_Is_Not_Overwritten()
    {
        var input = new AvNumberInput { Placeholder = "数量" };
        AutomationProperties.SetName(input, "商品数量");

        input.Placeholder = "单价";
        Assert.Equal("商品数量", AutomationProperties.GetName(input));
    }

    [AvaloniaFact]
    public void Up_And_Down_Keys_Adjust_Value_By_Step()
    {
        var inner = new AvTextBox();
        var input = new AvNumberInput
        {
            Value = 10,
            Step = 2,
            Template = new FuncControlTemplate<AvNumberInput>((_, scope) =>
            {
                scope.Register("PART_TextBox", inner);
                return inner;
            }),
        };
        var window = new Window { Content = input };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        inner.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = Key.Up,
            Source = inner,
        });
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(12, input.Value);

        inner.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = Key.Down,
            Source = inner,
        });
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(10, input.Value);

        window.Close();
    }
}
