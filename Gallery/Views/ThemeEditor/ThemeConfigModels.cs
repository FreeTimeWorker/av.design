using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Avalonia.Media;
using Av.Theme.Coloring;
using Av.Theme.Runtime;

namespace AvGallery.Views.ThemeEditor;

/// <summary>可编辑值类型（决定行内编辑控件与覆盖写法）。</summary>
public enum ConfigValueKind
{
    Color,      // 颜色：#hex / palette:Role:step 简写 Role:step / 其它表达式
    Number,     // 单数值：字号/尺寸/圆角/时长(ms)/间距 px
    Thickness,  // 厚度/内边距："a" / "a,b" / "l,t,r,b"
    Text,       // 自由文本（字体族等）
    ReadOnly    // 仅展示 + 恢复（几何/阴影/过渡 DSL）
}

/// <summary>组件配置项（行内可编辑）。</summary>
public sealed class ThemeConfigItem
{
    public string FullKey { get; init; } = "";
    public string Display { get; init; } = "";   // 可读名（如 "背景·悬停" / "最大宽度"）
    public ConfigValueKind Kind { get; init; }
    public IBrush? PreviewBrush { get; init; }   // 颜色项：解析后色块
    public string ValueText { get; init; } = ""; // 当前值（hex / literal 文本）
    public string Describe { get; init; } = "";  // 来源描述
    public bool IsOverride { get; init; }
}

/// <summary>配置分组（按键类别，如 颜色 / 尺寸与间距 / 圆角…）。</summary>
public sealed class ThemeConfigGroup
{
    public string Title { get; init; } = "";
    public IReadOnlyList<ThemeConfigItem> Items { get; init; } = Array.Empty<ThemeConfigItem>();
    public bool HasOverrides => Items.Any(i => i.IsOverride);
}

/// <summary>
/// 组件配置面板模型：把某组件「随主题的全部令牌键」翻译成用户可读配置项并分组。
/// 键名 → 可读名采用语义词典翻译（词级映射，组件键尾部词汇可穷举），零手工键级映射表——
/// 新组件/新键自动获得可读名（未收录词保留英文原样，永不遗漏、绝不死键）。
/// </summary>
public static class ThemeConfigMapper
{
    /// <summary>组件树顺序（对齐 keys.toml include 序，仅影响托盘/树展示次序）。</summary>
    public static readonly string[] Components =
    {
        "Select", "DataGrid", "Button", "FormItem", "Tree", "Form", "TextBox", "CheckBox",
        "RadioButton", "NumberInput", "Slider", "DatePicker", "DateRangePicker", "TimePicker",
        "Switch", "Tooltip", "Toast", "Dialog", "Drawer", "Progress", "Skeleton", "Empty",
        "Loading", "Notification", "Breadcrumb", "Dropdown", "NavMenu", "Steps", "Tabs",
        "TopMenu", "Alert", "Avatar", "Badge", "Card", "Divider", "Result", "Space", "Tag",
        "SelectTable", "SelectTree"
    };

    /// <summary>主题中实际存在令牌键的组件名（按 Components 次序），托盘只列这些。</summary>
    public static IReadOnlyList<string> GetAvailableComponents(ThemeDefinition theme)
    {
        // 非组件的第二段：调色板角色 / 语义全局 / 类别名 / 全局短值档
        var excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Primary", "Secondary", "Neutral", "Info", "Success", "Warning", "Error",
            "Surface", "Text", "FontFamily", "FontSize", "Double", "Thickness", "Corner",
            "Duration", "Easing", "Transition", "Geometry", "BoxShadows",
            "XS", "SM", "MD", "LG", "XL", "Base", "Mono"
        };
        var present = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var key in theme.Semantic.Keys)
        {
            var seg = key.Split('.', StringSplitOptions.RemoveEmptyEntries);
            if (seg.Length >= 3 && seg[0] == "Av" && !excluded.Contains(seg[2]))
                present.Add(seg[2]);
        }
        var order = Components.Where(present.Contains).ToList();
        // 兜底：Components 未收录但确实存在的组件段按字母追加
        foreach (var name in present.OrderBy(n => n, StringComparer.OrdinalIgnoreCase))
            if (!order.Contains(name, StringComparer.OrdinalIgnoreCase))
                order.Add(name);
        return order;
    }


    // ---------- 键类别 → 组 ----------
    private static readonly Dictionary<string, string> CategoryGroup = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Brush"] = "颜色", ["Color"] = "颜色",
        ["Double"] = "尺寸与间距", ["FontSize"] = "字号",
        ["Corner"] = "圆角", ["Thickness"] = "厚度与内边距",
        ["FontFamily"] = "字体", ["Duration"] = "时长(毫秒)",
        ["Easing"] = "缓动", ["Transition"] = "过渡动画",
        ["Geometry"] = "图标几何", ["BoxShadows"] = "阴影"
    };

    // ---------- 语义词典（词级翻译） ----------
    private static readonly Dictionary<string, string> Dict = new(StringComparer.OrdinalIgnoreCase)
    {
        // 主视觉词
        ["Background"] = "背景", ["Bg"] = "背景", ["Border"] = "边框", ["Foreground"] = "文字",
        ["Watermark"] = "占位文字", ["Placeholder"] = "占位文字", ["Accent"] = "强调文字",
        ["Text"] = "文字", ["TextFg"] = "说明文字", ["Title"] = "标题", ["Message"] = "内容",
        ["Label"] = "标签文字", ["Check"] = "勾选", ["Icon"] = "图标", ["Indicator"] = "指示条",
        ["Arrow"] = "箭头", ["Mark"] = "刻度", ["Track"] = "轨道", ["Thumb"] = "滑块",
        ["Tick"] = "刻度线", ["Tooltip"] = "提示", ["Separator"] = "分隔线", ["Divider"] = "分割线",
        ["Ripple"] = "水波", ["Shadow"] = "阴影", ["Fill"] = "填充", ["Solid"] = "实底",
        ["Soft"] = "浅底", ["Outline"] = "描边", ["Ghost"] = "幽灵", ["Mask"] = "遮罩",
        // 结构词
        ["Popup"] = "弹出层", ["Dropdown"] = "下拉面板", ["Panel"] = "面板", ["Header"] = "表头",
        ["Row"] = "行", ["Cell"] = "单元格", ["Item"] = "项", ["Tag"] = "标签", ["Close"] = "关闭",
        ["Clear"] = "清除", ["Star"] = "星级", ["Dot"] = "圆点", ["Avatar"] = "头像",
        ["Spinner"] = "指示器", ["Ring"] = "圆环", ["Status"] = "状态", ["Count"] = "计数",
        ["Page"] = "分页", ["Nav"] = "导航", ["Menu"] = "菜单", ["SubMenu"] = "子菜单",
        ["Option"] = "选项", ["Section"] = "区块", ["Card"] = "卡片", ["Body"] = "主体",
        // 状态词
        ["Hover"] = "悬停", ["Pressed"] = "按下", ["Selected"] = "选中", ["Checked"] = "选中",
        ["Indeterminate"] = "半选", ["Focus"] = "焦点", ["Disabled"] = "禁用", ["Error"] = "错误",
        ["ReadOnly"] = "只读", ["Loading"] = "加载", ["Empty"] = "空态", ["Active"] = "激活",
        ["Open"] = "展开", ["Collapsed"] = "折叠", ["Expanded"] = "展开", ["Normal"] = "常规",
        // 数值词（Max/Min 前缀自然序即中文语序）
        ["Max"] = "最大", ["Min"] = "最小", ["Width"] = "宽度", ["Height"] = "高度",
        ["Size"] = "尺寸", ["Gap"] = "间距", ["Spacing"] = "间距", ["Padding"] = "内边距",
        ["Margin"] = "外边距", ["Radius"] = "圆角", ["Opacity"] = "不透明度", ["Duration"] = "时长",
        ["Weight"] = "字重", ["LineHeight"] = "行高", ["Stroke"] = "描边粗", ["Left"] = "左",
        ["Right"] = "右", ["Top"] = "上", ["Bottom"] = "下", ["BorderWidth"] = "边框宽",
        // 档位/角色（出现在状态后缀时）
        ["XS"] = "极小", ["SM"] = "小", ["MD"] = "中", ["LG"] = "大", ["XL"] = "特大",
        ["Info"] = "信息", ["Success"] = "成功", ["Warning"] = "警告",
        ["On"] = "开", ["Off"] = "关", ["Base"] = "基础", ["Container"] = "容器", ["Raised"] = "浮起",
        // 常用补充词（组件主视觉词，避免英文直出）
        ["Check"] = "勾", ["Checkbox"] = "复选框", ["Radio"] = "单选", ["Box"] = "框",
        ["Circle"] = "圆形", ["Bar"] = "条", ["Line"] = "线", ["Corner"] = "圆角",
        ["Add"] = "添加", ["Remove"] = "移除", ["Input"] = "输入", ["Search"] = "搜索",
        ["Next"] = "下一个", ["Prev"] = "上一个", ["Progress"] = "进度", ["Value"] = "值",
        ["Ring"] = "圆环", ["Point"] = "圆点", ["Marker"] = "标记", ["Slider"] = "滑块",
        ["Segment"] = "分段", ["Breadcrumb"] = "面包屑", ["Steps"] = "步骤", ["Drawer"] = "抽屉"
    };

    // 主词顺序：组内项按「主视觉词 → 状态词」稳定排序，避免字母序乱跳
    private static readonly string[] MainWordOrder =
    {
        "Background","Bg","Border","Foreground","Text","Watermark","Placeholder","Accent","Icon",
        "Track","Thumb","Option","Item","Row","Header","Panel","Dropdown","Popup","Tag","Close",
        "Clear","Arrow","Separator","Divider","Mask","Shadow"
    };

    private static readonly string[] StateOrder =
    {
        "Normal","Hover","Focus","Pressed","Selected","Checked","Indeterminate","Active",
        "Open","Expanded","Collapsed","Error","Disabled","ReadOnly","Loading","Empty"
    };

    private static readonly Regex CamelSplit = new("([A-Z]+(?![a-z])|[A-Z][a-z0-9]+|[a-z0-9]+)", RegexOptions.Compiled);

    public static IReadOnlyList<ThemeConfigGroup> BuildForComponent(ThemeDefinition theme, ThemeOverrides overrides, string component)
    {
        // 该组件的全部语义键 = 第二段 == 组件名
        var keys = theme.Semantic.Keys
            .Where(k => SegmentsOf(k) is { Length: >= 3 } s && s[0] == "Av" &&
                        string.Equals(s[2], component, StringComparison.OrdinalIgnoreCase))
            .OrderBy(k => k, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var buckets = new Dictionary<string, List<ThemeConfigItem>>(StringComparer.Ordinal);
        foreach (var key in keys)
        {
            var seg = SegmentsOf(key)!;
            var cat = seg[1];
            var groupName = CategoryGroup.TryGetValue(cat, out var g) ? g : "其他";
            var item = BuildItem(theme, overrides, key, seg, cat);
            if (item == null) continue;
            if (!buckets.TryGetValue(groupName, out var list))
                buckets[groupName] = list = new List<ThemeConfigItem>();
            list.Add(item);
        }

        return buckets
            .Select(b => new ThemeConfigGroup
            {
                Title = b.Key,
                Items = b.Value.OrderBy(ItemOrder).ThenBy(i => i.Display, StringComparer.Ordinal).ToList()
            })
            .OrderBy(g => GroupOrder(g.Title))
            .ToList();
    }

    private static string[]? SegmentsOf(string key) => key.Split('.', StringSplitOptions.RemoveEmptyEntries);

    private static ThemeConfigItem? BuildItem(ThemeDefinition theme, ThemeOverrides overrides, string key, string[] seg, string cat)
    {
        if (!theme.Semantic.TryGetValue(key, out var sr)) return null;

        var kind = KindOf(cat, sr);
        var tail = string.Join('.', seg.Skip(3));
        var display = TranslateTail(tail, cat);

        string valueText;
        IBrush? preview = null;
        if (kind == ConfigValueKind.Color)
        {
            var hex = ResolveColor(theme, sr);
            if (hex != null)
            {
                preview = new SolidColorBrush(Color.Parse(hex));
                valueText = sr.Source.StartsWith("#") ? sr.Source : hex;
            }
            else
            {
                valueText = sr.Source;
            }
        }
        else
        {
            valueText = sr.Source.StartsWith("literal:", StringComparison.OrdinalIgnoreCase)
                ? sr.Source["literal:".Length..]
                : sr.Source;
        }

        return new ThemeConfigItem
        {
            FullKey = key,
            Display = display,
            Kind = kind,
            PreviewBrush = preview,
            ValueText = valueText,
            Describe = SemanticImpact.DescribeSource(sr.Source),
            IsOverride = overrides.Overrides.ContainsKey(key)
        };
    }

    /// <summary>来源表达式 → 解析后颜色（#AARRGGBB；递归解 color:/brush: 引用，环深保护）。</summary>
    public static string? ResolveColor(ThemeDefinition theme, SemanticResource sr)
    {
        var resolved = ResolveSource(theme, sr.Source, 0);
        if (resolved == null) return null;
        var color = resolved.Value;
        if (sr.Alpha is >= 0 and <= 1)
            color = Color.FromArgb((byte)Math.Round(sr.Alpha.Value * 255), color.R, color.G, color.B);
        return $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";
    }

    private static Color? ResolveSource(ThemeDefinition theme, string source, int depth)
    {
        if (depth > 4 || string.IsNullOrWhiteSpace(source)) return null;
        try
        {
            if (source.StartsWith("palette:", StringComparison.OrdinalIgnoreCase))
            {
                var p = source.Split(':');
                if (p.Length == 3 && theme.Palettes.TryGetValue(p[1], out var steps)
                    && steps.TryGetValue(p[2], out var oklch))
                    return oklch.ToRgb();
            }
            else if (source.StartsWith("#"))
            {
                return Color.Parse(source);
            }
            else if (source.StartsWith("oklch:", StringComparison.OrdinalIgnoreCase))
            {
                var p = source.Split(':');
                if (p.Length == 4
                    && double.TryParse(p[1], out var l) && double.TryParse(p[2], out var c) && double.TryParse(p[3], out var h))
                    return new OklchColor(l, c, h).ToRgb();
            }
            else if (source.StartsWith("color:", StringComparison.OrdinalIgnoreCase)
                     || source.StartsWith("brush:", StringComparison.OrdinalIgnoreCase))
            {
                var refKey = source[(source.IndexOf(':') + 1)..];
                if (theme.Semantic.TryGetValue(refKey, out var refSr))
                    return ResolveSource(theme, refSr.Source, depth + 1);
            }
        }
        catch { /* 解析失败视为不可预览 */ }
        return null;
    }

    private static ConfigValueKind KindOf(string cat, SemanticResource sr)
    {
        if (sr.Source.StartsWith("literal:", StringComparison.OrdinalIgnoreCase))
        {
            return cat switch
            {
                "Double" or "FontSize" or "Corner" or "Duration" => ConfigValueKind.Number,
                "Thickness" => ConfigValueKind.Thickness,
                _ => ConfigValueKind.Text
            };
        }
        if (cat is "Brush" or "Color") return ConfigValueKind.Color;
        return sr.Source.StartsWith("palette:", StringComparison.OrdinalIgnoreCase) || sr.Source.StartsWith("#")
            ? ConfigValueKind.Color
            : ConfigValueKind.ReadOnly;
    }

    /// <summary>键尾（含类别前缀的完整片段）→ 可读中文名。词级翻译，未收录词保留原文。</summary>
    private static string TranslateTail(string tail, string cat)
    {
        if (string.IsNullOrEmpty(tail)) return TranslateWord(cat) + "值";

        var segs = tail.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Join('·', segs.Select(TranslateSegment));
    }

    private static string TranslateSegment(string segment)
    {
        // 整段词优先（LineHeight → 行高；BorderWidth → 边框宽），未命中再 camel 分词逐词译
        if (Dict.TryGetValue(segment, out var whole)) return whole;
        var words = CamelSplit.Matches(segment).Select(m => m.Value).ToList();
        if (words.Count == 0) return segment;
        return string.Join("", words.Select(w => TranslateWord(w)));
    }

    private static string TranslateWord(string word)
    {
        if (Dict.TryGetValue(word, out var zh)) return zh;
        return word; // 未收录词保留英文（可读性足够，绝不隐藏键信息）
    }

    // ---------- 排序 ----------
    private static int GroupOrder(string title) => title switch
    {
        "颜色" => 0, "尺寸与间距" => 1, "圆角" => 2, "厚度与内边距" => 3,
        "字号" => 4, "字体" => 5, "时长(毫秒)" => 6, "阴影" => 7, "图标几何" => 8,
        "缓动" => 9, "过渡动画" => 10, _ => 99
    };

    private static int ItemOrder(ThemeConfigItem item)
    {
        // 用完整键尾首段主词 + 状态词排位
        var tail = item.Display.Split('·', 2)[0];
        int score = 0;
        // 中文词典反向查找原词很难——直接基于键尾原始段？ConfigItem 不含尾词数组。
        // 简化：颜色组按 Display 前段是否含 背景/边框/文字 等关键词打分，其余字母序（已由 ThenBy 兜底）。
        if (tail.Contains("背景")) score = 0;
        else if (tail.Contains("边框")) score = 10;
        else if (tail.Contains("文字") || tail.Contains("强调")) score = 20;
        else if (tail.Contains("图标") || tail.Contains("勾选") || tail.Contains("箭头")) score = 30;
        else score = 50;
        // 状态次排序：含「悬停/焦点/选中…」的排到基础之后但保序
        foreach (var (i, s) in StateOrder.Select((s, i) => (i, s)))
            if (item.Display.Contains(s)) return score * 100 + i * 10;
        return score * 100 + 5; // 无状态词（基础态）排状态之前
    }
}
