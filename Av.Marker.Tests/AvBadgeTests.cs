using Avalonia;
using Av.Marker.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Xunit;

namespace Av.Marker.Tests;

/// <summary>
/// AvBadge 契约测试：默认值、DisplayText / IsEmpty 派生属性、伪类。
/// <para>详细规格：<c>Av.Marker.md</c> §2.2 / §5.1 / §5.2 / §8.2。</para>
/// </summary>
[Collection("Avalonia")]
public class AvBadgeTests
{
    #region 默认值

    [AvaloniaFact]
    public void Value_Default_Is_Null()
    {
        var badge = new AvBadge();
        Assert.Null(badge.Value);
    }

    [AvaloniaFact]
    public void Max_Default_Is_99()
    {
        var badge = new AvBadge();
        Assert.Equal(99, badge.Max);
    }

    [AvaloniaFact]
    public void Dot_Default_Is_False()
    {
        var badge = new AvBadge();
        Assert.False(badge.Dot);
    }

    [AvaloniaFact]
    public void Color_Default_Is_Null()
    {
        var badge = new AvBadge();
        Assert.Null(badge.Color);
    }

    [AvaloniaFact]
    public void Offset_Default_Is_Zero()
    {
        var badge = new AvBadge();
        Assert.Equal(new Point(0, 0), badge.Offset);
    }

    [AvaloniaFact]
    public void DisplayText_Default_Is_Empty()
    {
        var badge = new AvBadge();
        Assert.Equal(string.Empty, badge.DisplayText);
    }

    [AvaloniaFact]
    public void IsEmpty_Default_Is_True()
    {
        var badge = new AvBadge();
        Assert.True(badge.IsEmpty);
    }

    [AvaloniaFact]
    public void Focusable_Default_Is_False()
    {
        var badge = new AvBadge();
        Assert.False(badge.Focusable);
    }

    [AvaloniaFact]
    public void ClipToBounds_Default_Is_False()
    {
        // §11.4 半身外溢根因：ContentControl 默认 ClipToBounds=true（渲染期裁掉溢出部分），
        // AvBadge 按类覆写为 false（2026-09-03 用户反馈驱动）
        var badge = new AvBadge();
        Assert.False(badge.ClipToBounds);
    }

    #endregion

    #region DisplayText / IsEmpty 派生（§5.2 表格）

    [AvaloniaFact]
    public void DisplayText_Null_Value_Is_Empty_And_IsEmpty_True()
    {
        var badge = new AvBadge { Value = null };
        Assert.Equal(string.Empty, badge.DisplayText);
        Assert.True(badge.IsEmpty);
    }

    [AvaloniaFact]
    public void DisplayText_Integer_Value()
    {
        var badge = new AvBadge { Value = 5 };
        Assert.Equal("5", badge.DisplayText);
        Assert.False(badge.IsEmpty);
    }

    [AvaloniaFact]
    public void DisplayText_Overflow_Shows_Max_Plus()
    {
        var badge = new AvBadge { Value = 100, Max = 99 };
        Assert.Equal("99+", badge.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_Decimal_Not_Truncated()
    {
        var badge = new AvBadge { Value = 1.5, Max = 99 };
        Assert.Equal("1.5", badge.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_Negative_Shown_As_Is()
    {
        var badge = new AvBadge { Value = -5, Max = 99 };
        Assert.Equal("-5", badge.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_Max_Below_1_Treated_As_1()
    {
        var badge = new AvBadge { Value = 1, Max = 0 };
        Assert.Equal("1+", badge.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_NonNumeric_Shown_As_Is()
    {
        var badge = new AvBadge { Value = "新" };
        Assert.Equal("新", badge.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_Parsable_String_Participates_In_Truncation()
    {
        var badge = new AvBadge { Value = "12", Max = 10 };
        Assert.Equal("10+", badge.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_Zero_Is_Not_Empty()
    {
        var badge = new AvBadge { Value = 0 };
        Assert.Equal("0", badge.DisplayText);
        Assert.False(badge.IsEmpty);
    }

    [AvaloniaFact]
    public void Max_Change_Recalculates_DisplayText()
    {
        var badge = new AvBadge { Value = 100, Max = 50 };
        Assert.Equal("50+", badge.DisplayText);

        badge.Max = 200;
        Assert.Equal("100", badge.DisplayText);
    }

    [AvaloniaFact]
    public void Value_Change_Recalculates_DisplayText_And_IsEmpty()
    {
        var badge = new AvBadge();
        Assert.True(badge.IsEmpty);

        badge.Value = 3;
        Assert.Equal("3", badge.DisplayText);
        Assert.False(badge.IsEmpty);

        badge.Value = null;
        Assert.True(badge.IsEmpty);
    }

    #endregion

    #region 伪类

    [AvaloniaFact]
    public void Default_PseudoClasses()
    {
        var badge = new AvBadge();
        Assert.DoesNotContain(":dot", badge.Classes);
        Assert.DoesNotContain(":has-value", badge.Classes); // IsEmpty=true
        Assert.DoesNotContain(":has-color", badge.Classes);
    }

    [AvaloniaFact]
    public void Value_NonEmpty_Sets_HasValue_PseudoClass()
    {
        var badge = new AvBadge { Value = 5 };
        Assert.Contains(":has-value", badge.Classes);
    }

    [AvaloniaFact]
    public void Value_Cleared_Removes_HasValue_PseudoClass()
    {
        var badge = new AvBadge { Value = 5 };
        Assert.Contains(":has-value", badge.Classes);

        badge.Value = null;
        Assert.DoesNotContain(":has-value", badge.Classes);
    }

    [AvaloniaFact]
    public void Dot_Sets_Dot_PseudoClass()
    {
        var badge = new AvBadge { Dot = true };
        Assert.Contains(":dot", badge.Classes);

        badge.Dot = false;
        Assert.DoesNotContain(":dot", badge.Classes);
    }

    [AvaloniaFact]
    public void Color_Sets_HasColor_PseudoClass()
    {
        var badge = new AvBadge { Color = Brushes.Red };
        Assert.Contains(":has-color", badge.Classes);

        badge.Color = null;
        Assert.DoesNotContain(":has-color", badge.Classes);
    }

    #endregion
}
