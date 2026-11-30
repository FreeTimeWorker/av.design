using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Av.Animation.Core.Model;
using Av.Animation.Runtime.ValueDurations;
using Av.Animation.Core.Parser;

namespace Av.Animation.Runtime.Adapters;

/// <summary>整体缩放适配器：把同一个值同时写到 RenderTransform 上的 <c>ScaleTransform.ScaleX</c> 与 <c>ScaleY</c>。1 = 原始大小；找不到缩放变换时会自动创建（已有的其他变换会被包进 <c>TransformGroup</c> 保留）。</summary>
public sealed class ScaleAnimationAdapter : IAnimationAdapter
{
    /// <summary>仅处理 <see cref="TransitionKind.Scale"/> 且目标为 <c>Control</c>（即真正的"整体缩放"；单轴请用 <see cref="TransitionKind.ScaleX"/> / <see cref="TransitionKind.ScaleY"/> 对应的适配器）。</summary>
    public bool CanHandle(TransitionKind kind, object target) => kind == TransitionKind.Scale && target is Control;

    /// <summary>恒为 <c>false</c>：X/Y 由同一个标量驱动，无需多通道。</summary>
    public bool SupportsMultiChannel => false;
    /// <summary>固定返回 1。</summary>
    public int ChannelCount(object target, TransitionStep step) => 1;
    /// <summary>返回长度为 1 的数组，唯一元素即 <c>Capture</c> 的结果（当前 ScaleX）。</summary>
    public double[] CaptureChannels(object target, TransitionStep step) => new[] { Capture(target) };
    /// <summary>取 <c>values[0]</c> 转给单通道 <c>Apply</c>（X、Y 同时被设置）；空数组时什么都不做。</summary>
    public void ApplyChannels(object target, double[] values)
    {
        if (values.Length > 0) Apply(target, values[0]);
    }

    /// <summary>读取当前缩放值：先找 RenderTransform 上的 <c>ScaleTransform</c>，是 <c>TransformGroup</c> 时取其中第一个缩放变换，返回其 <c>ScaleX</c>；找不到（或目标不是 <c>Control</c>）返回 <c>1</c>。只读 X 轴，Y 轴被视作与 X 相同。</summary>
    public double Capture(object target)
    {
        var t = FindScaleTransform(target as Control);
        return t?.ScaleX ?? 1d;
    }

    /// <summary>把 <c>value</c> 同时写到 <c>ScaleX</c> 与 <c>ScaleY</c>。<b>副作用</b>：目标没有缩放变换时会新建一个并挂到 <c>RenderTransform</c>（已有其他变换则新建 <c>TransformGroup</c> 包住原变换再追加）；目标不是 <c>Control</c> 时静默忽略。值不做钳制，0 或负值会原样写入（负值即镜像翻转）。</summary>
    public void Apply(object target, double value)
    {
        if (target is not Control c) return;
        var transform = FindScaleTransform(c) ?? EnsureScaleTransform(c);
        transform.ScaleX = transform.ScaleY = value;
    }

    /// <summary>起点取当前缩放值（无变换时为 1）；终点按优先级解算：<c>step.ValueKey</c> 为 <c>expr(...)</c> 时求值（失败记 Expression 警告），否则当资源键；
    /// 未给 ValueKey 时按 <c>DurationKey</c> 末段推断——<c>Press</c>/<c>Hover</c>/<c>Release</c> 分别对应 <c>Av.Double.{scope}.{PressScale|HoverScale|ReleaseScale}</c>（scope 取首段）。
    /// 都没命中时使用兜底值 <c>FallbackPolicy.GetDefault(Scale)</c>（=1，回到原始大小）；给了键却找不到资源时记 MissingResource 警告。</summary>
    public (double from, double to) ResolveRange(object target, TransitionStep step, System.IServiceProvider services)
    {
        double from = Capture(target);
        double to = AnimationBootstrap.FallbackPolicy.GetDefault(TransitionKind.Scale, null);
        if (target is Control c)
        {
            string? resourceKey = null;
            var parts = step.DurationKey.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length >= 2)
            {
                var scope = parts[0];
                var state = parts[^1];
                if (state.Equals("Press", StringComparison.OrdinalIgnoreCase))
                    resourceKey = $"Av.Double.{scope}.PressScale";
                else if (state.Equals("Hover", StringComparison.OrdinalIgnoreCase))
                    resourceKey = $"Av.Double.{scope}.HoverScale";
                else if (state.Equals("Release", StringComparison.OrdinalIgnoreCase))
                    resourceKey = $"Av.Double.{scope}.ReleaseScale"; // optional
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
                parser.AddIssue(new ParseIssue("runtime", null, resourceKey, $"Missing scale resource '{resourceKey}'", IssueSeverity.Warning, IssueCategory.MissingResource));
            }
        }
        return (from, to);
    }

    private static ScaleTransform? FindScaleTransform(Control? control)
    {
        if (control?.RenderTransform is ScaleTransform st) return st;
        if (control?.RenderTransform is TransformGroup g)
            return g.Children.OfType<ScaleTransform>().FirstOrDefault();
        return null;
    }

    private static ScaleTransform EnsureScaleTransform(Control c)
    {
        if (c.RenderTransform is ScaleTransform st) return st;
        if (c.RenderTransform is TransformGroup g)
        {
            var existing = g.Children.OfType<ScaleTransform>().FirstOrDefault();
            if (existing != null) return existing;
            st = new ScaleTransform(1, 1);
            g.Children.Add(st);
            return st;
        }
        else if (c.RenderTransform != null)
        {
            var group = new TransformGroup();
            group.Children.Add((Transform)c.RenderTransform);
            var stNew = new ScaleTransform(1, 1);
            group.Children.Add(stNew);
            c.RenderTransform = group;
            return stNew;
        }
        else
        {
            var stNew = new ScaleTransform(1, 1);
            c.RenderTransform = stNew;
            return stNew;
        }
    }
}
