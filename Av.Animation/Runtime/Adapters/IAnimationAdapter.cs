using System;
using System.Linq;
using Av.Animation.Core.Model;

namespace Av.Animation.Runtime.Adapters;

/// <summary>
/// 动画适配器：把一种 <see cref="TransitionKind"/> 的抽象进度落到目标对象的具体属性上
/// （透明度、变换、画刷、边距……）。扩展者新增动画种类时实现本接口，并把实例加入
/// <c>AnimationBootstrap</c> 的适配器列表即可被运行器采用。
/// 每个步骤由 <c>AnimationRunner</c> 按<b>注册顺序</b>取第一个 <see cref="CanHandle"/> 成立的适配器，故实现不应无条件返回 <c>true</c>。
/// </summary>
/// <remarks>
/// <para><b>单通道路径</b>（<see cref="SupportsMultiChannel"/> 为 <c>false</c>，或步骤没有通道数据）：
/// 由 <see cref="ResolveRange"/> 内部先调 <see cref="Capture"/> 取起点并解算终点，运行器再逐帧调 <see cref="Apply"/> 写值。</para>
/// <para><b>多通道路径</b>（<see cref="SupportsMultiChannel"/> 为 <c>true</c>）：运行器先问 <see cref="ChannelCount"/>，
/// 再调 <see cref="ResolveChannelRange"/> 取各通道起止值（起点来自 <see cref="CaptureChannels"/>），逐帧调 <see cref="ApplyChannels"/> 一次性写入全部通道。
/// 此时 <see cref="Capture"/>/<see cref="Apply"/> <b>仍须可用</b>（关键帧与冲突合并等路径会走单通道），通常实现为"第 0 通道代理"。</para>
/// <para><b>契约</b>：所有成员都在 UI 线程同步调用（由约 16ms 的帧定时器驱动），实现无需自行加锁；
/// 但必须<b>幂等</b>（同一进度重复写值不得产生叠加效果）且<b>不得抛异常</b>——运行器不捕获异常，抛出会直接冒泡到 UI 线程帧回调。
/// 需要报告问题请用 <c>AnimationBootstrap.Parser?.AddIssue(...)</c>，不要抛。</para>
/// </remarks>
public interface IAnimationAdapter
{
    /// <summary>能否处理该种类与目标组合。目标类型不符时应返回 <c>false</c>（而非强转失败）；返回 <c>true</c> 即由本适配器独占该步骤。</summary>
    bool CanHandle(TransitionKind kind, object target);

    /// <summary>读取目标当前值作为动画起点（单通道语义）。目标类型不符时返回该属性的中性值（透明度与缩放 <c>1</c>、角度与平移与高程 <c>0</c>），不得抛异常。
    /// 返回值只作为 <c>from</c> 使用，不会被回传给 <see cref="Apply"/>。</summary>
    double Capture(object target);

    /// <summary>把当前帧插值结果 <c>value</c> 写入目标（单通道语义）。每帧调用一次；实现应"按值赋值"而非累加，以保证幂等。</summary>
    void Apply(object target, double value);

    /// <summary>解算本次过渡的起止值并返回 <c>(from, to)</c>。起点一般来自 <see cref="Capture"/>；终点按步骤的取值令牌（<c>ValueKey</c>，支持 <c>expr(...)</c> 表达式）或状态推断出的资源键解析，取不到时用 <c>AnimationBootstrap.FallbackPolicy</c> 的兜底值并向解析器记一条 <c>MissingResource</c> 警告。
    /// 仅当步骤同时给了 <c>ExplicitFrom</c> 与 <c>ExplicitTo</c> 时，运行器才会跳过本方法。</summary>
    (double from, double to) ResolveRange(object target, TransitionStep step, IServiceProvider services);

    // Multi-channel support (implement with single-channel fallbacks when not supported)
    /// <summary>是否启用多通道并行插值。为 <c>false</c> 时运行器只走 <see cref="Apply"/>，不会调用 <see cref="CaptureChannels"/>/<see cref="ApplyChannels"/>（两者仍须实现为第 0 通道的转发，以应对关键帧路径）。</summary>
    bool SupportsMultiChannel { get; }

    /// <summary>本次步骤要插值的通道数（颜色为 4：R/G/B/A；外边距与圆角为 4）。仅在 <see cref="SupportsMultiChannel"/> 为 <c>true</c> 时被调用，返回长度须与 <see cref="CaptureChannels"/> 的输出一致。</summary>
    int ChannelCount(object target, TransitionStep step);

    /// <summary>抓取目标当前的各通道值作为起点。仅在 <see cref="SupportsMultiChannel"/> 为 <c>true</c> 时被调用；运行器把它当作起点多次读取（终点由 <see cref="ResolveChannelRange"/> 解算，步骤自带关键帧时再被末帧覆盖），因此实现<b>不要返回 <c>null</c></b>，也不要在返回后继续改写同一数组。</summary>
    double[] CaptureChannels(object target, TransitionStep step);

    /// <summary>一次性写入全部通道值（运行器已完成插值）。数组长度不足或目标类型不符时应静默忽略，不得抛出。</summary>
    void ApplyChannels(object target, double[] values);

    /// <summary>解算多通道插值的起止值 <c>(from, to)</c>（多通道路径专用）。起点一般取自 <see cref="CaptureChannels"/>，
    /// 终点由实现自行解析（步骤的 <see cref="TransitionStep.Channels"/> 显式通道值、<see cref="TransitionStep.ValueKey"/> 资源向量，
    /// 或按 <see cref="TransitionStep.DurationKey"/> 推断的资源键）；步骤自带关键帧时运行器仍会用末帧覆盖 <c>to</c>。</summary>
    /// <remarks>默认实现返回"起止同值"（等于不带关键帧时不做任何视觉变化）——只有能自行解析目标通道值的适配器
    /// （颜色 / 外边距 / 圆角）才需要重写本方法。返回值不得为 <c>null</c>，两个数组长度须一致且等于 <see cref="ChannelCount"/>；
    /// 解析不到终点时应返回起点自身的副本，并按需记一条 <c>MissingResource</c> 警告，不得抛异常。
    /// 长度不一致或空数组会被运行器判为契约违例，该次过渡退回单通道路径（即不动）。</remarks>
    (double[] from, double[] to) ResolveChannelRange(object target, TransitionStep step, IServiceProvider services)
    {
        var from = CaptureChannels(target, step);
        return (from, from.Length == 0 ? from : from.ToArray());
    }
}
