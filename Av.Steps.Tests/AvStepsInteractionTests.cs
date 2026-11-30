using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Steps.Controls;
using Av.Steps.Enums;
using Av.Steps.Events;
using Av.Steps.Models;
using Xunit;

namespace Av.Steps.Tests;

/// <summary>记录执行次数与参数的命令（Steps 测试）。</summary>
public sealed class RecordingCommand : System.Windows.Input.ICommand
{
    public int ExecuteCount { get; private set; }
    public object? LastParameter { get; private set; }

    public bool CanExecute(object? parameter) => true;

    public void Execute(object? parameter)
    {
        ExecuteCount++;
        LastParameter = parameter;
    }

    public event EventHandler? CanExecuteChanged;
}

/// <summary>
/// AvSteps 条目生成与点击流集成测试（Av.Steps.md §5 / §8.3 / §11）：
/// 模板生成条目 → StepClicked → Current 更新 → StepCommand.Execute 顺序。
/// </summary>
[Collection("Avalonia")]
public class AvStepsInteractionTests
{
    private static (Window Window, AvSteps Steps, List<AvStepItem> Items) Mount(AvSteps steps)
    {
        var window = new Window { Width = 480, Height = 160, Content = steps };
        TestSupport.AttachStepsTheme(window);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var items = window.GetVisualDescendants().OfType<AvStepItem>().ToList();
        return (window, steps, items);
    }

    [AvaloniaFact]
    public void Template_Generates_One_Control_Per_Step_With_Derived_State()
    {
        var steps = new AvSteps
        {
            Steps = new List<StepItem>
            {
                new() { Title = "A" },
                new() { Title = "B" },
                new() { Title = "C" },
            },
        };
        var (_, items) = TestSupport.Mount(steps);

        Assert.Equal(3, items.Count);
        Assert.Equal("A", items[0].Title);
        Assert.Equal(StepsStatus.Process, items[0].Status);
        Assert.Equal(StepsStatus.Wait, items[1].Status);
        Assert.Equal(StepsStatus.Wait, items[2].Status);
        Assert.True(items[2].IsLast);
        Assert.Equal(2, items[2].Index);
    }

    [AvaloniaFact]
    public void StepClicked_Flow_Updates_Current_Then_Executes_Command()
    {
        var s1 = new StepItem { Title = "A" };
        var s2 = new StepItem { Title = "B" };
        var s3 = new StepItem { Title = "C" };
        var cmd = new RecordingCommand();
        var steps = new AvSteps
        {
            Steps = new List<StepItem> { s1, s2, s3 },
            IsClickable = true,
            StepCommand = cmd,
        };
        var (_, st, items) = Mount(steps);

        var order = new List<string>();
        StepClickedEventArgs? clicked = null;
        st.StepClicked += (_, e) => { order.Add("stepclicked"); clicked = e; };
        st.CurrentChanged += (_, e) => order.Add("currentchanged:" + e.NewValue);

        TestSupport.PressKey(items[2], Key.Enter);

        // §5 顺序：StepClicked → Current 更新（CurrentChanged）→ StepCommand.Execute
        Assert.Equal(new[] { "stepclicked", "currentchanged:2" }, order);
        Assert.Equal(2, st.Current);
        Assert.Equal(2, clicked!.Index);
        Assert.Same(s3, clicked.Item);
        Assert.Null(clicked.Data); // 声明式用法 Data 恒为 null
        Assert.Equal(1, cmd.ExecuteCount);
        Assert.Same(s3, cmd.LastParameter); // 命令参数 = 被点击步 StepItem
    }

    [AvaloniaFact]
    public void Disabled_Step_Is_Not_Clickable()
    {
        var s1 = new StepItem { Title = "A" };
        var s2 = new StepItem { Title = "B", IsDisabled = true };
        var cmd = new RecordingCommand();
        var steps = new AvSteps
        {
            Steps = new List<StepItem> { s1, s2 },
            IsClickable = true,
            StepCommand = cmd,
        };
        var (_, st, items) = Mount(steps);

        var clicked = 0;
        st.StepClicked += (_, _) => clicked++;

        TestSupport.PressKey(items[1], Key.Enter);

        Assert.Equal(0, clicked);
        Assert.Equal(0, st.Current);
        Assert.Equal(0, cmd.ExecuteCount);
        Assert.False(items[1].Focusable);
    }

    [AvaloniaFact]
    public void Steps_Not_Clickable_Do_Not_Raise_Events()
    {
        var steps = new AvSteps
        {
            Steps = new List<StepItem> { new() { Title = "A" }, new() { Title = "B" } },
            IsClickable = false,
        };
        var (_, st, items) = Mount(steps);

        var clicked = 0;
        st.StepClicked += (_, _) => clicked++;

        TestSupport.PressKey(items[0], Key.Enter);

        Assert.Equal(0, clicked);
        Assert.False(items[0].Focusable);
    }

    [AvaloniaFact]
    public void Pointer_Left_Press_Also_Triggers_Click_Flow()
    {
        var s1 = new StepItem { Title = "A" };
        var s2 = new StepItem { Title = "B" };
        var steps = new AvSteps
        {
            Steps = new List<StepItem> { s1, s2 },
            IsClickable = true,
        };
        var (window, st, items) = Mount(steps);

        var clicked = 0;
        st.StepClicked += (_, _) => clicked++;

        var args = new PointerPressedEventArgs(
            source: items[0],
            pointer: new Pointer(1, PointerType.Mouse, isPrimary: true),
            rootVisual: window,
            rootVisualPosition: new Point(5, 5),
            timestamp: 0,
            properties: new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed),
            modifiers: KeyModifiers.None,
            clickCount: 1);
        items[0].RaiseEvent(args);

        Assert.Equal(1, clicked);
        Assert.Equal(0, st.Current); // 点击第 0 步 → Current 仍为 0
    }

    [AvaloniaFact]
    public void Current_Change_Refreshes_Item_Statuses()
    {
        var s1 = new StepItem { Title = "A" };
        var s2 = new StepItem { Title = "B" };
        var s3 = new StepItem { Title = "C" };
        var steps = new AvSteps { Steps = new List<StepItem> { s1, s2, s3 } };
        var (_, _, items) = Mount(steps);

        steps.Current = 1;

        Assert.Equal(StepsStatus.Finish, items[0].Status);
        Assert.Equal(StepsStatus.Process, items[1].Status);
        Assert.Equal(StepsStatus.Wait, items[2].Status);
    }

    [AvaloniaFact]
    public void Injected_Properties_Propagate_To_Item_Controls()
    {
        var steps = new AvSteps
        {
            Steps = new List<StepItem> { new() { Title = "A" }, new() { Title = "B" } },
        };
        var (_, items) = TestSupport.Mount(steps);

        steps.Size = StepsSize.LG;
        steps.LabelPlacement = StepsLabelPlacement.Vertical;
        steps.Direction = StepsDirection.Vertical;

        Assert.Equal(StepsSize.LG, items[0].Size);
        Assert.Equal(StepsLabelPlacement.Vertical, items[0].LabelPlacement);
        Assert.Equal(StepsDirection.Vertical, items[0].Direction);
        Assert.Equal(StepsSize.LG, items[1].Size);
    }
}
