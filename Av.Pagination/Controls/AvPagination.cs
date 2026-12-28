using System.Collections.Generic;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Interactivity;
using Av.Pagination.Enums;
using Av.Pagination.Events;
using Av.Pagination.Models;

namespace Av.Pagination.Controls;

/// <summary>
/// AvPagination：分页控件（文档 Document/Av.Pagination.md）。
/// <para>纯展示型：只持 <see cref="TotalCount"/> / <see cref="PageSize"/> / <see cref="PageIndex"/>，
/// 不持有数据、不理解查询——数据怎么来由使用方决定（本地切片见 §12.1，服务端查询见 §12.2）。</para>
/// <para>与 DataGrid 解耦（§13）：分页可复用于 Tree / Card 列表 / SelectTable 服务端分页。</para>
/// </summary>
public partial class AvPagination : TemplatedControl
{
    /// <summary>页号按钮上承载页码的 Tag 键（点击时读取）。</summary>
    internal const string PageIndexTag = "AvPagination.PageIndex";

    private static readonly IList<int> s_defaultPageSizeOptions = new List<int> { 10, 20, 50, 100 };

    #region StyledProperty（文档 §2.1，11 个）

    /// <summary>总条数。负值按 0 处理；<c>PageCount = Ceiling(TotalCount / PageSize)</c>。</summary>
    public static readonly StyledProperty<int> TotalCountProperty =
        AvaloniaProperty.Register<AvPagination, int>(nameof(TotalCount));

    /// <summary>每页条数。&lt;= 0 时按 1 处理（不抛异常，避免 XAML 设计期炸）。</summary>
    public static readonly StyledProperty<int> PageSizeProperty =
        AvaloniaProperty.Register<AvPagination, int>(nameof(PageSize), 10);

    /// <summary>当前页（1 基，默认双向绑定，文档 §2.1）。写入越界自动钳制到 [1, max(PageCount,1)]。</summary>
    public static readonly StyledProperty<int> PageIndexProperty =
        AvaloniaProperty.Register<AvPagination, int>(
            nameof(PageIndex),
            1,
            defaultBindingMode: BindingMode.TwoWay);

    /// <summary>页号窗口内按钮数量上限（含首末页与省略号槽位），&lt; 5 按 5 处理。</summary>
    public static readonly StyledProperty<int> MaxVisiblePagesProperty =
        AvaloniaProperty.Register<AvPagination, int>(nameof(MaxVisiblePages), DefaultMaxVisiblePages);

    /// <summary>每页条数候选（下拉数据源）。实例级独立列表（默认值是共享静态实例，构造时替换）。</summary>
    public static readonly StyledProperty<IList<int>> PageSizeOptionsProperty =
        AvaloniaProperty.Register<AvPagination, IList<int>>(nameof(PageSizeOptions), s_defaultPageSizeOptions);

    /// <summary>显示"共 N 条"。</summary>
    public static readonly StyledProperty<bool> ShowTotalProperty =
        AvaloniaProperty.Register<AvPagination, bool>(nameof(ShowTotal), true);

    /// <summary>显示每页条数切换下拉。</summary>
    public static readonly StyledProperty<bool> ShowSizeChangerProperty =
        AvaloniaProperty.Register<AvPagination, bool>(nameof(ShowSizeChanger), true);

    /// <summary>显示"跳至 N 页"输入。</summary>
    public static readonly StyledProperty<bool> ShowQuickJumperProperty =
        AvaloniaProperty.Register<AvPagination, bool>(nameof(ShowQuickJumper));

    /// <summary>整体禁用（内部按钮全部不可点、不触发事件）。</summary>
    public static readonly StyledProperty<bool> IsDisabledProperty =
        AvaloniaProperty.Register<AvPagination, bool>(nameof(IsDisabled));

    /// <summary>尺寸档位（联动 <c>Av.Double.Pagination.*</c> 令牌）。</summary>
    public static readonly StyledProperty<PaginationSize> SizeProperty =
        AvaloniaProperty.Register<AvPagination, PaginationSize>(nameof(Size), PaginationSize.MD);

    /// <summary>命令通道，参数 = <see cref="PaginationChangedEventArgs"/>（与事件互不排斥）。</summary>
    public static readonly StyledProperty<ICommand?> PageChangedCommandProperty =
        AvaloniaProperty.Register<AvPagination, ICommand?>(nameof(PageChangedCommand));

    #endregion

    #region DirectProperty（文档 §2.2，4 个只读派生）

    private static readonly DirectProperty<AvPagination, int> PageCountProperty =
        AvaloniaProperty.RegisterDirect<AvPagination, int>(nameof(PageCount), o => o.PageCount);

    private static readonly DirectProperty<AvPagination, bool> HasPrevPageProperty =
        AvaloniaProperty.RegisterDirect<AvPagination, bool>(nameof(HasPrevPage), o => o.HasPrevPage);

    private static readonly DirectProperty<AvPagination, bool> HasNextPageProperty =
        AvaloniaProperty.RegisterDirect<AvPagination, bool>(nameof(HasNextPage), o => o.HasNextPage);

    private static readonly DirectProperty<AvPagination, IReadOnlyList<PaginationEntry>> VisiblePagesProperty =
        AvaloniaProperty.RegisterDirect<AvPagination, IReadOnlyList<PaginationEntry>>(
            nameof(VisiblePages), o => o.VisiblePages);

    #endregion

    #region RoutedEvent（文档 §5.1）

    /// <summary>分页变化路由事件（冒泡）。只在页码/每页条数真实变化时触发。</summary>
    public static readonly RoutedEvent<PaginationChangedEventArgs> PageChangedEvent =
        RoutedEvent.Register<AvPagination, PaginationChangedEventArgs>(
            nameof(PageChanged), RoutingStrategies.Bubble);

    /// <summary>分页变化（便捷事件，等价订阅 <see cref="PageChangedEvent"/>）。</summary>
    public event EventHandler<PaginationChangedEventArgs>? PageChanged
    {
        add => AddHandler(PageChangedEvent, value);
        remove => RemoveHandler(PageChangedEvent, value);
    }

    #endregion

    /// <summary>页号窗口按钮数量上限默认值（文档 §2.1）。</summary>
    internal const int DefaultMaxVisiblePages = 7;

    /// <summary>页号窗口下界（文档 §4.1）。</summary>
    internal const int MinMaxVisiblePages = 5;

    private int _pageCount;
    private bool _hasPrevPage;
    private bool _hasNextPage;
    private IReadOnlyList<PaginationEntry> _visiblePages = Array.Empty<PaginationEntry>();

    static AvPagination()
    {
        TotalCountProperty.Changed.AddClassHandler<AvPagination>((o, _) => o.OnRangeChanged());
        PageSizeProperty.Changed.AddClassHandler<AvPagination>((o, e) => o.OnPageSizeChanged(e));
        PageIndexProperty.Changed.AddClassHandler<AvPagination>((o, e) => o.OnPageIndexChanged(e));
        MaxVisiblePagesProperty.Changed.AddClassHandler<AvPagination>((o, _) => o.OnRangeChanged());
        PageSizeOptionsProperty.Changed.AddClassHandler<AvPagination>((o, _) => o.UpdateSizeChangerOptions());
        ShowTotalProperty.Changed.AddClassHandler<AvPagination>((o, _) => o.UpdateSectionVisibility());
        ShowSizeChangerProperty.Changed.AddClassHandler<AvPagination>((o, _) => o.UpdateSectionVisibility());
        ShowQuickJumperProperty.Changed.AddClassHandler<AvPagination>((o, _) => o.UpdateSectionVisibility());
        IsDisabledProperty.Changed.AddClassHandler<AvPagination>((o, _) => o.OnDisabledChanged());
        SizeProperty.Changed.AddClassHandler<AvPagination>((o, _) => o.UpdatePseudoClasses());
    }

    /// <summary>
    /// 初始化 <see cref="AvPagination"/> 实例，并为当前实例创建独立的每页条数选项列表。
    /// </summary>
    public AvPagination()
    {
        // 默认 PageSizeOptions 是共享静态实例：实例级替换，避免多实例互相串扰（AvSteps.Steps 同款处理）
        PageSizeOptions = new List<int>(s_defaultPageSizeOptions);
    }

    #region 公开属性

    /// <inheritdoc cref="TotalCountProperty"/>
    public int TotalCount
    {
        get => GetValue(TotalCountProperty);
        set => SetValue(TotalCountProperty, value);
    }

    /// <inheritdoc cref="PageSizeProperty"/>
    public int PageSize
    {
        get => GetValue(PageSizeProperty);
        set => SetValue(PageSizeProperty, value);
    }

    /// <inheritdoc cref="PageIndexProperty"/>
    public int PageIndex
    {
        get => GetValue(PageIndexProperty);
        set => SetValue(PageIndexProperty, value);
    }

    /// <inheritdoc cref="MaxVisiblePagesProperty"/>
    public int MaxVisiblePages
    {
        get => GetValue(MaxVisiblePagesProperty);
        set => SetValue(MaxVisiblePagesProperty, value);
    }

    /// <inheritdoc cref="PageSizeOptionsProperty"/>
    public IList<int> PageSizeOptions
    {
        get => GetValue(PageSizeOptionsProperty);
        set => SetValue(PageSizeOptionsProperty, value);
    }

    /// <inheritdoc cref="ShowTotalProperty"/>
    public bool ShowTotal
    {
        get => GetValue(ShowTotalProperty);
        set => SetValue(ShowTotalProperty, value);
    }

    /// <inheritdoc cref="ShowSizeChangerProperty"/>
    public bool ShowSizeChanger
    {
        get => GetValue(ShowSizeChangerProperty);
        set => SetValue(ShowSizeChangerProperty, value);
    }

    /// <inheritdoc cref="ShowQuickJumperProperty"/>
    public bool ShowQuickJumper
    {
        get => GetValue(ShowQuickJumperProperty);
        set => SetValue(ShowQuickJumperProperty, value);
    }

    /// <inheritdoc cref="IsDisabledProperty"/>
    public bool IsDisabled
    {
        get => GetValue(IsDisabledProperty);
        set => SetValue(IsDisabledProperty, value);
    }

    /// <inheritdoc cref="SizeProperty"/>
    public PaginationSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <inheritdoc cref="PageChangedCommandProperty"/>
    public ICommand? PageChangedCommand
    {
        get => GetValue(PageChangedCommandProperty);
        set => SetValue(PageChangedCommandProperty, value);
    }

    /// <summary>总页数（<see cref="TotalCount"/> = 0 时为 0）。</summary>
    public int PageCount
    {
        get => _pageCount;
        private set => SetAndRaise(PageCountProperty, ref _pageCount, value);
    }

    /// <summary>是否还有上一页（<see cref="PageIndex"/> &gt; 1）。</summary>
    public bool HasPrevPage
    {
        get => _hasPrevPage;
        private set => SetAndRaise(HasPrevPageProperty, ref _hasPrevPage, value);
    }

    /// <summary>是否还有下一页（<see cref="PageIndex"/> &lt; <see cref="PageCount"/>）。</summary>
    public bool HasNextPage
    {
        get => _hasNextPage;
        private set => SetAndRaise(HasNextPageProperty, ref _hasNextPage, value);
    }

    /// <summary>当前页号窗口（文档 §4.2 算法结果）。</summary>
    public IReadOnlyList<PaginationEntry> VisiblePages
    {
        get => _visiblePages;
        private set => SetAndRaise(VisiblePagesProperty, ref _visiblePages, value);
    }

    #endregion

    #region 伪类（文档 §8）

    /// <summary>伪类常量（必须带冒号前缀，与 Avalonia 选择器语法一致）。</summary>
    internal static class PaginationPseudoClasses
    {
        public const string Disabled = ":disabled";
        public const string FirstPage = ":first-page";
        public const string LastPage = ":last-page";
        public const string Empty = ":empty";
        public const string SizeSM = ":size-sm";
        public const string SizeMD = ":size-md";
        public const string SizeLG = ":size-lg";
    }

    private void UpdatePseudoClasses()
    {
        var classes = PseudoClasses;
        classes.Set(PaginationPseudoClasses.Disabled, IsDisabled);
        classes.Set(PaginationPseudoClasses.FirstPage, !HasPrevPage);
        classes.Set(PaginationPseudoClasses.LastPage, !HasNextPage);
        classes.Set(PaginationPseudoClasses.Empty, PageCount == 0);
        classes.Set(PaginationPseudoClasses.SizeSM, Size == PaginationSize.SM);
        classes.Set(PaginationPseudoClasses.SizeMD, Size == PaginationSize.MD);
        classes.Set(PaginationPseudoClasses.SizeLG, Size == PaginationSize.LG);
    }

    #endregion
}
