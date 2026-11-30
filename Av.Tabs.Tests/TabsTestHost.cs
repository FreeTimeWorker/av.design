using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Tabs.Controls;
using Av.Tabs.Models;

namespace Av.Tabs.Tests;

/// <summary>
/// AvTabs 无头测试宿主。
/// <para>测试项目不加载 Av.Tabs 主题（App.axaml 保持 FluentTheme），因此无法依赖主题模板；
/// 这里以代码构建最小 ControlTemplate（ItemsPresenter + PART_Content + PART_AddButton），
/// 挂到 Window 并完成布局，使项容器生成与 <c>OnApplyTemplate</c> 生效。
/// 组件对缺失 PART（InkBar / TabArea 等）有完整的空引用保护，行为逻辑不受影响。</para>
/// </summary>
internal static class TabsTestHost
{
    /// <summary>构建最小模板：ItemsPresenter（容器生成）+ PART_Content（内容区）+ PART_AddButton（添加按钮）。</summary>
    public static FuncControlTemplate<AvTabs> BuildTemplate()
    {
        return new FuncControlTemplate<AvTabs>((tabs, scope) =>
        {
            var itemsPresenter = new ItemsPresenter
            {
                Name = TabsParts.ItemsPresenter,
                ItemsPanel = new FuncTemplate<Panel?>(() => new StackPanel { Orientation = Orientation.Horizontal }),
            };
            var content = new ContentPresenter { Name = TabsParts.Content };
            var addButton = new Button { Name = TabsParts.AddButton, Content = "+" };
            var root = new Grid();
            root.Children.Add(itemsPresenter);
            root.Children.Add(content);
            root.Children.Add(addButton);

            // 代码模板需手动注册名称，OnApplyTemplate 才能经 NameScope.Find 命中 PART
            scope.Register(TabsParts.ItemsPresenter, itemsPresenter);
            scope.Register(TabsParts.Content, content);
            scope.Register(TabsParts.AddButton, addButton);
            return root;
        });
    }

    /// <summary>
    /// 创建已挂载布局的 AvTabs（容器已生成、模板已应用）。
    /// </summary>
    public static (AvTabs Tabs, Window Window) Host(Action<AvTabs>? configure = null, IEnumerable? itemsSource = null)
    {
        var tabs = new AvTabs { Template = BuildTemplate() };
        if (itemsSource is not null)
        {
            tabs.ItemsSource = itemsSource;
        }
        configure?.Invoke(tabs);

        var window = new Window { Content = tabs, Width = 500, Height = 400 };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (tabs, window);
    }

    /// <summary>取指定索引的项容器（未生成时返回 null）。</summary>
    public static AvTabItem? ItemAt(AvTabs tabs, int index) => tabs.ContainerFromIndex(index) as AvTabItem;

    /// <summary>向 AvTabs 抛出键盘事件（触发 OnKeyDown 覆盖方法）。</summary>
    public static void RaiseKeyDown(AvTabs tabs, Key key, KeyModifiers modifiers = KeyModifiers.None)
    {
        tabs.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = key,
            KeyModifiers = modifiers,
        });
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>在可视化树中查找名为 PART_Content 的 ContentPresenter。</summary>
    public static ContentPresenter? FindContentPresenter(Visual root)
    {
        foreach (var child in root.GetVisualChildren())
        {
            if (child is ContentPresenter { Name: TabsParts.Content } cp)
            {
                return cp;
            }
            if (FindContentPresenter(child) is { } found)
            {
                return found;
            }
        }
        return null;
    }
}
