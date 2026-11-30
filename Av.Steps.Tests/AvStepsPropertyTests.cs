using Avalonia.Headless.XUnit;
using Av.Steps.Controls;
using Av.Steps.Enums;
using Av.Steps.Models;
using Xunit;

namespace Av.Steps.Tests;

/// <summary>
/// AvSteps 属性默认值契约测试（Av.Steps.md §2.1 / §2.2）。
/// </summary>
[Collection("Avalonia")]
public class AvStepsDefaultsTests
{
    [AvaloniaFact]
    public void Defaults_Are_As_Documented()
    {
        var steps = new AvSteps();
        Assert.Null(steps.ItemsSource);
        Assert.NotNull(steps.Steps);
        Assert.Empty(steps.Steps);
        Assert.Equal(0, steps.Current);
        Assert.Equal(StepsDirection.Horizontal, steps.Direction);
        Assert.Equal(StepsStatus.Process, steps.Status);
        Assert.Equal(StepsVariant.Default, steps.Variant);
        Assert.Equal(StepsSize.MD, steps.Size);
        Assert.Equal(StepsLabelPlacement.Horizontal, steps.LabelPlacement);
        Assert.False(steps.IsClickable);
        Assert.Null(steps.StepCommand);
        Assert.Null(steps.TitlePath);
        Assert.Null(steps.DescriptionPath);
    }

    [AvaloniaFact]
    public void Direct_ReadOnly_Defaults_Are_As_Documented()
    {
        var steps = new AvSteps();
        Assert.Empty(steps.EffectiveSteps);
        Assert.Equal(-1, steps.EffectiveCurrent); // 无步骤 → -1
    }

    [AvaloniaFact]
    public void PseudoClasses_Track_Direction_Variant_Size_LabelPlacement()
    {
        var steps = new AvSteps();
        Assert.Contains(":direction-horizontal", steps.Classes);
        Assert.Contains(":variant-default", steps.Classes);
        Assert.Contains(":size-md", steps.Classes);
        Assert.Contains(":label-horizontal", steps.Classes);

        steps.Direction = StepsDirection.Vertical;
        Assert.Contains(":direction-vertical", steps.Classes);
        Assert.DoesNotContain(":direction-horizontal", steps.Classes);

        steps.Variant = StepsVariant.Dot;
        Assert.Contains(":variant-dot", steps.Classes);
        Assert.DoesNotContain(":variant-default", steps.Classes);

        steps.Variant = StepsVariant.Navigation;
        Assert.Contains(":variant-navigation", steps.Classes);

        steps.Size = StepsSize.LG;
        Assert.Contains(":size-lg", steps.Classes);
        Assert.DoesNotContain(":size-md", steps.Classes);

        steps.LabelPlacement = StepsLabelPlacement.Vertical;
        Assert.Contains(":label-vertical", steps.Classes);
        Assert.DoesNotContain(":label-horizontal", steps.Classes);
    }
}

/// <summary>
/// AvSteps 状态推导规则测试（Av.Steps.md §6：①单步覆盖 → ②位置推导 → ③全局 Status）。
/// </summary>
[Collection("Avalonia")]
public class AvStepsDerivationTests
{
    private static AvSteps Create(params StepItem[] items)
        => new() { Steps = new List<StepItem>(items) };

    [AvaloniaFact]
    public void Default_Current_Marks_First_Step_Process()
    {
        var s1 = new StepItem();
        var s2 = new StepItem();
        var s3 = new StepItem();
        var steps = Create(s1, s2, s3);

        Assert.Equal(0, steps.EffectiveCurrent);
        Assert.Equal(StepsStatus.Process, s1.EffectiveStatus);
        Assert.Equal(StepsStatus.Wait, s2.EffectiveStatus);
        Assert.Equal(StepsStatus.Wait, s3.EffectiveStatus);
    }

    [AvaloniaFact]
    public void Steps_Before_Current_Become_Finish()
    {
        var s1 = new StepItem();
        var s2 = new StepItem();
        var s3 = new StepItem();
        var steps = Create(s1, s2, s3);

        steps.Current = 1;
        Assert.Equal(StepsStatus.Finish, s1.EffectiveStatus);
        Assert.Equal(StepsStatus.Process, s2.EffectiveStatus);
        Assert.Equal(StepsStatus.Wait, s3.EffectiveStatus);

        steps.Current = 2;
        Assert.Equal(StepsStatus.Finish, s1.EffectiveStatus);
        Assert.Equal(StepsStatus.Finish, s2.EffectiveStatus);
        Assert.Equal(StepsStatus.Process, s3.EffectiveStatus);
    }

    [AvaloniaFact]
    public void Current_Is_Clamped_Into_Range()
    {
        var s1 = new StepItem();
        var s2 = new StepItem();
        var s3 = new StepItem();
        var steps = Create(s1, s2, s3);

        steps.Current = 99;
        Assert.Equal(2, steps.EffectiveCurrent);
        Assert.Equal(StepsStatus.Process, s3.EffectiveStatus);

        steps.Current = -5;
        Assert.Equal(0, steps.EffectiveCurrent);
        Assert.Equal(StepsStatus.Process, s1.EffectiveStatus);
    }

    [AvaloniaFact]
    public void Global_Status_Applies_Only_To_Current_Step()
    {
        var s1 = new StepItem();
        var s2 = new StepItem();
        var s3 = new StepItem();
        var steps = Create(s1, s2, s3);
        steps.Current = 1;

        steps.Status = StepsStatus.Error;
        Assert.Equal(StepsStatus.Finish, s1.EffectiveStatus);
        Assert.Equal(StepsStatus.Error, s2.EffectiveStatus);
        Assert.Equal(StepsStatus.Wait, s3.EffectiveStatus);

        steps.Status = StepsStatus.Finish;
        Assert.Equal(StepsStatus.Finish, s2.EffectiveStatus);

        steps.Status = StepsStatus.Wait;
        Assert.Equal(StepsStatus.Wait, s2.EffectiveStatus);
        Assert.Equal(StepsStatus.Finish, s1.EffectiveStatus);
    }

    [AvaloniaFact]
    public void Step_Status_Override_Beats_Position_Derivation()
    {
        var s1 = new StepItem();
        var s2 = new StepItem { Status = StepsStatus.Error };
        var s3 = new StepItem();
        var steps = Create(s1, s2, s3); // Current=0

        Assert.Equal(StepsStatus.Process, s1.EffectiveStatus);
        Assert.Equal(StepsStatus.Error, s2.EffectiveStatus);  // 未来步覆盖生效
        Assert.Equal(StepsStatus.Wait, s3.EffectiveStatus);

        steps.Current = 2;
        Assert.Equal(StepsStatus.Finish, s1.EffectiveStatus);
        Assert.Equal(StepsStatus.Error, s2.EffectiveStatus);  // 覆盖不受位置影响
        Assert.Equal(StepsStatus.Process, s3.EffectiveStatus);
    }

    [AvaloniaFact]
    public void Past_Step_Override_Can_Force_Wait()
    {
        var s1 = new StepItem { Status = StepsStatus.Wait };
        var s2 = new StepItem();
        var s3 = new StepItem();
        var steps = Create(s1, s2, s3);
        steps.Current = 2;

        Assert.Equal(StepsStatus.Wait, s1.EffectiveStatus); // 覆盖优先：过去步保持 Wait
        Assert.Equal(StepsStatus.Finish, s2.EffectiveStatus);
        Assert.Equal(StepsStatus.Process, s3.EffectiveStatus);
    }

    [AvaloniaFact]
    public void Index_And_IsLast_Are_Written_Back()
    {
        var s1 = new StepItem();
        var s2 = new StepItem();
        var s3 = new StepItem();
        Create(s1, s2, s3);

        Assert.Equal(0, s1.Index);
        Assert.False(s1.IsLast);
        Assert.Equal(1, s2.Index);
        Assert.False(s2.IsLast);
        Assert.Equal(2, s3.Index);
        Assert.True(s3.IsLast);
    }

    [AvaloniaFact]
    public void EffectiveSteps_Contains_Same_Instances()
    {
        var s1 = new StepItem();
        var s2 = new StepItem();
        var steps = Create(s1, s2);

        Assert.Equal(2, steps.EffectiveSteps.Count);
        Assert.Same(s1, steps.EffectiveSteps[0]);
        Assert.Same(s2, steps.EffectiveSteps[1]);
    }

    [AvaloniaFact]
    public void IsDisabled_Does_Not_Affect_Status_Derivation()
    {
        var s1 = new StepItem();
        var s2 = new StepItem { IsDisabled = true };
        var s3 = new StepItem();
        var steps = Create(s1, s2, s3);
        steps.Current = 1;

        Assert.Equal(StepsStatus.Finish, s1.EffectiveStatus);
        Assert.Equal(StepsStatus.Process, s2.EffectiveStatus); // 禁用与状态正交
        Assert.Equal(StepsStatus.Wait, s3.EffectiveStatus);
    }

    [AvaloniaFact]
    public void Status_Recompute_On_Current_Change_Keeps_Same_Step_Instances()
    {
        var s1 = new StepItem();
        var s2 = new StepItem();
        var steps = Create(s1, s2);

        steps.Current = 1;

        // 重算写入同一批 StepItem 实例（§6 推导回写 EffectiveStatus/Index/IsLast）
        Assert.Same(s1, steps.EffectiveSteps[0]);
        Assert.Same(s2, steps.EffectiveSteps[1]);
        Assert.Equal(StepsStatus.Finish, steps.EffectiveSteps[0].EffectiveStatus);
        Assert.Equal(StepsStatus.Process, steps.EffectiveSteps[1].EffectiveStatus);
    }
}
