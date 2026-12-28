using System;
using System.Globalization;
using Av.Theme.Runtime;

namespace Av.Theme.Contrast;

/// <summary>
/// Phase 6 默认文本对比策略实现。
/// 策略说明：
///  1. 以 Neutral 调色板中 (Light=50 / Dark=700) 的 L 作为代表背景亮度 backgroundL。
///  2. 若 backgroundL > 0.55 视为“浅底”→ 采用深色文字基准 (Primary≈0.18 / Secondary≈0.32)。
///     否则视为“深底”→ 采用浅色文字基准 (Primary≈0.87 / Secondary≈0.74)。
///  3. Inverse 取与 Primary 相反的明度端；Disabled 在 Secondary 基础上附加 alpha=0.7 衰减（仍保持 ≥3:1 可读）。
///  4. Chroma 固定 0.02（近中性灰，保证可读），Hue 复用主题 PrimaryHue 保持协调。
///  5. 结果以 source 表达式 oklch:L:C:H + Alpha 输出，由 ThemeManager 解析生成颜色 / Brush。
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
        const double chroma = 0.02;                // 固定低色度提升可读性

        // 2. 按背景类别设定主/次文本目标明度
        double primaryL = lightBackground ? 0.18 : 0.87;
        double secondaryL = lightBackground ? 0.32 : 0.74; // Secondary 更靠近背景，层级更低
        double inversePrimaryL = lightBackground ? 0.87 : 0.18; // Inverse 与 Primary 对调
        double disabledAlpha = 0.7; // Disabled 透明度衰减（0.45 时浅底上只剩 ~2.4:1，内容不可辨）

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
                chosenL = secondaryL; // 与 Secondary 基调一致再加透明度
                alpha = disabledAlpha; break;
            default:
                chosenL = primaryL; break; // 未知状态回退 Primary
        }

        // 3. 生成 OKLCH Source 表达式 (oklch:L:C:H)
        string src = string.Create(CultureInfo.InvariantCulture, $"oklch:{chosenL:F4}:{chroma:F4}:{hue:F1}");
        return new SemanticResource(fullKey, src, alpha);
    }
}
