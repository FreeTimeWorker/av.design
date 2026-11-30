using Avalonia.Headless.XUnit;
using Av.Dropdown.Controls;
using Av.Dropdown.Models;
using Xunit;

namespace Av.Dropdown.Tests;

/// <summary>
/// AvMenuItem 属性/派生属性/伪类测试（Av.Dropdown.md §2.4 / §2.5 / §7.2）。
/// </summary>
[Collection("Avalonia")]
public class AvMenuItemTests
{
    [AvaloniaFact]
    public void Defaults_Are_As_Documented()
    {
        var mi = new AvMenuItem();
        Assert.Null(mi.Header);
        Assert.Null(mi.Icon);
        Assert.Null(mi.Command);
        Assert.Null(mi.CommandParameter);
        Assert.Null(mi.IsChecked);
        Assert.False(mi.IsSeparator);
        Assert.Null(mi.InputGestureText);
        Assert.Null(mi.ItemsSource);
        Assert.Null(mi.ItemTemplate);
        Assert.Null(mi.GroupName);
        Assert.False(mi.IsHighlighted);
        Assert.False(mi.HasItems);
        Assert.False(mi.IsSubMenu);
    }

    [AvaloniaFact]
    public void IsChecked_ThreeState_Toggles_PseudoClasses()
    {
        var mi = new AvMenuItem();

        // null = 未定义
        Assert.Contains(":indeterminate", mi.Classes);
        Assert.DoesNotContain(":checked", mi.Classes);
        Assert.DoesNotContain(":unchecked", mi.Classes);

        mi.IsChecked = true;
        Assert.Contains(":checked", mi.Classes);
        Assert.DoesNotContain(":indeterminate", mi.Classes);
        Assert.DoesNotContain(":unchecked", mi.Classes);

        mi.IsChecked = false;
        Assert.Contains(":unchecked", mi.Classes);
        Assert.DoesNotContain(":checked", mi.Classes);

        mi.IsChecked = null;
        Assert.Contains(":indeterminate", mi.Classes);
        Assert.DoesNotContain(":unchecked", mi.Classes);
    }

    [AvaloniaFact]
    public void HasItems_And_IsSubMenu_Derive_From_ItemsSource()
    {
        var mi = new AvMenuItem();
        Assert.False(mi.HasItems);
        Assert.False(mi.IsSubMenu);

        mi.ItemsSource = new object[] { new TestMenuItem() };
        Assert.True(mi.HasItems);
        Assert.True(mi.IsSubMenu);
        Assert.Contains(":submenu", mi.Classes);

        mi.ItemsSource = Array.Empty<object>();
        Assert.False(mi.HasItems);
        Assert.False(mi.IsSubMenu);
        Assert.DoesNotContain(":submenu", mi.Classes);
    }

    [AvaloniaFact]
    public void IsSeparator_Updates_Separator_PseudoClass()
    {
        var mi = new AvMenuItem();
        Assert.DoesNotContain(":separator", mi.Classes);
        mi.IsSeparator = true;
        Assert.Contains(":separator", mi.Classes);
    }

    [AvaloniaFact]
    public void IsEnabled_False_Sets_Disabled_PseudoClass()
    {
        var mi = new AvMenuItem();
        Assert.DoesNotContain(":disabled", mi.Classes);
        mi.IsEnabled = false;
        Assert.Contains(":disabled", mi.Classes);
    }

    [AvaloniaFact]
    public void Implements_IMenuItem_Contract()
    {
        var cmd = new RecordingCommand();
        var mi = new AvMenuItem
        {
            Header = "标题",
            Icon = "图标",
            Command = cmd,
            CommandParameter = 42,
            IsChecked = true,
            InputGestureText = "Ctrl+O",
            GroupName = "G",
        };

        IMenuItem contract = mi;
        Assert.Equal("标题", contract.Header);
        Assert.Equal("图标", contract.Icon);
        Assert.Same(cmd, contract.Command);
        Assert.Equal(42, contract.CommandParameter);
        Assert.True(contract.IsEnabled);
        Assert.False(contract.IsSeparator);
        Assert.True(contract.IsChecked);
        Assert.Equal("Ctrl+O", contract.InputGestureText);
        Assert.Equal("G", contract.GroupName);
        Assert.Null(contract.Children);
    }

    [AvaloniaFact]
    public void Children_Exposes_ItemsSource_As_IMenuItem_Enumerable()
    {
        var mi = new AvMenuItem { ItemsSource = new IMenuItem[] { new TestMenuItem() } };
        Assert.Single(((IMenuItem)mi).Children!);
    }

    [AvaloniaFact]
    public void Properties_Are_Settable()
    {
        var cmd = new RecordingCommand();
        var mi = new AvMenuItem
        {
            Header = "打开",
            Icon = "folder",
            Command = cmd,
            CommandParameter = "p",
            InputGestureText = "Ctrl+O",
            GroupName = "文件",
            IsChecked = false,
            IsSeparator = false,
        };
        Assert.Equal("打开", mi.Header);
        Assert.Equal("folder", mi.Icon);
        Assert.Same(cmd, mi.Command);
        Assert.Equal("p", mi.CommandParameter);
        Assert.Equal("Ctrl+O", mi.InputGestureText);
        Assert.Equal("文件", mi.GroupName);
        Assert.False(mi.IsChecked);
    }
}

/// <summary>
/// AvSubMenu 属性/事件/派生属性测试（Av.Dropdown.md §2.7 / §4.3 / §7.3）。
/// </summary>
[Collection("Avalonia")]
public class AvSubMenuTests
{
    [AvaloniaFact]
    public void Defaults_Are_As_Documented()
    {
        var sm = new AvSubMenu();
        Assert.False(sm.IsOpen);
        Assert.False(sm.IsHighlighted);
        Assert.False(sm.HasItems);
        Assert.False(sm.Focusable);
        Assert.False(sm.IsTabStop);
        Assert.Contains(":closed", sm.Classes);
        Assert.DoesNotContain(":open", sm.Classes);
    }

    [AvaloniaFact]
    public void IsOpen_Raises_Opened_Then_Closed_Events()
    {
        var sm = new AvSubMenu();
        int opened = 0, closed = 0;
        sm.Opened += (_, _) => opened++;
        sm.Closed += (_, _) => closed++;

        sm.IsOpen = true;
        Assert.Equal(1, opened);
        Assert.Equal(0, closed);
        Assert.Contains(":open", sm.Classes);
        Assert.DoesNotContain(":closed", sm.Classes);

        sm.IsOpen = true; // 同值不触发
        Assert.Equal(1, opened);

        sm.IsOpen = false;
        Assert.Equal(1, closed);
        Assert.Contains(":closed", sm.Classes);
        Assert.DoesNotContain(":open", sm.Classes);
    }

    [AvaloniaFact]
    public void HasItems_Derives_From_ItemsSource()
    {
        var sm = new AvSubMenu();
        Assert.False(sm.HasItems);

        sm.ItemsSource = new object[] { new TestMenuItem() };
        Assert.True(sm.HasItems);

        sm.ItemsSource = Array.Empty<object>();
        Assert.False(sm.HasItems);
    }

    [AvaloniaFact]
    public void Header_And_ItemsSource_Are_Settable()
    {
        var sm = new AvSubMenu { Header = "导出" };
        Assert.Equal("导出", sm.Header);
        Assert.True(sm.HasItems == false);
    }
}

/// <summary>
/// AvMenuSeparator 契约测试（Av.Dropdown.md §2.6）。
/// </summary>
[Collection("Avalonia")]
public class AvMenuSeparatorTests
{
    [AvaloniaFact]
    public void Not_Interactive_By_Default()
    {
        var sep = new AvMenuSeparator();
        Assert.False(sep.IsEnabled);
        Assert.False(sep.Focusable);
        Assert.False(sep.IsHitTestVisible);
    }

    [AvaloniaFact]
    public void Implements_IMenuItem_As_Separator()
    {
        IMenuItem contract = new AvMenuSeparator();
        Assert.True(contract.IsSeparator);
        Assert.False(contract.IsEnabled);
        Assert.Null(contract.Header);
        Assert.Null(contract.Icon);
        Assert.Null(contract.Command);
        Assert.Null(contract.CommandParameter);
        Assert.Null(contract.IsChecked);
        Assert.Null(contract.InputGestureText);
        Assert.Null(contract.GroupName);
        Assert.Null(contract.Children);
    }
}
