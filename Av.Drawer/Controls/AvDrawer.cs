using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Av.Drawer.Enums;
using Av.Drawer.Events;

namespace Av.Drawer.Controls;

/// <summary>
/// AvDrawer：抽屉面板控件，继承自 <see cref="ContentControl"/>。
/// <para>从屏幕边缘滑入，承载自定义内容（表单/详情/筛选等）。</para>
/// </summary>
public partial class AvDrawer : ContentControl
{
    #region Styled Properties

    /// <summary>抽屉标题。</summary>
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<AvDrawer, string?>(nameof(Title));

    /// <summary>弹出方位。默认 <see cref="global::Av.Drawer.Enums.DrawerPlacement.Right"/>。</summary>
    public static readonly StyledProperty<global::Av.Drawer.Enums.DrawerPlacement> PlacementProperty =
        AvaloniaProperty.Register<AvDrawer, global::Av.Drawer.Enums.DrawerPlacement>(nameof(Placement), global::Av.Drawer.Enums.DrawerPlacement.Right);

    /// <summary>抽屉宽度（Left/Right）或高度（Top/Bottom）。默认 378。</summary>
    public static readonly StyledProperty<double> SizeProperty =
        AvaloniaProperty.Register<AvDrawer, double>(nameof(Size), 378);

    /// <summary>是否打开。</summary>
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<AvDrawer, bool>(nameof(IsOpen));

    /// <summary>是否显示关闭按钮。默认 <c>true</c>。</summary>
    public static readonly StyledProperty<bool> ShowCloseButtonProperty =
        AvaloniaProperty.Register<AvDrawer, bool>(nameof(ShowCloseButton), true);

    /// <summary>点击遮罩是否关闭。默认 <c>true</c>。</summary>
    public static readonly StyledProperty<bool> CloseOnMaskProperty =
        AvaloniaProperty.Register<AvDrawer, bool>(nameof(CloseOnMask), true);

    /// <summary>按 ESC 是否关闭。默认 <c>true</c>。</summary>
    public static readonly StyledProperty<bool> CloseOnEscapeProperty =
        AvaloniaProperty.Register<AvDrawer, bool>(nameof(CloseOnEscape), true);

    /// <summary>是否显示遮罩。默认 <c>true</c>。</summary>
    public static readonly StyledProperty<bool> HasMaskProperty =
        AvaloniaProperty.Register<AvDrawer, bool>(nameof(HasMask), true);

    /// <summary>是否推挤主内容。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> IsPushProperty =
        AvaloniaProperty.Register<AvDrawer, bool>(nameof(IsPush));

    /// <summary>唯一标识。</summary>
    public static readonly StyledProperty<string?> DrawerIdProperty =
        AvaloniaProperty.Register<AvDrawer, string?>(nameof(DrawerId));

    #endregion

    #region Direct Properties

    private bool _hasTitle;

    /// <summary>是否有标题。</summary>
    public static readonly DirectProperty<AvDrawer, bool> HasTitleProperty =
        AvaloniaProperty.RegisterDirect<AvDrawer, bool>(nameof(HasTitle), o => o._hasTitle);

    #endregion

    #region Routed Events

    /// <summary>抽屉打开后触发。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> OpenedEvent =
        RoutedEvent.Register<AvDrawer, RoutedEventArgs>(nameof(Opened), RoutingStrategies.Bubble);

    /// <summary>抽屉关闭后触发。</summary>
    public static readonly RoutedEvent<DrawerClosedEventArgs> ClosedEvent =
        RoutedEvent.Register<AvDrawer, DrawerClosedEventArgs>(nameof(Closed), RoutingStrategies.Bubble);

    /// <summary>抽屉即将关闭时触发（可取消）。</summary>
    public static readonly RoutedEvent<global::Av.Drawer.Events.DrawerClosingEventArgs> ClosingEvent =
        RoutedEvent.Register<AvDrawer, global::Av.Drawer.Events.DrawerClosingEventArgs>(nameof(Closing), RoutingStrategies.Bubble);

    /// <summary>
    /// 抽屉打开后触发的冒泡路由事件。
    /// </summary>
    public event EventHandler<RoutedEventArgs>? Opened
    {
        add => AddHandler(OpenedEvent, value);
        remove => RemoveHandler(OpenedEvent, value);
    }

    /// <summary>
    /// 抽屉关闭后触发的冒泡路由事件。
    /// </summary>
    public event EventHandler<DrawerClosedEventArgs>? Closed
    {
        add => AddHandler(ClosedEvent, value);
        remove => RemoveHandler(ClosedEvent, value);
    }

    /// <summary>
    /// 抽屉即将关闭时触发的冒泡路由事件（可通过事件参数取消关闭）。
    /// </summary>
    public event EventHandler<global::Av.Drawer.Events.DrawerClosingEventArgs>? Closing
    {
        add => AddHandler(ClosingEvent, value);
        remove => RemoveHandler(ClosingEvent, value);
    }

    #endregion

    #region Static Ctor

    static AvDrawer()
    {
        TitleProperty.Changed.AddClassHandler<AvDrawer>((o, _) => o.UpdatePseudoClasses());
        PlacementProperty.Changed.AddClassHandler<AvDrawer>((o, _) =>
        {
            o.UpdatePseudoClasses();
            o.ApplyPlacementSize();
        });
        SizeProperty.Changed.AddClassHandler<AvDrawer>((o, _) => o.ApplyPlacementSize());
        ShowCloseButtonProperty.Changed.AddClassHandler<AvDrawer>((o, _) => o.UpdatePseudoClasses());
        HasMaskProperty.Changed.AddClassHandler<AvDrawer>((o, _) => o.UpdatePseudoClasses());
        IsPushProperty.Changed.AddClassHandler<AvDrawer>((o, _) => o.UpdatePseudoClasses());
        IsOpenProperty.Changed.AddClassHandler<AvDrawer>(OnIsOpenChanged);
    }

    #endregion

    #region Ctor

    /// <summary>
    /// 初始化 <see cref="AvDrawer"/> 实例，设置焦点属性并刷新伪类。
    /// </summary>
    public AvDrawer()
    {
        Focusable = true;
        IsTabStop = false;
        UpdatePseudoClasses();
    }

    #endregion

    #region 属性访问器

    /// <summary>
    /// 抽屉标题。
    /// </summary>
    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>
    /// 弹出方位，默认右侧。
    /// </summary>
    public global::Av.Drawer.Enums.DrawerPlacement Placement
    {
        get => GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    /// <summary>
    /// 抽屉宽度（左右方位）或高度（上下方位），默认 <c>378</c>。
    /// </summary>
    public double Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>
    /// 是否打开。
    /// </summary>
    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>
    /// 是否显示关闭按钮，默认 <c>true</c>。
    /// </summary>
    public bool ShowCloseButton
    {
        get => GetValue(ShowCloseButtonProperty);
        set => SetValue(ShowCloseButtonProperty, value);
    }

    /// <summary>
    /// 点击遮罩是否关闭，默认 <c>true</c>。
    /// </summary>
    public bool CloseOnMask
    {
        get => GetValue(CloseOnMaskProperty);
        set => SetValue(CloseOnMaskProperty, value);
    }

    /// <summary>
    /// 按 ESC 是否关闭，默认 <c>true</c>。
    /// </summary>
    public bool CloseOnEscape
    {
        get => GetValue(CloseOnEscapeProperty);
        set => SetValue(CloseOnEscapeProperty, value);
    }

    /// <summary>
    /// 是否显示遮罩，默认 <c>true</c>。
    /// </summary>
    public bool HasMask
    {
        get => GetValue(HasMaskProperty);
        set => SetValue(HasMaskProperty, value);
    }

    /// <summary>
    /// 是否推挤主内容，默认 <c>false</c>。
    /// </summary>
    public bool IsPush
    {
        get => GetValue(IsPushProperty);
        set => SetValue(IsPushProperty, value);
    }

    /// <summary>
    /// 抽屉唯一标识。
    /// </summary>
    public string? DrawerId
    {
        get => GetValue(DrawerIdProperty);
        set => SetValue(DrawerIdProperty, value);
    }

    /// <summary>
    /// 是否有标题（只读）。
    /// </summary>
    public bool HasTitle => _hasTitle;

    #endregion

    #region OnApplyTemplate

    private Border? _partRoot;
    private TextBlock? _partTitle;
    private Button? _partCloseButton;
    private ContentPresenter? _partContentPresenter;

    /// <summary>
    /// 应用控件模板：定位根容器、标题、关闭按钮与内容承载部件，并订阅关闭按钮点击。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _partRoot = e.NameScope.Find<Border>("PART_Root");
        _partTitle = e.NameScope.Find<TextBlock>("PART_Title");
        _partCloseButton = e.NameScope.Find<Button>("PART_CloseButton");
        _partContentPresenter = e.NameScope.Find<ContentPresenter>("PART_ContentPresenter");

        if (_partCloseButton is not null)
        {
            _partCloseButton.Click += OnCloseButtonClick;
            AutomationProperties.SetName(_partCloseButton, "关闭抽屉");
            AutomationProperties.SetHelpText(_partCloseButton, "关闭当前抽屉");
            _partCloseButton.Focusable = true;
            _partCloseButton.IsTabStop = true;
        }
        SyncAutomationLabels();
    }

    #endregion

    #region 关闭按钮

    private void OnCloseButtonClick(object? sender, RoutedEventArgs e)
    {
        Close(DrawerCloseReason.CloseButton);
    }

    #endregion

    #region 关闭

    private bool _isClosed;

    internal void Close(DrawerCloseReason reason)
    {
        if (_isClosed || !IsOpen) return;

        // 触发 Closing 事件
        var closingArgs = new global::Av.Drawer.Events.DrawerClosingEventArgs(ClosingEvent, this);
        RaiseEvent(closingArgs);
        if (closingArgs.Cancel) return;

        _isClosed = true;
        IsOpen = false;

        // 触发 Closed 事件
        RaiseEvent(new DrawerClosedEventArgs(ClosedEvent, this, DrawerId, reason));
    }

    #endregion

    #region 键盘

    /// <summary>
    /// 处理键盘输入：按 ESC 且允许时关闭抽屉。
    /// </summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape && CloseOnEscape)
        {
            Close(DrawerCloseReason.Escape);
            e.Handled = true;
        }
        base.OnKeyDown(e);
    }

    #endregion

    #region 属性联动

    /// <summary>
    /// 控件级 Placement→尺寸联动（§11.1：Left/Right→Width=Size，Top/Bottom→Height=Size）。
    /// 对齐由承载方（DrawerService/父布局）决定，此处仅保证尺寸语义。
    /// </summary>
    private void ApplyPlacementSize()
    {
        if (Placement is global::Av.Drawer.Enums.DrawerPlacement.Left or global::Av.Drawer.Enums.DrawerPlacement.Right)
        {
            Width = Size;
            Height = double.NaN;
        }
        else
        {
            Width = double.NaN;
            Height = Size;
        }
    }

    private static void OnIsOpenChanged(AvDrawer drawer, AvaloniaPropertyChangedEventArgs e)
    {
        var isOpen = e.NewValue is bool b && b;
        drawer.UpdatePseudoClasses();

        if (isOpen)
        {
            drawer._isClosed = false;
            drawer.RaiseEvent(new RoutedEventArgs(OpenedEvent, drawer));
            drawer.Focus();
        }
        else if (!drawer._isClosed)
        {
            // 外部（TwoWay 绑定等）直接置 IsOpen=false：走与 Close() 一致的关闭契约，
            // 补发 Closed 使 DrawerService 的 Task 完成（_isClosed 标记避免与内部 Close 重复触发）
            drawer._isClosed = true;
            drawer.RaiseEvent(new global::Av.Drawer.Events.DrawerClosedEventArgs(ClosedEvent, drawer, drawer.DrawerId, global::Av.Drawer.Enums.DrawerCloseReason.Manual));
        }
    }

    #endregion

    #region Pseudo Classes

    private void UpdatePseudoClasses()
    {
        _hasTitle = !string.IsNullOrEmpty(Title);
        RaisePropertyChanged(HasTitleProperty, default, _hasTitle);

        PseudoClasses.Set(":placement-left", Placement == global::Av.Drawer.Enums.DrawerPlacement.Left);
        PseudoClasses.Set(":placement-right", Placement == global::Av.Drawer.Enums.DrawerPlacement.Right);
        PseudoClasses.Set(":placement-top", Placement == global::Av.Drawer.Enums.DrawerPlacement.Top);
        PseudoClasses.Set(":placement-bottom", Placement == global::Av.Drawer.Enums.DrawerPlacement.Bottom);
        PseudoClasses.Set(":has-title", _hasTitle);
        PseudoClasses.Set(":no-title", !_hasTitle);
        PseudoClasses.Set(":closable", ShowCloseButton);
        PseudoClasses.Set(":not-closable", !ShowCloseButton);
        PseudoClasses.Set(":has-mask", HasMask);
        PseudoClasses.Set(":push", IsPush);
        SyncAutomationLabels();
    }

    #endregion

    #region 无障碍

    private string? _autoAutomationName;

    private void SyncAutomationLabels()
    {
        var currentName = AutomationProperties.GetName(this);
        var nextName = !string.IsNullOrWhiteSpace(Title)
            ? Title!.Trim()
            : (!string.IsNullOrWhiteSpace(Name) ? Name!.Trim() : "抽屉");
        if (string.IsNullOrEmpty(currentName) || currentName == _autoAutomationName)
        {
            _autoAutomationName = nextName;
            if (currentName != nextName) AutomationProperties.SetName(this, nextName);
        }

        if (AutomationProperties.GetControlTypeOverride(this) is null)
        {
            AutomationProperties.SetControlTypeOverride(this, AutomationControlType.Pane);
        }
    }

    #endregion
}
