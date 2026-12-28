using System;
using System.Collections.Generic;
using Av.Theme.Coloring;

namespace Av.Theme.Palettes;

/// <summary>
/// 生成 10 阶（50..900）OKLCH 调色板，支持 Light / Dark 两套固定明度分布。
/// Chroma 按中心偏置增强，中段更鲜明，两端降低饱和度以提升层次。
/// </summary>
public static class PaletteGenerator
{
    private static readonly string[] Steps = {"50","100","200","300","400","500","600","700","800","900"};

    // Light / Dark 固定 L 分布，可通过 PaletteConfig 覆写
    private static readonly double[] LightL = {0.97,0.93,0.87,0.80,0.73,0.66,0.58,0.50,0.42,0.35};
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
            double centerBias = 1 - Math.Abs(0.5 - progress) * 0.7; // 中间提升，端点压低
            double C = Cb * (0.85 + 0.30 * centerBias);     // 调整后 C
            double L = Larr[i];                             // 明度取分布值
            var oklch = new OklchColor(L, C, Hb);
            result[Steps[i]] = oklch;
        }
        return result;
    }
}
