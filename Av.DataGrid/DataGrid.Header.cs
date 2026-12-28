using Avalonia.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Av.Columns;
using System.Collections.ObjectModel;

namespace Av.DataGrid
{
    public partial class DataGrid
    {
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
                ApplyHeaderCellAutomation(cellGrid, string.IsNullOrEmpty(col.Header) ? $"列{i + 1}" : col.Header!, i);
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
                    Avalonia.Automation.AutomationProperties.SetName(checkBox, "全选所有行");
                    Avalonia.Automation.AutomationProperties.SetHelpText(checkBox, "全选或取消全选");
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
                        ApplySortButtonAutomation(upButton, string.IsNullOrEmpty(col.Header) ? $"列{i + 1}" : col.Header!, SortDirection.Ascending);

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
                        ApplySortButtonAutomation(downButton, string.IsNullOrEmpty(col.Header) ? $"列{i + 1}" : col.Header!, SortDirection.Descending);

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


    }
}
