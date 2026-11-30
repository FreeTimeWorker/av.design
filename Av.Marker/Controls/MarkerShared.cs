using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

namespace Av.Marker.Controls;

/// <summary>
/// Av.Marker 三控件共享内部工具（亮度判定 / 透明度合成 / 令牌读取 / Avatar 确定性哈希色板）。
/// 文档 §12.2（亮度规则）、§12.2（透明度合成）、§13（FNV-1a + 9 色板）的直接落地。
/// </summary>
internal static class MarkerShared
{
    #region 令牌读取

    /// <summary>从元素资源树解析 IBrush 令牌；缺失返回 null（调用方提供回退）。</summary>
    public static IBrush? ResolveBrush(StyledElement element, string key)
    {
        if (ResourceNodeExtensions.TryFindResource(element, key, out var value) && value is IBrush brush)
        {
            return brush;
        }
        return null;
    }

    /// <summary>从元素资源树解析 double 令牌；缺失返回回退值。</summary>
    public static double GetDoubleToken(StyledElement element, string key, double fallback)
    {
        if (ResourceNodeExtensions.TryFindResource(element, key, out var value))
        {
            if (value is double d) return d;
            if (value is string raw
                && double.TryParse(raw, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var parsed))
            {
                return parsed;
            }
        }
        return fallback;
    }

    #endregion

    #region 颜色数学（§12.2）

    /// <summary>sRGB 相对亮度（WCAG 公式）：L = 0.2126·R' + 0.7152·G' + 0.0722·B'。</summary>
    public static double RelativeLuminance(Color c)
    {
        double R = c.R / 255.0, G = c.G / 255.0, B = c.B / 255.0;
        R = R <= 0.03928 ? R / 12.92 : Math.Pow((R + 0.055) / 1.055, 2.4);
        G = G <= 0.03928 ? G / 12.92 : Math.Pow((G + 0.055) / 1.055, 2.4);
        B = B <= 0.03928 ? B / 12.92 : Math.Pow((B + 0.055) / 1.055, 2.4);
        return 0.2126 * R + 0.7152 * G + 0.0722 * B;
    }

    /// <summary>透明度合成：合成色 = 前景 × alpha + 基底 × (1 - alpha)（§12.2）。</summary>
    public static Color Composite(Color fg, double alpha, Color bg)
    {
        byte r = (byte)(fg.R * alpha + bg.R * (1 - alpha));
        byte g = (byte)(fg.G * alpha + bg.G * (1 - alpha));
        byte b = (byte)(fg.B * alpha + bg.B * (1 - alpha));
        return Color.FromRgb(r, g, b);
    }

    #endregion

    #region Avatar 确定性哈希色板（§13）

    /// <summary>内置 9 色深色板（Ant Design 700 档，白字满足 WCAG AA，§13.3）。</summary>
    private static readonly Color[] AvatarPalette =
    {
        Color.Parse("#0958D9"), // 0 蓝（Primary 700 档）
        Color.Parse("#722ED1"), // 1 紫
        Color.Parse("#08979C"), // 2 青（700 档）
        Color.Parse("#389E0D"), // 3 绿（700 档）
        Color.Parse("#D46B08"), // 4 橙（700 档）
        Color.Parse("#CF1322"), // 5 红（700 档）
        Color.Parse("#C41D7F"), // 6 粉（700 档）
        Color.Parse("#1D39C4"), // 7 靛（700 档）
        Color.Parse("#5B8C00"), // 8 黄绿（700 档）
    };

    /// <summary>按文本取色板颜色（索引 [0, 8]；文本为空返回 0 号色，不抛异常，§17.3 用例 26）。</summary>
    public static Color PaletteColor(string text)
    {
        if (string.IsNullOrEmpty(text)) return AvatarPalette[0];
        int index = Math.Abs(StableHash(text)) % AvatarPalette.Length;
        return AvatarPalette[index];
    }

    /// <summary>FNV-1a（32 位）确定性哈希：逐 UTF-16 code unit 计算（§13.2）。
    /// 不用 string.GetHashCode —— .NET 对其做进程随机化，同一文本每次运行结果不同（§20 Q5）。</summary>
    public static int StableHash(string s)
    {
        unchecked
        {
            uint hash = 2166136261;
            foreach (char ch in s)
            {
                hash ^= ch;
                hash *= 16777619;
            }
            return (int)hash;
        }
    }

    #endregion
}
