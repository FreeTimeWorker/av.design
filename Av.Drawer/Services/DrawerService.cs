using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Threading;
using Av.Drawer.Controls;
using Av.Drawer.Enums;
using Av.Drawer.Events;
using Av.Drawer.Models;

namespace Av.Drawer.Services;

/// <summary>
/// DrawerService：静态服务类，提供 <c>ShowAsync</c> / <c>CloseAsync</c> 等异步方法。
/// <para>使用前必须调用 <see cref="Initialize(TopLevel)"/> 初始化。</para>
/// </summary>
public static class DrawerService
{
    #region 全局配置

    /// <summary>全局默认方向。默认 <see cref="global::Av.Drawer.Enums.DrawerPlacement.Right"/>。</summary>
    public static global::Av.Drawer.Enums.DrawerPlacement DefaultPlacement { get; set; } = global::Av.Drawer.Enums.DrawerPlacement.Right;

    /// <summary>全局默认宽度/高度。默认 378。</summary>
    public static double DefaultSize { get; set; } = 378;

    /// <summary>全局默认点击遮罩关闭。默认 <c>true</c>。</summary>
    public static bool DefaultCloseOnMask { get; set; } = true;

    /// <summary>全局默认 ESC 关闭。默认 <c>true</c>。</summary>
    public static bool DefaultCloseOnEscape { get; set; } = true;

    /// <summary>全局默认显示遮罩。默认 <c>true</c>。</summary>
    public static bool DefaultHasMask { get; set; } = true;

    /// <summary>全局默认显示关闭按钮。默认 <c>true</c>。</summary>
    public static bool DefaultShowCloseButton { get; set; } = true;

    /// <summary>服务是否已初始化。</summary>
    public static bool IsInitialized => _topLevel is not null;

    #endregion

    #region 内部状态

    private static TopLevel? _topLevel;
    private static DrawerOverlay? _overlay;
    private static int _idCounter;
    private static readonly List<DrawerRef> _activeRefs = new();
    private static bool _overlayAttached;
    private static bool _sizeChangedRegistered;

    #endregion

    #region 初始化

    /// <summary>
    /// 初始化 DrawerService，为指定 <see cref="TopLevel"/> 创建遮罩层。
    /// </summary>
    public static void Initialize(TopLevel topLevel)
    {
        if (_topLevel == topLevel) return;

        Destroy();
        _topLevel = topLevel;
        _overlayAttached = false;
        _sizeChangedRegistered = false;

        // 创建 DrawerOverlay
        _overlay = new DrawerOverlay
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
        };

        _topLevel.Opened += OnTopLevelOpened;
        _topLevel.LayoutUpdated += OnTopLevelLayoutUpdated;

        if (_topLevel is Window { IsVisible: true })
        {
            AttachOverlayToLayer();
        }
    }

    private static void OnTopLevelOpened(object? sender, EventArgs e)
    {
        AttachOverlayToLayer();
    }

    private static void OnTopLevelLayoutUpdated(object? sender, EventArgs e)
    {
        if (_topLevel is not null)
        {
            EnsureOverlayAttached();
        }
    }

    private static void AttachOverlayToLayer()
    {
        if (_topLevel is null || _overlay is null) return;

        var overlayLayer = OverlayLayer.GetOverlayLayer(_topLevel);
        if (overlayLayer is null)
        {
            // OverlayLayer 还不存在，延迟附加
            Dispatcher.UIThread.Post(() => AttachOverlayToLayer(), DispatcherPriority.Loaded);
            return;
        }

        if (!overlayLayer.Children.Contains(_overlay))
        {
            overlayLayer.Children.Add(_overlay);
            _overlayAttached = true;
        }

        SetupOverlaySizeTracking(overlayLayer);
    }

    private static void EnsureOverlayAttached()
    {
        if (_overlayAttached || _topLevel is null || _overlay is null) return;

        var overlayLayer = OverlayLayer.GetOverlayLayer(_topLevel);
        if (overlayLayer is null) return;

        if (!overlayLayer.Children.Contains(_overlay))
        {
            overlayLayer.Children.Add(_overlay);
            _overlayAttached = true;
        }

        SetupOverlaySizeTracking(overlayLayer);
    }

    private static void SetupOverlaySizeTracking(OverlayLayer overlayLayer)
    {
        if (_overlay is null) return;

        // 立即同步当前尺寸
        var bounds = overlayLayer.Bounds;
        _overlay.Width = bounds.Width;
        _overlay.Height = bounds.Height;

        if (_sizeChangedRegistered) return;
        _sizeChangedRegistered = true;

        // 注册 SizeChanged 事件监听器
        overlayLayer.SizeChanged += (_, _) =>
        {
            if (_overlay is null) return;
            var b = overlayLayer.Bounds;
            _overlay.Width = b.Width;
            _overlay.Height = b.Height;
        };
    }

    #endregion

    #region Show 方法族

    /// <summary>显示抽屉。</summary>
    public static Task ShowAsync(object content, string? title = null,
        global::Av.Drawer.Enums.DrawerPlacement? placement = null, double? size = null,
        bool? closeOnMask = null, bool? closeOnEscape = null)
    {
        return ShowAsync(new DrawerOptions
        {
            Content = content,
            Title = title,
            Placement = placement,
            Size = size,
            CloseOnMask = closeOnMask,
            CloseOnEscape = closeOnEscape,
        });
    }

    /// <summary>使用完整配置显示抽屉。</summary>
    public static Task ShowAsync(DrawerOptions options)
    {
        if (!IsInitialized)
        {
            throw new InvalidOperationException(
                "DrawerService 未初始化。请先调用 DrawerService.Initialize(topLevel)。");
        }

        var drawerRef = new DrawerRef(GenerateId());

        Dispatcher.UIThread.Post(() =>
        {
            var drawer = new AvDrawer
            {
                DrawerId = drawerRef.DrawerId,
                Content = options.Content,
                Title = options.Title,
                Placement = options.Placement ?? DefaultPlacement,
                Size = options.Size ?? DefaultSize,
                CloseOnMask = options.CloseOnMask ?? DefaultCloseOnMask,
                CloseOnEscape = options.CloseOnEscape ?? DefaultCloseOnEscape,
                HasMask = options.HasMask ?? DefaultHasMask,
                IsPush = options.IsPush ?? false,
                ShowCloseButton = options.ShowCloseButton ?? DefaultShowCloseButton,
                IsOpen = true,
            };

            // 根据方向设置对齐和尺寸
            var placement = drawer.Placement;
            if (placement == global::Av.Drawer.Enums.DrawerPlacement.Left || placement == global::Av.Drawer.Enums.DrawerPlacement.Right)
            {
                drawer.Width = drawer.Size;
                drawer.Height = double.NaN;
                drawer.HorizontalAlignment = placement == global::Av.Drawer.Enums.DrawerPlacement.Left
                    ? HorizontalAlignment.Left
                    : HorizontalAlignment.Right;
                drawer.VerticalAlignment = VerticalAlignment.Stretch;
            }
            else
            {
                drawer.Width = double.NaN;
                drawer.Height = drawer.Size;
                drawer.HorizontalAlignment = HorizontalAlignment.Stretch;
                drawer.VerticalAlignment = placement == global::Av.Drawer.Enums.DrawerPlacement.Top
                    ? VerticalAlignment.Top
                    : VerticalAlignment.Bottom;
            }

            ShowDrawerInternal(drawer, drawerRef);
        });

        return drawerRef.Task;
    }

    /// <summary>关闭当前抽屉。</summary>
    public static void Close()
    {
        if (!IsInitialized || _overlay?.CurrentDrawer is not { } drawer) return;

        Dispatcher.UIThread.Post(() =>
        {
            drawer.Close(DrawerCloseReason.Manual);
        });
    }

    #endregion

    #region 内部实现

    private static void ShowDrawerInternal(AvDrawer drawer, DrawerRef drawerRef)
    {
        if (_topLevel is null || _overlay is null) return;

        // 确保遮罩层已附加到 OverlayLayer
        EnsureOverlayAttached();

        // 订阅关闭事件
        drawer.Closed += (_, e) =>
        {
            OnDrawerClosed(drawer, drawerRef);
        };

        // 设置遮罩层当前抽屉
        _overlay.MaskClosable = drawer.CloseOnMask;
        _overlay.AddDrawer(drawer);

        _activeRefs.Add(drawerRef);
    }

    private static void OnDrawerClosed(AvDrawer drawer, DrawerRef drawerRef)
    {
        drawerRef.Complete();

        if (_overlay is not null)
        {
            _overlay.RemoveDrawer(drawer);
        }

        _activeRefs.Remove(drawerRef);
    }

    #endregion

    #region 全局操作

    /// <summary>关闭所有抽屉。</summary>
    public static void Clear()
    {
        if (!IsInitialized) return;

        Dispatcher.UIThread.Post(() =>
        {
            foreach (var drawerRef in _activeRefs.ToArray())
            {
                if (_overlay?.CurrentDrawer is not null)
                {
                    _overlay.CurrentDrawer.Close(DrawerCloseReason.Clear);
                }
            }
        });
    }

    /// <summary>销毁服务（释放遮罩层）。</summary>
    public static void Destroy()
    {
        if (_topLevel is not null)
        {
            _topLevel.Opened -= OnTopLevelOpened;
            _topLevel.LayoutUpdated -= OnTopLevelLayoutUpdated;

            if (_overlay is not null)
            {
                var overlayLayer = OverlayLayer.GetOverlayLayer(_topLevel);
                if (overlayLayer is not null)
                {
                    overlayLayer.Children.Remove(_overlay);
                }
                _overlay = null;
            }

            _activeRefs.Clear();
            _overlayAttached = false;
            _sizeChangedRegistered = false;
            _overlay = null;
            _topLevel = null;
        }
    }

    #endregion

    #region 辅助

    private static string GenerateId()
    {
        return $"drawer_{Interlocked.Increment(ref _idCounter):D6}";
    }

    #endregion
}
