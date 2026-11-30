using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Av.Drawer.Controls;
using Av.Drawer.Enums;
using Av.Drawer.Events;
using DrawerPlacement = Av.Drawer.Enums.DrawerPlacement;
using DrawerClosedEventArgs = Av.Drawer.Events.DrawerClosedEventArgs;
using DrawerClosingEventArgs = Av.Drawer.Events.DrawerClosingEventArgs;
using Xunit;

namespace Av.Drawer.Tests;

/// <summary>
/// AvDrawer 属性默认值测试。
/// <para>详细规格：<c>Av.Drawer.md</c> §2.1。</para>
/// </summary>
[Collection("Avalonia")]
public class AvDrawerDefaultsTests
{
    [AvaloniaFact]
    public void Defaults_Are_Consistent()
    {
        var drawer = new AvDrawer();

        Assert.Null(drawer.Title);
        Assert.Equal(DrawerPlacement.Right, drawer.Placement);
        Assert.Equal(378, drawer.Size);
        Assert.False(drawer.IsOpen);
        Assert.True(drawer.ShowCloseButton);
        Assert.True(drawer.CloseOnMask);
        Assert.True(drawer.CloseOnEscape);
        Assert.True(drawer.HasMask);
        Assert.False(drawer.IsPush);
        Assert.Null(drawer.DrawerId);
        Assert.False(drawer.HasTitle);
    }

    [AvaloniaFact]
    public void Constructor_Sets_Focusable_And_Not_TabStop()
    {
        var drawer = new AvDrawer();
        Assert.True(drawer.Focusable);
        Assert.False(drawer.IsTabStop);
    }
}

/// <summary>
/// AvDrawer Direct 派生属性（HasTitle）测试。
/// <para>详细规格：<c>Av.Drawer.md</c> §2.1 —— HasTitle = Title 不为空。</para>
/// </summary>
[Collection("Avalonia")]
public class AvDrawerDerivedPropertyTests
{
    [AvaloniaFact]
    public void HasTitle_True_When_Title_Set()
    {
        var drawer = new AvDrawer { Title = "标题" };
        Assert.True(drawer.HasTitle);
    }

    [AvaloniaFact]
    public void HasTitle_False_When_Title_Null()
    {
        var drawer = new AvDrawer();
        Assert.False(drawer.HasTitle);
    }

    [AvaloniaFact]
    public void HasTitle_False_When_Title_EmptyString()
    {
        // 代码按 IsNullOrEmpty 判定（AvDrawer.cs UpdatePseudoClasses）
        var drawer = new AvDrawer { Title = string.Empty };
        Assert.False(drawer.HasTitle);
    }

    [AvaloniaFact]
    public void HasTitle_Update_Follows_Title_Change()
    {
        var drawer = new AvDrawer();
        drawer.Title = "x";
        Assert.True(drawer.HasTitle);
        drawer.Title = null;
        Assert.False(drawer.HasTitle);
    }
}

/// <summary>
/// AvDrawer 路由事件测试（Opened / Closed / Closing）。
/// <para>详细规格：<c>Av.Drawer.md</c> §4。</para>
/// </summary>
[Collection("Avalonia")]
public class AvDrawerEventTests
{
    [AvaloniaFact]
    public void IsOpen_True_Raises_Opened()
    {
        var drawer = new AvDrawer();
        RoutedEventArgs? opened = null;
        drawer.Opened += (_, e) => opened = e;

        drawer.IsOpen = true;

        Assert.NotNull(opened);
        Assert.Same(drawer, opened!.Source);
    }

    [AvaloniaFact]
    public void IsOpen_False_Raises_Closed()
    {
        // 规格：Closed 在抽屉关闭后触发。
        // 注意：当前实现仅在内部 Close() 路径触发 Closed；直接 IsOpen=false 不会触发（见根因记录）。
        var drawer = new AvDrawer { DrawerId = "d1", IsOpen = true };
        DrawerClosedEventArgs? closed = null;
        drawer.Closed += (_, e) => closed = e;

        drawer.IsOpen = false;

        Assert.NotNull(closed);
        Assert.Equal("d1", closed!.DrawerId);
    }

    [AvaloniaFact]
    public void Closed_Raised_With_Correct_Args_Via_Escape()
    {
        var drawer = new AvDrawer { DrawerId = "d1", IsOpen = true };
        DrawerClosedEventArgs? closed = null;
        drawer.Closed += (_, e) => closed = e;

        drawer.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Source = drawer,
            Key = Key.Escape,
        });

        Assert.NotNull(closed);
        Assert.Equal("d1", closed!.DrawerId);
        Assert.Equal(DrawerCloseReason.Escape, closed.CloseReason);
        Assert.Same(drawer, closed.Source);
    }

    [AvaloniaFact]
    public void Closing_Raised_Before_Close()
    {
        var drawer = new AvDrawer { IsOpen = true };
        DrawerClosingEventArgs? closing = null;
        drawer.Closing += (_, e) => closing = e;

        drawer.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Source = drawer,
            Key = Key.Escape,
        });

        Assert.NotNull(closing);
        Assert.False(closing!.Cancel);
    }

    [AvaloniaFact]
    public void Closing_Cancel_Prevents_Close()
    {
        var drawer = new AvDrawer { IsOpen = true };
        var closed = false;
        drawer.Closing += (_, e) => e.Cancel = true;
        drawer.Closed += (_, _) => closed = true;

        drawer.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Source = drawer,
            Key = Key.Escape,
        });

        Assert.True(drawer.IsOpen);
        Assert.False(closed);
    }
}

/// <summary>
/// AvDrawer 键盘交互测试（Esc）。
/// <para>详细规格：<c>Av.Drawer.md</c> §8。</para>
/// </summary>
[Collection("Avalonia")]
public class AvDrawerKeyboardTests
{
    [AvaloniaFact]
    public void Escape_Closes_When_CloseOnEscape()
    {
        var drawer = new AvDrawer { IsOpen = true };

        drawer.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Source = drawer,
            Key = Key.Escape,
        });

        Assert.False(drawer.IsOpen);
    }

    [AvaloniaFact]
    public void Escape_Does_Not_Close_When_CloseOnEscape_False()
    {
        var drawer = new AvDrawer { IsOpen = true, CloseOnEscape = false };

        drawer.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Source = drawer,
            Key = Key.Escape,
        });

        Assert.True(drawer.IsOpen);
    }

    [AvaloniaFact]
    public void Escape_Does_Not_Close_When_Already_Closed()
    {
        var drawer = new AvDrawer { IsOpen = false };
        var closed = false;
        drawer.Closed += (_, _) => closed = true;

        drawer.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Source = drawer,
            Key = Key.Escape,
        });

        Assert.False(closed);
    }
}

/// <summary>
/// AvDrawer 伪类测试（不涉及模板视觉）。
/// <para>详细规格：<c>Av.Drawer.md</c> §7.1。</para>
/// </summary>
[Collection("Avalonia")]
public class AvDrawerPseudoClassTests
{
    [Theory]
    [InlineData(DrawerPlacement.Left, ":placement-left")]
    [InlineData(DrawerPlacement.Right, ":placement-right")]
    [InlineData(DrawerPlacement.Top, ":placement-top")]
    [InlineData(DrawerPlacement.Bottom, ":placement-bottom")]
    public void Placement_Updates_PseudoClasses(DrawerPlacement placement, string pseudoClass)
    {
        var drawer = new AvDrawer { Placement = placement };
        Assert.Contains(pseudoClass, drawer.Classes);
    }

    [AvaloniaFact]
    public void Placement_Change_Removes_Previous_PseudoClass()
    {
        var drawer = new AvDrawer();
        Assert.Contains(":placement-right", drawer.Classes);

        drawer.Placement = DrawerPlacement.Left;
        Assert.Contains(":placement-left", drawer.Classes);
        Assert.DoesNotContain(":placement-right", drawer.Classes);
    }

    [AvaloniaFact]
    public void Title_Updates_HasTitle_PseudoClasses()
    {
        var drawer = new AvDrawer();
        Assert.Contains(":no-title", drawer.Classes);

        drawer.Title = "标题";
        Assert.Contains(":has-title", drawer.Classes);
        Assert.DoesNotContain(":no-title", drawer.Classes);
    }

    [AvaloniaFact]
    public void ShowCloseButton_Updates_Closable_PseudoClasses()
    {
        var drawer = new AvDrawer();
        Assert.Contains(":closable", drawer.Classes);

        drawer.ShowCloseButton = false;
        Assert.Contains(":not-closable", drawer.Classes);
        Assert.DoesNotContain(":closable", drawer.Classes);
    }

    [AvaloniaFact]
    public void HasMask_Updates_Mask_PseudoClass()
    {
        var drawer = new AvDrawer();
        Assert.Contains(":has-mask", drawer.Classes);

        drawer.HasMask = false;
        Assert.DoesNotContain(":has-mask", drawer.Classes);
    }

    [AvaloniaFact]
    public void IsPush_Updates_Push_PseudoClass()
    {
        var drawer = new AvDrawer();
        Assert.DoesNotContain(":push", drawer.Classes);

        drawer.IsPush = true;
        Assert.Contains(":push", drawer.Classes);
    }
}

/// <summary>
/// AvDrawer Placement → Width/Height 联动测试。
/// <para>详细规格：<c>Av.Drawer.md</c> §11.1 —— Left/Right→Width=Size，Top/Bottom→Height=Size。</para>
/// <para>
/// 注意：该联动仅在 <c>DrawerService.ShowAsync</c> 创建抽屉时一次性设置（DrawerService.cs），
/// AvDrawer 控件自身（AvDrawer.cs）不随 Placement 变化调整 Width/Height。
/// 以下两个用例验证控件级行为，预期与文档存在差距（见根因记录）。
/// </para>
/// </summary>
[Collection("Avalonia")]
public class AvDrawerPlacementSizeTests
{
    [AvaloniaFact]
    public void Placement_Left_Sets_Width_To_Size()
    {
        var drawer = new AvDrawer { Placement = DrawerPlacement.Left };
        Assert.Equal(378, drawer.Width);
    }

    [AvaloniaFact]
    public void Placement_Top_Sets_Height_To_Size()
    {
        var drawer = new AvDrawer { Placement = DrawerPlacement.Top };
        Assert.Equal(378, drawer.Height);
    }
}
