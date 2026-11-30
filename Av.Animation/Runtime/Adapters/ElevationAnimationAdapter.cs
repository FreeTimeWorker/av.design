using System;
using Avalonia.Controls;
using Av.Animation.Core.Model;
using Av.Animation.Core.Parser;

namespace Av.Animation.Runtime.Adapters;

/// <summary>高程应用者：把"高程层级"落到具体视觉（阴影 / 描边 / 发光等）。替换 <c>AnimationBootstrap.ElevationApplier</c> 即可让高程动画产生真实效果；
/// 默认实现只把值原样记在控件资源里，本身<b>不渲染任何东西</b>。</summary>
public interface IElevationApplier
{
    /// <summary>记录 / 应用目标控件的高程层级。适配器每帧调用一次（UI 线程），实现应幂等且不得抛异常；层级是无量纲值（不是像素），可以为负。</summary>
    void SetLevel(Control control, double level);
    /// <summary>读取控件当前高程层级，作为下一次高程动画的起点。从未设置过时返回 <c>0</c>；不得抛异常。</summary>
    double GetLevel(Control control);
}

/// <summary>默认高程应用者：把层级存进 <c>Control.Resources["__ElevationLevel"]</c>，<b>不产生任何视觉变化</b>，
/// 仅保证同一控件上的高程动画有可读写的状态。需要真实阴影请经 <c>AnimationBootstrap.ConfigureProviders</c> 替换为自定义实现。</summary>
public sealed class DefaultElevationApplier : IElevationApplier
{
    private const string AttachedKey = "__ElevationLevel";
    /// <summary>把层级写入控件资源键 <c>"__ElevationLevel"</c>（覆盖旧值）。用资源字典而非附加属性，因此不参与样式与绑定。</summary>
    public void SetLevel(Control control, double level) => control.Resources[AttachedKey] = level;
    /// <summary>读取控件资源键 <c>"__ElevationLevel"</c>；缺失或值不是 <c>double</c>（如被其他实现存成了别的类型）时返回 <c>0</c>。</summary>
    public double GetLevel(Control control)
    {
        if (control.Resources.TryGetValue(AttachedKey, out var v) && v is double d) return d;
        return 0d;
    }
}

// Elevation adapter using IElevationApplier + ValueResolver for Press / Hover states.
/// <summary>高程（阴影层级）适配器（<see cref="TransitionKind.Elevation"/>）：不直接操作视觉属性，而是把值交给 <c>AnimationBootstrap.ElevationApplier</c> 落地。
/// 值是无量纲的"层级"，是否真的能看到阴影取决于替换的应用者实现（默认实现不渲染，见 <see cref="DefaultElevationApplier"/>）。</summary>
public sealed class ElevationAnimationAdapter : IAnimationAdapter
{
    /// <summary>仅处理 <see cref="TransitionKind.Elevation"/> 且目标为 <c>Control</c>。</summary>
    public bool CanHandle(TransitionKind kind, object target) => kind == TransitionKind.Elevation && target is Control;

    /// <summary>恒为 <c>false</c>：高程是单一标量。</summary>
    public bool SupportsMultiChannel => false;
    /// <summary>固定返回 1。</summary>
    public int ChannelCount(object target, TransitionStep step) =>1;
    /// <summary>返回长度为 1 的数组，唯一元素即 <c>Capture</c> 的结果（当前层级）。</summary>
    public double[] CaptureChannels(object target, TransitionStep step) => new[] { Capture(target) };
    /// <summary>取 <c>values[0]</c> 转给单通道 <c>Apply</c>；空数组时什么都不做。</summary>
    public void ApplyChannels(object target, double[] values) { if (values.Length>0) Apply(target, values[0]); }

    /// <summary>从 <c>ElevationApplier.GetLevel</c> 取当前层级；目标不是 <c>Control</c> 时返回兜底值 <c>FallbackPolicy.GetDefault(Elevation)</c>（=0）。</summary>
    public double Capture(object target)
    {
        if (target is Control c) return AnimationBootstrap.ElevationApplier.GetLevel(c);
        return AnimationBootstrap.FallbackPolicy.GetDefault(TransitionKind.Elevation, null);
    }

    /// <summary>调 <c>ElevationApplier.SetLevel</c> 写入层级（默认实现只是记在控件资源里）；目标不是 <c>Control</c> 时静默忽略。值不做钳制、也不做整数吸附。</summary>
    public void Apply(object target, double value)
    {
        if (target is Control c)
        {
            AnimationBootstrap.ElevationApplier.SetLevel(c, value);
        }
    }

    /// <summary>起点取当前层级；终点按优先级解算：<c>step.ValueKey</c> 为 <c>expr(...)</c> 时求值（失败记 Expression 警告），否则当资源键；
    /// 未给 ValueKey 时按 <c>DurationKey</c> 末段推断 <c>Av.Double.{scope}.{Press|Hover|Release}Elevation</c>（scope 取首段）。
    /// 找不到资源时记 MissingResource 警告，并且<b>若键里含 "Press" 则临时把终值兜底为 <c>from + 2</c></b>（保证按下有反馈），其余情况终值 = 起点（即不动）。</summary>
    public (double from, double to) ResolveRange(object target, TransitionStep step, IServiceProvider services)
    {
        double from = Capture(target);
        double to = from;
        if (target is Control c)
        {
            string? resourceKey = null;
            var parts = step.DurationKey.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length >= 2)
            {
                var scope = parts[0];
                var state = parts[^1];
                if (state.Equals("Press", StringComparison.OrdinalIgnoreCase))
                    resourceKey = $"Av.Double.{scope}.PressElevation";
                else if (state.Equals("Hover", StringComparison.OrdinalIgnoreCase))
                    resourceKey = $"Av.Double.{scope}.HoverElevation";
                else if (state.Equals("Release", StringComparison.OrdinalIgnoreCase))
                    resourceKey = $"Av.Double.{scope}.ReleaseElevation";
            }
            if (step.ValueKey != null)
            {
                if (step.ValueKey.StartsWith("expr(", StringComparison.OrdinalIgnoreCase) && step.ValueKey.EndsWith(')'))
                {
                    var expr = step.ValueKey.Substring(5, step.ValueKey.Length - 6);
                    if (AnimationBootstrap.ExpressionResolver.TryEvaluate(c, expr, out var v))
                        return (from, v);
                    else if (AnimationBootstrap.Parser is { } parser)
                        parser.AddIssue(new ParseIssue("runtime", null, expr, $"Failed expression '{expr}'", IssueSeverity.Warning, IssueCategory.Expression));
                }
                else resourceKey = step.ValueKey;
            }
            if (resourceKey != null && AnimationBootstrap.ValueResolver.TryGetDouble(c, resourceKey, out var d))
                to = d;
            else if (resourceKey != null && AnimationBootstrap.Parser is { } parser)
            {
                parser.AddIssue(new ParseIssue("runtime", null, resourceKey, $"Missing elevation resource '{resourceKey}'", IssueSeverity.Warning, IssueCategory.MissingResource));
                if (resourceKey.Contains("Press", StringComparison.OrdinalIgnoreCase))
                    to = from + 2; // minor fallback increase
            }
        }
        return (from, to);
    }
}
