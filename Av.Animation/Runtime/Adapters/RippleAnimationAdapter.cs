using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Av.Animation.Core.Model;
using Av.Animation.Core.Parser;
using Av.Animation.Runtime.ValueDurations;
using Av.Animation.Behaviors; // added for TransitionBehavior

namespace Av.Animation.Runtime.Adapters;

/// <summary>水波纹适配器（<see cref="TransitionKind.Ripple"/>）：把值当 0~1 <b>进度</b>（不是属性值），在目标控件内容之上叠一个 <c>Canvas</c> 和一个 <c>Ellipse</c>，
/// 随进度放大并淡出，进度到 1 时移除椭圆。填充色取资源 <c>Av.Color.{Scope}.RippleFill</c>（Scope 来自 <c>TransitionBehavior.Scope</c>，缺省 <c>"Button"</c>），取不到时用白色 0.35 透明。</summary>
public sealed class RippleAnimationAdapter : IAnimationAdapter
{
 /// <summary>仅处理 <see cref="TransitionKind.Ripple"/> 且目标为 <c>Control</c>。</summary>
 public bool CanHandle(TransitionKind kind, object target) => kind == TransitionKind.Ripple && target is Control;
 /// <summary>恒为 <c>false</c>：水波纹没有可插值的属性通道，只用单一进度驱动视觉效果。</summary>
 public bool SupportsMultiChannel => false;
 /// <summary>固定返回 1（进度通道）。</summary>
 public int ChannelCount(object target, TransitionStep step) =>1;
 /// <summary>返回长度为 1 的数组，唯一元素即 <c>Capture</c> 的结果（恒为 <c>0</c>）。</summary>
 public double[] CaptureChannels(object target, TransitionStep step) => new[] { Capture(target) };
 /// <summary>取 <c>values[0]</c> 转给单通道 <c>Apply</c>；空数组时什么都不做。</summary>
 public void ApplyChannels(object target, double[] values) { if (values.Length >0) Apply(target, values[0]); }
 /// <summary>恒返回 <c>0</c>——水波纹没有"当前值"，它是纯视觉特效，值语义是进度。</summary>
 public double Capture(object target) =>0;
 /// <summary>恒返回 <c>(0, 1)</c>：值语义是进度而非属性区间，因此不做任何资源解析。</summary>
 public (double from, double to) ResolveRange(object target, TransitionStep step, IServiceProvider services) => (0,1);

 /// <summary>把 <c>value</c> 当进度（夹到 0~1）绘制一帧波纹：复用宿主中 Tag 为 <c>"__ripple_elem"</c> 的 <c>Ellipse</c>，半径 = max(控件宽, 高) × 进度、在 Canvas 中居中，不透明度 = 填充色不透明度 × (1 − 进度)，进度 ≥ 1 时把椭圆移出宿主。</summary>
 /// <remarks><b>副作用</b>：会改动目标的可视树——目标是 <c>Panel</c> 时直接在其中加 Canvas；是 <c>ContentControl</c> 且内容为控件时，若内容是 <c>Grid</c> 就加进该 Grid，否则把内容包进新建的 <c>Grid</c>（并重设 <c>Content</c>）再放入 Canvas（Tag 为 <c>"__ripple_canvas"</c>，不可命中测试）。
 /// 宿主不可用（既不是 Panel/ContentControl，或内容不是已挂载的控件）时记一条 Info 级 Adapter 问题并跳过本帧，不抛异常。</remarks>
 public void Apply(object target, double value)
 {
 if (target is not Control c) return;
 var host = EnsureOverlayHost(c);
 if (host == null)
 {
 AnimationBootstrap.Parser?.AddIssue(new ParseIssue("ripple", null, c.ToString() ?? "control", "Ripple overlay host unavailable", IssueSeverity.Info, IssueCategory.Adapter));
 return;
 }
 var ellipse = GetOrCreateRippleEllipse(host, c);
 // Update fill from resource each frame if exists
 var fillBrush = ResolveRippleFill(c) ?? new SolidColorBrush(Colors.White) { Opacity =0.35 };
 ellipse.Fill = fillBrush;
 double t = Math.Clamp(value,0,1);
 ellipse.Opacity = (fillBrush is SolidColorBrush sb ? sb.Opacity :0.35) * (1 - t);
 double targetSize = Math.Max(c.Bounds.Width, c.Bounds.Height);
 double size = targetSize * t;
 ellipse.Width = ellipse.Height = size;
 Canvas.SetLeft(ellipse, (c.Bounds.Width - size) /2);
 Canvas.SetTop(ellipse, (c.Bounds.Height - size) /2);
 if (t >=1)
 host.Children.Remove(ellipse);
 }

 private static IBrush? ResolveRippleFill(Control c)
 {
 // Determine scope from DurationKey pattern or attached Scope="Button"; fallback white
 var scope = TransitionBehavior.GetScope(c) ?? "Button";
 var key = $"Av.Color.{scope}.RippleFill";
 if (c.TryFindResource(key, out var obj))
 {
 switch (obj)
 {
 case Color col: return new SolidColorBrush(col) { Opacity =0.35 };
 case ISolidColorBrush scb: return scb;
 case string s when AnimationBootstrap.ValueResolver is IValueResolver vr && vr.TryGetColor(c, key, out var parsed):
 return new SolidColorBrush(parsed) { Opacity =0.35 };
 }
 }
 return null;
 }

 private static Panel? EnsureOverlayHost(Control c)
 {
 if (c is Panel p) return p;
 if (c is ContentControl cc)
 {
 if (cc.Content is Control child && child.Parent == cc)
 {
 if (child is Grid g)
 {
 var canvas = g.Children.OfType<Canvas>().FirstOrDefault(x => x.Tag as string == "__ripple_canvas");
 if (canvas == null)
 {
 canvas = new Canvas { IsHitTestVisible = false, Tag = "__ripple_canvas" };
 g.Children.Add(canvas);
 }
 return canvas;
 }
 else
 {
 var grid = new Grid();
 cc.Content = null;
 grid.Children.Add(child);
 var canvas = new Canvas { IsHitTestVisible = false, Tag = "__ripple_canvas" };
 grid.Children.Add(canvas);
 cc.Content = grid;
 return canvas;
 }
 }
 }
 return null;
 }

 private static Ellipse GetOrCreateRippleEllipse(Panel host, Control context)
 {
 foreach (var child in host.Children)
 if (child is Ellipse e && e.Tag as string == "__ripple_elem") return e;
 var ellipse = new Ellipse
 {
 StrokeThickness =0,
 Tag = "__ripple_elem",
 IsHitTestVisible = false
 };
 host.Children.Add(ellipse);
 return ellipse;
 }
}
