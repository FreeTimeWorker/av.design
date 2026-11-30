using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Av.Animation.Runtime.Service;

namespace Av.Animation.Behaviors;

/// <summary>缩放过渡行为（早期精简版）：只订阅指针按下 / 抬起，按固定名播放过渡，不做悬停、不解析目标 PART（动画直接作用在挂载控件本身）。
/// <see cref="TransitionBehavior"/> 已覆盖其能力（并支持悬停、目标 PART、水波纹等），本类在当前代码库中<b>无内部使用</b>，保留供外部引用兼容。</summary>
/// <remarks>同一控件上若同时启用了 <see cref="TransitionBehavior"/>，本行为会<b>自动让位</b>（两个行为都订阅了指针事件，
/// 否则一次点击会播两遍）；单独使用本行为时行为不变（只响应按下/抬起，不响应悬停）。</remarks>
public sealed class ScaleTransitionBehavior : AvaloniaObject
{
    /// <summary>是否启用该行为。默认 <c>false</c>；置 <c>false</c>→<c>true</c> 时订阅指针按下与抬起事件。</summary>
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<ScaleTransitionBehavior, Control, bool>("IsEnabled");
    /// <summary>按下时播放的过渡名。默认 <c>null</c>，运行时回落到 <c>"Button.Press"</c>。</summary>
    public static readonly AttachedProperty<string?> PressTransitionNameProperty =
        AvaloniaProperty.RegisterAttached<ScaleTransitionBehavior, Control, string?>("PressTransitionName");
    /// <summary>抬起时播放的过渡名。默认 <c>null</c>，运行时回落到 <c>"Button.Release"</c>；该过渡不存在时直接把 RenderTransform 上的 <c>ScaleTransform</c> 重置为 1。</summary>
    public static readonly AttachedProperty<string?> ReleaseTransitionNameProperty =
        AvaloniaProperty.RegisterAttached<ScaleTransitionBehavior, Control, string?>("ReleaseTransitionName");

    static ScaleTransitionBehavior()
    {
        IsEnabledProperty.Changed.AddClassHandler<Control>((ctrl, args) =>
        {
            if (args.Property == IsEnabledProperty)
                OnIsEnabledChanged(ctrl, (bool)args.NewValue!);
        });
    }

    /// <summary>读取 <see cref="IsEnabledProperty"/> 附加属性值；未设置时为 <c>false</c>。</summary>
    public static bool GetIsEnabled(Control c) => c.GetValue(IsEnabledProperty);
    /// <summary>写入 <see cref="IsEnabledProperty"/> 附加属性值。<b>立即生效</b>：置 <c>true</c> 时订阅指针按下（Tunnel）与抬起（Tunnel|Bubble），置 <c>false</c> 时移除订阅。</summary>
    public static void SetIsEnabled(Control c, bool v) => c.SetValue(IsEnabledProperty, v);
    /// <summary>读取 <see cref="PressTransitionNameProperty"/> 附加属性值；为 <c>null</c> 时按下回落到 <c>"Button.Press"</c>。</summary>
    public static string? GetPressTransitionName(Control c) => c.GetValue(PressTransitionNameProperty);
    /// <summary>写入 <see cref="PressTransitionNameProperty"/> 附加属性值（置 <c>null</c> 恢复默认 <c>"Button.Press"</c>）。</summary>
    public static void SetPressTransitionName(Control c, string? v) => c.SetValue(PressTransitionNameProperty, v);
    /// <summary>读取 <see cref="ReleaseTransitionNameProperty"/> 附加属性值；为 <c>null</c> 时抬起回落到 <c>"Button.Release"</c>。</summary>
    public static string? GetReleaseTransitionName(Control c) => c.GetValue(ReleaseTransitionNameProperty);
    /// <summary>写入 <see cref="ReleaseTransitionNameProperty"/> 附加属性值（置 <c>null</c> 恢复默认 <c>"Button.Release"</c>）。</summary>
    public static void SetReleaseTransitionName(Control c, string? v) => c.SetValue(ReleaseTransitionNameProperty, v);

    private static void OnIsEnabledChanged(Control? control, bool enabled)
    {
        if (control == null) return;
        if (enabled)
        {
            control.AddHandler(InputElement.PointerPressedEvent, OnPressed, RoutingStrategies.Tunnel);
            control.AddHandler(InputElement.PointerReleasedEvent, OnReleased, RoutingStrategies.Tunnel | RoutingStrategies.Bubble);
        }
        else
        {
            control.RemoveHandler(InputElement.PointerPressedEvent, OnPressed);
            control.RemoveHandler(InputElement.PointerReleasedEvent, OnReleased);
        }
    }

    private static void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control c) return;
        if (!GetIsEnabled(c)) return;
        if (TransitionBehavior.GetIsEnabled(c)) return; // 新行为已接管 → 避免一次点击播两遍
        var name = GetPressTransitionName(c) ?? "Button.Press";
        AnimationBootstrap.Service?.Play(c, name);
    }

    private static void OnReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (sender is not Control c) return;
        if (!GetIsEnabled(c)) return;
        if (TransitionBehavior.GetIsEnabled(c)) return; // 新行为已接管 → 避免一次点击播两遍
        var name = GetReleaseTransitionName(c) ?? "Button.Release";
        if (!(AnimationBootstrap.Service?.Play(c, name) ?? false))
        {
            if (c.RenderTransform is Avalonia.Media.ScaleTransform st)
            {
                st.ScaleX = st.ScaleY = 1;
            }
        }
    }
}
