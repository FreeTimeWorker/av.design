using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.VisualTree;
using Av.Columns;
using Av.Tree;
using Av.SelectTree.Search;
using System.Collections;
using System.Windows.Input;
using TreeControl = Av.Tree.Tree;

namespace Av.SelectTree;

/// <summary>
/// AvSelectTree = Select(外壳 DropDownContent 让位) + Av.Tree(虚拟化) 的下拉树选择面板（G2.2 骨架 + G2.3 检索）。
/// 规格：Document/Av.SelectTree.md——与 AvSelectTable 同契约：面板只做"展示 + 上报 + 检索保树"，
/// 选中状态机/值映射/回显/弹层开关归 Select 外壳（Select.Host 附加属性注入，调 SelectSingleItem/ToggleItemSelection）。
/// v0.1 能力：数据/列/视觉直通 Av.Tree（扁平 Id/ParentId 建树）；L0 单列直筛（外壳输入 → ApplyFilter）——
/// 默认检索规则 = 原文/全拼/简拼/附带列（TinyPinyin，可注入 IAvSelectTreeSearchProvider 覆盖，§3.3）；
/// 命中保树（HITS ∪ 祖先闭包 = VISIBLE 整树重建，§4/§18#2）；清空关键字还原全量 + 按 ExpandAll 还原（§18#4）；
/// 选择桥接：单选点行收起回显；多选勾选列与行点击同效 toggle（§18#3）；开面板多选按外壳 SelectedItems 复勾。
/// 诚实边界（v0.1）：Tree 无半选态表达 → 级联"半选父上报外壳 Tag"（§18#7）未实现（§15#6 记录）；
/// 单选打开不定位高亮当前值行（Tree 平铺序/展开态外部不可见，需镜像展开态，后续评估）；
/// 面板键盘导航/滚动定位未做（Tree 无内建，§11 待评估）；懒加载树检索非目标（§15#1）。
/// </summary>
public partial class AvSelectTree : TemplatedControl, Av.Select.IAvSelectDropDownPanel
{
    private const string PartTree = "PART_Tree";
    private const string PartTreeHost = "PART_TreeHost";
    private const string PartEmptyText = "PART_EmptyText";

    private TreeControl? _tree;
    private Grid? _treeHost;
    private TextBlock? _emptyText;
    private bool _itemCheckSubscribed;
    private bool _openRequestedWhileDetached;
    private bool _restoringSelection;

    private List<object>? _fullItems;
    private string? _filterKeyword;
    private RelayCommand? _rowClickRelay;

    static AvSelectTree()
    {
        ItemsSourceProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.OnItemsSourceChanged());
        IdFieldProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.OnTreeOptionsChanged());
        ParentIdFieldProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.OnTreeOptionsChanged());
        ColumnsProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.OnColumnsChanged());
        TreeCellBindingProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.OnTreeOptionsChanged());
        IsMultipleProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.OnIsMultipleChanged());
        SelectionModeProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.PushAllToTree());
        ConstrainedSelectionTypeProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.PushVisualPropsToTree());
        MaxSelectionCountProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.PushVisualPropsToTree());
        SelectableSpecificLevelProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.PushVisualPropsToTree());
        IsSelectableMemberProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.PushVisualPropsToTree());
        SelectablePredicateProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.PushVisualPropsToTree());
        SearchColumnsProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.OnSearchOptionsChanged());
        AttachedSearchMembersProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.OnSearchOptionsChanged());
        SearchProviderProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.OnSearchOptionsChanged());
        AutoExpandOnFilterProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.OnExpandOptionChanged());
        ExpandAllProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.OnExpandOptionChanged());
        HeaderRowHeightProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.PushVisualPropsToTree());
        BodyRowHeightProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.PushVisualPropsToTree());
        ShowHeaderProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.PushVisualPropsToTree());
        RowClickCommandProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.PushCommandsToTree());
        ItemCheckStatusChangedCommandProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.PushCommandsToTree());
        AllItemCheckStatusChangedCommandProperty.Changed.AddClassHandler<AvSelectTree>((p, _) => p.PushCommandsToTree());
    }

    /// <summary>
    /// 初始化 <see cref="AvSelectTree"/> 实例，确保列集合与检索集合已创建。
    /// </summary>
    public AvSelectTree()
    {
        Columns ??= new System.Collections.ObjectModel.ObservableCollection<BaseColumn>();
        SearchColumns ??= new System.Collections.ObjectModel.ObservableCollection<string>();
        AttachedSearchMembers ??= new System.Collections.ObjectModel.ObservableCollection<string>();
        Focusable = true;
        IsTabStop = true;
        SyncAutomationName();
        AddHandler(KeyDownEvent, OnPanelKeyDown, RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    private string? _autoAutomationName;

    private void SyncAutomationName()
    {
        var current = AutomationProperties.GetName(this);
        if (!string.IsNullOrEmpty(current) && current != _autoAutomationName) return;

        var next = !string.IsNullOrWhiteSpace(Name) ? Name!.Trim() : "树选择面板";
        _autoAutomationName = next;
        if (current != next) AutomationProperties.SetName(this, next);
    }

    private void OnPanelKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Tab)
        {
            if (TryMoveFocusWithinPanel((e.KeyModifiers & KeyModifiers.Shift) != 0))
            {
                e.Handled = true;
            }
            return;
        }

        if (e.Key == Key.Escape)
        {
            if (HasOpenNestedPopup()) return;
            if (Host is { IsDropDownOpen: true } host)
            {
                host.IsDropDownOpen = false;
                host.Focus();
                e.Handled = true;
            }
        }
    }

    private bool HasOpenNestedPopup()
    {
        foreach (var popup in this.GetVisualDescendants().OfType<Popup>())
        {
            if (popup.IsOpen) return true;
        }
        return false;
    }

    /// <summary>Tab/Shift+Tab 在面板内循环移动焦点，避免弹层内焦点逃逸到外层页面。</summary>
    private bool TryMoveFocusWithinPanel(bool shift)
    {
        var focusable = this.GetVisualDescendants().OfType<Control>()
            .Where(c => !ReferenceEquals(c, this) && c.Focusable && c.IsEffectivelyEnabled &&
                        c.IsEffectivelyVisible && c.IsAttachedToVisualTree())
            .ToList();
        if (focusable.Count == 0)
        {
            Focus();
            return true;
        }

        var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Control;
        var index = focused is null ? -1 : focusable.IndexOf(focused);
        if (index < 0)
        {
            focusable[shift ? ^1 : 0].Focus();
            return true;
        }

        var next = (index + (shift ? -1 : 1) + focusable.Count) % focusable.Count;
        focusable[next].Focus();
        return true;
    }

    /// <summary>宿主 Select 外壳（Select.Host 附加属性，随 DropDownContent 挂载注入）。裸面板（无外壳）时为空。</summary>
    public Av.Select.Select? Host => Av.Select.Select.GetHost(this);

    /// <summary>单选/多选最终裁决：外壳 IsMultiSelect 优先（契约 §4.2），面板 IsMultiple 仅裸面板生效。</summary>
    private bool EffectiveIsMultiple
    {
        get
        {
            var host = Host;
            if (host != null)
            {
                if (IsMultiple != host.IsMultiSelect)
                {
                    System.Diagnostics.Trace.WriteLine(
                        $"[AvSelectTree] IsMultiple({IsMultiple}) 与外壳 IsMultiSelect({host.IsMultiSelect}) 不一致，以外壳为准。");
                }
                return host.IsMultiSelect;
            }
            return IsMultiple;
        }
    }

    /// <summary>
    /// 应用控件模板：定位内部树与空态部件，订阅勾选状态事件并同步全部配置到树控件。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        SyncAutomationName();
        _tree = e.NameScope.Find<TreeControl>(PartTree);
        _treeHost = e.NameScope.Find<Grid>(PartTreeHost);
        _emptyText = e.NameScope.Find<TextBlock>(PartEmptyText);

        if (_tree != null && !_itemCheckSubscribed)
        {
            // 桥接单通道：Tree 单选点行（true）/ 多选勾选列（真实态）均以 ItemCheckStatusChanged 上报行数据
            // （Tree.MainGrid_PointerPressed / HandleNodeSelectionChanged → OnItemCheckStatusChanged）。
            // 多选"行点击同勾选"（§18#3）经 RowClickCommand 中继补 toggle，见 OnRowClickExecuted。
            _tree.ItemCheckStatusChanged += OnTreeItemCheckStatusChanged;
            _itemCheckSubscribed = true;
        }

        PushAllToTree();
        UpdateEffectiveHostCap();

        // 外壳开弹层可能早于面板模板 attach（Popup 内容异步上树）：打开动作挂起，模板就位后补执行
        if (_openRequestedWhileDetached)
        {
            _openRequestedWhileDetached = false;
            PerformOpenCore();
        }
    }

    #region 数据 / 选项变化

    private void OnItemsSourceChanged()
    {
        _fullItems = ItemsSource?.Cast<object>().ToList();
        InvalidateSearchCache();
        RebuildDisplay();
    }

    /// <summary>建树选项（Id/ParentId 字段、树内容列）变化：转发 + 以新实例重推（Tree 的 Id/ParentId
    /// 变化只重建结构不重渲染，须靠 ItemsSource 换实例驱动完整重建）。</summary>
    private void OnTreeOptionsChanged()
    {
        if (_tree != null)
        {
            _tree.IdField = IdField;
            _tree.ParentIdField = ParentIdField;
            _tree.TreeCellBinding = TreeCellBinding;
        }
        InvalidateSearchCache();
        RebuildDisplay();
    }

    private void OnColumnsChanged()
    {
        InvalidateSearchCache();
        PushAllToTree();
    }

    private void OnIsMultipleChanged() => PushAllToTree();

    private void OnSearchOptionsChanged()
    {
        InvalidateSearchCache();
        RebuildDisplay(); // 参与列变化时按当前关键字重筛
    }

    private void OnExpandOptionChanged()
    {
        // 展开语义只在非筛选（还原态）或筛选激活（AutoExpandOnFilter）时各生效一次；
        // 简单起见：无关键字时按新语义重推，有关键字时 AutoExpandOnFilter 生效也重推。
        RebuildDisplay();
    }

    private void PushCommandsToTree()
    {
        if (_tree == null) return;
        // 面板占用 Tree.RowClickCommand 实现 §18#3 多选行点击同勾选；使用方命令在组合链上追加（OnRowClickExecuted）
        _tree.RowClickCommand = _rowClickRelay ??= new RelayCommand(OnRowClickExecuted);
        _tree.ItemCheckStatusChangedCommand = ItemCheckStatusChangedCommand;
        _tree.AllItemCheckStatusChangedCommand = AllItemCheckStatusChangedCommand;
    }

    #endregion

    #region 推送到 Tree / 重建显示

    /// <summary>把面板当前状态整体推到内部 Tree（模板就位 / 属性变化时调用；幂等）。</summary>
    private void PushAllToTree()
    {
        if (_tree == null) return;
        if (!ReferenceEquals(_tree.Columns, Columns))
        {
            _tree.Columns = Columns;
        }
        PushVisualPropsToTree();
        PushCommandsToTree();
        RebuildDisplay();
    }

    private void PushVisualPropsToTree()
    {
        if (_tree == null) return;
        _tree.Editable = false; // 只读选择语义：行点击只走选中，不进就地编辑
        _tree.HeaderRowHeight = HeaderRowHeight;
        _tree.BodyRowHeight = BodyRowHeight;

        bool effMulti = EffectiveIsMultiple;
        bool cascadeConflict = !effMulti && SelectionMode == TreeSelectionMode.Cascading;
        if (cascadeConflict)
        {
            // 单选与级联冲突（§9）：外壳单选时强制 Independent 并提示。
            // 注意：Constrained（禁用非叶/层级/数量上限）与单选不冲突，照常透传。
            System.Diagnostics.Trace.WriteLine(
                $"[AvSelectTree] 单选外壳与 SelectionMode={SelectionMode} 冲突，强制 Independent。");
        }
        _tree.SelectionMode = cascadeConflict ? TreeSelectionMode.Independent : SelectionMode;

        // 选择约束/节点可选性直通（SelectionMode=Constrained 时生效；数据级禁用对任意模式生效）
        _tree.ConstrainedSelectionType = ConstrainedSelectionType;
        _tree.MaxSelectionCount = MaxSelectionCount;
        _tree.SelectableSpecificLevel = SelectableSpecificLevel;
        _tree.IsSelectableMember = IsSelectableMember;
        _tree.SelectablePredicate = SelectablePredicate;

        _tree.IsMultiple = effMulti;
        EnsureSelectionColumn(effMulti);
        // 表头判定放勾选列托管之后：自动模式按"可见列总数"算（多选插入勾选列 → 保留表头全选入口）
        _tree.RenderHeader = ShowHeader ?? (Columns is { Count: >= 2 });
    }

    /// <summary>多选勾选列托管（镜像 Tree.EnsureSelectionColumn，但支持模板就位后的运行期切换）：
    /// Tree 只在 OnApplyTemplate 插一次 SelectionColumn，面板须自行保证"多选→有勾选列 / 单选→移除"。
    /// 列集合实例 = 使用方提供的 Columns（Tree 原位插入/移除会改到该实例——与 SelectTable 同约定，
    /// 多面板共用列集合会互相污染，使用方须各自独立实例）。</summary>
    private void EnsureSelectionColumn(bool multi)
    {
        if (_tree == null || Columns == null) return;
        if (multi)
        {
            if (!Columns.OfType<SelectionColumn>().Any())
            {
                Columns.Insert(0, new SelectionColumn
                {
                    Header = string.Empty,
                    Width = _tree.SelectionColumnWidth,
                    HorizontalAlignment = HorizontalAlignment.Center,
                });
            }
        }
        else
        {
            for (int i = Columns.Count - 1; i >= 0; i--)
            {
                if (Columns[i] is SelectionColumn)
                {
                    Columns.RemoveAt(i);
                }
            }
        }
    }

    /// <summary>重建显示集合并推给 Tree（始终新实例 → 驱动整树重建；检索激活 = 保树可见集，清空 = 全量）。
    /// 先设 ExpandAll 再设 ItemsSource（Tree 建树时按当前 ExpandAll 给节点展开初值）。</summary>
    private void RebuildDisplay()
    {
        if (_tree == null) return;

        bool filtering = _filterKeyword != null;
        _tree.ExpandAll = filtering ? AutoExpandOnFilter : ExpandAll;

        var source = BuildDisplaySource();
        _tree.ItemsSource = source;
        UpdateEmptyOverlay(source);
    }

    private IEnumerable? BuildDisplaySource()
    {
        if (_fullItems == null)
        {
            return null;
        }
        if (_filterKeyword == null)
        {
            return new List<object>(_fullItems);
        }
        return ComputeVisibleTree(_filterKeyword); // 空表 = 无命中
    }

    private void UpdateEmptyOverlay(IEnumerable? source)
    {
        if (_emptyText == null) return;
        bool empty = source == null || !source.Cast<object?>().Any();
        if (_emptyText.IsVisible != empty)
        {
            _emptyText.IsVisible = empty;
        }
    }

    /// <summary>外壳高度封顶联动（§4.4 同款）：Tree 宿主区 MaxHeight = 外壳 MaxDropDownHeight（若外壳存在）。</summary>
    private void UpdateEffectiveHostCap()
    {
        if (_treeHost == null) return;
        var host = Host;
        double cap = host != null && !double.IsInfinity(host.MaxDropDownHeight)
            ? host.MaxDropDownHeight
            : double.PositiveInfinity;
        if (_treeHost.MaxHeight != cap)
        {
            _treeHost.MaxHeight = cap;
        }
    }

    #endregion

    #region IAvSelectDropDownPanel

    /// <summary>外壳过滤输入变化（外壳 IsFilterEnabled 时）：null/空白 = 清除过滤还原全量（§18#4）。</summary>
    public void ApplyFilter(string? filterText)
    {
        var keyword = string.IsNullOrWhiteSpace(filterText) ? null : filterText.Trim();
        if (_filterKeyword == keyword) return;
        _filterKeyword = keyword;
        RebuildDisplay();
    }

    /// <summary>外壳即将打开：重推数据（打开即还原全量，对齐 SelectTable 契约）+ 复勾外壳已选（多选）。</summary>
    public void OnDropDownOpening()
    {
        PushAllToTree();
        UpdateEffectiveHostCap();
        if (_tree == null)
        {
            // 模板尚未 attach（Popup 内容异步上树）：挂起打开动作，OnApplyTemplate 补执行
            _openRequestedWhileDetached = true;
            return;
        }
        PerformOpenCore();
    }

    private void PerformOpenCore()
    {
        _filterKeyword = null;
        RebuildDisplay();
        RestoreShellSelection();
    }

    /// <summary>外壳关闭后：清除关键字恢复全量（下次打开为全量 + 展开语义）。</summary>
    public void OnDropDownClosed()
    {
        if (_filterKeyword == null) return;
        _filterKeyword = null;
        RebuildDisplay();
    }

    #endregion

    #region 选择桥接

    /// <summary>桥接单通道：Tree 上报的行数据对象 → 外壳公共 API（单选 SelectSingleItem / 多选 ToggleItemSelection）。
    /// 裸面板（无外壳）不桥接——选择语义交给使用方自接逃生口命令。
    /// 去重：Tree 一次程序化选择（SelectNode / 行点击中继）会经「显式 OnItemCheckStatusChanged + 勾选框刷新
    /// （GetSelectionCell IsChecked 写入，Tree.cs:1257）」连发两条同 (RowData, isChecked) 事件——外壳 Toggle
    /// 两次自反抵消（加→减）。同数据同状态的连续重复事件只桥接一次（真实切换事件必为异状态，不受影响）。
    /// 开面板复勾期间（_restoringSelection）不上报，避免 Toggle 二次翻转。</summary>
    private void OnTreeItemCheckStatusChanged(object? sender, ItemCheckStatusChangedEventArgs e)
    {
        if (_restoringSelection) return;
        var host = Host;
        if (host == null || e.RowData == null) return;

        if (_lastBridgeSet && ReferenceEquals(_lastBridgeData, e.RowData) && _lastBridgeChecked == e.IsChecked)
        {
            _lastBridgeSet = false; // 连续重复 = 同一次逻辑变更的双发，跳过；清哨兵避免吞掉后续真实同态事件
            return;
        }
        _lastBridgeData = e.RowData;
        _lastBridgeChecked = e.IsChecked;
        _lastBridgeSet = true;

        try
        {
            if (host.IsMultiSelect)
            {
                host.ToggleItemSelection(e.RowData);
            }
            else
            {
                host.SelectSingleItem(e.RowData);
            }
        }
        catch { /* 桥接失败不中断面板（对齐 Select 公共 API 自身 catch 语义） */ }
    }

    private object? _lastBridgeData;
    private bool _lastBridgeChecked;
    private bool _lastBridgeSet;

    /// <summary>Tree 行点击中继（Tree 只认一个 RowClickCommand——面板占用它实现 §18#3 多选行点击同勾选，
    /// 使用方 RowClickCommand 在此组合链上追加执行）。参数 = Tree 行点击匿名对象 { RowData, Column, TreeNode }。</summary>
    private void OnRowClickExecuted(object? param)
    {
        if (param == null || _tree == null) return;
        if (!EffectiveIsMultiple) return; // 单选行选中已由 Tree 内部完成并经事件桥接

        // 匿名对象属性经反射读取（Av.Tree Tree.cs MainGrid_PointerPressed 构造，字段名即契约）
        var paramType = param.GetType();
        var column = paramType.GetProperty("Column")?.GetValue(param) as BaseColumn;
        if (column is SelectionColumn) return; // 勾选列自身路径已切换，不重复 toggle
        var node = paramType.GetProperty("TreeNode")?.GetValue(param) as TreeNode;
        if (node == null) return;

        // 行点击同勾选：翻转该节点（级联/约束语义由 Tree.SelectNode 内部执行并上报事件 → 桥接外壳）
        _tree.SelectNode(node, !node.IsSelected);

        RowClickCommand?.Execute(param);
    }

    /// <summary>开面板时把外壳已选数据对象复勾到新建的树节点上（选中真相在 Tree 内部节点，
    /// 每次重建 ItemsSource 后须重放；单选无勾选态故跳过）。</summary>
    private void RestoreShellSelection()
    {
        var host = Host;
        if (host == null || !host.IsMultiSelect || _fullItems == null || _tree == null) return;
        if (_tree.ItemsSource == null || host.SelectedItems == null) return;

        _restoringSelection = true;
        try
        {
            foreach (var item in host.SelectedItems)
            {
                if (item != null && _fullItems.Contains(item))
                {
                    _tree.SelectDataItem(item, true);
                }
            }
        }
        finally
        {
            _restoringSelection = false;
        }
    }

    #endregion

    #region 反射工具

    /// <summary>取对象属性值（支持一层成员访问路径，如 "Org.Name"；不满足返回 null）。</summary>
    internal static object? GetPropertyValue(object target, string path)
    {
        object? current = target;
        foreach (var segment in path.Split('.'))
        {
            if (current == null) return null;
            var prop = current.GetType().GetProperty(segment, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (prop == null || !prop.CanRead) return null;
            current = prop.GetValue(current);
        }
        return current;
    }

    #endregion

    /// <summary>内部行点击中继命令（CanExecute 恒真；Avalonia ICommand 参数即 Tree 行点击参数）。</summary>
    private sealed class RelayCommand : ICommand
    {
        private readonly Action<object?> _action;
        public RelayCommand(Action<object?> action) => _action = action;
        public bool CanExecute(object? parameter) => true;
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public void Execute(object? parameter) => _action(parameter);
    }
}
