using System;
using Avalonia.Controls;
using Avalonia.Media;
using Av.Animation.Core.Model;
using Av.Animation.Core.Parser;

namespace Av.Animation.Runtime.Adapters;

// Color adapter supporting RGBA multi-channel interpolation (channels0..3 = R,G,B,A normalized0..1)
/// <summary>颜色适配器（<see cref="TransitionKind.Color"/>）：4 通道 RGBA，通道值<b>归一化到 0~1</b>（0=R、1=G、2=B、3=A）。
/// 多通道路径把通道值拼成颜色写入；单通道路径把值当 0~1 <b>进度</b>，在 <c>ResolveRange</c> 记下的 From/To 之间逐字节插值。
/// 写入目标由"属性名"决定：<c>Border</c> 直接设 <c>Background</c>/<c>BorderBrush</c> 属性，其他控件改写资源键
/// <c>BackgroundBrush</c>/<c>ForegroundBrush</c>/<c>BorderBrush</c>/<c>GlyphForeground</c>。</summary>
/// <remarks>终值来源（按优先级）：步骤的 <c>Channels</c>（显式 RGBA）→ <c>ValueKey</c> 资源色
/// （经 <c>AnimationBootstrap.ValueResolver.TryGetColor</c>，支持 <c>Color</c> / 纯色画刷 / 颜色字符串）→
/// 无 <c>ValueKey</c> 时按 <c>DurationKey</c> 拆出的 scope/state 依次探测
/// <c>Av.Color.{scope}.{state}Background|Foreground|BorderBrush|Glyph</c>。都取不到时终值退化为起点色（即不变色），
/// 且只在"显式给了 ValueKey"时记一条 MissingResource 警告。</remarks>
public sealed class ColorAnimationAdapter : IAnimationAdapter
{
    private const string StateKeyPrefix = "__color_anim_state_";
    private sealed record ColorAnimState(Color From, Color To, string Property);

    /// <summary>仅处理 <see cref="TransitionKind.Color"/> 且目标为 <c>Control</c>。</summary>
    public bool CanHandle(TransitionKind kind, object target) => kind == TransitionKind.Color && target is Control;

    // Multi-channel enabled in P3
    /// <summary>恒为 <c>true</c>：R/G/B/A 必须同步插值，否则会出现中间串色。</summary>
    public bool SupportsMultiChannel => true;
    /// <summary>固定返回 4（R、G、B、A，各归一化到 0~1）。</summary>
    public int ChannelCount(object target, TransitionStep step) => 4;

    /// <summary>恒返回 <c>0</c>：单通道语义在本适配器里被"进度"占用（见 <c>Apply</c>），真正的颜色起点由 <c>CaptureChannels</c> 提供。</summary>
    public double Capture(object target) => 0; // legacy single channel progress baseline

    /// <summary>抓取目标当前颜色并拆成 <c>[R/255, G/255, B/255, A/255]</c>。属性名由 <c>step.ValueKey</c> 后缀推断（Background/Foreground/BorderBrush/Glyph，缺省 Background）；
    /// 无 <c>ValueKey</c> 时按 <c>DurationKey</c> 拆出的 scope/state 探测 <c>Av.Color.*</c> 资源来反推属性。
    /// 目标不是 <c>Control</c> 时返回 <c>[0,0,0,1]</c>（黑色不透明）；是对应属性上没有纯色画刷时该值为透明（<c>[0,0,0,0]</c>）。</summary>
    public double[] CaptureChannels(object target, TransitionStep step)
    {
        if (target is not Control c) return new[] { 0d, 0d, 0d, 1d };
        var col = CaptureCurrentColor(c, ResolveTargetProperty(c, step));
        return ToChannels(col);
    }

    /// <summary>单通道回退：把 <c>value</c> 夹到 0~1 当<b>进度</b>，取出 <c>ResolveRange</c> 写进控件资源
    /// <c>__color_anim_state_ColorAnimationAdapter</c> 的 (From, To, Property) 三元组做逐字节 ARGB 线性插值后写回属性。
    /// <b>没有状态记录时什么都不做</b>；目标不是 <c>Control</c> 时同理。</summary>
    public void Apply(object target, double value)
    {
        // single-channel fallback maps value to progress between From/To
        if (target is not Control c) return;
        if (!c.Resources.TryGetValue(StateKeyPrefix + nameof(ColorAnimationAdapter), out var stateObj) || stateObj is not ColorAnimState st) return;
        var t = Math.Clamp(value, 0, 1);
        ApplyColor(c, st.From, st.To, st.Property, t);
    }

    /// <summary>多通道路径：直接用通道值构造颜色（<c>R=values[0]</c>、<c>G=values[1]</c>、<c>B=values[2]</c>、<c>A=values[3]</c>，各乘 255 取整，通道值已被运行器插值好）并写回属性；
    /// 属性名优先取状态记录里的那个，没有状态记录时回退 <c>"Background"</c>。数组长度不足 4 或目标不是 <c>Control</c> 时静默忽略。</summary>
    public void ApplyChannels(object target, double[] values)
    {
        if (target is not Control c) return;
        if (values.Length < 4) return;
        // Direct channel assignment (channels already interpolated by runner) ignoring stored state
        var col = Color.FromArgb(
            (byte)(values[3] * 255),
            (byte)(values[0] * 255),
            (byte)(values[1] * 255),
            (byte)(values[2] * 255));
        ApplyBrushToProperty(c, InferPropertyFromChannels(c), col);
    }

    /// <summary>解算本次过渡的起止颜色通道：起点 = 目标当前颜色，终点 = 解析出的目标色（见类型备注的取值优先级）。
    /// 同时把 <c>(From, To, Property)</c> 记进控件资源 <c>__color_anim_state_ColorAnimationAdapter</c>，供单通道 <c>Apply</c> 复用。
    /// 目标不是 <c>Control</c> 时返回 <c>([0,0,0,1], [0,0,0,1])</c>。</summary>
    public (double[] from, double[] to) ResolveChannelRange(object target, TransitionStep step, IServiceProvider services)
    {
        if (target is not Control c) return (new[] { 0d, 0d, 0d, 1d }, new[] { 0d, 0d, 0d, 1d });
        var (from, to, property) = ResolveColorRange(c, step);
        StoreState(c, from, to, property);
        return (ToChannels(from), ToChannels(to));
    }

    /// <summary>返回的<b>不是真实颜色区间</b>，而是进度区间 <c>(0, 1)</c>——颜色插值走多通道路径，单通道只承载进度。
    /// 本方法的主要作用是<b>把状态写进控件资源</b> <c>__color_anim_state_ColorAnimationAdapter</c>（From=当前颜色、To=解析出的目标色、Property=推断出的属性名），
    /// 供单通道 <c>Apply</c> 与 <c>ApplyChannels</c> 复用；起止颜色的解析规则见 <see cref="ResolveChannelRange"/>。
    /// 给出 ValueKey 却找不到颜色资源时记一条 MissingResource 警告（终值退化为起点色）。目标不是 <c>Control</c> 时直接返回 <c>(0,1)</c>。</summary>
    public (double from, double to) ResolveRange(object target, TransitionStep step, IServiceProvider services)
    {
        if (target is not Control c) return (0, 1);
        var (fromColor, toColor, inferredProperty) = ResolveColorRange(c, step);
        StoreState(c, fromColor, toColor, inferredProperty);
        return (0, 1); // progress based
    }

    /// <summary>解析 (起点色, 终点色, 写入属性名)。起止颜色都取自同一属性（由 <c>ValueKey</c> 后缀或 scope/state 探测决定）。</summary>
    private static (Color from, Color to, string property) ResolveColorRange(Control c, TransitionStep step)
    {
        string? valueKey = step.ValueKey;
        var property = ResolveTargetProperty(c, step, ref valueKey);
        var fromColor = CaptureCurrentColor(c, property);
        var toColor = fromColor;

        if (step.Channels is { Length: >= 4 } channels)
        {
            toColor = Color.FromArgb(
                (byte)(channels[3] * 255),
                (byte)(channels[0] * 255),
                (byte)(channels[1] * 255),
                (byte)(channels[2] * 255));
        }
        else if (valueKey != null && AnimationBootstrap.ValueResolver.TryGetColor(c, valueKey, out var resolved))
        {
            toColor = resolved;
        }
        else if (valueKey != null && AnimationBootstrap.Parser is { } parser)
        {
            parser.AddIssue(new ParseIssue("runtime", null, valueKey, $"Missing color resource '{valueKey}'", IssueSeverity.Warning, IssueCategory.MissingResource));
        }

        return (fromColor, toColor, property);
    }

    /// <summary>推断写入属性名，并把实际使用的取值令牌回填到 <paramref name="valueKey"/>（无 ValueKey 时按 scope/state 探测出的资源键）。
    /// 优先级：<c>ValueKey</c> 后缀（Background/Foreground/BorderBrush/Glyph）→
    /// <c>DurationKey</c> 拆出的 scope/state 依次探测 <c>Av.Color.{scope}.{state}Background|Foreground|BorderBrush|Glyph</c>
    /// （取第一个存在的资源作为取值令牌）→ <c>"Background"</c>。</summary>
    private static string ResolveTargetProperty(Control c, TransitionStep step, ref string? valueKey)
    {
        string? inferred = null;
        if (valueKey == null)
        {
            var (scope, state) = ExtractScopeState(step.DurationKey);
            if (scope != null && state != null)
            {
                var candidates = new[]
                {
                    ($"Av.Color.{scope}.{state}Background", "Background"),
                    ($"Av.Color.{scope}.{state}Foreground", "Foreground"),
                    ($"Av.Color.{scope}.{state}BorderBrush", "BorderBrush"),
                    ($"Av.Color.{scope}.{state}Glyph", "Glyph")
                };
                foreach (var (resourceKey, property) in candidates)
                {
                    if (AnimationBootstrap.ValueResolver.TryGetColor(c, resourceKey, out _))
                    {
                        valueKey = resourceKey;
                        inferred = property;
                        break;
                    }
                }
            }
        }
        inferred ??= InferPropertyFromKey(valueKey);
        return inferred;
    }

    private static string ResolveTargetProperty(Control c, TransitionStep step)
    {
        var valueKey = step.ValueKey;
        return ResolveTargetProperty(c, step, ref valueKey);
    }

    private static double[] ToChannels(Color col)
        => new[] { col.R / 255d, col.G / 255d, col.B / 255d, col.A / 255d };

    private static void StoreState(Control c, Color from, Color to, string property)
        => c.Resources[StateKeyPrefix + nameof(ColorAnimationAdapter)] = new ColorAnimState(from, to, property);

    private static void ApplyColor(Control c, Color from, Color to, string property, double t)
    {
        byte Lerp(byte a, byte b) => (byte)(a + (b - a) * t);
        var col = Color.FromArgb(
            Lerp(from.A, to.A),
            Lerp(from.R, to.R),
            Lerp(from.G, to.G),
            Lerp(from.B, to.B));
        ApplyBrushToProperty(c, property, col);
    }

    private static void ApplyBrushToProperty(Control c, string property, Color col)
    {
        var brush = new SolidColorBrush(col);
        switch (property)
        {
            case "Background":
                if (c is Border bd) bd.Background = brush; else c.Resources["BackgroundBrush"] = brush;
                break;
            case "Foreground":
                c.Resources["ForegroundBrush"] = brush;
                break;
            case "BorderBrush":
                if (c is Border brd) brd.BorderBrush = brush; else c.Resources["BorderBrush"] = brush;
                break;
            case "Glyph":
                c.Resources["GlyphForeground"] = brush;
                break;
        }
    }

    private static string InferPropertyFromKey(string? valueKey)
    {
        if (valueKey == null) return "Background";
        if (valueKey.EndsWith("Background", StringComparison.OrdinalIgnoreCase)) return "Background";
        if (valueKey.EndsWith("Foreground", StringComparison.OrdinalIgnoreCase)) return "Foreground";
        if (valueKey.EndsWith("BorderBrush", StringComparison.OrdinalIgnoreCase)) return "BorderBrush";
        if (valueKey.EndsWith("Glyph", StringComparison.OrdinalIgnoreCase)) return "Glyph";
        return "Background";
    }

    private static string InferPropertyFromChannels(Control c)
    {
        // fallback; we cannot infer without stored state -- try existing state
        if (c.Resources.TryGetValue(StateKeyPrefix + nameof(ColorAnimationAdapter), out var stObj) && stObj is ColorAnimState st)
            return st.Property;
        return "Background";
    }

    private static (string? scope, string? state) ExtractScopeState(string durationKey)
    {
        var parts = durationKey.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length >= 2) return (parts[0], parts[^1]);
        return (null, null);
    }

    private static Color CaptureCurrentColor(Control c, string property)
    {
        IBrush? brush = property switch
        {
            "Background" => c is Border bd ? bd.Background : c.Resources.TryGetValue("BackgroundBrush", out var bb) ? bb as IBrush : null,
            "Foreground" => c.Resources.TryGetValue("ForegroundBrush", out var fb) ? fb as IBrush : null,
            "BorderBrush" => c is Border brd ? brd.BorderBrush : c.Resources.TryGetValue("BorderBrush", out var bbr) ? bbr as IBrush : null,
            "Glyph" => c.Resources.TryGetValue("GlyphForeground", out var g) ? g as IBrush : null,
            _ => null
        };
        if (brush is ISolidColorBrush scb) return scb.Color;
        return Colors.Transparent;
    }
}
