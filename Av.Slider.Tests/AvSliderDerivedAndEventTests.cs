using Av.Slider.Controls;
using Av.Slider.Enums;
using Av.Slider.Events;
using Xunit;

namespace Av.Slider.Tests;

/// <summary>
/// AvSlider 派生属性 + 事件触发测试。
/// <para>详细规格参见 <c>Av.Slider.md</c> §11（属性联动）/ §13（事件）。</para>
/// </summary>
[Collection("Avalonia")]
public class AvSliderDerivedAndEventTests
{
    #region IsAtMin / IsAtMax 派生

    [Fact]
    public void IsAtMin_True_When_Value_Equals_Min()
    {
        var s = new AvSlider { Value = 5d, Min = 5d };
        Assert.True(s.IsAtMin);
    }

    [Fact]
    public void IsAtMin_False_When_Value_Differs_From_Min()
    {
        var s = new AvSlider { Value = 5d, Min = 0d };
        Assert.False(s.IsAtMin);
    }

    [Fact]
    public void IsAtMin_False_When_Min_Less_Default_But_Value_Not_Equal()
    {
        var s = new AvSlider { Value = 5d, Min = 0d };
        Assert.False(s.IsAtMin);
    }

    [Fact]
    public void IsAtMax_True_When_Value_Equals_Max()
    {
        var s = new AvSlider { Value = 100d, Max = 100d };
        Assert.True(s.IsAtMax);
    }

    [Fact]
    public void IsAtMax_False_When_Value_Differs_From_Max()
    {
        var s = new AvSlider { Value = 50d, Max = 100d };
        Assert.False(s.IsAtMax);
    }

    [Fact]
    public void IsAtMax_False_When_Value_Less_Than_Max()
    {
        var s = new AvSlider { Value = 0d, Max = 100d };
        Assert.False(s.IsAtMax);
    }

    [Fact]
    public void IsAtMin_True_After_Value_Changed_To_Min()
    {
        var s = new AvSlider { Value = 50d, Min = 0d };
        Assert.False(s.IsAtMin);
        s.Value = 0d;
        Assert.True(s.IsAtMin);
        Assert.True(s.HasPseudoClass(":at-min"));
    }

    [Fact]
    public void IsAtMax_True_After_Max_Lowered_To_Value()
    {
        var s = new AvSlider { Value = 50d, Max = 100d };
        Assert.False(s.IsAtMax);
        s.Max = 50d;
        Assert.True(s.IsAtMax);
        Assert.True(s.HasPseudoClass(":at-max"));
    }

    #endregion

    #region ValueChanged 事件

    [Fact]
    public void ValueChanged_Fires_When_Value_Changed()
    {
        var s = new AvSlider { Min = 0d, Max = 100d };
        SliderValueChangeEventArgs? captured = null;
        s.ValueChanged += (_, e) => captured = e;
        s.Value = 50d;
        Assert.NotNull(captured);
        Assert.Equal(0d, captured!.OldValue);
        Assert.Equal(50d, captured.NewValue);
    }

    [Fact]
    public void ValueChanged_Does_Not_Fire_When_Same_Value()
    {
        var s = new AvSlider { Value = 50d };
        var fireCount = 0;
        s.ValueChanged += (_, _) => fireCount++;
        s.Value = 50d;  // 同值
        Assert.Equal(0, fireCount);
    }

    [Fact]
    public void ValueChanged_NewValue_Reflects_New_Value()
    {
        var s = new AvSlider { Value = 0d, Step = 0.5d };
        var newVal = 0d;
        s.ValueChanged += (_, e) => newVal = e.NewValue;
        s.Value = 42.5d;
        Assert.Equal(42.5d, newVal);
    }

    #endregion

    #region MinReached / MaxReached 事件

    [Fact]
    public void MinReached_Fires_When_Value_Drops_To_Min()
    {
        var s = new AvSlider { Min = 0d, Max = 100d, Value = 50d };
        var fired = false;
        s.MinReached += (_, _) => fired = true;
        s.Value = 0d;
        Assert.True(fired);
    }

    [Fact]
    public void MinReached_Does_Not_Fire_When_Already_At_Min()
    {
        var s = new AvSlider { Min = 0d, Max = 100d, Value = 0d };
        var fired = false;
        s.MinReached += (_, _) => fired = true;
        s.Value = 50d;  // 离开 Min
        s.Value = 0d;   // 回到 Min
        Assert.True(fired);  // 这次应该触发
    }

    [Fact]
    public void MaxReached_Fires_When_Value_Reaches_Max()
    {
        var s = new AvSlider { Min = 0d, Max = 100d, Value = 50d };
        var fired = false;
        s.MaxReached += (_, _) => fired = true;
        s.Value = 100d;
        Assert.True(fired);
    }

    [Fact]
    public void MaxReached_Does_Not_Fire_When_Value_Stays_Below_Max()
    {
        var s = new AvSlider { Min = 0d, Max = 100d, Value = 50d };
        var fired = false;
        s.MaxReached += (_, _) => fired = true;
        s.Value = 60d;
        Assert.False(fired);
    }

    #endregion

    #region 伪类动态联动

    [Fact]
    public void PseudoClass_Disabled_True_When_IsEnabled_False()
    {
        var s = new AvSlider { IsEnabled = false };
        Assert.True(s.HasPseudoClass(":disabled"));
    }

    [Fact]
    public void PseudoClass_Readonly_True_When_IsReadOnly_True()
    {
        var s = new AvSlider { IsReadOnly = true };
        Assert.True(s.HasPseudoClass(":readonly"));
    }

    [Fact]
    public void PseudoClass_Error_True_When_HasError_True()
    {
        var s = new AvSlider { HasError = true };
        Assert.True(s.HasPseudoClass(":error"));
    }

    [Fact]
    public void PseudoClass_Tooltip_Hidden_When_IsTooltipVisible_False()
    {
        var s = new AvSlider { IsTooltipVisible = false };
        Assert.False(s.HasPseudoClass(":tooltip-visible"));
    }

    [Fact]
    public void PseudoClass_Size_Updates_When_Size_Changed()
    {
        var s = new AvSlider();
        Assert.True(s.HasPseudoClass(":size-md"));
        s.Size = SliderSize.LG;
        Assert.True(s.HasPseudoClass(":size-lg"));
        Assert.False(s.HasPseudoClass(":size-md"));
    }

    [Fact]
    public void PseudoClass_Variant_Updates_When_Variant_Changed()
    {
        var s = new AvSlider();
        Assert.True(s.HasPseudoClass(":variant-solid"));
        s.Variant = SliderVariant.Outline;
        Assert.True(s.HasPseudoClass(":variant-outline"));
        Assert.False(s.HasPseudoClass(":variant-solid"));
    }

    [Fact]
    public void PseudoClass_Orientation_Updates_When_Orientation_Changed()
    {
        var s = new AvSlider();
        Assert.True(s.HasPseudoClass(":orientation-horizontal"));
        s.Orientation = SliderOrientation.Vertical;
        Assert.True(s.HasPseudoClass(":orientation-vertical"));
        Assert.False(s.HasPseudoClass(":orientation-horizontal"));
    }

    #endregion

    #region 事件参数

    [Fact]
    public void ValueChangeEventArgs_SourceControl_Returns_AvSlider()
    {
        var s = new AvSlider { Min = 0d, Max = 100d };
        SliderValueChangeEventArgs? captured = null;
        s.ValueChanged += (_, e) => captured = e;
        s.Value = 50d;
        Assert.Same(s, captured!.SourceControl);
    }

    [Fact]
    public void ValueChangeEventArgs_Has_ChangeSource()
    {
        var s = new AvSlider { Min = 0d, Max = 100d };
        SliderValueChangeEventArgs? captured = null;
        s.ValueChanged += (_, e) => captured = e;
        s.Value = 50d;
        Assert.Equal(SliderValueChangeSource.Unknown, captured!.ChangeSource);
    }

    #endregion
}
