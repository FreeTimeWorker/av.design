using System;
using Avalonia.Media;

namespace Av.Theme.Coloring;

/// <summary>
/// OKLCH 颜色结构（感知均匀）：L=明度[0,1]、C=色度(>=0)、H=色相(0-360)。
/// 提供与 sRGB (Avalonia Color) 的互转辅助方法。
/// </summary>
public readonly struct OklchColor : IEquatable<OklchColor>
{
    /// <summary>明度 Lightness，范围 [0,1]。</summary>
    public double L { get; }
    /// <summary>色度 Chroma，非负。</summary>
    public double C { get; }
    /// <summary>色相 Hue，单位度，规范化到 [0,360)。</summary>
    public double H { get; } // degrees 0-360

    /// <summary>
    /// 创建 OKLCH 颜色。
    /// </summary>
    /// <param name="l">明度 [0,1]</param>
    /// <param name="c">色度 >=0</param>
    /// <param name="h">色相（可超出范围，会被归一化）</param>
    /// <exception cref="ArgumentOutOfRangeException">参数超出范围。</exception>
    public OklchColor(double l, double c, double h)
    {
        if (l is < 0 or > 1) throw new ArgumentOutOfRangeException(nameof(l), "L must be in [0,1]");
        if (c < 0) throw new ArgumentOutOfRangeException(nameof(c), "C must be >= 0");
        // Hue 允许溢出，归一化处理
        H = NormalizeHue(h);
        L = l;
        C = c;
    }

    /// <summary>转换为 Avalonia Color (sRGB)。</summary>
    public Color ToRgb() => ColorConverter.OklchToRgb(this);

    /// <summary>由 8bit RGB 构造 OKLCH。</summary>
    public static OklchColor FromRgb(byte r, byte g, byte b) => ColorConverter.RgbToOklch(Color.FromRgb(r, g, b));

    /// <summary>由 Avalonia Color 构造 OKLCH。</summary>
    public static OklchColor FromRgb(Color color) => ColorConverter.RgbToOklch(color);

    /// <summary>色相归一化到 [0,360)。</summary>
    private static double NormalizeHue(double h)
    {
        var v = h % 360.0;
        if (v < 0) v += 360.0;
        return v;
    }

    /// <summary>返回包含 L、C、H 分量（保留适当小数位）的可读字符串。</summary>
    public override string ToString() => $"Oklch(L={L:F4}, C={C:F4}, H={H:F1})";

    /// <summary>值相等判断（带微小浮点容差）。</summary>
    public bool Equals(OklchColor other) => Math.Abs(L - other.L) < 1e-9 && Math.Abs(C - other.C) < 1e-9 && Math.Abs(H - other.H) < 1e-9;
    /// <summary>判断指定对象是否为与之分量相等的 <see cref="OklchColor"/>。</summary>
    public override bool Equals(object? obj) => obj is OklchColor o && Equals(o);
    /// <summary>基于 L、C、H 三个分量计算哈希码。</summary>
    public override int GetHashCode() => HashCode.Combine(L, C, H);
    /// <summary>判断两个 OKLCH 颜色是否分量相等。</summary>
    public static bool operator ==(OklchColor a, OklchColor b) => a.Equals(b);
    /// <summary>判断两个 OKLCH 颜色是否分量不等。</summary>
    public static bool operator !=(OklchColor a, OklchColor b) => !a.Equals(b);
}
