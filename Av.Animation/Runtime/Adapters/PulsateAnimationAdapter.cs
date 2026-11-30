using System;
using Avalonia.Controls;
using Av.Animation.Core.Model;
using Av.Animation.Core.Parser;

namespace Av.Animation.Runtime.Adapters;

/// <summary>脉冲（呼吸 / 加载态）适配器（<see cref="TransitionKind.Pulsate"/>）：直接改 <c>Control.Opacity</c>，在"低透明度 ↔ 高透明度"之间来回，
/// 配合步骤的 <c>RepeatCount = -1</c>（无限）即可做出循环呼吸效果。</summary>
public sealed class PulsateAnimationAdapter : IAnimationAdapter
{
 /// <summary>仅处理 <see cref="TransitionKind.Pulsate"/> 且目标为 <c>Control</c>。</summary>
 public bool CanHandle(TransitionKind kind, object target) => kind == TransitionKind.Pulsate && target is Control;
 /// <summary>恒为 <c>false</c>：只有一个透明度标量。</summary>
 public bool SupportsMultiChannel => false;
 /// <summary>固定返回 1。</summary>
 public int ChannelCount(object target, TransitionStep step) =>1;
 /// <summary>返回长度为 1 的数组，唯一元素即 <c>Capture</c> 的结果（当前透明度）。</summary>
 public double[] CaptureChannels(object target, TransitionStep step) => new[] { Capture(target) };
 /// <summary>取 <c>values[0]</c> 转给单通道 <c>Apply</c>；空数组时什么都不做。</summary>
 public void ApplyChannels(object target, double[] values) { if (values.Length >0) Apply(target, values[0]); }

 /// <summary>返回当前 <c>Control.Opacity</c>；目标不是 <c>Control</c> 时为 <c>1</c>。
 /// 注意：<c>ResolveRange</c> 并不使用本值作为起点（脉冲的起点默认取 1.0），它只在运行器需要统一口径时被调用。</summary>
 public double Capture(object target) => target is Control c ? c.Opacity :1;

 /// <summary>起点 = <c>step.ExplicitFrom ?? 1.0</c>（<b>不读当前透明度</b>）；终点 = <c>step.ExplicitTo ??</c> 低透明度资源值。
 /// 低透明度资源键按 <c>DurationKey</c> 首段（键形如 <c>{scope}.{state}</c> 时）推断为 <c>Av.Double.{scope}.LoadingPulsateOpacityLow</c>，
 /// 取不到时回落到 <c>Av.Double.Button.LoadingPulsateOpacityLow</c>，仍取不到则兜底 <c>0.4</c>。目标不是 <c>Control</c> 时返回 <c>(1,1)</c>。</summary>
 public (double from, double to) ResolveRange(object target, TransitionStep step, IServiceProvider services)
 {
 if (target is not Control c) return (1,1);
 double from = step.ExplicitFrom ??1.0;
 double to = step.ExplicitTo ?? ResolveLowOpacity(c, step);
 return (from, to);
 }

 /// <summary>低透明度取值：先按 <c>DurationKey</c> 作用域（首段）找 <c>Av.Double.{scope}.LoadingPulsateOpacityLow</c>，
 /// 再回落到 Button 通用键，最后兜底 <c>0.4</c>。</summary>
 private static double ResolveLowOpacity(Control c, TransitionStep step)
 {
 var scope = ExtractScope(step.DurationKey);
 if (scope != null && TryGetOpacity(c, $"Av.Double.{scope}.LoadingPulsateOpacityLow", out var scoped))
 {
 return scoped;
 }
 if (TryGetOpacity(c, "Av.Double.Button.LoadingPulsateOpacityLow", out var fallback)) return fallback;
 return 0.4; // fallback
 }

 /// <summary>取 <c>DurationKey</c> 的作用域段：键形如 <c>Button.Press</c>（含 <c>.</c>）时返回首段，否则返回 <c>null</c>
 ///（尺寸类时长键如 <c>SM</c>/<c>XS</c> 不是作用域，不做推断）。</summary>
 private static string? ExtractScope(string durationKey)
 {
 var parts = durationKey.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
 return parts.Length >= 2 ? parts[0] : null;
 }

 private static bool TryGetOpacity(Control c, string key, out double value)
 {
 value = 0;
 if (!c.TryFindResource(key, out var v)) return false;
 if (v is double d) { value = d; return true; }
 if (v is string s && double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var parsed))
 {
 value = parsed; return true;
 }
 return false;
 }

 /// <summary>直接赋值 <c>Control.Opacity</c>；值为 <c>NaN</c> 时<b>忽略本帧</b>（避免把属性写坏）；目标不是 <c>Control</c> 时静默忽略。值不做钳制。</summary>
 public void Apply(object target, double value)
 {
 if (target is not Control c) return;
 if (double.IsNaN(value)) return;
 c.Opacity = value;
 }
}
