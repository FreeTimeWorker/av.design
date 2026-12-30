using System;
using System.Collections.Generic;
using Av.Theme.Coloring;

namespace Av.Theme.Palettes;

/// <summary>
/// 生成 10 阶（50..900）OKLCH 调色板，支持 Light / Dark 两套固定明度分布。
/// Chroma 按正弦对称收束：中段最鲜明，两端平滑降低饱和度；超出 sRGB 色域时对 C 做二分压缩，保持 L/H 不变。
/// </summary>
public static class PaletteGenerator
{
    private static readonly string[] Steps = {"50","100","200","300","400","500","600","700","800","900"};

    // Light / Dark 固定 L 分布，可通过 PaletteConfig 覆写
    private static readonly double[] LightL = {0.97,0.94,0.89,0.82,0.74,0.65,0.55,0.46,0.39,0.32};
    private static readonly double[] DarkL  = {0.82,0.74,0.66,0.58,0.50,0.44,0.38,0.32,0.27,0.22};

    /// <summary>
    /// 生成调色板：返回 变体(50..900) -> OklchColor。
    /// </summary>
    /// <param name="baseColor">基准 OKLCH（主要使用其 C/H）。</param>
    /// <param name="isDark">是否暗色模式。</param>
    /// <param name="config">可选自定义 L 分布。</param>
    public static Dictionary<string, OklchColor> Generate(OklchColor baseColor, bool isDark, PaletteConfig? config = null)
    {
        var result = new Dictionary<string, OklchColor>(StringComparer.OrdinalIgnoreCase);
        var Larr = isDark ? (config?.DarkDistribution ?? DarkL) : (config?.LightDistribution ?? LightL);
        if (Larr.Length != 10) throw new ArgumentException("Distribution must have 10 entries", nameof(config));

        double Cb = baseColor.C; // 基准色度
        double Hb = baseColor.H; // 基准色相
        int n = Larr.Length;
        for (int i = 0; i < n; i++)
        {
            double progress = i / (double)(n - 1);          // 0..1 位置
            double factor = 0.25 + 0.75 * Math.Sin(Math.PI * progress); // 对称收束：中段最鲜明、两端渐弱
            double C = Cb * factor;                         // 调整后 C
            double L = Larr[i];                             // 明度取分布值
            var oklch = MapToGamut(new OklchColor(L, C, Hb));
            result[Steps[i]] = oklch;
        }
        return result;
    }

    /// <summary>
    /// OKLCH → sRGB 色域映射：若线性 sRGB 通道越界，保持 L/H 不变对 C 做二分收缩，直到落入 [0,1] 色域。
    /// </summary>
    private static OklchColor MapToGamut(OklchColor color)
    {
        if (IsInGamut(color.L, color.C, color.H)) return color;

        double lo = 0, hi = color.C;
        for (int i = 0; i < 25; i++)
        {
            double mid = (lo + hi) / 2;
            if (IsInGamut(color.L, mid, color.H)) lo = mid;
            else hi = mid;
        }
        return new OklchColor(color.L, lo, color.H);
    }

    private static bool IsInGamut(double l, double c, double h)
    {
        var (r, g, b) = ColorConverter.OklchToLinearRgb(l, c, h);
        return r is >= 0 and <= 1 && g is >= 0 and <= 1 && b is >= 0 and <= 1;
    }
}
