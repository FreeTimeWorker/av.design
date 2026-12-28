using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Av.Columns;

namespace Av.Tree
{
    public partial class Tree
    {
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
                ApplyNodeCellAutomation(border, item, col, rowIndex, colIndex, treeNode);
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
                    ApplyNodeCellAutomation(border, item, col, r, colIndex, treeNode);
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
                ApplyNodeCellAutomation(border, item, col, rowIndex, colIndex, treeNode);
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
                    ApplyNodeCellAutomation(border, item, col, rowIndex, colIndex, treeNode);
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
