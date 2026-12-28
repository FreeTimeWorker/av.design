using System;
using System.Collections.Generic;
using Av.Theme.Runtime;
using Av.Theme.Tokens;
using Av.Theme.Contrast;
using Av.Theme.Semantic.Rules;

namespace Av.Theme.Semantic;

/// <summary>
/// Semantic resource mapping entry point using a composable rule pipeline.
/// 语义资源映射入口：通过一组可组合的规则（按顺序）将 Av.* 资源键映射到具体的语义来源表达式。
/// 规则顺序很关键：越具体的规则应放在前面，最后由全局回退规则保证不会出现未解析键。
/// </summary>
public static class SemanticMapper
{
    // 规则链（顺序：具体 -> 通用 -> 回退）。如需新增组件级规则，插入到更通用规则之前。
    private static readonly List<ISemanticRule> Rules = new()
    {
        // Order matters: specific -> generic -> fallbacks
        new DirectColorVariantRule(),      // 直接色阶颜色 Av.Color.Palette.Step
        new DirectBrushVariantRule(),      // 直接色阶画刷 Av.Brush.Palette.Step （引用对应 Color）
        new SurfaceRule(),                 // 背景层级 Surface.*
        new TextBrushRule(),               // 文本语义 Av.Brush.Text.* (Primary/Secondary/Inverse/Disabled)
        new SelectRule(),                  // Select 组件语义
        new TreeRule(),                    // Tree 组件语义
        new FormRule(),                    // Form 组件语义
        new FormItemRule(),                // FormItem 组件语义
        new DataGridRule(),                // DataGrid 组件语义
        new ButtonRule(),                  // Button 组件语义（放在 DataGrid 与通用前景背景之间）
        new TextBoxRule(),                 // TextBox 组件语义（Outline/Filled/Underline + 状态画刷）
        new NumberInputRule(),             // NumberInput 组件语义（Background/Border/Stepper 区域 + 状态画刷）
        new SliderRule(),                  // Slider 组件语义（Track/Thumb/Tick/Tooltip + 状态画刷）
        new DatePickerRule(),              // DatePicker 组件语义（Trigger/Panel + 状态画刷）
        new DateRangePickerRule(),         // DateRangePicker 组件语义（双月历面板 + 范围选择画刷）
        new TimePickerRule(),              // TimePicker 组件语义（Trigger/Panel + 状态画刷）
        new CheckBoxRule(),                // CheckBox 组件语义（Background/Border/Check/Foreground/Focus + 状态画刷）
        new RadioButtonRule(),             // RadioButton 组件语义（Background/Border/Dot/Foreground/Focus + 状态画刷 + Button 变体）
        new SwitchRule(),                  // Switch 组件语义（Track/Border/Thumb/Foreground/Focus/LoadingRing/StatusIcon + 状态画刷）
        new TooltipRule(),                 // Tooltip 组件语义（Background/Foreground/Border/Arrow/Shadow）
        new ToastRule(),                   // Toast 组件语义（Background/Foreground/Border/Icon/CloseButton/ProgressBar/Type）
        new DialogRule(),                   // Dialog 组件语义（Background/Foreground/Border/Mask/Shadow/Title/CloseButton/Button/MessageBox.Icon）
        new DrawerRule(),                    // Drawer 组件语义（Background/Foreground/Border/Mask/Shadow/Title/CloseButton）
        new ProgressRule(),                  // Progress 组件语义（Track/Circle/Text + 状态画刷）
        new NotificationRule(),              // Notification 组件语义（Bg/Border/Title/Message/Icon）
        new AlertRule(),                     // Alert 组件语义（类型化浅色底/边框/文字/图标，Light/Dark 分支）
        new ResultRule(),                    // Result 组件语义（状态化大图标/文字配色）
        new TopMenuRule(),                   // TopMenu 组件语义（浅灰交互 + 浅主色轻选中，覆盖通用推导的实色块）
        new NavMenuRule(),                   // NavMenu 组件语义（侧边栏轻选中：浅主色底 + 主色文字）
        new PaginationRule(),                // Pagination 组件语义（轻选中 + 中性灰交互，覆盖通用推导）
        new GenericComponentBrushRule(),     // 通用组件语义（按命名约定自动推导；试点接管 Skeleton/Empty/Loading）
        new GenericBackgroundForegroundRule(), // 通用 Background / Foreground 回退
        new ColorFallbackRule(),           // Color 通用回退（palette:Name:500）
        new BrushFallbackRule(),           // Brush 通用回退（映射到同名 Color）
        new GlobalFallbackRule()           // 全局兜底（Primary:500）
    };

    /// <summary>
    /// 构建所有资源键的语义映射。
    /// </summary>
    /// <param name="theme">当前主题（用于暗/亮模式与调色板数据）。</param>
    /// <param name="graph">由 keys.toml 解析得到的 TokenGraph（包含资源键集合与 literal 值）。</param>
    /// <param name="contrast">可选文本对比度调整器；为空时使用默认实现。</param>
    /// <returns>key -> SemanticResource 映射字典。</returns>
    public static Dictionary<string, SemanticResource> Map(ThemeDefinition theme, TokenGraph graph, IContrastAdjuster? contrast = null)
    {
        contrast ??= new DefaultContrastAdjuster();
        var result = new Dictionary<string, SemanticResource>(StringComparer.OrdinalIgnoreCase);
        foreach (var key in graph.ResourceKeys)
        {
            // 对每个 Av.* 资源键进行规则匹配。
            result[key] = MapSingle(theme, key, contrast);
        }

        // 覆盖/追加非颜色类 literal 资源（字体、尺寸、厚度、圆角、数字等），格式统一为 literal:rawValue。
        foreach (var kv in graph.LiteralValues)
        {
            result[kv.Key] = new SemanticResource(kv.Key, $"literal:{kv.Value}");
        }
        return result;
    }

    /// <summary>
    /// 对单个资源键执行规则链匹配。
    /// </summary>
    private static SemanticResource MapSingle(ThemeDefinition theme, string key, IContrastAdjuster contrast)
    {
        var segments = key.Split('.', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length < 3 || segments[0] != "Av")
            return new SemanticResource(key, "palette:Primary:500"); // 非规范键：直接回退

        foreach (var rule in Rules)
        {
            if (rule.TryMap(theme, contrast, key, segments, out var mapped))
                return mapped; // 命中首个适用规则立即返回
        }

        // 理论上不会达到（GlobalFallbackRule 永远返回 true），此处再次兜底。
        return new SemanticResource(key, "palette:Primary:500");
    }
}
