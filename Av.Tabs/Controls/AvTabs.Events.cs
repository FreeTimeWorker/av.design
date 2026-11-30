using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Av.Tabs.Events;

namespace Av.Tabs.Controls;

/// <summary>
/// AvTabs 路由事件（Av.Tabs.md §4）。
/// </summary>
public partial class AvTabs
{
    /// <summary>
    /// 选中项变化时触发（Bubble，含 AddedItems / RemovedItems）。
    /// </summary>
    public static readonly RoutedEvent<SelectionChangedEventArgs> SelectionChangedEvent =
        RoutedEvent.Register<AvTabs, SelectionChangedEventArgs>(nameof(SelectionChanged), RoutingStrategies.Bubble);

    /// <summary>
    /// 标签即将关闭时触发（Bubble，可取消：e.Cancel = true 保留标签）。
    /// </summary>
    public static readonly RoutedEvent<TabClosedEventArgs> TabClosedEvent =
        RoutedEvent.Register<AvTabs, TabClosedEventArgs>(nameof(TabClosed), RoutingStrategies.Bubble);

    /// <summary>
    /// 点击添加按钮（+）时触发（Bubble）；组件不自动添加标签，由业务侧处理。
    /// </summary>
    public static readonly RoutedEvent<RoutedEventArgs> AddRequestedEvent =
        RoutedEvent.Register<AvTabs, RoutedEventArgs>(nameof(AddRequested), RoutingStrategies.Bubble);

    /// <summary>选中项变化事件。</summary>
    public event EventHandler<SelectionChangedEventArgs>? SelectionChanged
    {
        add => AddHandler(SelectionChangedEvent, value);
        remove => RemoveHandler(SelectionChangedEvent, value);
    }

    /// <summary>标签关闭事件（可取消）。</summary>
    public event EventHandler<TabClosedEventArgs>? TabClosed
    {
        add => AddHandler(TabClosedEvent, value);
        remove => RemoveHandler(TabClosedEvent, value);
    }

    /// <summary>添加按钮点击事件。</summary>
    public event EventHandler<RoutedEventArgs>? AddRequested
    {
        add => AddHandler(AddRequestedEvent, value);
        remove => RemoveHandler(AddRequestedEvent, value);
    }
}
