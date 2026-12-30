using System;
using System.Globalization;
using Av.Theme.Runtime;

namespace Av.Theme.Contrast;

/// <summary>
/// Phase 6 默认文本对比策略实现。
/// 策略说明：
///  1. 以 Neutral 调色板中 (Light=50 / Dark=700) 的 L 作为代表背景亮度 backgroundL。
///  2. 若 backgroundL > 0.55 视为“浅底”→ 采用深色文字层级：Primary≈0.18 / Secondary≈0.48 /
///     Inverse≈0.90 / Disabled≈0.50（alpha 0.75）。
///     否则视为“深底”→ 采用浅色文字层级：Primary≈0.92 / Secondary≈0.68 /
///     Inverse≈0.16 / Disabled≈0.62（alpha 0.78）。
///  3. Chroma 固定 0.010（近中性灰，保证可读），Hue 复用主题 PrimaryHue 保持协调。
///  4. 结果以 source 表达式 oklch:L:C:H + Alpha 输出，由 ThemeManager 解析生成颜色 / Brush。
/// </summary>
public sealed class DefaultContrastAdjuster : IContrastAdjuster
{
    /// <summary>
    /// 根据状态 (Primary / Secondary / Inverse / Disabled) 生成对应 OKLCH 语义资源映射。
    /// </summary>
    /// <param name="theme">当前主题定义（提供调色板与主色基准）。</param>
    /// <param name="fullKey">完整资源键（Av.Brush.Text.*）。</param>
    /// <param name="state">文本状态枚举字符串。</param>
    /// <returns>带有 OKLCH source 的 <see cref="SemanticResource"/>。</returns>
    public SemanticResource MapTextBrush(ThemeDefinition theme, string fullKey, string state)
    {
        // 1. 计算代表背景亮度（与 Surface.Base 的 Neutral 阶一致）
        double backgroundL = 0.6; // 默认兜底
        if (theme.Palettes.TryGetValue("Neutral", out var neutral))
        {
            if (theme.IsDark && neutral.TryGetValue("700", out var n700)) backgroundL = n700.L;
            else if (!theme.IsDark && neutral.TryGetValue("50", out var n50)) backgroundL = n50.L;
        }

        bool lightBackground = backgroundL > 0.55; // 阈值可抽象配置
        double hue = theme.PrimaryBase.H;          // 使用主色 Hue 保持体系统一
        const double chroma = 0.010;               // 固定低色度提升可读性

        // 2. 按背景类别设定主/次文本目标明度
        double primaryL = lightBackground ? 0.18 : 0.92;
        double secondaryL = lightBackground ? 0.48 : 0.68; // Secondary 更靠近背景，层级更低
        double inversePrimaryL = lightBackground ? 0.90 : 0.16; // Inverse 与 Primary 对调
        double disabledL = lightBackground ? 0.50 : 0.62;
        double disabledAlpha = lightBackground ? 0.75 : 0.78; // 保持禁用文字可辨

        double chosenL;      // 选中的目标明度
        double? alpha = null; // 可选透明度
        switch (state)
        {
            case "Primary":
                chosenL = primaryL; break;
            case "Secondary":
                chosenL = secondaryL; break;
            case "Inverse":
                chosenL = inversePrimaryL; break;
            case "Disabled":
                chosenL = disabledL;
                alpha = disabledAlpha; break;
            default:
                chosenL = primaryL; break; // 未知状态回退 Primary
        }

        // 3. 生成 OKLCH Source 表达式 (oklch:L:C:H)
        string src = string.Create(CultureInfo.InvariantCulture, $"oklch:{chosenL:F4}:{chroma:F4}:{hue:F1}");
        return new SemanticResource(fullKey, src, alpha);
    }
}
