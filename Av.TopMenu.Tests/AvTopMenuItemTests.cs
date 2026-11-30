using Avalonia;
using Avalonia.Headless.XUnit;
using Av.NavMenu.Models;
using Av.TopMenu.Controls;
using Xunit;

namespace Av.TopMenu.Tests;

/// <summary>
/// AvTopMenuItem 项控件属性与伪类测试（不依赖模板）。
/// <para>详细规格：<c>Av.TopMenu.md</c> §6.2 / §7.2 伪类映射。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTopMenuItemTests
{
    [AvaloniaFact]
    public void Defaults_All_Properties()
    {
        var item = new AvTopMenuItem();

        Assert.Null(item.Item);
        Assert.Equal(0, item.Depth);
        Assert.False(item.IsRoot);
        Assert.False(item.IsOpen);
        Assert.False(item.IsSelected);
        Assert.Null(item.RowHeight);
        Assert.Null(item.IconSize);
    }

    [AvaloniaFact]
    public void Pseudo_Sub_By_Default_And_Root_When_IsRoot()
    {
        var item = new AvTopMenuItem();
        Assert.Contains(":sub", item.Classes);
        Assert.DoesNotContain(":root", item.Classes);

        item.IsRoot = true;
        Assert.Contains(":root", item.Classes);
        Assert.DoesNotContain(":sub", item.Classes);

        item.IsRoot = false;
        Assert.Contains(":sub", item.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_HasChildren_When_Item_Has_Children()
    {
        var model = new NavMenuItem("p", "父", new[] { new NavMenuItem("c", "子") });
        var item = new AvTopMenuItem { Item = model };

        Assert.Contains(":has-children", item.Classes);
        Assert.DoesNotContain(":leaf", item.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_Leaf_When_Item_Has_No_Children()
    {
        var item = new AvTopMenuItem { Item = new NavMenuItem("leaf", "叶子") };

        Assert.Contains(":leaf", item.Classes);
        Assert.DoesNotContain(":has-children", item.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_Selected_Reflects_IsSelected()
    {
        var item = new AvTopMenuItem();
        Assert.DoesNotContain(":selected", item.Classes);

        item.IsSelected = true;
        Assert.Contains(":selected", item.Classes);

        item.IsSelected = false;
        Assert.DoesNotContain(":selected", item.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_Open_Reflects_IsOpen()
    {
        var item = new AvTopMenuItem { Item = new NavMenuItem("p", "父", new[] { new NavMenuItem("c", "子") }) };
        Assert.DoesNotContain(":open", item.Classes);

        item.IsOpen = true;
        Assert.Contains(":open", item.Classes);

        item.IsOpen = false;
        Assert.DoesNotContain(":open", item.Classes);
    }

    [AvaloniaFact]
    public void Pseudo_Disabled_Reflects_Item_IsDisabled()
    {
        var model = new NavMenuItem("d", "禁用");
        var item = new AvTopMenuItem { Item = model };
        Assert.DoesNotContain(":disabled", item.Classes);

        model.IsDisabled = true; // 模型 INPC → 控件伪类刷新
        Assert.Contains(":disabled", item.Classes);

        model.IsDisabled = false;
        Assert.DoesNotContain(":disabled", item.Classes);
    }

    [AvaloniaFact]
    public void Changing_Item_Refreshes_PseudoClasses()
    {
        var item = new AvTopMenuItem();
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
        var item = new AvTopMenuItem { Depth = 2 };
        Assert.Equal(2, item.Depth);
    }
}
