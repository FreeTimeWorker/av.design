using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Interactivity;
using System.Windows.Input;

namespace Av.Select;

/// <summary>
/// Select 控件属性定义
/// </summary>
public partial class Select
{
    #region Styled Properties

    // 在 ItemHoverBackgroundProperty 之后添加选中状态背景属性
    /// <summary>下拉项选中态背景画刷对应的样式属性。</summary>
    public static readonly StyledProperty<IBrush?> ItemSelectedBackgroundProperty =
        AvaloniaProperty.Register<Select, IBrush?>(nameof(ItemSelectedBackground),
            new SolidColorBrush(Color.FromArgb(50, 0, 120, 215)));

    // 新增：是否启用清除按钮
    /// <summary>是否启用一键清除按钮对应的样式属性。</summary>
    public static readonly StyledProperty<bool> IsClearEnabledProperty =
        AvaloniaProperty.Register<Select, bool>(nameof(IsClearEnabled), true);

    // 新增：清除按钮图标颜色（可被主题覆盖），默认使用 Foreground 回退
    /// <summary>清除按钮图标画刷对应的样式属性。</summary>
    public static readonly StyledProperty<IBrush?> ClearIconBrushProperty =
        AvaloniaProperty.Register<Select, IBrush?>(nameof(ClearIconBrush), Brushes.Gray);
   
    // 基本属性
    /// <summary>下拉数据源对应的样式属性。</summary>
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<Select, IEnumerable?>(
            nameof(ItemsSource), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>显示文本取源对象属性名对应的样式属性。</summary>
    public static readonly StyledProperty<string?> DisplayMemberProperty =
        AvaloniaProperty.Register<Select, string?>(nameof(DisplayMember));

    /// <summary>自定义显示文本函数（可选）。非空时优先于 <see cref="DisplayMember"/> 与 <c>ToString()</c>：
    /// 入参为选中项数据对象（单选回显、多选 Tag、本地过滤文本统一走此函数），返回 null 则回退到
    /// <see cref="DisplayMember"/>／<c>ToString()</c>。用于"下拉表格里选中一行，但显示文本不由单个属性决定"
    /// 的场景（如"名称（编码）"、隐藏列参与拼接）。</summary>
    public static readonly StyledProperty<Func<object?, string?>?> DisplayFormatterProperty =
        AvaloniaProperty.Register<Select, Func<object?, string?>?>(nameof(DisplayFormatter));

    /// <summary>获取或设置自定义显示文本函数，语义见 <see cref="DisplayFormatterProperty"/>。</summary>
    public Func<object?, string?>? DisplayFormatter
    {
        get => GetValue(DisplayFormatterProperty);
        set => SetValue(DisplayFormatterProperty, value);
    }

    /// <summary>选中值取源对象属性名对应的样式属性。</summary>
    public static readonly StyledProperty<string?> ValueMemberProperty =
        AvaloniaProperty.Register<Select, string?>(nameof(ValueMember));

    /// <summary>是否多选对应的样式属性。</summary>
    public static readonly StyledProperty<bool> IsMultiSelectProperty =
        AvaloniaProperty.Register<Select, bool>(nameof(IsMultiSelect), false);

    /// <summary>未选中时的占位提示文字对应的样式属性。</summary>
    public static readonly StyledProperty<string?> PlaceholderProperty =
        AvaloniaProperty.Register<Select, string?>(nameof(Placeholder), "请选择...");

    /// <summary>
    /// 自定义项目模板
    /// </summary>
    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
        AvaloniaProperty.Register<Select, IDataTemplate?>(nameof(ItemTemplate));

    // 下拉让位扩展点（G1.2）：外部内容宿主
    /// <summary>外部内容宿主（让位模式）对应的样式属性。</summary>
    public static readonly StyledProperty<object?> DropDownContentProperty =
        AvaloniaProperty.Register<Select, object?>(nameof(DropDownContent));

    /// <summary>外部内容宿主包装模板对应的样式属性。</summary>
    public static readonly StyledProperty<IDataTemplate?> DropDownContentTemplateProperty =
        AvaloniaProperty.Register<Select, IDataTemplate?>(nameof(DropDownContentTemplate));

    // 选择相关属性
    /// <summary>单选时当前选中项对应的样式属性。</summary>
    public static readonly StyledProperty<object?> SelectedItemProperty =
        AvaloniaProperty.Register<Select, object?>(
            nameof(SelectedItem), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>多选时选中项集合对应的样式属性。</summary>
    public static readonly StyledProperty<ObservableCollection<object>?> SelectedItemsProperty =
        AvaloniaProperty.Register<Select, ObservableCollection<object>?>(
            nameof(SelectedItems), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>单选时当前选中值对应的样式属性。</summary>
    public static readonly StyledProperty<object?> SelectedValueProperty =
        AvaloniaProperty.Register<Select, object?>(
            nameof(SelectedValue), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>多选时选中值集合对应的样式属性。</summary>
    public static readonly StyledProperty<ObservableCollection<object>?> SelectedValuesProperty =
        AvaloniaProperty.Register<Select, ObservableCollection<object>?>(
            nameof(SelectedValues), defaultBindingMode: BindingMode.TwoWay);

    // 下拉框属性
    /// <summary>下拉面板是否展开对应的样式属性。</summary>
    public static readonly StyledProperty<bool> IsDropDownOpenProperty =
        AvaloniaProperty.Register<Select, bool>(nameof(IsDropDownOpen), false);

    /// <summary>下拉面板宽度对应的样式属性（NaN 表示跟随控件宽度）。</summary>
    public static readonly StyledProperty<double> DropDownWidthProperty =
        AvaloniaProperty.Register<Select, double>(nameof(DropDownWidth), double.NaN);

    /// <summary>下拉面板最大高度对应的样式属性。</summary>
    public static readonly StyledProperty<double> MaxDropDownHeightProperty =
        AvaloniaProperty.Register<Select, double>(nameof(MaxDropDownHeight), 300.0);

    /// <summary>下拉面板相对控件的水平对齐方式对应的样式属性。</summary>
    public static readonly StyledProperty<HorizontalAlignment> DropDownHorizontalAlignmentProperty =
        AvaloniaProperty.Register<Select, HorizontalAlignment>(
            nameof(DropDownHorizontalAlignment), HorizontalAlignment.Left);

    /// <summary>下拉面板内部内容的水平对齐方式对应的样式属性。</summary>
    public static readonly StyledProperty<HorizontalAlignment> DropDownContentAlignmentProperty =
        AvaloniaProperty.Register<Select, HorizontalAlignment>(
            nameof(DropDownContentAlignment), HorizontalAlignment.Left);

    /// <summary>下拉面板水平偏移（像素）对应的样式属性。</summary>
    public static readonly StyledProperty<double> DropDownHorizontalOffsetProperty =
        AvaloniaProperty.Register<Select, double>(nameof(DropDownHorizontalOffset), 0.0);

    /// <summary>下拉面板垂直偏移（像素）对应的样式属性。</summary>
    public static readonly StyledProperty<double> DropDownVerticalOffsetProperty =
        AvaloniaProperty.Register<Select, double>(nameof(DropDownVerticalOffset), 0.0);

    // 项样式属性
    /// <summary>下拉项高度（像素）对应的样式属性。</summary>
    public static readonly StyledProperty<double> ItemHeightProperty =
        AvaloniaProperty.Register<Select, double>(nameof(ItemHeight), 32.0);

    /// <summary>下拉项字号对应的样式属性。</summary>
    public static readonly StyledProperty<double> ItemFontSizeProperty =
        AvaloniaProperty.Register<Select, double>(nameof(ItemFontSize), 14.0);

    /// <summary>下拉项字体对应的样式属性。</summary>
    public static readonly StyledProperty<FontFamily?> ItemFontFamilyProperty =
        AvaloniaProperty.Register<Select, FontFamily?>(nameof(ItemFontFamily), FontFamily.Default);

    /// <summary>下拉项字重对应的样式属性。</summary>
    public static readonly StyledProperty<FontWeight> ItemFontWeightProperty =
        AvaloniaProperty.Register<Select, FontWeight>(nameof(ItemFontWeight), FontWeight.Normal);

    /// <summary>下拉项内边距对应的样式属性。</summary>
    public static readonly StyledProperty<Thickness> ItemPaddingProperty =
        AvaloniaProperty.Register<Select, Thickness>(nameof(ItemPadding), new Thickness(12, 6));

    /// <summary>下拉项外边距对应的样式属性。</summary>
    public static readonly StyledProperty<Thickness> ItemMarginProperty =
        AvaloniaProperty.Register<Select, Thickness>(nameof(ItemMargin), new Thickness(0, 1));

    /// <summary>下拉项背景画刷对应的样式属性。</summary>
    public static readonly StyledProperty<IBrush?> ItemBackgroundProperty =
        AvaloniaProperty.Register<Select, IBrush?>(nameof(ItemBackground), Brushes.Transparent);

    /// <summary>下拉项悬停背景画刷对应的样式属性。</summary>
    public static readonly StyledProperty<IBrush?> ItemHoverBackgroundProperty =
        AvaloniaProperty.Register<Select, IBrush?>(nameof(ItemHoverBackground), 
            new SolidColorBrush(Color.FromArgb(30, 0, 120, 215)));

    /// <summary>下拉项文字颜色对应的样式属性。</summary>
    public static readonly StyledProperty<IBrush?> ItemForegroundProperty =
        AvaloniaProperty.Register<Select, IBrush?>(nameof(ItemForeground), Brushes.Black);

    /// <summary>下拉项分隔线画刷对应的样式属性。</summary>
    public static readonly StyledProperty<IBrush?> ItemSeparatorBrushProperty =
        AvaloniaProperty.Register<Select, IBrush?>(nameof(ItemSeparatorBrush), 
            new SolidColorBrush(Color.FromArgb(255, 238, 238, 238)));

    /// <summary>下拉项分隔线粗细（像素）对应的样式属性。</summary>
    public static readonly StyledProperty<double> ItemSeparatorThicknessProperty =
        AvaloniaProperty.Register<Select, double>(nameof(ItemSeparatorThickness), 0.0);

    // 筛选相关属性
    /// <summary>筛选关键字对应的样式属性。</summary>
    public static readonly StyledProperty<string?> FilterTextProperty =
        AvaloniaProperty.Register<Select, string?>(
            nameof(FilterText), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>
    /// 是否启用筛选功能，默认启用
    /// </summary>
    public static readonly StyledProperty<bool> IsFilterEnabledProperty =
        AvaloniaProperty.Register<Select, bool>(nameof(IsFilterEnabled), true);

    // 事件和命令属性
    /// <summary>选择变化命令对应的样式属性。</summary>
    public static readonly StyledProperty<ICommand?> SelectionChangedCommandProperty =
        AvaloniaProperty.Register<Select, ICommand?>(nameof(SelectionChangedCommand));

    /// <summary>选择变化命令参数对应的样式属性。</summary>
    public static readonly StyledProperty<object?> SelectionChangedCommandParameterProperty =
        AvaloniaProperty.Register<Select, object?>(nameof(SelectionChangedCommandParameter));

    // 路由事件
    /// <summary>选择变化路由事件（冒泡）。</summary>
    public static readonly RoutedEvent<SelectionChangedEventArgs> SelectionChangedEvent =
        RoutedEvent.Register<Select, SelectionChangedEventArgs>(
            nameof(SelectionChanged), RoutingStrategies.Bubble);

    // Tag 相关属性
    /// <summary>多选标签边框画刷对应的样式属性。</summary>
    public static readonly StyledProperty<IBrush?> TagBorderBrushProperty =
        AvaloniaProperty.Register<Select, IBrush?>(
            nameof(TagBorderBrush),
            new SolidColorBrush(Color.Parse("#FFCCCCCC"))); // 默认浅灰色边框

    /// <summary>多选标签背景画刷对应的样式属性。</summary>
    public static readonly StyledProperty<IBrush?> TagBackgroundBrushProperty =
        AvaloniaProperty.Register<Select, IBrush?>(
            nameof(TagBackgroundBrush),
            new SolidColorBrush(Color.Parse("#FFF5F5F5"))); // 默认淡灰背景

    /// <summary>多选标签文字画刷对应的样式属性。</summary>
    public static readonly StyledProperty<IBrush?> TagForegroundBrushProperty =
        AvaloniaProperty.Register<Select, IBrush?>(
            nameof(TagForegroundBrush),
            new SolidColorBrush(Color.Parse("#FF333333"))); // 默认深色文字

    /// <summary>标签关闭按钮图标画刷对应的样式属性。</summary>
    public static readonly StyledProperty<IBrush?> TagCloseButtonForegroundBrushProperty =
        AvaloniaProperty.Register<Select, IBrush?>(
            nameof(TagCloseButtonForegroundBrush),
            new SolidColorBrush(Color.Parse("#FF888888"))); // 默认中灰色

    /// <summary>标签关闭按钮悬停背景画刷对应的样式属性。</summary>
    public static readonly StyledProperty<IBrush?> TagCloseButtonPointerOverBackgroundBrushProperty =
        AvaloniaProperty.Register<Select, IBrush?>(
            nameof(TagCloseButtonPointerOverBackgroundBrush),
            new SolidColorBrush(Color.Parse("#22000000"))); // 默认轻微黑色透明悬停

    /// <summary>
    /// 键盘导航高亮背景色
    /// </summary>
    public static readonly StyledProperty<IBrush?> KeyboardHighlightBackgroundProperty =
        AvaloniaProperty.Register<Select, IBrush?>(nameof(KeyboardHighlightBackground),
            new SolidColorBrush(Color.FromArgb(80, 0, 120, 215)));
    #endregion

    #region Properties

    /// <summary>是否显示一键清除按钮。默认 <c>true</c>。</summary>
    public bool IsClearEnabled
    {
        get => GetValue(IsClearEnabledProperty);
        set => SetValue(IsClearEnabledProperty, value);
    }

    /// <summary>清除按钮的图标画刷。默认 <c>Gray</c>；可被主题覆盖。</summary>
    public IBrush? ClearIconBrush
    {
        get => GetValue(ClearIconBrushProperty);
        set => SetValue(ClearIconBrushProperty, value);
    }

    /// <summary>下拉数据源。双向绑定。</summary>
    public IEnumerable? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>显示文本取源对象的哪个属性名（如 <c>"Name"</c>）；不设时回退 <c>ToString()</c>。</summary>
    public string? DisplayMember
    {
        get => GetValue(DisplayMemberProperty);
        set => SetValue(DisplayMemberProperty, value);
    }

    /// <summary>选中值取源对象的哪个属性名；不设时选中值即源对象本身。配合 <see cref="SelectedValue"/> / <see cref="SelectedValues"/> 使用。</summary>
    public string? ValueMember
    {
        get => GetValue(ValueMemberProperty);
        set => SetValue(ValueMemberProperty, value);
    }

    /// <summary>是否多选。默认 <c>false</c>。多选时选中项进入 <see cref="SelectedItems"/> / <see cref="SelectedValues"/>，并以标签（Tag）形式呈现。</summary>
    public bool IsMultiSelect
    {
        get => GetValue(IsMultiSelectProperty);
        set => SetValue(IsMultiSelectProperty, value);
    }

    /// <summary>未选中时的占位提示文字。默认 <c>"请选择..."</c>。</summary>
    public string? Placeholder
    {
        get => GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>获取或设置自定义下拉项模板；设置后用于构建每个下拉项内容，其内部状态表达由模板自行负责。</summary>
    public IDataTemplate? ItemTemplate
    {
        get => GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    /// <summary>
    /// 外部内容宿主（让位模式）：null = 既有 ItemsControl 列表路径（逐字节不变）；
    /// 非 null = Popup 列表区让位给该内容（通常为实现 IAvSelectDropDownPanel 的面板控件，如 AvSelectTable）。
    /// </summary>
    public object? DropDownContent
    {
        get => GetValue(DropDownContentProperty);
        set => SetValue(DropDownContentProperty, value);
    }

    /// <summary>可选包装模板：把 DropDownContent 套上面板容器/宽度后再放入 Popup 列表区。</summary>
    public IDataTemplate? DropDownContentTemplate
    {
        get => GetValue(DropDownContentTemplateProperty);
        set => SetValue(DropDownContentTemplateProperty, value);
    }

    /// <summary>单选时的当前选中项。双向绑定。</summary>
    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    /// <summary>多选时的选中项集合。双向绑定；传入可观察集合可在控件内增删选中时同步回视图模型。</summary>
    public ObservableCollection<object>? SelectedItems
    {
        get => GetValue(SelectedItemsProperty);
        set => SetValue(SelectedItemsProperty, value);
    }

    /// <summary>单选时的当前选中值（由 <see cref="ValueMember"/> 从选中项解析得出）。双向绑定。</summary>
    public object? SelectedValue
    {
        get => GetValue(SelectedValueProperty);
        set => SetValue(SelectedValueProperty, value);
    }

    /// <summary>多选时的选中值集合（由 <see cref="ValueMember"/> 逐项解析得出）。双向绑定。</summary>
    public ObservableCollection<object>? SelectedValues
    {
        get => GetValue(SelectedValuesProperty);
        set => SetValue(SelectedValuesProperty, value);
    }

    /// <summary>下拉面板是否展开。默认 <c>false</c>。</summary>
    public bool IsDropDownOpen
    {
        get => GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <summary>下拉面板宽度。默认 <c>NaN</c>，即跟随控件自身宽度。</summary>
    public double DropDownWidth
    {
        get => GetValue(DropDownWidthProperty);
        set => SetValue(DropDownWidthProperty, value);
    }

    /// <summary>下拉面板最大高度。默认 300，超出后列表本身滚动。</summary>
    public double MaxDropDownHeight
    {
        get => GetValue(MaxDropDownHeightProperty);
        set => SetValue(MaxDropDownHeightProperty, value);
    }

    /// <summary>下拉面板相对控件的水平对齐方式。默认 <c>Left</c>。</summary>
    public HorizontalAlignment DropDownHorizontalAlignment
    {
        get => GetValue(DropDownHorizontalAlignmentProperty);
        set => SetValue(DropDownHorizontalAlignmentProperty, value);
    }

    /// <summary>下拉面板内部内容的水平对齐方式。默认 <c>Left</c>。</summary>
    public HorizontalAlignment DropDownContentAlignment
    {
        get => GetValue(DropDownContentAlignmentProperty);
        set => SetValue(DropDownContentAlignmentProperty, value);
    }

    /// <summary>下拉面板的水平偏移（像素）。默认 0。</summary>
    public double DropDownHorizontalOffset
    {
        get => GetValue(DropDownHorizontalOffsetProperty);
        set => SetValue(DropDownHorizontalOffsetProperty, value);
    }

    /// <summary>下拉面板的垂直偏移（像素）。默认 0。</summary>
    public double DropDownVerticalOffset
    {
        get => GetValue(DropDownVerticalOffsetProperty);
        set => SetValue(DropDownVerticalOffsetProperty, value);
    }

    /// <summary>下拉项高度（像素）。默认 32。</summary>
    public double ItemHeight
    {
        get => GetValue(ItemHeightProperty);
        set => SetValue(ItemHeightProperty, value);
    }

    /// <summary>下拉项字号。默认 14。</summary>
    public double ItemFontSize
    {
        get => GetValue(ItemFontSizeProperty);
        set => SetValue(ItemFontSizeProperty, value);
    }

    /// <summary>下拉项字体。默认 <c>FontFamily.Default</c>。</summary>
    public FontFamily? ItemFontFamily
    {
        get => GetValue(ItemFontFamilyProperty);
        set => SetValue(ItemFontFamilyProperty, value);
    }

    /// <summary>下拉项字重。默认 <c>Normal</c>。</summary>
    public FontWeight ItemFontWeight
    {
        get => GetValue(ItemFontWeightProperty);
        set => SetValue(ItemFontWeightProperty, value);
    }

    /// <summary>下拉项内边距。默认 (12, 6)。</summary>
    public Thickness ItemPadding
    {
        get => GetValue(ItemPaddingProperty);
        set => SetValue(ItemPaddingProperty, value);
    }

    /// <summary>下拉项外边距。默认 (0, 1)。</summary>
    public Thickness ItemMargin
    {
        get => GetValue(ItemMarginProperty);
        set => SetValue(ItemMarginProperty, value);
    }

    /// <summary>下拉项背景。默认透明。</summary>
    public IBrush? ItemBackground
    {
        get => GetValue(ItemBackgroundProperty);
        set => SetValue(ItemBackgroundProperty, value);
    }

    /// <summary>下拉项悬停背景。默认半透明蓝。</summary>
    public IBrush? ItemHoverBackground
    {
        get => GetValue(ItemHoverBackgroundProperty);
        set => SetValue(ItemHoverBackgroundProperty, value);
    }

    /// <summary>下拉项文字颜色。默认黑。</summary>
    public IBrush? ItemForeground
    {
        get => GetValue(ItemForegroundProperty);
        set => SetValue(ItemForegroundProperty, value);
    }

    /// <summary>下拉项之间分隔线的画刷。默认浅灰；需 <see cref="ItemSeparatorThickness"/> 大于 0 才可见。</summary>
    public IBrush? ItemSeparatorBrush
    {
        get => GetValue(ItemSeparatorBrushProperty);
        set => SetValue(ItemSeparatorBrushProperty, value);
    }

    /// <summary>下拉项之间分隔线的粗细（像素）。默认 0，即不显示分隔线。</summary>
    public double ItemSeparatorThickness
    {
        get => GetValue(ItemSeparatorThicknessProperty);
        set => SetValue(ItemSeparatorThicknessProperty, value);
    }

    /// <summary>筛选关键字（双向绑定）。设置后按 <see cref="DisplayMember"/> 指定的属性（未设时按 <c>ToString()</c>）过滤候选列表。</summary>
    public string? FilterText
    {
        get => GetValue(FilterTextProperty);
        set => SetValue(FilterTextProperty, value);
    }

    /// <summary>是否启用筛选功能。默认 <c>true</c>。</summary>
    public bool IsFilterEnabled
    {
        get => GetValue(IsFilterEnabledProperty);
        set => SetValue(IsFilterEnabledProperty, value);
    }

    /// <summary>选择变化时执行的命令（等价于订阅 <see cref="SelectionChanged"/>，便于 MVVM 绑定）。</summary>
    public ICommand? SelectionChangedCommand
    {
        get => GetValue(SelectionChangedCommandProperty);
        set => SetValue(SelectionChangedCommandProperty, value);
    }

    /// <summary>传给 <see cref="SelectionChangedCommand"/> 的参数。</summary>
    public object? SelectionChangedCommandParameter
    {
        get => GetValue(SelectionChangedCommandParameterProperty);
        set => SetValue(SelectionChangedCommandParameterProperty, value);
    }

    /// <summary>选择发生变化时触发（冒泡路由事件）。事件参数含 <c>AddedItems</c> / <c>RemovedItems</c>。</summary>
    public event EventHandler<SelectionChangedEventArgs>? SelectionChanged
    {
        add => AddHandler(SelectionChangedEvent, value);
        remove => RemoveHandler(SelectionChangedEvent, value);
    }

    /// <summary>多选标签的边框画刷。默认浅灰 <c>#FFCCCCCC</c>。</summary>
    public IBrush? TagBorderBrush
    {
        get => GetValue(TagBorderBrushProperty);
        set => SetValue(TagBorderBrushProperty, value);
    }

    /// <summary>多选标签的背景画刷。默认淡灰 <c>#FFF5F5F5</c>。</summary>
    public IBrush? TagBackgroundBrush
    {
        get => GetValue(TagBackgroundBrushProperty);
        set => SetValue(TagBackgroundBrushProperty, value);
    }

    /// <summary>多选标签的文字画刷。默认深灰 <c>#FF333333</c>。</summary>
    public IBrush? TagForegroundBrush
    {
        get => GetValue(TagForegroundBrushProperty);
        set => SetValue(TagForegroundBrushProperty, value);
    }

    /// <summary>标签关闭按钮的图标画刷。默认中灰 <c>#FF888888</c>。</summary>
    public IBrush? TagCloseButtonForegroundBrush
    {
        get => GetValue(TagCloseButtonForegroundBrushProperty);
        set => SetValue(TagCloseButtonForegroundBrushProperty, value);
    }

    /// <summary>标签关闭按钮的悬停背景画刷。默认轻微黑透明 <c>#22000000</c>。</summary>
    public IBrush? TagCloseButtonPointerOverBackgroundBrush
    {
        get => GetValue(TagCloseButtonPointerOverBackgroundBrushProperty);
        set => SetValue(TagCloseButtonPointerOverBackgroundBrushProperty, value);
    }
    /// <summary>下拉项选中态的背景画刷。默认半透明蓝。</summary>
    public IBrush? ItemSelectedBackground
    {
        get => GetValue(ItemSelectedBackgroundProperty);
        set => SetValue(ItemSelectedBackgroundProperty, value);
    }

    /// <summary>键盘导航高亮项的背景画刷（方向键移动时）。默认半透明蓝。</summary>
    public IBrush? KeyboardHighlightBackground
    {
        get => GetValue(KeyboardHighlightBackgroundProperty);
        set => SetValue(KeyboardHighlightBackgroundProperty, value);
    }
    #endregion
}