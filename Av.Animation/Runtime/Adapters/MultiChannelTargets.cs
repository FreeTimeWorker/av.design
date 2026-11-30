using System;
using System.Linq;
using Avalonia.Controls;
using Av.Animation.Core.Model;
using Av.Animation.Core.Parser;

namespace Av.Animation.Runtime.Adapters;

/// <summary>四通道目标值解析（外边距 / 圆角适配器共用）：把步骤声明的目标解析成
/// <c>[通道 0, 通道 1, 通道 2, 通道 3]</c>，供 <see cref="IAnimationAdapter.ResolveChannelRange"/> 使用。</summary>
/// <remarks>取值优先级：<see cref="TransitionStep.Channels"/> 显式通道值 → <see cref="TransitionStep.ValueKey"/> 资源向量
/// （经 <c>AnimationBootstrap.ValueResolver.TryGetVector</c>，支持 <c>double[]</c>、<c>Thickness</c>、<c>CornerRadius</c> 与分隔字符串；
/// 只有 1 个分量时按"四边/四角同值"铺开）→ <see cref="TransitionStep.ExplicitTo"/> 标量（同样铺满四通道）→ 起点值自身（不动）。
/// 给了取值令牌却解析不到（长度不符也算）时记一条 <c>MissingResource</c> 警告。</remarks>
internal static class MultiChannelTargets
{
    /// <summary>解析四通道终点值。<paramref name="from"/> 为起点通道（由 <c>CaptureChannels</c> 给出，也用于长度校验）；
    /// <paramref name="label"/> 只出现在警告文案里（如 <c>margin</c> / <c>corner radius</c>）。
    /// <paramref name="control"/> 为 <c>null</c>（目标类型不符）时跳过资源解析，直接走标量/起点分支。</summary>
    public static double[] Resolve(Control? control, TransitionStep step, double[] from, string label)
    {
        if (step.Channels is { Length: > 0 } explicitChannels)
        {
            if (explicitChannels.Length == from.Length) return explicitChannels.ToArray();
            Warn(step, label, $"Channel count {explicitChannels.Length} != {from.Length}");
        }

        if (!string.IsNullOrWhiteSpace(step.ValueKey))
        {
            if (control is not null
                && AnimationBootstrap.ValueResolver.TryGetVector(control, step.ValueKey, out var vector)
                && (vector.Length == from.Length || vector.Length == 1))
            {
                if (vector.Length == from.Length) return vector;
                return Enumerable.Repeat(vector[0], from.Length).ToArray();
            }
            Warn(step, label, $"Missing {label} resource '{step.ValueKey}'");
        }

        if (step.ExplicitTo.HasValue) return Enumerable.Repeat(step.ExplicitTo.Value, from.Length).ToArray();

        return from;
    }

    private static void Warn(TransitionStep step, string label, string message)
        => AnimationBootstrap.Parser?.AddIssue(new ParseIssue("runtime", null, step.ValueKey ?? step.Kind.ToString(), message, IssueSeverity.Warning, IssueCategory.MissingResource));
}
