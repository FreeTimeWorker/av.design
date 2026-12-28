using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Av.Columns;
using ShapesPath = Avalonia.Controls.Shapes.Path;

namespace Av.DataGrid
{
    public partial class DataGrid
    {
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
                ApplyCellAutomation(border, item, col, rowIndex, colIndex);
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
                    ApplyCellAutomation(border, item, col, r, colIndex);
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
                ApplyCellAutomation(border, item, col, rowIndex, colIndex);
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
                    ApplyCellAutomation(border, item, col, rowIndex, colIndex);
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
    }
}
