using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Av.Animation.Core.Model;

namespace Av.Animation.Runtime.ValueDurations;

/// <summary>时长提供者：把过渡步骤的"时长令牌键"解析成实际播放时长。替换 <c>AnimationBootstrap.DurationProvider</c> 即可让时长来自任意配置源（默认实现会优先读主题资源）。</summary>
public interface IDurationProvider
{
    /// <summary>解析某个步骤的播放时长。返回 <c>TimeSpan.Zero</c> 表示"立即完成"（运行器把非正时长的步骤进度直接当作 1）；实现不得返回负值，也不得抛异常。</summary>
    /// <remarks>三个入参都是线索而非硬约束：<paramref name="key"/> 是时长令牌键（如 <c>Av.Duration.Button.Press</c>，也可能是不带前缀的 <c>Button.Press</c>）；
    /// <paramref name="kind"/> 是动画种类（可空）；<paramref name="stateHint"/> 是交互状态提示（<c>"Press"</c>/<c>"Release"</c>/<c>"Hover"</c>，可空，为空时实现常自行按 key 末段推断）。</remarks>
    TimeSpan Get(string key, TransitionKind? kind = null, string? stateHint = null);
}

/// <summary>默认时长提供者：不查任何资源，纯按"状态 + 种类"返回硬编码毫秒数，是无主题资源时的最后兜底。
/// 正式路径上会被 <c>ResourceDurationProvider</c> 包一层（先查资源、再落到本实现）。</summary>
public sealed class DefaultDurationProvider : IDurationProvider
{
    /// <summary>返回硬编码时长。<paramref name="stateHint"/> 为空时按 key 末段推断状态（Press/Release/Hover）。
    /// 取值——Scale：Press 80ms、Release 110ms、Hover 120ms、其余 120ms；其他种类：Press 90ms、Release 120ms、Hover 与其余 130ms。<paramref name="key"/> 与 <paramref name="kind"/> 除种类分支外不再参与计算。</summary>
    public TimeSpan Get(string key, TransitionKind? kind = null, string? stateHint = null)
    {
        // stateHint fallback: infer from key suffix if not supplied
        stateHint ??= InferState(key);
        if (kind == TransitionKind.Scale)
        {
            return stateHint switch
            {
                "Press" => TimeSpan.FromMilliseconds(80),
                "Release" => TimeSpan.FromMilliseconds(110),
                "Hover" => TimeSpan.FromMilliseconds(120),
                _ => TimeSpan.FromMilliseconds(120)
            };
        }
        // other kinds simple default for now
        return stateHint switch
        {
            "Press" => TimeSpan.FromMilliseconds(90),
            "Release" => TimeSpan.FromMilliseconds(120),
            _ => TimeSpan.FromMilliseconds(130)
        };
    }

    private static string? InferState(string key)
    {
        if (key.EndsWith("Press", StringComparison.OrdinalIgnoreCase)) return "Press";
        if (key.EndsWith("Release", StringComparison.OrdinalIgnoreCase)) return "Release";
        if (key.EndsWith("Hover", StringComparison.OrdinalIgnoreCase)) return "Hover";
        return null;
    }
}

/// <summary>取值解析器：把步骤的"取值令牌键"从控件资源链里解析成数值 / 颜色 / 向量。适配器的 <c>ResolveRange</c> 主要靠它取终点值。
/// 替换 <c>AnimationBootstrap.ValueResolver</c> 即可改变值从哪里来（数据库、远程配置等）。</summary>
public interface IValueResolver
{
    /// <summary>取一个 <c>double</c> 值（如 <c>Av.Double.Button.PressScale</c>）。返回 <c>false</c> 表示资源不存在或类型不可转换（此时 <paramref name="value"/> 为 <c>0</c>）；
    /// 调用方通常据此改走兜底值并记一条 MissingResource 警告。实现不得抛异常。</summary>
    bool TryGetDouble(Control control, string resourceKey, out double value);

    /// <summary>取一个颜色值（大小写按实现而定，如 <c>Av.Color.Button.HoverBackground</c>）。返回 <c>false</c> 时 <paramref name="color"/> 为 <c>Colors.Transparent</c>；实现不得抛异常。</summary>
    bool TryGetColor(Control control, string resourceKey, out Color color);

    /// <summary>取一个多值向量（如 rgba 或四边距）。返回 <c>false</c> 时 <paramref name="values"/> 为空数组；<b>任一分量解析失败即整体失败</b>（不做部分填充）。实现不得抛异常。</summary>
    bool TryGetVector(Control control, string resourceKey, out double[] values);
}

/// <summary>默认取值解析器：用 <c>control.TryFindResource</c> 沿资源链查找，并容忍"值被写成字符串"的宽松写法。
/// 不做缓存——每帧的 <c>ResolveRange</c> 只在建步骤时调用一次，因此开销可接受。</summary>
public sealed class DefaultValueResolver : IValueResolver
{
    /// <summary>查找 double：接受 <c>double</c> 本身，或能被不变文化（<c>InvariantCulture</c>）浮点解析的字符串。资源缺失或其他类型一律返回 <c>false</c>（<paramref name="value"/> 为 <c>0</c>）。</summary>
    public bool TryGetDouble(Control control, string resourceKey, out double value)
    {
        if (control.TryFindResource(resourceKey, out var v))
        {
            switch (v)
            {
                case double d:
                    value = d; return true;
                case string s when double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var parsed):
                    value = parsed; return true;
            }
        }
        value = default;
        return false;
    }

    /// <summary>查找颜色：接受 <c>Color</c>、纯色画刷（<c>ISolidColorBrush</c>），以及字符串 <c>#RGB</c>/<c>#RRGGBB</c>/<c>#AARRGGBB</c>/<c>rgb(r,g,b[,a])</c>。
    /// 字符串分量按 0~255 数值解析（越界夹到区间内，不可解析按 0）；alpha 支持 0~1 或 0~255 两种写法（大于 1 视为 0~255，并按 255 折算）。<b>不支持 <c>%</c> 百分比写法</b>。
    /// 渐变等非纯色画刷、以及其余类型返回 <c>false</c>（<paramref name="color"/> 为透明）。</summary>
    public bool TryGetColor(Control control, string resourceKey, out Color color)
    {
        color = Colors.Transparent;
        if (!control.TryFindResource(resourceKey, out var v)) return false;
        switch (v)
        {
            case Color c: color = c; return true;
            case ISolidColorBrush scb: color = scb.Color; return true;
            case IBrush br when br is ISolidColorBrush scb2: color = scb2.Color; return true;
            case string s when TryParseColorString(s, out var parsed): color = parsed; return true;
        }
        return false;
    }

    /// <summary>查找向量：接受 <c>double[]</c> 本身、<c>Thickness</c>（左/上/右/下）、<c>CornerRadius</c>（左上/右上/右下/左下，与 <see cref="Avalonia.CornerRadius"/> 构造顺序一致），
    /// 或字符串（分隔符优先级 <c>|</c> &gt; <c>;</c> &gt; <c>,</c>；都不含则按单个数字处理，返回长度为 1 的数组）。
    /// 任一分量不能按不变文化解析为数字时<b>整体失败</b>并返回 <c>false</c>（<paramref name="values"/> 为空数组）；空字符串、其余类型同样返回 <c>false</c>。</summary>
    public bool TryGetVector(Control control, string resourceKey, out double[] values)
    {
        values = Array.Empty<double>();
        if (!control.TryFindResource(resourceKey, out var v)) return false;
        switch (v)
        {
            case double[] arr:
                values = arr; return true;
            case Thickness thickness:
                values = new[] { thickness.Left, thickness.Top, thickness.Right, thickness.Bottom }; return true;
            case CornerRadius radius:
                values = new[] { radius.TopLeft, radius.TopRight, radius.BottomRight, radius.BottomLeft }; return true;
            case string s:
                return TryParseVectorString(s, out values);
            default:
                return false;
        }
    }

    private static bool TryParseVectorString(string s, out double[] values)
    {
        values = Array.Empty<double>();
        var raw = s.Replace(" ", string.Empty);
        char sep = raw.Contains('|') ? '|' : (raw.Contains(';') ? ';' : (raw.Contains(',') ? ',' : '\0'));
        if (sep == '\0')
        {
            if (double.TryParse(raw, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var single))
            {
                values = new[] { single }; return true;
            }
            return false;
        }
        var parts = raw.Split(sep, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var list = parts.Select(p => double.TryParse(p, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : (double?)null).ToList();
        if (list.Any(x => x == null)) return false;
        values = list.Select(x => x!.Value).ToArray();
        return true;
    }

    private static bool TryParseColorString(string token, out Color color)
    {
        token = token.Trim();
        color = Colors.Transparent;
        try
        {
            if (token.StartsWith('#'))
            {
                var hex = token.Substring(1);
                if (hex.Length == 3)
                {
                    string r = new(hex[0], 2);
                    string g = new(hex[1], 2);
                    string b = new(hex[2], 2);
                    byte rb = Convert.ToByte(r, 16);
                    byte gb = Convert.ToByte(g, 16);
                    byte bb = Convert.ToByte(b, 16);
                    color = Color.FromRgb(rb, gb, bb); return true;
                }
                if (hex.Length == 6)
                {
                    byte r = Convert.ToByte(hex.Substring(0, 2), 16);
                    byte g = Convert.ToByte(hex.Substring(2, 2), 16);
                    byte b = Convert.ToByte(hex.Substring(4, 2), 16);
                    color = Color.FromRgb(r, g, b); return true;
                }
                if (hex.Length == 8)
                {
                    byte a = Convert.ToByte(hex.Substring(0, 2), 16);
                    byte r = Convert.ToByte(hex.Substring(2, 2), 16);
                    byte g = Convert.ToByte(hex.Substring(4, 2), 16);
                    byte b = Convert.ToByte(hex.Substring(6, 2), 16);
                    color = Color.FromArgb(a, r, g, b); return true;
                }
            }
            if (token.StartsWith("rgb", StringComparison.OrdinalIgnoreCase))
            {
                var start = token.IndexOf('(') + 1;
                var end = token.LastIndexOf(')');
                if (start > 0 && end > start)
                {
                    var inner = token.Substring(start, end - start);
                    var parts = inner.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    if (parts.Length >= 3)
                    {
                        byte r = (byte)ParseColorComponent(parts[0]);
                        byte g = (byte)ParseColorComponent(parts[1]);
                        byte b = (byte)ParseColorComponent(parts[2]);
                        byte a = 255;
                        if (parts.Length == 4) a = (byte)(ParseAlphaComponent(parts[3]) * 255);
                        color = Color.FromArgb(a, r, g, b); return true;
                    }
                }
            }
        }
        catch { }
        return false;
    }

    private static double ParseColorComponent(string s)
    {
        // support numeric0-255
        if (double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d))
        {
            if (s.EndsWith('%'))
            {
                var pct = d / 100.0; return Math.Clamp(pct * 255.0, 0, 255);
            }
            return Math.Clamp(d, 0, 255);
        }
        return 0;
    }

    private static double ParseAlphaComponent(string s)
    {
        if (double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d))
        {
            if (s.EndsWith('%')) return Math.Clamp(d / 100.0, 0, 1);
            if (d > 1) return Math.Clamp(d / 255.0, 0, 1); // allow0-255
            return Math.Clamp(d, 0, 1);
        }
        return 1;
    }
}
