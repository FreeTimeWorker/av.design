using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Av.Tabs.Controls;
using Av.Tabs.Enums;
using Xunit;

namespace Av.Tabs.Tests;

/// <summary>
/// AvTabs 属性默认值与选中同步逻辑测试（Av.Tabs.md §17 用例 1~4 / §13.2）。
/// <para>纯逻辑用例（无模板/无窗口，容器不生成不影响 Items 逻辑集合与属性联动）。</para>
/// </summary>
public class AvTabsDefaultsTests
{
    [Fact]
    public void Defaults_Are_As_Specified()
    {
        // Av.Tabs.md §2.1：全部 11 个属性的默认值
        var tabs = new AvTabs();

        Assert.Null(tabs.ItemsSource);
        Assert.Null(tabs.HeaderPath);
        Assert.Equal(-1, tabs.SelectedIndex);
        Assert.Null(tabs.SelectedItem);
        Assert.Equal(TabsPosition.Top, tabs.Position);
        Assert.Equal(TabsVariant.Line, tabs.Variant);
        Assert.False(tabs.Closable);
        Assert.False(tabs.AddButton);
        Assert.False(tabs.LazyLoad);
        Assert.False(tabs.IsScrollable);
        Assert.Equal(TabsSize.MD, tabs.Size);
    }

    [Fact]
    public void SelectedIndex_Is_TwoWay_Bindable()
    {
        // Av.Tabs.md §2.1：SelectedIndex 默认绑定模式 TwoWay
        var metadata = AvTabs.SelectedIndexProperty.GetMetadata(typeof(AvTabs));
        Assert.Equal(BindingMode.TwoWay, metadata.DefaultBindingMode);
    }

    [Fact]
    public void SelectedIndex_Setting_Syncs_SelectedItem()
    {
        var tabs = new AvTabs { ItemsSource = new[] { "A", "B", "C" } };
        tabs.SelectedIndex = 2;
        Assert.Equal(2, tabs.SelectedIndex);
        Assert.Equal("C", tabs.SelectedItem);
    }

    [Fact]
    public void SelectedItem_Setter_Writes_Index_Back()
    {
        // Av.Tabs.md §13.2：设置 SelectedItem → 反查 Items 索引 → 写回 SelectedIndex
        var tabs = new AvTabs { ItemsSource = new[] { "A", "B", "C" } };
        tabs.SelectedItem = "B";
        Assert.Equal(1, tabs.SelectedIndex);
    }

    [Fact]
    public void SelectedItem_Setter_Not_Found_Resets_To_MinusOne()
    {
        var tabs = new AvTabs { ItemsSource = new[] { "A", "B", "C" } };
        tabs.SelectedIndex = 1;
        tabs.SelectedItem = "not-in-list";
        Assert.Equal(-1, tabs.SelectedIndex);
        Assert.Null(tabs.SelectedItem);
    }

    [Fact]
    public void SelectedIndex_Out_Of_Range_High_Rolls_Back()
    {
        // Av.Tabs.md §13.2：越界值忽略（回滚），不抛异常
        var tabs = new AvTabs { ItemsSource = new[] { "A", "B", "C" }, SelectedIndex = 1 };
        tabs.SelectedIndex = 99;
        Assert.Equal(1, tabs.SelectedIndex); // 回滚到原值
    }

    [Fact]
    public void SelectedIndex_Out_Of_Range_Low_Rolls_Back()
    {
        var tabs = new AvTabs { ItemsSource = new[] { "A", "B", "C" }, SelectedIndex = 1 };
        tabs.SelectedIndex = -5;
        Assert.Equal(1, tabs.SelectedIndex);
    }

    [Fact]
    public void SelectedIndex_MinusOne_Means_No_Selection()
    {
        var tabs = new AvTabs { ItemsSource = new[] { "A", "B", "C" } };
        Assert.Equal(-1, tabs.SelectedIndex);
        Assert.Null(tabs.SelectedItem);

        tabs.SelectedIndex = -1;
        Assert.Null(tabs.SelectedItem);
    }

    [Fact]
    public void ItemsSource_Replacement_Keeps_Index_In_Range()
    {
        // Av.Tabs.md §17 用例 9：换新集合 → SelectedIndex 保持原值（范围内）
        var tabs = new AvTabs { ItemsSource = new[] { "A", "B", "C" }, SelectedIndex = 1 };
        tabs.ItemsSource = new[] { "X", "Y" };
        Assert.Equal(1, tabs.SelectedIndex);
        Assert.Equal("Y", tabs.SelectedItem);
    }

    [Fact]
    public void ItemsSource_Replacement_Clamps_To_Last_When_Shrunk()
    {
        var tabs = new AvTabs { ItemsSource = new[] { "A", "B", "C" }, SelectedIndex = 2 };
        tabs.ItemsSource = new[] { "X" };
        Assert.Equal(0, tabs.SelectedIndex); // 越界 → 钳制到 Count - 1
        Assert.Equal("X", tabs.SelectedItem);
    }

    [Fact]
    public void ItemsSource_Replacement_With_Empty_Resets_Selection()
    {
        var tabs = new AvTabs { ItemsSource = new[] { "A", "B", "C" }, SelectedIndex = 1 };
        tabs.ItemsSource = Array.Empty<string>();
        Assert.Equal(-1, tabs.SelectedIndex);
        Assert.Null(tabs.SelectedItem);
    }

    [Fact]
    public void ItemsSource_Replacement_With_Same_Index_New_Item_Raises_SelectionChanged()
    {
        // 同索引换对象：刷新派生 SelectedItem 并补发 SelectionChanged（Av.Tabs.md §13.2）
        var tabs = new AvTabs { ItemsSource = new[] { "A", "B", "C" }, SelectedIndex = 1 };
        SelectionChangedEventArgs? captured = null;
        tabs.SelectionChanged += (_, e) => captured = e;

        tabs.ItemsSource = new[] { "X", "Y" };

        Assert.NotNull(captured);
        Assert.Equal(new object[] { "B" }, captured!.RemovedItems.Cast<object>());
        Assert.Equal(new object[] { "Y" }, captured.AddedItems.Cast<object>());
    }
}
