using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Av.Tabs.Models;
using Xunit;

namespace Av.Tabs.Tests;

/// <summary>
/// AvTabs 添加按钮（AddRequested）测试（Av.Tabs.md §14.2 / §17 用例 18）。
/// <para>最小模板包含 PART_AddButton；点击（Click 路由事件）→ 组件抛 AddRequested，不自动加标签。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTabsAddButtonTests
{
    /// <summary>
    /// 深度优先查找 PART_AddButton；递归返回 null 而非抛异常（子树叶节点未命中会中断整棵搜索）。
    /// </summary>
    private static Button? TryFindAddButton(Visual root)
    {
        foreach (var child in root.GetVisualChildren())
        {
            if (child is Button { Name: TabsParts.AddButton } btn)
            {
                return btn;
            }
            if (TryFindAddButton(child) is { } found)
            {
                return found;
            }
        }
        return null;
    }

    private static Button FindAddButton(Visual root)
        => TryFindAddButton(root) ?? throw new InvalidOperationException("PART_AddButton not found in visual tree");

    [AvaloniaFact]
    public void AddRequested_Raised_On_AddButton_Click()
    {
        var (tabs, window) = TabsTestHost.Host(
            configure: t => t.AddButton = true,
            itemsSource: new[] { "A", "B" });
        var button = FindAddButton(window);
        var raised = 0;
        RoutedEventArgs? captured = null;
        tabs.AddRequested += (_, e) => { raised++; captured = e; };

        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        Assert.Equal(1, raised);
        Assert.Same(tabs, captured!.Source);
    }

    [AvaloniaFact]
    public void AddRequested_Does_Not_Add_Tab_Automatically()
    {
        // Av.Tabs.md §14.2：组件只通知，不自动添加标签
        var (tabs, window) = TabsTestHost.Host(
            configure: t => t.AddButton = true,
            itemsSource: new[] { "A", "B" });
        var button = FindAddButton(window);

        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        Assert.Equal(2, tabs.Items.Count);
    }
}
