using Avalonia.Headless.XUnit;
using Av.Steps.Controls;
using Av.Steps.Enums;
using Av.Steps.Events;
using Av.Steps.Models;
using Xunit;

namespace Av.Steps.Tests;

/// <summary>ItemsSource 映射测试数据。</summary>
public sealed class OrderStep
{
    public string? Name { get; set; }
    public string? Detail { get; set; }
}

/// <summary>
/// AvSteps ItemsSource 映射与 Steps 集合管理测试（Av.Steps.md §4 / §2.1）。
/// </summary>
[Collection("Avalonia")]
public class AvStepsDataSourceTests
{
    [AvaloniaFact]
    public void ItemsSource_Maps_Title_And_Description_Via_Paths()
    {
        var o1 = new OrderStep { Name = "下单", Detail = "生成订单" };
        var o2 = new OrderStep { Name = "支付", Detail = "完成支付" };
        var steps = new AvSteps
        {
            ItemsSource = new[] { o1, o2 },
            TitlePath = "Name",
            DescriptionPath = "Detail",
        };

        var es = steps.EffectiveSteps;
        Assert.Equal(2, es.Count);
        Assert.Equal("下单", es[0].Title);
        Assert.Equal("生成订单", es[0].Description);
        Assert.Same(o1, es[0].Data); // 原始业务对象注入 Data
        Assert.Null(es[0].Status);
        Assert.Equal(StepsStatus.Process, es[0].EffectiveStatus);
        Assert.Equal(StepsStatus.Wait, es[1].EffectiveStatus);
    }

    [AvaloniaFact]
    public void ItemsSource_Missing_Property_Produces_Empty_String()
    {
        var o = new OrderStep { Name = "X" };
        var steps = new AvSteps { ItemsSource = new object[] { o }, TitlePath = "Nope" };

        Assert.Equal("", steps.EffectiveSteps[0].Title); // 静默回退空字符串
    }

    [AvaloniaFact]
    public void ItemsSource_Takes_Priority_Over_Steps()
    {
        var o = new OrderStep { Name = "业务" };
        var steps = new AvSteps
        {
            Steps = new List<StepItem> { new() { Title = "声明式" } },
            ItemsSource = new object[] { o },
            TitlePath = "Name",
        };

        Assert.Single(steps.EffectiveSteps);
        Assert.Equal("业务", steps.EffectiveSteps[0].Title);
    }

    [AvaloniaFact]
    public void ItemsSource_Null_Falls_Back_To_Steps()
    {
        var s1 = new StepItem { Title = "A" };
        var steps = new AvSteps { Steps = new List<StepItem> { s1 }, ItemsSource = null };

        Assert.Single(steps.EffectiveSteps);
        Assert.Same(s1, steps.EffectiveSteps[0]);
    }

    [AvaloniaFact]
    public void ItemsSource_Null_Items_Are_Skipped()
    {
        var steps = new AvSteps { ItemsSource = new object?[] { null, "x" } };
        Assert.Single(steps.EffectiveSteps);
        Assert.Null(steps.EffectiveSteps[0].Title);
    }

    [AvaloniaFact]
    public void Steps_Assignment_Recomputes_EffectiveSteps()
    {
        var steps = new AvSteps();
        Assert.Empty(steps.EffectiveSteps);

        steps.Steps = new List<StepItem>
        {
            new() { Title = "A" },
            new() { Title = "B" },
        };

        Assert.Equal(2, steps.EffectiveSteps.Count);
        Assert.Equal(0, steps.EffectiveCurrent);
        Assert.Equal(StepsStatus.Process, steps.EffectiveSteps[0].EffectiveStatus);
    }

    [AvaloniaFact]
    public void Steps_Null_Is_Treated_As_Empty()
    {
        var steps = new AvSteps { Steps = new List<StepItem> { new() } };

        steps.Steps = null;

        Assert.NotNull(steps.Steps); // setter 以空列表替换
        Assert.Empty(steps.Steps);
        Assert.Empty(steps.EffectiveSteps);
        Assert.Equal(-1, steps.EffectiveCurrent);
    }

    [AvaloniaFact]
    public void Each_Instance_Gets_Its_Own_Default_Steps_List()
    {
        var a = new AvSteps();
        var b = new AvSteps();

        a.Steps.Add(new StepItem { Title = "A" });

        Assert.Single(a.Steps);
        Assert.Empty(b.Steps); // 构造时替换共享占位实例，互不串扰
    }

    [AvaloniaFact]
    public void Steps_Collection_Mutation_Triggers_Recompute()
    {
        // 文档 §6.4 契约：Steps 结构变化（Add/Remove）必须触发 EffectiveSteps 重算
        // （XAML 集合语法同样依赖 getter 返回列表追加，若只监听属性赋值则声明式用法不生效）
        // ⚠️ 已知组件缺陷（Av.Steps/Controls/AvSteps.cs static ctor）：StepsProperty.Changed
        //    只监听属性赋值，未订阅 IList 集合变更 → 本用例预期失败，勿修组件。
        var steps = new AvSteps();
        steps.Steps.Add(new StepItem { Title = "A" });

        Assert.Single(steps.EffectiveSteps);
    }
}

/// <summary>
/// AvSteps 事件与事件参数测试（Av.Steps.md §5）。
/// </summary>
[Collection("Avalonia")]
public class AvStepsEventTests
{
    [AvaloniaFact]
    public void CurrentChanged_Raised_With_Old_And_New_Value()
    {
        var steps = new AvSteps
        {
            Steps = new List<StepItem> { new(), new(), new() },
        };
        CurrentChangedEventArgs? args = null;
        steps.CurrentChanged += (_, e) => args = e;

        steps.Current = 2;

        Assert.NotNull(args);
        Assert.Equal(0, args!.OldValue);
        Assert.Equal(2, args.NewValue);
    }

    [AvaloniaFact]
    public void CurrentChanged_Not_Raised_When_Value_Unchanged()
    {
        var steps = new AvSteps { Steps = new List<StepItem> { new() } };
        var count = 0;
        steps.CurrentChanged += (_, _) => count++;

        steps.Current = 0; // 同值

        Assert.Equal(0, count);
    }

    [AvaloniaFact]
    public void CurrentChanged_Reports_Clamped_NewValue()
    {
        var steps = new AvSteps { Steps = new List<StepItem> { new(), new(), new() } };
        CurrentChangedEventArgs? args = null;
        steps.CurrentChanged += (_, e) => args = e;

        steps.Current = 99;

        Assert.Equal(2, args!.NewValue); // 钳制后 NewValue
    }

    [AvaloniaFact]
    public void CurrentChanged_Args_Carry_Old_And_New()
    {
        var e = new CurrentChangedEventArgs(AvSteps.CurrentChangedEvent, new object(), 1, 3);
        Assert.Equal(1, e.OldValue);
        Assert.Equal(3, e.NewValue);
    }

    [AvaloniaFact]
    public void StepClickedEventArgs_Carries_Index_Item_Data()
    {
        var step = new StepItem { Title = "X", Data = "raw" };
        var e = new StepClickedEventArgs(
            AvStepItem.ItemClickedEvent, new object(), 1, step, step.Data);
        Assert.Equal(1, e.Index);
        Assert.Same(step, e.Item);
        Assert.Equal("raw", e.Data);
    }
}
