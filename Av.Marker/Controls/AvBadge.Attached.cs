using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Av.Marker.Controls;

/// <summary>
/// AvBadge 附加属性模式（文档 §11）：把徽标「挂到任意控件右上角」而不侵入宿主视觉树、不改变宿主布局。
/// <para>OnHost 为启用开关 + 内容值；HostMax / HostDot / HostColor / HostOffset 为附加模式配置（等价控件同名属性）。
/// 挂载走 <see cref="AdornerLayer"/>：<c>AdornerLayer.SetAdorner(host, badge)</c> 关联到宿主，装饰层自动跟随宿主
/// 移动/缩放（Avalonia 12 已移除 Add/Remove，改用 SetAdorner / SetAdorner(host, null)）；徽标实例关闭命中测试与
/// 裁剪（半身外溢需要 <see cref="AdornerLayer.SetIsClipEnabled(Visual, Boolean)"/> = false，实测默认裁剪）。</para>
/// </summary>
public partial class AvBadge
{
    #region 附加属性（§2.3，5 个）

    /// <summary>徽标启用开关 + 内容值。null → 未启用；非 null → 在宿主右上角悬挂徽标（该值即徽标内容，与 <see cref="ValueProperty"/> 语义相同）。</summary>
    public static readonly AttachedProperty<object?> OnHostProperty =
        AvaloniaProperty.RegisterAttached<Control, object?>("OnHost", typeof(AvBadge));

    /// <summary>附加模式的数字上限（等价控件 <see cref="MaxProperty"/>，默认 99）。</summary>
    public static readonly AttachedProperty<int> HostMaxProperty =
        AvaloniaProperty.RegisterAttached<Control, int>("HostMax", typeof(AvBadge), 99);

    /// <summary>附加模式的纯圆点开关（等价控件 <see cref="DotProperty"/>，默认 false）。</summary>
    public static readonly AttachedProperty<bool> HostDotProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("HostDot", typeof(AvBadge), false);

    /// <summary>附加模式的颜色覆盖（等价控件 <see cref="ColorProperty"/>，默认 null）。</summary>
    public static readonly AttachedProperty<IBrush?> HostColorProperty =
        AvaloniaProperty.RegisterAttached<Control, IBrush?>("HostColor", typeof(AvBadge));

    /// <summary>附加模式的位置偏移（等价控件 <see cref="OffsetProperty"/>，默认 (0,0)）。</summary>
    public static readonly AttachedProperty<Point> HostOffsetProperty =
        AvaloniaProperty.RegisterAttached<Control, Point>("HostOffset", typeof(AvBadge));

    /// <summary>获取 <see cref="OnHostProperty"/>。</summary>
    public static object? GetOnHost(Control obj) => obj.GetValue(OnHostProperty);

    /// <summary>设置 <see cref="OnHostProperty"/>（null → 卸载徽标）。</summary>
    public static void SetOnHost(Control obj, object? value) => obj.SetValue(OnHostProperty, value);

    /// <summary>获取 <see cref="HostMaxProperty"/>。</summary>
    public static int GetHostMax(Control obj) => obj.GetValue(HostMaxProperty);

    /// <summary>设置 <see cref="HostMaxProperty"/>。</summary>
    public static void SetHostMax(Control obj, int value) => obj.SetValue(HostMaxProperty, value);

    /// <summary>获取 <see cref="HostDotProperty"/>。</summary>
    public static bool GetHostDot(Control obj) => obj.GetValue(HostDotProperty);

    /// <summary>设置 <see cref="HostDotProperty"/>。</summary>
    public static void SetHostDot(Control obj, bool value) => obj.SetValue(HostDotProperty, value);

    /// <summary>获取 <see cref="HostColorProperty"/>。</summary>
    public static IBrush? GetHostColor(Control obj) => obj.GetValue(HostColorProperty);

    /// <summary>设置 <see cref="HostColorProperty"/>。</summary>
    public static void SetHostColor(Control obj, IBrush? value) => obj.SetValue(HostColorProperty, value);

    /// <summary>获取 <see cref="HostOffsetProperty"/>。</summary>
    public static Point GetHostOffset(Control obj) => obj.GetValue(HostOffsetProperty);

    /// <summary>设置 <see cref="HostOffsetProperty"/>。</summary>
    public static void SetHostOffset(Control obj, Point value) => obj.SetValue(HostOffsetProperty, value);

    #endregion

    #region 静态构造 — 附加属性联动

    private static partial void StaticAttachedCtor()
    {
        OnHostProperty.Changed.AddClassHandler<Control>(OnHostChanged);
        HostMaxProperty.Changed.AddClassHandler<Control>(OnHostMaxChanged);
        HostDotProperty.Changed.AddClassHandler<Control>(OnHostDotChanged);
        HostColorProperty.Changed.AddClassHandler<Control>(OnHostColorChanged);
        HostOffsetProperty.Changed.AddClassHandler<Control>(OnHostOffsetChanged);
    }

    private static void OnHostChanged(Control host, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.NewValue is null)
        {
            // §11.5：OnHost → null → 卸载徽标
            Unmount(host);
            return;
        }
        if (e.OldValue is null)
        {
            // §11.3：首次挂载（宿主未挂载 → 延迟到 AttachedToVisualTree）
            TryMount(host);
            return;
        }
        // 值变化：更新既有徽标实例（不重建，避免闪烁与装饰层抖动，§11.3）
        UpdateBadgeProps(host, badge => badge.Value = e.NewValue);
    }

    private static void OnHostMaxChanged(Control host, AvaloniaPropertyChangedEventArgs e)
        => UpdateBadgeProps(host, badge => badge.Max = GetHostMax(host));

    private static void OnHostDotChanged(Control host, AvaloniaPropertyChangedEventArgs e)
        => UpdateBadgeProps(host, badge => badge.Dot = GetHostDot(host));

    private static void OnHostColorChanged(Control host, AvaloniaPropertyChangedEventArgs e)
        => UpdateBadgeProps(host, badge => badge.Color = GetHostColor(host));

    private static void OnHostOffsetChanged(Control host, AvaloniaPropertyChangedEventArgs e)
        => UpdateBadgeProps(host, badge => badge.Offset = GetHostOffset(host));

    #endregion

    #region 每宿主状态（§11.3 / §11.5）

    /// <summary>多宿主各自独立（字典键 = 宿主实例引用，弱键；宿主销毁即随表清理，无泄漏，§11.5）。</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, HostBadgeState> _states = new();

    private sealed class HostBadgeState
    {
        public AvBadge? Badge;
        public bool MountPending;
        public bool LifecycleSubscribed;
    }

    #endregion

    #region 挂载 / 卸载 / 更新（§11.3）

    /// <summary>尝试挂载：取宿主装饰层；宿主未挂载可视树 → 延迟到 AttachedToVisualTree（§11.5）。</summary>
    private static void TryMount(Control host)
    {
        var state = _states.GetOrCreateValue(host);
        if (state.Badge is not null) return; // 已挂载

        var layer = AdornerLayer.GetAdornerLayer(host);
        if (layer is null)
        {
            // 宿主尚未挂载可视树 → 延迟重试
            state.MountPending = true;
            SubscribeLifecycle(host, state);
            return;
        }

        state.MountPending = false;
        SubscribeLifecycle(host, state);

        var badge = CreateBadge(host);
        // 装饰层 IsClipEnabled 默认 true（徽标被裁剪到宿主 bounds）。必须在挂载（SetAdorner）之前关闭：
        // 真实渲染的组合标志 CompositionVisual.AdornerIsClipped 在 adorner 加入图层那一刻捕获，
        // 之后修改 IsClipEnabled 只影响布局期 Clip，组合标志不再更新 → 挂载后再关闭裁剪无效，
        // 半身外溢部分被裁掉（2026-09-03 用户反馈驱动）
        AdornerLayer.SetIsClipEnabled(badge, false);
        AdornerLayer.SetAdorner(host, badge);
        state.Badge = badge;

        // §15.2 宿主语义不冲突：徽标信息挂在宿主 HelpText 上，读屏焦点保持在宿主
        SyncHostHelpText(host, badge);
    }

    /// <summary>构建徽标实例（§11.3：IsHitTestVisible = false 不拦截宿主指针，Focusable = false 纯展示）。</summary>
    private static AvBadge CreateBadge(Control host) => new()
    {
        Value = GetOnHost(host),
        Max = GetHostMax(host),
        Dot = GetHostDot(host),
        Color = GetHostColor(host),
        Offset = GetHostOffset(host),
        IsHitTestVisible = false,
        Focusable = false,
    };

    /// <summary>卸载：移除装饰器 + 清 HelpText + 解除生命周期订阅（§11.5）。</summary>
    private static void Unmount(Control host)
    {
        var state = _states.GetOrCreateValue(host);
        UnsubscribeLifecycle(host, state);
        state.MountPending = false;
        if (state.Badge is { } badge)
        {
            // Avalonia 12：SetAdorner(host, null) 即从装饰层移除（无公开 Remove 方法，实测 Children 归零）
            AdornerLayer.SetAdorner(host, null);
            AutomationProperties.SetHelpText(host, null);
            state.Badge = null;
        }
    }

    /// <summary>任一 Host* 配置变化 → 更新既有实例对应属性（不重建，§11.3 更新规则）。</summary>
    private static void UpdateBadgeProps(Control host, Action<AvBadge> update)
    {
        var state = _states.GetOrCreateValue(host);
        if (state.Badge is { } badge)
        {
            update(badge);
            SyncHostHelpText(host, badge);
        }
    }

    /// <summary>§15.2：徽标信息同步到宿主 AutomationProperties.HelpText（Dot 模式取「通知」，空值清空）。</summary>
    private static void SyncHostHelpText(Control host, AvBadge badge)
    {
        var text = badge.Dot ? "通知" : badge.DisplayText;
        if (string.IsNullOrEmpty(text))
        {
            AutomationProperties.SetHelpText(host, null);
            return;
        }
        AutomationProperties.SetHelpText(host, text);
    }

    #endregion

    #region 生命周期（§11.5）

    private static void SubscribeLifecycle(Control host, HostBadgeState state)
    {
        if (state.LifecycleSubscribed) return;
        state.LifecycleSubscribed = true;
        host.AttachedToVisualTree += OnHostAttachedToTree;
        host.DetachedFromVisualTree += OnHostDetachedFromTree;
    }

    private static void UnsubscribeLifecycle(Control host, HostBadgeState state)
    {
        if (!state.LifecycleSubscribed) return;
        state.LifecycleSubscribed = false;
        host.AttachedToVisualTree -= OnHostAttachedToTree;
        host.DetachedFromVisualTree -= OnHostDetachedFromTree;
    }

    /// <summary>宿主挂载可视树后重试（§11.5：OnHost 已置值但当时装饰层不可得）。</summary>
    private static void OnHostAttachedToTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is not Control host) return;
        var state = _states.GetOrCreateValue(host);
        if (state.MountPending && state.Badge is null)
        {
            TryMount(host);
        }
    }

    /// <summary>宿主移出可视树 → 移除徽标实例（装饰层随宿主销毁，防悬挂，§11.5）。
    /// 保留订阅与 pending 标志：OnHost 仍非 null，重新挂载时由 AttachedToVisualTree 重挂。</summary>
    private static void OnHostDetachedFromTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is not Control host) return;
        var state = _states.GetOrCreateValue(host);
        state.MountPending = true;
        if (state.Badge is { } badge)
        {
            AdornerLayer.SetAdorner(host, null);
            AutomationProperties.SetHelpText(host, null);
            state.Badge = null;
        }
    }

    #endregion
}
