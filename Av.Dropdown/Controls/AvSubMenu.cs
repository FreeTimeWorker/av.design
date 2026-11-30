using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;

namespace Av.Dropdown.Controls;

/// <summary>
/// AvSubMenu：子菜单容器，继承 <see cref="HeaderedItemsControl"/>（自带 Header / ItemsSource / ItemTemplate）（见 Av.Dropdown.md §2.7 / §6.3）。
/// <para>由 <see cref="AvMenuItem"/> 作为直接子控件挂载（Opacity=0 + IsHitTestVisible=False）；标题行（PART_Root）作为子面板弹出层（PART_Popup）的定位锚点。</para>
/// <para>也可独立使用：设置 <see cref="Avalonia.Controls.Primitives.HeaderedItemsControl.Header"/> + <see cref="ItemsControl.ItemsSource"/> + <see cref="IsOpen"/>。</para>
/// </summary>
public partial class AvSubMenu : HeaderedItemsControl
{
    #region 静态构造 — 属性联动

    static AvSubMenu()
    {
        IsOpenProperty.Changed.AddClassHandler<AvSubMenu>((o, e) => o.OnIsOpenChanged(e));
        IsEnabledProperty.Changed.AddClassHandler<AvSubMenu>((o, _) => o.UpdatePseudoClasses());
    }

    #endregion

    #region Styled Properties

    /// <summary>子菜单弹出层是否展开（由父项高亮/悬停驱动，也可代码控制）。默认 false。</summary>
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<AvSubMenu, bool>(nameof(IsOpen));

    #endregion

    #region Direct (Read-only) Properties

    private bool _isHighlighted;

    /// <summary>是否为当前键盘高亮目标（DirectProperty，只读）。</summary>
    public static readonly DirectProperty<AvSubMenu, bool> IsHighlightedProperty =
        AvaloniaProperty.RegisterDirect<AvSubMenu, bool>(
            nameof(IsHighlighted), o => o._isHighlighted);

    private bool _hasItems;

    /// <summary><see cref="ItemsControl.ItemsSource"/> 是否非空（DirectProperty，只读）。</summary>
    public static readonly DirectProperty<AvSubMenu, bool> HasItemsProperty =
        AvaloniaProperty.RegisterDirect<AvSubMenu, bool>(
            nameof(HasItems), o => o._hasItems);

    #endregion

    #region Routed Events

    /// <summary>子菜单弹出层展开后触发。Bubble。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> OpenedEvent =
        RoutedEvent.Register<AvSubMenu, RoutedEventArgs>(nameof(Opened), RoutingStrategies.Bubble);

    /// <summary>子菜单弹出层收起后触发。Bubble。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> ClosedEvent =
        RoutedEvent.Register<AvSubMenu, RoutedEventArgs>(nameof(Closed), RoutingStrategies.Bubble);

    /// <inheritdoc cref="OpenedEvent"/>
    public event EventHandler<RoutedEventArgs>? Opened
    {
        add => AddHandler(OpenedEvent, value);
        remove => RemoveHandler(OpenedEvent, value);
    }

    /// <inheritdoc cref="ClosedEvent"/>
    public event EventHandler<RoutedEventArgs>? Closed
    {
        add => AddHandler(ClosedEvent, value);
        remove => RemoveHandler(ClosedEvent, value);
    }

    #endregion

    #region 构造

    /// <summary>创建 <see cref="AvSubMenu"/> 实例。</summary>
    public AvSubMenu()
    {
        Focusable = false;
        IsTabStop = false;
        UpdatePseudoClasses();
    }

    #endregion

    #region 属性访问器

    /// <inheritdoc cref="IsOpenProperty"/>
    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <inheritdoc cref="IsHighlightedProperty"/>
    public bool IsHighlighted => _isHighlighted;

    /// <inheritdoc cref="HasItemsProperty"/>
    public bool HasItems => _hasItems;

    #endregion

    #region 属性联动

    private void OnIsOpenChanged(AvaloniaPropertyChangedEventArgs e)
    {
        var isOpen = e.NewValue is bool b && b;
        UpdatePseudoClasses();

        if (isOpen)
        {
            RaiseEvent(new RoutedEventArgs(OpenedEvent, this));
        }
        else
        {
            RaiseEvent(new RoutedEventArgs(ClosedEvent, this));
        }
    }

    #endregion

    #region 伪类更新

    private bool _isEmbedded;

    /// <summary>
    /// 是否作为 <see cref="AvMenuItem"/> 的子菜单嵌入（由父项在模板应用时设置）。
    /// <para>嵌入模式下标题行（PART_Root）仅作为子面板定位锚点，视觉透明——父项标题已在根菜单呈现，
    /// 再渲染标题行会出现重复的"二级标题"（见 §6.3 / §13.1）。独立使用时保持标题行可见。</para>
    /// </summary>
    internal bool IsEmbedded
    {
        get => _isEmbedded;
        set
        {
            if (_isEmbedded == value) return;
            _isEmbedded = value;
            UpdatePseudoClasses();
        }
    }

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":open", IsOpen);
        PseudoClasses.Set(":closed", !IsOpen);
        PseudoClasses.Set(":highlighted", _isHighlighted);
        PseudoClasses.Set(":embedded", _isEmbedded);
    }

    #endregion
}
