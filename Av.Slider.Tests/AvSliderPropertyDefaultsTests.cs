using Av.Slider.Controls;
using Av.Slider.Enums;
using Xunit;

namespace Av.Slider.Tests;

/// <summary>
/// AvSlider 属性默认值测试。
/// <para>详细规格参见 <c>Av.Slider.md</c> §4 / §5。</para>
/// </summary>
[Collection("Avalonia")]
public class AvSliderPropertyDefaultsTests
{
    #region 核心属性默认值

    [Fact]
    public void Value_Default_Should_Be_Zero()
    {
        var s = new AvSlider();
        Assert.Equal(0d, s.Value);
    }

    [Fact]
    public void Min_Default_Should_Be_Zero()
    {
        var s = new AvSlider();
        Assert.Equal(0d, s.Min);
    }

    [Fact]
    public void Max_Default_Should_Be_Hundred()
    {
        var s = new AvSlider();
        Assert.Equal(100d, s.Max);
    }

    [Fact]
    public void Step_Default_Should_Be_One()
    {
        var s = new AvSlider();
        Assert.Equal(1d, s.Step);
    }

    [Fact]
    public void IsSnapToTick_Default_Should_Be_False()
    {
        var s = new AvSlider();
        Assert.False(s.IsSnapToTick);
    }

    [Fact]
    public void TickFrequency_Default_Should_Be_Zero()
    {
        var s = new AvSlider();
        Assert.Equal(0d, s.TickFrequency);
    }

    [Fact]
    public void Ticks_Default_Should_Be_Null()
    {
        var s = new AvSlider();
        Assert.Null(s.Ticks);
    }

    [Fact]
    public void TickPlacement_Default_Should_Be_BottomRight()
    {
        var s = new AvSlider();
        Assert.Equal(SliderTickPlacement.BottomRight, s.TickPlacement);
    }

    #endregion

    #region 朝向 / 尺寸 / 变体默认值

    [Fact]
    public void Orientation_Default_Should_Be_Horizontal()
    {
        var s = new AvSlider();
        Assert.Equal(SliderOrientation.Horizontal, s.Orientation);
    }

    [Fact]
    public void Size_Default_Should_Be_MD()
    {
        var s = new AvSlider();
        Assert.Equal(SliderSize.MD, s.Size);
    }

    [Fact]
    public void Variant_Default_Should_Be_Solid()
    {
        var s = new AvSlider();
        Assert.Equal(SliderVariant.Solid, s.Variant);
    }

    #endregion

    #region 状态默认值

    [Fact]
    public void IsReadOnly_Default_Should_Be_False()
    {
        var s = new AvSlider();
        Assert.False(s.IsReadOnly);
    }

    [Fact]
    public void Header_Default_Should_Be_Null()
    {
        var s = new AvSlider();
        Assert.Null(s.Header);
    }

    [Fact]
    public void IsTooltipVisible_Default_Should_Be_True()
    {
        var s = new AvSlider();
        Assert.True(s.IsTooltipVisible);
    }

    [Fact]
    public void TooltipFormat_Default_Should_Be_Null()
    {
        var s = new AvSlider();
        Assert.Null(s.TooltipFormat);
    }

    [Fact]
    public void HasError_Default_Should_Be_False()
    {
        var s = new AvSlider();
        Assert.False(s.HasError);
    }

    [Fact]
    public void ErrorMessage_Default_Should_Be_Null()
    {
        var s = new AvSlider();
        Assert.Null(s.ErrorMessage);
    }

    #endregion

    #region 派生属性默认值

    [Fact]
    public void IsAtMin_Default_True_When_Value_Equals_Min_Zero()
    {
        var s = new AvSlider();
        Assert.True(s.IsAtMin);
    }

    [Fact]
    public void IsAtMax_Default_Should_Be_False_When_Max_Null()
    {
        var s = new AvSlider();
        Assert.False(s.IsAtMax);
    }

    [Fact]
    public void CommittedValue_Default_Should_Be_Zero()
    {
        var s = new AvSlider();
        Assert.Equal(0d, s.CommittedValue);
    }

    [Fact]
    public void IsDragging_Default_Should_Be_False()
    {
        var s = new AvSlider();
        Assert.False(s.IsDragging);
    }

    #endregion

    #region 伪类默认值

    [Fact]
    public void PseudoClass_Size_MD_Default()
    {
        var s = new AvSlider();
        Assert.True(s.HasPseudoClass(":size-md"));
    }

    [Fact]
    public void PseudoClass_Variant_Solid_Default()
    {
        var s = new AvSlider();
        Assert.True(s.HasPseudoClass(":variant-solid"));
    }

    [Fact]
    public void PseudoClass_Orientation_Horizontal_Default()
    {
        var s = new AvSlider();
        Assert.True(s.HasPseudoClass(":orientation-horizontal"));
    }

    [Fact]
    public void PseudoClass_Tick_BottomRight_Default()
    {
        var s = new AvSlider();
        Assert.True(s.HasPseudoClass(":tick-bottom-right"));
    }

    [Fact]
    public void PseudoClass_At_Min_True_Default()
    {
        var s = new AvSlider();
        Assert.True(s.HasPseudoClass(":at-min"));
    }

    [Fact]
    public void PseudoClass_At_Max_False_Default()
    {
        var s = new AvSlider();
        Assert.False(s.HasPseudoClass(":at-max"));
    }

    [Fact]
    public void PseudoClass_Disabled_False_Default()
    {
        var s = new AvSlider();
        Assert.False(s.HasPseudoClass(":disabled"));
    }

    [Fact]
    public void PseudoClass_Readonly_False_Default()
    {
        var s = new AvSlider();
        Assert.False(s.HasPseudoClass(":readonly"));
    }

    [Fact]
    public void PseudoClass_Error_False_Default()
    {
        var s = new AvSlider();
        Assert.False(s.HasPseudoClass(":error"));
    }

    [Fact]
    public void PseudoClass_Dragging_False_Default()
    {
        var s = new AvSlider();
        Assert.False(s.HasPseudoClass(":dragging"));
    }

    [Fact]
    public void PseudoClass_Tooltip_Visible_True_Default()
    {
        var s = new AvSlider();
        Assert.True(s.HasPseudoClass(":tooltip-visible"));
    }

    #endregion

    #region 伪类 Size 切换

    [Fact]
    public void PseudoClass_Size_SM_When_Size_SM_Alt()
    {
        var s = new AvSlider { Size = SliderSize.SM };
        Assert.True(s.HasPseudoClass(":size-sm"));
        Assert.False(s.HasPseudoClass(":size-md"));
    }

    [Fact]
    public void PseudoClass_Size_SM_When_Size_SM()
    {
        var s = new AvSlider { Size = SliderSize.SM };
        Assert.True(s.HasPseudoClass(":size-sm"));
    }

    [Fact]
    public void PseudoClass_Size_LG_When_Size_LG()
    {
        var s = new AvSlider { Size = SliderSize.LG };
        Assert.True(s.HasPseudoClass(":size-lg"));
    }

    [Fact]
    public void PseudoClass_Variant_Solid_When_Variant_Solid()
    {
        var s = new AvSlider { Variant = SliderVariant.Solid };
        Assert.True(s.HasPseudoClass(":variant-solid"));
        Assert.False(s.HasPseudoClass(":variant-outline"));
    }

    [Fact]
    public void PseudoClass_Variant_Soft_When_Variant_Soft()
    {
        var s = new AvSlider { Variant = SliderVariant.Soft };
        Assert.True(s.HasPseudoClass(":variant-soft"));
    }

    [Fact]
    public void PseudoClass_Orientation_Vertical_When_Vertical()
    {
        var s = new AvSlider { Orientation = SliderOrientation.Vertical };
        Assert.True(s.HasPseudoClass(":orientation-vertical"));
        Assert.False(s.HasPseudoClass(":orientation-horizontal"));
    }

    [Fact]
    public void PseudoClass_Tick_TopLeft_When_TopLeft()
    {
        var s = new AvSlider { TickPlacement = SliderTickPlacement.TopLeft };
        Assert.True(s.HasPseudoClass(":tick-top-left"));
    }

    [Fact]
    public void PseudoClass_Tick_BottomRight_When_BottomRight()
    {
        var s = new AvSlider { TickPlacement = SliderTickPlacement.BottomRight };
        Assert.True(s.HasPseudoClass(":tick-bottom-right"));
    }

    [Fact]
    public void PseudoClass_Tick_Outside_When_Outside()
    {
        var s = new AvSlider { TickPlacement = SliderTickPlacement.Outside };
        Assert.True(s.HasPseudoClass(":tick-outside"));
    }

    [Fact]
    public void PseudoClass_Tick_Inside_When_Inside()
    {
        var s = new AvSlider { TickPlacement = SliderTickPlacement.Inside };
        Assert.True(s.HasPseudoClass(":tick-inside"));
    }

    [Fact]
    public void PseudoClass_Snap_To_Tick_When_IsSnapToTick()
    {
        var s = new AvSlider { IsSnapToTick = true };
        Assert.True(s.HasPseudoClass(":snap-to-tick"));
    }

    #endregion
}
