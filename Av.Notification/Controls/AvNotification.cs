using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Av.Notification.Enums;

namespace Av.Notification.Controls;

/// <summary>
/// AvNotification：单条通知卡片（标题 + 正文 + 可选关闭按钮）。
/// 通常由 <see cref="Av.Notification.Services.NotificationService"/> 创建与管理；也可在 XAML 中直接声明并自行放入容器。
/// </summary>
/// <remarks>
/// 供自定义样式使用的伪类：<c>:type-info|success|warning|error</c>。
/// <see cref="Close"/> 只触发 <see cref="Closed"/> 事件，<b>不会</b>把自身从父容器移除——移除由
/// <see cref="Av.Notification.Services.NotificationService"/> 挂的 <see cref="Closed"/> 处理器完成；
/// 手动放置的实例需自行在 <see cref="Closed"/> 中移除自己。
/// </remarks>
public class AvNotification : TemplatedControl
{
    /// <summary>标题的样式属性。</summary>
    public static readonly StyledProperty<string?> TitleProperty = AvaloniaProperty.Register<AvNotification, string?>(nameof(Title));
    /// <summary>正文文本的样式属性。</summary>
    public static readonly StyledProperty<string?> MessageProperty = AvaloniaProperty.Register<AvNotification, string?>(nameof(Message));
    /// <summary>通知类型（语义色）的样式属性，默认 <see cref="NotificationType.Info"/>。</summary>
    public static readonly StyledProperty<NotificationType> TypeProperty = AvaloniaProperty.Register<AvNotification, NotificationType>(nameof(Type), NotificationType.Info);
    /// <summary>是否显示关闭按钮的样式属性，默认 <c>true</c>。</summary>
    public static readonly StyledProperty<bool> ShowCloseProperty = AvaloniaProperty.Register<AvNotification, bool>(nameof(ShowClose), true);
    /// <summary>自动关闭延时（毫秒）的样式属性，默认 <c>4500</c>。</summary>
    public static readonly StyledProperty<int> DurationProperty = AvaloniaProperty.Register<AvNotification, int>(nameof(Duration), 4500);
    /// <summary>通知标识的样式属性。</summary>
    public static readonly StyledProperty<string?> NotificationIdProperty = AvaloniaProperty.Register<AvNotification, string?>(nameof(NotificationId));

    /// <summary>关闭路由事件（冒泡）的注册字段。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> ClosedEvent = RoutedEvent.Register<AvNotification, RoutedEventArgs>(nameof(Closed), RoutingStrategies.Bubble);

    /// <summary>关闭时触发（冒泡路由事件）。先由 <see cref="Close"/> 或模板里的关闭按钮触发。</summary>
    public event EventHandler<RoutedEventArgs>? Closed { add => AddHandler(ClosedEvent, value); remove => RemoveHandler(ClosedEvent, value); }

    private bool _isClosed;
    private Button? _partCloseButton;

    static AvNotification()
    {
        TypeProperty.Changed.AddClassHandler<AvNotification>((o, _) => o.UpdatePseudoClasses());
        TitleProperty.Changed.AddClassHandler<AvNotification>((o, _) => o.SyncAutomationLabels());
        MessageProperty.Changed.AddClassHandler<AvNotification>((o, _) => o.SyncAutomationLabels());
    }

    /// <summary>
    /// 初始化 <see cref="AvNotification"/> 实例并刷新伪类。
    /// </summary>
    public AvNotification()
    {
        UpdatePseudoClasses();
        SyncAutomationLabels();
    }

    /// <summary>标题。</summary>
    public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>正文文本。</summary>
    public string? Message { get => GetValue(MessageProperty); set => SetValue(MessageProperty, value); }
    /// <summary>类型（语义色）。默认 <see cref="NotificationType.Info"/>。</summary>
    public NotificationType Type { get => GetValue(TypeProperty); set => SetValue(TypeProperty, value); }
    /// <summary>是否显示关闭按钮。默认 <c>true</c>。</summary>
    public bool ShowClose { get => GetValue(ShowCloseProperty); set => SetValue(ShowCloseProperty, value); }
    /// <summary>自动关闭延时（毫秒）。默认 4500。仅作记录/绑定用途，实际关闭排定由 <see cref="Av.Notification.Services.NotificationService"/> 负责。</summary>
    public int Duration { get => GetValue(DurationProperty); set => SetValue(DurationProperty, value); }
    /// <summary>通知标识（由服务生成，形如 <c>notif_000001</c>）。</summary>
    public string? NotificationId { get => GetValue(NotificationIdProperty); set => SetValue(NotificationIdProperty, value); }

    /// <summary>
    /// 应用控件模板：重新订阅关闭按钮的点击事件。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_partCloseButton is not null) _partCloseButton.Click -= OnCloseClick;
        _partCloseButton = e.NameScope.Find<Button>("PART_CloseButton");
        if (_partCloseButton is not null)
        {
            _partCloseButton.Click += OnCloseClick;
            AutomationProperties.SetName(_partCloseButton, "关闭通知");
            AutomationProperties.SetHelpText(_partCloseButton, "关闭当前通知");
            _partCloseButton.Focusable = true;
            _partCloseButton.IsTabStop = true;
        }
        SyncAutomationLabels();
    }

    private string? _autoAutomationName;
    private string? _autoItemStatus;
    private string? _autoHelpText;

    private string GetTypeText() => Type switch
    {
        NotificationType.Success => "成功",
        NotificationType.Warning => "警告",
        NotificationType.Error => "错误",
        _ => "信息",
    };

    private void SyncAutomationLabels()
    {
        AutomationProperties.SetLiveSetting(this, AutomationLiveSetting.Polite);
        if (AutomationProperties.GetControlTypeOverride(this) is null)
        {
            AutomationProperties.SetControlTypeOverride(this, AutomationControlType.Text);
        }

        var title = string.IsNullOrWhiteSpace(Title) ? null : Title!.Trim();
        var message = string.IsNullOrWhiteSpace(Message) ? null : Message!.Trim();
        var currentName = AutomationProperties.GetName(this);
        var nextName = title ?? message ?? (!string.IsNullOrWhiteSpace(Name) ? Name!.Trim() : "通知");
        if (string.IsNullOrEmpty(currentName) || currentName == _autoAutomationName)
        {
            _autoAutomationName = nextName;
            if (currentName != nextName) AutomationProperties.SetName(this, nextName);
        }

        var currentHelp = AutomationProperties.GetHelpText(this);
        var nextHelp = title != null ? message : null;
        if (string.IsNullOrEmpty(currentHelp) || currentHelp == _autoHelpText)
        {
            _autoHelpText = nextHelp;
            if (nextHelp == null)
            {
                if (!string.IsNullOrEmpty(currentHelp)) AutomationProperties.SetHelpText(this, string.Empty);
            }
            else if (currentHelp != nextHelp)
            {
                AutomationProperties.SetHelpText(this, nextHelp);
            }
        }

        var nextStatus = GetTypeText();
        var currentStatus = AutomationProperties.GetItemStatus(this);
        if (string.IsNullOrEmpty(currentStatus) || currentStatus == _autoItemStatus)
        {
            _autoItemStatus = nextStatus;
            if (currentStatus != nextStatus) AutomationProperties.SetItemStatus(this, nextStatus);
        }
    }

    /// <summary>关闭这条通知：触发 <see cref="Closed"/>（幂等，重复调用只生效一次）。
    /// 注意不会把自身移出父容器，见类型备注。</summary>
    public void Close()
    {
        if (_isClosed) return;
        _isClosed = true;
        RaiseEvent(new RoutedEventArgs(ClosedEvent, this));
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":type-info", Type == NotificationType.Info);
        PseudoClasses.Set(":type-success", Type == NotificationType.Success);
        PseudoClasses.Set(":type-warning", Type == NotificationType.Warning);
        PseudoClasses.Set(":type-error", Type == NotificationType.Error);
        SyncAutomationLabels();
    }
}