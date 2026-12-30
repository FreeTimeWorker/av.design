using System;
using Avalonia.Media;

namespace Av.Theme.Coloring;

/// <summary>
/// sRGB (Avalonia Color) 与 OKLCH 之间的转换辅助（通过 OKLab 中间空间）。
/// 实现参考 Bjorn Ottosson 公共领域示例，做了轻微调整；当前采用简单裁剪进入 sRGB 色域。
/// </summary>
internal static class ColorConverter
{
    /// <summary>
    /// 将 sRGB 颜色转换为 OKLCH。
    /// 步骤：sRGB->线性RGB -> OKLab(L,a,b) -> OKLCH(L,C,H)。
    /// </summary>
    public static OklchColor RgbToOklch(Color color)
    {
        // 归一化到 0..1
        double r = SrgbToLinear(color.R / 255.0);
        double g = SrgbToLinear(color.G / 255.0);
        double b = SrgbToLinear(color.B / 255.0);

        // 线性 RGB → OKLab 的 LMS 变换
        double l = 0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b;
        double m = 0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b;
        double s = 0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b;

        double l_ = Math.Cbrt(l);
        double m_ = Math.Cbrt(m);
        double s_ = Math.Cbrt(s);

        // OKLab 分量
        double L = 0.2104542553 * l_ + 0.7936177850 * m_ - 0.0040720468 * s_;
        double a = 1.9779984951 * l_ - 2.4285922050 * m_ + 0.4505937099 * s_;
        double b2 = 0.0259040371 * l_ + 0.7827717662 * m_ - 0.8086757660 * s_;

        // OKLab → OKLCH
        double C = Math.Sqrt(a * a + b2 * b2);
        double Hrad = Math.Atan2(b2, a);
        double H = Hrad * 180.0 / Math.PI;
        if (H < 0) H += 360.0;

        return new OklchColor(L, C, H);
    }

    /// <summary>
    /// 将 OKLCH 转回线性 sRGB 通道（可能超出 [0,1]，供色域判定使用）。
    /// </summary>
    internal static (double R, double G, double B) OklchToLinearRgb(double L, double C, double H)
    {
        double Hrad = H * Math.PI / 180.0;
        double a = C * Math.Cos(Hrad);
        double b = C * Math.Sin(Hrad);

        // OKLCH -> OKLab (已得 L,a,b)
        double l_ = L + 0.3963377774 * a + 0.2158037573 * b;
        double m_ = L - 0.1055613458 * a - 0.0638541728 * b;
        double s_ = L - 0.0894841775 * a - 1.2914855480 * b;

        double l = l_ * l_ * l_;
        double m = m_ * m_ * m_;
        double s = s_ * s_ * s_;

        // OKLab -> 线性 RGB
        double r = +4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s;
        double g = -1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s;
        double b2 = -0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s;
        return (r, g, b2);
    }

    /// <summary>
    /// 将 OKLCH 转回 sRGB (Avalonia Color)。使用简单裁剪确保分量位于 [0,1]。
    /// </summary>
    public static Color OklchToRgb(in OklchColor oklch)
    {
        var (r, g, b) = OklchToLinearRgb(oklch.L, oklch.C, oklch.H);

        // 裁剪进入 sRGB 色域（调色板生成阶段已通过二分收缩 C 保证在色域内）。
        r = Math.Clamp(r, 0, 1);
        g = Math.Clamp(g, 0, 1);
        b = Math.Clamp(b, 0, 1);

        byte R = (byte)Math.Round(LinearToSrgb(r) * 255.0);
        byte G = (byte)Math.Round(LinearToSrgb(g) * 255.0);
        byte B = (byte)Math.Round(LinearToSrgb(b) * 255.0);

        return Color.FromRgb(R, G, B);
    }

    /// <summary>sRGB 分量 → 线性 RGB。</summary>
    private static double SrgbToLinear(double c)
    {
        if (c <= 0.04045) return c / 12.92;
        return Math.Pow((c + 0.055) / 1.055, 2.4);
    }

    /// <summary>线性 RGB 分量 → sRGB。</summary>
    private static double LinearToSrgb(double c)
    {
        if (c <= 0.0031308) return 12.92 * c;
        return 1.055 * Math.Pow(c, 1 / 2.4) - 0.055;
    }
}
