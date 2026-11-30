using Avalonia;
using Avalonia.Headless.XUnit;
using Av.Tabs.Controls;
using Av.Tabs.Enums;
using Xunit;

namespace Av.Tabs.Tests;

/// <summary>
/// AvTabs 位置 / 变体 / 尺寸伪类测试（Av.Tabs.md §7.1）。
/// <para>伪类由 UpdatePseudoClasses 在构造与属性变化时维护，纯逻辑断言。</para>
/// </summary>
public class AvTabsPseudoClassTests
{
    [Fact]
    public void Default_Pseudo_Classes_Are_Top_Line_MD()
    {
        var tabs = new AvTabs();
        Assert.Contains(":position-top", tabs.Classes);
        Assert.Contains(":variant-line", tabs.Classes);
        Assert.Contains(":size-md", tabs.Classes);
    }

    [Fact]
    public void Position_Changes_Update_Pseudo_Classes_Uniquely()
    {
        var tabs = new AvTabs();

        tabs.Position = TabsPosition.Right;
        Assert.Contains(":position-right", tabs.Classes);
        Assert.DoesNotContain(":position-top", tabs.Classes);

        tabs.Position = TabsPosition.Bottom;
        Assert.Contains(":position-bottom", tabs.Classes);
        Assert.DoesNotContain(":position-right", tabs.Classes);

        tabs.Position = TabsPosition.Left;
        Assert.Contains(":position-left", tabs.Classes);
        Assert.DoesNotContain(":position-bottom", tabs.Classes);

        tabs.Position = TabsPosition.Top;
        Assert.Contains(":position-top", tabs.Classes);
        Assert.DoesNotContain(":position-left", tabs.Classes);
    }

    [Fact]
    public void Variant_Changes_Update_Pseudo_Classes_Uniquely()
    {
        var tabs = new AvTabs();

        tabs.Variant = TabsVariant.Card;
        Assert.Contains(":variant-card", tabs.Classes);
        Assert.DoesNotContain(":variant-line", tabs.Classes);

        tabs.Variant = TabsVariant.Segment;
        Assert.Contains(":variant-segment", tabs.Classes);
        Assert.DoesNotContain(":variant-card", tabs.Classes);

        tabs.Variant = TabsVariant.Line;
        Assert.Contains(":variant-line", tabs.Classes);
        Assert.DoesNotContain(":variant-segment", tabs.Classes);
    }

    [Fact]
    public void Size_Changes_Update_Pseudo_Classes_Uniquely()
    {
        var tabs = new AvTabs();

        tabs.Size = TabsSize.SM;
        Assert.Contains(":size-sm", tabs.Classes);
        Assert.DoesNotContain(":size-md", tabs.Classes);

        tabs.Size = TabsSize.LG;
        Assert.Contains(":size-lg", tabs.Classes);
        Assert.DoesNotContain(":size-sm", tabs.Classes);

        tabs.Size = TabsSize.MD;
        Assert.Contains(":size-md", tabs.Classes);
        Assert.DoesNotContain(":size-lg", tabs.Classes);
    }

    [Fact]
    public void Selection_Changes_Do_Not_Touch_Visual_Pseudo_Classes()
    {
        // Av.Tabs.md §7.1：SelectedIndex / ItemsSource 变更不触发本组伪类
        var tabs = new AvTabs { ItemsSource = new[] { "A", "B" } };
        tabs.SelectedIndex = 1;
        Assert.Contains(":position-top", tabs.Classes);
        Assert.Contains(":variant-line", tabs.Classes);
        Assert.Contains(":size-md", tabs.Classes);
    }
}
