using System;
using Avalonia;
using Avalonia.Controls;
using Av.Animation.Core.Model;

namespace Av.Animation.Runtime.Adapters;

// CornerRadius adapter for Border targets (4-channel: TopLeft, TopRight, BottomRight, BottomLeft)
/// <summary>圆角适配器（<see cref="TransitionKind.CornerRadius"/>）：目标必须是 <c>Border</c>（其他控件不适用），4 通道、单位<b>像素</b>，
/// 通道顺序 TopLeft、TopRight、BottomRight、BottomLeft（与 <c>CornerRadius</c> 构造函数一致，注意四角顺序是"顺时针"而不是常见的左上/右上/左下/右下）。
/// 只走多通道路径：<c>Apply</c> 是空实现（圆角没有单通道语义）。</summary>
public sealed class CornerRadiusAnimationAdapter : IAnimationAdapter
{
    /// <summary>仅处理 <see cref="TransitionKind.CornerRadius"/> 且目标为 <c>Border</c>（<b>不是任意 Control</b>）；落点为 <c>Border.CornerRadius</c>。</summary>
    public bool CanHandle(TransitionKind kind, object target) => kind == TransitionKind.CornerRadius && target is Border;
    /// <summary>恒为 <c>true</c>：四角一次写入，必须走通道插值。</summary>
    public bool SupportsMultiChannel => true;
    /// <summary>固定返回 4（TopLeft、TopRight、BottomRight、BottomLeft）。</summary>
    public int ChannelCount(object target, TransitionStep step) => 4;
    /// <summary>返回左上角圆角半径（像素）作为单通道代表值；目标不是 <c>Border</c> 时为 <c>0</c>。完整四值请看 <c>CaptureChannels</c>。</summary>
    public double Capture(object target) => target is Border b ? b.CornerRadius.TopLeft : 0;
    /// <summary>返回 <c>[TopLeft, TopRight, BottomRight, BottomLeft]</c>（像素）；目标不是 <c>Border</c> 时返回四个 <c>0</c>。</summary>
    public double[] CaptureChannels(object target, TransitionStep step)
    {
        if (target is not Border b) return new[] { 0d, 0d, 0d, 0d };
        var cr = b.CornerRadius; return new[] { cr.TopLeft, cr.TopRight, cr.BottomRight, cr.BottomLeft };
    }
    /// <summary><b>空实现</b>：圆角没有单通道语义，请走 <c>ApplyChannels</c>。</summary>
    public void Apply(object target, double value) { /* single channel unused */ }
    /// <summary>用 <c>values[0..3]</c> 构造 <c>CornerRadius</c>（左上、右上、右下、左下）写入 <c>Border.CornerRadius</c>；目标不是 <c>Border</c> 或数组长度不足 4 时静默忽略。</summary>
    public void ApplyChannels(object target, double[] values)
    {
        if (target is not Border b) return; if (values.Length < 4) return;
        b.CornerRadius = new CornerRadius(values[0], values[1], values[2], values[3]);
    }
    /// <summary>起点 = 当前四角半径；终点按 <c>Channels</c>（显式四通道）→ <c>ValueKey</c>（资源向量，见 <c>IValueResolver.TryGetVector</c>：
    /// <c>double[]</c> / <c>CornerRadius</c> / <c>Thickness</c> / 分隔字符串，单值按四角同值铺开）→ <c>ExplicitTo</c>（标量，四角同值）依次解析；
    /// 都没有时终点 = 起点（即不动）。给了取值令牌却解析不到（含长度不符）时记一条 MissingResource 警告，不影响播放。</summary>
    public (double[] from, double[] to) ResolveChannelRange(object target, TransitionStep step, IServiceProvider services)
    {
        var from = CaptureChannels(target, step);
        return (from, MultiChannelTargets.Resolve(target as Border, step, from, "corner radius"));
    }
    /// <summary>返回 <c>(左上, 左上)</c>——即当前左上角半径，<b>不做任何资源解析</b>（圆角的取值令牌只在多通道路径解析）。
    /// 运行器不会用本方法的返回值驱动插值（它只喂给 <c>GetActive</c> 诊断快照的 From/To），真正的写值走 <c>ApplyChannels</c>。</summary>
    public (double from, double to) ResolveRange(object target, TransitionStep step, System.IServiceProvider services)
    {
        var channels = CaptureChannels(target, step); return (channels[0], channels[0]);
    }
}
