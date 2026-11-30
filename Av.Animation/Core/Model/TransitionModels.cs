using System;
using System.Collections.Generic;

namespace Av.Animation.Core.Model;

/// <summary>
/// 动画种类（对目标属性/视觉通道的一次过渡）。每种可播放的种类都有对应的适配器实现。
/// </summary>
public enum TransitionKind {
    /// <summary>整体缩放。</summary>
    Scale,

    /// <summary>X 轴缩放。</summary>
    ScaleX,

    /// <summary>Y 轴缩放。</summary>
    ScaleY,

    /// <summary>高程（阴影抬升）。</summary>
    Elevation,

    /// <summary>透明度。</summary>
    Opacity,

    /// <summary>颜色。</summary>
    Color,

    /// <summary>整体平移。</summary>
    Translate,

    /// <summary>X 轴平移。</summary>
    TranslateX,

    /// <summary>Y 轴平移。</summary>
    TranslateY,

    /// <summary>旋转。</summary>
    Rotate,

    /// <summary>外边距。</summary>
    Margin,

    /// <summary>圆角。</summary>
    CornerRadius,

    /// <summary>水波纹（点按反馈）。</summary>
    Ripple,

    /// <summary>脉冲（呼吸/加载态）。</summary>
    Pulsate,

    // 以下为扩展占位枚举（作为"动画种类"尚未实现）：
    // 延迟 / 重复 / 错峰请改用 TransitionStep 上的 DelayMs / RepeatCount / StaggerIndex 参数。

    /// <summary>【占位未实现】延迟。</summary>
    Delay,

    /// <summary>【占位未实现】重复。</summary>
    Repeat,

    /// <summary>【占位未实现】关键帧（关键帧本身用 <see cref="TransitionStep.Keyframes"/> 表达）。</summary>
    Keyframe,

    /// <summary>【占位未实现】缓动曲线。</summary>
    Curve,

    /// <summary>【占位未实现】错峰（错峰用 <see cref="TransitionStep.StaggerIndex"/> 表达）。</summary>
    Stagger,

    /// <summary>【占位未实现】编组（并行编组用 <see cref="TransitionStepGroup"/> 表达）。</summary>
    Group
}

/// <summary>关键帧：在 <paramref name="Progress"/>（0~1）处取 <paramref name="Value"/>，可带各通道值与曲线键。</summary>
/// <param name="Progress">时间轴位置（0~1）。</param>
/// <param name="Value">该位置的目标值。</param>
/// <param name="Channels">多通道值（如颜色的 RGBA 分量）；单值动画为 <c>null</c>。</param>
/// <param name="CurveKey">该关键帧之后使用的缓动曲线键；<c>null</c> 表示沿用步骤的 <see cref="TransitionStep.EasingKey"/>。</param>
public sealed record TransitionKeyframe(double Progress, double Value, double[]? Channels = null, string? CurveKey = null);

/// <summary>一个动画步骤：对单个属性/种类的一次过渡。</summary>
/// <param name="Kind">动画种类。</param>
/// <param name="DurationKey">时长令牌键（如 <c>Av.Duration.Button.Press</c>）。</param>
/// <param name="EasingKey">缓动曲线键。</param>
/// <param name="ValueKey">取值来源令牌键；<c>null</c> 时用 <paramref name="ExplicitFrom"/>/<paramref name="ExplicitTo"/>。</param>
/// <param name="ExplicitFrom">显式起始值（覆盖取值令牌）。</param>
/// <param name="ExplicitTo">显式结束值（覆盖取值令牌）。</param>
/// <param name="Keyframes">关键帧序列；非空时按关键帧取值。</param>
/// <param name="DelayMs">本步骤延迟（毫秒）。</param>
/// <param name="RepeatCount">重复次数；<c>-1</c> 表示无限循环。</param>
/// <param name="StaggerIndex">错峰序号（同一编组内按此序号依次错开启动）。</param>
/// <param name="CurveKey">整段使用的曲线键（关键帧未单独指定时生效）。</param>
/// <param name="Channels">多通道目标值（如颜色分量）。</param>
public sealed record TransitionStep(
    TransitionKind Kind,
    string DurationKey,
    string EasingKey,
    string? ValueKey = null,
    double? ExplicitFrom = null,
    double? ExplicitTo = null,
    IReadOnlyList<TransitionKeyframe>? Keyframes = null,
    int? DelayMs = null,
    int? RepeatCount = null, // -1 表示 Infinite
    int? StaggerIndex = null,
    string? CurveKey = null,
    double[]? Channels = null
);

/// <summary>并行编组：组内多个步骤同时（或按错峰）播放。</summary>
/// <param name="Steps">组内步骤。</param>
/// <param name="GroupDelayMs">整组延迟（毫秒）。</param>
/// <param name="GroupRepeat">整组重复次数；<c>-1</c> 表示无限循环。</param>
/// <param name="GroupStaggerStride">错峰步进（毫秒），配合步骤的 <see cref="TransitionStep.StaggerIndex"/> 使用。</param>
public sealed record TransitionStepGroup(
    IReadOnlyList<TransitionStep> Steps,
    int? GroupDelayMs = null,
    int? GroupRepeat = null, // -1 Infinite
    int? GroupStaggerStride = null
);

/// <summary>一个具名过渡的完整描述：若干并行编组构成一次过渡。</summary>
/// <param name="Name">过渡名（播放时用它查找，如 <c>Button.Press</c>）。</param>
/// <param name="Groups">并行编组序列（组间按顺序播放）。</param>
public sealed record TransitionDescriptor(
    string Name,
    IReadOnlyList<TransitionStepGroup> Groups
);

/// <summary>构造 <see cref="TransitionDescriptor"/> 的便捷工厂。</summary>
public static class TransitionDescriptorFactory
{
    /// <summary>用单个步骤构造一个只含一个编组的过渡描述。</summary>
    public static TransitionDescriptor Single(string name, TransitionStep step)
        => new(name, new[] { new TransitionStepGroup(new[] { step }) });
}
