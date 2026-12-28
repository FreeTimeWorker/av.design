using Avalonia;
using Avalonia.Controls;
using Av.Columns;
using System.Collections;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Av.SelectTable;

/// <summary>表格筛选执行方（§9.0 L0/L1/L2 分级落地用）。</summary>
public enum SelectTableFilterMode
{
    /// <summary>客户端本地跨列 Contains（骨架已实现，§9.1）。</summary>
    Client,
    /// <summary>服务端 Loader 执行（G1.3 落地；骨架期选择 Server 仅提示未实现）。</summary>
    Server,
}

public partial class AvSelectTable
{
    // ---------- 数据 ----------

    /// <summary>表格数据源（客户端模式全量；服务端模式 = 当前已加载结果集，G1.3 loader 回填）。</summary>
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<AvSelectTable, IEnumerable?>(nameof(ItemsSource));

    /// <summary>
    /// 表格数据源。
    /// </summary>
    public IEnumerable? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>Av.Columns 列集合（实例化后直通 DataGrid.Columns；DataGrid 多选托管会原位增删 SelectionColumn）。</summary>
    public static readonly StyledProperty<ObservableCollection<BaseColumn>?> ColumnsProperty =
        AvaloniaProperty.Register<AvSelectTable, ObservableCollection<BaseColumn>?>(nameof(Columns));

    /// <summary>
    /// 列集合。
    /// </summary>
    public ObservableCollection<BaseColumn>? Columns
    {
        get => GetValue(ColumnsProperty);
        set => SetValue(ColumnsProperty, value);
    }

    /// <summary>为 true 且 Columns 未显式提供时，按数据项公共可读属性自动生成只读文本列（§18#6 已定：需要）。</summary>
    public static readonly StyledProperty<bool> AutoGenerateColumnsProperty =
        AvaloniaProperty.Register<AvSelectTable, bool>(nameof(AutoGenerateColumns), false);

    /// <summary>
    /// 是否在未显式提供列时按数据项公共属性自动生成列。
    /// </summary>
    public bool AutoGenerateColumns
    {
        get => GetValue(AutoGenerateColumnsProperty);
        set => SetValue(AutoGenerateColumnsProperty, value);
    }

    // ---------- 选择 ----------

    /// <summary>面板声明多选。最终行为以外壳 Select.IsMultiSelect 为准（二者不一致时以外壳为准并 Warn）。</summary>
    public static readonly StyledProperty<bool> IsMultipleProperty =
        AvaloniaProperty.Register<AvSelectTable, bool>(nameof(IsMultiple), false);

    /// <summary>
    /// 面板声明多选；存在宿主外壳时以外壳设置为准。
    /// </summary>
    public bool IsMultiple
    {
        get => GetValue(IsMultipleProperty);
        set => SetValue(IsMultipleProperty, value);
    }

    /// <summary>勾选写回数据对象的属性名（对齐 DataGrid SelectionColumn.BindingPath 默认值）。</summary>
    public static readonly StyledProperty<string> SelectionBindingPathProperty =
        AvaloniaProperty.Register<AvSelectTable, string>(nameof(SelectionBindingPath), "IsSelected");

    /// <summary>
    /// 勾选写回数据对象的属性名，默认 <c>IsSelected</c>。
    /// </summary>
    public string SelectionBindingPath
    {
        get => GetValue(SelectionBindingPathProperty);
        set => SetValue(SelectionBindingPathProperty, value);
    }

    /// <summary>打开面板时定位并高亮"当前值所在行"（单选；DataGrid 行高亮机制 = CurrentEditingRow）。</summary>
    public static readonly StyledProperty<bool> SelectedRowVisualProperty =
        AvaloniaProperty.Register<AvSelectTable, bool>(nameof(SelectedRowVisual), true);

    /// <summary>
    /// 打开面板时是否定位并高亮当前值所在行（单选）。
    /// </summary>
    public bool SelectedRowVisual
    {
        get => GetValue(SelectedRowVisualProperty);
        set => SetValue(SelectedRowVisualProperty, value);
    }

    // ---------- 搜索 / 过滤 ----------

    /// <summary>客户端过滤参与列白名单（绑定路径）。null 或空 = 所有非 Selection 列参与（默认直筛全部列；
    /// 需要"关闭过滤"请用外壳 IsFilterEnabled=false 掐断输入通道）。</summary>
    public static readonly StyledProperty<ObservableCollection<string>?> FilterColumnsProperty =
        AvaloniaProperty.Register<AvSelectTable, ObservableCollection<string>?>(nameof(FilterColumns));

    /// <summary>
    /// 客户端过滤参与列白名单；为空时所有非选择列参与过滤。
    /// </summary>
    public ObservableCollection<string>? FilterColumns
    {
        get => GetValue(FilterColumnsProperty);
        set => SetValue(FilterColumnsProperty, value);
    }

    /// <summary>过滤执行方（Client = 本地跨列 Contains；Server = G1.3）。</summary>
    public static readonly StyledProperty<SelectTableFilterMode> FilterModeProperty =
        AvaloniaProperty.Register<AvSelectTable, SelectTableFilterMode>(nameof(FilterMode), SelectTableFilterMode.Client);

    /// <summary>
    /// 过滤执行方：客户端本地过滤或服务端加载器过滤，默认客户端。
    /// </summary>
    public SelectTableFilterMode FilterMode
    {
        get => GetValue(FilterModeProperty);
        set => SetValue(FilterModeProperty, value);
    }

    /// <summary>客户端过滤大小写敏感。</summary>
    public static readonly StyledProperty<bool> CaseSensitiveProperty =
        AvaloniaProperty.Register<AvSelectTable, bool>(nameof(CaseSensitive), false);

    /// <summary>
    /// 客户端过滤是否大小写敏感，默认 <c>false</c>。
    /// </summary>
    public bool CaseSensitive
    {
        get => GetValue(CaseSensitiveProperty);
        set => SetValue(CaseSensitiveProperty, value);
    }

    /// <summary>服务端模式过滤防抖毫秒数。</summary>
    public static readonly StyledProperty<int> DebounceMillisecondsProperty =
        AvaloniaProperty.Register<AvSelectTable, int>(nameof(DebounceMilliseconds), 250);

    /// <summary>
    /// 服务端模式过滤防抖毫秒数，默认 <c>250</c>。
    /// </summary>
    public int DebounceMilliseconds
    {
        get => GetValue(DebounceMillisecondsProperty);
        set => SetValue(DebounceMillisecondsProperty, value);
    }

    /// <summary>服务端查询委托（§10 v0.2）：接收查询（FilterText + Conditions + 分页）返回结果集。
    /// FilterMode=Server 且为空 → 操作时报错态（LoadError）。G1.3 落地。</summary>
    public static readonly StyledProperty<Func<AvSelectTableQuery, CancellationToken, Task<AvSelectTableResult>>?> ItemsLoaderProperty =
        AvaloniaProperty.Register<AvSelectTable, Func<AvSelectTableQuery, CancellationToken, Task<AvSelectTableResult>>?>(nameof(ItemsLoader));

    /// <summary>
    /// 服务端查询委托；服务端模式下为空时查询会进入错误态。
    /// </summary>
    public Func<AvSelectTableQuery, CancellationToken, Task<AvSelectTableResult>>? ItemsLoader
    {
        get => GetValue(ItemsLoaderProperty);
        set => SetValue(ItemsLoaderProperty, value);
    }

    /// <summary>L2 条件筛选表单内容（G1.5，§18#7 定稿：表单所有权归使用方，面板只提供常驻表单区与条件下发通道）。
    /// 使用方自建字段控件（含"查询/重置"按钮），按钮事件中组装 <see cref="AvSelectTableCondition"/> 列表赋给
    /// <see cref="Conditions"/> 触发服务端重查。null = 不显示表单区。</summary>
    public static readonly StyledProperty<object?> FilterFormContentProperty =
        AvaloniaProperty.Register<AvSelectTable, object?>(nameof(FilterFormContent));

    /// <summary>
    /// 顶部条件筛选表单内容；为 <c>null</c> 时不显示表单区。
    /// </summary>
    public object? FilterFormContent
    {
        get => GetValue(FilterFormContentProperty);
        set => SetValue(FilterFormContentProperty, value);
    }

    /// <summary>L2 当前生效条件组（AND 语义，§18#10 已定：与 L1 关键字合并下发）。引用替换即触发：
    /// FilterMode=Server → 取消在途/待发加载并按新条件重查页 0；FilterMode=Client → 忽略（L2 条件由服务端求值，
    /// 契约 §9.0，本地模式无求值器）。null/空 = 无条件。打开面板/关键字重查/滚动翻页均携带本组（打开不清空，
    /// 对齐"表单状态归使用方"语义）。</summary>
    public static readonly StyledProperty<System.Collections.Generic.IReadOnlyList<AvSelectTableCondition>?> ConditionsProperty =
        AvaloniaProperty.Register<AvSelectTable, System.Collections.Generic.IReadOnlyList<AvSelectTableCondition>?>(nameof(Conditions));

    /// <summary>
    /// 当前生效的条件组（AND 语义）；引用替换时按过滤模式触发重新查询。
    /// </summary>
    public System.Collections.Generic.IReadOnlyList<AvSelectTableCondition>? Conditions
    {
        get => GetValue(ConditionsProperty);
        set => SetValue(ConditionsProperty, value);
    }

    // ---------- 视觉 ----------

    /// <summary>透传 DataGrid 行高（GridLength 语义）。</summary>
    public static readonly StyledProperty<GridLength> HeaderRowHeightProperty =
        AvaloniaProperty.Register<AvSelectTable, GridLength>(nameof(HeaderRowHeight), new GridLength(40, GridUnitType.Pixel));

    /// <summary>
    /// 透传给内部表格的表头行高，默认 <c>40</c> 像素。
    /// </summary>
    public GridLength HeaderRowHeight
    {
        get => GetValue(HeaderRowHeightProperty);
        set => SetValue(HeaderRowHeightProperty, value);
    }

    /// <summary>透传 DataGrid 行高（GridLength 语义）。</summary>
    public static readonly StyledProperty<GridLength> BodyRowHeightProperty =
        AvaloniaProperty.Register<AvSelectTable, GridLength>(nameof(BodyRowHeight), new GridLength(36, GridUnitType.Pixel));

    /// <summary>
    /// 透传给内部表格的表体行高，默认 <c>36</c> 像素。
    /// </summary>
    public GridLength BodyRowHeight
    {
        get => GetValue(BodyRowHeightProperty);
        set => SetValue(BodyRowHeightProperty, value);
    }

    /// <summary>空态文本（无数据 / 过滤无结果共用）。</summary>
    public static readonly StyledProperty<string> EmptyTextProperty =
        AvaloniaProperty.Register<AvSelectTable, string>(nameof(EmptyText), "无匹配数据");

    /// <summary>
    /// 空态文本（无数据或过滤无结果时共用）。
    /// </summary>
    public string EmptyText
    {
        get => GetValue(EmptyTextProperty);
        set => SetValue(EmptyTextProperty, value);
    }

    // ---------- 事件透传（逃生口，桥接走内部事件通道） ----------

    /// <summary>透传 DataGrid.RowClickCommand（参数 = { RowData, Column }）。面板桥接不占用该通道。</summary>
    public static readonly StyledProperty<ICommand?> RowClickCommandProperty =
        AvaloniaProperty.Register<AvSelectTable, ICommand?>(nameof(RowClickCommand));

    /// <summary>
    /// 透传给内部表格的行点击命令。
    /// </summary>
    public ICommand? RowClickCommand
    {
        get => GetValue(RowClickCommandProperty);
        set => SetValue(RowClickCommandProperty, value);
    }

    /// <summary>透传 DataGrid.ItemCheckStatusChangedCommand（参数 = 行数据对象）。</summary>
    public static readonly StyledProperty<ICommand?> ItemCheckStatusChangedCommandProperty =
        AvaloniaProperty.Register<AvSelectTable, ICommand?>(nameof(ItemCheckStatusChangedCommand));

    /// <summary>
    /// 透传给内部表格的行勾选状态变化命令。
    /// </summary>
    public ICommand? ItemCheckStatusChangedCommand
    {
        get => GetValue(ItemCheckStatusChangedCommandProperty);
        set => SetValue(ItemCheckStatusChangedCommandProperty, value);
    }

    /// <summary>提交选择命令（参数 = <see cref="SelectTableSelectionSubmittedEventArgs"/>）。与
    /// <see cref="SelectionSubmitted"/> 事件同源，MVVM 场景二选一即可（通常挂在顶部插槽的「确定」按钮上，
    /// 按钮 Click 里也可直接调 <c>CommitSelection()</c>）。</summary>
    public static readonly StyledProperty<ICommand?> SelectionSubmittedCommandProperty =
        AvaloniaProperty.Register<AvSelectTable, ICommand?>(nameof(SelectionSubmittedCommand));

    /// <summary>
    /// 提交选择命令，参数为 <see cref="SelectTableSelectionSubmittedEventArgs"/>。
    /// </summary>
    public ICommand? SelectionSubmittedCommand
    {
        get => GetValue(SelectionSubmittedCommandProperty);
        set => SetValue(SelectionSubmittedCommandProperty, value);
    }
}
