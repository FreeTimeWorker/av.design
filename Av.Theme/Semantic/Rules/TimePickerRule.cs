using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// TimePicker 组件语义规则：覆盖 Av.Brush.TimePicker.* 全部画刷键。
/// <para>模板可见的 6 个键（TimePicker.Base.axaml）+ 触发按钮 5 个键 + 弹出面板 13 个键。</para>
/// <para>设计原则：Background/Foreground 家族按暗/亮模式选择 Neutral 浅/深阶；Border 家族用 Neutral 描边色，
/// Error 用 Error 调色板，Focus 用 Primary 调色板，Icon/Trigger 颜色用 Neutral 中段，Selected 用 Primary 调色板并带 alpha。</para>
/// </summary>
internal sealed class TimePickerRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "TimePicker")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                // ---- 触发器整体外观（TimePicker 段） ----
                "Background"          => new SemanticResource(key, dark ? "palette:Neutral:100" : "palette:Neutral:50"),
                "Foreground"          => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Foreground.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:400", 0.6),
                "Border"              => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:300"),
                "Border.Focus"        => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),
                "Border.Error"        => new SemanticResource(key, "palette:Error:500"),
                "Border.Disabled"     => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:300", 0.5),
                "Placeholder"         => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:400", 0.7),

                // ---- 触发按钮：图标颜色 (Trigger.Icon 段) ----
                "Trigger.Icon.Default"  => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:600"),
                "Trigger.Icon.Hover"    => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Trigger.Icon.Pressed"  => new SemanticResource(key, "palette:Primary:500"),
                "Trigger.Icon.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:400", 0.5),

                // ---- 触发按钮：背景 (Trigger.Background 段) ----
                "Trigger.Background.Hover"   => new SemanticResource(key, dark ? "palette:Neutral:200" : "palette:Neutral:100"),
                "Trigger.Background.Pressed" => new SemanticResource(key, dark ? "palette:Primary:700" : "palette:Primary:100"),

                // ---- 弹出面板 (Panel 段) ----
                "Panel.Background" => new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF"),
                "Panel.Border"     => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:200"),
                "Panel.Shadow"     => new SemanticResource(key, "#000000", 0.15),
                "Panel.Divider"    => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:200"),

                // ---- 面板列标题 ----
                "Panel.Column.Header.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:500"),

                // ---- 面板时间项 ----
                "Panel.Item.Foreground"           => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Panel.Item.Foreground.Muted"     => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:400", 0.7),
                "Panel.Item.Foreground.Disabled"  => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:300", 0.6),
                "Panel.Item.Foreground.Selected"  => new SemanticResource(key, "#FFFFFF"),
                "Panel.Item.Background.Hover"     => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:100"),
                "Panel.Item.Background.Selected"  => new SemanticResource(key, "palette:Primary:500"),

                // ---- 面板 Shortcut 列 ----
                "Panel.Shortcut.Foreground"      => new SemanticResource(key, dark ? "palette:Neutral:200" : "palette:Neutral:700"),
                "Panel.Shortcut.Foreground.Hover"=> new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Panel.Shortcut.Background.Hover" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:100"),
                "Panel.Shortcut.Background.Pressed" => new SemanticResource(key, dark ? "palette:Primary:700" : "palette:Primary:100"),

                _ => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300")
            };
            return true;
        }
        mapped = null!; return false;
    }
}