using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Media;
using Av.Animation.Core.Model;
using Av.Animation.Core.Parser;

namespace Av.Animation.Runtime.Adapters;

// Adapter handling ScaleX / ScaleY independently (multi-channel scale E1)
/// <summary>单轴缩放适配器（<see cref="TransitionKind.ScaleX"/> / <see cref="TransitionKind.ScaleY"/>）：每个步骤只改一个轴。
/// 轴向直接取自步骤种类（运行器经 <see cref="IStepAwareAnimationAdapter.ApplyWithStep"/> 把步骤传进来），
/// <b>不再把"当前轴"记在控件资源上</b>——同一控件上并发的 X/Y 步骤因此不会互相覆盖。</summary>
public sealed class ScaleXYAnimationAdapter : IAnimationAdapter, IStepAwareAnimationAdapter
{
    /// <summary>处理 <see cref="TransitionKind.ScaleX"/> 与 <see cref="TransitionKind.ScaleY"/>（目标须为 <c>Control</c>）。</summary>
    public bool CanHandle(TransitionKind kind, object target)
        => (kind == TransitionKind.ScaleX || kind == TransitionKind.ScaleY) && target is Control;

    /// <summary>恒为 <c>false</c>：X/Y 是"先后独立"而非同一帧内的同步多通道插值。</summary>
    public bool SupportsMultiChannel => false; // independent axis, not simultaneous multi-channel interpolation yet

    /// <summary>固定返回 1（一次只动一个轴）。</summary>
    public int ChannelCount(object target, TransitionStep step) => 1;

    /// <summary>返回长度为 1 的数组，唯一元素即 <c>Capture</c> 的结果（当前 ScaleX，仅作代表值）。</summary>
    public double[] CaptureChannels(object target, TransitionStep step) => new[] { Capture(target) };

    /// <summary>取 <c>values[0]</c> 转给单通道 <c>Apply</c>（两个轴一起赋值）；空数组时什么都不做。</summary>
    public void ApplyChannels(object target, double[] values) { if (values.Length > 0) Apply(target, values[0]); }

    /// <summary>返回当前 <c>ScaleX</c> 作为代表值（找不到 <c>ScaleTransform</c> 或目标不是 <c>Control</c> 时为 <c>1</c>）。Y 轴的真实起点由 <c>ResolveRange</c> 按轴单独读取。</summary>
    public double Capture(object target)
    {
        if (target is not Control c) return 1;
        var st = FindScaleTransform(c);
        if (st == null) return 1;
        return st.ScaleX; // treat capture as X; Y overridden in Apply when needed
    }

    /// <summary><b>无步骤上下文</b>时的回退：两个轴同时赋同一个值（等价于整体缩放）。运行器不会走这里——
    /// 它优先调 <see cref="ApplyWithStep"/>。找不到缩放变换时会自动创建；目标不是 <c>Control</c> 时静默忽略。</summary>
    public void Apply(object target, double value)
    {
        if (target is not Control c) return;
        var st = FindScaleTransform(c) ?? EnsureScaleTransform(c);
        st.ScaleX = value; st.ScaleY = value;
    }

    /// <summary>按 <paramref name="step"/> 的种类只写对应轴（<see cref="TransitionKind.ScaleY"/> → <c>ScaleY</c>，其余按 X 处理）；
    /// 找不到缩放变换时会自动创建；目标不是 <c>Control</c> 时静默忽略。值不做钳制。</summary>
    public void ApplyWithStep(object target, double value, TransitionStep step)
    {
        if (target is not Control c) return;
        var st = FindScaleTransform(c) ?? EnsureScaleTransform(c);
        if (step.Kind == TransitionKind.ScaleY) st.ScaleY = value;
        else st.ScaleX = value;
    }

    /// <summary>起点按轴取当前值（ScaleY 步骤取 <c>ScaleY</c>，否则取 <c>ScaleX</c>）；终点按优先级解算：<c>step.ValueKey</c> 为 <c>expr(...)</c> 时求值（失败记 Expression 警告），否则当资源键；
    /// 未给 ValueKey 时按 <c>DurationKey</c> 末段与轴推断 <c>Av.Double.{scope}.{Press|Hover|Release}Scale{X|Y}</c>（scope 取首段）。
    /// <b>本适配器不参与兜底策略</b>，终值默认为 <c>1</c>（回到原始大小）；给了键却找不到资源时记 MissingResource 警告。
    /// 目标不是 <c>Control</c> 时直接返回 <c>(1,1)</c>。</summary>
    /// <remarks><b>副作用</b>：确保目标上已存在 <c>ScaleTransform</c>（没有会就地创建）。轴向不落任何控件状态，由步骤种类决定。</remarks>
    public (double from, double to) ResolveRange(object target, TransitionStep step, IServiceProvider services)
    {
        if (target is not Control c)
            return (1,1);
        var st = FindScaleTransform(c) ?? EnsureScaleTransform(c);
        double from = step.Kind == TransitionKind.ScaleY ? st.ScaleY : st.ScaleX;
        double to = 1d;
        string? resourceKey = null;
        var parts = step.DurationKey.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length >= 2)
        {
            var scope = parts[0];
            var state = parts[^1];
            if (state.Equals("Press", StringComparison.OrdinalIgnoreCase))
                resourceKey = step.Kind == TransitionKind.ScaleX ? $"Av.Double.{scope}.PressScaleX" : $"Av.Double.{scope}.PressScaleY";
            else if (state.Equals("Hover", StringComparison.OrdinalIgnoreCase))
                resourceKey = step.Kind == TransitionKind.ScaleX ? $"Av.Double.{scope}.HoverScaleX" : $"Av.Double.{scope}.HoverScaleY";
            else if (state.Equals("Release", StringComparison.OrdinalIgnoreCase))
                resourceKey = step.Kind == TransitionKind.ScaleX ? $"Av.Double.{scope}.ReleaseScaleX" : $"Av.Double.{scope}.ReleaseScaleY";
        }
        if (step.ValueKey != null)
        {
            if (step.ValueKey.StartsWith("expr(", StringComparison.OrdinalIgnoreCase) && step.ValueKey.EndsWith(")"))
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
            parser.AddIssue(new ParseIssue("runtime", null, resourceKey, $"Missing scale axis resource '{resourceKey}'", IssueSeverity.Warning, IssueCategory.MissingResource));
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
            st = new ScaleTransform(1,1);
            g.Children.Add(st);
            return st;
        }
        else if (c.RenderTransform != null)
        {
            var group = new TransformGroup();
            group.Children.Add((Transform)c.RenderTransform);
            var stNew = new ScaleTransform(1,1);
            group.Children.Add(stNew);
            c.RenderTransform = group;
            return stNew;
        }
        else
        {
            var stNew = new ScaleTransform(1,1);
            c.RenderTransform = stNew;
            return stNew;
        }
    }
}
