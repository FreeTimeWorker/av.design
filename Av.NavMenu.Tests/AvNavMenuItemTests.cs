using Avalonia;
using Avalonia.Headless.XUnit;
using Av.NavMenu.Controls;
using Av.NavMenu.Enums;
using Av.NavMenu.Models;
using Xunit;

namespace Av.NavMenu.Tests;

/// <summary>
/// AvNavMenuItem 项控件属性与伪类测试（不依赖模板，仅验证状态驱动）。
/// <para>详细规格：<c>Av.NavMenu.md</c> §2（AvNavMenuItem 属性）/ §7.2 伪类映射。</para>
/// </summary>
[Collection("Avalonia")]
public class AvNavMenuItemTests
{
    [AvaloniaFact]
    public void Defaults_All_Properties()
    {
        var item = new AvNavMenuItem();

        Assert.Null(item.Item);
        Assert.Equal(0, item.Depth);
        Assert.False(item.IsOpen);
        Assert.False(item.IsSelected);
        Assert.Equal(NavMenuMode.Inline, item.Mode);
        Assert.False(item.IsContainerCollapsed);
        Assert.Null(item.RowHeight);
        Assert.Null(item.IconSize);
        Assert.Null(item.IndentWidth);
        Assert.Null(item.IconTemplate);
        Assert.Null(item.ItemTemplate);
    }

    [AvaloniaFact]
    public void Pseudo_Leaf_By_Default()
    {
        var item = new AvNavMenuItem();
        Assert.Contains(":leaf", item.Classes);
        Assert.DoesNotContain(":has-children", item.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_HasChildren_When_Item_Has_Children()
    {
        var model = new NavMenuItem("parent", "父", new[] { new NavMenuItem("child", "子") });
        var item = new AvNavMenuItem { Item = model };

        Assert.Contains(":has-children", item.Classes);
        Assert.DoesNotContain(":leaf", item.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_Leaf_When_Item_Has_No_Children()
    {
        var item = new AvNavMenuItem { Item = new NavMenuItem("leaf", "叶子") };

        Assert.Contains(":leaf", item.Classes);
        Assert.DoesNotContain(":has-children", item.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_Selected_Reflects_IsSelected()
    {
        var item = new AvNavMenuItem();
        Assert.DoesNotContain(":selected", item.Classes);

        item.IsSelected = true;
        Assert.Contains(":selected", item.Classes);

        item.IsSelected = false;
        Assert.DoesNotContain(":selected", item.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_Open_Reflects_IsOpen()
    {
        var item = new AvNavMenuItem { Item = new NavMenuItem("p", "父", new[] { new NavMenuItem("c", "子") }) };
        Assert.DoesNotContain(":open", item.Classes);

        item.IsOpen = true;
        Assert.Contains(":open", item.Classes);

        item.IsOpen = false;
        Assert.DoesNotContain(":open", item.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_ContainerCollapsed_Reflects_IsContainerCollapsed()
    {
        var item = new AvNavMenuItem();
        Assert.DoesNotContain(":collapsed", item.Classes);

        item.IsContainerCollapsed = true;
        Assert.Contains(":collapsed", item.Classes);

        item.IsContainerCollapsed = false;
        Assert.DoesNotContain(":collapsed", item.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_Mode_Reflects_Mode()
    {
        var item = new AvNavMenuItem();
        Assert.Contains(":mode-inline", item.Classes);

        item.Mode = NavMenuMode.Vertical;
        Assert.Contains(":mode-vertical", item.Classes);
        Assert.DoesNotContain(":mode-inline", item.Classes);

        item.Mode = NavMenuMode.Inline;
        Assert.Contains(":mode-inline", item.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_Disabled_Reflects_Item_IsDisabled()
    {
        var model = new NavMenuItem("d", "禁用");
        var item = new AvNavMenuItem { Item = model };
        Assert.DoesNotContain(":disabled", item.Classes);

        model.IsDisabled = true; // 模型 INPC → 控件伪类刷新
        Assert.Contains(":disabled", item.Classes);

        model.IsDisabled = false;
        Assert.DoesNotContain(":disabled", item.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_Disabled_Set_At_Construction()
    {
        var item = new AvNavMenuItem { Item = new NavMenuItem("d2", "禁用") { IsDisabled = true } };
        Assert.Contains(":disabled", item.Classes);
    }

    [AvaloniaFact]
    public void Changing_Item_Refreshes_PseudoClasses()
    {
        var item = new AvNavMenuItem();
        Assert.Contains(":leaf", item.Classes);

        item.Item = new NavMenuItem("p", "父", new[] { new NavMenuItem("c", "子") });
        Assert.Contains(":has-children", item.Classes);
        Assert.DoesNotContain(":leaf", item.Classes);

        item.Item = new NavMenuItem("leaf", "叶子");
        Assert.Contains(":leaf", item.Classes);
        Assert.DoesNotContain(":has-children", item.Classes);
    }

    [AvaloniaFact]
    public void Depth_Setter_Persists()
    {
        var item = new AvNavMenuItem { Depth = 2 };
        Assert.Equal(2, item.Depth);
    }

    [AvaloniaFact]
    public void IsSelected_Setter_Persists()
    {
        var item = new AvNavMenuItem { IsSelected = true };
        Assert.True(item.IsSelected);
    }
}
