using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Threading;
using Av.FormItem.Controls;
using Av.FormItem.Enums;
using Av.Form.Enums;
using Av.Form.Extensions;
using Av.Form.Models;
using Av.Form.Services;
using Avalonia.Metadata;

namespace Av.Form.Controls;

/// <summary>
/// NewForm 控件 - 专注于响应式栅格和 FormItem 容器的布局与校验
/// 
/// 特性概览：
/// - 继承自 TemplatedControl，支持完全自定义的控件模板
/// - 不限定任何 UI 子元素（标签、内容、按钮等均可）
/// - 侧重 FormItem 与响应式栅格布局
/// - 提供统一的属性继承与校验 API
/// </summary>
public class Form : TemplatedControl
{
    #region 字段

    private Grid? _itemsContainer;
    private readonly ResponsiveLayoutService _responsiveService;
    private readonly FormValidationService _validationService;

    /// <summary>Form 已向各 FormItem 继承写入的属性集合（用于运行期再次变更时能覆盖自身先前写入的本地值）。</summary>
    private readonly Dictionary<Av.FormItem.Controls.FormItem, HashSet<AvaloniaProperty>> _formAppliedProperties = new();

    private ResponsiveBreakpoint _currentBreakpoint = ResponsiveBreakpoint.MD;
    private int _currentColumns = 1;
    private DispatcherTimer? _resizeDebounceTimer;
    private IDisposable? _boundsSubscription = null;
    private double _latestWidth;
    private bool _pendingLayoutRequest;
    private bool _initializedLayout;

    #endregion

    #region 依赖属性定义

    /// <summary>
    /// Form 统一的标签宽度，对内部所有 FormItem 生效
    /// </summary>
    public static readonly StyledProperty<GridLength> LabelWidthProperty =
        AvaloniaProperty.Register<Form, GridLength>(nameof(LabelWidth), GridLength.Auto);

    /// <summary>
    /// Form 统一的布局模式，对内部所有 FormItem 生效
    /// </summary>
    public static readonly StyledProperty<FormItemLayoutMode> LayoutModeProperty =
        AvaloniaProperty.Register<Form, FormItemLayoutMode>(nameof(LayoutMode), 
            FormItemLayoutMode.Horizontal);

    /// <summary>
    /// Form 统一的校验时机，对内部所有 FormItem 生效
    /// </summary>
    public static readonly StyledProperty<ValidationTiming> ValidationTimingProperty =
        AvaloniaProperty.Register<Form, ValidationTiming>(nameof(ValidationTiming), 
            ValidationTiming.OnInput);

    #endregion

    #region 外观相关依赖属性

    /// <summary>
    /// Form 统一的 Label 水平对齐，对内部所有 FormItem 生效
    /// </summary>
    public static readonly StyledProperty<HorizontalAlignment> LabelHorizontalAlignmentProperty =
        AvaloniaProperty.Register<Form, HorizontalAlignment>(nameof(LabelHorizontalAlignment), 
            HorizontalAlignment.Left);

    /// <summary>
    /// Form 统一的 Label 垂直对齐，对内部所有 FormItem 生效
    /// </summary>
    public static readonly StyledProperty<VerticalAlignment> LabelVerticalAlignmentProperty =
        AvaloniaProperty.Register<Form, VerticalAlignment>(nameof(LabelVerticalAlignment), 
            VerticalAlignment.Center);

    /// <summary>
    /// Form 统一的 Content 水平对齐，对内部所有 FormItem 生效
    /// </summary>
    public static readonly StyledProperty<HorizontalAlignment> ContentHorizontalAlignmentProperty =
        AvaloniaProperty.Register<Form, HorizontalAlignment>(nameof(ContentHorizontalAlignment), 
            HorizontalAlignment.Stretch);

    /// <summary>
    /// Form 统一的 Content 垂直对齐，对内部所有 FormItem 生效
    /// </summary>
    public static readonly StyledProperty<VerticalAlignment> ContentVerticalAlignmentProperty =
        AvaloniaProperty.Register<Form, VerticalAlignment>(nameof(ContentVerticalAlignment), 
            VerticalAlignment.Stretch);

    #endregion

    #region 响应式布局属性

    /// <summary>
    /// 默认列数
    /// </summary>
    public static readonly StyledProperty<int> ColumnsProperty =
        AvaloniaProperty.Register<Form, int>(nameof(Columns), 1, validate: ValidateColumns);

    /// <summary>
    /// 响应式列配置 - 格式: "XS=1,SM=2,MD=3,LG=4,XL=6"。
    /// <para>仅当显式提供非空配置时启用响应式栅格；否则 Form 按 <see cref="Columns"/> 固定列数布局（二者互斥）。</para>
    /// </summary>
    public static readonly StyledProperty<string> ResponsiveColumnsProperty =
        AvaloniaProperty.Register<Form, string>(nameof(ResponsiveColumns), string.Empty);

    /// <summary>
    /// 当前断点（只读）
    /// </summary>
    public static readonly DirectProperty<Form, ResponsiveBreakpoint> CurrentBreakpointProperty =
        AvaloniaProperty.RegisterDirect<Form, ResponsiveBreakpoint>(
            nameof(CurrentBreakpoint),
            o => o.CurrentBreakpoint);

    /// <summary>
    /// 当前列数（只读）
    /// </summary>
    public static readonly DirectProperty<Form, int> CurrentColumnsProperty =
        AvaloniaProperty.RegisterDirect<Form, int>(
            nameof(CurrentColumns),
            o => o.CurrentColumns);

    #endregion

    #region 项集合属性

    /// <summary>
    /// FormItem 子项集合 - 供 XAML 添加
    /// </summary>
    public static readonly StyledProperty<AvaloniaList<Control>> ItemsProperty =
        AvaloniaProperty.Register<Form, AvaloniaList<Control>>(nameof(Items));

    #endregion

    #region 属性访问器

    /// <summary>
    /// 获取/设置 Form 统一的标签宽度
    /// </summary>
    public GridLength LabelWidth
    {
        get => GetValue(LabelWidthProperty);
        set => SetValue(LabelWidthProperty, value);
    }

    /// <summary>
    /// 获取/设置 Form 统一的布局模式
    /// </summary>
    public FormItemLayoutMode LayoutMode
    {
        get => GetValue(LayoutModeProperty);
        set => SetValue(LayoutModeProperty, value);
    }

    /// <summary>
    /// 获取/设置 Form 统一的校验时机
    /// </summary>
    public ValidationTiming ValidationTiming
    {
        get => GetValue(ValidationTimingProperty);
        set => SetValue(ValidationTimingProperty, value);
    }

    /// <summary>
    /// 获取/设置 Form 统一的 Label 水平对齐
    /// </summary>
    public HorizontalAlignment LabelHorizontalAlignment
    {
        get => GetValue(LabelHorizontalAlignmentProperty);
        set => SetValue(LabelHorizontalAlignmentProperty, value);
    }

    /// <summary>
    /// 获取/设置 Form 统一的 Label 垂直对齐
    /// </summary>
    public VerticalAlignment LabelVerticalAlignment
    {
        get => GetValue(LabelVerticalAlignmentProperty);
        set => SetValue(LabelVerticalAlignmentProperty, value);
    }

    /// <summary>
    /// 获取/设置 Form 统一的 Content 水平对齐
    /// </summary>
    public HorizontalAlignment ContentHorizontalAlignment
    {
        get => GetValue(ContentHorizontalAlignmentProperty);
        set => SetValue(ContentHorizontalAlignmentProperty, value);
    }

    /// <summary>
    /// 获取/设置 Form 统一的 Content 垂直对齐
    /// </summary>
    public VerticalAlignment ContentVerticalAlignment
    {
        get => GetValue(ContentVerticalAlignmentProperty);
        set => SetValue(ContentVerticalAlignmentProperty, value);
    }

    /// <summary>
    /// 获取/设置默认列数
    /// </summary>
    public int Columns
    {
        get => GetValue(ColumnsProperty);
        set => SetValue(ColumnsProperty, value);
    }

    /// <summary>
    /// 获取/设置响应式列配置
    /// </summary>
    public string ResponsiveColumns
    {
        get => GetValue(ResponsiveColumnsProperty);
        set => SetValue(ResponsiveColumnsProperty, value);
    }

    /// <summary>
    /// 获取当前断点
    /// </summary>
    public ResponsiveBreakpoint CurrentBreakpoint => _currentBreakpoint;

    /// <summary>
    /// 获取当前列数
    /// </summary>
    public int CurrentColumns => _currentColumns;

    /// <summary>
    /// 获取/设置 FormItem 子项集合
    /// </summary>
    [Content]
    public AvaloniaList<Control> Items
    {
        get => GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    #endregion

    #region 事件

    /// <summary>
    /// 布局变更事件
    /// </summary>
    public event EventHandler<LayoutChangedEventArgs>? LayoutChanged;

    /// <summary>
    /// 校验完成事件
    /// </summary>
    public event EventHandler<ValidationCompletedEventArgs>? ValidationCompleted;

    #endregion

    #region 构造函数

    /// <summary>Initializes a new instance of the <see cref="Form"/> class.</summary>
    public Form()
    {
        // 初始化服务
        _responsiveService = new ResponsiveLayoutService();
        _validationService = new FormValidationService();

        // 初始化 Items 集合
        Items = new AvaloniaList<Control>();

        // 监听 Items 集合变化
        Items.CollectionChanged += OnItemsCollectionChanged;

        // 监听属性变化
        this.PropertyChanged += OnPropertyChanged;

        // 设置默认样式类
        Classes.Add("new-form");
    }

    #endregion

    #region 模板应用

    /// <summary>
    /// 应用控件模板
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        // 获取用于布局的 Grid 容器
        _itemsContainer = e.NameScope.Find<Grid>("PART_ItemsContainer");

        if (_itemsContainer != null)
        {
            // 首帧先透明，待首次拿到真实宽度并完成布局后再淡入。
            // 不再用固定时长隐藏容器充当布局等待：模板应用时 Bounds 往往仍为 0，
            // 旧实现靠 500ms 定时器遮住“按 0 宽先排一次”的过程，观感上就是长时间空白。
            _itemsContainer.Opacity = 0;
            _initializedLayout = false;

            // 注册后续的响应式监听
            SetupResponsiveListener();

            // 模板应用时若已有有效宽度，立即完成首帧布局并显示
            if (Bounds.Width > 0)
            {
                InitializeResponsiveLayoutImmediately(Bounds.Width);
            }
        }
    }

    #endregion

    #region 响应式监听系统

    /// <summary>
    /// 注册响应式监听
    /// </summary>
    private void SetupResponsiveListener()
    {
        // 使用 Avalonia 属性变化事件监听 Bounds 改变（重复应用模板时避免重复订阅）
        this.PropertyChanged -= OnBoundsChanged;
        this.PropertyChanged += OnBoundsChanged;
    }

    /// <summary>
    /// 尺寸边界变化处理
    /// </summary>
    private void OnBoundsChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != BoundsProperty || e.NewValue is not Rect bounds)
            return;

        // 首次拿到有效宽度：立即完成布局并淡入，不经过 150ms 防抖
        if (!_initializedLayout)
        {
            if (bounds.Width > 0)
                InitializeResponsiveLayoutImmediately(bounds.Width);
            return;
        }

        UpdateCurrentColumns(bounds.Width);
    }

    /// <summary>
    /// 更新当前列数 - 含防抖逻辑（用于连续缩放时）
    /// </summary>
    private void UpdateCurrentColumns(double width)
    {
        // 复用单例计时器，保存最新宽度，防抖合并
        _latestWidth = width;
        if (_resizeDebounceTimer == null)
        {
            _resizeDebounceTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(150)
            };
            _resizeDebounceTimer.Tick += (s, e) =>
            {
                _resizeDebounceTimer?.Stop();
                var w = _latestWidth;
                PerformResponsiveLayoutUpdate(w);
            };
        }

        _resizeDebounceTimer.Stop();
        _resizeDebounceTimer.Start();
    }

    /// <summary>
    /// 执行响应式布局更新（用于防抖触发的后续更新）
    /// </summary>
    private void PerformResponsiveLayoutUpdate(double width)
    {
        // 未启用响应式栅格（ResponsiveColumns 为空）时列数恒定 = Columns，不随断点重算
        if (!IsResponsiveMode())
            return;

        var newBreakpoint = _responsiveService.DetermineBreakpoint(width);

        if (newBreakpoint != _currentBreakpoint)
        {
            var oldBreakpoint = _currentBreakpoint;
            _currentBreakpoint = newBreakpoint;

            var newColumns = ResolveTargetColumns(width);

            if (newColumns != _currentColumns)
            {
                var oldColumns = _currentColumns;
                _currentColumns = newColumns;

                // 刷新布局
                UpdateCurrentLayout();

                // 通知只读属性改变
                RaisePropertyChanged(CurrentBreakpointProperty, oldBreakpoint, newBreakpoint);
                RaisePropertyChanged(CurrentColumnsProperty, oldColumns, newColumns);

                // 触发布局变更事件
                OnLayoutChanged(new LayoutChangedEventArgs(oldColumns, newColumns, oldBreakpoint, newBreakpoint, width));
            }
        }
    }

    /// <summary>
    /// 响应式栅格仅在显式提供了非空 ResponsiveColumns 配置时启用；否则按 Columns 固定列数（互斥）。
    /// </summary>
    private bool IsResponsiveMode() => !string.IsNullOrWhiteSpace(ResponsiveColumns);

    /// <summary>
    /// 依据当前模式解析目标列数：响应式模式按断点计算；固定模式直接取 Columns。
    /// </summary>
    private int ResolveTargetColumns(double width)
    {
        if (IsResponsiveMode())
        {
            var config = _responsiveService.ParseResponsiveColumns(ResponsiveColumns);
            var columns = _responsiveService.CalculateColumns(width, config);
            return columns > 0 ? columns : Math.Max(1, Columns);
        }
        return Math.Max(1, Columns);
    }

    /// <summary>
    /// 首帧立即完成布局，避免初始默认布局闪现
    /// </summary>
    private void InitializeResponsiveLayoutImmediately(double width)
    {
        _currentBreakpoint = _responsiveService.DetermineBreakpoint(width);

        var newColumns = ResolveTargetColumns(width);
        var columnsChanged = newColumns != _currentColumns;
        _currentColumns = newColumns;

        // 立即按当前列数布局
        UpdateCurrentLayout();

        _initializedLayout = true;

        // 若与默认不同，可选择性发出变更通知（避免影响首帧性能，这里仅在列数变化时发）
        if (columnsChanged)
        {
            RaisePropertyChanged(CurrentColumnsProperty, 0, _currentColumns);
        }

        RevealItemsContainer();
    }

    /// <summary>
    /// 首次布局完成后显示内容（Opacity 过渡由主题样式提供）
    /// </summary>
    private void RevealItemsContainer()
    {
        if (_itemsContainer != null)
            _itemsContainer.Opacity = 1;
    }

    /// <summary>
    /// 重新解析列数并重建布局（Columns / ResponsiveColumns 变化时调用）
    /// </summary>
    private void ApplyColumnDecision()
    {
        var newColumns = ResolveTargetColumns(Bounds.Width);
        if (newColumns != _currentColumns)
        {
            var old = _currentColumns;
            _currentColumns = newColumns;
            RaisePropertyChanged(CurrentColumnsProperty, old, newColumns);
        }
        UpdateCurrentLayout();
    }

    #endregion

    #region 布局逻辑

    /// <summary>
    /// 
    /// 重建布局 - 根据当前列数重新摆放 FormItem
    /// </summary>
    private void UpdateCurrentLayout()
    {
        if (_itemsContainer == null || Items == null)
            return;

        // 同步列定义（数量相同则复用，避免清空容器导致整体闪烁）
        while (_itemsContainer.ColumnDefinitions.Count > _currentColumns)
        {
            _itemsContainer.ColumnDefinitions.RemoveAt(_itemsContainer.ColumnDefinitions.Count - 1);
        }
        while (_itemsContainer.ColumnDefinitions.Count < _currentColumns)
        {
            _itemsContainer.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        }

        // 摆放所有 FormItem
        ArrangeFormItems();
    }

    /// <summary>
    /// 按栅格规则摆放 FormItem
    /// </summary>
    private void ArrangeFormItems()
    {
        if (_itemsContainer == null)
            return;

        var formItems = Items.ToList();

        // 仅移除已不在 Items 中的旧子项；保留现有子项，仅更新栅格位置，避免 Remove/Add 造成整表闪烁
        for (int i = _itemsContainer.Children.Count - 1; i >= 0; i--)
        {
            if (_itemsContainer.Children[i] is not Control child || !formItems.Contains(child))
                _itemsContainer.Children.RemoveAt(i);
        }

        if (!formItems.Any())
            return;

        var currentRow = 0;
        var currentColumn = 0;
        var maxRowsNeeded = 0;
        var placements = new List<(Control Item, int Row, int Column, int ColumnSpan, int RowSpan)>(formItems.Count);

        foreach (var item in formItems)
        {
            var columnSpan = Math.Min(FormItemGridExtensions.GetColumnSpan(item), _currentColumns);
            var rowSpan = FormItemGridExtensions.GetRowSpan(item);

            // 若当前行剩余列不足，换行
            if (currentColumn + columnSpan > _currentColumns)
            {
                currentRow++;
                currentColumn = 0;
            }

            placements.Add((item, currentRow, currentColumn, columnSpan, rowSpan));

            // 递进位置
            currentColumn += columnSpan;
            maxRowsNeeded = Math.Max(maxRowsNeeded, currentRow + rowSpan);
        }

        // 同步行定义（按需增删，不重建整个行集合以外的内容）
        while (_itemsContainer.RowDefinitions.Count > maxRowsNeeded)
        {
            _itemsContainer.RowDefinitions.RemoveAt(_itemsContainer.RowDefinitions.Count - 1);
        }
        while (_itemsContainer.RowDefinitions.Count < maxRowsNeeded)
        {
            _itemsContainer.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        }

        foreach (var (item, row, column, columnSpan, rowSpan) in placements)
        {
            // 设置 Grid 位置与跨行列
            Grid.SetRow(item, row);
            Grid.SetColumn(item, column);
            Grid.SetColumnSpan(item, columnSpan);
            Grid.SetRowSpan(item, rowSpan);

            // 同步扩展属性，便于外部读取
            FormItemGridExtensions.SetRow(item, row);
            FormItemGridExtensions.SetColumn(item, column);

            // 应用 Form 级属性继承
            ApplyFormPropertiesToItem(item);

            // 添加到容器（已在容器中则原地更新位置）
            if (!_itemsContainer.Children.Contains(item))
                _itemsContainer.Children.Add(item);
        }
    }

    #endregion

    #region 属性继承系统

    /// <summary>
    /// 属性变化时，通知并应用到所有 FormItem
    /// </summary>
    private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (IsInheritableProperty(e.Property))
        {
            PropagatePropertyToFormItems(e.Property, e.NewValue);
        }

        // 响应式配置或固定列数改变时，重新解析列数并重建布局
        if (e.Property == ResponsiveColumnsProperty || e.Property == ColumnsProperty)
        {
            if (_pendingLayoutRequest) return;
            _pendingLayoutRequest = true;
            Dispatcher.UIThread.Post(() =>
            {
                _pendingLayoutRequest = false;
                ApplyColumnDecision();
            });
        }
    }

    /// <summary>
    /// 判断是否为可继承属性
    /// </summary>
    private static bool IsInheritableProperty(AvaloniaProperty property)
    {
        return property == LabelWidthProperty ||
               property == LayoutModeProperty ||
               property == ValidationTimingProperty ||
               property == LabelHorizontalAlignmentProperty ||
               property == LabelVerticalAlignmentProperty ||
               property == ContentHorizontalAlignmentProperty ||
               property == ContentVerticalAlignmentProperty;
    }

    /// <summary>
    /// 将属性变化应用到所有 FormItem
    /// </summary>
    private void PropagatePropertyToFormItems(AvaloniaProperty property, object? value)
    {
        var formItems = GetFormItems();

        foreach (var formItem in formItems)
        {
            ApplyPropertyToFormItem(formItem, property, value);
        }
    }

    /// <summary>
    /// 将 Form 级属性应用到单个 FormItem
    /// </summary>
    private void ApplyFormPropertiesToItem(Control item)
    {
        if (item is not Av.FormItem.Controls.FormItem formItem)
            return;
        ApplyPropertyToFormItem(formItem, LabelWidthProperty, LabelWidth);
        ApplyPropertyToFormItem(formItem, LayoutModeProperty, LayoutMode);
        ApplyPropertyToFormItem(formItem, ValidationTimingProperty, ValidationTiming);
        ApplyPropertyToFormItem(formItem, LabelHorizontalAlignmentProperty, LabelHorizontalAlignment);
        ApplyPropertyToFormItem(formItem, LabelVerticalAlignmentProperty, LabelVerticalAlignment);
        ApplyPropertyToFormItem(formItem, ContentHorizontalAlignmentProperty, ContentHorizontalAlignment);
        ApplyPropertyToFormItem(formItem, ContentVerticalAlignmentProperty, ContentVerticalAlignment);
    }

    /// <summary>
    /// 应用单个属性到 FormItem。
    /// <para>仅当 FormItem 未显式设置该属性（当前值仍为属性默认值）、或该值正是本 Form 先前继承写入的（可再次覆盖），
    /// 保证 Form 级属性在运行期反复变更时能实时继承到所有 FormItem，同时不覆盖用户显式配置。</para>
    /// </summary>
    private void ApplyPropertyToFormItem(Av.FormItem.Controls.FormItem formItem, AvaloniaProperty property, object? value)
    {
        try
        {
            // 显式用户值判定：不依赖 IsSet（挂树/样式解析时序不可靠），
            // 而比较当前值是否仍为属性默认值 + 是否由本 Form 先前写入。
            // 注意必须用 FormItem 自己的属性实例取值（Form 同名属性是不同注册，GetValue 只会落到默认值）
            if (!WasAppliedByForm(formItem, property)
                && !Equals(formItem.GetValue(InheritedFormItemProperties[property.Name]),
                           InheritedPropertyDefaults[property.Name]))
                return; // FormItem 上的显式值优先，不被 Form 覆盖

            switch (property.Name)
            {
                case nameof(LabelWidth):
                    // 只有当 FormItem 没有显式设置 LabelWidth 时才应用 Form 的值
                    if (value is GridLength labelWidth)
                    {
                        formItem.LabelWidth = labelWidth;
                        RecordFormApplied(formItem, property);
                    }
                    break;
                case nameof(LayoutMode):
                    if (value is FormItemLayoutMode layoutMode)
                    {
                        formItem.LayoutMode = layoutMode;
                        RecordFormApplied(formItem, property);
                    }
                    break;
                case nameof(ValidationTiming):
                    if (value is ValidationTiming validationTiming)
                    {
                        formItem.ValidationTiming = validationTiming;
                        RecordFormApplied(formItem, property);
                    }
                    break;
                case nameof(LabelHorizontalAlignment):
                    if (value is HorizontalAlignment labelHA)
                    {
                        formItem.LabelHorizontalAlignment = labelHA;
                        RecordFormApplied(formItem, property);
                    }
                    break;
                case nameof(LabelVerticalAlignment):
                    if (value is VerticalAlignment labelVA)
                    {
                        formItem.LabelVerticalAlignment = labelVA;
                        RecordFormApplied(formItem, property);
                    }
                    break;
                case nameof(ContentHorizontalAlignment):
                    if (value is HorizontalAlignment contentHA)
                    {
                        formItem.ContentHorizontalAlignment = contentHA;
                        RecordFormApplied(formItem, property);
                    }
                    break;
                case nameof(ContentVerticalAlignment):
                    if (value is VerticalAlignment contentVA)
                    {
                        formItem.ContentVerticalAlignment = contentVA;
                        RecordFormApplied(formItem, property);
                    }
                    break;
            }
        }
        catch
        {
            // 忽略单个属性应用异常，保证整体稳定性
        }
    }

    /// <summary>
    /// 可继承属性在 FormItem 上对应的属性实例（Form 同名属性是不同注册，须按名称映射到 FormItem 的属性）。
    /// </summary>
    private static readonly IReadOnlyDictionary<string, AvaloniaProperty> InheritedFormItemProperties =
        new Dictionary<string, AvaloniaProperty>
        {
            [nameof(LabelWidth)] = Av.FormItem.Controls.FormItem.LabelWidthProperty,
            [nameof(LayoutMode)] = Av.FormItem.Controls.FormItem.LayoutModeProperty,
            [nameof(ValidationTiming)] = Av.FormItem.Controls.FormItem.ValidationTimingProperty,
            [nameof(LabelHorizontalAlignment)] = Av.FormItem.Controls.FormItem.LabelHorizontalAlignmentProperty,
            [nameof(LabelVerticalAlignment)] = Av.FormItem.Controls.FormItem.LabelVerticalAlignmentProperty,
            [nameof(ContentHorizontalAlignment)] = Av.FormItem.Controls.FormItem.ContentHorizontalAlignmentProperty,
            [nameof(ContentVerticalAlignment)] = Av.FormItem.Controls.FormItem.ContentVerticalAlignmentProperty,
        };

    /// <summary>
    /// 可继承属性的 FormItem 默认值（按属性名索引；由探针实例读取，随属性注册保持同步）。
    /// </summary>
    private static readonly IReadOnlyDictionary<string, object?> InheritedPropertyDefaults = BuildInheritedPropertyDefaults();

    private static Dictionary<string, object?> BuildInheritedPropertyDefaults()
    {
        var probe = new Av.FormItem.Controls.FormItem();
        return new Dictionary<string, object?>
        {
            [nameof(LabelWidth)] = probe.LabelWidth,
            [nameof(LayoutMode)] = probe.LayoutMode,
            [nameof(ValidationTiming)] = probe.ValidationTiming,
            [nameof(LabelHorizontalAlignment)] = probe.LabelHorizontalAlignment,
            [nameof(LabelVerticalAlignment)] = probe.LabelVerticalAlignment,
            [nameof(ContentHorizontalAlignment)] = probe.ContentHorizontalAlignment,
            [nameof(ContentVerticalAlignment)] = probe.ContentVerticalAlignment,
        };
    }

    /// <summary>
    /// 记录 Form 已向该 FormItem 继承写入的属性（运行时再次变更可覆盖本地值）。
    /// </summary>
    private void RecordFormApplied(Av.FormItem.Controls.FormItem formItem, AvaloniaProperty property)
    {
        if (!_formAppliedProperties.TryGetValue(formItem, out var set))
        {
            set = new HashSet<AvaloniaProperty>();
            _formAppliedProperties[formItem] = set;
        }
        set.Add(property);
    }

    /// <summary>
    /// 判断该 FormItem 上的当前值是否由本 Form 先前继承写入。
    /// </summary>
    private bool WasAppliedByForm(Av.FormItem.Controls.FormItem formItem, AvaloniaProperty property)
        => _formAppliedProperties.TryGetValue(formItem, out var set) && set.Contains(property);

    #endregion

    #region 校验 API

    /// <summary>
    /// 异步校验所有 FormItem - 聚合结果
    /// </summary>
    public async Task<ValidationResult> ValidateAsync()
    {
        var formItems = GetFormItems();
        
        // 并发校验
        var validationTasks = formItems.Select(async item =>
        {
            var (isValid, errorMessage) = await item.TriggerValidationAsync();
            return isValid ? null : new ValidationError
            {
                FieldName = GetFieldName(item),
                ErrorMessage = errorMessage,
                FieldValue = GetFormItemValue(item)
            };
        }).ToArray();

        // 等待全部校验完成
        var validationResults = await Task.WhenAll(validationTasks);

        // 聚合结果
        var result = new ValidationResult
        {
            ValidationTime = DateTime.Now,
            ValidatedItemsCount = formItems.Count()
        };

        foreach (var error in validationResults.Where(r => r != null))
        {
            result.IsValid = false;
            result.Errors.Add(error!);
        }

        // 触发校验完成事件（异步）
        OnValidationCompleted(new ValidationCompletedEventArgs(result, true));

        return result;
    }

    /// <summary>
    /// 同步校验所有 FormItem
    /// </summary>
    public ValidationResult Validate()
    {
        var formItems = GetFormItems();
        
        var result = new ValidationResult
        {
            ValidationTime = DateTime.Now,
            ValidatedItemsCount = formItems.Count()
        };

        foreach (var item in formItems)
        {
            var errorRes = item.TriggerValidation();
            if (!errorRes.Result)
            {
                result.IsValid = false;
                result.Errors.Add(new ValidationError
                {
                    FieldName = GetFieldName(item),
                    ErrorMessage = errorRes.ErrorMsg,
                    FieldValue = GetFormItemValue(item)
                });
            }
        }

        // 触发校验完成事件（同步）
        OnValidationCompleted(new ValidationCompletedEventArgs(result, false));

        return result;
    }

    /// <summary>
    /// 获取所有 FormItem - 便捷方法
    /// </summary>
    public IEnumerable<Av.FormItem.Controls.FormItem> GetFormItems()
    {
        return Items?.OfType<Av.FormItem.Controls.FormItem>() ?? Enumerable.Empty<Av.FormItem.Controls.FormItem>();
    }

    /// <summary>
    /// 获取 FormItem 的字段显示名
    /// </summary>
    private string GetFieldName(Av.FormItem.Controls.FormItem formItem)
    {
        // 优先使用 Label
        if (!string.IsNullOrWhiteSpace(formItem.Label))
            return formItem.Label;

        if (!string.IsNullOrWhiteSpace(formItem.Name))
            return formItem.Name;

        // 否则使用备选名称
        return $"FormItem_{formItem.GetHashCode()}";
    }

    /// <summary>
    /// 获取 FormItem 的当前值
    /// </summary>
    private object? GetFormItemValue(Av.FormItem.Controls.FormItem formItem)
    {
        try
        {
            // 尝试从 DataContext + 绑定路径取值
            if (formItem.DataContext != null && formItem.ActualBinding is Avalonia.Data.Binding binding)
            {
                var propertyPath = binding.Path;
                if (!string.IsNullOrEmpty(propertyPath))
                {
                    var propertyName = propertyPath.Split('.').Last();
                    var property = formItem.DataContext.GetType().GetProperty(propertyName);
                    return property?.GetValue(formItem.DataContext);
                }
            }

            // 尝试从内容控件推断值
            return GetValueFromContent(formItem.Content);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// 从 Content 控件推断值
    /// </summary>
    private object? GetValueFromContent(object? content)
    {
        return content switch
        {
            Avalonia.Controls.TextBox textBox => textBox.Text,
            Avalonia.Controls.ComboBox comboBox => comboBox.SelectedItem,
            Avalonia.Controls.Primitives.ToggleButton toggleButton => toggleButton.IsChecked,
            Avalonia.Controls.Primitives.RangeBase rangeBase => rangeBase.Value,
            Avalonia.Controls.DatePicker datePicker => datePicker.SelectedDate,
            Avalonia.Controls.TimePicker timePicker => timePicker.SelectedTime,
            _ => null
        };
    }

    #endregion

    #region 事件触发

    /// <summary>
    /// 触发布局变更事件
    /// </summary>
    protected virtual void OnLayoutChanged(LayoutChangedEventArgs e)
    {
        LayoutChanged?.Invoke(this, e);
    }

    /// <summary>
    /// 触发校验完成事件
    /// </summary>
    protected virtual void OnValidationCompleted(ValidationCompletedEventArgs e)
    {
        ValidationCompleted?.Invoke(this, e);
    }

    #endregion

    #region Items 集合变更

    /// <summary>
    /// Items 集合变化时，重新布局
    /// </summary>
    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // 移除的 FormItem 不再受 Form 继承追踪
        if (e.OldItems != null)
        {
            foreach (var old in e.OldItems.OfType<Av.FormItem.Controls.FormItem>())
            {
                _formAppliedProperties.Remove(old);
            }
        }

        if (_pendingLayoutRequest) return;
        _pendingLayoutRequest = true;
        Dispatcher.UIThread.Post(() =>
        {
            _pendingLayoutRequest = false;
            UpdateCurrentLayout();
        });
    }

    #endregion

    #region 校验辅助

    /// <summary>
    /// 校验列数取值
    /// </summary>
    private static bool ValidateColumns(int columns)
    {
        return columns >= 1 && columns <= 24; // 参考常见 24 栅格系统
    }

    #endregion

    #region 便捷工具方法

    /// <summary>
    /// 根据名称获取 FormItem
    /// </summary>
    public Av.FormItem.Controls.FormItem? GetFormItem(string name)
    {
        return GetFormItems().FirstOrDefault(item => 
            string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// 获取当前断点的显示名称
    /// </summary>
    public string GetCurrentBreakpointDisplayName()
    {
        return _responsiveService.GetBreakpointDisplayName(_currentBreakpoint);
    }

    /// <summary>
    /// 获取当前断点的宽度范围描述
    /// </summary>
    public string GetCurrentBreakpointRange()
    {
        return _responsiveService.GetBreakpointRange(_currentBreakpoint);
    }

    /// <summary>
    /// 强制重新布局
    /// </summary>
    public void InvalidateLayout()
    {
        Dispatcher.UIThread.Post(() => UpdateCurrentLayout());
    }

    #endregion

    #region 资源释放

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        
        // 释放资源
        _resizeDebounceTimer?.Stop();
        _boundsSubscription?.Dispose();
        
        if (Items != null)
        {
            Items.CollectionChanged -= OnItemsCollectionChanged;
        }
        
        this.PropertyChanged -= OnPropertyChanged;
        this.PropertyChanged -= OnBoundsChanged;
    }

    #endregion
}