using Avalonia.Interactivity;
using Av.Pagination.Enums;

namespace Av.Pagination.Events;

/// <summary>
/// 分页变化事件参数（文档 §5.2）：一次变化只发一个事件，
/// <see cref="Reason"/> 区分来源（翻页 / 改每页条数 / 跳页）。
/// <para>派生自 <see cref="RoutedEventArgs"/> 以承载 <c>RoutedEvent&lt;T&gt;</c>；同时可直接作命令参数。</para>
/// </summary>
public sealed class PaginationChangedEventArgs : RoutedEventArgs
{
    /// <summary>
    /// 构造分页变化数据。
    /// </summary>
    /// <param name="routedEvent">路由事件（<c>AvPagination.PageChangedEvent</c>）。</param>
    /// <param name="source">事件源。</param>
    /// <param name="oldPageIndex">变化前页码（1 基）。</param>
    /// <param name="newPageIndex">变化后页码（1 基，已钳制）。</param>
    /// <param name="oldPageSize">变化前每页条数。</param>
    /// <param name="newPageSize">变化后每页条数。</param>
    /// <param name="reason">触发来源。</param>
    public PaginationChangedEventArgs(
        RoutedEvent routedEvent,
        object? source,
        int oldPageIndex,
        int newPageIndex,
        int oldPageSize,
        int newPageSize,
        PaginationChangeReason reason)
        : base(routedEvent, source)
    {
        OldPageIndex = oldPageIndex;
        NewPageIndex = newPageIndex;
        OldPageSize = oldPageSize;
        NewPageSize = newPageSize;
        Reason = reason;
    }

    /// <summary>变化前页码（1 基）。</summary>
    public int OldPageIndex { get; }

    /// <summary>变化后页码（1 基，已钳制在有效范围内）。</summary>
    public int NewPageIndex { get; }

    /// <summary>变化前每页条数。</summary>
    public int OldPageSize { get; }

    /// <summary>变化后每页条数。</summary>
    public int NewPageSize { get; }

    /// <summary>触发来源。</summary>
    public PaginationChangeReason Reason { get; }

    /// <summary>页码是否发生变化。</summary>
    public bool PageIndexChanged => OldPageIndex != NewPageIndex;

    /// <summary>每页条数是否发生变化。</summary>
    public bool PageSizeChanged => OldPageSize != NewPageSize;
}
