using Avalonia.Controls;
using Av.Tabs.Controls;
using Av.Tabs.Enums;
using Xunit;

namespace Av.Tabs.Tests;

/// <summary>
/// AvTabs 选中事件（SelectionChanged）测试（Av.Tabs.md §4 / §17 用例 2、4）。
/// <para>事件经 RaiseEvent 抛出，脱离可视树亦可触发（无头环境无需窗口）。</para>
/// </summary>
public class AvTabsSelectionChangedTests
{
    [Fact]
    public void SelectionChanged_Raised_With_Old_And_New_Items()
    {
        var tabs = new AvTabs { ItemsSource = new[] { "A", "B", "C" }, SelectedIndex = 0 };
        SelectionChangedEventArgs? captured = null;
        tabs.SelectionChanged += (_, e) => captured = e;

        tabs.SelectedIndex = 1;

        Assert.NotNull(captured);
        Assert.Equal(new object[] { "A" }, captured!.RemovedItems.Cast<object>());
        Assert.Equal(new object[] { "B" }, captured.AddedItems.Cast<object>());
        Assert.Same(tabs, captured.Source);
    }

    [Fact]
    public void SelectionChanged_From_MinusOne_Has_Empty_Removed()
    {
        var tabs = new AvTabs { ItemsSource = new[] { "A", "B", "C" } };
        SelectionChangedEventArgs? captured = null;
        tabs.SelectionChanged += (_, e) => captured = e;

        tabs.SelectedIndex = 0;

        Assert.NotNull(captured);
        Assert.Empty(captured!.RemovedItems);
        Assert.Equal(new object[] { "A" }, captured.AddedItems.Cast<object>());
    }

    [Fact]
    public void SelectionChanged_To_MinusOne_Has_Empty_Added()
    {
        var tabs = new AvTabs { ItemsSource = new[] { "A", "B", "C" }, SelectedIndex = 0 };
        SelectionChangedEventArgs? captured = null;
        tabs.SelectionChanged += (_, e) => captured = e;

        tabs.SelectedIndex = -1;

        Assert.NotNull(captured);
        Assert.Equal(new object[] { "A" }, captured!.RemovedItems.Cast<object>());
        Assert.Empty(captured.AddedItems);
    }

    [Fact]
    public void SelectionChanged_Not_Raised_When_Index_Unchanged()
    {
        var tabs = new AvTabs { ItemsSource = new[] { "A", "B", "C" }, SelectedIndex = 1 };
        var count = 0;
        tabs.SelectionChanged += (_, _) => count++;

        tabs.SelectedIndex = 1; // 同值
        Assert.Equal(0, count);
    }

    [Fact]
    public void SelectedIndex_Set_Before_Items_Is_Preserved()
    {
        // XAML 声明式场景：SelectedIndex 属性先于子元素设置（Items 尚空）。
        // 回归：曾因"设置时 Items 为空即越界回滚 -1"，Items 就绪后不再自动选中，
        // 导致内容区空白（AgriSync 真实问题）。内容挂载见 AvTabsTemplateTests。
        var tabs = new AvTabs { SelectedIndex = 0 };
        tabs.ItemsSource = new[] { "A", "B", "C" };

        Assert.Equal(0, tabs.SelectedIndex);
    }
}
