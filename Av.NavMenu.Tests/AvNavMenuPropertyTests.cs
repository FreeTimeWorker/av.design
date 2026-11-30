using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Av.NavMenu.Controls;
using Av.NavMenu.Enums;
using Av.NavMenu.Models;
using Xunit;

namespace Av.NavMenu.Tests;

/// <summary>
/// AvNavMenu 属性默认值 + 伪类 + 折叠宽度管理测试。
/// <para>详细规格：<c>Av.NavMenu.md</c> §2 / §7.1 / §13.3。实例化不依赖模板（无模板时 OnApplyTemplate 不执行）。</para>
/// </summary>
[Collection("Avalonia")]
public class AvNavMenuPropertyTests
{
    [AvaloniaFact]
    public void Defaults_All_Properties()
    {
        var menu = new AvNavMenu();

        Assert.Null(menu.ItemsSource);
        Assert.Null(menu.SelectedKey);
        Assert.Null(menu.OpenKeys);
        Assert.False(menu.IsCollapsed);
        Assert.Equal(NavMenuMode.Inline, menu.Mode);
        Assert.Equal(NavigationThemeMode.Auto, menu.ThemeMode);
        Assert.Equal(64, menu.CollapsedWidth);
        Assert.Null(menu.ItemHeight);
        Assert.Null(menu.IconSize);
        Assert.Equal(20, menu.IndentWidth);
        Assert.True(menu.AutoExpandParent);
        Assert.Null(menu.Header);
        Assert.True(menu.ShowCollapseToggle);
        Assert.Null(menu.ItemTemplate);
        Assert.Null(menu.IconTemplate);
        Assert.False(menu.HasItems);
        Assert.Null(menu.SelectedItem);
    }

    [AvaloniaFact]
    public void Width_Defaults_To_Token_240()
    {
        var menu = new AvNavMenu();
        Assert.Equal(240, menu.Width);
    }

    [AvaloniaFact]
    public void IsCollapsed_Switches_Width_To_CollapsedWidth_And_Back()
    {
        var menu = new AvNavMenu();
        Assert.Equal(240, menu.Width);

        menu.IsCollapsed = true;
        Assert.Equal(64, menu.Width);

        menu.IsCollapsed = false;
        Assert.Equal(240, menu.Width);
    }

    [AvaloniaFact]
    public void User_Explicit_Width_Wins_Over_CollapsedWidth()
    {
        var menu = new AvNavMenu { Width = 300 };
        Assert.Equal(300, menu.Width);

        menu.IsCollapsed = true;
        Assert.Equal(300, menu.Width); // 用户显式设置 Width 后折叠态以用户为准（§13.3 / Q8）

        menu.IsCollapsed = false;
        Assert.Equal(300, menu.Width);
    }

    [AvaloniaFact]
    public void CollapsedWidth_Property_Is_Configurable()
    {
        var menu = new AvNavMenu { CollapsedWidth = 80 };
        menu.IsCollapsed = true;

        Assert.Equal(80, menu.Width);
    }

    [AvaloniaFact]
    public void HasItems_False_When_No_ItemsSource()
    {
        var menu = new AvNavMenu();
        Assert.False(menu.HasItems);
    }

    [AvaloniaFact]
    public void HasItems_True_When_Items_Provided()
    {
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        Assert.True(menu.HasItems);
    }

    [AvaloniaFact]
    public void HasItems_False_When_ItemsSource_Empty()
    {
        var menu = new AvNavMenu { ItemsSource = new List<IHierarchicalMenuItem>() };
        Assert.False(menu.HasItems);
    }

    [AvaloniaFact]
    public void HasItems_False_When_All_Items_Invisible()
    {
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("a", "A") { IsVisible = false },
            new NavMenuItem("b", "B", new[] { new NavMenuItem("b1", "B1") }) { IsVisible = false },
        };
        var menu = new AvNavMenu { ItemsSource = items };
        Assert.False(menu.HasItems);
    }

    [AvaloniaFact]
    public void HasItems_Becomes_False_When_ItemsSource_Cleared()
    {
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        Assert.True(menu.HasItems);

        menu.ItemsSource = null;
        Assert.False(menu.HasItems);
    }

    [AvaloniaFact]
    public void Pseudo_Mode_Inline_By_Default()
    {
        var menu = new AvNavMenu();
        Assert.Contains(":mode-inline", menu.Classes);
        Assert.DoesNotContain(":mode-vertical", menu.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_Mode_Vertical_Switches_Classes()
    {
        var menu = new AvNavMenu { Mode = NavMenuMode.Vertical };

        Assert.Contains(":mode-vertical", menu.Classes);
        Assert.DoesNotContain(":mode-inline", menu.Classes);

        menu.Mode = NavMenuMode.Inline;
        Assert.Contains(":mode-inline", menu.Classes);
        Assert.DoesNotContain(":mode-vertical", menu.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_Collapsed_Reflects_IsCollapsed()
    {
        var menu = new AvNavMenu();
        Assert.DoesNotContain(":collapsed", menu.Classes);

        menu.IsCollapsed = true;
        Assert.Contains(":collapsed", menu.Classes);

        menu.IsCollapsed = false;
        Assert.DoesNotContain(":collapsed", menu.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_HasHeader_Reflects_Header()
    {
        var menu = new AvNavMenu();
        Assert.DoesNotContain(":has-header", menu.Classes);

        menu.Header = "Logo";
        Assert.Contains(":has-header", menu.Classes);

        menu.Header = null;
        Assert.DoesNotContain(":has-header", menu.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_ShowCollapseToggle_Reflects_Property()
    {
        var menu = new AvNavMenu();
        Assert.Contains(":show-collapse-toggle", menu.Classes);

        menu.ShowCollapseToggle = false;
        Assert.DoesNotContain(":show-collapse-toggle", menu.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_HasItems_Reflects_ItemsSource()
    {
        var menu = new AvNavMenu();
        Assert.DoesNotContain(":has-items", menu.Classes);

        menu.ItemsSource = TestMenuData.BuildThreeLevel();
        Assert.Contains(":has-items", menu.Classes);

        menu.ItemsSource = null;
        Assert.DoesNotContain(":has-items", menu.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_ThemeMode_Light_Sets_ThemeLight()
    {
        var menu = new AvNavMenu { ThemeMode = NavigationThemeMode.Light };

        Assert.Contains(":theme-light", menu.Classes);
        Assert.DoesNotContain(":theme-dark", menu.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_ThemeMode_Dark_Sets_ThemeDark()
    {
        var menu = new AvNavMenu { ThemeMode = NavigationThemeMode.Dark };

        Assert.Contains(":theme-dark", menu.Classes);
        Assert.DoesNotContain(":theme-light", menu.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_ThemeMode_Auto_Resolves_To_One_Variant()
    {
        var menu = new AvNavMenu(); // Auto

        // Auto 模式必须解析出恰好一个明暗伪类（亮暗取决于全局变体，headless 下通常为 Light）
        Assert.True(menu.Classes.Contains(":theme-light") || menu.Classes.Contains(":theme-dark"));
        Assert.True(menu.Classes.Contains(":theme-light") != menu.Classes.Contains(":theme-dark"));

        menu.ThemeMode = NavigationThemeMode.Light;
        Assert.Contains(":theme-light", menu.Classes);
        Assert.DoesNotContain(":theme-dark", menu.Classes);

        menu.ThemeMode = NavigationThemeMode.Auto;
        Assert.True(menu.Classes.Contains(":theme-light") || menu.Classes.Contains(":theme-dark"));
    }

    [AvaloniaFact]
    public void MenuCollapsedChanged_Raised_On_IsCollapsed_Toggle()
    {
        var menu = new AvNavMenu();
        var count = 0;
        menu.MenuCollapsedChanged += (_, _) => count++;

        menu.IsCollapsed = true;
        Assert.Equal(1, count);

        menu.IsCollapsed = false;
        Assert.Equal(2, count);
    }

    [AvaloniaFact]
    public void MenuCollapsedChanged_Not_Raised_When_Value_Unchanged()
    {
        var menu = new AvNavMenu { IsCollapsed = true };
        var count = 0;
        menu.MenuCollapsedChanged += (_, _) => count++;

        menu.IsCollapsed = true; // 同值不触发

        Assert.Equal(0, count);
    }
}
