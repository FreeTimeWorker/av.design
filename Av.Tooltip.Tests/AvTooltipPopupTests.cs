using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Av.Tooltip.Controls;
using Av.Tooltip.Enums;
using Av.Tooltip.Events;
using Xunit;

namespace Av.Tooltip.Tests;

/// <summary>
/// AvTooltipPopup 属性默认值测试。
/// <para>详细规格：<c>Av.Tooltip.md</c> §2.2。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTooltipPopupDefaultsTests
{
    [AvaloniaFact]
    public void Defaults_Are_Consistent()
    {
        var popup = new AvTooltipPopup();

        Assert.False(popup.IsOpen);
        Assert.Equal(TooltipPlacement.Top, popup.Placement);
        Assert.True(popup.ShowArrow);
        Assert.Equal(0, popup.HorizontalOffset);
        Assert.Equal(0, popup.VerticalOffset);
        Assert.Equal(TooltipSize.MD, popup.Size);
        Assert.Equal(300, popup.MaxWidth);
        Assert.Null(popup.Target);
        Assert.Equal(TooltipPlacement.Top, popup.ActualPlacement);
        Assert.False(popup.Focusable);
        Assert.False(popup.IsTabStop);
    }
}

/// <summary>
/// AvTooltipPopup 路由事件测试（Opened / Closed / PlacementChanged）。
/// <para>详细规格：<c>Av.Tooltip.md</c> §4。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTooltipPopupEventTests
{
    [AvaloniaFact]
    public void IsOpen_True_Raises_Opened()
    {
        var popup = new AvTooltipPopup();
        RoutedEventArgs? opened = null;
        popup.Opened += (_, e) => opened = e;

        popup.IsOpen = true;

        Assert.NotNull(opened);
        Assert.Same(popup, opened!.Source);
    }

    [AvaloniaFact]
    public void IsOpen_False_Raises_Closed()
    {
        var popup = new AvTooltipPopup { IsOpen = true };
        RoutedEventArgs? closed = null;
        popup.Closed += (_, e) => closed = e;

        popup.IsOpen = false;

        Assert.NotNull(closed);
        Assert.Same(popup, closed!.Source);
    }

    [AvaloniaFact]
    public void IsOpen_Same_Value_Does_Not_Raise_Events()
    {
        var popup = new AvTooltipPopup();
        var opened = 0;
        var closed = 0;
        popup.Opened += (_, _) => opened++;
        popup.Closed += (_, _) => closed++;

        popup.IsOpen = true;
        popup.IsOpen = true; // 同值不触发
        Assert.Equal(1, opened);
        Assert.Equal(0, closed);

        popup.IsOpen = false;
        popup.IsOpen = false;
        Assert.Equal(1, opened);
        Assert.Equal(1, closed);
    }

    [AvaloniaFact]
    public void PlacementChanged_Raised_By_CheckAutoFlip_With_Old_And_New()
    {
        var popup = new AvTooltipPopup();
        TooltipPlacementChangedEventArgs? changed = null;
        popup.PlacementChanged += (_, e) => changed = e;

        popup.Placement = TooltipPlacement.Bottom;
        InvokeCheckAutoFlip(popup);

        Assert.NotNull(changed);
        Assert.Equal(TooltipPlacement.Top, changed!.OldPlacement);
        Assert.Equal(TooltipPlacement.Bottom, changed.NewPlacement);
        Assert.Equal(TooltipPlacement.Bottom, popup.ActualPlacement);
    }

    [AvaloniaFact]
    public void CheckAutoFlip_Does_Not_Raise_When_Placement_Unchanged()
    {
        var popup = new AvTooltipPopup { Placement = TooltipPlacement.Bottom };
        InvokeCheckAutoFlip(popup); // 首次：ActualPlacement Top → Bottom，触发
        var count = 0;
        popup.PlacementChanged += (_, _) => count++;

        InvokeCheckAutoFlip(popup); // 再次：ActualPlacement == Placement，不触发

        Assert.Equal(0, count);
    }

    /// <summary>
    /// CheckAutoFlip 为 internal（自动翻转框架，暂无公开调用点），通过反射驱动。
    /// </summary>
    private static void InvokeCheckAutoFlip(AvTooltipPopup popup)
    {
        var method = typeof(AvTooltipPopup).GetMethod(
            "CheckAutoFlip", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);
        method!.Invoke(popup, null);
    }
}

/// <summary>
/// AvTooltipPopup ActualPlacement 派生属性测试。
/// </summary>
[Collection("Avalonia")]
public class AvTooltipPopupActualPlacementTests
{
    [AvaloniaFact]
    public void ActualPlacement_Defaults_To_Top()
    {
        var popup = new AvTooltipPopup();
        Assert.Equal(TooltipPlacement.Top, popup.ActualPlacement);
    }

    [AvaloniaFact]
    public void CheckAutoFlip_Updates_ActualPlacement_To_Placement()
    {
        var popup = new AvTooltipPopup { Placement = TooltipPlacement.Right };
        var method = typeof(AvTooltipPopup).GetMethod(
            "CheckAutoFlip", BindingFlags.Instance | BindingFlags.NonPublic)!;
        method.Invoke(popup, null);

        Assert.Equal(TooltipPlacement.Right, popup.ActualPlacement);
    }
}

/// <summary>
/// AvTooltipPopup 伪类测试（不涉及模板视觉）。
/// <para>详细规格：<c>Av.Tooltip.md</c> §7.1。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTooltipPopupPseudoClassTests
{
    [AvaloniaFact]
    public void Size_Updates_PseudoClasses()
    {
        var popup = new AvTooltipPopup();
        Assert.Contains(":size-md", popup.Classes);

        popup.Size = TooltipSize.SM;
        Assert.Contains(":size-sm", popup.Classes);
        Assert.DoesNotContain(":size-md", popup.Classes);

        popup.Size = TooltipSize.LG;
        Assert.Contains(":size-lg", popup.Classes);
        Assert.DoesNotContain(":size-sm", popup.Classes);
    }

    [Theory]
    [InlineData(TooltipPlacement.Top, ":placement-top")]
    [InlineData(TooltipPlacement.TopLeft, ":placement-top")]
    [InlineData(TooltipPlacement.TopRight, ":placement-top")]
    [InlineData(TooltipPlacement.Bottom, ":placement-bottom")]
    [InlineData(TooltipPlacement.BottomLeft, ":placement-bottom")]
    [InlineData(TooltipPlacement.BottomRight, ":placement-bottom")]
    [InlineData(TooltipPlacement.Left, ":placement-left")]
    [InlineData(TooltipPlacement.LeftTop, ":placement-left")]
    [InlineData(TooltipPlacement.LeftBottom, ":placement-left")]
    [InlineData(TooltipPlacement.Right, ":placement-right")]
    [InlineData(TooltipPlacement.RightTop, ":placement-right")]
    [InlineData(TooltipPlacement.RightBottom, ":placement-right")]
    public void Placement_Group_Updates_PseudoClass(TooltipPlacement placement, string pseudoClass)
    {
        var popup = new AvTooltipPopup { Placement = placement };
        Assert.Contains(pseudoClass, popup.Classes);
    }

    [AvaloniaFact]
    public void Placement_Change_Removes_Old_Group_PseudoClass()
    {
        var popup = new AvTooltipPopup();
        Assert.Contains(":placement-top", popup.Classes);

        popup.Placement = TooltipPlacement.Right;
        Assert.Contains(":placement-right", popup.Classes);
        Assert.DoesNotContain(":placement-top", popup.Classes);
    }

    [AvaloniaFact]
    public void ShowArrow_False_Sets_NoArrow()
    {
        var popup = new AvTooltipPopup();
        Assert.DoesNotContain(":no-arrow", popup.Classes);

        popup.ShowArrow = false;
        Assert.Contains(":no-arrow", popup.Classes);
    }

    [AvaloniaFact]
    public void IsOpen_Toggles_Visible_And_Hidden()
    {
        var popup = new AvTooltipPopup();
        Assert.Contains(":hidden", popup.Classes);
        Assert.DoesNotContain(":visible", popup.Classes);

        popup.IsOpen = true;
        Assert.Contains(":visible", popup.Classes);
        Assert.DoesNotContain(":hidden", popup.Classes);

        popup.IsOpen = false;
        Assert.Contains(":hidden", popup.Classes);
        Assert.DoesNotContain(":visible", popup.Classes);
    }
}

/// <summary>
/// AvTooltipPopup 事件参数模型测试（事件参数构造需要 Avalonia 类型系统，使用 AvaloniaFact）。
/// </summary>
[Collection("Avalonia")]
public class AvTooltipPopupEventArgTests
{
    [AvaloniaFact]
    public void TooltipPlacementChangedEventArgs_Exposes_Old_And_New()
    {
        var args = new TooltipPlacementChangedEventArgs(
            AvTooltipPopup.PlacementChangedEvent,
            new object(),
            TooltipPlacement.Left,
            TooltipPlacement.Right);

        Assert.Equal(TooltipPlacement.Left, args.OldPlacement);
        Assert.Equal(TooltipPlacement.Right, args.NewPlacement);
        Assert.Same(AvTooltipPopup.PlacementChangedEvent, args.RoutedEvent);
    }
}
