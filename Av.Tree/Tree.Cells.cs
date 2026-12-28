using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Av.Columns;
using System.Reflection;

namespace Av.Tree
{
    public partial class Tree
    {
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

                ApplyExpandButtonAutomation(iconButton, treeNode);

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
                    ApplyExpandButtonAutomation(iconButton, treeNode);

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

                    ApplyExpandButtonAutomation(iconButton, treeNode);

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
                        ApplyExpandButtonAutomation(iconButton, treeNode);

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

    }
}
