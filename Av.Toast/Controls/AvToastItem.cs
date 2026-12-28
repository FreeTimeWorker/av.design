using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Av.Toast.Enums;
using Av.Toast.Events;

namespace Av.Toast.Controls;

/// <summary>
/// AvToastItem：单条 Toast 消息控件，继承自 <see cref="ContentControl"/>。
/// <para>承载图标 + 消息文字 + 关闭按钮 + 进度条的渲染，由 <see cref="Av.Toast.Services.ToastService"/> 自动创建和管理。</para>
/// </summary>
public partial class AvToastItem : ContentControl
{
    #region Styled Properties

    /// <summary>消息文字内容。</summary>
    public static readonly StyledProperty<string?> MessageProperty =
        AvaloniaProperty.Register<AvToastItem, string?>(nameof(Message));

    /// <summary>消息类型：Info / Success / Warning / Error。默认 <see cref="ToastType.Info"/>。</summary>
    public static readonly StyledProperty<ToastType> TypeProperty =
        AvaloniaProperty.Register<AvToastItem, ToastType>(nameof(Type), ToastType.Info);

    /// <summary>自定义图标，覆盖默认类型图标；可为 string（路径数据）/ Control / IBrush。</summary>
    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<AvToastItem, object?>(nameof(Icon));

    /// <summary>是否显示图标。默认 <c>true</c>。</summary>
    public static readonly StyledProperty<bool> ShowIconProperty =
        AvaloniaProperty.Register<AvToastItem, bool>(nameof(ShowIcon), true);

    /// <summary>是否显示关闭按钮。默认 <c>true</c>。</summary>
    public static readonly StyledProperty<bool> ClosableProperty =
        AvaloniaProperty.Register<AvToastItem, bool>(nameof(Closable), true);

    /// <summary>自动关闭毫秒数；0 表示不自动关闭；-1 使用全局默认。默认 3000。</summary>
    public static readonly StyledProperty<int> DurationProperty =
        AvaloniaProperty.Register<AvToastItem, int>(nameof(Duration), 3000);

    /// <summary>是否显示倒计时进度条。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> ShowProgressProperty =
        AvaloniaProperty.Register<AvToastItem, bool>(nameof(ShowProgress));

    /// <summary>弹出位置（由 ToastService 设置，控制入场动画方向）。默认 <see cref="ToastPosition.Top"/>。</summary>
    public static readonly StyledProperty<ToastPosition> PositionProperty =
        AvaloniaProperty.Register<AvToastItem, ToastPosition>(nameof(Position), ToastPosition.Top);

    /// <summary>尺寸变体。默认 <see cref="ToastSize.MD"/>。</summary>
    public static readonly StyledProperty<ToastSize> SizeProperty =
        AvaloniaProperty.Register<AvToastItem, ToastSize>(nameof(Size), ToastSize.MD);

    /// <summary>是否暂停倒计时（鼠标悬停时由 ToastHost 设置）。</summary>
    public static readonly StyledProperty<bool> IsPausedProperty =
        AvaloniaProperty.Register<AvToastItem, bool>(nameof(IsPaused));

    /// <summary>唯一标识，由 ToastService 自动生成，用于 ToastRef 关联。</summary>
    public static readonly StyledProperty<string?> ToastIdProperty =
        AvaloniaProperty.Register<AvToastItem, string?>(nameof(ToastId));

    #endregion

    #region Direct (Read-only) Properties

    private object? _effectiveIcon;
    private bool _isCountingDown;
    private double _remainingTime;
    private double _progress;

    /// <summary>实际显示图标：Icon 不为 null 时使用 Icon；否则根据 Type 返回默认图标。</summary>
    public static readonly DirectProperty<AvToastItem, object?> EffectiveIconProperty =
        AvaloniaProperty.RegisterDirect<AvToastItem, object?>(
            nameof(EffectiveIcon), o => o._effectiveIcon);

    /// <summary>是否正在倒计时（Duration > 0 &amp;&amp; !IsPaused）。</summary>
    public static readonly DirectProperty<AvToastItem, bool> IsCountingDownProperty =
        AvaloniaProperty.RegisterDirect<AvToastItem, bool>(
            nameof(IsCountingDown), o => o._isCountingDown);

    /// <summary>剩余自动关闭时间（毫秒），供进度条绑定。</summary>
    public static readonly DirectProperty<AvToastItem, double> RemainingTimeProperty =
        AvaloniaProperty.RegisterDirect<AvToastItem, double>(
            nameof(RemainingTime), o => o._remainingTime);

    /// <summary>倒计时进度 0~1（0=刚出现，1=即将关闭），供进度条绑定。</summary>
    public static readonly DirectProperty<AvToastItem, double> ProgressProperty =
        AvaloniaProperty.RegisterDirect<AvToastItem, double>(
            nameof(Progress), o => o._progress);

    #endregion

    #region Routed Events

    /// <summary>Toast 关闭后触发（无论自动关闭还是手动关闭）。</summary>
    public static readonly RoutedEvent<ToastClosedEventArgs> ClosedEvent =
        RoutedEvent.Register<AvToastItem, ToastClosedEventArgs>(nameof(Closed), RoutingStrategies.Bubble);

    /// <summary>倒计时暂停时触发（鼠标悬停）。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> PausedEvent =
        RoutedEvent.Register<AvToastItem, RoutedEventArgs>(nameof(Paused), RoutingStrategies.Bubble);

    /// <summary>倒计时恢复时触发（鼠标离开）。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> ResumedEvent =
        RoutedEvent.Register<AvToastItem, RoutedEventArgs>(nameof(Resumed), RoutingStrategies.Bubble);

    /// <inheritdoc cref="ClosedEvent"/>
    public event EventHandler<ToastClosedEventArgs>? Closed
    {
        add => AddHandler(ClosedEvent, value);
        remove => RemoveHandler(ClosedEvent, value);
    }

    /// <inheritdoc cref="PausedEvent"/>
    public event EventHandler<RoutedEventArgs>? Paused
    {
        add => AddHandler(PausedEvent, value);
        remove => RemoveHandler(PausedEvent, value);
    }

    /// <inheritdoc cref="ResumedEvent"/>
    public event EventHandler<RoutedEventArgs>? Resumed
    {
        add => AddHandler(ResumedEvent, value);
        remove => RemoveHandler(ResumedEvent, value);
    }

    #endregion

    #region Static Ctor — 属性联动

    static AvToastItem()
    {
        MessageProperty.Changed.AddClassHandler<AvToastItem>((o, _) => o.UpdatePseudoClasses());
        TypeProperty.Changed.AddClassHandler<AvToastItem>((o, _) => { o.UpdateEffectiveIcon(); o.UpdatePseudoClasses(); });
        IconProperty.Changed.AddClassHandler<AvToastItem>((o, _) => o.UpdateEffectiveIcon());
        ShowIconProperty.Changed.AddClassHandler<AvToastItem>((o, _) => o.UpdatePseudoClasses());
        ClosableProperty.Changed.AddClassHandler<AvToastItem>((o, _) => o.UpdatePseudoClasses());
        ShowProgressProperty.Changed.AddClassHandler<AvToastItem>((o, _) => o.UpdatePseudoClasses());
        SizeProperty.Changed.AddClassHandler<AvToastItem>((o, _) => o.UpdatePseudoClasses());
        PositionProperty.Changed.AddClassHandler<AvToastItem>((o, _) => o.UpdatePseudoClasses());
        IsPausedProperty.Changed.AddClassHandler<AvToastItem>(OnIsPausedChanged);
        DurationProperty.Changed.AddClassHandler<AvToastItem>(OnDurationChanged);
    }

    #endregion

    #region Ctor

    /// <summary>创建 <see cref="AvToastItem"/> 实例。</summary>
    public AvToastItem()
    {
        Focusable = false;
        IsHitTestVisible = true;
        IsTabStop = false;
        _remainingTime = Duration;
        UpdateCountingDown();
        UpdateEffectiveIcon();
        UpdatePseudoClasses();
    }

    #endregion

    #region 属性访问器

    /// <inheritdoc cref="MessageProperty"/>
    public string? Message
    {
        get => GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    /// <inheritdoc cref="TypeProperty"/>
    public ToastType Type
    {
        get => GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    /// <inheritdoc cref="IconProperty"/>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <inheritdoc cref="ShowIconProperty"/>
    public bool ShowIcon
    {
        get => GetValue(ShowIconProperty);
        set => SetValue(ShowIconProperty, value);
    }

    /// <inheritdoc cref="ClosableProperty"/>
    public bool Closable
    {
        get => GetValue(ClosableProperty);
        set => SetValue(ClosableProperty, value);
    }

    /// <inheritdoc cref="DurationProperty"/>
    public int Duration
    {
        get => GetValue(DurationProperty);
        set => SetValue(DurationProperty, value);
    }

    /// <inheritdoc cref="ShowProgressProperty"/>
    public bool ShowProgress
    {
        get => GetValue(ShowProgressProperty);
        set => SetValue(ShowProgressProperty, value);
    }

    /// <inheritdoc cref="PositionProperty"/>
    public ToastPosition Position
    {
        get => GetValue(PositionProperty);
        set => SetValue(PositionProperty, value);
    }

    /// <inheritdoc cref="SizeProperty"/>
    public ToastSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <inheritdoc cref="IsPausedProperty"/>
    public bool IsPaused
    {
        get => GetValue(IsPausedProperty);
        set => SetValue(IsPausedProperty, value);
    }

    /// <inheritdoc cref="ToastIdProperty"/>
    public string? ToastId
    {
        get => GetValue(ToastIdProperty);
        set => SetValue(ToastIdProperty, value);
    }

    /// <inheritdoc cref="EffectiveIconProperty"/>
    public object? EffectiveIcon => _effectiveIcon;

    /// <inheritdoc cref="IsCountingDownProperty"/>
    public bool IsCountingDown => _isCountingDown;

    /// <inheritdoc cref="RemainingTimeProperty"/>
    public double RemainingTime => _remainingTime;

    /// <inheritdoc cref="ProgressProperty"/>
    public double Progress => _progress;

    #endregion

    #region 属性联动

    private void UpdateEffectiveIcon()
    {
        var icon = Icon;
        if (icon is not null)
        {
            SetAndRaise(EffectiveIconProperty, ref _effectiveIcon, icon);
            return;
        }

        // 根据 Type 返回默认图标 Path Data
        var defaultIcon = Type switch
        {
            ToastType.Info => "M12 2C6.48 2 2 6.48 2 12s4.48 10 10 10 10-4.48 10-10S17.52 2 12 2zm1 15h-2v-6h2v6zm0-8h-2V7h2v2z",
            ToastType.Success => "M12 2C6.48 2 2 6.48 2 12s4.48 10 10 10 10-4.48 10-10S17.52 2 12 2zm-2 15l-5-5 1.41-1.41L10 14.17l7.59-7.59L19 8l-9 9z",
            ToastType.Warning => "M1 21h22L12 2 1 21zm12-3h-2v-2h2v2zm0-4h-2v-4h2v4z",
            ToastType.Error => "M12 2C6.47 2 2 6.47 2 12s4.47 10 10 10 10-4.47 10-10S17.53 2 12 2zm5 13.59L15.59 17 12 13.41 8.41 17 7 15.59 10.59 12 7 8.41 8.41 7 12 10.59 15.59 7 17 8.41 13.41 12 17 15.59z",
            _ => null
        };
        SetAndRaise(EffectiveIconProperty, ref _effectiveIcon, defaultIcon);
    }

    private static void OnIsPausedChanged(AvToastItem item, AvaloniaPropertyChangedEventArgs e)
    {
        var isPaused = e.NewValue is bool b && b;
        item.UpdateCountingDown();
        item.UpdatePseudoClasses(); // 维护 :paused 伪类

        if (isPaused)
        {
            item.PauseTimer();
            item.RaiseEvent(new RoutedEventArgs(PausedEvent, item));
        }
        else
        {
            item.ResumeTimer();
            item.RaiseEvent(new RoutedEventArgs(ResumedEvent, item));
        }
    }

    private static void OnDurationChanged(AvToastItem item, AvaloniaPropertyChangedEventArgs e)
    {
        var duration = e.NewValue is int d ? d : 3000;
        item._remainingTime = duration;
        item.RaisePropertyChanged(RemainingTimeProperty, default, duration);
        item.UpdateCountingDown();

        if (duration > 0 && !item.IsPaused)
        {
            item.StartTimer();
        }
    }

    private void UpdateCountingDown()
    {
        var newValue = Duration > 0 && !IsPaused;
        if (_isCountingDown != newValue)
        {
            var old = _isCountingDown;
            _isCountingDown = newValue;
            RaisePropertyChanged(IsCountingDownProperty, old, newValue);
        }
    }

    #endregion

    #region OnApplyTemplate

    private Border? _partRoot;
    private Viewbox? _partIcon;
    private Button? _partCloseButton;
    private TextBlock? _partMessage;
    private Border? _partProgressBar;

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _partRoot = e.NameScope.Find<Border>("PART_Root");
        _partIcon = e.NameScope.Find<Viewbox>("PART_Icon");
        _partCloseButton = e.NameScope.Find<Button>("PART_CloseButton");
        _partMessage = e.NameScope.Find<TextBlock>("PART_Message");
        _partProgressBar = e.NameScope.Find<Border>("PART_ProgressBar");

        if (_partCloseButton is not null)
        {
            _partCloseButton.Click += OnCloseButtonClick;
            AutomationProperties.SetName(_partCloseButton, "关闭提示");
            AutomationProperties.SetHelpText(_partCloseButton, "关闭此提示");
            _partCloseButton.Focusable = true;
            _partCloseButton.IsTabStop = true;
        }
        SyncAutomationLabels();
    }

    #endregion

    #region 关闭按钮

    private void OnCloseButtonClick(object? sender, RoutedEventArgs e)
    {
        Close(ToastCloseReason.Click);
    }

    #endregion

    #region 倒计时

    private DispatcherTimer? _countdownTimer;
    private DateTime _startTime;
    private double _totalDuration;
    private double _pausedRemaining;
    private bool _isClosed;

    /// <summary>启动倒计时。由 ToastService 在添加到 Host 后调用。</summary>
    internal void StartTimer()
    {
        StopTimer();

        var duration = Duration;
        if (duration <= 0) return;

        _totalDuration = duration;
        _remainingTime = duration;
        _startTime = DateTime.UtcNow;
        _pausedRemaining = duration;

        _countdownTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        _countdownTimer.Tick += OnCountdownTick;
        _countdownTimer.Start();
        UpdateCountingDown();
    }

    /// <summary>停止倒计时。</summary>
    internal void StopTimer()
    {
        if (_countdownTimer is not null)
        {
            _countdownTimer.Stop();
            _countdownTimer.Tick -= OnCountdownTick;
            _countdownTimer = null;
        }
    }

    private void PauseTimer()
    {
        if (_countdownTimer is null) return;
        _pausedRemaining = _remainingTime;
        _countdownTimer.Stop();
    }

    private void ResumeTimer()
    {
        if (_countdownTimer is null || _totalDuration <= 0) return;
        _startTime = DateTime.UtcNow;
        _countdownTimer.Start();
    }

    private void OnCountdownTick(object? sender, EventArgs e)
    {
        if (IsPaused) return;

        var elapsed = (DateTime.UtcNow - _startTime).TotalMilliseconds;
        _remainingTime = Math.Max(0, _pausedRemaining - elapsed);
        RaisePropertyChanged(RemainingTimeProperty, default, _remainingTime);

        var progress = _totalDuration > 0 ? 1.0 - (_remainingTime / _totalDuration) : 0;
        var oldProgress = _progress;
        _progress = Math.Min(1.0, progress);
        RaisePropertyChanged(ProgressProperty, oldProgress, _progress);

        if (_remainingTime <= 0)
        {
            StopTimer();
            Close(ToastCloseReason.Timeout);
        }
    }

    #endregion

    #region 关闭

    /// <summary>关闭此 Toast，触发 Closed 事件。</summary>
    internal void Close(ToastCloseReason reason)
    {
        if (_isClosed) return;
        _isClosed = true;

        StopTimer();
        RaiseEvent(new ToastClosedEventArgs(ClosedEvent, this, ToastId, Type, reason));
    }

    /// <summary>是否已关闭。</summary>
    internal bool IsClosed => _isClosed;

    #endregion

    #region 鼠标悬停暂停

    /// <inheritdoc/>
    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        IsPaused = true;
    }

    /// <inheritdoc/>
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        IsPaused = false;
    }

    #endregion

    #region Pseudo Classes

    private static readonly string[] TypeClasses = { ":info", ":success", ":warning", ":error" };
    private static readonly string[] SizeClasses = { ":size-sm", ":size-md", ":size-lg" };
    private static readonly string[] PositionClasses =
    {
        ":position-top", ":position-topleft", ":position-topright",
        ":position-bottom", ":position-bottomleft", ":position-bottomright"
    };

    private void UpdatePseudoClasses()
    {
        foreach (var c in TypeClasses) PseudoClasses.Remove(c);
        foreach (var c in SizeClasses) PseudoClasses.Remove(c);
        foreach (var c in PositionClasses) PseudoClasses.Remove(c);

        PseudoClasses.Set(":info", Type == ToastType.Info);
        PseudoClasses.Set(":success", Type == ToastType.Success);
        PseudoClasses.Set(":warning", Type == ToastType.Warning);
        PseudoClasses.Set(":error", Type == ToastType.Error);

        PseudoClasses.Set(":size-sm", Size == ToastSize.SM);
        PseudoClasses.Set(":size-md", Size == ToastSize.MD);
        PseudoClasses.Set(":size-lg", Size == ToastSize.LG);

        PseudoClasses.Set(":position-top", Position == ToastPosition.Top);
        PseudoClasses.Set(":position-topleft", Position == ToastPosition.TopLeft);
        PseudoClasses.Set(":position-topright", Position == ToastPosition.TopRight);
        PseudoClasses.Set(":position-bottom", Position == ToastPosition.Bottom);
        PseudoClasses.Set(":position-bottomleft", Position == ToastPosition.BottomLeft);
        PseudoClasses.Set(":position-bottomright", Position == ToastPosition.BottomRight);

        PseudoClasses.Set(":closable", Closable);
        PseudoClasses.Set(":has-icon", ShowIcon && _effectiveIcon is not null);
        PseudoClasses.Set(":has-progress", ShowProgress);
        PseudoClasses.Set(":paused", IsPaused);
        SyncAutomationLabels();
    }

    #endregion

    #region 无障碍

    private string? _autoAutomationName;
    private string? _autoItemStatus;

    private string GetTypeText() => Type switch
    {
        ToastType.Success => "成功",
        ToastType.Warning => "警告",
        ToastType.Error => "错误",
        _ => "信息",
    };

    private void SyncAutomationLabels()
    {
        AutomationProperties.SetLiveSetting(this, AutomationLiveSetting.Polite);
        if (AutomationProperties.GetControlTypeOverride(this) is null)
        {
            AutomationProperties.SetControlTypeOverride(this, AutomationControlType.Text);
        }

        var currentName = AutomationProperties.GetName(this);
        var message = string.IsNullOrWhiteSpace(Message)
            ? (Content switch
            {
                string s when !string.IsNullOrWhiteSpace(s) => s.Trim(),
                TextBlock tb when !string.IsNullOrWhiteSpace(tb.Text) => tb.Text!.Trim(),
                _ => null
            })
            : Message!.Trim();
        var nextName = message ?? (!string.IsNullOrWhiteSpace(Name) ? Name!.Trim() : "提示");
        if (string.IsNullOrEmpty(currentName) || currentName == _autoAutomationName)
        {
            _autoAutomationName = nextName;
            if (currentName != nextName) AutomationProperties.SetName(this, nextName);
        }

        var nextStatus = GetTypeText();
        var currentStatus = AutomationProperties.GetItemStatus(this);
        if (string.IsNullOrEmpty(currentStatus) || currentStatus == _autoItemStatus)
        {
            _autoItemStatus = nextStatus;
            if (currentStatus != nextStatus) AutomationProperties.SetItemStatus(this, nextStatus);
        }
    }

    #endregion
}
