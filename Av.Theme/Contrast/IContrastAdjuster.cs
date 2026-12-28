using Av.Theme.Runtime;

namespace Av.Theme.Contrast;

/// <summary>
/// Phase 6: Provide mapping logic for Text.* semantic brushes based on background / theme mode.
/// 文本对比策略接口：负责根据主题与状态生成 Av.Brush.Text.* 的语义颜色映射。
/// </summary>
public interface IContrastAdjuster
{
    /// <summary>
    /// 生成指定文本状态的语义资源（OKLCH 或引用表达式）。
    /// </summary>
    /// <param name="theme">当前主题。</param>
    /// <param name="fullKey">完整资源键（Av.Brush.Text.*）。</param>
    /// <param name="state">状态（Primary / Secondary / Inverse / Disabled 等）。</param>
    /// <returns>语义资源映射。</returns>
    SemanticResource MapTextBrush(ThemeDefinition theme, string fullKey, string state);
}
