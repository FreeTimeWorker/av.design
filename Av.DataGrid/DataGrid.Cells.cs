using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Av.Columns;
using Av.NumberInput.Controls;
using Av.TextBox.Controls;
using System.Collections.ObjectModel;
using System.Reflection;
using ShapesPath = Avalonia.Controls.Shapes.Path;

namespace Av.DataGrid
{
    public partial class DataGrid
    {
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

    }
}
