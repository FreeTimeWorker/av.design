using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Av.Animation.Core.Model;
using Av.Animation.Runtime.Service;
using Av.Animation.Runtime.Runner;

namespace Av.Animation.Behaviors;

/// <summary>
/// 过渡行为：把指针交互（按下 / 抬起 / 悬停进出）映射到具名过渡，作为附加属性挂在任意
/// <see cref="Control"/> 上即可生效，无需改动控件自身的模板或代码。
/// </summary>
/// <example>
/// <code>
/// &lt;av:AvButton av:TransitionBehavior.IsEnabled="True"
///               av:TransitionBehavior.Scope="Button"
///               av:TransitionBehavior.PressName="Button.Press"
///               av:TransitionBehavior.ReleaseName="Button.Release"
///               av:TransitionBehavior.HoverEnterName="Button.Hover"
///               av:TransitionBehavior.HoverLeaveName="Button.HoverLeave" /&gt;
/// </code>
/// </example>
/// <remarks>
/// 各过渡名可以省略：省略时按 <c>{Scope}.{Press|Release|Hover|HoverLeave}</c> 推断（<see cref="ScopeProperty"/> 默认 <c>Button</c>）。
/// 动画作用目标默认是 <see cref="TargetNameProperty"/> 指定的 PART（默认 <c>PART_TransformHost</c>），
/// 找不到或控件没有 NameScope 时回退到挂载控件本身；也可用 <see cref="TargetElementProperty"/> 显式指定。
/// 抬起时若没有匹配的 Release 过渡，会退化为"从当前缩放值回弹到 1"的临时动画。
/// </remarks>
public sealed class TransitionBehavior : AvaloniaObject
{
    /// <summary>是否启用该行为。为 <c>true</c> 时才订阅指针事件（按下/抬起/悬停进出）。</summary>
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<TransitionBehavior, Control, bool>("IsEnabled");

    /// <summary>过渡名推断前缀。默认 <c>"Button"</c>：各 Name 省略时会去找 <c>Button.Press</c> / <c>Button.Release</c> 等。</summary>
    public static readonly AttachedProperty<string?> ScopeProperty =
        AvaloniaProperty.RegisterAttached<TransitionBehavior, Control, string?>("Scope");

    /// <summary>按下时的过渡名；省略则推断 <c>{Scope}.Press</c>。</summary>
    public static readonly AttachedProperty<string?> PressNameProperty =
        AvaloniaProperty.RegisterAttached<TransitionBehavior, Control, string?>("PressName");

    /// <summary>抬起时的过渡名；省略则推断 <c>{Scope}.Release</c>。该过渡不存在时会回弹到原始缩放。</summary>
    public static readonly AttachedProperty<string?> ReleaseNameProperty =
        AvaloniaProperty.RegisterAttached<TransitionBehavior, Control, string?>("ReleaseName");

    /// <summary>指针进入时的过渡名；省略则推断 <c>{Scope}.Hover</c>。</summary>
    public static readonly AttachedProperty<string?> HoverEnterNameProperty =
        AvaloniaProperty.RegisterAttached<TransitionBehavior, Control, string?>("HoverEnterName");

    /// <summary>指针离开时的过渡名；省略则推断 <c>{Scope}.HoverLeave</c>。</summary>
    public static readonly AttachedProperty<string?> HoverLeaveNameProperty =
        AvaloniaProperty.RegisterAttached<TransitionBehavior, Control, string?>("HoverLeaveName");

    /// <summary>动画作用的目标 PART 名。默认 <c>"PART_TransformHost"</c>；找不到时回退为挂载控件本身。</summary>
    public static readonly AttachedProperty<string?> TargetNameProperty =
        AvaloniaProperty.RegisterAttached<TransitionBehavior, Control, string?>("TargetName", "PART_TransformHost");

    /// <summary>直接指定动画作用元素（优先于 <see cref="TargetNameProperty"/>）。</summary>
    public static readonly AttachedProperty<Control?> TargetElementProperty =
        AvaloniaProperty.RegisterAttached<TransitionBehavior, Control, Control?>("TargetElement");

    /// <summary>与目标上正在播放的动画冲突时的处理策略。默认 <see cref="AnimationConflictPolicy.ReplaceSameKind"/>。</summary>
    public static readonly AttachedProperty<AnimationConflictPolicy> ConflictPolicyProperty =
        AvaloniaProperty.RegisterAttached<TransitionBehavior, Control, AnimationConflictPolicy>("ConflictPolicy", AnimationConflictPolicy.ReplaceSameKind);

    /// <summary>按下时额外播放的水波纹过渡名（可选，不参与推断；为空则不放水波纹）。</summary>
    public static readonly AttachedProperty<string?> RippleNameProperty =
        AvaloniaProperty.RegisterAttached<TransitionBehavior, Control, string?>("RippleName");

    /// <summary>指针进入时额外播放的波形过渡名（可选，不参与推断）。</summary>
    public static readonly AttachedProperty<string?> WaveNameProperty =
        AvaloniaProperty.RegisterAttached<TransitionBehavior, Control, string?>("WaveName");

    static TransitionBehavior()
    {
        IsEnabledProperty.Changed.AddClassHandler<Control>((ctrl, args) =>
        {
            if (args.Property == IsEnabledProperty)
                OnIsEnabledChanged(ctrl, (bool)args.NewValue!);
        });
    }

    /// <summary>读取 <see cref="IsEnabledProperty"/> 附加属性值；未设置时为 <c>false</c>（即默认不接管指针事件）。</summary>
    public static bool GetIsEnabled(Control c) => c.GetValue(IsEnabledProperty);
    /// <summary>写入 <see cref="IsEnabledProperty"/> 附加属性值。<b>立即生效</b>：置 <c>true</c> 时订阅指针事件（按下走 Tunnel、抬起走 Tunnel|Bubble、进入/离开走 Direct），置 <c>false</c> 时移除这些订阅。</summary>
    public static void SetIsEnabled(Control c, bool v) => c.SetValue(IsEnabledProperty, v);
    /// <summary>读取 <see cref="ScopeProperty"/> 附加属性值；未设置时为 <c>null</c>（运行时按 <c>"Button"</c> 推断过渡名）。</summary>
    public static string? GetScope(Control c) => c.GetValue(ScopeProperty);
    /// <summary>写入 <see cref="ScopeProperty"/> 附加属性值。各过渡名在下一次指针事件时重新推断，因此运行期改动无需重新订阅。</summary>
    public static void SetScope(Control c, string? v) => c.SetValue(ScopeProperty, v);
    /// <summary>读取 <see cref="PressNameProperty"/> 附加属性值；为 <c>null</c> 时按下事件按 <c>{Scope}.Press</c> 推断。</summary>
    public static string? GetPressName(Control c) => c.GetValue(PressNameProperty);
    /// <summary>写入 <see cref="PressNameProperty"/> 附加属性值（置 <c>null</c> 恢复按 <c>{Scope}.Press</c> 推断）。</summary>
    public static void SetPressName(Control c, string? v) => c.SetValue(PressNameProperty, v);
    /// <summary>读取 <see cref="ReleaseNameProperty"/> 附加属性值；为 <c>null</c> 时抬起事件按 <c>{Scope}.Release</c> 推断。</summary>
    public static string? GetReleaseName(Control c) => c.GetValue(ReleaseNameProperty);
    /// <summary>写入 <see cref="ReleaseNameProperty"/> 附加属性值（置 <c>null</c> 恢复按 <c>{Scope}.Release</c> 推断）。</summary>
    public static void SetReleaseName(Control c, string? v) => c.SetValue(ReleaseNameProperty, v);
    /// <summary>读取 <see cref="HoverEnterNameProperty"/> 附加属性值；为 <c>null</c> 时指针进入按 <c>{Scope}.Hover</c> 推断。</summary>
    public static string? GetHoverEnterName(Control c) => c.GetValue(HoverEnterNameProperty);
    /// <summary>写入 <see cref="HoverEnterNameProperty"/> 附加属性值（置 <c>null</c> 恢复按 <c>{Scope}.Hover</c> 推断）。</summary>
    public static void SetHoverEnterName(Control c, string? v) => c.SetValue(HoverEnterNameProperty, v);
    /// <summary>读取 <see cref="HoverLeaveNameProperty"/> 附加属性值；为 <c>null</c> 时指针离开按 <c>{Scope}.HoverLeave</c> 推断。</summary>
    public static string? GetHoverLeaveName(Control c) => c.GetValue(HoverLeaveNameProperty);
    /// <summary>写入 <see cref="HoverLeaveNameProperty"/> 附加属性值（置 <c>null</c> 恢复按 <c>{Scope}.HoverLeave</c> 推断）。</summary>
    public static void SetHoverLeaveName(Control c, string? v) => c.SetValue(HoverLeaveNameProperty, v);
    /// <summary>读取 <see cref="TargetNameProperty"/> 附加属性值；未设置时为 <c>"PART_TransformHost"</c>（在挂载控件的 NameScope 里找这个 PART 作为动画目标）。</summary>
    public static string? GetTargetName(Control c) => c.GetValue(TargetNameProperty);
    /// <summary>写入 <see cref="TargetNameProperty"/> 附加属性值。<b>下一次指针事件才重新解析目标</b>；置空字符串或 <c>null</c> 时目标回退为挂载控件本身。</summary>
    public static void SetTargetName(Control c, string? v) => c.SetValue(TargetNameProperty, v);
    /// <summary>读取 <see cref="TargetElementProperty"/> 附加属性值；未设置时为 <c>null</c>（此时才去按 <see cref="TargetNameProperty"/> 解析 PART）。</summary>
    public static Control? GetTargetElement(Control c) => c.GetValue(TargetElementProperty);
    /// <summary>写入 <see cref="TargetElementProperty"/> 附加属性值。非 <c>null</c> 时<b>优先于</b> <see cref="TargetNameProperty"/>（不再查找 PART）。</summary>
    public static void SetTargetElement(Control c, Control? v) => c.SetValue(TargetElementProperty, v);
    /// <summary>读取 <see cref="ConflictPolicyProperty"/> 附加属性值；未设置时为 <see cref="AnimationConflictPolicy.ReplaceSameKind"/>。</summary>
    public static AnimationConflictPolicy GetConflictPolicy(Control c) => c.GetValue(ConflictPolicyProperty);
    /// <summary>写入 <see cref="ConflictPolicyProperty"/> 附加属性值（下一次播放动画时生效；已在播的动画不受影响）。</summary>
    public static void SetConflictPolicy(Control c, AnimationConflictPolicy v) => c.SetValue(ConflictPolicyProperty, v);
    /// <summary>读取 <see cref="RippleNameProperty"/> 附加属性值；为 <c>null</c> 时按下<b>不</b>播放水波纹（该名不参与推断）。</summary>
    public static string? GetRippleName(Control c) => c.GetValue(RippleNameProperty);
    /// <summary>写入 <see cref="RippleNameProperty"/> 附加属性值；置为 <c>null</c> 即关闭按下水波纹。</summary>
    public static void SetRippleName(Control c, string? v) => c.SetValue(RippleNameProperty, v);
    /// <summary>读取 <see cref="WaveNameProperty"/> 附加属性值；为 <c>null</c> 时指针进入<b>不</b>播放波形过渡（该名不参与推断）。</summary>
    public static string? GetWaveName(Control c) => c.GetValue(WaveNameProperty);
    /// <summary>写入 <see cref="WaveNameProperty"/> 附加属性值；置为 <c>null</c> 即关闭进入波形。</summary>
    public static void SetWaveName(Control c, string? v) => c.SetValue(WaveNameProperty, v);

    private static void OnIsEnabledChanged(Control? control, bool enabled)
    {
        if (control == null) return;
        if (enabled)
        {
            // PointerEntered/PointerExited 在 Avalonia 12 中为 Direct 路由（不走 Tunnel/Bubble），
            // 用 Direct 订阅才能收到 hover 事件
            control.AddHandler(InputElement.PointerEnteredEvent, OnPointerEntered, RoutingStrategies.Direct);
            control.AddHandler(InputElement.PointerExitedEvent, OnPointerExited, RoutingStrategies.Direct);
            control.AddHandler(InputElement.PointerPressedEvent, OnPressed, RoutingStrategies.Tunnel);
            control.AddHandler(InputElement.PointerReleasedEvent, OnReleased, RoutingStrategies.Tunnel | RoutingStrategies.Bubble);
        }
        else
        {
            control.RemoveHandler(InputElement.PointerEnteredEvent, OnPointerEntered);
            control.RemoveHandler(InputElement.PointerExitedEvent, OnPointerExited);
            control.RemoveHandler(InputElement.PointerPressedEvent, OnPressed);
            control.RemoveHandler(InputElement.PointerReleasedEvent, OnReleased);
        }
    }

    private static object ResolveTarget(Control root)
    {
        var direct = GetTargetElement(root);
        if (direct != null) return direct;
        var partName = GetTargetName(root);
        if (!string.IsNullOrWhiteSpace(partName) && root is Control rc)
        {
            try
            {
                var found = rc.FindControl<Control>(partName!);
                if (found != null) return found;
            }
            catch (InvalidOperationException)
            {
                // 无 NameScope（模板未应用 / 测试裸控件）→ 回退到 root
            }
        }
        return root; // fallback
    }

    private static void OnPointerEntered(object? sender, PointerEventArgs e)
    {
        if (sender is not Control c || !GetIsEnabled(c)) return;
        var name = GetHoverEnterName(c) ?? Infer(c, "Hover");
        var target = ResolveTarget(c);
        if (name != null)
            AnimationBootstrap.Service?.Play(target, name, GetConflictPolicy(c));
        var wave = GetWaveName(c);
        if (wave != null)
            AnimationBootstrap.Service?.Play(target, wave, GetConflictPolicy(c));
    }

    private static void OnPointerExited(object? sender, PointerEventArgs e)
    {
        if (sender is not Control c || !GetIsEnabled(c)) return;
        var name = GetHoverLeaveName(c) ?? Infer(c, "HoverLeave");
        if (name != null)
            AnimationBootstrap.Service?.Play(ResolveTarget(c), name, GetConflictPolicy(c));
    }

    private static void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control c || !GetIsEnabled(c)) return;
        var name = GetPressName(c) ?? Infer(c, "Press");
        var target = ResolveTarget(c);
        if (name != null)
            AnimationBootstrap.Service?.Play(target, name, GetConflictPolicy(c));
        var ripple = GetRippleName(c);
        if (ripple != null)
            AnimationBootstrap.Service?.Play(target, ripple, GetConflictPolicy(c));
    }

    private static void OnReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (sender is not Control c || !GetIsEnabled(c)) return;
        var releaseName = GetReleaseName(c) ?? Infer(c, "Release");
        var target = ResolveTarget(c);
        if (releaseName != null && (AnimationBootstrap.Service?.Play(target, releaseName, GetConflictPolicy(c)) ?? false))
        {
            return; // normal release transition found
        }
        // Build temporary bounce (A6)
        double currentScale = 1;
        if (target is Control t && t.RenderTransform is Avalonia.Media.ScaleTransform st)
            currentScale = st.ScaleX;
        var tempStep = new TransitionStep(TransitionKind.Scale, "Button.Press", "AccelerateDecelerate", null, currentScale, 1, null);
        var tempDescriptor = TransitionDescriptorFactory.Single("__temp.Release", tempStep);
        AnimationBootstrap.Service?.Play(target, tempDescriptor, GetConflictPolicy(c));
    }

    private static string? Infer(Control c, string state)
    {
        var scope = GetScope(c) ?? "Button";
        return $"{scope}.{state}";
    }
}
