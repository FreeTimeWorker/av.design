using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Av.Columns;

namespace Av.Tree
{
    public partial class Tree
    {
        /// <summary>
        /// 数据源发生变化时的处理方法
        /// </summary>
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

    }
}
