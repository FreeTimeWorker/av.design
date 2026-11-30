using System.Collections;
using System.Linq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;

namespace Av.Dropdown.Controls;

/// <summary>
/// AvMenuItem 属性声明（见 Av.Dropdown.md §2.4 / §2.5）。
/// </summary>
public partial class AvMenuItem
{
    #region Styled Properties

    /// <summary>菜单项标题：string 显示文本；object 渲染为 ContentPresenter 内容（如带图标的复合标题）。默认 null。</summary>
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<AvMenuItem, object?>(nameof(Header));

    /// <summary>菜单项图标（Geometry / Path / 任意控件）；为 null 时图标槽位隐藏。默认 null。</summary>
    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<AvMenuItem, object?>(nameof(Icon));

    /// <summary>激活时执行的命令；CanExecute=false 时该项自动禁用（:disabled）。默认 null。</summary>
    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<AvMenuItem, ICommand?>(nameof(Command));

    /// <summary>传给 <see cref="Command"/> 的参数。默认 null。</summary>
    public static readonly StyledProperty<object?> CommandParameterProperty =
        AvaloniaProperty.Register<AvMenuItem, object?>(nameof(CommandParameter));

    /// <summary>
    /// 选中态三态：null=未定义（不参与勾选语义，激活时仅执行命令）、false=未选中、true=选中（显示勾选标记）。
    /// <para>勾选语义：IsChecked 非 null 的项视为可勾选，激活时在 true/false 间切换；同 <see cref="GroupName"/> 勾选项单选互斥。</para>
    /// </summary>
    public static readonly StyledProperty<bool?> IsCheckedProperty =
        AvaloniaProperty.Register<AvMenuItem, bool?>(nameof(IsChecked));

    /// <summary>是否为分隔线（数据驱动菜单中 <see cref="Models.IMenuItem.IsSeparator"/> 等价）；true 时忽略其他呈现属性。默认 false。</summary>
    public static readonly StyledProperty<bool> IsSeparatorProperty =
        AvaloniaProperty.Register<AvMenuItem, bool>(nameof(IsSeparator));

    /// <summary>快捷键提示文本（如 "Ctrl+O"），仅展示不消费按键。默认 null。</summary>
    public static readonly StyledProperty<string?> InputGestureTextProperty =
        AvaloniaProperty.Register<AvMenuItem, string?>(nameof(InputGestureText));

    /// <summary>子菜单项集合；非空时该项呈现为子菜单（:submenu + 右侧箭头），悬停/高亮展开 <see cref="AvSubMenu"/> 弹出层。默认 null。</summary>
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<AvMenuItem, IEnumerable?>(nameof(ItemsSource));

    /// <summary>子菜单项自定义数据模板（仅 <see cref="ItemsSource"/> 非空时生效）。默认 null。</summary>
    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
        AvaloniaProperty.Register<AvMenuItem, IDataTemplate?>(nameof(ItemTemplate));

    /// <summary>所属分组名。分组头自动渲染；同一分组内可勾选项按单选语义联动（互斥勾选）。默认 null。</summary>
    public static readonly StyledProperty<string?> GroupNameProperty =
        AvaloniaProperty.Register<AvMenuItem, string?>(nameof(GroupName));

    #endregion

    #region Direct (Read-only) Properties

    private bool _isHighlighted;

    /// <summary>是否为键盘导航当前高亮项（与 :highlighted 伪类同步），只读。</summary>
    public static readonly DirectProperty<AvMenuItem, bool> IsHighlightedProperty =
        AvaloniaProperty.RegisterDirect<AvMenuItem, bool>(
            nameof(IsHighlighted), o => o._isHighlighted);

    private bool _hasItems;

    /// <summary><see cref="ItemsSource"/> 是否非空，只读。</summary>
    public static readonly DirectProperty<AvMenuItem, bool> HasItemsProperty =
        AvaloniaProperty.RegisterDirect<AvMenuItem, bool>(
            nameof(HasItems), o => o._hasItems);

    /// <summary>是否为子菜单项（<see cref="HasItems"/> == true），只读，驱动 :submenu 伪类。</summary>
    public static readonly DirectProperty<AvMenuItem, bool> IsSubMenuProperty =
        AvaloniaProperty.RegisterDirect<AvMenuItem, bool>(
            nameof(IsSubMenu), o => o._hasItems);

    #endregion

    #region 属性访问器

    /// <inheritdoc cref="HeaderProperty"/>
    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <inheritdoc cref="IconProperty"/>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <inheritdoc cref="CommandProperty"/>
    public ICommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <inheritdoc cref="CommandParameterProperty"/>
    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    /// <inheritdoc cref="IsCheckedProperty"/>
    public bool? IsChecked
    {
        get => GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    /// <inheritdoc cref="IsSeparatorProperty"/>
    public bool IsSeparator
    {
        get => GetValue(IsSeparatorProperty);
        set => SetValue(IsSeparatorProperty, value);
    }

    /// <inheritdoc cref="InputGestureTextProperty"/>
    public string? InputGestureText
    {
        get => GetValue(InputGestureTextProperty);
        set => SetValue(InputGestureTextProperty, value);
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

    /// <inheritdoc cref="GroupNameProperty"/>
    public string? GroupName
    {
        get => GetValue(GroupNameProperty);
        set => SetValue(GroupNameProperty, value);
    }

    /// <inheritdoc cref="IsHighlightedProperty"/>
    public bool IsHighlighted => _isHighlighted;

    /// <inheritdoc cref="HasItemsProperty"/>
    public bool HasItems => _hasItems;

    /// <inheritdoc cref="IsSubMenuProperty"/>
    public bool IsSubMenu => _hasItems;

    #endregion

    #region 派生属性联动

    private void OnItemsSourceChanged()
    {
        var has = ItemsSource is System.Collections.IEnumerable e && e.Cast<object?>().Any();
        if (has != _hasItems)
        {
            var old = _hasItems;
            _hasItems = has;
            RaisePropertyChanged(HasItemsProperty, old, _hasItems);
            RaisePropertyChanged(IsSubMenuProperty, old, _hasItems);
            UpdatePseudoClasses();
        }
    }

    #endregion
}
