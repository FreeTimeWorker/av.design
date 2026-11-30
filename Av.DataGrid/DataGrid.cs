using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Columns;
using Av.NumberInput.Controls;
using Av.TextBox.Controls;
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Reflection;
using ShapesPath = Avalonia.Controls.Shapes.Path;

namespace Av.DataGrid
{
    public partial class DataGrid : TemplatedControl
    {
        private Grid? _headerGrid;
        private Grid? _mainGrid;
        private ScrollViewer? _scrollViewer;
        /// <summary>
        /// 全局body点击事件是否已经绑定
        /// </summary>
        private bool _mainGridPointerHandlerAttached = false;
        /// <summary>
        /// 当前绑定的数据源，用于取消订阅事件
        /// </summary>
        private IEnumerable? _currentItemsSource;
        /// <summary>
        /// 数据项属性变更合并刷新：IsSelected（选中列 BindingPath）变更的行，仅定向刷新勾选态
        /// </summary>
        private readonly Dictionary<int, object?> _dirtySelectionRows = new();
        /// <summary>
        /// 数据项属性变更合并刷新：其它属性变更的行，需要整行重建
        /// </summary>
        private readonly Dictionary<int, object?> _dirtyRebuildRows = new();
        /// <summary>
        /// 是否已排队脏行合并刷新回调（同一批属性变更只重建/刷新一次）
        /// </summary>
        private bool _dirtyFlushScheduled;
        /// <summary>
        /// 批量置位期间抑制逐项 PropertyChanged 反应（SetAllChecked 内部使用）
        /// </summary>
        private bool _suppressItemChangeReaction;
        /// <summary>
        /// 程序化刷新勾选控件时抑制 IsCheckedChanged 触发的行级命令/镜像重复处理
        /// </summary>
        private bool _suppressRowCheckboxEvents;
        /// <summary>
        /// 表头全选 CheckBox 引用（外部 SetAllChecked 时保持表头状态同步）
        /// </summary>
        private CheckBox? _headerSelectionCheckBox;
        /// <summary>
        /// 上一次点击的行索引
        /// </summary>
        public int LastClickedRowIndex { get; private set; } = -1;

        /// <summary>
        /// 当前点击的行索引
        /// </summary>
        public int CurrentClickedRowIndex { get; private set; } = -1;

        /// <summary>
        /// 渲染相关属性（样式/结构）变化后的合并刷新标记：同一帧多次属性变化只重渲染一次。
        /// 背景：DataGrid 表头/表体是手写 Grid 布局，Avalonia 不会因 StyledProperty 变化自动重绘内容，
        /// 此前所有样式属性（行高/字号/颜色/IsMultiple 等）变更均不实时生效，需在此注册统一渲染入口。
        /// </summary>
        private bool _visualHeaderDirty;
        private bool _visualBodyDirty;
        private bool _visualFlushScheduled;
        /// <summary>
        /// 行高轻量更新标记（只改 RowDefinition 高度，不重建行内容；拖动行高滑杆时避免整表重建）
        /// </summary>
        private bool _bodyRowHeightUpdateScheduled;
        private bool _headerRowHeightUpdateScheduled;
        /// <summary>
        /// SelectionColumn 组件托管：多选关闭时从 Columns 移除并暂存（保留用户自定义 BindingPath/Width 等），
        /// 多选重开时恢复到原位置，避免渲染过滤导致的行/列索引映射问题。
        /// </summary>
        private SelectionColumn? _detachedSelectionColumn;
        private int _detachedSelectionColumnIndex = -1;
        /// <summary>
        /// 程序化列增删（列重排拖拽等已自行渲染）期间抑制 CollectionChanged 触发的重复重渲染
        /// </summary>
        private bool _suppressColumnCollectionRender;

        // ===== 行虚拟化（G0.1：可视窗口 + Border 行池回收）=====
        // 策略：RowDefinitions/ColumnDefinitions 仍全量建立（撑起 ScrollViewer Extent 与列对齐），
        // 行 Border 只实例化「可视窗口 + 上下溢出缓冲」范围；滚动时增量补进/回收。
        // 行 Border 始终挂真实数据行号（Grid.SetRow=数据索引）→ 行点击 GetRow 反查、
        // 勾选定向刷新（SetRowCheckBoxState/SyncSelectionRowsState 遍历 children 按行号匹配）、
        // 脏行合并 flush 等既有机制在虚拟化下天然兼容，无需改数据层。
        // 启用条件：数据行数 ≥ VirtualizationThreshold 且 BodyRowHeight 为像素（Auto 行高无法精确
        // 计算可视窗口 → 强制走既有全量渲染路径，保证正确性）。
        private const int VirtualBufferRows = 6;
        private const int VirtualizationThreshold = 80;
        private bool _virtualizationActive;
        private double _virtualRowHeight;
        private int _virtualFirstRow = -1;
        private int _virtualLastRow = -1;
        private List<object>? _virtualItems;
        private readonly Stack<Border> _cellBorderPool = new();

        static DataGrid()
        {
            ItemsSourceProperty.Changed.AddClassHandler<DataGrid>((dg, _) => dg.OnItemsSourceChanged());
            ColumnsProperty.Changed.AddClassHandler<DataGrid>((dg, e) => dg.OnColumnsPropertyReplaced(e));

            // 表头渲染类属性变化 → 重渲染表头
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

            // 表体渲染类属性变化 → 重渲染表体（字号/字体族参与表头自动列宽计算，需同时刷表头）
            RefreshBodyOn(BodyFontSizeProperty, true);
            RefreshBodyOn(BodyFontFamilyProperty, true);
            RefreshBodyOn(BodyFontWeightProperty, false);
            RefreshBodyOn(BodyFontStyleProperty, false);
            RefreshBodyOn(BodyForegroundProperty, false);
            RefreshBodyOn(BodyBackgroundProperty, false);
            RefreshBodyOn(CellBorderBrushProperty, false);
            RefreshBodyOn(SelectedRowBackgroundProperty, false);
            RefreshBodyOn(EditableProperty, false);
            RefreshBodyOn(IsTextSelectableProperty, false);

            // 行高变化 → 轻量更新行定义（不重建行内容，拖动滑杆时避免整表重建）
            BodyRowHeightProperty.Changed.AddClassHandler<DataGrid>((dg, _) => dg.ScheduleBodyRowHeightUpdate());
            HeaderRowHeightProperty.Changed.AddClassHandler<DataGrid>((dg, _) => dg.ScheduleHeaderRowHeightUpdate());

            // 多选开关 / 多选列宽（列增删与渲染联动）
            IsMultipleProperty.Changed.AddClassHandler<DataGrid>((dg, _) => dg.OnIsMultiplePropertyChanged());
            SelectionColumnWidthProperty.Changed.AddClassHandler<DataGrid>((dg, e) => dg.OnSelectionColumnWidthChanged(e));
        }

        private static void RefreshHeaderOn(AvaloniaProperty property)
            => property.Changed.AddClassHandler<DataGrid>((dg, _) => dg.MarkVisualDirty(true, false));

        private static void RefreshBodyOn(AvaloniaProperty property, bool alsoHeader)
            => property.Changed.AddClassHandler<DataGrid>((dg, _) => dg.MarkVisualDirty(alsoHeader, true));

        public DataGrid()
        {
            Columns ??= new ObservableCollection<BaseColumn>();
            Columns.CollectionChanged += OnColumnsCollectionChanged;
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            // 监听应用级资源变化（主题切换时会触发）
            if (Application.Current != null)
            {
                Application.Current.ResourcesChanged += OnApplicationResourcesChanged;
            }
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            // 取消订阅
            if (Application.Current != null)
            {
                Application.Current.ResourcesChanged -= OnApplicationResourcesChanged;
            }
        }

        private void OnApplicationResourcesChanged(object? sender, ResourcesChangedEventArgs e)
        {
            // 主题资源变化时重新渲染表头和表体
            if (_headerGrid != null)
            {
                RenderHeader(_headerGrid);
            }
            if (_mainGrid != null && ItemsSource != null)
            {
                RenderRows();
            }
        }

        /// <summary>
        /// 初始化组件（占位方法，保持代码结构一致性）
        /// </summary>
        private void InitializeComponent()
        {
            // 这里可以添加额外的初始化逻辑
            // 目前主要的初始化工作在构造函数中完成
        }

        /// <summary>
        /// SelectionColumn 组件托管延迟队列标记（IsMultiple 属性变化后下一帧执行，
        /// 保证此时 Columns 已由 XAML/代码填充完毕，避免双多选列）
        /// </summary>
        private bool _columnPolicyScheduled;

        /// <summary>
        /// 按当前 IsMultiple 状态托管 SelectionColumn：
        /// 多选开 → 确保 Columns 中存在（已有则用；曾暂存则恢复原位并保留用户自定义配置）；
        /// 多选关 → 从 Columns 移除并暂存，使列表不残留占位的空列（此前 false 态会把该列当普通列渲染出"列1"）。
        /// 移除与恢复都保持列对象实例，避免用户自定义的 BindingPath/Width 等配置丢失。
        /// </summary>
        private bool ApplySelectionColumnPolicy()
        {
            if (Columns == null) return false;
            // 列增删的渲染统一由调用方驱动（OnApplyTemplate 紧随渲染 / IsMultiple 变化后 MarkVisualDirty），
            // 抑制 CollectionChanged 触发的重复重渲染，避免大表初次挂载双倍重建
            _suppressColumnCollectionRender = true;
            try
            {
                return IsMultiple ? EnsureSelectionColumn() : RemoveSelectionColumnsForSingleMode();
            }
            finally
            {
                _suppressColumnCollectionRender = false;
            }
        }

        private bool EnsureSelectionColumn()
        {
            if (Columns == null) return false;
            // 检查是否已存在 SelectionColumn
            if (Columns.OfType<SelectionColumn>().Any())
            {
                _detachedSelectionColumn = null;
                _detachedSelectionColumnIndex = -1;
                return false;
            }
            // 多选重开时优先恢复暂存的列（保留 BindingPath/Width 等自定义配置），否则新建
            SelectionColumn selectionCol;
            int insertAt = 0;
            if (_detachedSelectionColumn != null)
            {
                selectionCol = _detachedSelectionColumn;
                insertAt = Math.Clamp(_detachedSelectionColumnIndex, 0, Columns.Count);
                _detachedSelectionColumn = null;
                _detachedSelectionColumnIndex = -1;
            }
            else
            {
                selectionCol = new SelectionColumn
                {
                    Header = string.Empty,
                    Width = SelectionColumnWidth,
                    HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center
                };
            }
            // Columns 增删会触发 CollectionChanged → 合并调度重渲染
            Columns.Insert(insertAt, selectionCol);
            return true;
        }

        /// <summary>
        /// 单选模式下移除全部 SelectionColumn 并暂存第一列（记录其原位置），供多选重开时恢复。
        /// </summary>
        private bool RemoveSelectionColumnsForSingleMode()
        {
            if (Columns == null) return false;
            var selectionCols = Columns.OfType<SelectionColumn>().ToList();
            if (selectionCols.Count == 0) return false;

            int firstIndex = int.MaxValue;
            foreach (var sc in selectionCols)
            {
                int idx = Columns.IndexOf(sc);
                if (idx >= 0 && idx < firstIndex) firstIndex = idx;
                Columns.Remove(sc);
            }
            _detachedSelectionColumn = selectionCols[0];
            _detachedSelectionColumnIndex = firstIndex == int.MaxValue ? 0 : firstIndex;
            return true;
        }

        private void OnIsMultiplePropertyChanged()
        {
            if (!IsMultiple)
            {
                // 单选模式下 SelectedItems 只承载当前选中行，清空多选残留的镜像
                SelectedItems?.Clear();
            }
            // 列托管延迟到下一帧：若同步执行，IsMultiple 初始即 true 的 XAML/代码场景下，
            // 属性变化会先于 Columns 内容填充触发自动插列，随后用户声明的 SelectionColumn 再加入 → 双多选列
            if (_columnPolicyScheduled) return;
            _columnPolicyScheduled = true;
            Dispatcher.UIThread.Post(() =>
            {
                _columnPolicyScheduled = false;
                if (ApplySelectionColumnPolicy())
                {
                    MarkVisualDirty(true, true);
                }
            });
        }

        private void OnSelectionColumnWidthChanged(AvaloniaPropertyChangedEventArgs e)
        {
            // 同步自动插入列（其 Width 由 SelectionColumnWidth 决定）到新值；用户显式设置过的宽度不动
            if (e.OldValue is GridLength { IsAbsolute: true } oldWidth && Columns != null && e.NewValue is GridLength newWidth)
            {
                foreach (var sc in Columns.OfType<SelectionColumn>())
                {
                    if (sc.Width is { IsAbsolute: true } w && Math.Abs(w.Value - oldWidth.Value) < 0.01)
                    {
                        sc.Width = newWidth;
                    }
                }
            }
            MarkVisualDirty(true, true);
        }

        /// <summary>
        /// 渲染相关属性变化后的合并刷新入口：同一帧/同一批属性变化只 Post 一次，
        /// flush 时读取最新属性值统一重渲染（避免逐属性触发多次整表重建）。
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
                if (_headerGrid != null)
                {
                    RenderHeader(_headerGrid);
                }
            }
            if (_visualBodyDirty)
            {
                _visualBodyDirty = false;
                if (_mainGrid != null && ItemsSource != null)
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
        /// 列集合整体被替换（Columns 属性赋值）时切换订阅并重渲染。
        /// </summary>
        private void OnColumnsPropertyReplaced(AvaloniaPropertyChangedEventArgs e)
        {
            if (e.OldValue is ObservableCollection<BaseColumn> oldCols)
            {
                oldCols.CollectionChanged -= OnColumnsCollectionChanged;
            }
            if (e.NewValue is ObservableCollection<BaseColumn> newCols)
            {
                newCols.CollectionChanged += OnColumnsCollectionChanged;
            }
            MarkVisualDirty(true, true);
        }

        private void OnColumnsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (_suppressColumnCollectionRender) return;
            // 列增删后表头/表体结构都变化，合并重渲染一次
            MarkVisualDirty(true, true);
        }

        /// <summary>
        /// 行渲染宽：SelectionColumn 未显式设置像素宽度（默认 1* Star）时统一取 SelectionColumnWidth，
        /// 保证多选列视觉宽度一致（主题默认 40），而不是参与 Star 分摊被挤压。
        /// </summary>
        private GridLength GetColumnRenderWidth(BaseColumn col)
        {
            if (col.ActualWidth.HasValue)
            {
                return new GridLength(col.ActualWidth.Value, GridUnitType.Pixel);
            }
            if (col is SelectionColumn && (col.Width == null || col.Width.Value.IsStar || col.Width.Value.IsAuto))
            {
                return (GridLength)GetValue(SelectionColumnWidthProperty);
            }
            return col.Width ?? new GridLength(1, GridUnitType.Star);
        }

        /// <summary>
        /// 当前表体行高的行定义值（像素行高由 RowDefinition 承载，便于 BodyRowHeight 变化时轻量更新）。
        /// </summary>
        private GridLength CreateBodyRowHeight()
        {
            var h = (GridLength)GetValue(BodyRowHeightProperty);
            return h.IsAbsolute ? new GridLength(h.Value, GridUnitType.Pixel) : new GridLength(1, GridUnitType.Auto);
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            // 渲染前先按当前多选状态托管 SelectionColumn（IsMultiple=true 补列 / false 移除暂存）
            ApplySelectionColumnPolicy();
            _headerGrid = e.NameScope.Find<Grid>("HeaderGrid");
            _mainGrid = e.NameScope.Find<Grid>("MainGrid");
            _scrollViewer = e.NameScope.Find<ScrollViewer>("PART_ScrollViewer");
            if (_scrollViewer != null && _headerGrid != null)
            {
                // 监听 ScrollViewer 的 ScrollChanged 事件
                _scrollViewer.ScrollChanged += ScrollViewer_ScrollChanged;
            }
            RenderHeader(_headerGrid!);
            RenderRows();
            AttachMainGridPointerHandler();

            // G0.1 行虚拟化：首帧 ScrollViewer 完成布局后按真实视口校准可视窗口
            //（RenderRows 时 Viewport 尚为 0，只能按估算实例化顶部缓冲行）
            Dispatcher.UIThread.Post(() =>
            {
                if (_virtualizationActive) UpdateVirtualWindow(true);
            });
        }
        private void ScrollViewer_ScrollChanged(object? sender, ScrollChangedEventArgs e)
        {
            // G1.3 中继：外部（SelectTable 滚动触底加载等）可订阅 DataGrid.ScrollChanged（带绝对量）
            if (_scrollViewer != null)
            {
                ScrollChanged?.Invoke(this, new DataGridScrollChangedEventArgs(
                    _scrollViewer.Offset.Y, _scrollViewer.Viewport.Height, _scrollViewer.Extent.Height));
            }
            if (_scrollViewer != null && _headerGrid != null)
            {
                // 手动更新 HeaderGrid 的 Margin 属性
                _headerGrid.Margin = new Thickness(-_scrollViewer.Offset.X, 0, 0, 0);
            }
            // G0.1 行虚拟化：滚动/视口变化时增量刷新可视窗口
            if (_virtualizationActive)
            {
                UpdateVirtualWindow();
            }
        }
        private void AttachMainGridPointerHandler()
        {
            if (_mainGrid != null && !_mainGridPointerHandlerAttached)
            {
                // handledEventsToo=true：只读单元格内容是 SelectableTextBlock（默认只读渲染），它会把
                // PointerPressed 标记为已处理以启动文本选择；若不接收"已处理"事件，只读表里点文字反而不会
                // 触发行点击/选中/RowClickCommand（Rollback 风险：行为静默失效）。
                _mainGrid.AddHandler(InputElement.PointerPressedEvent, MainGrid_PointerPressed,
                    Avalonia.Interactivity.RoutingStrategies.Bubble, handledEventsToo: true);
                _mainGridPointerHandlerAttached = true;
            }
        }

        private void MainGrid_PointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (_mainGrid == null || Columns == null || ItemsSource == null) return;
            var visual = e.Source as Visual;
            if (visual == null) return;

            // 编辑控件（文本框）内按下保持原语义：编辑中的单元格点击不重走行点击，
            // 否则会重建该行、打断正在输入的光标/选区。
            // 注意：类型必须全限定——本仓库存在 Av.TextBox 命名空间，简单名 TextBox 会被解析成命名空间（CS0118）。
            if (visual is Avalonia.Controls.TextBox || visual.GetVisualAncestors().OfType<Avalonia.Controls.TextBox>().Any()) return;

            var source = FindCellBorder(visual);
            if (source == null) return;
            int row = Grid.GetRow(source);
            int col = Grid.GetColumn(source);
            if (row < 0 || col < 0) return;

            // 多选情况下，点击SelectionColumn时切换选中状态
            if (IsMultiple && Columns[col] is SelectionColumn)
            {
                // 命中的就是勾选框本身 → 交给 CheckBox 自己切换（它在 Click/释放时切换一次并走同一套
                // SelectedItems 镜像/数据写回/事件）。若这里再按"按下"切换一次，同一次点击会切换两遍
                // （先勾上、松手又取消），表现为"勾选框点不动"。单元格空白处按下才由本路径切换。
                if (IsInsideCheckBox(visual)) return;

                object? rowData = null;
                int rowIndex = 0;
                foreach (var item in ItemsSource)
                {
                    if (rowIndex == row)
                    {
                        rowData = item;
                        break;
                    }
                    rowIndex++;
                }
                if (rowData == null) return;
                bool isChecked = !GetItemIsSelected(rowData);
                // SelectedItems 镜像同步（数据真相为准，避免镜像滞后导致错位）
                SelectedItems ??= new ObservableCollection<object>();
                if (isChecked)
                {
                    if (!SelectedItems.Contains(rowData)) SelectedItems.Add(rowData);
                }
                else
                {
                    SelectedItems.Remove(rowData);
                }
                // 自动同步数据项的 IsSelected 属性
                SyncIsSelectedProperty(rowData, isChecked);
                // 定向刷新本行勾选控件（不再全表横扫刷新，避免勾一行全表联动）
                SetRowCheckBoxState(row, isChecked);
                UpdateHeaderCheckBoxState();
                ItemCheckStatusChangedCommand?.Execute(rowData);
                OnItemCheckStatusChanged(rowData, isChecked);
                return;
            }

            LastClickedRowIndex = CurrentClickedRowIndex;
            CurrentClickedRowIndex = row;
            object? rowData2 = null;
            int rowIndex2 = 0;
            foreach (var item in ItemsSource)
            {
                if (rowIndex2 == row)
                {
                    rowData2 = item;
                    break;
                }
                rowIndex2++;
            }
            if (rowData2 == null) return;
            var column = Columns[col];
            // 先执行外部Command
            if (RowClickCommand != null && RowClickCommand.CanExecute(null))
            {
                var param = new { RowData = rowData2, Column = column };
                RowClickCommand.Execute(param);
            }
            // 多选/单选逻辑
            if (IsMultiple)
            {
                // 不修改当前行选中状态
            }
            else
            {
                if (SelectedItems == null)
                    SelectedItems = new ObservableCollection<object>();
                SelectedItems.Clear();
                SelectedItems.Add(rowData2);
                ItemCheckStatusChangedCommand?.Execute(rowData2);
                OnItemCheckStatusChanged(rowData2, true);
            }
            // 默认行为：切换编辑行
            if (Editable)
            {
                if (CurrentEditingRow != row)
                {
                    CurrentEditingRow = row;
                    RenderRow(CurrentEditingRow, col);
                    RenderRow(LastClickedRowIndex, col);
                }
            }
            else
            {
                // 不可编辑：不存在"编辑行"，只就地刷新选中行底色。
                // 不重建单元格——重建会把默认只读单元格（SelectableTextBlock）整个换新实例，
                // 用户刚拖出的文本选择立刻丢失（表现为"只读表文字选不中/复制不了"）。
                CurrentEditingRow = row;
                RefreshRowSelectionVisuals();
            }
        }

        /// <summary>
        /// 从命中元素解析"单元格 Border"：只认直挂 <c>MainGrid</c> 的那一个（行号/列号由它身上的
        /// <c>Grid.SetRow/SetColumn</c> 承载）。<b>不能退化为"最近的 Border 祖先"</b>：复选框等控件自身模板里的
        /// Border 不带行列号（默认 (0,0)），被当成命中源会被误判成首行勾选列——实测表现为"勾选任意一行的复选框
        /// 都会连带切换首行"（回归用例 Av.SelectTable.Tests/MultiSelectCheckboxCrossRowTests）。
        /// </summary>
        private Border? FindCellBorder(Visual visual)
        {
            if (_mainGrid == null) return null;
            if (visual is Border { } self && ReferenceEquals(self.GetVisualParent(), _mainGrid)) return self;
            foreach (var ancestor in visual.GetVisualAncestors())
            {
                if (ancestor is Border b && ReferenceEquals(b.GetVisualParent(), _mainGrid)) return b;
            }
            return null;
        }

        /// <summary>
        /// 命中元素是否落在单元格里的 CheckBox（勾选框自身）内部：从命中元素向上找，遇到 CheckBox 即为真，
        /// 到单元格 Border（直挂 MainGrid）为假。勾选列按下路径据此让位给 CheckBox 自身的切换，
        /// 避免同一次点击被两处各切一次。
        /// </summary>
        private bool IsInsideCheckBox(Visual visual)
        {
            for (Visual? current = visual; current != null; current = current.GetVisualParent())
            {
                if (current is CheckBox) return true;
                if (current is Border b && ReferenceEquals(b.GetVisualParent(), _mainGrid)) return false;
            }
            return false;
        }

        /// <summary>
        /// 就地刷新全部行的选中底色（不重建单元格内容，保住 SelectableTextBlock 的文本选择）。
        /// 高亮规则与各渲染路径保持一致：全量路径 SelectedRowBackground 非空即高亮；
        /// 虚拟化路径的编辑态本来就要求 Editable（见 RebuildVirtualRow/AcquireBorder）。
        /// </summary>
        private void RefreshRowSelectionVisuals()
        {
            if (_mainGrid == null) return;
            var bodyBackground = BodyBackground ?? GetEffectiveBodyBackground() ?? Brushes.Transparent;
            var selectedRowBackground = SelectedRowBackground ?? Brushes.LightBlue;
            foreach (var child in _mainGrid.Children)
            {
                if (child is not Border border) continue;
                int r = Grid.GetRow(border);
                bool highlight = r == CurrentEditingRow && (_virtualizationActive ? Editable : SelectedRowBackground != null);
                border.Background = highlight ? selectedRowBackground : bodyBackground;
            }
        }


        // 在 RenderHeader 方法中使用
        private ShapesPath CreateSortIcon(SortDirection direction, bool isActive)
        {
            // 几何来自统一注册表 Av.Geometry.Icon.*（主题/页面可覆盖），组件 Generic.axaml 同键兜底；兜底 Parse 串仅作最后防线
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
        private void OnItemsSourceChanged()
        {
            // 取消订阅旧数据源的 CollectionChanged 和 PropertyChanged
            if (_currentItemsSource is INotifyCollectionChanged oldNotify)
            {
                oldNotify.CollectionChanged -= OnCollectionChanged;
            }
            if (_currentItemsSource != null)
            {
                foreach (var item in _currentItemsSource)
                {
                    if (item is INotifyPropertyChanged notify)
                    {
                        notify.PropertyChanged -= OnItemPropertyChanged;
                    }
                }
            }

            // 订阅新数据源的 CollectionChanged 和 PropertyChanged
            _currentItemsSource = ItemsSource;
            if (_currentItemsSource is INotifyCollectionChanged newNotify)
            {
                newNotify.CollectionChanged += OnCollectionChanged;
            }
            if (_currentItemsSource != null)
            {
                foreach (var item in _currentItemsSource)
                {
                    if (item is INotifyPropertyChanged notify)
                    {
                        notify.PropertyChanged += OnItemPropertyChanged;
                    }
                }
            }

            // 清理待合并刷新状态，按数据重建选中镜像（数据真相 = 选中列 BindingPath 属性）
            _dirtySelectionRows.Clear();
            _dirtyRebuildRows.Clear();
            RebuildSelectedItemsFromData();

            // 更新行
            RenderRows();
            UpdateHeaderCheckBoxState();
        }

        /// <summary>
        /// 集合内容变化（增删/清空）时重新渲染全部行。
        /// 注意：ItemsSource 引用可能不变（如 ObservableCollection 的 Clear+Add），
        /// 因此必须订阅 CollectionChanged 而非仅依赖 ItemsSourceProperty.Changed。
        /// 合并多次触发：Clear+Add N 次只重渲染一次，避免高频全量重建卡死界面。
        /// </summary>
        private bool _renderScheduled;
        private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (_renderScheduled) return;
            _renderScheduled = true;
            Dispatcher.UIThread.Post(() =>
            {
                _renderScheduled = false;
                if (_mainGrid != null && ItemsSource != null)
                {
                    // 集合结构变化后，旧的按行号脏状态全部失效；按新数据重建选中镜像
                    _dirtySelectionRows.Clear();
                    _dirtyRebuildRows.Clear();
                    RebuildSelectedItemsFromData();
                    RenderRows();
                    UpdateHeaderCheckBoxState();
                }
            });
        }

        /// <summary>
        /// 数据项属性改变时标记脏行并合并刷新。
        /// PropertyChanged 可能在后台线程触发（如备份任务状态更新），
        /// 因此统一封送到 UI 线程处理；同一批属性变更只合并为一次 flush，
        /// 避免"全选"等逐条置位场景产生 n 次 Post × n 次整行重建的卡死风暴。
        /// 选中列 BindingPath（默认 IsSelected）变更只定向刷新勾选态，不整行重建。
        /// </summary>
        private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_suppressItemChangeReaction || sender == null) return;
            // 本回调在**数据项所在线程**执行——可能是后台线程。
            // 因此这里只碰普通字段：不能读 ItemsSource（StyledProperty → AvaloniaObject.GetValue 线程亲和校验，
            // 跨线程读直接抛 "The calling thread cannot access this object because a different thread owns it."）。
            // 守卫移入封送后的 lambda，在 UI 线程判断（回归：DataGridBackgroundThreadTests 实测该行抛异常）。
            Dispatcher.UIThread.Post(() =>
            {
                if (_mainGrid == null || ItemsSource == null) return;

                // 找到该对象的行索引
                int rowIndex = -1;
                int idx = 0;
                foreach (var item in ItemsSource)
                {
                    if (item == sender)
                    {
                        rowIndex = idx;
                        break;
                    }
                    idx++;
                }
                if (rowIndex < 0) return;

                // 是否命中选中列绑定属性（外部置位 IsSelected 的同步入口）
                bool isSelectionProp = false;
                var selectionCol = Columns?.OfType<SelectionColumn>().FirstOrDefault();
                if (selectionCol != null)
                {
                    var bindingPath = selectionCol.BindingPath ?? "IsSelected";
                    isSelectionProp = string.Equals(e.PropertyName, bindingPath, StringComparison.Ordinal);
                }

                if (isSelectionProp)
                    _dirtySelectionRows[rowIndex] = sender;
                else
                    _dirtyRebuildRows[rowIndex] = sender;
                ScheduleDirtyFlush();
            });
        }

        /// <summary>
        /// 排队一次脏行合并刷新（已排队则不重复排队；flush 时统一处理累计的脏行）
        /// </summary>
        private void ScheduleDirtyFlush()
        {
            if (_dirtyFlushScheduled) return;
            _dirtyFlushScheduled = true;
            Dispatcher.UIThread.Post(FlushDirtyRows);
        }

        /// <summary>
        /// 合并刷新脏行：选中态变更行只同步镜像 + 定向更新勾选控件；
        /// 其它属性变更行整行重建；半数以上行需要重建时退化为一次全量 RenderRows。
        /// </summary>
        private void FlushDirtyRows()
        {
            _dirtyFlushScheduled = false;
            if (_mainGrid == null || Columns == null || ItemsSource == null) return;

            if (_dirtySelectionRows.Count > 0)
            {
                SyncSelectionRowsState(_dirtySelectionRows);
                _dirtySelectionRows.Clear();
            }

            if (_dirtyRebuildRows.Count > 0)
            {
                // 大量行整行重建时，逐行 RenderRow 的移除扫描会退化 O(n²)，改一次全量重建
                int dirtyCount = _dirtyRebuildRows.Count;
                if (dirtyCount * 2 >= ItemsSource.Cast<object>().Count())
                {
                    _dirtyRebuildRows.Clear();
                    RenderRows();
                }
                else
                {
                    foreach (var kv in _dirtyRebuildRows)
                    {
                        if (kv.Key == CurrentEditingRow) continue; // 正在编辑的行不重建（避免输入丢失焦点）
                        RenderRow(kv.Key, -1);
                    }
                    _dirtyRebuildRows.Clear();
                }
            }

            UpdateHeaderCheckBoxState();
        }

        /// <summary>
        /// 按数据真相（选中列 BindingPath 属性）同步脏行的 SelectedItems 镜像，并定向刷新行勾选控件。
        /// 单次遍历子控件，避免 RefreshSelectionColumnCheckboxes 的 O(行×全部子控件) 全表扫描。
        /// </summary>
        private void SyncSelectionRowsState(Dictionary<int, object?> dirtyRows)
        {
            if (dirtyRows.Count == 0) return;
            var selectionCol = Columns?.OfType<SelectionColumn>().FirstOrDefault();
            if (selectionCol == null) return;
            string bindingPath = selectionCol.BindingPath ?? "IsSelected";
            int selColIndex = Columns!.IndexOf(selectionCol);
            if (selColIndex < 0) return;

            // 收集脏行期望状态（数据真相）
            var desired = new Dictionary<int, bool>();
            foreach (var kv in dirtyRows)
            {
                if (kv.Value == null) continue;
                var prop = kv.Value.GetType().GetProperty(bindingPath);
                if (prop != null && prop.PropertyType == typeof(bool))
                {
                    desired[kv.Key] = (bool)prop.GetValue(kv.Value)!;
                }
            }
            if (desired.Count == 0) return;

            // SelectedItems 镜像同步（幂等：仅增删差异项）
            SelectedItems ??= new ObservableCollection<object>();
            foreach (var kv in dirtyRows)
            {
                if (kv.Value == null) continue;
                bool isSelected = desired.TryGetValue(kv.Key, out var d) && d;
                if (isSelected)
                {
                    if (!SelectedItems.Contains(kv.Value)) SelectedItems.Add(kv.Value);
                }
                else
                {
                    SelectedItems.Remove(kv.Value);
                }
            }

            // 定向刷新勾选控件（单次遍历，抑制 IsCheckedChanged 的级联处理）
            if (_mainGrid == null) return;
            _suppressRowCheckboxEvents = true;
            try
            {
                foreach (var child in _mainGrid.Children)
                {
                    if (child is not Border { Child: CheckBox cb }) continue;
                    if (Grid.GetColumn(child) != selColIndex) continue;
                    if (!desired.TryGetValue(Grid.GetRow(child), out var isSelected)) continue;
                    if (cb.IsChecked != isSelected)
                    {
                        cb.IsChecked = isSelected;
                    }
                }
            }
            finally
            {
                _suppressRowCheckboxEvents = false;
            }
        }

        /// <summary>
        /// 读取数据项在选中列上的勾选状态（数据真相，外部置位先于渲染生效也正确）
        /// </summary>
        private bool GetItemIsSelected(object? item)
        {
            if (item == null || Columns == null) return false;
            var selectionCol = Columns.OfType<SelectionColumn>().FirstOrDefault();
            if (selectionCol == null) return false;
            var prop = item.GetType().GetProperty(selectionCol.BindingPath ?? "IsSelected");
            return prop != null && prop.PropertyType == typeof(bool) && (bool)prop.GetValue(item)!;
        }

        /// <summary>
        /// 全部数据项是否都处于勾选态（用于表头全选 CheckBox 状态）
        /// </summary>
        private bool AreAllItemsSelected()
        {
            if (ItemsSource == null) return false;
            bool any = false;
            foreach (var item in ItemsSource)
            {
                any = true;
                if (!GetItemIsSelected(item)) return false;
            }
            return any;
        }

        /// <summary>
        /// 将 SelectedItems 镜像与数据真相（BindingPath 属性）对齐，保留集合实例以便外部绑定不失效。
        /// </summary>
        private void RebuildSelectedItemsFromData()
        {
            var selectionCol = Columns?.OfType<SelectionColumn>().FirstOrDefault();
            if (selectionCol == null || ItemsSource == null) return;

            var selectedItems = new List<object>();
            foreach (var item in ItemsSource)
            {
                if (GetItemIsSelected(item)) selectedItems.Add(item);
            }

            SelectedItems ??= new ObservableCollection<object>();
            for (int i = SelectedItems.Count - 1; i >= 0; i--)
            {
                if (!selectedItems.Contains(SelectedItems[i]))
                {
                    SelectedItems.RemoveAt(i);
                }
            }
            foreach (var item in selectedItems)
            {
                if (!SelectedItems.Contains(item))
                {
                    SelectedItems.Add(item);
                }
            }
        }

        /// <summary>
        /// 同步表头全选 CheckBox 显示状态（数据全勾选时才为 true；程序化更新抑制递归触发全选）
        /// </summary>
        private void UpdateHeaderCheckBoxState()
        {
            if (_headerSelectionCheckBox == null || ItemsSource == null) return;
            bool allSelected = AreAllItemsSelected();
            if (_headerSelectionCheckBox.IsChecked == allSelected) return;
            _suppressRowCheckboxEvents = true;
            try
            {
                _headerSelectionCheckBox.IsChecked = allSelected;
            }
            finally
            {
                _suppressRowCheckboxEvents = false;
            }
        }

        /// <summary>
        /// 定向设置单行勾选控件的显示状态（不触发 IsCheckedChanged 级联处理）
        /// </summary>
        private void SetRowCheckBoxState(int rowIndex, bool isChecked)
        {
            if (_mainGrid == null || Columns == null) return;
            var selectionCol = Columns.OfType<SelectionColumn>().FirstOrDefault();
            if (selectionCol == null) return;
            int selColIndex = Columns.IndexOf(selectionCol);
            if (selColIndex < 0) return;

            _suppressRowCheckboxEvents = true;
            try
            {
                foreach (var child in _mainGrid.Children)
                {
                    if (child is not Border { Child: CheckBox cb }) continue;
                    if (Grid.GetColumn(child) != selColIndex || Grid.GetRow(child) != rowIndex) continue;
                    if (cb.IsChecked != isChecked)
                    {
                        cb.IsChecked = isChecked;
                    }
                    return;
                }
            }
            finally
            {
                _suppressRowCheckboxEvents = false;
            }
        }

        /// <summary>
        /// 批量设置全部数据项的勾选状态（全选/取消全选）。
        /// 单次遍历完成 SelectedItems 镜像 + 数据写回 + 行勾选刷新 + 表头同步，
        /// 全程抑制逐项 PropertyChanged 反应，只触发一次 AllItemCheckStatusChanged。
        /// 表头全选 CheckBox 与外部（工具栏按钮/ViewModel）统一走此入口，避免 n 次重建风暴。
        /// </summary>
        public void SetAllChecked(bool isChecked)
        {
            var selectionCol = Columns?.OfType<SelectionColumn>().FirstOrDefault();
            if (!IsMultiple || selectionCol == null || ItemsSource == null) return;
            var items = ItemsSource.Cast<object>().ToList();
            if (items.Count == 0) return;

            _suppressItemChangeReaction = true;
            _suppressRowCheckboxEvents = true;
            try
            {
                // 1) SelectedItems 镜像整批对齐
                SelectedItems ??= new ObservableCollection<object>();
                if (isChecked)
                {
                    foreach (var item in items)
                    {
                        if (!SelectedItems.Contains(item)) SelectedItems.Add(item);
                    }
                }
                else
                {
                    SelectedItems.Clear();
                }

                // 2) 数据真相写回（仅写差异项，抑制期间不触发逐行反应）
                foreach (var item in items)
                {
                    if (GetItemIsSelected(item) != isChecked)
                    {
                        SyncIsSelectedProperty(item, isChecked);
                    }
                }

                // 3) 行勾选控件 + 表头全选控件状态同步（抑制 IsCheckedChanged 级联）
                if (_mainGrid != null)
                {
                    foreach (var child in _mainGrid.Children)
                    {
                        if (child is not Border { Child: CheckBox cb }) continue;
                        if (Grid.GetColumn(child) != Columns!.IndexOf(selectionCol)) continue;
                        if (cb.IsChecked != isChecked)
                        {
                            cb.IsChecked = isChecked;
                        }
                    }
                }
                if (_headerSelectionCheckBox != null && _headerSelectionCheckBox.IsChecked != isChecked)
                {
                    _headerSelectionCheckBox.IsChecked = isChecked;
                }
            }
            finally
            {
                _suppressItemChangeReaction = false;
                _suppressRowCheckboxEvents = false;
            }

            AllItemCheckStatusChangedCommand?.Execute(isChecked);
            OnAllItemCheckStatusChanged(isChecked);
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
                    var headerText = string.IsNullOrEmpty(col.Header) ? $"列{i + 1}" : col.Header;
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

                    // 可编辑列需要更大的最小宽度（考虑编辑控件）
                    double minColumnWidth = Editable ? 80 : 60;
                    
                    // 设置计算出的宽度
                    col.ActualWidth = Math.Max(maxWidth, minColumnWidth);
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
            // 可编辑列需要考虑编辑控件的最小宽度
            double minWidth = Editable ? 80 : 60;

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

        /// <summary>
        /// 重新渲染表头。列 Header 等在运行时被外部修改后调用（如 DataContext 就绪后按数据模型补表头）。
        /// </summary>
        public void RefreshHeader()
        {
            if (_headerGrid != null)
            {
                RenderHeader(_headerGrid);
            }
        }

        private void RenderHeader(Grid headerGrid)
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
                // 优先使用 ActualWidth，其次列自身宽度（SelectionColumn 未显式设宽时回退 SelectionColumnWidth）
                var colDef = new ColumnDefinition
                {
                    SharedSizeGroup = $"Col{i}",
                    Width = GetColumnRenderWidth(col)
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
                        IsChecked = AreAllItemsSelected(),
                        Width = 20,
                        Height = 20
                    };
                    _headerSelectionCheckBox = checkBox;
                    checkBox.IsCheckedChanged += (s, e) =>
                    {
                        // 程序化同步（SetAllChecked/UpdateHeaderCheckBoxState）时不递归触发全选
                        if (_suppressRowCheckboxEvents) return;
                        SetAllChecked(checkBox.IsChecked == true);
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
                        Text = string.IsNullOrEmpty(col.Header) ? $"列{i + 1}" : col.Header,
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
                            VerticalAlignment = VerticalAlignment.Center,  // 改回Center，确保整体居中
                            HorizontalAlignment = HorizontalAlignment.Center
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

                        var reorderData = new Tuple<int, bool>(sourceColIndex, false);
                        contentPanel.Tag = reorderData;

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
                                // 拖拽距离超过 5px 才触发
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
                                // 计算鼠标所在列
                                int targetIndex = -1;
                                double offsetX = 0;
                                for (int ci = 0; ci < headerGrid.ColumnDefinitions.Count; ci++)
                                {
                                    var colDef = headerGrid.ColumnDefinitions[ci];
                                    var colRight = offsetX + colDef.ActualWidth;
                                    if (x < colRight)
                                    {
                                        targetIndex = ci;
                                        // 判断插入位置：左半侧 → 插入左侧，右半侧 → 插入右侧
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
                                // 调整目标索引，因为 Grid.Column 可能比 Columns 多一个（最后一列右侧）
                                int targetIndex = Math.Min(targetGridCol, Columns.Count - 1);

                                if (targetIndex != _reorderSourceColIndex)
                                {
                                    // 列重排自行驱动表头/表体重建，抑制 CollectionChanged 触发的重复重渲染
                                    _suppressColumnCollectionRender = true;
                                    try
                                    {
                                        var col = Columns[_reorderSourceColIndex.Value];
                                        Columns.RemoveAt(_reorderSourceColIndex.Value);
                                        if (targetIndex > _reorderSourceColIndex.Value)
                                            targetIndex--;
                                        Columns.Insert(targetIndex, col);
                                    }
                                    finally
                                    {
                                        _suppressColumnCollectionRender = false;
                                    }

                                    // 重建表头和表体
                                    if (_headerGrid != null)
                                        RenderHeader(_headerGrid);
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

                    // 扩展点叠加到同一格，绝对定位效果，根据ExtendPosition定位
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


        private Control GetEditControl(object? item, BaseColumn col)
        {
            Control? control = null;
            if (IsMultiple && col is SelectionColumn)
            {
                return GetSelectionCell(item);
            }
            
            // 获取有效的样式值，确保有备用值
            var effectiveBodyBackground = BodyBackground ?? GetEffectiveBodyBackground() ?? Brushes.Transparent;
            var effectiveBodyForeground = BodyForeground ?? GetEffectiveBodyForeground() ?? Brushes.Black;
            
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

                    // 单元格填充契约：Av 固定高度表单控件（AvTextBox/AvNumberInput）的尺寸系统会锁定
                    // Height，宿主显式解除让外壳随 BodyRowHeight 撑满单元格（与默认 AvTextBox 编辑分支一致）
                    if (control is AvTextBox atb)
                    {
                        atb.Height = double.NaN;
                    }
                    else if (control is AvNumberInput ni)
                    {
                        ni.Height = double.NaN;
                    }

                    // 尝试应用圆角
                    if (control is Border border)
                    {
                        border.CornerRadius = new CornerRadius(4);
                    }
                    else if (control is AvTextBox)
                    {
                        // AvTextBox 使用默认圆角
                    }
                    else if (control is Avalonia.Controls.TextBox tb)
                    {
                        tb.CornerRadius = new CornerRadius(4);
                    }
                }
            }
            else
            {
                // 默认实现：AvTextBox（跟随主题）
                var tb = new AvTextBox
                {
                    Text = item?.GetType().GetProperty((col as Column)?.Binding ?? "")?.GetValue(item)?.ToString() ?? string.Empty,
                    VerticalAlignment = VerticalAlignment.Stretch,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    Margin = new Thickness(1),
                    FontFamily = BodyFontFamily,
                    FontSize = BodyFontSize,
                    FontStyle = BodyFontStyle,
                    FontWeight = BodyFontWeight,
                    MinWidth = 60,  // 编辑控件最小宽度
                    // 单元格填充契约：解除表单样式的固定高度（Av.TextBox 主题默认 Height=尺寸 token），
                    // 让输入框外壳随 BodyRowHeight 撑满单元格（与 Select 等弹性组件的填充行为一致）
                    Height = double.NaN
                };

                // 双向绑定
                if (col is Column c && !string.IsNullOrEmpty(c.Binding))
                {
                    var binding = new Avalonia.Data.Binding(c.Binding)
                    {
                        Source = item,
                        Mode = Avalonia.Data.BindingMode.TwoWay
                    };
                    tb.Bind(Avalonia.Controls.TextBox.TextProperty, binding);
                }
                control = tb;

            }

            return control!;
        }

        private Control GetSelectionCell(object? item)
        {
            var checkBox = new CheckBox
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                IsChecked = GetItemIsSelected(item),
                Width = 20,
                Height = 20
            };
            checkBox.IsCheckedChanged += (s, e) =>
            {
                // 程序化刷新（全选/取消全选/脏行镜像同步）时抑制级联处理
                if (_suppressRowCheckboxEvents) return;
                bool isChecked = checkBox.IsChecked == true;
                // SelectedItems 镜像同步
                if (isChecked)
                {
                    SelectedItems ??= new ObservableCollection<object>();
                    if (!SelectedItems.Contains(item!))
                        SelectedItems.Add(item!);
                }
                else
                {
                    SelectedItems?.Remove(item!);
                }
                // 自动同步 IsSelected 属性（值未变化时数据项不会重复发 PropertyChanged）
                SyncIsSelectedProperty(item!, isChecked);
                UpdateHeaderCheckBoxState();
                ItemCheckStatusChangedCommand?.Execute(item);
                OnItemCheckStatusChanged(item!, isChecked);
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
            var effectiveBodyBackground = BodyBackground ?? GetEffectiveBodyBackground() ?? Brushes.White;
            var effectiveBodyForeground = BodyForeground ?? GetEffectiveBodyForeground() ?? Brushes.Black;

            switch (control)
            {
                case AvTextBox:
                    // AvTextBox 样式由主题系统控制，不需要手动设置
                    break;

                case Avalonia.Controls.TextBox textBox:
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
            var effectiveBodyBackground = BodyBackground ?? GetEffectiveBodyBackground() ?? Brushes.White;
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

                case ContentControl contentControl when contentControl.Content is Control contentChild:
                    ApplyFontPropertiesToControl(contentChild);
                    break;

                case Border border when border.Child is Control borderChild:
                    ApplyFontPropertiesToControl(borderChild);
                    break;

                case Decorator decorator when decorator.Child is Control decoratorChild:
                    ApplyFontPropertiesToControl(decoratorChild);
                    break;

                case ItemsControl itemsControl:
                    // 对于ItemsControl，通常不直接处理其子项，因为它们由数据绑定管理
                    break;
            }
        }
        
        private Control GetReadOnlyControl(object? item, BaseColumn col)
        {
            if (IsMultiple && col is SelectionColumn)
            {
                return GetSelectionCell(item);
            }
            
            // 获取有效的样式值，确保有备用值
            var effectiveBodyForeground = BodyForeground ?? GetEffectiveBodyForeground() ?? Brushes.Black;

            Control? control = null;
            if (col.ReadOnlyTemplate != null)
            {
                // 使用自定义模板
                control = col.ReadOnlyTemplate.Build(item);
                if (control != null)
                {
                    control.DataContext = item;

                    // 模板里的纯文本 TextBlock 同样要能选中复制（见 UpgradeReadOnlyTextSelection）。
                    // 只在"点下去也不会变成编辑框"的只读格子里升级：可编辑列点击即进编辑态（该行会被重建），
                    // 升级了也没有意义，反而会先抢掉一次按下。模板列 IsReadOnly 时永久只读，照升。
                    if (IsTextSelectable && (Editable == false || col.IsReadOnly))
                    {
                        control = UpgradeReadOnlyTextSelection(control);
                    }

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
                // 默认实现：只读文本。IsTextSelectable（默认 true）时用 SelectableTextBlock —
                // 不可编辑表格里文字可拖选 + Ctrl+C 复制（用户诉求：只读场景复制不方便）。
                var text = item?.GetType().GetProperty((col as Column)?.Binding ?? "")?.GetValue(item)?.ToString() ?? string.Empty;
                TextBlock readOnlyText = IsTextSelectable
                    ? new SelectableTextBlock()
                    : new TextBlock();
                readOnlyText.Text = text;
                readOnlyText.VerticalAlignment = col.VerticalAlignment;
                readOnlyText.HorizontalAlignment = col.HorizontalAlignment;
                // 底色刻意铺透明：单元格底色由外层 cell Border 承载，文本块再铺一层不透明底会盖住
                // 选中行高亮（表现为"选中行文字带一块白底、与行背景冲突"）。模板分支同此口径。
                readOnlyText.Background = Brushes.Transparent;
                readOnlyText.FontFamily = BodyFontFamily;
                readOnlyText.FontSize = BodyFontSize;
                readOnlyText.FontStyle = BodyFontStyle;
                readOnlyText.FontWeight = BodyFontWeight;
                readOnlyText.Foreground = effectiveBodyForeground;
                readOnlyText.IsHitTestVisible = true;
                readOnlyText.TextWrapping = TextWrapping.Wrap;
                control = readOnlyText;
            }

            return control!;
        }

        // ===== 只读文本选择：模板内容升级 =====

        /// <summary>
        /// 模板单元格里"没有选择能力的纯文本"（模板写的是普通 <see cref="TextBlock"/>）升级为
        /// <see cref="SelectableTextBlock"/>：非可编辑表格里**所有列**的文本都能拖选 + Ctrl+C，
        /// 而不是只有无模板的默认只读单元格能复制。
        /// 升级范围刻意保守：只处理纯文本 TextBlock（带 Inline 的富文本跳过，避免丢格式）；
        /// 其它控件（Button/AvTag/自定义控件）与其内部模板一律不碰。
        /// </summary>
        private static Control UpgradeReadOnlyTextSelection(Control root)
        {
            if (TryUpgradeTextBlock(root) is { } rootReplacement) return rootReplacement;
            UpgradeTextBlockChildren(root);
            return root;
        }

        private static void UpgradeTextBlockChildren(Control control)
        {
            switch (control)
            {
                case Panel panel:
                    for (int i = 0; i < panel.Children.Count; i++)
                    {
                        if (panel.Children[i] is not Control child) continue;
                        if (TryUpgradeTextBlock(child) is { } replacement)
                            panel.Children[i] = replacement;
                        else
                            UpgradeTextBlockChildren(child);
                    }
                    break;

                case Decorator decorator:
                    if (decorator.Child == null) break;
                    if (TryUpgradeTextBlock(decorator.Child) is { } decoratorReplacement)
                        decorator.Child = decoratorReplacement;
                    else
                        UpgradeTextBlockChildren(decorator.Child);
                    break;

                case ContentControl contentControl when contentControl.Content is Control content:
                    if (TryUpgradeTextBlock(content) is { } contentReplacement)
                        contentControl.Content = contentReplacement;
                    else
                        UpgradeTextBlockChildren(content);
                    break;
            }
        }

        /// <summary>
        /// 纯文本 <see cref="TextBlock"/> → <see cref="SelectableTextBlock"/>（需要升级时返回新控件，否则返回 null）。
        /// Text 用属性 observable 转发，模板里的 <c>{Binding}</c> 升级后仍跟随数据项更新（不是一次性快照）；
        /// 模板本地设置过的外观属性与样式类一并带过去，视觉与原样一致。
        /// </summary>
        private static Control? TryUpgradeTextBlock(Control control)
        {
            if (control is not TextBlock text || control is SelectableTextBlock) return null;
            var inlines = text.Inlines;
            if (inlines is not null && inlines.Count > 0) return null; // 富文本（Run/Inline）保持原样

            // 旧 TextBlock 只留作"文本来源"：新控件订阅它的 Text，模板里的 {Binding} 升级后仍跟随数据项更新。
            // 它随后会脱离可视树，继承来的 DataContext 会被清掉 → 绑定重算成 null 并推给新控件，
            // 所以先把当前有效 DataContext 钉成本地值，让绑定脱离树后仍按原数据对象解析。
            var dataContext = text.DataContext;
            text.DataContext = dataContext;

            var selectable = new SelectableTextBlock();
            selectable.Bind(TextBlock.TextProperty, text.GetObservable(TextBlock.TextProperty));
            foreach (var property in TextSelectableCarryOverProperties)
            {
                if (text.IsSet(property)) selectable.SetValue(property, text.GetValue(property));
            }
            foreach (var className in text.Classes) selectable.Classes.Add(className);
            selectable.DataContext = text.DataContext;
            return selectable;
        }

        /// <summary>模板 TextBlock 升级时要带过去的外观属性名（Text 单独用 observable 转发，不在此列）。</summary>
        private static readonly HashSet<string> _textSelectableCarryOverNames = new()
        {
            "TextWrapping", "TextAlignment", "TextTrimming", "TextDecorations", "LineHeight", "MaxLines",
            "FontFamily", "FontSize", "FontStyle", "FontWeight", "FontStretch", "Foreground", "Background",
            "Padding", "Margin", "HorizontalAlignment", "VerticalAlignment", "Width", "Height",
            "MinWidth", "MinHeight", "MaxWidth", "MaxHeight", "Opacity", "FlowDirection",
        };

        private static List<AvaloniaProperty>? _textSelectableCarryOverProperties;

        private static List<AvaloniaProperty> TextSelectableCarryOverProperties =>
            _textSelectableCarryOverProperties ??=
                AvaloniaPropertyRegistry.Instance.GetRegistered(typeof(TextBlock))
                    .Where(p => _textSelectableCarryOverNames.Contains(p.Name))
                    .ToList();

        private void RenderRow(int rowIndex, int currentClickedColIndex)
        {
            if (_mainGrid == null || Columns == null || ItemsSource == null) return;

            // G0.1 行虚拟化：可视窗口之外的行无需实例化（数据镜像/脏行机制已维护正确性）；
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

            // 保存当前滚动位置，避免渲染时滚动条抖动
            var savedOffset = _scrollViewer?.Offset ?? Vector.Zero;

            // 获取数据项
            object? item = null;
            int idx = 0;
            foreach (var it in ItemsSource)
            {
                if (idx == rowIndex)
                {
                    item = it;
                    break;
                }
                idx++;
            }
            if (item == null) return;

            // 如果行定义不足，补齐（行高由行定义承载，BodyRowHeight 变化时可轻量更新）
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
                    Background = isEditing ? selectedRowBackground : bodyBackground,
                    ClipToBounds = true  // 防止编辑控件超出单元格
                };

                if (rowIndex == CurrentEditingRow && SelectedRowBackground != null)
                    border.Background = SelectedRowBackground;

                Control cellContent;
                if (Editable == false || !isEditing)
                {
                    cellContent = GetReadOnlyControl(item, col);
                }
                else
                {
                    // 表格只读或者列只读
                    if (Editable == false || col.IsReadOnly)
                    {
                        cellContent = GetReadOnlyControl(item, col);
                    }
                    else
                    {
                        cellContent = GetEditControl(item, col);
                        // 仅当前点击的行和列，设置焦点
                        if (rowIndex == CurrentClickedRowIndex && colIndex == currentClickedColIndex)
                        {
                            // 延迟设置焦点，确保控件已加载到可视树
                            cellContent.AttachedToVisualTree += (s, e) =>
                            {
                                cellContent.Focus();
                                // 如果是 TextBox（包括 AvTextBox），设置光标位置到末尾
                                if (cellContent is Avalonia.Controls.TextBox tb)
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

            // 恢复滚动位置
            if (_scrollViewer != null && savedOffset != _scrollViewer.Offset)
            {
                _scrollViewer.Offset = savedOffset;
            }
        }
        // ===== G0.1 行虚拟化：渲染入口分流 =====

        private void RenderRows()
        {
            if (_mainGrid == null || Columns == null || ItemsSource == null) return;
            EnsureVirtualizationState();
            if (_virtualizationActive)
            {
                RenderVirtualizedRows();
                return;
            }
            RenderFullRows();
        }

        /// <summary>
        /// 判定并应用虚拟化启用状态：数据行数 ≥ 阈值 且 BodyRowHeight 为像素时启用。
        /// 小表/非像素行高走既有全量路径（RenderFullRows），回归风险隔离。
        /// </summary>
        private void EnsureVirtualizationState()
        {
            int total = ItemsSource?.Cast<object>().Count() ?? 0;
            var h = (GridLength)GetValue(BodyRowHeightProperty);
            bool eligible = total >= VirtualizationThreshold && h.IsAbsolute && h.Value > 0;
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
        /// </summary>
        private void RenderVirtualizedRows()
        {
            // 行数据缓存：窗口增量刷新时避免反复枚举 ItemsSource
            _virtualItems = ItemsSource!.Cast<object>().ToList();
            int total = _virtualItems.Count;
            _mainGrid!.Children.Clear();
            _mainGrid.RowDefinitions.Clear();
            _mainGrid.ColumnDefinitions.Clear();

            // 列定义与全量渲染一致（同 GetColumnRenderWidth，保证与表头列宽对齐）
            var bodyColumnDefinitions = new ColumnDefinitions();
            for (int i = 0; i < Columns!.Count; i++)
            {
                var col = Columns[i];
                bodyColumnDefinitions.Add(new ColumnDefinition
                {
                    SharedSizeGroup = $"Col{i}",
                    Width = GetColumnRenderWidth(col)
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
            if (!_virtualizationActive || _mainGrid == null || _virtualItems == null) return;
            int total = _virtualItems.Count;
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

            // 2) 实例化进入窗口的行（行号 = 数据索引，Grid.SetRow 直挂真实行号）
            for (int r = first; r <= last; r++)
            {
                if (VirtualRowHasChildren(r)) continue;
                var item = _virtualItems[r];
                if (item == null) continue;
                bool isEditing = r == CurrentEditingRow && Editable != false;
                for (int colIndex = 0; colIndex < Columns!.Count; colIndex++)
                {
                    var col = Columns[colIndex];
                    var border = AcquireBorder(r, isEditing);
                    Control content = (!isEditing || col.IsReadOnly)
                        ? GetReadOnlyControl(item, col)
                        : GetEditControl(item, col);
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
        /// 重建可视窗口内单行（编辑态切换 / 脏行整行重建的虚拟化路径）。
        /// </summary>
        private void RebuildVirtualRow(int rowIndex, int currentClickedColIndex)
        {
            if (_mainGrid == null || Columns == null || _virtualItems == null) return;
            if (rowIndex < 0 || rowIndex >= _virtualItems.Count) return;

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

            var item = _virtualItems[rowIndex];
            if (item == null) return;
            bool isEditing = rowIndex == CurrentEditingRow && Editable != false;
            for (int colIndex = 0; colIndex < Columns.Count; colIndex++)
            {
                var col = Columns[colIndex];
                var border = AcquireBorder(rowIndex, isEditing);
                Control content = (!isEditing || col.IsReadOnly)
                    ? GetReadOnlyControl(item, col)
                    : GetEditControl(item, col);
                // 编辑格焦点（对齐全量路径语义：仅当前点击的行列设置焦点）
                if (rowIndex == CurrentClickedRowIndex && colIndex == currentClickedColIndex && isEditing)
                {
                    var editContent = content;
                    editContent.AttachedToVisualTree += (_, _) =>
                    {
                        editContent.Focus();
                        if (editContent is Avalonia.Controls.TextBox tb)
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
            border.ClipToBounds = true;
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
            if (_mainGrid == null || Columns == null || ItemsSource == null) return;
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
                    Width = GetColumnRenderWidth(col)
                };
                bodyColumnDefinitions.Add(colDef);
            }

            // 计算总行数
            int totalRows = ItemsSource.Cast<object>().Count();

            int rowIndex = 0;
            foreach (var item in ItemsSource)
            {
                bodyRowDefinitions.Add(new RowDefinition { Height = CreateBodyRowHeight() });
                for (int colIndex = 0; colIndex < Columns.Count; colIndex++)
                {
                    var col = Columns[colIndex];
                    bool isEditing = rowIndex == CurrentEditingRow;
                    var border = new Border
                    {
                        BorderBrush = cellBorderBrush,
                        BorderThickness = new Thickness(0, 0, 1, 1),
                        Background = isEditing ? selectedRowBackground : bodyBackground,
                        ClipToBounds = true  // 防止编辑控件超出单元格
                    };
                    // 选中行背景色
                    if (rowIndex == CurrentEditingRow && SelectedRowBackground != null)
                        border.Background = SelectedRowBackground;
                    // 内容控件
                    Control cellContent;
                    if (!isEditing || Editable == false)
                    {
                        cellContent = GetReadOnlyControl(item, col);
                    }
                    else
                    {
                        if (Editable == false || col.IsReadOnly)
                        {
                            cellContent = GetReadOnlyControl(item, col);
                        }
                        else
                        {
                            cellContent = GetEditControl(item, col);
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
        /// 自动同步数据项的 IsSelected 属性（支持 SelectionColumn.BindingPath 配置）
        /// </summary>
        /// <param name="item">数据项</param>
        /// <param name="isSelected">选中状态</param>
        private void SyncIsSelectedProperty(object item, bool isSelected)
        {
            if (item == null || Columns == null) return;
            
            // 获取 SelectionColumn 的绑定路径
            var selectionCol = Columns.OfType<SelectionColumn>().FirstOrDefault();
            var bindingPath = selectionCol?.BindingPath ?? "IsSelected";
            
            // 通过反射设置属性值
            var prop = item.GetType().GetProperty(bindingPath);
            if (prop != null && prop.CanWrite && prop.PropertyType == typeof(bool))
            {
                prop.SetValue(item, isSelected);
            }
        }

    }
}
