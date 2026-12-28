using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Columns;
using System.Collections.ObjectModel;
using ShapesPath = Avalonia.Controls.Shapes.Path;

namespace Av.DataGrid
{
    /// <summary>
    /// 数据表格控件：支持扁平数据源、列配置、多选、行内编辑、排序、列拖拽重排与行虚拟化。
    /// </summary>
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

        /// <summary>
        /// 初始化 <see cref="DataGrid"/> 实例，确保列集合已创建并订阅其变更。
        /// </summary>
        public DataGrid()
        {
            Columns ??= new ObservableCollection<BaseColumn>();
            Columns.CollectionChanged += OnColumnsCollectionChanged;
            SyncAutomationName();
        }

        /// <summary>
        /// 挂载到可视树时订阅应用级资源变化，用于主题切换后重绘表头与表体。
        /// </summary>
        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            // 监听应用级资源变化（主题切换时会触发）
            if (Application.Current != null)
            {
                Application.Current.ResourcesChanged += OnApplicationResourcesChanged;
            }
        }

        /// <summary>
        /// 从可视树卸载时取消订阅应用级资源变化事件。
        /// </summary>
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

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            SyncAutomationName();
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
    }
}
