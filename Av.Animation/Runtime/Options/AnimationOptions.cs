using Av.Animation.Runtime.Runner;
using Av.Animation.Runtime.Easing;
using Av.Animation.Core.Model;
using System.Collections.Generic;

namespace Av.Animation.Runtime.Options;

/// <summary>同一目标上多个同种类步骤在同一帧都产出值时的合并方式（由 <see cref="IAnimationBlender"/> 实现）。</summary>
public enum AnimationBlendMode
{
    /// <summary>取<b>最后启动</b>的步骤的值，忽略先启动者。<b>默认值</b>——行为最接近"后写的动画覆盖前一个"。</summary>
    LastWrite,

    /// <summary>取所有候选值中的<b>最大值</b>（如多个阴影/缩放同时生效时取最强的那个）。</summary>
    Max,

    /// <summary>把所有候选值<b>连乘</b>（适合透明度、缩放等乘性通道；注意结果是乘积累而不是与属性当前值相乘，且单值序列等于原值）。</summary>
    Multiply
}

/// <summary>同种类多步骤的值合并器：运行器每帧对"同一目标 + 同一动画种类"的多个步骤调用一次，
/// 用返回值作为最终写入属性的值。替换 <see cref="AnimationOptions.Blender"/> 即可自定义合并规则（如按 kind 特化）。</summary>
public interface IAnimationBlender
{
    /// <summary>把同一帧内多个同种类步骤的值合并成一个。列表按步骤启动时间升序排列，<b>可能只有 1 个元素</b>（此时通常原样返回），也可能是空列表（返回 <c>0</c>）。
    /// 实现不得修改传入列表、不得抛异常；多通道步骤的通道值不经本方法（运行器固定取最后一个步骤的通道）。</summary>
    double Blend(TransitionKind kind, IReadOnlyList<double> values, AnimationBlendMode mode);
}

/// <summary>默认合并器：按 <c>mode</c>（实际来自 <see cref="AnimationOptions.BlendMode"/>）选择取末值 / 最大值 / 连乘；忽略 <c>kind</c>。</summary>
public sealed class DefaultAnimationBlender : IAnimationBlender
{
    /// <summary>执行合并。空列表返回 <c>0</c>；<see cref="AnimationBlendMode.Max"/> 逐项比大，<see cref="AnimationBlendMode.Multiply"/> 从 <c>1</c> 起连乘；其余（含 <see cref="AnimationBlendMode.LastWrite"/>）取列表末元素。</summary>
    public double Blend(TransitionKind kind, IReadOnlyList<double> values, AnimationBlendMode mode)
    {
        if (values.Count == 0) return 0;
        return mode switch
        {
            AnimationBlendMode.Max => Max(values),
            AnimationBlendMode.Multiply => Multiply(values),
            _ => values[^1] // LastWrite
        };
    }

    private static double Max(IReadOnlyList<double> v)
    {
        double m = v[0];
        for (int i = 1; i < v.Count; i++) if (v[i] > m) m = v[i];
        return m;
    }
    private static double Multiply(IReadOnlyList<double> v)
    {
        double p = 1d;
        for (int i = 0; i < v.Count; i++) p *= v[i];
        return p;
    }
}

/// <summary>动画系统的运行时选项（全部 <c>init</c> 只读，构造后不可变）。经 <c>AnimationBootstrap.ConfigureProviders</c> 或初始化方法的 <c>options</c> 参数整体替换；
/// <b>替换发生在初始化之前才有效</b>——运行器持有的是初始化时传入的实例。</summary>
public sealed class AnimationOptions
{
    /// <summary>未显式指定冲突策略时的默认策略。默认 <see cref="AnimationConflictPolicy.ReplaceSameKind"/>。
    /// <b>注意生效条件</b>：只有当调用方传入的 policy 恰好是 <c>ReplaceSameKind</c>（含默认参数）时，运行器才会用本值替换它；传了其他策略则以调用方为准。</summary>
    public AnimationConflictPolicy DefaultConflictPolicy { get; init; } = AnimationConflictPolicy.ReplaceSameKind;
    /// <summary>是否输出诊断警告。默认 <c>true</c>。<b>当前实现尚未读取本属性</b>——设为 <c>false</c> 不会减少任何警告，属预留开关。</summary>
    public bool EnableDiagnosticsWarnings { get; init; } = true;
    /// <summary>同种类多步骤的合并模式。默认 <see cref="AnimationBlendMode.LastWrite"/>（后启动者胜）。</summary>
    public AnimationBlendMode BlendMode { get; init; } = AnimationBlendMode.LastWrite;
    /// <summary>合并器实例，默认 <c>new DefaultAnimationBlender()</c>。设为 <c>null</c> 会让多步骤合并时抛 <c>NullReferenceException</c>。</summary>
    public IAnimationBlender Blender { get; init; } = new DefaultAnimationBlender();
    /// <summary>强制覆盖所有步骤的时长。默认 <c>null</c>（按时长令牌键正常解析）；非 <c>null</c> 时<b>每一个步骤都用这个时长</b>，时长令牌与状态推断全部失效（调试/演示用）。</summary>
    public System.TimeSpan? OverrideDefaultDuration { get; init; }
}
