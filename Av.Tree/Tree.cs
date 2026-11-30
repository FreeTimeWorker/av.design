using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Columns;
using System.Collections.ObjectModel;
using System.Reflection;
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

        public Tree()
        {
            Columns ??= new ObservableCollection<BaseColumn>();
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
        private void BuildTreeStructure()
        {
            _rootNodes.Clear();
            _flattenedNodes.Clear();
            _nodeMap.Clear();

            if (ItemsSource == null) return;

            var allNodes = new List<TreeNode>();
            var nodeDict = new Dictionary<object, TreeNode>();

            // 第一步：为每个数据项创建TreeNode
            foreach (var item in ItemsSource)
            {
                var node = CreateTreeNode(item);
                if (node != null)
                {
                    allNodes.Add(node);
                    if (node.Id != null)
                    {
                        nodeDict[node.Id] = node;
                        _nodeMap[item] = node;
                    }
                }
            }

            // 第二步：建立父子关系
            foreach (var node in allNodes)
            {
                if (node.ParentId != null && nodeDict.TryGetValue(node.ParentId, out var parent))
                {
                    parent.Children.Add(node);
                    node.Parent = parent;
                    node.Level = parent.Level + 1;
                }
                else
                {
                    // 没有父节点的是根节点
                    _rootNodes.Add(node);
                    node.Level = 0;
                }
            }

            // 第三步：设置初始展开状态
            foreach (var rootNode in _rootNodes)
            {
                if (ExpandAll)
                {
                    rootNode.ExpandAll();
                }
                else
                {
                    rootNode.IsExpanded = false;
                }
            }

            // 第四步：生成平铺列表
            RefreshFlattenedNodes();
        }

        /// <summary>
        /// 创建树节点
        /// </summary>
        private TreeNode? CreateTreeNode(object item)
        {
            if (item == null) return null;

            var itemType = item.GetType();
            var idProperty = itemType.GetProperty(IdField);
            var parentIdProperty = itemType.GetProperty(ParentIdField);

            var node = new TreeNode
            {
                Data = item,
                Id = idProperty?.GetValue(item),
                ParentId = parentIdProperty?.GetValue(item),
                IsExpanded = ExpandAll
            };

            return node;
        }

        /// <summary>
        /// 刷新平铺节点列表
        /// </summary>
        private void RefreshFlattenedNodes()
        {
            _flattenedNodes.Clear();
            
            foreach (var rootNode in _rootNodes)
            {
                AddNodeToFlattenedList(rootNode);
            }
        }

        /// <summary>
        /// 递归添加节点到平铺列表
        /// </summary>
        private void AddNodeToFlattenedList(TreeNode node)
        {
            _flattenedNodes.Add(node);
            
            if (node.IsExpanded)
            {
                foreach (var child in node.Children)
                {
                    AddNodeToFlattenedList(child);
                }
            }
        }

        /// <summary>
        /// ExpandAll属性变化处理
        /// </summary>
        private void OnExpandAllChanged()
        {
            if (_rootNodes.Count == 0) return;

            foreach (var rootNode in _rootNodes)
            {
                if (ExpandAll)
                {
                    rootNode.ExpandAll();
                }
                else
                {
                    rootNode.CollapseAll();
                }
            }

            RefreshFlattenedNodes();
            RenderRows();
        }

        /// <summary>
        /// 切换节点展开/折叠状态
        /// </summary>
        public void ToggleNodeExpansion(TreeNode node)
        {
            node.ToggleExpanded();
            RefreshFlattenedNodes();
            RenderRows();
        }

        /// <summary>
        /// 创建树形展开/折叠图标
        /// </summary>
        private Control CreateTreeIcon(bool isExpanded, bool isHovered = false)
        {
            var geometry = isExpanded ? CollapseGeometry : ExpandGeometry;
            IBrush iconColor;

            if (isHovered)
            {
                iconColor = TreeIconHoverBrush ??
                           (Application.Current?.FindResource("SystemAccentColor") as IBrush) ??
                           new SolidColorBrush(Color.FromRgb(0, 120, 215));
            }
            else
            {
                iconColor = TreeIconBrush ??
                           GetEffectiveBodyForeground() ??
                           (Application.Current?.FindResource("SystemControlForegroundBaseHighBrush") as IBrush) ??
                           Brushes.Gray;
            }

            var iconPath = new ShapesPath
            {
                Data = geometry,
                Fill = iconColor,
                Stroke = null,
                StrokeThickness = 0,
                Stretch = Stretch.Uniform
            };

            // 用 Viewbox 包装，提供更好的对齐控制
            var viewbox = new Viewbox
            {
                Child = iconPath,
                Width = TreeIconSize,
                Height = TreeIconSize,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                // 微调位置
                Margin = new Thickness(0, -0.5, 0, 0.5) // 细微向上调整
            };

            return viewbox;
        }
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

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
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
        /// <summary>
        /// 数据源发生变化时的处理方法
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void OnItemsSourceChanged()
        {
            // 重新构建树形结构
            BuildTreeStructure();
            //更新行
            RenderRows();
        }
        private void CalculateAutoColumnWidths()
        {
            if (_headerGrid == null || _mainGrid == null || Columns == null || ItemsSource == null) return;

            for (int i = 0; i < Columns.Count; i++)
            {
                var col = Columns[i];
                if (col.Width?.IsAuto == true)
                {
                    double maxWidth = 0;

                    // 计算表头所需宽度
                    var headerText = col.Header ?? $"列{i + 1}";
                    var headerSize = MeasureText(headerText, HeaderFontSize, HeaderFontFamily);
                    maxWidth = Math.Max(maxWidth, headerSize.Width + 40); // 留出排序图标和边距空间

                    // 计算表体所需宽度
                    foreach (var item in ItemsSource)
                    {
                        string cellText = "";
                        if (col is Column c && !string.IsNullOrEmpty(c.Binding))
                        {
                            var value = item?.GetType().GetProperty(c.Binding)?.GetValue(item);
                            cellText = value?.ToString() ?? "";
                        }

                        var cellSize = MeasureText(cellText, BodyFontSize, BodyFontFamily);
                        maxWidth = Math.Max(maxWidth, cellSize.Width + 20); // 留出边距
                    }

                    // 设置计算出的宽度
                    col.ActualWidth = Math.Max(maxWidth, 60); // 最小宽度60
                    col.Width = new GridLength(col.ActualWidth.Value, GridUnitType.Pixel);
                }
            }
        }

        private Size MeasureText(string text, double fontSize, FontFamily fontFamily)
        {
            if (string.IsNullOrEmpty(text)) return new Size(0, 0);

            var textBlock = new TextBlock
            {
                Text = text,
                FontSize = fontSize,
                FontFamily = fontFamily
            };

            textBlock.Measure(Size.Infinity);
            return textBlock.DesiredSize;
        }



        // 拖动列宽相关字段
        private int? _draggingColIndex = null;
        private double _dragStartX = 0;
        private double _dragStartWidth = 0;

        // 列顺序重排拖拽相关字段
        private int? _reorderSourceColIndex = null;
        private Border? _reorderIndicator = null;
        private double _reorderDragStartX = 0;
        private double _reorderDragStartY = 0;

        /// <summary>
        /// 计算列的最小宽度
        /// </summary>
        /// <param name="colIndex">列索引</param>
        /// <returns>最小宽度</returns>
        private double CalculateColumnMinWidth(int colIndex)
        {
            if (colIndex < 0 || colIndex >= Columns?.Count) return 60; // 默认最小宽度

            var col = Columns![colIndex];
            double minWidth = 60; // 绝对最小宽度

            // 如果列已经设置了MinWidth，使用设置的值
            if (col.MinWidth.HasValue)
            {
                minWidth = Math.Max(minWidth, col.MinWidth.Value);
            }

            // 计算表头内容所需的最小宽度
            if (!string.IsNullOrEmpty(col.Header))
            {
                var headerSize = MeasureText(col.Header, HeaderFontSize, HeaderFontFamily);
                double headerMinWidth = headerSize.Width + 40; // 留出排序图标和边距空间
                minWidth = Math.Max(minWidth, headerMinWidth);
            }

            // 计算初始宽度
            double initialWidth = 100; // 默认初始宽度
            if (col.ActualWidth.HasValue)
            {
                initialWidth = col.ActualWidth.Value;
            }
            else if (col.Width?.IsAbsolute == true)
            {
                initialWidth = col.Width.Value.Value;
            }

            // 返回内容宽度和初始宽度中的最小值作为最小宽度
            return Math.Max(minWidth, Math.Min(minWidth, initialWidth));
        }

        private void RenderHeaderContent(Grid headerGrid)
        {
            CalculateAutoColumnWidths();
            if (headerGrid == null || Columns == null) return;
            headerGrid.Children.Clear();
            headerGrid.ColumnDefinitions.Clear();
            headerGrid.RowDefinitions.Clear();
            headerGrid.RowDefinitions.Add(new RowDefinition { Height = HeaderRowHeight });
            ColumnDefinitions headColumnDefinitions = new ColumnDefinitions();
            Controls headerGridChildren = new Controls();
            
            // 在渲染开始前获取有效的样式值，确保有备用值
            var effectiveHeaderForeground = HeaderForeground ?? GetEffectiveHeaderForeground() ?? Brushes.Black;
            var effectiveHeaderBackground = HeaderBackground ?? GetEffectiveHeaderBackground() ?? Brushes.LightGray;
            var effectiveHeaderBorderBrush = HeaderBorderBrush ?? GetEffectiveHeaderBorderBrush() ?? Brushes.Gray;
            
            for (int i = 0; i < Columns.Count; i++)
            {
                var col = Columns[i];
                // 优先使用 ActualWidth
                var colDef = new ColumnDefinition
                {
                    SharedSizeGroup = $"Col{i}",
                    Width = col.ActualWidth.HasValue ? new GridLength(col.ActualWidth.Value, GridUnitType.Pixel) : (col.Width ?? GridLength.Star)
                };
                headColumnDefinitions.Add(colDef);
                var cellGrid = new Grid
                {
                    VerticalAlignment = VerticalAlignment.Stretch,
                    HorizontalAlignment = HorizontalAlignment.Stretch
                };
                if (IsMultiple && col is SelectionColumn)
                {
                    var checkBox = new CheckBox
                    {
                        VerticalAlignment = VerticalAlignment.Center,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        IsChecked = SelectedItems != null && _flattenedNodes.Count > 0 && 
                                   _flattenedNodes.All(n => n.IsSelected),
                        Width = 20,
                        Height = 20
                    };
                    // 修改后的全选逻辑
                    checkBox.IsCheckedChanged += (s, e) =>
                    {
                        if (checkBox.IsChecked == true)
                        {
                            // 调用内部全选方法
                            InternalSelectAll();
                            RefreshSelectionVisualState();
                            AllItemCheckStatusChangedCommand?.Execute(true);
                            OnAllItemCheckStatusChanged(true);
                        }
                        else
                        {
                            // 取消全选：清空所有选择
                            ClearAllSelection();
                            AllItemCheckStatusChangedCommand?.Execute(false);
                            OnAllItemCheckStatusChanged(false);
                        }
                    };
                    cellGrid.Children.Add(checkBox);
                }
                else
                {
                    // 内容和排序（始终居中）
                    var contentPanel = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        VerticalAlignment = VerticalAlignment.Center,
                        HorizontalAlignment = HorizontalAlignment.Center
                    };
                    var textBlock = new TextBlock
                    {
                        Text = col.Header ?? $"列{i + 1}",
                        FontSize = HeaderFontSize,
                        FontFamily = HeaderFontFamily,
                        FontWeight = HeaderFontWeight,
                        FontStyle = HeaderFontStyle,
                        Foreground = effectiveHeaderForeground,
                        VerticalAlignment = HeaderVerticalAlignment,
                        HorizontalAlignment = HeaderHorizontalAlignment,
                        TextTrimming = TextTrimming.CharacterEllipsis, // 添加文字截断
                        MaxLines = 1 // 限制为单行
                    };
                    contentPanel.Children.Add(textBlock);

                    if (col is Column c2 && c2.IsSortable)
                    {
                        // 排序图标容器 - 确保与文字中轴线对齐
                        var sortContainer = new Border
                        {
                            Margin = new Thickness(4, 0, 0, 0),
                            VerticalAlignment = VerticalAlignment.Center  // 改回Center，确保整体居中
                        };

                        var sortPanel = new StackPanel
                        {
                            Orientation = Orientation.Vertical,
                            Spacing = 1,  // 减少间距，让图标更紧凑
                            VerticalAlignment = VerticalAlignment.Center,
                            HorizontalAlignment = HorizontalAlignment.Center
                        };

                        // 计算合适的图标尺寸，基于字体大小
                        double iconSize = HeaderFontSize * 0.5;  // 图标大小为字体大小的一半
                        double buttonHeight = iconSize * 0.7;    // 按钮高度稍小

                        // 上升排序按钮
                        var upIcon = CreateSortIcon(SortDirection.Ascending, c2.SortDirection == SortDirection.Ascending);
                        upIcon.Width = iconSize;
                        upIcon.Height = iconSize * 0.6;

                        var upButton = new Button
                        {
                            Content = upIcon,
                            Padding = new Thickness(1, 0, 1, 0),  // 最小化内边距
                            Background = Brushes.Transparent,
                            BorderBrush = null,
                            BorderThickness = new Thickness(0),
                            Command = c2.SortCommand,
                            CommandParameter = new SortCommandParameter { Column = c2, Direction = SortDirection.Ascending },
                            Width = iconSize + 2,
                            Height = buttonHeight,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center,
                            Classes = { "SortButton" } // 添加CSS类，让样式系统处理
                        };

                        // 下降排序按钮
                        var downIcon = CreateSortIcon(SortDirection.Descending, c2.SortDirection == SortDirection.Descending);
                        downIcon.Width = iconSize;
                        downIcon.Height = iconSize * 0.6;

                        var downButton = new Button
                        {
                            Content = downIcon,
                            Padding = new Thickness(1, 0, 1, 0),  // 最小化内边距
                            Background = Brushes.Transparent,
                            BorderBrush = null,
                            BorderThickness = new Thickness(0),
                            Command = c2.SortCommand,
                            CommandParameter = new SortCommandParameter { Column = c2, Direction = SortDirection.Descending },
                            Width = iconSize + 2,
                            Height = buttonHeight,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center,
                            Classes = { "SortButton" } // 添加CSS类，让样式系统处理
                        };

                        sortPanel.Children.Add(upButton);
                        sortPanel.Children.Add(downButton);
                        sortContainer.Child = sortPanel;
                        contentPanel.Children.Add(sortContainer);
                    }

                    // 内容放在中间
                    cellGrid.Children.Add(contentPanel);
                    Grid.SetRow(contentPanel, 0);
                    Grid.SetColumn(contentPanel, 0);

                    // 列顺序重排拖拽逻辑
                    if (CanUserReorderColumns && col.CanUserReorder && i < Columns.Count - 1)
                    {
                        int sourceColIndex = i;
                        _reorderIndicator ??= new Border
                        {
                            Width = 2,
                            Background = Brushes.Red,
                            VerticalAlignment = VerticalAlignment.Stretch,
                            IsVisible = false,
                        };
                        if (_reorderIndicator!.Parent == null)
                            headerGrid.Children.Add(_reorderIndicator!);
                        Grid.SetRow(_reorderIndicator!, 0);

                        contentPanel.PointerPressed += (s, e) =>
                        {
                            if (CanUserReorderColumns && _draggingColIndex == null)
                            {
                                _reorderSourceColIndex = sourceColIndex;
                                _reorderDragStartX = e.GetPosition(headerGrid).X;
                                _reorderDragStartY = e.GetPosition(headerGrid).Y;
                            }
                        };

                        contentPanel.PointerMoved += (s, e) =>
                        {
                            if (_reorderSourceColIndex == null || !_reorderIndicator!.IsVisible)
                            {
                                var x = e.GetPosition(headerGrid).X;
                                var y = e.GetPosition(headerGrid).Y;
                                var dx = Math.Abs(x - _reorderDragStartX);
                                var dy = Math.Abs(y - _reorderDragStartY);
                                if (dx > 5 || dy > 5)
                                {
                                    _reorderSourceColIndex = sourceColIndex;
                                    _reorderIndicator.IsVisible = true;
                                }
                            }

                            if (_reorderSourceColIndex != null && _reorderIndicator!.IsVisible)
                            {
                                var x = e.GetPosition(headerGrid).X;
                                int targetIndex = -1;
                                double offsetX = 0;
                                for (int ci = 0; ci < headerGrid.ColumnDefinitions.Count; ci++)
                                {
                                    var colDef = headerGrid.ColumnDefinitions[ci];
                                    var colRight = offsetX + colDef.ActualWidth;
                                    if (x < colRight)
                                    {
                                        targetIndex = ci;
                                        var colCenter = offsetX + colDef.ActualWidth / 2;
                                        if (x < colCenter)
                                        {
                                            Grid.SetColumn(_reorderIndicator, ci);
                                        }
                                        else
                                        {
                                            Grid.SetColumn(_reorderIndicator, ci + 1);
                                        }
                                        break;
                                    }
                                    offsetX = colRight;
                                }
                            }
                        };

                        contentPanel.PointerReleased += (s, e) =>
                        {
                            if (_reorderSourceColIndex != null && _reorderIndicator!.IsVisible)
                            {
                                var targetGridCol = Grid.GetColumn(_reorderIndicator);
                                int targetIndex = Math.Min(targetGridCol, Columns.Count - 1);

                                if (targetIndex != _reorderSourceColIndex)
                                {
                                    var col = Columns[_reorderSourceColIndex.Value];
                                    Columns.RemoveAt(_reorderSourceColIndex.Value);
                                    if (targetIndex > _reorderSourceColIndex.Value)
                                        targetIndex--;
                                    Columns.Insert(targetIndex, col);

                                    if (_headerGrid != null)
                                        RenderHeaderContent(_headerGrid);
                                    if (_mainGrid != null)
                                        RenderRows();
                                }

                                _reorderIndicator.IsVisible = false;
                                _reorderSourceColIndex = null;
                            }
                        };

                        contentPanel.PointerExited += (s, e) =>
                        {
                            if (_reorderIndicator != null && _reorderIndicator.IsVisible)
                            {
                                _reorderIndicator.IsVisible = false;
                                _reorderSourceColIndex = null;
                            }
                        };
                    }

                    // 扩展点叠加到同一格，绝对位置效果，根据ExtendPosition定位
                    if (col is Column c)
                    {
                        foreach (var ext in c.Extends)
                        {
                            if (ext.Content == null) continue;
                            ext.Content.Width = 24;
                            ext.Content.Height = 24;
                            // 默认值
                            ext.Content.HorizontalAlignment = HorizontalAlignment.Right;
                            ext.Content.VerticalAlignment = VerticalAlignment.Center;
                            ext.Content.Margin = new Thickness(4, 0, 4, 0);
                            switch (ext.Position)
                            {
                                case ColumnHeaderExtendPosition.Left:
                                    ext.Content.HorizontalAlignment = HorizontalAlignment.Left;
                                    ext.Content.VerticalAlignment = VerticalAlignment.Center;
                                    ext.Content.Margin = new Thickness(4, 0, 0, 0);
                                    break;
                                case ColumnHeaderExtendPosition.Right:
                                    ext.Content.HorizontalAlignment = HorizontalAlignment.Right;
                                    ext.Content.VerticalAlignment = VerticalAlignment.Center;
                                    ext.Content.Margin = new Thickness(0, 0, 4, 0);
                                    break;
                                case ColumnHeaderExtendPosition.Top:
                                    ext.Content.HorizontalAlignment = HorizontalAlignment.Center;
                                    ext.Content.VerticalAlignment = VerticalAlignment.Top;
                                    ext.Content.Margin = new Thickness(0, 4, 0, 0);
                                    break;
                                case ColumnHeaderExtendPosition.Bottom:
                                    ext.Content.HorizontalAlignment = HorizontalAlignment.Center;
                                    ext.Content.VerticalAlignment = VerticalAlignment.Bottom;
                                    ext.Content.Margin = new Thickness(0, 0, 0, 4);
                                    break;
                                case ColumnHeaderExtendPosition.LeftTop:
                                    ext.Content.HorizontalAlignment = HorizontalAlignment.Left;
                                    ext.Content.VerticalAlignment = VerticalAlignment.Top;
                                    ext.Content.Margin = new Thickness(4, 4, 0, 0);
                                    break;
                                case ColumnHeaderExtendPosition.RightTop:
                                    ext.Content.HorizontalAlignment = HorizontalAlignment.Right;
                                    ext.Content.VerticalAlignment = VerticalAlignment.Top;
                                    ext.Content.Margin = new Thickness(0, 4, 4, 0);
                                    break;
                                case ColumnHeaderExtendPosition.LeftBottom:
                                    ext.Content.HorizontalAlignment = HorizontalAlignment.Left;
                                    ext.Content.VerticalAlignment = VerticalAlignment.Bottom;
                                    ext.Content.Margin = new Thickness(4, 0, 0, 4);
                                    break;
                                case ColumnHeaderExtendPosition.RightBottom:
                                    ext.Content.HorizontalAlignment = HorizontalAlignment.Right;
                                    ext.Content.VerticalAlignment = VerticalAlignment.Bottom;
                                    ext.Content.Margin = new Thickness(0, 0, 4, 4);
                                    break;
                            }
                            cellGrid.Children.Add(ext.Content);
                            Grid.SetRow(ext.Content, 0);
                            Grid.SetColumn(ext.Content, 0);
                        }
                    }
                }
                if (i < Columns.Count)
                {
                    var dragHandle = new Border
                    {
                        Width = 6,
                        Background = Brushes.Transparent,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Stretch,
                        Cursor = new Cursor(StandardCursorType.Arrow),
                        Classes = { "ColumnResizeHandle" } // 添加CSS类，让样式系统处理
                    };
                    // 记录当前列索引
                    int dragColIndex = i;
                    dragHandle.PointerEntered += (s, e) =>
                    {
                        dragHandle.Cursor = new Cursor(StandardCursorType.SizeWestEast);
                    };
                    dragHandle.PointerExited += (s, e) =>
                    {
                        dragHandle.Cursor = new Cursor(StandardCursorType.Arrow);
                    };
                    dragHandle.PointerPressed += (s, e) =>
                    {
                        if (e.GetCurrentPoint(dragHandle).Properties.IsLeftButtonPressed)
                        {
                            _draggingColIndex = dragColIndex;
                            _dragStartX = e.GetPosition(headerGrid).X;
                            if (dragColIndex >= 0 && dragColIndex < headerGrid.ColumnDefinitions.Count)
                            {
                                var colDef = headerGrid.ColumnDefinitions[dragColIndex];
                                // 首次拖动时锁定为像素宽度
                                if (colDef.Width.IsStar || colDef.Width.IsAuto)
                                {
                                    var actual = colDef.ActualWidth;
                                    Columns[dragColIndex].ActualWidth = actual;
                                    colDef.Width = new GridLength(actual, GridUnitType.Pixel);
                                }
                                _dragStartWidth = colDef.Width.Value;
                            }
                            else
                            {
                                _dragStartWidth = col.ActualWidth.HasValue
                                    ? col.ActualWidth.Value
                                    : (col.Width?.IsAbsolute == true
                                        ? col.Width.Value.Value
                                        : 100);
                            }
                            
                            // 计算并设置最小宽度
                            var calculatedMinWidth = CalculateColumnMinWidth(dragColIndex);
                            if (!Columns[dragColIndex].MinWidth.HasValue)
                            {
                                Columns[dragColIndex].MinWidth = calculatedMinWidth;
                            }
                            
                            dragHandle.Cursor = new Cursor(StandardCursorType.SizeWestEast);
                        }
                    };
                    dragHandle.PointerMoved += (s, e) =>
                    {
                        if (_draggingColIndex == dragColIndex && e.GetCurrentPoint(dragHandle).Properties.IsLeftButtonPressed)
                        {
                            if (dragColIndex >= 0 && dragColIndex < headerGrid.ColumnDefinitions.Count)
                            {
                                var x = e.GetPosition(headerGrid).X;
                                var delta = x - _dragStartX;
                                var newWidth = _dragStartWidth + delta;
                                
                                // 应用最小宽度限制
                                var minWidth = Columns[dragColIndex].MinWidth ?? 60;
                                newWidth = Math.Max(minWidth, newWidth);
                                
                                headerGrid.ColumnDefinitions[dragColIndex].Width = new GridLength(newWidth, GridUnitType.Pixel);
                                if (_mainGrid != null && dragColIndex < _mainGrid.ColumnDefinitions.Count)
                                {
                                    _mainGrid.ColumnDefinitions[dragColIndex].Width = new GridLength(newWidth, GridUnitType.Pixel);
                                }
                            }
                        }
                    };
                    dragHandle.PointerReleased += (s, e) =>
                    {
                        if (_draggingColIndex == dragColIndex)
                        {
                            if (dragColIndex >= 0 && dragColIndex < Columns.Count && dragColIndex < headerGrid.ColumnDefinitions.Count)
                            {
                                var finalWidth = headerGrid.ColumnDefinitions[dragColIndex].Width.Value;
                                Columns[dragColIndex].ActualWidth = finalWidth;
                                Columns[dragColIndex].Width = new GridLength(finalWidth, GridUnitType.Pixel); // 强制同步
                            }
                            dragHandle.Cursor = new Cursor(StandardCursorType.Arrow);
                            _draggingColIndex = null;
                        }
                    };
                    cellGrid.Children.Add(dragHandle);
                    Grid.SetRow(dragHandle, 0);
                    Grid.SetColumn(dragHandle, 0);
                }
                var border = new Border
                {
                    BorderBrush = effectiveHeaderBorderBrush,
                    BorderThickness = new Thickness(0,0, 1, 1),
                    Background = effectiveHeaderBackground,
                    Child = cellGrid
                };

                Grid.SetRow(border, 0);
                Grid.SetColumn(border, i);
                headerGridChildren.Add(border);
            }
            headerGrid.ColumnDefinitions = headColumnDefinitions;
            headerGrid.Children.AddRange(headerGridChildren);
        }


        private Control GetEditControl(object? item, BaseColumn col, TreeNode? treeNode = null)
        {
            Control? control = null;
            if (IsMultiple && col is SelectionColumn)
            {
                return GetSelectionCell(item);
            }

            // 获取有效的样式值，确保有备用值
            var effectiveBodyBackground = BodyBackground ?? GetEffectiveBodyBackground() ?? Brushes.Transparent;
            var effectiveBodyForeground = GetRowForeground(treeNode);

            if (col.EditTemplate != null)
            {
                // 使用自定义编辑模板
                control = col.EditTemplate.Build(item);
                if (control != null)
                {
                    control.DataContext = item;
                    // 占满单元格
                    control.VerticalAlignment = VerticalAlignment.Stretch;
                    control.HorizontalAlignment = HorizontalAlignment.Stretch;
                    control.Margin = new Thickness(1);
                    
                    // 应用内容区样式到自定义编辑模板控件
                    ApplyFontPropertiesToControl(control);
                    
                    // 尝试应用圆角
                    if (control is Border border)
                    {
                        border.CornerRadius = new CornerRadius(4);
                    }
                    else if (control is TextBox tb)
                    {
                        tb.CornerRadius = new CornerRadius(4);
                    }
                }
            }
            else
            {
                // 默认实现：TextBox
                var tb = new TextBox
                {
                    Text = item?.GetType().GetProperty((col as Column)?.Binding ?? "")?.GetValue(item)?.ToString() ?? string.Empty,
                    VerticalAlignment = VerticalAlignment.Stretch,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    Margin = new Thickness(1),
                    CornerRadius = new CornerRadius(4),
                    Background = effectiveBodyBackground,
                    FontFamily = BodyFontFamily,
                    FontSize = BodyFontSize,
                    FontStyle = BodyFontStyle,
                    FontWeight = BodyFontWeight,
                    Foreground = effectiveBodyForeground
                };
               
                // 双向绑定
                if (col is Column c && !string.IsNullOrEmpty(c.Binding))
                {
                    var binding = new Avalonia.Data.Binding(c.Binding)
                    {
                        Source = item,
                        Mode = Avalonia.Data.BindingMode.TwoWay
                    };
                    tb.Bind(TextBox.TextProperty, binding);
                }
                control = tb;

            }

            // 根据TreeCellColumnIndex确定是否添加树形结构支持
            int treeCellColIndex = GetTreeCellColumnIndex();
            var built = treeNode != null && Columns != null && Columns.Count > 0 &&
                        treeCellColIndex >= 0 && col == Columns[treeCellColIndex]
                ? CreateTreeCellContent(control!, treeNode, GetColumnPixelWidth(col))
                : control!;

            ApplyDisabledForeground(built, treeNode);
            return built;
        }

        private Control GetSelectionCell(object? item)
        {
            // 查找对应的TreeNode
            TreeNode? treeNode = null;
            if (item != null && _nodeMap.TryGetValue(item, out var node))
            {
                treeNode = node;
            }

            var checkBox = new CheckBox
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                IsChecked = treeNode?.IsSelected ?? false,
                Width = 20,
                Height = 20
            };

            // 根据选择模式、约束条件与节点可选性设置是否可用（已选中节点可取消 → CanSelectNode 内部放行）
            if (treeNode != null)
            {
                checkBox.IsEnabled = CanSelectNode(treeNode);
            }

            checkBox.IsCheckedChanged += (s, e) =>
            {
                if (treeNode != null && item != null)
                {
                    var targetSelection = checkBox.IsChecked == true;

                    // 使用新的选择逻辑处理
                    if (CanSelectNode(treeNode))
                    {
                        HandleNodeSelectionChanged(treeNode, targetSelection);
                        OnItemCheckStatusChanged(item, targetSelection);
                        ItemCheckStatusChangedCommand?.Execute(item);
                        RefreshSelectionVisualState();
                    }
                    else
                    {
                        // 不能选择时，恢复原状态
                        checkBox.IsChecked = treeNode.IsSelected;
                    }
                }
            };
            
            return checkBox;
        }

        /// <summary>
        /// 辅助方法 为控件应用字体相关属性
        /// </summary>
        private void ApplyFontPropertiesToControl(Control control)
        {
            if (control == null) return;

            // 直接针对已知控件类型进行精确设置
            ApplyStylesToSpecificControl(control);
            
            // 递归处理子控件
            ApplyStylesToChildControls(control);
        }

        /// <summary>
        /// 为特定控件类型应用样式
        /// </summary>
        private void ApplyStylesToSpecificControl(Control control)
        {
            // 获取有效的样式值，确保有备用值
            var effectiveBodyBackground = BodyBackground ?? GetEffectiveBodyBackground() ?? Brushes.Transparent;
            var effectiveBodyForeground = BodyForeground ?? GetEffectiveBodyForeground() ?? Brushes.Black;
            
            switch (control)
            {
                case TextBox textBox:
                    textBox.FontFamily = BodyFontFamily;
                    textBox.FontSize = BodyFontSize;
                    textBox.FontStyle = BodyFontStyle;
                    textBox.FontWeight = BodyFontWeight;
                    textBox.Foreground = effectiveBodyForeground;
                    if (textBox.Background == null || textBox.Background == Brushes.Transparent)
                        textBox.Background = effectiveBodyBackground;
                    break;

                case TextBlock textBlock:
                    textBlock.FontFamily = BodyFontFamily;
                    textBlock.FontSize = BodyFontSize;
                    textBlock.FontStyle = BodyFontStyle;
                    textBlock.FontWeight = BodyFontWeight;
                    textBlock.Foreground = effectiveBodyForeground;
                    // TextBlock的Background通常不设置，保持透明
                    break;

                case CheckBox checkBox:
                    checkBox.FontFamily = BodyFontFamily;
                    checkBox.FontSize = BodyFontSize;
                    checkBox.FontStyle = BodyFontStyle;
                    checkBox.FontWeight = BodyFontWeight;
                    checkBox.Foreground = effectiveBodyForeground;
                    break;

                case Button button:
                    button.FontFamily = BodyFontFamily;
                    button.FontSize = BodyFontSize;
                    button.FontStyle = BodyFontStyle;
                    button.FontWeight = BodyFontWeight;
                    button.Foreground = effectiveBodyForeground;
                    break;

                case ComboBox comboBox:
                    comboBox.FontFamily = BodyFontFamily;
                    comboBox.FontSize = BodyFontSize;
                    comboBox.FontStyle = BodyFontStyle;
                    comboBox.FontWeight = BodyFontWeight;
                    comboBox.Foreground = effectiveBodyForeground;
                    if (comboBox.Background == null || comboBox.Background == Brushes.Transparent)
                        comboBox.Background = effectiveBodyBackground;
                    break;

                case NumericUpDown numericUpDown:
                    numericUpDown.FontFamily = BodyFontFamily;
                    numericUpDown.FontSize = BodyFontSize;
                    numericUpDown.FontStyle = BodyFontStyle;
                    numericUpDown.FontWeight = BodyFontWeight;
                    numericUpDown.Foreground = effectiveBodyForeground;
                    if (numericUpDown.Background == null || numericUpDown.Background == Brushes.Transparent)
                        numericUpDown.Background = effectiveBodyBackground;
                    break;

                case DatePicker datePicker:
                    datePicker.FontFamily = BodyFontFamily;
                    datePicker.FontSize = BodyFontSize;
                    datePicker.FontStyle = BodyFontStyle;
                    datePicker.FontWeight = BodyFontWeight;
                    datePicker.Foreground = effectiveBodyForeground;
                    if (datePicker.Background == null || datePicker.Background == Brushes.Transparent)
                        datePicker.Background = effectiveBodyBackground;
                    break;

                // 为其他常见控件添加支持
                default:
                    // 对于未知控件类型，尝试通过反射设置基本字体属性
                    TrySetCommonFontProperties(control);
                    break;
            }
        }

        /// <summary>
        /// 尝试为未知控件类型设置通用字体属性
        /// </summary>
        private void TrySetCommonFontProperties(Control control)
        {
            var type = control.GetType();
            
            // 获取有效的样式值，确保有备用值
            var effectiveBodyBackground = BodyBackground ?? GetEffectiveBodyBackground() ?? Brushes.Transparent;
            var effectiveBodyForeground = BodyForeground ?? GetEffectiveBodyForeground() ?? Brushes.Black;
            
            // 缓存常用属性信息以提高性能
            if (!_fontPropertyCache.TryGetValue(type, out var properties))
            {
                properties = new Dictionary<string, PropertyInfo?>();
                properties["FontFamily"] = type.GetProperty("FontFamily");
                properties["FontSize"] = type.GetProperty("FontSize");
                properties["FontStyle"] = type.GetProperty("FontStyle");
                properties["FontWeight"] = type.GetProperty("FontWeight");
                properties["Foreground"] = type.GetProperty("Foreground");
                properties["Background"] = type.GetProperty("Background");
                
                _fontPropertyCache[type] = properties;
            }

            // 安全地设置属性，优先使用主题系统的值
            TrySetProperty(control, properties["FontFamily"], BodyFontFamily);
            TrySetProperty(control, properties["FontSize"], BodyFontSize);
            TrySetProperty(control, properties["FontStyle"], BodyFontStyle);
            TrySetProperty(control, properties["FontWeight"], BodyFontWeight);
            TrySetProperty(control, properties["Foreground"], effectiveBodyForeground);
            TrySetProperty(control, properties["Background"], effectiveBodyBackground);
        }

        /// <summary>
        /// 安全地设置控件属性
        /// </summary>
        private void TrySetProperty(Control control, PropertyInfo? property, object? value)
        {
            if (property is null || value is null || !property.CanWrite) return;

            try
            {
                if (property.PropertyType.IsAssignableFrom(value.GetType()))
                {
                    property.SetValue(control, value);
                }
            }
            catch
            {
                // 静默忽略设置失败的情况
            }
        }

        // 添加属性缓存字段
        private static readonly Dictionary<Type, Dictionary<string, PropertyInfo?>> _fontPropertyCache = new();
        
        /// <summary>
        /// 递归为子控件应用样式
        /// </summary>
        private void ApplyStylesToChildControls(Control control)
        {
            switch (control)
            {
                case Panel panel:
                    foreach (var child in panel.Children.OfType<Control>())
                    {
                        ApplyFontPropertiesToControl(child);
                    }
                    break;

                case ContentControl contentControl:
                    if (contentControl.Content is Control contentChild)
                        ApplyFontPropertiesToControl(contentChild);
                    break;

                case Border border:
                    if (border.Child is Control borderChild)
                        ApplyFontPropertiesToControl(borderChild);
                    break;

                case Decorator decorator:
                    if (decorator.Child is Control decoratorChild)
                        ApplyFontPropertiesToControl(decoratorChild);
                    break;

                case ItemsControl:
                    // 对于ItemsControl，通常不直接处理其子项，因为它们由数据绑定管理
                    break;
            }
        }
        
        private Control GetReadOnlyControl(object? item, BaseColumn col, TreeNode? treeNode = null)
        {
            if (IsMultiple && col is SelectionColumn)
            {
                return GetSelectionCell(item);
            }

            // 获取有效的样式值，确保有备用值
            var effectiveBodyBackground = BodyBackground ?? GetEffectiveBodyBackground() ?? Brushes.Transparent;
            var effectiveBodyForeground = GetRowForeground(treeNode);

            Control? control = null;
            if (col.ReadOnlyTemplate != null)
            {
                // 使用自定义模板
                control = col.ReadOnlyTemplate.Build(item);
                if (control != null)
                {
                    control.DataContext = item;
                    // 应用样式
                    control.VerticalAlignment = col.VerticalAlignment;
                    control.HorizontalAlignment = col.HorizontalAlignment;
                    
                    // 应用内容区样式到自定义模板控件
                    ApplyFontPropertiesToControl(control);
                    
                    // 特殊处理TextBlock
                    if (control is TextBlock tb)
                    {
                        tb.IsHitTestVisible = true;
                        tb.Background = Brushes.Transparent;
                        tb.FontFamily = BodyFontFamily;
                        tb.FontSize = BodyFontSize;
                        tb.FontStyle = BodyFontStyle;
                        tb.FontWeight = BodyFontWeight;
                        tb.Foreground = effectiveBodyForeground;
                    }
                }
            }
            else
            {
                // 默认实现
                control = new TextBlock
                {
                    Text = item?.GetType().GetProperty((col as Column)?.Binding ?? "")?.GetValue(item)?.ToString() ?? string.Empty,
                    VerticalAlignment = col.VerticalAlignment,
                    HorizontalAlignment = col.HorizontalAlignment,
                    Background = Brushes.Transparent,
                    FontFamily = BodyFontFamily,
                    FontSize = BodyFontSize,
                    FontStyle = BodyFontStyle,
                    FontWeight = BodyFontWeight,
                    Foreground = effectiveBodyForeground,
                    IsHitTestVisible = true,
                    TextWrapping= TextWrapping.Wrap
                };
            }

            // 根据TreeCellColumnIndex确定是否添加树形结构支持
            int treeCellColIndex = GetTreeCellColumnIndex();
            var built = treeNode != null && Columns != null && Columns.Count > 0 &&
                        treeCellColIndex >= 0 && col == Columns[treeCellColIndex]
                ? CreateTreeCellContent(control!, treeNode, GetColumnPixelWidth(col))
                : control!;

            ApplyDisabledForeground(built, treeNode);
            return built;
        }

        /// <summary>禁用节点（结构级/数据级不可选）：把 NodeDisabledForeground 递归覆盖到单元格内容上
        /// （自定义模板列内部的文字控件同样置灰；展开/折叠图标与勾选框不在覆盖范围，各有专属视觉）。</summary>
        private void ApplyDisabledForeground(Control? control, TreeNode? treeNode)
        {
            var brush = NodeDisabledForeground;
            if (brush == null || control == null || treeNode == null) return;
            if (IsNodeSelectable(treeNode)) return;

            ApplyForeground(control, brush);

            static void ApplyForeground(Control target, IBrush brush)
            {
                switch (target)
                {
                    case TextBlock textBlock:
                        textBlock.Foreground = brush;
                        break;
                    case TextBox textBox:
                        textBox.Foreground = brush;
                        break;
                    case Panel panel:
                        foreach (var child in panel.Children.OfType<Control>())
                            ApplyForeground(child, brush);
                        break;
                    case ContentControl contentControl when contentControl.Content is Control contentChild:
                        ApplyForeground(contentChild, brush);
                        break;
                    case Decorator decorator when decorator.Child is Control decoratorChild:
                        ApplyForeground(decoratorChild, brush);
                        break;
                }
            }
        }

        /// <summary>行文字画刷：禁用节点（结构级/数据级不可选）取 NodeDisabledForeground，其余取表体前景。</summary>
        private IBrush GetRowForeground(TreeNode? treeNode)
        {
            var normal = BodyForeground ?? GetEffectiveBodyForeground() ?? Brushes.Black;
            if (treeNode != null && !IsNodeSelectable(treeNode) && NodeDisabledForeground != null)
            {
                return NodeDisabledForeground;
            }
            return normal;
        }

        /// <summary>列的实际渲染像素宽（拖拽后取 ActualWidth；未拖拽取固定宽度；Star/Auto 返回 NaN）。</summary>
        private static double GetColumnPixelWidth(BaseColumn col)
        {
            if (col.ActualWidth.HasValue) return col.ActualWidth.Value;
            if (col.Width is { } w && w.IsAbsolute) return w.Value;
            return double.NaN;
        }

        /// <summary>
        /// 展开/折叠图标左右最小间距（TreeIconSpacingLeft/Right，主题可配）。
        /// 列宽足够宽时右侧（图标↔文字）按列宽适度放宽（200px 起每 40px +1，上限 +8），避免大列宽下文字仍贴图标。
        /// </summary>
        private Thickness GetTreeIconSpacing(double treeColumnWidth)
        {
            double right = TreeIconSpacingRight;
            if (!double.IsNaN(treeColumnWidth) && treeColumnWidth > 200)
            {
                right += Math.Clamp((treeColumnWidth - 200) / 40, 0, 8);
            }
            return new Thickness(TreeIconSpacingLeft, 0, right, 0);
        }

        /// <summary>
        /// 为第一列创建带树形结构的单元格内容
        /// </summary>
        private Control CreateTreeCellContent(Control originalContent, TreeNode treeNode, double treeColumnWidth = double.NaN)
        {
            var container = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            // 图标左右最小间距（主题可配）；列宽较大时在右侧适当加一点呼吸空间，避免文字贴图标
            var iconSpacing = GetTreeIconSpacing(treeColumnWidth);

            // 添加缩进
            if (treeNode.Level > 0)
            {
                var indent = new Border
                {
                    Width = treeNode.Level * IndentWidth,
                    Height = 1
                };
                container.Children.Add(indent);
            }
            // 图标槽位宽：有子节点与叶子占位保持一致，保证同层文字左缘对齐
            double iconSlotSize = Math.Max(TreeIconSize + 6, 18);
            // 添加展开/折叠图标（仅有子节点时显示）
            if (treeNode.HasChildren)
            {
                var iconButton = new Button
                {
                    Content = CreateTreeIcon(treeNode.IsExpanded),
                    Background = Brushes.Transparent,
                    BorderBrush = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    Padding = new Thickness(2),
                    Width = iconSlotSize,
                    Height = iconSlotSize,
                    Margin = iconSpacing,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Cursor = new Cursor(StandardCursorType.Hand),
                    HorizontalContentAlignment = HorizontalAlignment.Center,
                    VerticalContentAlignment = VerticalAlignment.Center
                };

                // 修改悬停效果：改变图标颜色而不是背景
                iconButton.PointerEntered += (s, e) =>
                {
                    // 保持背景透明，只更新图标
                    iconButton.Content = CreateTreeIcon(treeNode.IsExpanded, isHovered: true);
                };

                iconButton.PointerExited += (s, e) =>
                {
                    // 恢复正常图标
                    iconButton.Content = CreateTreeIcon(treeNode.IsExpanded, isHovered: false);
                };

                iconButton.Click += (s, e) =>
                {
                    ToggleNodeExpansion(treeNode);

                    // 更新按钮图标 - 检查鼠标是否仍在按钮上
                    var isCurrentlyHovered = iconButton.IsPointerOver;
                    iconButton.Content = CreateTreeIcon(treeNode.IsExpanded, isHovered: isCurrentlyHovered);

                    e.Handled = true; // 防止触发行点击事件
                };

                container.Children.Add(iconButton);
            }
            else
            {
                // 没有子节点时添加占位空间，保持对齐（与图标同槽位宽、同左右间距）
                var placeholder = new Border
                {
                    Width = iconSlotSize,
                    Height = 1,
                    Margin = iconSpacing
                };
                container.Children.Add(placeholder);
            }

            // 添加原始内容 - 确保编辑控件能够填满剩余空间
            // 如果原始内容是编辑控件（如TextBox），需要让它能够拉伸填满剩余空间
            if (originalContent is TextBox)
            {
                // 为编辑控件设置拉伸属性
                originalContent.HorizontalAlignment = HorizontalAlignment.Stretch;
                originalContent.VerticalAlignment = VerticalAlignment.Stretch;
                
                // 使用Grid替代StackPanel的最后一部分，以便编辑控件能够拉伸
                var contentGrid = new Grid();
                contentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // 缩进
                contentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // 图标
                contentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star }); // 内容（拉伸）
                
                // 重新组织布局
                var fullContainer = new Grid
                {
                    VerticalAlignment = VerticalAlignment.Stretch,
                    HorizontalAlignment = HorizontalAlignment.Stretch
                };
                fullContainer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // 缩进
                fullContainer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // 图标
                fullContainer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star }); // 内容（拉伸）
                
                int colIndex = 0;
                
                // 添加缩进
                if (treeNode.Level > 0)
                {
                    var indent = new Border
                    {
                        Width = treeNode.Level * IndentWidth,
                        Height = 1
                    };
                    Grid.SetColumn(indent, colIndex++);
                    fullContainer.Children.Add(indent);
                }
                else
                {
                    colIndex++; // 跳过缩进列
                }

                // 添加图标
                if (treeNode.HasChildren)
                {
                    var iconButton = new Button
                    {
                        Content = CreateTreeIcon(treeNode.IsExpanded),
                        Background = Brushes.Transparent,
                        BorderBrush = null,
                        BorderThickness = new Thickness(0),
                        Padding = new Thickness(2),
                        Width = Math.Max(TreeIconSize + 6, 18),
                        Height = Math.Max(TreeIconSize + 6, 18),
                        Margin = iconSpacing,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Cursor = new Cursor(StandardCursorType.Hand),
                        HorizontalContentAlignment = HorizontalAlignment.Center,
                        VerticalContentAlignment = VerticalAlignment.Center
                    };

                    // 修改悬停效果：改变图标颜色而不是背景
                    iconButton.PointerEntered += (s, e) =>
                    {
                        iconButton.Content = CreateTreeIcon(treeNode.IsExpanded, isHovered: true);
                    };

                    iconButton.PointerExited += (s, e) =>
                    {
                        iconButton.Content = CreateTreeIcon(treeNode.IsExpanded, isHovered: false);
                    };

                    iconButton.Click += (s, e) =>
                    {
                        ToggleNodeExpansion(treeNode);

                        // 更新按钮图标 - 检查鼠标是否仍在按钮上
                        var isCurrentlyHovered = iconButton.IsPointerOver;
                        iconButton.Content = CreateTreeIcon(treeNode.IsExpanded, isHovered: isCurrentlyHovered);


                        e.Handled = true; // 防止触发行点击事件
                    };
                    
                    Grid.SetColumn(iconButton, colIndex++);
                    fullContainer.Children.Add(iconButton);
                }
                else
                {
                    // 占位空间（与图标同槽位宽、同左右间距）
                    var placeholder = new Border
                    {
                        Width = Math.Max(TreeIconSize + 6, 18),
                        Height = 1,
                        Margin = iconSpacing
                    };
                    Grid.SetColumn(placeholder, colIndex++);
                    fullContainer.Children.Add(placeholder);
                }

                // 添加内容 - 使用剩余空间
                Grid.SetColumn(originalContent, colIndex);
                fullContainer.Children.Add(originalContent);
                
                return fullContainer;
            }
            else
            {
                // 非编辑控件，保持原有的StackPanel布局
                container.Children.Add(originalContent);
                return container;
            }
        }

        private void RenderRow(int rowIndex, int currentClickedColIndex)
        {
            if (_mainGrid == null || Columns == null || rowIndex < 0 || rowIndex >= _flattenedNodes.Count) return;

            // G0.2 行虚拟化：可视窗口之外的行无需实例化（数据镜像/脏行机制已维护正确性）；
            // 窗口尚未初始化（RenderVirtualizedRows 未运行）时 RebuildVirtualRow 幂等可用。
            if (_virtualizationActive)
            {
                if (_virtualFirstRow >= 0 && (rowIndex < _virtualFirstRow || rowIndex > _virtualLastRow))
                {
                    return;
                }
                RebuildVirtualRow(rowIndex, currentClickedColIndex);
                return;
            }

            var treeNode = _flattenedNodes[rowIndex];
            var item = treeNode.Data;
            if (item == null) return;

            // 如果行定义不足，补齐（行高由行定义承载，供 BodyRowHeight 轻量更新）
            while (_mainGrid.RowDefinitions.Count <= rowIndex)
            {
                _mainGrid.RowDefinitions.Add(new RowDefinition { Height = CreateBodyRowHeight() });
            }

            // 先移除该行的所有单元格
            for (int i = _mainGrid.Children.Count - 1; i >= 0; i--)
            {
                var child = _mainGrid.Children[i];
                if (Grid.GetRow(child) == rowIndex)
                {
                    _mainGrid.Children.RemoveAt(i);
                }
            }

            // 渲染该行的每一列
            for (int colIndex = 0; colIndex < Columns.Count; colIndex++)
            {
                var col = Columns[colIndex];
                bool isEditing = rowIndex == CurrentEditingRow;
                
                // 获取有效的样式值，优先使用主题系统的值
                var cellBorderBrush = CellBorderBrush ?? GetEffectiveCellBorderBrush() ?? Brushes.LightGray;
                var bodyBackground = BodyBackground ?? GetEffectiveBodyBackground() ?? Brushes.Transparent;
                var selectedRowBackground = SelectedRowBackground ?? Brushes.LightBlue;
                
                var border = new Border
                {
                    BorderBrush = cellBorderBrush,
                    BorderThickness = new Thickness(0, 0, 1, 1),
                    Background = isEditing ? selectedRowBackground : bodyBackground
                };

                if (rowIndex == CurrentEditingRow && SelectedRowBackground != null)
                    border.Background = SelectedRowBackground;

                Control cellContent;
                if (Editable == false || !isEditing)
                {
                    cellContent = GetReadOnlyControl(item, col, treeNode);
                }
                else
                {
                    // 表格只读或者列只读
                    if (Editable == false || col.IsReadOnly)
                    {
                        cellContent = GetReadOnlyControl(item, col, treeNode);
                    }
                    else
                    {
                        cellContent = GetEditControl(item, col, treeNode);
                        // 仅当前点击的行和列，设置焦点
                        if (rowIndex == CurrentClickedRowIndex && colIndex == currentClickedColIndex)
                        {
                            // 延迟设置焦点，确保控件已加载到可视树
                            cellContent.AttachedToVisualTree += (s, e) =>
                            {
                                cellContent.Focus();
                                // 如果是TextBox，设置光标位置到末尾
                                if (cellContent is TextBox tb)
                                {
                                    tb.CaretIndex = tb.Text?.Length ?? 0;
                                }
                            };
                        }
                    }
                }
                border.Child = cellContent;
                Grid.SetRow(border, rowIndex);
                Grid.SetColumn(border, colIndex);
                _mainGrid.Children.Add(border);
            }
        }

        // ===== G0.2 行虚拟化：渲染入口分流（对齐 Av.DataGrid G0.1）=====

        private void RenderRows()
        {
            if (_mainGrid == null || Columns == null) return;
            EnsureVirtualizationState();
            if (_virtualizationActive)
            {
                RenderVirtualizedRows();
                return;
            }
            RenderFullRows();
        }

        /// <summary>
        /// 判定并应用虚拟化启用状态：平铺节点数 ≥ 阈值 且 BodyRowHeight 为像素时启用。
        /// 小树/非像素行高走既有全量路径（RenderFullRows），回归风险隔离。
        /// </summary>
        private void EnsureVirtualizationState()
        {
            var h = (GridLength)GetValue(BodyRowHeightProperty);
            bool eligible = _flattenedNodes.Count >= VirtualizationThreshold && h.IsAbsolute && h.Value > 0;
            if (eligible != _virtualizationActive)
            {
                _virtualizationActive = eligible;
                _cellBorderPool.Clear();
                _virtualFirstRow = -1;
                _virtualLastRow = -1;
            }
            _virtualRowHeight = h.Value;
        }

        /// <summary>
        /// 虚拟化整表渲染：全量行/列定义（撑起 Extent 与列宽对齐），行内容只实例化可视窗口。
        /// 行号 = _flattenedNodes 平铺索引（与点击/勾选映射一致）。
        /// </summary>
        private void RenderVirtualizedRows()
        {
            _virtualNodes = new List<TreeNode>(_flattenedNodes);
            int total = _virtualNodes.Count;
            _mainGrid!.Children.Clear();
            _mainGrid.RowDefinitions.Clear();
            _mainGrid.ColumnDefinitions.Clear();

            // 列定义与全量渲染一致（同公式，保证与表头列宽对齐）
            var bodyColumnDefinitions = new ColumnDefinitions();
            for (int i = 0; i < Columns!.Count; i++)
            {
                var col = Columns[i];
                bodyColumnDefinitions.Add(new ColumnDefinition
                {
                    SharedSizeGroup = $"Col{i}",
                    Width = col.ActualWidth.HasValue
                        ? new GridLength(col.ActualWidth.Value, GridUnitType.Pixel)
                        : (col.Width ?? GridLength.Star)
                });
            }
            var bodyRowDefinitions = new RowDefinitions();
            for (int r = 0; r < total; r++)
            {
                bodyRowDefinitions.Add(new RowDefinition { Height = CreateBodyRowHeight() });
            }
            _mainGrid.ColumnDefinitions = bodyColumnDefinitions;
            _mainGrid.RowDefinitions = bodyRowDefinitions;

            _virtualFirstRow = -1;
            _virtualLastRow = -1;
            UpdateVirtualWindow(true);
        }

        /// <summary>
        /// 按 ScrollViewer 偏移/视口计算可视窗口 [first,last]（含上下溢出缓冲），
        /// 增量回收离开窗口的行 Border（入池）并实例化进入窗口的行。
        /// </summary>
        private void UpdateVirtualWindow(bool force = false)
        {
            if (!_virtualizationActive || _mainGrid == null || _virtualNodes == null) return;
            int total = _virtualNodes.Count;
            if (total == 0 || _virtualRowHeight <= 0) return;

            double offset = _scrollViewer?.Offset.Y ?? 0;
            double viewport = _scrollViewer?.Viewport.Height ?? 0;
            if (viewport <= 0) viewport = 320; // 布局未完成的首帧估算；ScrollChanged 到达后自动校准

            int firstRaw = (int)Math.Floor(offset / _virtualRowHeight);
            int rawCount = (int)Math.Ceiling((offset + viewport) / _virtualRowHeight) - firstRaw + 1;
            int first = Math.Max(0, firstRaw - VirtualBufferRows);
            int last = Math.Min(total - 1, firstRaw + rawCount + VirtualBufferRows);
            if (first > last) return;
            if (!force && first == _virtualFirstRow && last == _virtualLastRow) return;

            // 1) 回收离开窗口的行（Child 弃置、Border 入池复用）
            for (int i = _mainGrid.Children.Count - 1; i >= 0; i--)
            {
                if (_mainGrid.Children[i] is not Border b) continue;
                int r = Grid.GetRow(b);
                if (r < first || r > last)
                {
                    _mainGrid.Children.RemoveAt(i);
                    RecycleBorder(b);
                }
            }

            // 2) 实例化进入窗口的行（行号 = 平铺索引，Grid.SetRow 直挂真实行号）
            for (int r = first; r <= last; r++)
            {
                if (VirtualRowHasChildren(r)) continue;
                var treeNode = _virtualNodes[r];
                var item = treeNode.Data;
                if (item == null) continue;
                bool isEditing = r == CurrentEditingRow && Editable != false;
                for (int colIndex = 0; colIndex < Columns!.Count; colIndex++)
                {
                    var col = Columns[colIndex];
                    var border = AcquireBorder(r, isEditing);
                    Control content = (!isEditing || col.IsReadOnly)
                        ? GetReadOnlyControl(item, col, treeNode)
                        : GetEditControl(item, col, treeNode);
                    border.Child = content;
                    Grid.SetRow(border, r);
                    Grid.SetColumn(border, colIndex);
                    _mainGrid.Children.Add(border);
                }
            }
            _virtualFirstRow = first;
            _virtualLastRow = last;
        }

        /// <summary>
        /// 重建可视窗口内单行（编辑态切换 / 选中视觉刷新的虚拟化路径）。
        /// </summary>
        private void RebuildVirtualRow(int rowIndex, int currentClickedColIndex)
        {
            if (_mainGrid == null || Columns == null || _virtualNodes == null) return;
            if (rowIndex < 0 || rowIndex >= _virtualNodes.Count) return;

            // 移除并回收该行现有单元格
            for (int i = _mainGrid.Children.Count - 1; i >= 0; i--)
            {
                if (_mainGrid.Children[i] is not Border b) continue;
                if (Grid.GetRow(b) == rowIndex)
                {
                    _mainGrid.Children.RemoveAt(i);
                    RecycleBorder(b);
                }
            }

            var treeNode = _virtualNodes[rowIndex];
            var item = treeNode.Data;
            if (item == null) return;
            bool isEditing = rowIndex == CurrentEditingRow && Editable != false;
            for (int colIndex = 0; colIndex < Columns.Count; colIndex++)
            {
                var col = Columns[colIndex];
                var border = AcquireBorder(rowIndex, isEditing);
                Control content = (!isEditing || col.IsReadOnly)
                    ? GetReadOnlyControl(item, col, treeNode)
                    : GetEditControl(item, col, treeNode);
                // 编辑格焦点（对齐全量路径语义：仅当前点击的行列设置焦点）
                if (rowIndex == CurrentClickedRowIndex && colIndex == currentClickedColIndex && isEditing)
                {
                    var editContent = content;
                    editContent.AttachedToVisualTree += (_, _) =>
                    {
                        editContent.Focus();
                        if (editContent is TextBox tb)
                        {
                            tb.CaretIndex = tb.Text?.Length ?? 0;
                        }
                    };
                }
                border.Child = content;
                Grid.SetRow(border, rowIndex);
                Grid.SetColumn(border, colIndex);
                _mainGrid.Children.Add(border);
            }
        }

        private bool VirtualRowHasChildren(int rowIndex)
        {
            foreach (var child in _mainGrid!.Children)
            {
                if (child is Border b && Grid.GetRow(b) == rowIndex) return true;
            }
            return false;
        }

        /// <summary>
        /// 从池取（或新建）并配置单元格 Border（样式取值与全量路径一致）。
        /// </summary>
        private Border AcquireBorder(int rowIndex, bool isEditing)
        {
            var cellBorderBrush = CellBorderBrush ?? GetEffectiveCellBorderBrush() ?? Brushes.LightGray;
            var bodyBackground = BodyBackground ?? GetEffectiveBodyBackground() ?? Brushes.Transparent;
            var selectedRowBackground = SelectedRowBackground ?? Brushes.LightBlue;
            var border = _cellBorderPool.Count > 0 ? _cellBorderPool.Pop() : new Border();
            border.BorderBrush = cellBorderBrush;
            border.BorderThickness = new Thickness(0, 0, 1, 1);
            border.Background = isEditing ? selectedRowBackground : bodyBackground;
            return border;
        }

        private void RecycleBorder(Border border)
        {
            border.Child = null;
            if (_cellBorderPool.Count < 1024) // 池上限，防长时间滚动内存膨胀
            {
                _cellBorderPool.Push(border);
            }
        }

        /// <summary>
        /// 全量渲染（非虚拟化路径 / 行数少或 Auto 行高时的既有实现）。
        /// </summary>
        private void RenderFullRows()
        {
            if (_mainGrid == null || Columns == null) return;
            _mainGrid.Children.Clear();
            _mainGrid.RowDefinitions.Clear();
            _mainGrid.ColumnDefinitions.Clear();

            RowDefinitions bodyRowDefinitions = new RowDefinitions();
            ColumnDefinitions bodyColumnDefinitions = new ColumnDefinitions();
            Controls controls = new Controls();
            
            // 获取有效的样式值，优先使用主题系统的值
            var cellBorderBrush = CellBorderBrush ?? GetEffectiveCellBorderBrush() ?? Brushes.LightGray;
            var bodyBackground = BodyBackground ?? GetEffectiveBodyBackground() ?? Brushes.Transparent;
            var selectedRowBackground = SelectedRowBackground ?? Brushes.LightBlue;
            
            // 列定义与表头保持一致
            for (int i = 0; i < Columns.Count; i++)
            {
                var col = Columns[i];
                var colDef = new ColumnDefinition
                {
                    SharedSizeGroup = $"Col{i}",
                    Width = col.ActualWidth.HasValue ? new GridLength(col.ActualWidth.Value, GridUnitType.Pixel) : (col.Width ?? GridLength.Star)
                };
                bodyColumnDefinitions.Add(colDef);
            }

            // 使用平铺的树节点列表进行渲染
            int rowIndex = 0;
            foreach (var treeNode in _flattenedNodes)
            {
                var item = treeNode.Data;
                if (item == null) continue;

                bodyRowDefinitions.Add(new RowDefinition { Height = CreateBodyRowHeight() });

                for (int colIndex = 0; colIndex < Columns.Count; colIndex++)
                {
                    var col = Columns[colIndex];
                    bool isEditing = rowIndex == CurrentEditingRow;
                    var border = new Border
                    {
                        BorderBrush = cellBorderBrush,
                        BorderThickness = new Thickness(0, 0, 1, 1),
                        Background = isEditing ? selectedRowBackground : bodyBackground
                    };
                    // 选中行背景色
                    if (rowIndex == CurrentEditingRow && SelectedRowBackground != null)
                        border.Background = SelectedRowBackground;
                    
                    // 内容控件
                    Control cellContent;
                    if (!isEditing || Editable == false)
                    {
                        cellContent = GetReadOnlyControl(item, col, treeNode);
                    }
                    else
                    {
                        if (Editable == false || col.IsReadOnly)
                        {
                            cellContent = GetReadOnlyControl(item, col, treeNode);
                        }
                        else
                        {
                            cellContent = GetEditControl(item, col, treeNode);
                        }
                    }
                    border.Child = cellContent;
                    Grid.SetRow(border, rowIndex);
                    Grid.SetColumn(border, colIndex);

                    controls.Add(border);
                }
                rowIndex++;
            }
            
            _mainGrid.RowDefinitions = bodyRowDefinitions;
            _mainGrid.ColumnDefinitions = bodyColumnDefinitions;
            _mainGrid.Children.AddRange(controls);
        }
        
        /// <summary>
        /// 获取树形单元格的列索引
        /// </summary>
        /// <returns>树形单元格列索引，如果未找到匹配的列则返回-1</returns>
        private int GetTreeCellColumnIndex()
        {
            if (Columns == null || Columns.Count == 0) return -1;

            // 如果指定了TreeCellBinding，优先通过Binding属性匹配
            if (!string.IsNullOrEmpty(TreeCellBinding))
            {
                for (int i = 0; i < Columns.Count; i++)
                {
                    var col = Columns[i];
                    if (col is SelectionColumn) continue; // 跳过选择列
                    
                    // 优先匹配Binding属性（仅Column类型有Binding属性）
                    if (col is Column column && string.Equals(column.Binding, TreeCellBinding, StringComparison.OrdinalIgnoreCase))
                    {
                        return i;
                    }
                }
                
                // 如果指定了TreeCellBinding但没找到匹配的列，返回-1表示未找到
                return -1;
            }

            // 如果没有指定TreeCellBinding，自动选择第一个非SelectionColumn列
            for (int i = 0; i < Columns.Count; i++)
            {
                if (!(Columns[i] is SelectionColumn))
                {
                    return i;
                }
            }

            // 如果都是SelectionColumn，返回第一列
            return 0;
        }
        
        /// <summary>
        /// 仅刷新SelectionColumn的CheckBox选中状态，提高性能
        /// </summary>
        private void RefreshSelectionColumnCheckboxes(bool isChecked)
        {
            if (_mainGrid == null || Columns == null || _flattenedNodes.Count == 0) return;
            // SelectionColumn 必定是第一个
            int selectionColIndex = Columns.IndexOf(Columns.OfType<SelectionColumn>().FirstOrDefault()!);
            if (selectionColIndex < 0) return;
            
            int rowIndex = 0;
            foreach (var treeNode in _flattenedNodes)
            {
                var item = treeNode.Data;
                if (item == null) { rowIndex++; continue; }
                
                // 查找对应的复选框控件并更新状态
                foreach (var child in _mainGrid.Children)
                {
                    if (Grid.GetRow(child) == rowIndex && Grid.GetColumn(child) == selectionColIndex)
                    {
                        if (child is Border border)
                        {
                            // 对于树形单元格，需要深入查找CheckBox
                            var checkBox = FindCheckBoxInControl(border.Child);
                            if (checkBox != null)
                            {
                                // 根据TreeNode的选择状态设置复选框
                                checkBox.IsChecked = treeNode.IsSelected;
                            }
                        }
                        break;
                    }
                }
                rowIndex++;
            }
        }

        /// <summary>
        /// 清空所有节点的选择状态
        /// </summary>
        private void ClearAllNodeSelection()
        {
            foreach (var node in _flattenedNodes)
            {
                node.IsSelected = false;
            }
        }

        /// <summary>
        /// 在控件树中递归查找CheckBox
        /// </summary>
        private CheckBox? FindCheckBoxInControl(Control? control)
        {
            if (control == null) return null;
            
            if (control is CheckBox checkBox)
            {
                return checkBox;
            }
            
            // 如果是Panel类型，递归查找子控件
            if (control is Panel panel)
            {
                foreach (var child in panel.Children.OfType<Control>())
                {
                    var found = FindCheckBoxInControl(child);
                    if (found != null) return found;
                }
            }
            
            // 如果是ContentControl类型，查找内容
            if (control is ContentControl contentControl && contentControl.Content is Control contentChild)
            {
                return FindCheckBoxInControl(contentChild);
            }
            
            // 如果是Border类型，查找子控件
            if (control is Border border && border.Child is Control borderChild)
            {
                return FindCheckBoxInControl(borderChild);
            }
            
            return null;
        }

        /// <summary>
        /// RenderHeader属性变化处理
        /// </summary>
        private void OnRenderHeaderChanged()
        {
            if (_headerGrid != null)
            {
                UpdateHeaderVisibility();
            }
        }

        /// <summary>
        /// 更新表头可见性
        /// </summary>
        private void UpdateHeaderVisibility()
        {
            if (_headerGrid != null)
            {
                _headerGrid.IsVisible = RenderHeader;
                
                // 获取父级Grid并设置第一行的高度
                if (_headerGrid.Parent is Grid parentGrid && parentGrid.RowDefinitions.Count > 0)
                {
                    parentGrid.RowDefinitions[0].Height = RenderHeader ? GridLength.Auto : new GridLength(0);
                }
                
                if (RenderHeader)
                {
                    RenderHeaderContent(_headerGrid);
                }
                else
                {
                    _headerGrid.Children.Clear();
                }
            }
        }
    }
}
