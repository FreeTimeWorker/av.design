using System;
using Avalonia.Controls;
using Av.Animation.Core.Model;
using Av.Animation.Runtime.ValueDurations;
using Av.Animation.Core.Parser;

namespace Av.Animation.Runtime.Adapters;

/// <summary>透明度适配器：把进度写成 <c>Control.Opacity</c>。值语义是 0~1 的<b>绝对</b>透明度（0 全透明、1 不透明），实现不做钳制。</summary>
public sealed class OpacityAnimationAdapter : IAnimationAdapter
{
    /// <summary>仅处理 <see cref="TransitionKind.Opacity"/> 且目标为 <c>Control</c>；落点为 <c>Control.Opacity</c>。</summary>
    public bool CanHandle(TransitionKind kind, object target) => kind == TransitionKind.Opacity && target is Control;

    /// <summary>恒为 <c>false</c>：透明度是单一标量，无需多通道。</summary>
    public bool SupportsMultiChannel => false;
    /// <summary>固定返回 1（透明度只有一个通道）。</summary>
    public int ChannelCount(object target, TransitionStep step) => 1;
    /// <summary>返回长度为 1 的数组，唯一元素即 <c>Capture</c> 的结果，供运行器的通道路径读取。</summary>
    public double[] CaptureChannels(object target, TransitionStep step) => new[] { Capture(target) };
    /// <summary>取 <c>values[0]</c> 转给单通道 <c>Apply</c>；空数组时什么都不做。</summary>
    public void ApplyChannels(object target, double[] values) { if (values.Length > 0) Apply(target, values[0]); }

    /// <summary>读取当前 <c>Control.Opacity</c> 作为起点；目标不是 <c>Control</c> 时返回 <c>1</c>（不透明，即无效果的中性值）。</summary>
    public double Capture(object target) => target is Control c ? c.Opacity : 1d;

    /// <summary>直接赋值 <c>Control.Opacity</c>；目标不是 <c>Control</c> 时静默忽略。值不做钳制，越界值会原样写入属性。</summary>
    public void Apply(object target, double value)
    {
        if (target is Control c) c.Opacity = value;
    }

    /// <summary>起点取当前透明度；终点按优先级解算：<c>step.ValueKey</c> 形如 <c>expr(...)</c> 时求值（失败记 Expression 警告），否则把它当资源键；
    /// 未给 ValueKey 时按 <c>DurationKey</c> 推断——末段为 <c>Hover</c> 则用资源键 <c>Av.Double.{scope}.HoverOpacity</c>（scope 取 DurationKey 首段）。
    /// 都没命中时使用兜底值 <c>FallbackPolicy.GetDefault(Opacity)</c>（=1），并在"给了键却找不到资源"时记一条 MissingResource 警告。</summary>
    public (double from, double to) ResolveRange(object target, TransitionStep step, IServiceProvider services)
    {
        double from = Capture(target);
        double to = AnimationBootstrap.FallbackPolicy.GetDefault(TransitionKind.Opacity, null); // default fallback
        if (target is Control c)
        {
            string? resourceKey = null;
            var parts = step.DurationKey.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length >= 2)
            {
                var scope = parts[0];
                var state = parts[^1];
                if (state.Equals("Hover", StringComparison.OrdinalIgnoreCase))
                    resourceKey = $"Av.Double.{scope}.HoverOpacity";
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
                parser.AddIssue(new ParseIssue("runtime", null, resourceKey, $"Missing opacity resource '{resourceKey}'", IssueSeverity.Warning, IssueCategory.MissingResource));
        }
        return (from, to);
    }
}
