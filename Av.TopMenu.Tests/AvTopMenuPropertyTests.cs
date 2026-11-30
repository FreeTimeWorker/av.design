using Avalonia;
using Avalonia.Headless.XUnit;
using Av.NavMenu.Enums;
using Av.NavMenu.Models;
using Av.TopMenu.Controls;
using Av.TopMenu.Enums;
using Xunit;

namespace Av.TopMenu.Tests;

/// <summary>
/// AvTopMenu 属性默认值 + 伪类测试。
/// <para>详细规格：<c>Av.TopMenu.md</c> §2 / §7.1。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTopMenuPropertyTests
{
    [AvaloniaFact]
    public void Defaults_All_Properties()
    {
        var menu = new AvTopMenu();

        Assert.Null(menu.ItemsSource);
        Assert.Null(menu.SelectedKey);
        Assert.Null(menu.OpenKeys);
        Assert.Equal(NavigationThemeMode.Auto, menu.ThemeMode);
        Assert.Equal(TopMenuTrigger.Hover, menu.Trigger);
        Assert.True(menu.AutoExpandParent);
        Assert.False(menu.HasItems);
        Assert.Null(menu.SelectedItem);
    }

    [AvaloniaFact]
    public void HasItems_False_When_No_ItemsSource()
    {
        var menu = new AvTopMenu();
        Assert.False(menu.HasItems);
    }

    [AvaloniaFact]
    public void HasItems_True_When_Items_Provided()
    {
        var menu = new AvTopMenu { ItemsSource = TestTopMenuData.BuildThreeLevel() };
        Assert.True(menu.HasItems);
    }

    [AvaloniaFact]
    public void HasItems_False_When_ItemsSource_Empty()
    {
        var menu = new AvTopMenu { ItemsSource = new List<IHierarchicalMenuItem>() };
        Assert.False(menu.HasItems);
    }

    [AvaloniaFact]
    public void HasItems_False_When_All_Roots_Invisible()
    {
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("a", "A") { IsVisible = false },
            new NavMenuItem("b", "B") { IsVisible = false },
        };
        var menu = new AvTopMenu { ItemsSource = items };
        Assert.False(menu.HasItems);
    }

    [AvaloniaFact]
    public void Pseudo_Trigger_Hover_By_Default()
    {
        var menu = new AvTopMenu();
        Assert.Contains(":trigger-hover", menu.Classes);
        Assert.DoesNotContain(":trigger-click", menu.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_Trigger_Click_Switches_Classes()
    {
        var menu = new AvTopMenu { Trigger = TopMenuTrigger.Click };

        Assert.Contains(":trigger-click", menu.Classes);
        Assert.DoesNotContain(":trigger-hover", menu.Classes);

        menu.Trigger = TopMenuTrigger.Hover;
        Assert.Contains(":trigger-hover", menu.Classes);
        Assert.DoesNotContain(":trigger-click", menu.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_ThemeMode_Light_Sets_ThemeLight()
    {
        var menu = new AvTopMenu { ThemeMode = NavigationThemeMode.Light };

        Assert.Contains(":theme-light", menu.Classes);
        Assert.DoesNotContain(":theme-dark", menu.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_ThemeMode_Dark_Sets_ThemeDark()
    {
        var menu = new AvTopMenu { ThemeMode = NavigationThemeMode.Dark };

        Assert.Contains(":theme-dark", menu.Classes);
        Assert.DoesNotContain(":theme-light", menu.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_ThemeMode_Auto_Resolves_To_One_Variant()
    {
        var menu = new AvTopMenu(); // Auto

        Assert.True(menu.Classes.Contains(":theme-light") || menu.Classes.Contains(":theme-dark"));
        Assert.True(menu.Classes.Contains(":theme-light") != menu.Classes.Contains(":theme-dark"));

        menu.ThemeMode = NavigationThemeMode.Light;
        Assert.Contains(":theme-light", menu.Classes);

        menu.ThemeMode = NavigationThemeMode.Auto;
        Assert.True(menu.Classes.Contains(":theme-light") || menu.Classes.Contains(":theme-dark"));
    }

    [AvaloniaFact]
    public void Pseudo_HasItems_Reflects_ItemsSource()
    {
        var menu = new AvTopMenu();
        Assert.DoesNotContain(":has-items", menu.Classes);

        menu.ItemsSource = TestTopMenuData.BuildThreeLevel();
        Assert.Contains(":has-items", menu.Classes);

        menu.ItemsSource = null;
        Assert.DoesNotContain(":has-items", menu.Classes);
    }
}
