using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Columns;
using System.Collections.ObjectModel;
using ShapesPath = Avalonia.Controls.Shapes.Path;

namespace Av.Tree
{
    public partial class Tree : TemplatedControl
    {
        // 从资源中获取几何图形，不再硬编码
        private static Geometry ExpandGeometry =>
    Application.Current?.FindResource("ExpandGeometry") as Geometry ??
    Geometry.Parse("M 4,0 L 8,4 L 4,8 Z"); // 兜底几何图形

        private static Geometry CollapseGeometry =>
            Application.Current?.FindResource("CollapseGeometry") as Geometry ??
            Geometry.Parse("M 0,2 L 8,2 L 4,6 Z"); // 兜底几何图形
        private Grid? _headerGrid;
        private Grid? _mainGrid;
        private ScrollViewer? _scrollViewer;
        /// <summary>
        /// 全局body点击事件是否已经绑定
        /// </summary>
        private bool _mainGridPointerHandlerAttached = false;
        /// <summary>
        /// 上一次点击的行索引
        /// </summary>
        public int LastClickedRowIndex { get; private set; } = -1;

        /// <summary>
        /// 当前点击的行索引
        /// </summary>
        public int CurrentClickedRowIndex { get; private set; } = -1;

        /// <summary>
        /// 树节点集合（根节点）
        /// </summary>
        private List<TreeNode> _rootNodes = new();

        /// <summary>
        /// 所有树节点的平铺列表（用于渲染）
        /// </summary>
        private List<TreeNode> _flattenedNodes = new();

        /// <summary>
        /// 节点映射字典，用于快速查找
        /// </summary>
        private Dictionary<object, TreeNode> _nodeMap = new();

        /// <summary>
        /// 渲染属性合并刷新标志（同一帧只 Post 一次 flush）
        /// </summary>
        private bool _visualHeaderDirty;
        private bool _visualBodyDirty;
        private bool _visualFlushScheduled;
        private bool _bodyRowHeightUpdateScheduled;
        private bool _headerRowHeightUpdateScheduled;

        // ===== 行虚拟化（G0.2，对齐 Av.DataGrid G0.1 同构方案）=====
        // 策略：全量 RowDefinitions/ColumnDefinitions 撑起 ScrollViewer Extent 与列宽对齐，
        // 行 Border 只实例化「可视窗口 + 上下溢出缓冲」，滚动时增量回收/补进（Border 行池复用）。
        // 行号 = _flattenedNodes 平铺索引（与 MainGrid_PointerPressed 的 _flattenedNodes[row] 映射一致），
        // 行 Border 恒挂真实平铺行号 → 行点击/勾选定向刷新天然兼容。
        // 启用条件：平铺节点数 ≥ 阈值 且 BodyRowHeight 为像素；展开/折叠改变平铺集合 → 走 RenderRows 全量重建窗口。
        private const int VirtualBufferRows = 6;
        private const int VirtualizationThreshold = 80;
        private bool _virtualizationActive;
        private double _virtualRowHeight;
        private int _virtualFirstRow = -1;
        private int _virtualLastRow = -1;
        private List<TreeNode>? _virtualNodes;
        private readonly Stack<Border> _cellBorderPool = new();

        /// <summary>
        /// 初始化 <see cref="Tree"/> 实例，确保列集合已创建。
        /// </summary>
        public Tree()
        {
            Columns ??= new ObservableCollection<BaseColumn>();
            Focusable = true;
            IsTabStop = true;
            SyncAutomationName();
            AddHandler(KeyDownEvent, OnTreeKeyDown, RoutingStrategies.Bubble);
        }

        static Tree()
        {
            ItemsSourceProperty.Changed.AddClassHandler<Tree>((x, e) => x.OnItemsSourceChanged());
            // 监听树形结构相关属性变化
            IdFieldProperty.Changed.AddClassHandler<Tree>((x, e) => x.BuildTreeStructure());
            ParentIdFieldProperty.Changed.AddClassHandler<Tree>((x, e) => x.BuildTreeStructure());
            ExpandAllProperty.Changed.AddClassHandler<Tree>((x, e) => x.OnExpandAllChanged());
            // 监听表头渲染属性变化
            RenderHeaderProperty.Changed.AddClassHandler<Tree>((x, e) => x.OnRenderHeaderChanged());

            // 表头渲染属性 → 合并重渲染表头
            RefreshHeaderOn(HeaderFontSizeProperty);
            RefreshHeaderOn(HeaderFontFamilyProperty);
            RefreshHeaderOn(HeaderFontWeightProperty);
            RefreshHeaderOn(HeaderFontStyleProperty);
            RefreshHeaderOn(HeaderForegroundProperty);
            RefreshHeaderOn(HeaderBackgroundProperty);
            RefreshHeaderOn(HeaderBorderBrushProperty);
            RefreshHeaderOn(HeaderHorizontalAlignmentProperty);
            RefreshHeaderOn(HeaderVerticalAlignmentProperty);
            RefreshHeaderOn(SortIconBrushProperty);
            RefreshHeaderOn(ActiveSortIconBrushProperty);
            RefreshHeaderOn(SortIconSizeProperty);
            RefreshHeaderOn(CanUserReorderColumnsProperty);

            // 表体渲染属性 → 合并重渲染表体（字号/字体族参与表头自动列宽计算，需同时刷表头）
            RefreshBodyOn(BodyFontSizeProperty, true);
            RefreshBodyOn(BodyFontFamilyProperty, true);
            RefreshBodyOn(BodyFontWeightProperty, false);
            RefreshBodyOn(BodyFontStyleProperty, false);
            RefreshBodyOn(BodyForegroundProperty, false);
            RefreshBodyOn(BodyBackgroundProperty, false);
            RefreshBodyOn(CellBorderBrushProperty, false);
            RefreshBodyOn(SelectedRowBackgroundProperty, false);
            RefreshBodyOn(EditableProperty, false);

            // 选择约束/可选性来源变化 → 重渲染表体（禁用行文字置灰 + 勾选框可用性随节点态刷新）
            RefreshBodyOn(SelectionModeProperty, false);
            RefreshBodyOn(ConstrainedSelectionTypeProperty, false);
            RefreshBodyOn(MaxSelectionCountProperty, false);
            RefreshBodyOn(SelectableSpecificLevelProperty, false);
            RefreshBodyOn(IsSelectableMemberProperty, false);
            RefreshBodyOn(SelectablePredicateProperty, false);
            RefreshBodyOn(NodeDisabledForegroundProperty, false);

            // 行高变化 → 轻量更新行定义（不重建行内容，拖动滑杆时避免整表重建）
            BodyRowHeightProperty.Changed.AddClassHandler<Tree>((x, _) => x.ScheduleBodyRowHeightUpdate());
            HeaderRowHeightProperty.Changed.AddClassHandler<Tree>((x, _) => x.ScheduleHeaderRowHeightUpdate());
        }

        private static void RefreshHeaderOn(AvaloniaProperty property)
            => property.Changed.AddClassHandler<Tree>((x, _) => x.MarkVisualDirty(true, false));

        private static void RefreshBodyOn(AvaloniaProperty property, bool alsoHeader)
            => property.Changed.AddClassHandler<Tree>((x, _) => x.MarkVisualDirty(alsoHeader, true));

        /// <summary>
        /// 渲染属性变化后的合并刷新入口：同一帧/同一批属性变化只 Post 一次，
        /// flush 时读取最新属性值统一重渲染。
        /// </summary>
        private void MarkVisualDirty(bool header, bool body)
        {
            _visualHeaderDirty |= header;
            _visualBodyDirty |= body;
            if (_visualFlushScheduled) return;
            _visualFlushScheduled = true;
            Dispatcher.UIThread.Post(FlushVisualChanges);
        }

        private void FlushVisualChanges()
        {
            _visualFlushScheduled = false;
            if (_visualHeaderDirty)
            {
                _visualHeaderDirty = false;
                if (_headerGrid != null && RenderHeader)
                {
                    RenderHeaderContent(_headerGrid);
                }
            }
            if (_visualBodyDirty)
            {
                _visualBodyDirty = false;
                if (_mainGrid != null)
                {
                    RenderRows();
                }
            }
        }

        private void ScheduleBodyRowHeightUpdate()
        {
            if (_bodyRowHeightUpdateScheduled) return;
            _bodyRowHeightUpdateScheduled = true;
            Dispatcher.UIThread.Post(() =>
            {
                _bodyRowHeightUpdateScheduled = false;
                UpdateBodyRowHeights();
            });
        }

        /// <summary>
        /// 轻量更新表体行高：只改 RowDefinition 高度（渲染时行定义直接承载像素行高），不重建行内容。
        /// </summary>
        private void UpdateBodyRowHeights()
        {
            if (_mainGrid == null || _mainGrid.RowDefinitions.Count == 0) return;
            var target = CreateBodyRowHeight();
            foreach (var rd in _mainGrid.RowDefinitions)
            {
                rd.Height = target;
            }
        }

        private void ScheduleHeaderRowHeightUpdate()
        {
            if (_headerRowHeightUpdateScheduled) return;
            _headerRowHeightUpdateScheduled = true;
            Dispatcher.UIThread.Post(() =>
            {
                _headerRowHeightUpdateScheduled = false;
                if (_headerGrid != null && _headerGrid.RowDefinitions.Count > 0)
                {
                    _headerGrid.RowDefinitions[0].Height = (GridLength)GetValue(HeaderRowHeightProperty);
                }
            });
        }

        /// <summary>
        /// 行渲染高：BodyRowHeight 为像素时行定义承载像素高；非像素（Auto/Star）退化为 Auto。
        /// </summary>
        private GridLength CreateBodyRowHeight()
        {
            var h = (GridLength)GetValue(BodyRowHeightProperty);
            return h.IsAbsolute ? new GridLength(h.Value, GridUnitType.Pixel) : new GridLength(1, GridUnitType.Auto);
        }

        /// <summary>
        /// 构建树形结构
        /// </summary>

        private void EnsureSelectionColumn()
        {
            if (!IsMultiple) return;
            if (Columns == null) return;
            // 检查是否已存在 SelectionColumn
            if (!Columns.OfType<SelectionColumn>().Any())
            {
                var selectionCol = new SelectionColumn
                {
                    Header = string.Empty,
                    Width = SelectionColumnWidth,
                    HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center
                };
                Columns.Insert(0, selectionCol);
            }
        }

        /// <summary>
        /// 应用控件模板：定位表头/表体网格与滚动容器，绑定滚动联动并执行首次行渲染。
        /// </summary>
        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            SyncAutomationName();
            EnsureSelectionColumn();
            _headerGrid = e.NameScope.Find<Grid>("HeaderGrid");
            _mainGrid = e.NameScope.Find<Grid>("MainGrid");
            _scrollViewer = e.NameScope.Find<ScrollViewer>("PART_ScrollViewer");
            
            if (_scrollViewer != null && _headerGrid != null)
            {
                // 监听 ScrollViewer 的 ScrollChanged 事件
                _scrollViewer.ScrollChanged += ScrollViewer_ScrollChanged;
            }
            
            // 根据RenderHeader属性决定是否渲染表头
            UpdateHeaderVisibility();

            RenderRows();
            AttachMainGridPointerHandler();

            // G0.2 行虚拟化：首帧 ScrollViewer 完成布局后按真实视口校准可视窗口
            //（RenderRows 时 Viewport 尚为 0，只能按估算实例化顶部缓冲行）
            Dispatcher.UIThread.Post(() =>
            {
                if (_virtualizationActive) UpdateVirtualWindow(true);
            });
        }
        private void ScrollViewer_ScrollChanged(object? sender, ScrollChangedEventArgs e)
        {
            if (_scrollViewer != null && _headerGrid != null)
            {
                // 手动更新 HeaderGrid 的 Margin 属性
                _headerGrid.Margin = new Thickness(-_scrollViewer.Offset.X, 0, 0, 0);
            }
            // G0.2 行虚拟化：滚动/视口变化时增量刷新可视窗口
            if (_virtualizationActive)
            {
                UpdateVirtualWindow();
            }
        }
        private void AttachMainGridPointerHandler()
        {
            if (_mainGrid != null && !_mainGridPointerHandlerAttached)
            {
                _mainGrid.PointerPressed += MainGrid_PointerPressed;
                _mainGridPointerHandlerAttached = true;
            }
        }

        private void MainGrid_PointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (_mainGrid == null || Columns == null || _flattenedNodes.Count == 0) return;
            var visual = e.Source as Visual;
            if (visual == null) return;

            Border? source = null;
            if (visual is Border)
            {
                source = visual as Border;
            }
            else
            {
                source = visual.GetVisualAncestors().OfType<Border>().FirstOrDefault();
            }
            if (source == null) return;
            int row = Grid.GetRow(source);
            int col = Grid.GetColumn(source);
            if (row < 0 || col < 0 || row >= _flattenedNodes.Count) return;

            _focusedRowIndex = row;
            var treeNode = _flattenedNodes[row];
            var rowData = treeNode.Data;

            // 多选情况下，点击SelectionColumn时切换选中状态
            if (IsMultiple && Columns[col] is SelectionColumn)
            {
                if (rowData == null) return;
                
                // 使用新的选择逻辑处理
                var targetSelection = !treeNode.IsSelected;
                if (CanSelectNode(treeNode)) // 含"已选中总是可取消"+"禁用节点拒绝"（Tree.Selection.cs）
                {
                    HandleNodeSelectionChanged(treeNode, targetSelection);
                    OnItemCheckStatusChanged(rowData, targetSelection);
                    ItemCheckStatusChangedCommand?.Execute(rowData);
                    RefreshSelectionVisualState();
                }
                return;
            }
            
            // 单选情况下，点击任意列都会进行选择
            if (!IsMultiple)
            {
                // 禁用节点：不改变选中状态（非叶节点点击退化为展开/折叠，避免"点了没反应"）。
                // 已选中的节点放行（总是可以取消选择）——交由下方单选分支统一处理。
                if (rowData != null && !treeNode.IsSelected && !CanSelectNode(treeNode))
                {
                    if (treeNode.HasChildren)
                    {
                        ToggleNodeExpansion(treeNode);
                    }
                    return;
                }

                // 单选模式：统一放到SelectedItems中
                if (SelectedItems == null)
                    SelectedItems = new ObservableCollection<object>();

                SelectedItems.Clear();
                if (rowData != null)
                {
                    SelectedItems.Add(rowData);

                    // 同时更新TreeNode的选择状态
                    ClearAllNodeSelection();
                    treeNode.IsSelected = true;

                    ItemCheckStatusChangedCommand?.Execute(rowData);
                    OnItemCheckStatusChanged(rowData, true);
                    RefreshSelectionVisualState();
                }
            }
            else if (rowData != null && !treeNode.IsSelected && !CanSelectNode(treeNode))
            {
                // 多选（非勾选列）点击禁用节点：同单选——不切换勾选，非叶节点退化为展开/折叠
                if (treeNode.HasChildren)
                {
                    ToggleNodeExpansion(treeNode);
                }
                return;
            }

            LastClickedRowIndex = CurrentClickedRowIndex;
            CurrentClickedRowIndex = row;

            if (rowData == null) return;
            var column = Columns[col];
            
            // 先执行外部Command
            if (RowClickCommand != null && RowClickCommand.CanExecute(null))
            {
                var param = new { RowData = rowData, Column = column, TreeNode = treeNode };
                RowClickCommand.Execute(param);
            }
            
            // 默认行为：切换编辑行
            if (CurrentEditingRow != row)
            {
                CurrentEditingRow = row;
                RenderRow(CurrentEditingRow, col);
                RenderRow(LastClickedRowIndex, col);
            }
        }


        // 在 RenderHeader 方法中使用
        private ShapesPath CreateSortIcon(SortDirection direction, bool isActive)
        {
            // 几何来自统一注册表 Av.Geometry.Icon.*（主题/页面可覆盖），Tree.Base.axaml 同键兜底；兜底 Parse 串仅作最后防线
            var geometryKey = direction == SortDirection.Ascending ? "Av.Geometry.Icon.SortAscending" : "Av.Geometry.Icon.SortDescending";
            var geometry = this.FindResource(geometryKey) as Geometry
                           ?? Geometry.Parse(direction == SortDirection.Ascending ? "M 0,6 L 6,0 L 12,6 Z" : "M 0,0 L 6,6 L 12,0 Z"); // 兜底

            var iconFill = isActive ?
                (ActiveSortIconBrush ?? HeaderForeground ?? GetEffectiveHeaderForeground() ?? Brushes.Black) :
                (SortIconBrush ?? GetEffectiveHeaderForeground() ?? HeaderForeground ?? Brushes.Gray);

            return new ShapesPath
            {
                Data = geometry,
                Fill = iconFill,
                Width = SortIconSize,
                Height = SortIconSize * 0.6,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
        }
    }
}
