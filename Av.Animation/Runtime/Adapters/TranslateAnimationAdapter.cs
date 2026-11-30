using System;
using Avalonia.Controls;
using Avalonia.Media;
using Av.Animation.Core.Model;
using Av.Animation.Core.Parser;

namespace Av.Animation.Runtime.Adapters;

// Handles TranslateX / TranslateY via RenderTransform (TranslateTransform)
/// <summary>平移适配器（<see cref="TransitionKind.TranslateX"/> / <see cref="TransitionKind.TranslateY"/>）：值单位为<b>像素</b>，写到 RenderTransform 上的 <c>TranslateTransform.X/Y</c>；找不到时会自动创建。
/// 轴向直接取自步骤种类（运行器经 <see cref="IStepAwareAnimationAdapter.ApplyWithStep"/> 把步骤传进来），
/// <b>不再把"当前轴"记在控件资源上</b>——同一控件上并发的 X/Y 步骤因此不会互相覆盖。</summary>
public sealed class TranslateAnimationAdapter : IAnimationAdapter, IStepAwareAnimationAdapter
{
    /// <summary>处理 <see cref="TransitionKind.TranslateX"/> 与 <see cref="TransitionKind.TranslateY"/>（目标须为 <c>Control</c>）；不处理整体平移 <see cref="TransitionKind.Translate"/>。</summary>
    public bool CanHandle(TransitionKind kind, object target)
        => (kind == TransitionKind.TranslateX || kind == TransitionKind.TranslateY) && target is Control;

    /// <summary>恒为 <c>false</c>：X/Y 按轴分别处理，不是同一帧内的同步多通道插值。</summary>
    public bool SupportsMultiChannel => false; // treat X/Y independently
    /// <summary>固定返回 1（一次只动一个轴）。</summary>
    public int ChannelCount(object target, TransitionStep step) =>1;
    /// <summary>返回长度为 1 的数组，唯一元素即 <c>Capture</c> 的结果（当前 X，仅作代表值）。</summary>
    public double[] CaptureChannels(object target, TransitionStep step) => new[] { Capture(target) };
    /// <summary>取 <c>values[0]</c> 转给单通道 <c>Apply</c>（两个轴一起赋值）；空数组时什么都不做。</summary>
    public void ApplyChannels(object target, double[] values) { if (values.Length >0) Apply(target, values[0]); }

    /// <summary>返回当前 <c>TranslateTransform.X</c> 作为代表值（目标不是 <c>Control</c> 或无平移变换时为 <c>0</c>）。Y 轴的真实起点由 <c>ResolveRange</c> 按轴单独读取。</summary>
    public double Capture(object target)
    {
        if (target is not Control c) return 0;
        var tt = FindTranslate(c);
        return tt?.X ??0; // capture X as representative
    }

    /// <summary><b>无步骤上下文</b>时的回退：两个轴同时赋同一个值。运行器不会走这里——它优先调 <see cref="ApplyWithStep"/>。
    /// 找不到平移变换时会自动创建（已有其他变换则包进 <c>TransformGroup</c>）；目标不是 <c>Control</c> 时静默忽略。</summary>
    public void Apply(object target, double value)
    {
        if (target is not Control c) return;
        var tt = FindTranslate(c) ?? EnsureTranslate(c);
        tt.X = value; tt.Y = value;
    }

    /// <summary>按 <paramref name="step"/> 的种类只写对应轴（<see cref="TransitionKind.TranslateY"/> → <c>Y</c>，其余按 X 处理）；
    /// 找不到平移变换时会自动创建；目标不是 <c>Control</c> 时静默忽略。值单位为像素，不做钳制。</summary>
    public void ApplyWithStep(object target, double value, TransitionStep step)
    {
        if (target is not Control c) return;
        var tt = FindTranslate(c) ?? EnsureTranslate(c);
        if (step.Kind == TransitionKind.TranslateY) tt.Y = value;
        else tt.X = value;
    }

    /// <summary>起点按轴取当前偏移（TranslateY 步骤取 <c>Y</c>，否则取 <c>X</c>，单位像素）；终点按优先级解算：<c>step.ValueKey</c> 为 <c>expr(...)</c> 时求值（失败记 Expression 警告），否则当资源键；
    /// 未给 ValueKey 时按 <c>DurationKey</c> 末段与轴推断 <c>Av.Double.{scope}.{Press|Hover|Release}Translate{X|Y}</c>（scope 取首段）。
    /// <b>本适配器不参与兜底策略</b>，终值默认为 <c>0</c>（回到原位）；给了键却找不到资源时记 MissingResource 警告。
    /// 目标不是 <c>Control</c> 时直接返回 <c>(0,0)</c>。</summary>
    /// <remarks><b>副作用</b>：确保目标上已存在 <c>TranslateTransform</c>。轴向不落任何控件状态，由步骤种类决定。</remarks>
    public (double from, double to) ResolveRange(object target, TransitionStep step, IServiceProvider services)
    {
        if (target is not Control c) return (0,0);
        var tt = FindTranslate(c) ?? EnsureTranslate(c);
        double from = step.Kind == TransitionKind.TranslateY ? tt.Y : tt.X;
        double to =0;
        string? resourceKey = null;
        var parts = step.DurationKey.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length >=2)
        {
            var scope = parts[0]; var state = parts[^1];
            if (state.Equals("Press", StringComparison.OrdinalIgnoreCase))
                resourceKey = step.Kind == TransitionKind.TranslateX ? $"Av.Double.{scope}.PressTranslateX" : $"Av.Double.{scope}.PressTranslateY";
            else if (state.Equals("Hover", StringComparison.OrdinalIgnoreCase))
                resourceKey = step.Kind == TransitionKind.TranslateX ? $"Av.Double.{scope}.HoverTranslateX" : $"Av.Double.{scope}.HoverTranslateY";
            else if (state.Equals("Release", StringComparison.OrdinalIgnoreCase))
                resourceKey = step.Kind == TransitionKind.TranslateX ? $"Av.Double.{scope}.ReleaseTranslateX" : $"Av.Double.{scope}.ReleaseTranslateY";
        }
        if (step.ValueKey != null)
        {
            if (step.ValueKey.StartsWith("expr(", StringComparison.OrdinalIgnoreCase) && step.ValueKey.EndsWith(')'))
            {
                var expr = step.ValueKey.Substring(5, step.ValueKey.Length -6);
                if (AnimationBootstrap.ExpressionResolver.TryEvaluate(c, expr, out var v)) return (from, v);
                else if (AnimationBootstrap.Parser is { } parser)
                    parser.AddIssue(new ParseIssue("runtime", null, expr, $"Failed expression '{expr}'", IssueSeverity.Warning, IssueCategory.Expression));
            }
            else resourceKey = step.ValueKey;
        }
        if (resourceKey != null && AnimationBootstrap.ValueResolver.TryGetDouble(c, resourceKey, out var d)) to = d;
        else if (resourceKey != null && AnimationBootstrap.Parser is { } parser)
            parser.AddIssue(new ParseIssue("runtime", null, resourceKey, $"Missing translate resource '{resourceKey}'", IssueSeverity.Warning, IssueCategory.MissingResource));
        return (from, to);
    }

    private static TranslateTransform? FindTranslate(Control c)
    {
        if (c.RenderTransform is TranslateTransform tt) return tt;
        if (c.RenderTransform is TransformGroup g)
        {
            foreach (var child in g.Children)
                if (child is TranslateTransform ttc) return ttc;
        }
        return null;
    }

    private static TranslateTransform EnsureTranslate(Control c)
    {
        if (c.RenderTransform is TranslateTransform tt) return tt;
        if (c.RenderTransform is TransformGroup g)
        {
            var existing = FindTranslate(c);
            if (existing != null) return existing;
            var nt = new TranslateTransform();
            g.Children.Add(nt);
            return nt;
        }
        if (c.RenderTransform != null)
        {
            var group = new TransformGroup();
            group.Children.Add((Transform)c.RenderTransform);
            var nt = new TranslateTransform();
            group.Children.Add(nt);
            c.RenderTransform = group;
            return nt;
        }
        var tnew = new TranslateTransform();
        c.RenderTransform = tnew;
        return tnew;
    }
}
