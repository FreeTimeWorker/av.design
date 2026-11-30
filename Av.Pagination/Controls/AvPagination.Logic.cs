using System;
using System.Collections.Generic;
using Avalonia;
using Av.Pagination.Enums;
using Av.Pagination.Events;
using Av.Pagination.Models;

namespace Av.Pagination.Controls;

/// <summary>
/// AvPagination 分页计算部分（文档 §4）：有效值容错、页码钳制、派生量、页号窗口算法。
/// </summary>
public partial class AvPagination
{
    private bool _suspendNotifications;
    private PaginationChangeReason _pendingReason = PaginationChangeReason.Page;

    /// <summary>有效每页条数：<c>PageSize &lt;= 0</c> 按 1（文档 §4.1）。</summary>
    internal int EffectivePageSize => PageSize > 0 ? PageSize : 1;

    /// <summary>有效窗口上限：<c>&lt; 5</c> 按 5（否则放不下"首 + 省略 + 当前 + 省略 + 末"）。</summary>
    internal int EffectiveMaxVisiblePages =>
        MaxVisiblePages < MinMaxVisiblePages ? MinMaxVisiblePages : MaxVisiblePages;

    internal static int EffectivePageSizeOf(int raw) => raw > 0 ? raw : 1;

    /// <summary>总页数：<c>Ceiling(TotalCount / PageSize)</c>；TotalCount ≤ 0 → 0。</summary>
    private int ComputePageCount()
    {
        if (TotalCount <= 0) return 0;
        return (int)Math.Ceiling(TotalCount / (double)EffectivePageSize);
    }

    /// <summary>把 <see cref="PageIndex"/> 钳制到 [1, max(PageCount,1)]（内部写值，不触发事件）。</summary>
    private void ClampPageIndex()
    {
        var max = Math.Max(ComputePageCount(), 1);
        if (PageIndex < 1)
        {
            SetCurrentValue(PageIndexProperty, 1);
        }
        else if (PageIndex > max)
        {
            SetCurrentValue(PageIndexProperty, max);
        }
    }

    /// <summary>
    /// TotalCount / MaxVisiblePages 变化：回钳页码 + 重算派生量。
    /// **不**触发 <see cref="PageChangedEvent"/>——否则"改数据 → 事件 → 再查询 → 再改数据"会成环（§4.1）。
    /// </summary>
    private void OnRangeChanged()
    {
        _suspendNotifications = true;
        try
        {
            ClampPageIndex();
        }
        finally
        {
            _suspendNotifications = false;
        }

        RecomputeDerived();
    }

    /// <summary>PageSize 变化：容错（≤0 → 1）+ 回钳 + 重算，并按 §4.1 发 <c>PageSize</c> 事件。</summary>
    private void OnPageSizeChanged(AvaloniaPropertyChangedEventArgs e)
    {
        if (_suspendNotifications) return;

        var oldSize = EffectivePageSizeOf((int)e.OldValue!);
        var oldIndex = PageIndex;

        _suspendNotifications = true;
        try
        {
            if (PageSize <= 0) SetCurrentValue(PageSizeProperty, 1);
            ClampPageIndex();
        }
        finally
        {
            _suspendNotifications = false;
        }

        RecomputeDerived();

        var newSize = EffectivePageSize;
        if (oldSize == newSize && oldIndex == PageIndex) return; // 无真实变化
        RaisePageChanged(oldIndex, PageIndex, PaginationChangeReason.PageSize, oldSize, newSize);
    }

    /// <summary>
    /// PageIndex 变化（外部绑定写入 / 内部翻页统一入口）：先回钳再比变化，只有真实变化才发事件。
    /// 事件来源取 <see cref="_pendingReason"/>（内部翻页会先设置；外部写入用默认 <c>Page</c>）。
    /// </summary>
    private void OnPageIndexChanged(AvaloniaPropertyChangedEventArgs e)
    {
        if (_suspendNotifications) return;

        var oldIndex = (int)e.OldValue!;

        _suspendNotifications = true;
        try
        {
            ClampPageIndex();
        }
        finally
        {
            _suspendNotifications = false;
        }

        RecomputeDerived();

        if (PageIndex == oldIndex) return; // 回钳到原值 / 相同值 → 不触发

        var reason = _pendingReason;
        _pendingReason = PaginationChangeReason.Page;
        RaisePageChanged(oldIndex, PageIndex, reason, EffectivePageSize, EffectivePageSize);
    }

    /// <summary>重算全部派生量并刷新视觉（页号窗口 / 选中态 / 底部文案 / 控件生成）。</summary>
    private void RecomputeDerived()
    {
        PageCount = ComputePageCount();
        HasPrevPage = PageIndex > 1;
        HasNextPage = PageIndex < PageCount;
        VisiblePages = BuildVisiblePages();
        UpdatePseudoClasses();
        UpdateTotalText();
        UpdateSizeChangerSelection();
        UpdateQuickJumperState();
        RebuildPages();
        UpdateNavigationState();
    }

    /// <summary>
    /// 页号窗口算法（文档 §4.2）：
    /// ① 总页数 ≤ 上限 → 全展示无省略；② 否则 = 首 + [省略] + 中间 inner 页 + [省略] + 末，
    /// inner = 上限 - 4；③ 中间窗口内**必含当前页**（先按当前页居中，再向内收紧）。
    /// </summary>
    internal static IReadOnlyList<PaginationEntry> BuildWindow(int pageCount, int pageIndex, int maxVisiblePages)
    {
        if (pageCount <= 0) return Array.Empty<PaginationEntry>();

        var max = maxVisiblePages < MinMaxVisiblePages ? MinMaxVisiblePages : maxVisiblePages;
        var current = Math.Clamp(pageIndex, 1, pageCount);

        if (pageCount <= max)
        {
            var all = new List<PaginationEntry>(pageCount);
            for (var i = 1; i <= pageCount; i++) all.Add(PaginationEntry.Page(i));
            return all;
        }

        var inner = max - 4;                                  // 首 + 末 + 两个省略号槽位
        var start = Math.Clamp(current - (inner - 1) / 2, 2, Math.Max(2, pageCount - inner));
        var end = start + inner - 1;
        if (end > pageCount - 1)                              // 尾端收紧（保证不侵入末页槽位）
        {
            end = pageCount - 1;
            start = Math.Max(2, end - inner + 1);
        }

        // 不变式：middle 窗口恒落在 [2, pageCount-1]，首/末页由两端的固定条目承载 → 不会重复；
        // 当前页 = 1 或 pageCount 时同样由该端条目满足"当前页可见"（clamp 使 start ≥ 2 / end ≤ count-1）。
        var window = new List<PaginationEntry>(max) { PaginationEntry.Page(1) };
        if (start > 2) window.Add(PaginationEntry.Ellipsis);
        for (var i = start; i <= end; i++) window.Add(PaginationEntry.Page(i));
        if (end < pageCount - 1) window.Add(PaginationEntry.Ellipsis);
        window.Add(PaginationEntry.Page(pageCount));
        return window;
    }

    private IReadOnlyList<PaginationEntry> BuildVisiblePages()
        => BuildWindow(PageCount, PageIndex, EffectiveMaxVisiblePages);

    /// <summary>发事件 + 执行命令（两条通道互不排斥，文档 §5.3）。</summary>
    private void RaisePageChanged(
        int oldPageIndex,
        int newPageIndex,
        PaginationChangeReason reason,
        int oldPageSize,
        int newPageSize)
    {
        var args = new PaginationChangedEventArgs(
            PageChangedEvent, this, oldPageIndex, newPageIndex, oldPageSize, newPageSize, reason);
        RaiseEvent(args);

        var command = PageChangedCommand;
        if (command?.CanExecute(args) == true)
        {
            command.Execute(args);
        }
    }

    /// <summary>跳页（供快速跳页输入 / 键盘调用）：非法值忽略并回显当前页，越界钳制。</summary>
    private void GoToPage(string? raw, PaginationChangeReason reason)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            UpdateQuickJumperState();
            return;
        }

        if (!int.TryParse(raw.Trim(), out var target))
        {
            UpdateQuickJumperState();   // 非数字：忽略输入并还原文本
            return;
        }

        _pendingReason = reason;
        SetCurrentValue(PageIndexProperty, target);
        _pendingReason = PaginationChangeReason.Page;            // 未触发事件时也要复位
        UpdateQuickJumperState();                                 // 同页跳转（值未变，无事件）也要回显
    }
}
