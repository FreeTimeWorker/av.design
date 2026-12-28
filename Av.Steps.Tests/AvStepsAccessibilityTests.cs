using Avalonia.Automation;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Av.Steps.Controls;
using Av.Steps.Models;
using Xunit;

namespace Av.Steps.Tests;

/// <summary>
/// AvSteps 根名称、步骤名称/状态语义及键盘 Enter 切换测试（M15）。
/// </summary>
[Collection("Avalonia")]
public class AvStepsAccessibilityTests
{
    [AvaloniaFact]
    public void Steps_And_Items_Expose_Name_And_Status_Semantics()
    {
        var steps = new AvSteps
        {
            Steps = new List<StepItem>
            {
                new() { Title = "A" },
                new() { Title = "B", IsDisabled = true },
                new() { Title = "C" },
            },
        };
        var (_, items) = TestSupport.Mount(steps);

        Assert.Equal("步骤条", AutomationProperties.GetName(steps));
        Assert.Equal("A", AutomationProperties.GetName(items[0]));
        Assert.Equal("当前步骤", AutomationProperties.GetHelpText(items[0]));
        Assert.Equal("进行中", AutomationProperties.GetItemStatus(items[0]));
        Assert.Equal("B", AutomationProperties.GetName(items[1]));
        Assert.Equal("等待中，已禁用", AutomationProperties.GetItemStatus(items[1]));
        Assert.Equal("等待中", AutomationProperties.GetItemStatus(items[2]));
    }

    [AvaloniaFact]
    public void Enter_On_Clickable_Step_Updates_Current_And_State()
    {
        var steps = new AvSteps
        {
            Steps = new List<StepItem>
            {
                new() { Title = "A" },
                new() { Title = "B" },
            },
            IsClickable = true,
        };
        var (_, items) = TestSupport.Mount(steps);
        Assert.Equal("进行中", AutomationProperties.GetItemStatus(items[0]));

        TestSupport.PressKey(items[1], Key.Enter);

        Assert.Equal(1, steps.Current);
        Assert.Equal("已完成", AutomationProperties.GetItemStatus(items[0]));
        Assert.Equal("进行中", AutomationProperties.GetItemStatus(items[1]));
    }
}
