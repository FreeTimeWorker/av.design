using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Threading;
using Av.Notification.Controls;
using Av.Notification.Enums;
using Av.Notification.Models;

namespace Av.Notification.Services;

/// <summary>
/// 通知服务：应用级静态入口，把通知卡片按方位堆叠到宿主窗口的 OverlayLayer 上。
/// </summary>
/// <example>
/// <code>
/// // 1. 初始化一次（传入主窗口或任意 TopLevel）
/// NotificationService.Initialize(desktop.MainWindow!);
///
/// // 2. 之后任意位置调用（可从后台线程调用，内部走 UI 线程）
/// NotificationService.Success("保存成功");
/// NotificationService.Error("保存失败", "网络不可用，请稍后重试");
/// NotificationService.Show(new NotificationOptions
/// {
///     Title = "提示", Message = "内容",
///     Type = NotificationType.Warning,
///     Placement = NotificationPlacement.BottomRight,
///     Duration = 0,              // 不自动关闭
/// });
/// </code>
/// </example>
/// <remarks>
/// 未初始化就调用 <see cref="Show(NotificationOptions)"/> 会抛 <see cref="InvalidOperationException"/>。
/// 容器挂在 OverlayLayer 上，因此窗口尚未就绪（取不到 OverlayLayer）时会延迟到 <c>TopLevel.Opened</c> 再建。
/// </remarks>
public static class NotificationService
{
    #region 全局配置

    /// <summary>【当前未生效】默认出现位置——各 Show 重载的 placement 默认参数是 <see cref="NotificationPlacement.TopRight"/> 字面量，不读这个字段。</summary>
    public static NotificationPlacement DefaultPlacement { get; set; } = NotificationPlacement.TopRight;

    /// <summary>默认自动关闭延时（毫秒）。<see cref="Show(string?, string?, NotificationType, NotificationPlacement, int?)"/> 未显式指定 duration 时使用。默认 4500。</summary>
    public static int DefaultDuration { get; set; } = 4500;

    /// <summary>【当前未生效】默认是否显示关闭按钮——<see cref="NotificationOptions.ShowClose"/> 自带默认值 <c>true</c>，不读这个字段。</summary>
    public static bool DefaultShowClose { get; set; } = true;

    #endregion

    #region 内部状态

    private static TopLevel? _topLevel;
    private static Panel? _container;
    private static readonly Dictionary<NotificationPlacement, StackPanel> _placementPanels = new();
    private static int _idCounter;

    #endregion

    #region 初始化

    /// <summary>绑定宿主并创建各方位容器。重复传入同一个 <paramref name="topLevel"/> 立即返回；
    /// 换宿主会先 <see cref="Destroy"/> 再重建。窗口尚未就绪时会延迟到 Opened 后补建。</summary>
    public static void Initialize(TopLevel topLevel)
    {
        if (_topLevel == topLevel) return;
        Destroy();
        _topLevel = topLevel;
        _topLevel.Opened += OnTopLevelOpened;
        EnsureContainer();
    }

    private static void OnTopLevelOpened(object? sender, EventArgs e) => EnsureContainer();

    private static void EnsureContainer()
    {
        if (_topLevel is null || _container is not null) return;
        var overlayLayer = OverlayLayer.GetOverlayLayer(_topLevel);
        if (overlayLayer is null) return;

        _container = new Panel { HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch, ZIndex = 1200 };

        foreach (var placement in Enum.GetValues<NotificationPlacement>())
        {
            var panel = new StackPanel { Spacing = 12, Margin = new Thickness(16, 50, 16, 16) };
            panel.HorizontalAlignment = placement switch
            {
                NotificationPlacement.TopRight or NotificationPlacement.BottomRight => HorizontalAlignment.Right,
                NotificationPlacement.TopLeft or NotificationPlacement.BottomLeft => HorizontalAlignment.Left,
                _ => HorizontalAlignment.Center
            };
            panel.VerticalAlignment = placement switch
            {
                NotificationPlacement.TopRight or NotificationPlacement.TopLeft or NotificationPlacement.Top => VerticalAlignment.Top,
                _ => VerticalAlignment.Bottom
            };
            _placementPanels[placement] = panel;
            _container.Children.Add(panel);
        }
        overlayLayer.Children.Add(_container);
    }

    #endregion

    #region Show 方法

    /// <summary>弹出一条通知（标题 + 正文的快捷形式）。<paramref name="duration"/> 为 <c>null</c> 时取 <see cref="DefaultDuration"/>。</summary>
    public static void Show(string? title, string? message, NotificationType type = NotificationType.Info, NotificationPlacement placement = NotificationPlacement.TopRight, int? duration = null)
        => Show(new NotificationOptions { Title = title, Message = message, Type = type, Placement = placement, Duration = duration ?? DefaultDuration });

    /// <summary>按参数对象弹出一条通知。需先 <see cref="Initialize"/>；内部切到 UI 线程执行，可从后台线程调用。</summary>
    public static void Show(NotificationOptions options)
    {
        if (_topLevel is null) throw new InvalidOperationException("NotificationService 未初始化。请先调用 NotificationService.Initialize(topLevel)。");
        Dispatcher.UIThread.Post(() =>
        {
            EnsureContainer();
            var notification = new AvNotification { NotificationId = $"notif_{++_idCounter:D6}", Title = options.Title, Message = options.Message, Type = options.Type, ShowClose = options.ShowClose, Duration = options.Duration };
            notification.Closed += (_, _) => RemoveNotification(notification, options.Placement);
            if (_placementPanels.TryGetValue(options.Placement, out var panel))
                panel.Children.Add(notification);
            if (options.Duration > 0) AutoCloseAsync(notification, options.Duration);
        });
    }

    #endregion

    #region 快捷方法

    /// <summary>信息通知。等价 <c>Show(title, message, NotificationType.Info)</c>。</summary>
    public static void Info(string title, string? message = null) => Show(title, message, NotificationType.Info);
    /// <summary>成功通知。</summary>
    public static void Success(string title, string? message = null) => Show(title, message, NotificationType.Success);
    /// <summary>警告通知。</summary>
    public static void Warning(string title, string? message = null) => Show(title, message, NotificationType.Warning);
    /// <summary>错误通知。</summary>
    public static void Error(string title, string? message = null) => Show(title, message, NotificationType.Error);

    #endregion

    #region 清理

    /// <summary>立即清空所有正在显示的通知（不做关闭动画）。</summary>
    public static void Clear() { foreach (var panel in _placementPanels.Values) panel.Children.Clear(); }

    /// <summary>解绑宿主并移除容器（换宿主或应用退出时调用）。</summary>
    public static void Destroy()
    {
        if (_topLevel is not null && _container is not null) { var overlayLayer = OverlayLayer.GetOverlayLayer(_topLevel); overlayLayer?.Children.Remove(_container); }
        _placementPanels.Clear(); _container = null; _topLevel = null;
    }

    #endregion

    #region 内部实现

    private static async void AutoCloseAsync(AvNotification notification, int duration) { await System.Threading.Tasks.Task.Delay(duration); Dispatcher.UIThread.Post(() => notification.Close()); }
    private static void RemoveNotification(AvNotification notification, NotificationPlacement placement) { if (_placementPanels.TryGetValue(placement, out var panel)) panel.Children.Remove(notification); }

    #endregion
}