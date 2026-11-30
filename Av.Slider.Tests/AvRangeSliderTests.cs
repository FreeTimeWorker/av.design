using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Slider.Controls;
using Av.Slider.Enums;
using Av.Slider.Events;
using Xunit;

namespace Av.Slider.Tests;

/// <summary>
/// AvRangeSlider 属性默认值 / 派生属性 / 事件 / 范围约束 / ClampRange 测试。
/// <para>详细规格参见 <c>Av.RangeSlider.md</c> §4 / §5 / §10 / §11 / §13。</para>
/// </summary>
[Collection("Avalonia")]
public class AvRangeSliderTests
{
    #region 核心属性默认值

    [Fact]
    public void LowerValue_Default_Should_Be_Zero()
    {
        var s = new AvRangeSlider();
        Assert.Equal(0d, s.LowerValue);
    }

    [Fact]
    public void UpperValue_Default_Should_Be_One()
    {
        var s = new AvRangeSlider();
        Assert.Equal(1d, s.UpperValue);
    }

    [Fact]
    public void Min_Default_Should_Be_Zero()
    {
        var s = new AvRangeSlider();
        Assert.Equal(0d, s.Min);
    }

    [Fact]
    public void Max_Default_Should_Be_Hundred()
    {
        var s = new AvRangeSlider();
        Assert.Equal(100d, s.Max);
    }

    [Fact]
    public void Step_Default_Should_Be_One()
    {
        var s = new AvRangeSlider();
        Assert.Equal(1d, s.Step);
    }

    [Fact]
    public void MinRange_Default_Should_Be_Null()
    {
        var s = new AvRangeSlider();
        Assert.Null(s.MinRange);
    }

    [Fact]
    public void MaxRange_Default_Should_Be_Null()
    {
        var s = new AvRangeSlider();
        Assert.Null(s.MaxRange);
    }

    [Fact]
    public void AllowOverlap_Default_Should_Be_False()
    {
        var s = new AvRangeSlider();
        Assert.False(s.AllowOverlap);
    }

    [Fact]
    public void Orientation_Default_Horizontal()
    {
        var s = new AvRangeSlider();
        Assert.Equal(SliderOrientation.Horizontal, s.Orientation);
    }

    [Fact]
    public void Size_Default_MD()
    {
        var s = new AvRangeSlider();
        Assert.Equal(SliderSize.MD, s.Size);
    }

    [Fact]
    public void Variant_Default_Solid()
    {
        var s = new AvRangeSlider();
        Assert.Equal(SliderVariant.Solid, s.Variant);
    }

    [Fact]
    public void IsReadOnly_Default_False()
    {
        var s = new AvRangeSlider();
        Assert.False(s.IsReadOnly);
    }

    #endregion

    #region 派生属性默认值

    [Fact]
    public void IsAtMin_Default_True_When_LowerValue_Equals_Min_Zero()
    {
        var s = new AvRangeSlider();
        Assert.True(s.IsAtMin);
    }

    [Fact]
    public void IsAtMax_Default_False_When_UpperValue_Less_Than_Max()
    {
        var s = new AvRangeSlider();
        Assert.False(s.IsAtMax);
    }

    [Fact]
    public void IsAtMinRange_Default_False()
    {
        var s = new AvRangeSlider();
        Assert.False(s.IsAtMinRange);
    }

    [Fact]
    public void IsAtMaxRange_Default_False()
    {
        var s = new AvRangeSlider();
        Assert.False(s.IsAtMaxRange);
    }

    [Fact]
    public void IsOverlap_Default_False()
    {
        var s = new AvRangeSlider();
        Assert.False(s.IsOverlap);
    }

    [Fact]
    public void CommittedLowerValue_Default_Zero()
    {
        var s = new AvRangeSlider();
        Assert.Equal(0d, s.CommittedLowerValue);
    }

    [Fact]
    public void CommittedUpperValue_Default_One()
    {
        var s = new AvRangeSlider();
        Assert.Equal(1d, s.CommittedUpperValue);
    }

    [Fact]
    public void EffectiveRange_Default_One()
    {
        var s = new AvRangeSlider();
        Assert.Equal(1d, s.EffectiveRange);
    }

    [Fact]
    public void IsLowerDragging_Default_False()
    {
        var s = new AvRangeSlider();
        Assert.False(s.IsLowerDragging);
    }

    [Fact]
    public void IsUpperDragging_Default_False()
    {
        var s = new AvRangeSlider();
        Assert.False(s.IsUpperDragging);
    }

    #endregion

    #region 派生属性联动

    [Fact]
    public void IsAtMin_True_When_LowerValue_Equals_Min()
    {
        var s = new AvRangeSlider { LowerValue = 5d, Min = 5d };
        Assert.True(s.IsAtMin);
    }

    [Fact]
    public void IsAtMax_True_When_UpperValue_Equals_Max()
    {
        var s = new AvRangeSlider { UpperValue = 100d, Max = 100d };
        Assert.True(s.IsAtMax);
    }

    [Fact]
    public void IsAtMinRange_True_When_Upper_Lower_Equals_MinRange()
    {
        var s = new AvRangeSlider { LowerValue = 20d, UpperValue = 50d, MinRange = 30d };
        Assert.True(s.IsAtMinRange);
    }

    [Fact]
    public void IsAtMinRange_False_When_Range_Differs_From_MinRange()
    {
        var s = new AvRangeSlider { LowerValue = 20d, UpperValue = 50d, MinRange = 10d };
        Assert.False(s.IsAtMinRange);
    }

    [Fact]
    public void IsAtMaxRange_True_When_Range_Equals_MaxRange()
    {
        var s = new AvRangeSlider { LowerValue = 0d, UpperValue = 100d, MaxRange = 100d };
        Assert.True(s.IsAtMaxRange);
    }

    [Fact]
    public void EffectiveRange_Updates_When_Lower_Changes()
    {
        var s = new AvRangeSlider { LowerValue = 0d, UpperValue = 50d };
        Assert.Equal(50d, s.EffectiveRange);
        s.LowerValue = 20d;
        Assert.Equal(30d, s.EffectiveRange);
    }

    [Fact]
    public void EffectiveRange_Updates_When_Upper_Changes()
    {
        var s = new AvRangeSlider { LowerValue = 0d, UpperValue = 50d };
        s.UpperValue = 80d;
        Assert.Equal(80d, s.EffectiveRange);
    }

    #endregion

    #region 范围事件触发

    [Fact]
    public void RangeChanged_Fires_When_LowerValue_Changed()
    {
        var s = new AvRangeSlider { Min = 0d, Max = 100d };
        RangeValueChangeEventArgs? captured = null;
        s.RangeChanged += (_, e) => captured = e;
        s.LowerValue = 25d;
        Assert.NotNull(captured);
        Assert.Equal(RangeThumb.Lower, captured!.ChangedThumb);
        Assert.Equal(0d, captured.OldLowerValue);
        Assert.Equal(25d, captured.NewLowerValue);
    }

    [Fact]
    public void RangeChanged_Fires_When_UpperValue_Changed()
    {
        var s = new AvRangeSlider { Min = 0d, Max = 100d, UpperValue = 50d };
        RangeValueChangeEventArgs? captured = null;
        s.RangeChanged += (_, e) => captured = e;
        s.UpperValue = 80d;
        Assert.NotNull(captured);
        Assert.Equal(RangeThumb.Upper, captured!.ChangedThumb);
        Assert.Equal(50d, captured.OldUpperValue);
        Assert.Equal(80d, captured.NewUpperValue);
    }

    [Fact]
    public void MinReached_Fires_When_LowerValue_Reaches_Min()
    {
        var s = new AvRangeSlider { Min = 0d, Max = 100d, LowerValue = 10d };
        var fired = false;
        s.MinReached += (_, _) => fired = true;
        s.LowerValue = 0d;
        Assert.True(fired);
    }

    [Fact]
    public void MaxReached_Fires_When_UpperValue_Reaches_Max()
    {
        var s = new AvRangeSlider { Min = 0d, Max = 100d, UpperValue = 80d };
        var fired = false;
        s.MaxReached += (_, _) => fired = true;
        s.UpperValue = 100d;
        Assert.True(fired);
    }

    [Fact]
    public void MinRangeReached_Fires_When_Range_Equals_MinRange()
    {
        var s = new AvRangeSlider { Min = 0d, Max = 100d, LowerValue = 30d, UpperValue = 60d, MinRange = 20d };
        var fired = false;
        s.MinRangeReached += (_, _) => fired = true;
        // 范围从 30 → 20，应触发 MinRangeReached
        s.LowerValue = 40d;  // 范围变为 20
        Assert.True(fired);
    }

    [Fact]
    public void MaxRangeReached_Fires_When_Range_Equals_MaxRange()
    {
        var s = new AvRangeSlider { Min = 0d, Max = 100d, LowerValue = 0d, UpperValue = 50d, MaxRange = 100d };
        var fired = false;
        s.MaxRangeReached += (_, _) => fired = true;
        s.UpperValue = 100d;  // 范围变为 100
        Assert.True(fired);
    }

    #endregion

    #region ClampRange 工具

    [Fact]
    public void ClampRange_Respects_Min_Max()
    {
        var s = new AvRangeSlider { Min = 0d, Max = 100d };
        var (l, u) = s.ClampRange(-10d, 200d);
        Assert.Equal(0d, l);
        Assert.Equal(100d, u);
    }

    [Fact]
    public void ClampRange_AllowOverlap_Preserves_Overlap()
    {
        var s = new AvRangeSlider { Min = 0d, Max = 100d, AllowOverlap = true };
        var (l, u) = s.ClampRange(50d, 30d);
        Assert.Equal(50d, l);
        Assert.Equal(30d, u);
        // 允许重叠 → l > u 顺序被保留
        Assert.True(l > u);
    }

    [Fact]
    public void ClampRange_NoOverlap_Enforces_LowerLeqUpper()
    {
        var s = new AvRangeSlider { Min = 0d, Max = 100d };
        var (l, u) = s.ClampRange(80d, 30d);
        Assert.True(l <= u);
    }

    [Fact]
    public void ClampRange_Enforces_MinRange()
    {
        var s = new AvRangeSlider { Min = 0d, Max = 100d, MinRange = 20d };
        var (l, u) = s.ClampRange(50d, 55d);
        Assert.True(Math.Abs(u - l) >= 20d - 1e-6);
    }

    [Fact]
    public void ClampRange_Enforces_MaxRange()
    {
        var s = new AvRangeSlider { Min = 0d, Max = 100d, MaxRange = 30d };
        var (l, u) = s.ClampRange(0d, 100d);
        Assert.True(Math.Abs(u - l) <= 30d + 1e-6);
    }

    [Fact]
    public void ClampRange_Works_When_Range_Constraints_Null()
    {
        var s = new AvRangeSlider { Min = 0d, Max = 100d };
        var (l, u) = s.ClampRange(20d, 50d);
        Assert.Equal(20d, l);
        Assert.Equal(50d, u);
    }

    #endregion

    #region SnapToAllowed

    [Fact]
    public void SnapToAllowed_Aligns_To_Step()
    {
        var s = new AvRangeSlider { Min = 0d, Max = 100d, Step = 5d };
        Assert.Equal(25d, s.SnapToAllowed(23d));
    }

    [Fact]
    public void SnapToAllowed_Snaps_To_TickFrequency()
    {
        var s = new AvRangeSlider { Min = 0d, Max = 100d, TickFrequency = 10d, IsSnapToTick = true };
        Assert.Equal(20d, s.SnapToAllowed(23d));
    }

    [Fact]
    public void SnapToAllowed_Snaps_To_Explicit_Ticks()
    {
        var s = new AvRangeSlider
        {
            Min = 0d,
            Max = 100d,
            Ticks = new[] { 0d, 25d, 50d, 75d, 100d },
            IsSnapToTick = true,
        };
        Assert.Equal(25d, s.SnapToAllowed(24d));
    }

    #endregion

    #region 伪类

    [Fact]
    public void PseudoClass_At_Min_Range_True_When_At_Min_Range()
    {
        var s = new AvRangeSlider { LowerValue = 20d, UpperValue = 50d, MinRange = 30d };
        Assert.True(s.HasPseudoClass(":at-min-range"));
    }

    [Fact]
    public void PseudoClass_At_Max_Range_True_When_At_Max_Range()
    {
        var s = new AvRangeSlider { LowerValue = 0d, UpperValue = 100d, MaxRange = 100d };
        Assert.True(s.HasPseudoClass(":at-max-range"));
    }

    [Fact]
    public void PseudoClass_Overlap_True_When_Allow_Overlap_And_Overlap()
    {
        var s = new AvRangeSlider { AllowOverlap = true, LowerValue = 50d, UpperValue = 30d };
        Assert.True(s.HasPseudoClass(":overlap"));
    }

    [Fact]
    public void PseudoClass_Overlap_False_When_Not_Allowed()
    {
        var s = new AvRangeSlider { AllowOverlap = false, LowerValue = 30d, UpperValue = 50d };
        Assert.False(s.HasPseudoClass(":overlap"));
    }

    [Fact]
    public void PseudoClass_Size_MD_Default()
    {
        var s = new AvRangeSlider();
        Assert.True(s.HasPseudoClass(":size-md"));
    }

    [Fact]
    public void PseudoClass_Variant_Solid_Default()
    {
        var s = new AvRangeSlider();
        Assert.True(s.HasPseudoClass(":variant-solid"));
    }

    [Fact]
    public void PseudoClass_Orientation_Horizontal_Default()
    {
        var s = new AvRangeSlider();
        Assert.True(s.HasPseudoClass(":orientation-horizontal"));
    }

    [Fact]
    public void PseudoClass_Disabled_When_IsEnabled_False()
    {
        var s = new AvRangeSlider { IsEnabled = false };
        Assert.True(s.HasPseudoClass(":disabled"));
    }

    [Fact]
    public void PseudoClass_Readonly_When_IsReadOnly_True()
    {
        var s = new AvRangeSlider { IsReadOnly = true };
        Assert.True(s.HasPseudoClass(":readonly"));
    }

    #endregion

    #region Thumb.DragDelta 端到端 (headless)

    private static (Window window, AvRangeSlider slider, Thumb lower, Thumb upper) MountHorizontal(
        double width = 200, double height = 40,
        double lower = 20d, double upper = 80d)
    {
        var slider = new AvRangeSlider
        {
            Width = width,
            Height = height,
            Min = 0d,
            Max = 100d,
            LowerValue = lower,
            UpperValue = upper,
            Step = 1d,
        };
        var window = new Window
        {
            Width = width + 20,
            Height = height + 20,
            Content = slider,
        };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var thumbs = slider.GetVisualDescendants().OfType<Thumb>().ToList();
        if (thumbs.Count == 0)
        {
            var allDescendants = slider.GetVisualDescendants().ToList();
            var allTypes = string.Join(",", allDescendants.Select(d => d.GetType().Name));
            var allNames = string.Join(",", allDescendants.Select(d => (d as Control)?.Name ?? "<null>"));
            throw new System.InvalidOperationException(
                $"No Thumb in AvRangeSlider descendants. Template={slider.Template != null}, " +
                $"descendantsCount={allDescendants.Count}, types=[{allTypes}], names=[{allNames}]");
        }
        var lowerT = thumbs.FirstOrDefault(t => t.Name == "PART_LowerThumb");
        var upperT = thumbs.FirstOrDefault(t => t.Name == "PART_UpperThumb");
        if (lowerT == null || upperT == null)
        {
            var allTypes = string.Join(",", thumbs.Select(d => d.GetType().Name));
            var allNames = string.Join(",", thumbs.Select(d => d.Name ?? "<null>"));
            throw new System.InvalidOperationException(
                $"PART_LowerThumb/UpperThumb not found. thumbsCount={thumbs.Count}, " +
                $"thumbNames=[{allNames}]");
        }
        return (window, slider, lowerT, upperT);
    }

    [AvaloniaFact]
    public void LowerThumb_DragDelta_Changes_LowerValue()
    {
        var (_, slider, lowerThumb, _) = MountHorizontal();
        Assert.Equal(20d, slider.LowerValue);

        // 起点 LowerValue=20 → currentRatio=0.2 → currentPx≈0.2*170=34
        // 拖右 +30 → newPx=64 → newRatio≈0.376 → raw≈37.6 → snap 38
        lowerThumb.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragDeltaEvent, Vector = new Vector(30, 0) });
        Dispatcher.UIThread.RunJobs();

        Assert.InRange(slider.LowerValue, 35d, 40d);
        Assert.Equal(80d, slider.UpperValue);  // Upper unchanged
    }

    [AvaloniaFact]
    public void UpperThumb_DragDelta_Changes_UpperValue()
    {
        var (_, slider, _, upperThumb) = MountHorizontal();
        Assert.Equal(80d, slider.UpperValue);

        // drag left -50px -> ratio ~ (0.8 - 50/182) ~ 0.525 -> newValue ~ 52.5 -> snap 53
        upperThumb.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragDeltaEvent, Vector = new Vector(-50, 0) });
        Dispatcher.UIThread.RunJobs();

        Assert.InRange(slider.UpperValue, 51d, 54d);
        Assert.Equal(20d, slider.LowerValue);  // Lower unchanged
    }

    #endregion
}
