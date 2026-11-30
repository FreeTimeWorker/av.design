using System;
using Avalonia;
using Avalonia.Controls;
using Av.Animation.Core.Model;

namespace Av.Animation.Runtime.Adapters;

// Margin adapter (4-channel: Left,Top,Right,Bottom)
/// <summary>外边距适配器（<see cref="TransitionKind.Margin"/>）：4 通道、单位<b>像素</b>，通道顺序为 Left、Top、Right、Bottom（即 <c>Thickness(左, 上, 右, 下)</c> 的构造顺序）。
/// 只走多通道路径：<c>Apply</c> 是空实现（外边距没有单通道语义）。</summary>
public sealed class MarginAnimationAdapter : IAnimationAdapter
{
    /// <summary>仅处理 <see cref="TransitionKind.Margin"/> 且目标为 <c>Control</c>；落点为 <c>Control.Margin</c>。</summary>
    public bool CanHandle(TransitionKind kind, object target) => kind == TransitionKind.Margin && target is Control;
    /// <summary>恒为 <c>true</c>：四个方向一次写入，必须走通道插值。</summary>
    public bool SupportsMultiChannel => true;
    /// <summary>固定返回 4（Left、Top、Right、Bottom）。</summary>
    public int ChannelCount(object target, TransitionStep step) => 4;
    /// <summary>返回左外边距（像素）作为单通道代表值；目标不是 <c>Control</c> 时为 <c>0</c>。完整四值请看 <c>CaptureChannels</c>。</summary>
    public double Capture(object target) => target is Control c ? c.Margin.Left : 0;
    /// <summary>返回 <c>[Left, Top, Right, Bottom]</c>（像素）；目标不是 <c>Control</c> 时返回四个 <c>0</c>。</summary>
    public double[] CaptureChannels(object target, TransitionStep step)
    {
        if (target is not Control c) return new[] { 0d, 0d, 0d, 0d };
        var m = c.Margin; return new[] { m.Left, m.Top, m.Right, m.Bottom };
    }
    /// <summary><b>空实现</b>：外边距没有单通道语义，请走 <c>ApplyChannels</c>。</summary>
    public void Apply(object target, double value) { /* single channel not used */ }
    /// <summary>用 <c>values[0..3]</c> 构造 <c>Thickness</c>（左、上、右、下）写入 <c>Control.Margin</c>；目标不是 <c>Control</c> 或数组长度不足 4 时静默忽略。</summary>
    public void ApplyChannels(object target, double[] values)
    {
        if (target is not Control c) return; if (values.Length < 4) return;
        c.Margin = new Thickness(values[0], values[1], values[2], values[3]);
    }
    /// <summary>起点 = 当前外边距四值；终点按 <c>Channels</c>（显式四通道）→ <c>ValueKey</c>（资源向量，见 <c>IValueResolver.TryGetVector</c>：
    /// <c>double[]</c> / <c>Thickness</c> / <c>CornerRadius</c> / 分隔字符串，单值按四边同值铺开）→ <c>ExplicitTo</c>（标量，四边同值）依次解析；
    /// 都没有时终点 = 起点（即不动）。给了取值令牌却解析不到（含长度不符）时记一条 MissingResource 警告，不影响播放。</summary>
    public (double[] from, double[] to) ResolveChannelRange(object target, TransitionStep step, IServiceProvider services)
    {
        var from = CaptureChannels(target, step);
        return (from, MultiChannelTargets.Resolve(target as Control, step, from, "margin"));
    }
    /// <summary>返回 <c>(左, 左)</c>——即当前外边距的左值，<b>不做任何资源解析</b>（外边距的取值令牌只在多通道路径解析）。
    /// 运行器不会用本方法的返回值驱动插值（它只喂给 <c>GetActive</c> 诊断快照的 From/To），真正的写值走 <c>ApplyChannels</c>。</summary>
    public (double from, double to) ResolveRange(object target, TransitionStep step, IServiceProvider services)
    {
        var channels = CaptureChannels(target, step); return (channels[0], channels[0]);
    }
}
