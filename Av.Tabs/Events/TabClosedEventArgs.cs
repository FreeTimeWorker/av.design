using Avalonia.Interactivity;
using Av.Tabs.Controls;

namespace Av.Tabs.Events;

/// <summary>
/// 标签关闭事件参数（可取消）。
/// </summary>
public class TabClosedEventArgs : RoutedEventArgs
{
    /// <summary>
    /// 创建关闭事件参数。
    /// </summary>
    /// <param name="routedEvent">路由事件。</param>
    /// <param name="source">事件源（AvTabs 控件）。</param>
    /// <param name="tab">即将关闭的标签容器。</param>
    /// <param name="index">即将关闭的标签索引。</param>
    public TabClosedEventArgs(RoutedEvent routedEvent, object? source, AvTabItem? tab, int index)
        : base(routedEvent, source)
    {
        Tab = tab;
        Index = index;
    }

    /// <summary>即将关闭的标签容器</summary>
    public AvTabItem? Tab { get; }

    /// <summary>即将关闭的标签索引</summary>
    public int Index { get; }

    /// <summary>设为 true 取消关闭（标签保留）</summary>
    public bool Cancel { get; set; }
}
