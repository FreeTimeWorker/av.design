using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Av.Tabs.Controls;
using Xunit;

namespace Av.Tabs.Tests;

/// <summary>
/// AvTabs LazyLoad 延迟加载测试（Av.Tabs.md §14.3 / §17 用例 21）。
/// <para>只测可观察行为：内容区（PART_Content）首次选中才挂载、切走后清空、再切回同一实例（缓存）。
/// 注：<c>IsContentRealized</c> 为 internal 标志，且当前实现中 LazyLoad=true/false 的挂载路径一致
/// （UpdateContent 均仅在选中时写 PART_Content.Content），二者无可观察差异。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTabsLazyLoadTests
{
    private static object[] DeclaredTabs()
    {
        // 用数据对象作为 Content，避免"控件实例被 AvTabItem 默认 ContentPresenter 收养"的双重父级问题
        return new object[]
        {
            new AvTabItem { Header = "T0", Content = new Tag("c0") },
            new AvTabItem { Header = "T1", Content = new Tag("c1") },
        };
    }

    private sealed record Tag(string Value);

    [AvaloniaFact]
    public void Content_Not_Mounted_Before_First_Selection()
    {
        var (tabs, window) = TabsTestHost.Host(
            configure: t => t.LazyLoad = true,
            itemsSource: DeclaredTabs());

        var content = TabsTestHost.FindContentPresenter(window);
        Assert.NotNull(content);
        Assert.Null(content!.Content);
    }

    [AvaloniaFact]
    public void Content_Mounted_On_First_Selection()
    {
        var (tabs, window) = TabsTestHost.Host(
            configure: t => t.LazyLoad = true,
            itemsSource: DeclaredTabs());
        var content = TabsTestHost.FindContentPresenter(window)!;

        tabs.SelectedIndex = 0;

        var tag0 = ((AvTabItem)tabs.ContainerFromIndex(0)!).Content;
        Assert.Same(tag0, content.Content);
    }

    [AvaloniaFact]
    public void Content_Cleared_When_No_Selection()
    {
        var (tabs, window) = TabsTestHost.Host(
            configure: t => t.LazyLoad = true,
            itemsSource: DeclaredTabs());
        var content = TabsTestHost.FindContentPresenter(window)!;

        tabs.SelectedIndex = 0;
        Assert.NotNull(content.Content);

        tabs.SelectedIndex = -1;
        Assert.Null(content.Content);
    }

    [AvaloniaFact]
    public void Content_Remount_Keeps_Same_Instance()
    {
        // §14.3：首次选中实例化并缓存，切走再切回不重建
        var (tabs, window) = TabsTestHost.Host(
            configure: t => t.LazyLoad = true,
            itemsSource: DeclaredTabs());
        var content = TabsTestHost.FindContentPresenter(window)!;

        tabs.SelectedIndex = 0;
        var first = content.Content;
        Assert.NotNull(first);

        tabs.SelectedIndex = 1;
        tabs.SelectedIndex = 0;

        Assert.Same(first, content.Content);
    }

    [AvaloniaFact]
    public void Switch_Selection_Replaces_Content()
    {
        var (tabs, window) = TabsTestHost.Host(
            configure: t => t.LazyLoad = true,
            itemsSource: DeclaredTabs());
        var content = TabsTestHost.FindContentPresenter(window)!;

        tabs.SelectedIndex = 0;
        tabs.SelectedIndex = 1;

        var tag1 = ((AvTabItem)tabs.ContainerFromIndex(1)!).Content;
        Assert.Same(tag1, content.Content);
    }

    [AvaloniaFact]
    public void NonLazyLoad_Behaves_Observably_Identical()
    {
        // 记录：LazyLoad=false 时内容同样仅在选中时挂载（UpdateContent 路径一致），
        // 差异仅为 internal IsContentRealized 标志——当前实现下无可观察差别
        var (tabs, window) = TabsTestHost.Host(itemsSource: DeclaredTabs());
        var content = TabsTestHost.FindContentPresenter(window)!;

        Assert.Null(content.Content);
        tabs.SelectedIndex = 0;
        Assert.NotNull(content.Content);
        tabs.SelectedIndex = -1;
        Assert.Null(content.Content);
    }
}
