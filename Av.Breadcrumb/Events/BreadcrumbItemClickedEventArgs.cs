using Avalonia.Interactivity;

namespace Av.Breadcrumb.Events;

/// <summary>
/// 面包屑项点击事件参数。
/// </summary>
public sealed class BreadcrumbItemClickedEventArgs : RoutedEventArgs
{
    /// <summary>被点击的数据项（原始数据源对象，非容器控件）。</summary>
    public object? Item { get; init; }

    /// <summary>被点击项在数据源中的索引（展开后全量索引，非可见索引）。</summary>
    public int Index { get; init; }

    /// <summary>创建事件参数。</summary>
    /// <param name="routedEvent">路由事件。</param>
    /// <param name="source">事件源。</param>
    /// <param name="item">被点击的原始数据项。</param>
    /// <param name="index">被点击项在数据源中的全量索引。</param>
    public BreadcrumbItemClickedEventArgs(RoutedEvent routedEvent, object? source, object? item, int index)
        : base(routedEvent, source)
    {
        Item = item;
        Index = index;
    }
}
