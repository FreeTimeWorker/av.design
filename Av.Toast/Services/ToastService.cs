using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Threading;
using Av.Toast.Controls;
using Av.Toast.Enums;

namespace Av.Toast.Services;

/// <summary>
/// Toast 显示配置。
/// </summary>
public class ToastOptions
{
    /// <summary>消息文字。</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>消息类型。默认 <see cref="ToastType.Info"/>。</summary>
    public ToastType Type { get; set; } = ToastType.Info;

    /// <summary>自动关闭毫秒数；null 使用全局默认。</summary>
    public int? Duration { get; set; }

    /// <summary>弹出位置；null 使用全局默认。</summary>
    public ToastPosition? Position { get; set; }

    /// <summary>尺寸；null 使用全局默认。</summary>
    public ToastSize? Size { get; set; }

    /// <summary>自定义图标；null 使用类型默认图标。</summary>
    public object? Icon { get; set; }

    /// <summary>是否显示图标；null 使用全局默认。</summary>
    public bool? ShowIcon { get; set; }

    /// <summary>是否可关闭；null 使用全局默认。</summary>
    public bool? Closable { get; set; }

    /// <summary>是否显示进度条；null 使用全局默认。</summary>
    public bool? ShowProgress { get; set; }

    /// <summary>关闭回调。</summary>
    public Action<ToastCloseReason>? OnClose { get; set; }
}

/// <summary>
/// ToastService：静态服务类，提供 <c>Show</c> / <c>Success</c> / <c>Warning</c> / <c>Error</c> / <c>Info</c> 等便捷方法。
/// <para>使用前必须调用 <see cref="Initialize(TopLevel)"/> 初始化。</para>
/// </summary>
public static class ToastService
{
    #region 全局配置

    /// <summary>全局默认自动关闭毫秒数。默认 3000。</summary>
    public static int DefaultDuration { get; set; } = 3000;

    /// <summary>全局默认弹出位置。默认 <see cref="ToastPosition.Top"/>。</summary>
    public static ToastPosition DefaultPosition { get; set; } = ToastPosition.Top;

    /// <summary>全局默认是否可关闭。默认 <c>true</c>。</summary>
    public static bool DefaultClosable { get; set; } = true;

    /// <summary>全局默认是否显示图标。默认 <c>true</c>。</summary>
    public static bool DefaultShowIcon { get; set; } = true;

    /// <summary>全局默认是否显示进度条。默认 <c>false</c>。</summary>
    public static bool DefaultShowProgress { get; set; } = false;

    /// <summary>全局默认尺寸。默认 <see cref="ToastSize.MD"/>。</summary>
    public static ToastSize DefaultSize { get; set; } = ToastSize.MD;

    /// <summary>全局最大堆叠数量。默认 5。</summary>
    public static int MaxCount { get; set; } = 5;

    /// <summary>服务是否已初始化。</summary>
    public static bool IsInitialized => _topLevel is not null;

    /// <summary>当前是否有 Toast 正在显示。</summary>
    /// <remarks>
    /// 原生控件（如 WebView2）会覆盖所有 Avalonia 内容，包括 OverlayLayer。
    /// 如果应用中有原生控件，可以在显示 Toast 时根据此属性临时调整原生控件的显示层级。
    /// </remarks>
    public static bool HasActiveToasts => _hosts.Values.Any(h => h.Items.Count > 0);

    /// <summary>当前所有位置的 Toast 总数。</summary>
    public static int ActiveToastCount => _hosts.Values.Sum(h => h.Items.Count);

    #endregion

    #region 内部状态

    private static TopLevel? _topLevel;
    private static readonly Dictionary<ToastPosition, AvToastHost> _hosts = new();
    private static readonly ConditionalWeakTable<TopLevel, Dictionary<ToastPosition, AvToastHost>> _topLevelHosts = new();
    private static int _idCounter;

    #endregion

    #region 初始化

    private static bool _sizeChangedRegistered;

    /// <summary>
    /// 初始化 ToastService，为指定 <see cref="TopLevel"/> 创建 Toast 容器。
    /// <para>在 App.axaml.cs 或 MainWindow 构造时调用一次。</para>
    /// </summary>
    /// <param name="topLevel">顶层窗口或控件。</param>
    public static void Initialize(TopLevel topLevel)
    {
        if (_topLevel == topLevel) return;

        Destroy();
        _topLevel = topLevel;
        _sizeChangedRegistered = false;

        // 为每个 Position 创建 AvToastHost
        foreach (ToastPosition position in Enum.GetValues<ToastPosition>())
        {
            var host = new AvToastHost
            {
                Position = position,
                MaxCount = MaxCount,
            };

            // 设置较高的 ZIndex，确保在 OverlayLayer 中位于最上层
            // 注意：这对原生控件（如 WebView2）无效，原生控件会覆盖所有 Avalonia 内容
            host.SetValue(Panel.ZIndexProperty, 1000);

            _hosts[position] = host;
        }

        // 将所有 Host 添加到 TopLevel 的 OverlayLayer
        topLevel.Opened += OnTopLevelOpened;
        topLevel.LayoutUpdated += OnTopLevelLayoutUpdated;

        // 如果窗口已打开，立即附加
        if (topLevel is Window { IsVisible: true })
        {
            AttachHostsToOverlay(topLevel);
        }
    }

    private static void OnTopLevelOpened(object? sender, EventArgs e)
    {
        if (sender is TopLevel topLevel)
        {
            AttachHostsToOverlay(topLevel);
        }
    }

    private static void OnTopLevelLayoutUpdated(object? sender, EventArgs e)
    {
        // 确保在布局更新后 Host 仍然附加
        if (sender is TopLevel topLevel && _topLevel == topLevel)
        {
            EnsureHostsAttached(topLevel);
        }
    }

    private static void AttachHostsToOverlay(TopLevel topLevel)
    {
        // 使用 EnsureHostsAttachedInternal 来附加并设置尺寸
        EnsureHostsAttachedInternal();
    }

    private static void EnsureHostsAttached(TopLevel topLevel)
    {
        if (OverlayLayer.GetOverlayLayer(topLevel) is null) return;
        // 复用内部路径：附加 Host 的同时必须设置 Width/Height（AvToastHost.MeasureOverride 直接返回它们，
        // 未设置时为 NaN → OverlayLayer 测量抛 "Invalid size returned for Measure"；非 Window 的 TopLevel
        // 如浏览器单视图不会走 Initialize 里的 Window.IsVisible 分支，只能靠 LayoutUpdated 补挂）。
        EnsureHostsAttachedInternal();
    }

    /// <summary>确保 Hosts 已附加到 OverlayLayer（内部方法）。</summary>
    private static void EnsureHostsAttachedInternal()
    {
        if (_topLevel is null) return;

        var overlayLayer = OverlayLayer.GetOverlayLayer(_topLevel);
        if (overlayLayer is null)
        {
            // OverlayLayer 还不存在，延迟附加
            Dispatcher.UIThread.Post(() => EnsureHostsAttachedInternal(), DispatcherPriority.Loaded);
            return;
        }

        var attached = false;
        foreach (var host in _hosts.Values)
        {
            if (!overlayLayer.Children.Contains(host))
            {
                overlayLayer.Children.Add(host);
                attached = true;
            }
        }

        // 设置尺寸并注册 SizeChanged 监听器（只注册一次）
        if (attached || !_sizeChangedRegistered)
        {
            _sizeChangedRegistered = true;

            // 立即设置当前尺寸
            var bounds = overlayLayer.Bounds;
            foreach (var host in _hosts.Values)
            {
                host.Width = bounds.Width;
                host.Height = bounds.Height;
            }

            // 注册 SizeChanged 事件监听器
            overlayLayer.SizeChanged += (_, _) =>
            {
                var b = overlayLayer.Bounds;
                foreach (var h in _hosts.Values)
                {
                    h.Width = b.Width;
                    h.Height = b.Height;
                }
            };
        }
    }

    #endregion

    #region Show 方法族

    /// <summary>显示一条 Toast 消息。</summary>
    /// <param name="message">消息文字。</param>
    /// <param name="type">消息类型。默认 <see cref="ToastType.Info"/>。</param>
    /// <param name="duration">自动关闭毫秒数；null 使用全局默认。</param>
    /// <param name="position">弹出位置；null 使用全局默认。</param>
    /// <param name="size">尺寸；null 使用全局默认。</param>
    /// <returns><see cref="ToastRef"/> 用于后续控制。</returns>
    public static ToastRef Show(string message, ToastType type = ToastType.Info, int? duration = null,
        ToastPosition? position = null, ToastSize? size = null)
    {
        return Show(new ToastOptions
        {
            Message = message,
            Type = type,
            Duration = duration,
            Position = position,
            Size = size,
        });
    }

    /// <summary>显示 Info 类型 Toast。</summary>
    public static ToastRef Info(string message, int? duration = null, ToastPosition? position = null, ToastSize? size = null)
        => Show(message, ToastType.Info, duration, position, size);

    /// <summary>显示 Success 类型 Toast。</summary>
    public static ToastRef Success(string message, int? duration = null, ToastPosition? position = null, ToastSize? size = null)
        => Show(message, ToastType.Success, duration, position, size);

    /// <summary>显示 Warning 类型 Toast。</summary>
    public static ToastRef Warning(string message, int? duration = null, ToastPosition? position = null, ToastSize? size = null)
        => Show(message, ToastType.Warning, duration, position, size);

    /// <summary>显示 Error 类型 Toast。</summary>
    public static ToastRef Error(string message, int? duration = null, ToastPosition? position = null, ToastSize? size = null)
        => Show(message, ToastType.Error, duration, position, size);

    /// <summary>使用完整配置显示一条 Toast。</summary>
    /// <param name="options">Toast 配置。</param>
    /// <returns><see cref="ToastRef"/> 用于后续控制。</returns>
    public static ToastRef Show(ToastOptions options)
    {
        if (!IsInitialized)
        {
            throw new InvalidOperationException(
                "ToastService 未初始化。请先调用 ToastService.Initialize(topLevel)。");
        }

        // 确保 Hosts 已附加到 OverlayLayer
        EnsureHostsAttachedInternal();

        var position = options.Position ?? DefaultPosition;
        var duration = options.Duration ?? DefaultDuration;
        var size = options.Size ?? DefaultSize;
        var closable = options.Closable ?? DefaultClosable;
        var showIcon = options.ShowIcon ?? DefaultShowIcon;
        var showProgress = options.ShowProgress ?? DefaultShowProgress;

        var item = new AvToastItem
        {
            ToastId = GenerateId(),
            Message = options.Message,
            Type = options.Type,
            Duration = duration,
            Position = position,
            Size = size,
            Closable = closable,
            ShowIcon = showIcon,
            ShowProgress = showProgress,
            Icon = options.Icon,
            HorizontalAlignment = HorizontalAlignment.Center,
        };

        var toastRef = new ToastRef(item);

        // 注册关闭回调
        if (options.OnClose is not null)
        {
            item.Closed += (_, e) => options.OnClose(e.ClosedBy);
        }

        // 添加到对应 Host
        Dispatcher.UIThread.Post(() =>
        {
            if (_hosts.TryGetValue(position, out var host))
            {
                host.AddToast(item);
            }
        });

        return toastRef;
    }

    #endregion

    #region 全局操作

    /// <summary>清空所有 Toast。</summary>
    public static void Clear()
    {
        if (!IsInitialized) return;

        Dispatcher.UIThread.Post(() =>
        {
            foreach (var host in _hosts.Values)
            {
                host.ClearAll();
            }
        });
    }

    /// <summary>清空指定位置的 Toast。</summary>
    public static void Clear(ToastPosition position)
    {
        if (!IsInitialized) return;

        Dispatcher.UIThread.Post(() =>
        {
            if (_hosts.TryGetValue(position, out var host))
            {
                host.ClearAll();
            }
        });
    }

    /// <summary>销毁服务（释放所有 Host）。</summary>
    public static void Destroy()
    {
        if (_topLevel is not null)
        {
            _topLevel.Opened -= OnTopLevelOpened;
            _topLevel.LayoutUpdated -= OnTopLevelLayoutUpdated;

            var overlayLayer = OverlayLayer.GetOverlayLayer(_topLevel);
            if (overlayLayer is not null)
            {
                foreach (var host in _hosts.Values)
                {
                    host.ClearAll();
                    overlayLayer.Children.Remove(host);
                }
            }
            else
            {
                foreach (var host in _hosts.Values)
                {
                    host.ClearAll();
                }
            }
            _hosts.Clear();
            _topLevel = null;
        }
    }

    #endregion

    #region 辅助

    private static string GenerateId()
    {
        return $"toast_{Interlocked.Increment(ref _idCounter):D6}";
    }

    #endregion
}
