using System.Linq;
using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// NumberInput 组件语义规则：映射 Av.Brush.NumberInput.* 到中性/主色/错误色调色板并附加状态 Alpha。
/// 覆盖整体 Background / Border(默认/Hover/Focus/Error/Disabled) / Foreground / Foreground.Disabled /
/// Placeholder / ErrorBorder，以及 Stepper 区域的 Background / Foreground (默认/Hover/Pressed/Disabled) /
/// Up.Hover / Down.Hover / Border / Separator。Stepper 区域与 AvTextBox 共享边框，故 Stepper.Border 继承自 Border 状态。
/// </summary>
internal sealed class NumberInputRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "NumberInput")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                // ---- 整体背景 (默认 Outline 变体)：纸面纯色（亮=纯白 / 暗=纯深灰） ----
                "Background" => new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF"),

                // ---- Filled 变体背景：有底感的输入面，比纸面低一档 ----
                "Background.Filled" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:100"),
                "Background.Filled.Hover" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:100"),
                "Background.Filled.Focus" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:100"),

                // ---- 外框 ----
                "Border" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:300"),
                "Border.Hover" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),
                "Border.Focus" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),
                "Border.Error" => new SemanticResource(key, "palette:Error:500"),
                "Border.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:300", 0.5),

                // ---- 文本前景 ----
                "Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Foreground.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:400", 0.6),

                // ---- Placeholder（代理到内部 AvTextBox，与 TextBox.Placeholder 同源） ----
                "Placeholder" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:400", 0.7),

                // ---- ErrorBorder（兼容别名，与 Border.Error 同义） ----
                "ErrorBorder" => new SemanticResource(key, "palette:Error:500"),

                // ---- Stepper 区域背景：默认比纸面低一档，交互态用中性/主色叠加 ----
                "Stepper.Background.Default" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:100"),
                "Stepper.Background.Hover" => new SemanticResource(key, dark ? "#FFFFFF" : "#000000", dark ? 0.12 : 0.08),
                "Stepper.Background.Pressed" => new SemanticResource(key, "palette:Primary:500", dark ? 0.30 : 0.18),
                "Stepper.Background.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:100", 0.5),

                // ---- Stepper 箭头前景 ----
                "Stepper.Foreground.Default" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:600"),
                "Stepper.Foreground.Hover" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Stepper.Foreground.Pressed" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Primary:600"),
                "Stepper.Foreground.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:400", 0.5),

                // ---- Stepper 上面板/下面板 悬停（保留区分上下两段的可能） ----
                "Stepper.Up.Hover" => new SemanticResource(key, dark ? "#FFFFFF" : "#000000", dark ? 0.12 : 0.08),
                "Stepper.Down.Hover" => new SemanticResource(key, dark ? "#FFFFFF" : "#000000", dark ? 0.12 : 0.08),

                // ---- Stepper 与 AvTextBox 之间的边框/分隔线 ----
                "Stepper.Border" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:300"),
                "Stepper.Separator" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:300", 0.6),

                _ => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300")
            };
            return true;
        }
        mapped = null!; return false;
    }
}
