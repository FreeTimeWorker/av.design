using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Av.Dropdown.Enums;

namespace Av.Dropdown.Controls;

/// <summary>
/// AvDropdown 属性声明（见 Av.Dropdown.md §2.1 / §2.2）。
/// </summary>
public partial class AvDropdown
{
    #region Styled Properties

    /// <summary>触发器内容：string 直接显示文本；object 渲染为 ContentPresenter 内容（Button/图标/任意控件）。为 null 时控件渲染为空触发器（此时应通过附加属性模式或代码控制开合）。</summary>
    public static readonly StyledProperty<object?> ContentProperty =
        AvaloniaProperty.Register<AvDropdown, object?>(nameof(Content));

    /// <summary>菜单数据源，元素须为 <see cref="Models.IMenuItem"/>（或可被 <see cref="ItemTemplate"/> 呈现的对象）。为 null 时菜单面板为空。</summary>
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<AvDropdown, IEnumerable?>(nameof(ItemsSource));

    /// <summary>菜单项自定义数据模板；为 null 时使用内置 AvMenuItem 呈现。</summary>
    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
        AvaloniaProperty.Register<AvDropdown, IDataTemplate?>(nameof(ItemTemplate));

    /// <summary>菜单面板是否展开；可双向绑定（TwoWay 语义），代码可读写。默认 false。</summary>
    public static readonly StyledProperty<bool> IsDropDownOpenProperty =
        AvaloniaProperty.Register<AvDropdown, bool>(nameof(IsDropDownOpen), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>触发模式：Click（点击切换）/ Hover（悬停展开 + 离开关闭，TopMenu 场景）。默认 <see cref="DropdownTrigger.Click"/>。</summary>
    public static readonly StyledProperty<DropdownTrigger> TriggerProperty =
        AvaloniaProperty.Register<AvDropdown, DropdownTrigger>(nameof(Trigger), DropdownTrigger.Click);

    /// <summary>首选弹出方位，12 种选择（见 <see cref="DropdownPlacement"/>）；空间不足自动翻转。默认 <see cref="DropdownPlacement.Bottom"/>。</summary>
    public static readonly StyledProperty<DropdownPlacement> PlacementProperty =
        AvaloniaProperty.Register<AvDropdown, DropdownPlacement>(nameof(Placement), DropdownPlacement.Bottom);

    /// <summary>选中（激活）菜单项后是否自动关闭面板；false 时面板保持展开。默认 true。</summary>
    public static readonly StyledProperty<bool> CloseOnSelectProperty =
        AvaloniaProperty.Register<AvDropdown, bool>(nameof(CloseOnSelect), true);

    /// <summary>按 Esc 是否关闭面板。默认 true。</summary>
    public static readonly StyledProperty<bool> CloseOnEscapeProperty =
        AvaloniaProperty.Register<AvDropdown, bool>(nameof(CloseOnEscape), true);

    /// <summary>点击触发器外部区域是否自动关闭面板（映射到 Popup.IsLightDismissEnabled）。默认 true。</summary>
    public static readonly StyledProperty<bool> IsLightDismissEnabledProperty =
        AvaloniaProperty.Register<AvDropdown, bool>(nameof(IsLightDismissEnabled), true);

    /// <summary>水平偏移量（像素），正值向右。默认 0。</summary>
    public static readonly StyledProperty<double> HorizontalOffsetProperty =
        AvaloniaProperty.Register<AvDropdown, double>(nameof(HorizontalOffset));

    /// <summary>垂直偏移量（像素），正值向下（与 Placement 计算叠加）。默认 0。</summary>
    public static readonly StyledProperty<double> VerticalOffsetProperty =
        AvaloniaProperty.Register<AvDropdown, double>(nameof(VerticalOffset));

    #endregion

    #region Direct (Read-only) Properties

    private DropdownPlacement _actualPlacement = DropdownPlacement.Bottom;

    /// <summary>实际弹出方位（首选方位空间不足时自动翻转后的结果），只读。</summary>
    public static readonly DirectProperty<AvDropdown, DropdownPlacement> ActualPlacementProperty =
        AvaloniaProperty.RegisterDirect<AvDropdown, DropdownPlacement>(
            nameof(ActualPlacement), o => o._actualPlacement);

    private bool _hasItems;

    /// <summary><see cref="ItemsSource"/> 是否非空且含至少一个元素，只读。</summary>
    public static readonly DirectProperty<AvDropdown, bool> HasItemsProperty =
        AvaloniaProperty.RegisterDirect<AvDropdown, bool>(
            nameof(HasItems), o => o._hasItems);

    #endregion

    #region 属性访问器

    /// <inheritdoc cref="ContentProperty"/>
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <inheritdoc cref="ItemsSourceProperty"/>
    public IEnumerable? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <inheritdoc cref="ItemTemplateProperty"/>
    public IDataTemplate? ItemTemplate
    {
        get => GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    /// <inheritdoc cref="IsDropDownOpenProperty"/>
    public bool IsDropDownOpen
    {
        get => GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <inheritdoc cref="TriggerProperty"/>
    public DropdownTrigger Trigger
    {
        get => GetValue(TriggerProperty);
        set => SetValue(TriggerProperty, value);
    }

    /// <inheritdoc cref="PlacementProperty"/>
    public DropdownPlacement Placement
    {
        get => GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    /// <inheritdoc cref="CloseOnSelectProperty"/>
    public bool CloseOnSelect
    {
        get => GetValue(CloseOnSelectProperty);
        set => SetValue(CloseOnSelectProperty, value);
    }

    /// <inheritdoc cref="CloseOnEscapeProperty"/>
    public bool CloseOnEscape
    {
        get => GetValue(CloseOnEscapeProperty);
        set => SetValue(CloseOnEscapeProperty, value);
    }

    /// <inheritdoc cref="IsLightDismissEnabledProperty"/>
    public bool IsLightDismissEnabled
    {
        get => GetValue(IsLightDismissEnabledProperty);
        set => SetValue(IsLightDismissEnabledProperty, value);
    }

    /// <inheritdoc cref="HorizontalOffsetProperty"/>
    public double HorizontalOffset
    {
        get => GetValue(HorizontalOffsetProperty);
        set => SetValue(HorizontalOffsetProperty, value);
    }

    /// <inheritdoc cref="VerticalOffsetProperty"/>
    public double VerticalOffset
    {
        get => GetValue(VerticalOffsetProperty);
        set => SetValue(VerticalOffsetProperty, value);
    }

    /// <inheritdoc cref="ActualPlacementProperty"/>
    public DropdownPlacement ActualPlacement => _actualPlacement;

    /// <inheritdoc cref="HasItemsProperty"/>
    public bool HasItems => _hasItems;

    #endregion
}
