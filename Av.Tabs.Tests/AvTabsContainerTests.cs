using Avalonia.Automation;
using Avalonia.Headless.XUnit;
using Av.Tabs.Controls;
using Av.Tabs.Enums;
using Xunit;

namespace Av.Tabs.Tests;

/// <summary>
/// AvTabs ItemsSource 映射与项容器状态测试（Av.Tabs.md §13.1 / §17 用例 5~8、13）。
/// <para>需容器生成 → 挂载最小模板 + Window 布局（TabsTestHost）。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTabsContainerTests
{
    private sealed class HeaderItem
    {
        public string? Name { get; set; }

        public override string ToString() => "FALLBACK";
    }

    [AvaloniaFact]
    public void String_Items_Map_Header_And_Content()
    {
        // Av.Tabs.md §13.1：string → Header = Content = 字符串
        var (tabs, _) = TabsTestHost.Host(itemsSource: new[] { "A", "B" });

        var item0 = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(0));
        var item1 = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(1));
        Assert.Equal("A", item0.Header);
        Assert.Equal("A", item0.Content);
        Assert.Equal("B", item1.Header);
        Assert.Equal("B", item1.Content);
    }

    [AvaloniaFact]
    public void Object_Items_Map_HeaderPath()
    {
        // Av.Tabs.md §13.1：对象 + HeaderPath 反射 → Header = 属性值，Content = 对象本身
        var data = new HeaderItem { Name = "X" };
        var (tabs, _) = TabsTestHost.Host(
            configure: t => t.HeaderPath = "Name",
            itemsSource: new object[] { data });

        var item = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(0));
        Assert.Equal("X", item.Header);
        Assert.Same(data, item.Content);
    }

    [AvaloniaFact]
    public void Object_Without_HeaderPath_Falls_Back_To_ToString()
    {
        // Av.Tabs.md §13.1：无 HeaderPath → Header = ToString()
        var data = new HeaderItem { Name = "Ignored" };
        var (tabs, _) = TabsTestHost.Host(itemsSource: new object[] { data });

        var item = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(0));
        Assert.Equal("FALLBACK", item.Header);
        Assert.Same(data, item.Content);
    }

    [AvaloniaFact]
    public void AvTabItem_Items_Are_Used_Directly()
    {
        // Av.Tabs.md §13.1：AvTabItem 项自身即容器，属性保留
        var declared = new AvTabItem { Header = "H", Icon = "icon", IsClosable = false, Content = "C" };
        var (tabs, _) = TabsTestHost.Host(
            configure: t => t.Closable = true,
            itemsSource: new object[] { declared, "B" });

        Assert.Same(declared, tabs.ContainerFromIndex(0));
        Assert.Equal("H", declared.Header);
        Assert.Equal("icon", declared.Icon);
        Assert.False(declared.IsClosable);
        Assert.Equal("C", declared.Content);
        // 容器即项本身，不重复生成
        Assert.Equal(2, tabs.Items.Count);
    }

    [AvaloniaFact]
    public void Null_Item_Does_Not_Produce_Visible_Tab()
    {
        // Av.Tabs.md §13.1：null 项跳过（不生成可见容器）
        var (tabs, _) = TabsTestHost.Host(itemsSource: new object?[] { null, "B" });

        // null 项要么不生成容器，要么生成但不可见——均满足"不产生可见标签"
        if (tabs.ContainerFromIndex(0) is { } nullContainer)
        {
            Assert.False(nullContainer.IsVisible);
        }
        var visible = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(1));
        Assert.True(visible.IsVisible);
        Assert.Equal("B", visible.Header);
    }

    [AvaloniaFact]
    public void Selected_Item_Only_Has_Selected_PseudoClass()
    {
        var (tabs, _) = TabsTestHost.Host(
            configure: t => t.SelectedIndex = 1,
            itemsSource: new[] { "A", "B", "C" });

        var item0 = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(0));
        var item1 = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(1));
        var item2 = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(2));

        Assert.False(item0.IsSelected);
        Assert.True(item1.IsSelected);
        Assert.False(item2.IsSelected);
        Assert.DoesNotContain(":selected", item0.Classes);
        Assert.Contains(":selected", item1.Classes);
        Assert.DoesNotContain(":selected", item2.Classes);

        // 切换选中 → 伪类跟随
        tabs.SelectedIndex = 2;
        Assert.False(item1.IsSelected);
        Assert.True(item2.IsSelected);
    }

    [AvaloniaFact]
    public void Item_Variant_Size_Pseudo_Classes_Follow_Tabs()
    {
        // Av.Tabs.md §6.2：变体/尺寸由 AvTabs 注入到各项
        var (tabs, _) = TabsTestHost.Host(itemsSource: new[] { "A", "B" });
        var item = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(0));

        Assert.Contains(":variant-line", item.Classes);
        Assert.Contains(":size-md", item.Classes);

        tabs.Variant = TabsVariant.Segment;
        Assert.Contains(":variant-segment", item.Classes);
        Assert.DoesNotContain(":variant-line", item.Classes);

        tabs.Size = TabsSize.LG;
        Assert.Contains(":size-lg", item.Classes);
        Assert.DoesNotContain(":size-md", item.Classes);
    }

    [AvaloniaFact]
    public void Closable_PseudoClass_Follows_EffectiveClosable()
    {
        // Av.Tabs.md §13.3：有效可关闭 = Closable && IsClosable && !IsDisabled
        var (tabs, _) = TabsTestHost.Host(itemsSource: new[] { "A", "B" });
        var item0 = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(0));

        // 默认 Closable=false → 无 :closable
        Assert.DoesNotContain(":closable", item0.Classes);

        tabs.Closable = true;
        Assert.Contains(":closable", item0.Classes);

        item0.IsClosable = false;
        Assert.DoesNotContain(":closable", item0.Classes);

        item0.IsClosable = true;
        item0.IsDisabled = true;
        Assert.DoesNotContain(":closable", item0.Classes);

        item0.IsDisabled = false;
        Assert.Contains(":closable", item0.Classes);
    }

    [AvaloniaFact]
    public void Disabled_Item_Gets_Disabled_PseudoClass()
    {
        var (tabs, _) = TabsTestHost.Host(itemsSource: new[] { "A", "B" });
        var item0 = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(0));

        item0.IsDisabled = true;
        Assert.Contains(":disabled", item0.Classes);
    }

    [AvaloniaFact]
    public void Item_Automation_Name_Is_Header_Text()
    {
        // Av.Tabs.md §15.1：AutomationProperties.Name = Header 文本
        var (tabs, _) = TabsTestHost.Host(itemsSource: new[] { "A", "B" });
        var item0 = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(0));
        Assert.Equal("A", AutomationProperties.GetName(item0));
    }
}
