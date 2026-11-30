using System.Collections.Generic;
using System.Collections.ObjectModel;
using Avalonia.Headless.XUnit;
using Av.Tabs.Controls;
using Av.Tabs.Events;
using Xunit;

namespace Av.Tabs.Tests;

/// <summary>
/// AvTabs 关闭流程测试（Av.Tabs.md §14.1 / §17 用例 14~17、20）。
/// <para>无头环境无法点击项模板内 PART_CloseButton（测试项目不加载 Av.Tabs 主题），
/// 关闭流程经 Delete 键入口触发——与点击 × 走同一 CloseTab 方法。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTabsCloseFlowTests
{
    [AvaloniaFact]
    public void TabClosed_Cancel_Keeps_Tab()
    {
        // Av.Tabs.md §14.1 步骤 3：e.Cancel = true → 流程中止，标签保留
        var source = new ObservableCollection<string> { "A", "B", "C" };
        var (tabs, _) = TabsTestHost.Host(
            configure: t => { t.Closable = true; t.SelectedIndex = 0; },
            itemsSource: source);
        tabs.TabClosed += (_, e) => e.Cancel = true;

        TabsTestHost.RaiseKeyDown(tabs, Avalonia.Input.Key.Delete);

        Assert.Equal(3, source.Count);
        Assert.Equal(3, tabs.Items.Count);
        Assert.Equal(0, tabs.SelectedIndex);
        Assert.Equal("A", tabs.SelectedItem);
    }

    [AvaloniaFact]
    public void TabClosed_Cancel_Does_Not_Raise_SelectionChanged()
    {
        var source = new ObservableCollection<string> { "A", "B", "C" };
        var (tabs, _) = TabsTestHost.Host(
            configure: t => { t.Closable = true; t.SelectedIndex = 0; },
            itemsSource: source);
        tabs.TabClosed += (_, e) => e.Cancel = true;
        var selectionChanged = 0;
        tabs.SelectionChanged += (_, _) => selectionChanged++;

        TabsTestHost.RaiseKeyDown(tabs, Avalonia.Input.Key.Delete);

        Assert.Equal(0, selectionChanged);
    }

    [AvaloniaFact]
    public void TabClosed_Args_Carry_Tab_And_Index()
    {
        var source = new ObservableCollection<string> { "A", "B", "C" };
        var (tabs, _) = TabsTestHost.Host(
            configure: t => { t.Closable = true; t.SelectedIndex = 1; },
            itemsSource: source);
        // 在删除前捕获容器引用（删除后同索引处已是右侧邻居的容器）
        var expectedTab = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(1));
        TabClosedEventArgs? captured = null;
        tabs.TabClosed += (_, e) => captured = e;

        TabsTestHost.RaiseKeyDown(tabs, Avalonia.Input.Key.Delete);

        Assert.NotNull(captured);
        Assert.Equal(1, captured!.Index);
        Assert.Same(expectedTab, captured.Tab);
        Assert.Same(tabs, captured.Source);
        Assert.False(captured.Cancel);
    }

    [AvaloniaFact]
    public void Close_Selected_Selects_Right_Neighbor()
    {
        // Av.Tabs.md §14.1 步骤 5：优先右侧相邻
        var source = new ObservableCollection<string> { "A", "B", "C" };
        var (tabs, _) = TabsTestHost.Host(
            configure: t => { t.Closable = true; t.SelectedIndex = 0; },
            itemsSource: source);

        TabsTestHost.RaiseKeyDown(tabs, Avalonia.Input.Key.Delete);

        Assert.Equal(2, source.Count);
        Assert.Equal(0, tabs.SelectedIndex); // 右侧相邻 B 落回原索引
        Assert.Equal("B", tabs.SelectedItem);
    }

    [AvaloniaFact]
    public void Close_Last_Selects_Left_Neighbor()
    {
        var source = new ObservableCollection<string> { "A", "B", "C" };
        var (tabs, _) = TabsTestHost.Host(
            configure: t => { t.Closable = true; t.SelectedIndex = 2; },
            itemsSource: source);

        TabsTestHost.RaiseKeyDown(tabs, Avalonia.Input.Key.Delete);

        Assert.Equal(2, source.Count);
        Assert.Equal(1, tabs.SelectedIndex); // 无右侧 → 左侧相邻 B
        Assert.Equal("B", tabs.SelectedItem);
    }

    [AvaloniaFact]
    public void Close_Only_Tab_Resets_Selection()
    {
        var source = new ObservableCollection<string> { "A" };
        var (tabs, _) = TabsTestHost.Host(
            configure: t => { t.Closable = true; t.SelectedIndex = 0; },
            itemsSource: source);

        TabsTestHost.RaiseKeyDown(tabs, Avalonia.Input.Key.Delete);

        Assert.Empty(source);
        Assert.Empty(tabs.Items);
        Assert.Equal(-1, tabs.SelectedIndex);
        Assert.Null(tabs.SelectedItem);
    }

    [AvaloniaFact]
    public void Close_Selected_Middle_Selects_Right_Neighbor()
    {
        // [A,B,C] 选中 1（B），关闭 B → 右侧相邻 C 落回索引 1（代码 SelectAdjacentAfterRemoval：
        // newIndex = removedIndex；文档 §17 用例 14 写"SelectedIndex==2"为笔误，以代码右优先意图为准）
        var source = new ObservableCollection<string> { "A", "B", "C" };
        var (tabs, _) = TabsTestHost.Host(
            configure: t => { t.Closable = true; t.SelectedIndex = 1; },
            itemsSource: source);

        TabsTestHost.RaiseKeyDown(tabs, Avalonia.Input.Key.Delete);

        Assert.Equal(2, source.Count);
        Assert.Equal(1, tabs.SelectedIndex);
        Assert.Equal("C", tabs.SelectedItem);
    }

    [AvaloniaFact]
    public void Close_Removes_From_Observable_Source_And_Raises_SelectionChanged()
    {
        // Av.Tabs.md §17 用例 17：未取消 → 标签移除 + SelectionChanged 触发
        var source = new ObservableCollection<string> { "A", "B", "C" };
        var (tabs, _) = TabsTestHost.Host(
            configure: t => { t.Closable = true; t.SelectedIndex = 0; },
            itemsSource: source);
        var selectionChanged = 0;
        tabs.SelectionChanged += (_, _) => selectionChanged++;

        TabsTestHost.RaiseKeyDown(tabs, Avalonia.Input.Key.Delete);

        Assert.Equal(2, source.Count);
        Assert.True(selectionChanged >= 1);
    }

    [AvaloniaFact]
    public void Close_With_Plain_List_Source_Removes_From_Source()
    {
        // 非 Observable 的可变 IList：仍从数据源移除（Avalonia 视图同步更新）
        var source = new List<string> { "A", "B", "C" };
        var (tabs, _) = TabsTestHost.Host(
            configure: t => { t.Closable = true; t.SelectedIndex = 0; },
            itemsSource: source);

        TabsTestHost.RaiseKeyDown(tabs, Avalonia.Input.Key.Delete);

        Assert.Equal(2, source.Count);
        Assert.Equal("B", source[0]);
        Assert.Equal(2, tabs.Items.Count);
    }

    [AvaloniaFact]
    public void ReadOnly_Source_Falls_Back_To_Hiding_Container()
    {
        // Av.Tabs.md §14.1 / Q6：只读集合 → 从 Items 移除失败 → IsVisible=false 兜底，数据源不动
        var source = new ReadOnlyCollection<string>(new List<string> { "A", "B", "C" });
        var (tabs, _) = TabsTestHost.Host(
            configure: t => { t.Closable = true; t.SelectedIndex = 0; },
            itemsSource: source);
        var container0 = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(0));
        Assert.True(container0.IsVisible);

        TabsTestHost.RaiseKeyDown(tabs, Avalonia.Input.Key.Delete);

        Assert.Equal(3, source.Count); // 数据源不变
        Assert.False(container0.IsVisible); // 容器隐藏兜底
        Assert.Equal(0, tabs.SelectedIndex); // 无移除 → 选中不变
    }

    [AvaloniaFact]
    public void Delete_Does_Nothing_When_Closable_False()
    {
        var source = new ObservableCollection<string> { "A", "B", "C" };
        var (tabs, _) = TabsTestHost.Host(
            configure: t => t.SelectedIndex = 0,
            itemsSource: source); // Closable 默认 false

        TabsTestHost.RaiseKeyDown(tabs, Avalonia.Input.Key.Delete);

        Assert.Equal(3, source.Count);
        Assert.Equal(0, tabs.SelectedIndex);
    }

    [AvaloniaFact]
    public void Delete_Does_Nothing_When_Item_IsClosable_False()
    {
        var source = new ObservableCollection<string> { "A", "B", "C" };
        var (tabs, _) = TabsTestHost.Host(
            configure: t => { t.Closable = true; t.SelectedIndex = 0; },
            itemsSource: source);
        var item0 = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(0));
        item0.IsClosable = false;

        TabsTestHost.RaiseKeyDown(tabs, Avalonia.Input.Key.Delete);

        Assert.Equal(3, source.Count);
        Assert.Equal(0, tabs.SelectedIndex);
    }

    [AvaloniaFact]
    public void Delete_Does_Nothing_When_Item_Disabled()
    {
        var source = new ObservableCollection<string> { "A", "B", "C" };
        var (tabs, _) = TabsTestHost.Host(
            configure: t => { t.Closable = true; t.SelectedIndex = 0; },
            itemsSource: source);
        var item0 = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(0));
        item0.IsDisabled = true;

        TabsTestHost.RaiseKeyDown(tabs, Avalonia.Input.Key.Delete);

        Assert.Equal(3, source.Count);
        Assert.Equal(0, tabs.SelectedIndex);
    }
}
