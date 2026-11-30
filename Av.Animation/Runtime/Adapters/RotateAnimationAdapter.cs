using System;
using Avalonia.Controls;
using Avalonia.Media;
using Av.Animation.Core.Model;
using Av.Animation.Core.Parser;

namespace Av.Animation.Runtime.Adapters;

// Rotate around Z using a RotateTransform; value in degrees
/// <summary>绕 Z 轴旋转适配器（<see cref="TransitionKind.Rotate"/>）：值单位为<b>度</b>（正数顺时针，标准数学正方向由渲染坐标系决定），写到 RenderTransform 上的 <c>RotateTransform.Angle</c>；找不到时会自动创建（已有其他变换会被包进 <c>TransformGroup</c> 保留）。</summary>
public sealed class RotateAnimationAdapter : IAnimationAdapter
{
 /// <summary>仅处理 <see cref="TransitionKind.Rotate"/> 且目标为 <c>Control</c>。</summary>
 public bool CanHandle(TransitionKind kind, object target) => kind == TransitionKind.Rotate && target is Control;

 /// <summary>恒为 <c>false</c>：旋转是单一标量（Z 轴角度）。</summary>
 public bool SupportsMultiChannel => false;
 /// <summary>固定返回 1。</summary>
 public int ChannelCount(object target, TransitionStep step) =>1;
 /// <summary>返回长度为 1 的数组，唯一元素即 <c>Capture</c> 的结果（当前角度）。</summary>
 public double[] CaptureChannels(object target, TransitionStep step) => new[] { Capture(target) };
 /// <summary>取 <c>values[0]</c> 转给单通道 <c>Apply</c>；空数组时什么都不做。</summary>
 public void ApplyChannels(object target, double[] values) { if (values.Length >0) Apply(target, values[0]); }

 /// <summary>返回当前旋转角度（度）；目标不是 <c>Control</c> 或没有旋转变换时返回 <c>0</c>。</summary>
 public double Capture(object target)
 {
 var c = target as Control; if (c == null) return 0;
 var rt = FindRotate(c); return rt?.Angle ??0;
 }

 /// <summary>把角度（度）写入 <c>RotateTransform.Angle</c>；找不到旋转变换时会自动创建；目标不是 <c>Control</c> 时静默忽略。值不做钳制，可取负值或超过 360。</summary>
 public void Apply(object target, double value)
 {
 var c = target as Control; if (c == null) return;
 var rt = FindRotate(c) ?? EnsureRotate(c);
 rt.Angle = value;
 }

 /// <summary>起点取当前角度（度）；终点按优先级解算：<c>step.ValueKey</c> 为 <c>expr(...)</c> 时求值（失败记 Expression 警告），否则当资源键；
 /// 未给 ValueKey 时按 <c>DurationKey</c> 末段推断 <c>Av.Double.{scope}.{Press|Hover|Release}Rotate</c>（scope 取首段）。
 /// <b>本适配器不参与兜底策略</b>，终值默认为 <c>0</c>（转回正位）；给了键却找不到资源时记 MissingResource 警告。</summary>
 public (double from, double to) ResolveRange(object target, TransitionStep step, IServiceProvider services)
 {
 double from = Capture(target); double to =0;
 var c = target as Control;
 if (c != null)
 {
 string? resourceKey = null;
 var parts = step.DurationKey.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
 if (parts.Length >=2)
 {
 var scope = parts[0]; var state = parts[^1];
 if (state.Equals("Press", StringComparison.OrdinalIgnoreCase)) resourceKey = $"Av.Double.{scope}.PressRotate";
 else if (state.Equals("Hover", StringComparison.OrdinalIgnoreCase)) resourceKey = $"Av.Double.{scope}.HoverRotate";
 else if (state.Equals("Release", StringComparison.OrdinalIgnoreCase)) resourceKey = $"Av.Double.{scope}.ReleaseRotate";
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
 parser.AddIssue(new ParseIssue("runtime", null, resourceKey, $"Missing rotate resource '{resourceKey}'", IssueSeverity.Warning, IssueCategory.MissingResource));
 }
 return (from, to);
 }

 private static RotateTransform? FindRotate(Control c)
 {
 if (c.RenderTransform is RotateTransform rt) return rt;
 if (c.RenderTransform is TransformGroup g)
 {
 foreach (var child in g.Children)
 if (child is RotateTransform rtc) return rtc;
 }
 return null;
 }
 private static RotateTransform EnsureRotate(Control c)
 {
 if (c.RenderTransform is RotateTransform rt) return rt;
 if (c.RenderTransform is TransformGroup g)
 {
 var existing = FindRotate(c);
 if (existing != null) return existing;
 var nt = new RotateTransform();
 g.Children.Add(nt);
 return nt;
 }
 if (c.RenderTransform != null)
 {
 var group = new TransformGroup();
 group.Children.Add((Transform)c.RenderTransform);
 var nt = new RotateTransform();
 group.Children.Add(nt);
 c.RenderTransform = group;
 return nt;
 }
 var tnew = new RotateTransform();
 c.RenderTransform = tnew;
 return tnew;
 }
}
