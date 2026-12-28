using Avalonia.Media;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Av.Columns;
using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace Av.DataGrid
{
    public partial class DataGrid
    {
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

        /// <summary>
        /// 应用控件模板：配置多选列、定位表头/表体网格与滚动容器，渲染表头与行并绑定指针处理。
        /// </summary>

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
    }
}
