using Avalonia;
using Avalonia.Controls;
using Av.Columns;
using Av.Tree;
using Av.SelectTree.Search;
using System;
using System.Collections;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Av.SelectTree;

public partial class AvSelectTree
{
    // ============ 数据（直通 Av.Tree） ============

    /// <summary>扁平树数据（Id/ParentId 字段建树，直通 Av.Tree；面板数据快照属主）。</summary>
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<AvSelectTree, IEnumerable?>(nameof(ItemsSource));

    /// <summary>
    /// 扁平树数据源（按 <see cref="IdField"/> 与 <see cref="ParentIdField"/> 建树）。
    /// </summary>
    public IEnumerable? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>节点主键字段名（直通 Av.Tree，默认 "Id"）。</summary>
    public static readonly StyledProperty<string> IdFieldProperty =
        AvaloniaProperty.Register<AvSelectTree, string>(nameof(IdField), "Id");

    /// <summary>
    /// 节点主键字段名，默认 <c>Id</c>。
    /// </summary>
    public string IdField
    {
        get => GetValue(IdFieldProperty);
        set => SetValue(IdFieldProperty, value);
    }

    /// <summary>父节点键字段名（直通 Av.Tree，默认 "ParentId"；无匹配父的节点按根处理）。</summary>
    public static readonly StyledProperty<string> ParentIdFieldProperty =
        AvaloniaProperty.Register<AvSelectTree, string>(nameof(ParentIdField), "ParentId");

    /// <summary>
    /// 父节点键字段名，默认 <c>ParentId</c>。
    /// </summary>
    public string ParentIdField
    {
        get => GetValue(ParentIdFieldProperty);
        set => SetValue(ParentIdFieldProperty, value);
    }

    /// <summary>列集合（直通 Av.Tree，契约 §5.1；多选时 Tree 会原位插入 SelectionColumn——
    /// 多面板共用同一实例会互相污染，使用方须为每个面板提供独立 Columns 实例）。</summary>
    public static readonly StyledProperty<ObservableCollection<BaseColumn>?> ColumnsProperty =
        AvaloniaProperty.Register<AvSelectTree, ObservableCollection<BaseColumn>?>(nameof(Columns));

    /// <summary>
    /// 列集合；多选时需为每个面板提供独立实例，避免勾选列互相污染。
    /// </summary>
    public ObservableCollection<BaseColumn>? Columns
    {
        get => GetValue(ColumnsProperty);
        set => SetValue(ColumnsProperty, value);
    }

    /// <summary>树形缩进列（内容列）的列 Binding 名（直通 Av.Tree；null = 首个非勾选列）。</summary>
    public static readonly StyledProperty<string?> TreeCellBindingProperty =
        AvaloniaProperty.Register<AvSelectTree, string?>(nameof(TreeCellBinding));

    /// <summary>
    /// 树形缩进列的列绑定名；为 <c>null</c> 时使用首个非勾选列。
    /// </summary>
    public string? TreeCellBinding
    {
        get => GetValue(TreeCellBindingProperty);
        set => SetValue(TreeCellBindingProperty, value);
    }

    // ============ 展开语义 ============

    /// <summary>还原/初始展开语义（直通 Av.Tree.ExpandAll，默认 true=全展开；§18#4 清空关键字按此还原）。</summary>
    public static readonly StyledProperty<bool> ExpandAllProperty =
        AvaloniaProperty.Register<AvSelectTree, bool>(nameof(ExpandAll), true);

    /// <summary>
    /// 初始/清空检索后是否全展开，默认 <c>true</c>。
    /// </summary>
    public bool ExpandAll
    {
        get => GetValue(ExpandAllProperty);
        set => SetValue(ExpandAllProperty, value);
    }

    // ============ 选择 ============

    /// <summary>多选（勾选列/行切换，§18#3 行点击同勾选）；最终以外壳 IsMultiSelect 为准并 Warn（契约 §4.2）。</summary>
    public static readonly StyledProperty<bool> IsMultipleProperty =
        AvaloniaProperty.Register<AvSelectTree, bool>(nameof(IsMultiple), false);

    /// <summary>
    /// 是否多选；存在宿主外壳时以外壳的 IsMultiSelect 为准。
    /// </summary>
    public bool IsMultiple
    {
        get => GetValue(IsMultipleProperty);
        set => SetValue(IsMultipleProperty, value);
    }

    /// <summary>树选择模式（直通 Av.Tree：Independent/Cascading/Constrained）；外壳单选时仅 Cascading 冲突并 Warn（§9）。</summary>
    public static readonly StyledProperty<TreeSelectionMode> SelectionModeProperty =
        AvaloniaProperty.Register<AvSelectTree, TreeSelectionMode>(nameof(SelectionMode), TreeSelectionMode.Independent);

    /// <summary>
    /// 树选择模式：独立、级联或受限。
    /// </summary>
    public TreeSelectionMode SelectionMode
    {
        get => GetValue(SelectionModeProperty);
        set => SetValue(SelectionModeProperty, value);
    }

    /// <summary>限制选择类型（直通 Av.Tree，仅 SelectionMode=Constrained 生效）：LeafNodesOnly = 禁用非叶节点
    /// （只有末级可选，点上级退化为展开/折叠）；SpecificLevel = 只有指定层级可选；MaxCount = 数量上限。</summary>
    public static readonly StyledProperty<ConstrainedSelectionType> ConstrainedSelectionTypeProperty =
        AvaloniaProperty.Register<AvSelectTree, ConstrainedSelectionType>(nameof(ConstrainedSelectionType), ConstrainedSelectionType.MaxCount);

    /// <summary>
    /// 受限模式下的限制类型：最大数量、仅叶节点或指定层级。
    /// </summary>
    public ConstrainedSelectionType ConstrainedSelectionType
    {
        get => GetValue(ConstrainedSelectionTypeProperty);
        set => SetValue(ConstrainedSelectionTypeProperty, value);
    }

    /// <summary>最大选择数量（直通 Av.Tree，仅 Constrained+MaxCount 生效；默认 int.MaxValue = 不限）。</summary>
    public static readonly StyledProperty<int> MaxSelectionCountProperty =
        AvaloniaProperty.Register<AvSelectTree, int>(nameof(MaxSelectionCount), int.MaxValue);

    /// <summary>
    /// 最大选择数量，默认 <see cref="int.MaxValue"/>（不限）。
    /// </summary>
    public int MaxSelectionCount
    {
        get => GetValue(MaxSelectionCountProperty);
        set => SetValue(MaxSelectionCountProperty, value);
    }

    /// <summary>可选择的目标层级（直通 Av.Tree，仅 Constrained+SpecificLevel 生效；0 = 根层）。</summary>
    public static readonly StyledProperty<int> SelectableSpecificLevelProperty =
        AvaloniaProperty.Register<AvSelectTree, int>(nameof(SelectableSpecificLevel), 0);

    /// <summary>
    /// 指定可选层级（0 为根层），仅在受限模式的指定层级类型下生效。
    /// </summary>
    public int SelectableSpecificLevel
    {
        get => GetValue(SelectableSpecificLevelProperty);
        set => SetValue(SelectableSpecificLevelProperty, value);
    }

    /// <summary>节点可选性的数据成员名（直通 Av.Tree）：数据对象上的布尔属性（支持一层路径），
    /// 取值为 false 即该节点被禁用（行文字置灰、勾选框禁用、点击不改变选中）。null = 不做数据级判定。</summary>
    public static readonly StyledProperty<string?> IsSelectableMemberProperty =
        AvaloniaProperty.Register<AvSelectTree, string?>(nameof(IsSelectableMember));

    /// <summary>
    /// 节点可选性的数据成员名；取值为 <c>false</c> 时该节点禁用。
    /// </summary>
    public string? IsSelectableMember
    {
        get => GetValue(IsSelectableMemberProperty);
        set => SetValue(IsSelectableMemberProperty, value);
    }

    /// <summary>节点可选性谓词（直通 Av.Tree）：返回 false 即该节点被禁用（如"停用机构不可选"这类运行时规则）。
    /// 与 <see cref="IsSelectableMember"/> 同时配置时两者都需通过（AND）。</summary>
    public static readonly StyledProperty<Func<object, bool>?> SelectablePredicateProperty =
        AvaloniaProperty.Register<AvSelectTree, Func<object, bool>?>(nameof(SelectablePredicate));

    /// <summary>
    /// 节点可选性谓词；返回 <c>false</c> 时该节点禁用。
    /// </summary>
    public Func<object, bool>? SelectablePredicate
    {
        get => GetValue(SelectablePredicateProperty);
        set => SetValue(SelectablePredicateProperty, value);
    }

    /// <summary>勾选写回数据属性名（契约 §5.1 占位。诚实边界：Av.Tree 选择态真相在内部 TreeNode，
    /// 不写回用户对象——本属性为契约对齐保留，勾选镜像 = 外壳 SelectedItems 数据对象列表）。</summary>
    public static readonly StyledProperty<string> SelectionBindingPathProperty =
        AvaloniaProperty.Register<AvSelectTree, string>(nameof(SelectionBindingPath), "IsSelected");

    /// <summary>
    /// 勾选写回数据属性名（契约占位，默认 <c>IsSelected</c>）。
    /// </summary>
    public string SelectionBindingPath
    {
        get => GetValue(SelectionBindingPathProperty);
        set => SetValue(SelectionBindingPathProperty, value);
    }

    // ============ 检索 ============

    /// <summary>参与检索列白名单（空 = 默认仅树内容列 TreeCellBinding + AttachedSearchMembers；非空 = 仅白名单内成员 + 附带列）。</summary>
    public static readonly StyledProperty<ObservableCollection<string>?> SearchColumnsProperty =
        AvaloniaProperty.Register<AvSelectTree, ObservableCollection<string>?>(nameof(SearchColumns));

    /// <summary>
    /// 参与检索的列白名单；为空时使用默认检索列集合。
    /// </summary>
    public ObservableCollection<string>? SearchColumns
    {
        get => GetValue(SearchColumnsProperty);
        set => SetValue(SearchColumnsProperty, value);
    }

    /// <summary>附带检索数据列（编码/别名等：参与匹配但不显示；默认检索集恒追加）。</summary>
    public static readonly StyledProperty<ObservableCollection<string>?> AttachedSearchMembersProperty =
        AvaloniaProperty.Register<AvSelectTree, ObservableCollection<string>?>(nameof(AttachedSearchMembers));

    /// <summary>
    /// 附带检索数据列（参与匹配但不显示）。
    /// </summary>
    public ObservableCollection<string>? AttachedSearchMembers
    {
        get => GetValue(AttachedSearchMembersProperty);
        set => SetValue(AttachedSearchMembersProperty, value);
    }

    /// <summary>个性化检索服务（null = 默认规则 AvDefaultSelectTreeSearchProvider，§3.3 扩展点）。</summary>
    public static readonly StyledProperty<IAvSelectTreeSearchProvider?> SearchProviderProperty =
        AvaloniaProperty.Register<AvSelectTree, IAvSelectTreeSearchProvider?>(nameof(SearchProvider));

    /// <summary>
    /// 个性化检索服务；为 <c>null</c> 时使用默认检索实现。
    /// </summary>
    public IAvSelectTreeSearchProvider? SearchProvider
    {
        get => GetValue(SearchProviderProperty);
        set => SetValue(SearchProviderProperty, value);
    }

    /// <summary>筛选时是否强制展开命中路径（默认 true；清空关键字按 §18#4 ExpandAll 还原）。</summary>
    public static readonly StyledProperty<bool> AutoExpandOnFilterProperty =
        AvaloniaProperty.Register<AvSelectTree, bool>(nameof(AutoExpandOnFilter), true);

    /// <summary>
    /// 筛选时是否自动展开命中路径，默认 <c>true</c>。
    /// </summary>
    public bool AutoExpandOnFilter
    {
        get => GetValue(AutoExpandOnFilterProperty);
        set => SetValue(AutoExpandOnFilterProperty, value);
    }

    // ============ 视觉（直通 Av.Tree） ============

    /// <summary>表头行高（直通 Av.Tree，默认 40px）。</summary>
    public static readonly StyledProperty<GridLength> HeaderRowHeightProperty =
        AvaloniaProperty.Register<AvSelectTree, GridLength>(nameof(HeaderRowHeight), new GridLength(40, GridUnitType.Pixel));

    /// <summary>
    /// 表头行高，默认 <c>40</c> 像素。
    /// </summary>
    public GridLength HeaderRowHeight
    {
        get => GetValue(HeaderRowHeightProperty);
        set => SetValue(HeaderRowHeightProperty, value);
    }

    /// <summary>表体行高（直通 Av.Tree，默认 36px；像素值 + ≥80 平铺节点启用行虚拟化）。</summary>
    public static readonly StyledProperty<GridLength> BodyRowHeightProperty =
        AvaloniaProperty.Register<AvSelectTree, GridLength>(nameof(BodyRowHeight), new GridLength(36, GridUnitType.Pixel));

    /// <summary>
    /// 表体行高，默认 <c>36</c> 像素。
    /// </summary>
    public GridLength BodyRowHeight
    {
        get => GetValue(BodyRowHeightProperty);
        set => SetValue(BodyRowHeightProperty, value);
    }

    /// <summary>树表头开关（直通 Av.Tree.RenderHeader）。默认 null = 自动：可见列数 ≥2（多列需要列头语义，
    /// 多选含勾选列时保留表头全选入口）显示表头；单内容列隐藏——弹出层纯树形内容 = 传统下拉树形态。
    /// 显式 true/false 覆盖自动判定。</summary>
    public static readonly StyledProperty<bool?> ShowHeaderProperty =
        AvaloniaProperty.Register<AvSelectTree, bool?>(nameof(ShowHeader), null);

    /// <summary>
    /// 是否显示树表头；为 <c>null</c> 时按可见列数自动判定，显式布尔值覆盖自动判定。
    /// </summary>
    public bool? ShowHeader
    {
        get => GetValue(ShowHeaderProperty);
        set => SetValue(ShowHeaderProperty, value);
    }

    /// <summary>空态文案（无数据 / 检索无命中共用，默认 "无匹配数据" 由 Base 样式注入）。</summary>
    public static readonly StyledProperty<string> EmptyTextProperty =
        AvaloniaProperty.Register<AvSelectTree, string>(nameof(EmptyText), "");

    /// <summary>
    /// 空态文案（无数据或检索无命中时显示）。
    /// </summary>
    public string EmptyText
    {
        get => GetValue(EmptyTextProperty);
        set => SetValue(EmptyTextProperty, value);
    }

    // ============ 命令逃生口（直通 Av.Tree） ============

    /// <summary>行点击命令（直通 Av.Tree。面板内部占用 Tree.RowClickCommand 实现 §18#3 多选行点击同勾选，
    /// 使用方命令在此组合链上追加执行——参数与 Tree 行点击一致（匿名对象 RowData/Column/TreeNode））。</summary>
    public static readonly StyledProperty<ICommand?> RowClickCommandProperty =
        AvaloniaProperty.Register<AvSelectTree, ICommand?>(nameof(RowClickCommand));

    /// <summary>
    /// 行点击命令，参数与底层树的点击参数一致。
    /// </summary>
    public ICommand? RowClickCommand
    {
        get => GetValue(RowClickCommandProperty);
        set => SetValue(RowClickCommandProperty, value);
    }

    /// <summary>行选中状态变化命令（直通 Av.Tree，参数 = 行数据对象；勾选列切换与行点击均触发）。</summary>
    public static readonly StyledProperty<ICommand?> ItemCheckStatusChangedCommandProperty =
        AvaloniaProperty.Register<AvSelectTree, ICommand?>(nameof(ItemCheckStatusChangedCommand));

    /// <summary>
    /// 行选中状态变化命令，参数为行数据对象。
    /// </summary>
    public ICommand? ItemCheckStatusChangedCommand
    {
        get => GetValue(ItemCheckStatusChangedCommandProperty);
        set => SetValue(ItemCheckStatusChangedCommandProperty, value);
    }

    /// <summary>全选/取消全选命令（直通 Av.Tree，参数 = bool）。</summary>
    public static readonly StyledProperty<ICommand?> AllItemCheckStatusChangedCommandProperty =
        AvaloniaProperty.Register<AvSelectTree, ICommand?>(nameof(AllItemCheckStatusChangedCommand));

    /// <summary>
    /// 全选/取消全选命令，参数为布尔值。
    /// </summary>
    public ICommand? AllItemCheckStatusChangedCommand
    {
        get => GetValue(AllItemCheckStatusChangedCommandProperty);
        set => SetValue(AllItemCheckStatusChangedCommandProperty, value);
    }
}
