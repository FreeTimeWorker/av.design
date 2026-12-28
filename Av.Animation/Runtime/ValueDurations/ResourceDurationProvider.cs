using System;
using Avalonia.Controls;
using Av.Animation.Core.Model;
using Av.Animation.Runtime.ValueDurations;

namespace Av.Animation.Runtime.ValueDurations;

/// <summary>
/// 从 Application.Current.Resources 读取 Av.Duration.* 资源的 DurationProvider。
/// 支持 MotionScale 缩放：当 Reduced Motion 模式下自动缩短持续时间。
/// </summary>
public sealed class ResourceDurationProvider : IDurationProvider
{
    private readonly IDurationProvider _fallback;
    private double _motionScale = 1.0;

    /// <summary>
    /// 初始化 <see cref="ResourceDurationProvider"/> 实例。
    /// </summary>
    /// <param name="fallback">资源未命中时使用的回退时长提供者；为 <c>null</c> 时使用 <see cref="DefaultDurationProvider"/>。</param>
    public ResourceDurationProvider(IDurationProvider? fallback = null)
    {
        _fallback = fallback ?? new DefaultDurationProvider();
    }

    /// <summary>
    /// 设置运动缩放因子 (0=禁用动画, 1=正常)。
    /// </summary>
    public void SetMotionScale(double scale)
    {
        if (scale < 0) scale = 0;
        if (scale > 2) scale = 2;
        _motionScale = scale;
    }

    /// <summary>
    /// 先按 <c>Av.Duration.{key}</c> 从 <c>Application.Current.Resources</c> 取时长（<paramref name="key"/> 已带 <c>Av.Duration.</c> 前缀时原样使用），
    /// 接受 <c>TimeSpan</c> / <c>int</c> 与 <c>double</c>（按毫秒）/ 可解析为整数的字符串（毫秒）/ 可解析为 <c>TimeSpan</c> 的字符串。
    /// 命中后与未命中回退到内部 provider 后，都按 <c>MotionScale</c> 缩放：<b>仅当缩放因子 &lt; 1 时按比例缩短</b>（因子 0 即"零时长"，运行器会立即完成该步骤），大于 1 不会延长。
    /// </summary>
    /// <remarks>无应用、资源字典类型不符、或资源值不属于上述类型时静默走回退 provider，不抛异常；<paramref name="stateHint"/> 只在回退时被透传。</remarks>
    public TimeSpan Get(string key, TransitionKind? kind = null, string? stateHint = null)
    {
        // 尝试从资源字典读取 Av.Duration.* 资源
        var app = Avalonia.Application.Current;
        if (app?.Resources is ResourceDictionary rd)
        {
            // 优先尝试精确匹配 key (e.g., "Av.Duration.Button.Press")
            var durationKey = key.StartsWith("Av.Duration.", StringComparison.OrdinalIgnoreCase)
                ? key
                : $"Av.Duration.{key}";

            if (rd.TryGetValue(durationKey, out var val))
            {
                TimeSpan? ts = val switch
                {
                    TimeSpan t => t,
                    int ms => TimeSpan.FromMilliseconds(ms),
                    double d => TimeSpan.FromMilliseconds(d),
                    string s when int.TryParse(s, out var parsedMs) => TimeSpan.FromMilliseconds(parsedMs),
                    string s when TimeSpan.TryParse(s, out var parsedTs) => parsedTs,
                    _ => null
                };

                if (ts != null)
                {
                    // 应用 MotionScale 缩放
                    if (_motionScale < 1.0)
                    {
                        var scaledMs = ts.Value.TotalMilliseconds * _motionScale;
                        return TimeSpan.FromMilliseconds(scaledMs);
                    }
                    return ts.Value;
                }
            }
        }

        // 回退到默认 provider
        var fallback = _fallback.Get(key, kind, stateHint);
        if (_motionScale < 1.0)
        {
            var scaledMs = fallback.TotalMilliseconds * _motionScale;
            return TimeSpan.FromMilliseconds(scaledMs);
        }
        return fallback;
    }
}
