using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Av.Theme.Coloring;
using Av.Theme.Runtime;
using Tomlyn;
using Tomlyn.Model;

namespace Av.Theme.Serialization;

/// <summary>
/// Phase 5: Serialize/Deserialize ThemeDefinition to/from TOML (*.theme.toml).
/// 主题序列化工具：负责 ThemeDefinition 与 TOML 文本 (*.theme.toml) 之间的互相转换。
/// 格式结构：
///  [theme] 基础信息 name / dark / primary(l,c,h)
///  [palette.*] 各调色板下 50..900 的 OKLCH 值 (l,c,h)
///  [semantic] 语义键 -> { from = sourceExpression, alpha = optional }
/// </summary>
public static class ThemeTomlSerializer
{
    /// <summary>
    /// 将 ThemeDefinition 序列化为 TOML 字符串。
    /// </summary>
    public static string Serialize(ThemeDefinition theme)
    {
        var root = new TomlTable();
        var themeTable = new TomlTable
        {
            ["name"] = theme.Name,
            ["dark"] = theme.IsDark,
            ["primary"] = new TomlTable { ["l"] = theme.PrimaryBase.L, ["c"] = theme.PrimaryBase.C, ["h"] = theme.PrimaryBase.H }
        };
        root["theme"] = themeTable;

        // Palettes: palette.{Name}
        foreach (var (paletteName, steps) in theme.Palettes.OrderBy(p => p.Key))
        {
            var palTable = new TomlTable();
            foreach (var (variant, oklch) in steps.OrderBy(s => PadNumeric(s.Key)))
            {
                palTable[variant] = new TomlTable { ["l"] = oklch.L, ["c"] = oklch.C, ["h"] = oklch.H };
            }
            root[$"palette.{paletteName}"] = palTable;
        }

        // Semantic: semantic.{Key} = { from = ..., alpha? = ... }
        var semanticTable = new TomlTable();
        foreach (var kv in theme.Semantic.OrderBy(k => k.Key))
        {
            var sr = kv.Value;
            var entry = new TomlTable { ["from"] = sr.Source };
            if (sr.Alpha is >= 0 and <= 1) entry["alpha"] = sr.Alpha;
            semanticTable[kv.Key] = entry;
        }
        root["semantic"] = semanticTable;

        return Tomlyn.TomlSerializer.Serialize(root);
    }

    /// <summary>
    /// 从 TOML 字符串反序列化为 ThemeDefinition。
    /// </summary>
    public static ThemeDefinition Deserialize(string toml)
    {
        TomlTable root;
        try
        {
            root = Tomlyn.TomlSerializer.Deserialize<TomlTable>(toml)
                ?? throw new FormatException("Invalid TOML root");
        }
        catch (Tomlyn.TomlException tex)
        {
            throw new FormatException($"theme.toml parse error: {tex.Message}", tex);
        }

        if (!root.TryGetValue("theme", out var themeObj) || themeObj is not TomlTable themeTable)
            throw new FormatException("Missing [theme] table");

        string name = themeTable.TryGetValue("name", out var nObj) ? nObj?.ToString() ?? "Unnamed" : "Unnamed";
        bool isDark = themeTable.TryGetValue("dark", out var dObj) && dObj is bool b && b;

        OklchColor primaryBase = new(0.6231, 0.1880, 259.8); // 默认主色基准（#3B82F6）
        if (themeTable.TryGetValue("primary", out var pObj) && pObj is TomlTable pTable)
        {
            double l = GetDouble(pTable, "l", 0.6231);
            double c = GetDouble(pTable, "c", 0.1880);
            double h = GetDouble(pTable, "h", 259.8);
            primaryBase = new OklchColor(l, c, h);
        }

        // 解析 palette.* 表
        var palettes = new Dictionary<string, Dictionary<string, OklchColor>>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in root.ToList())
        {
            if (kv.Key.StartsWith("palette.", StringComparison.OrdinalIgnoreCase) && kv.Value is TomlTable palTable)
            {
                var paletteName = kv.Key.Substring("palette.".Length);
                var dict = new Dictionary<string, OklchColor>(StringComparer.OrdinalIgnoreCase);
                foreach (var stepKv in palTable)
                {
                    if (stepKv.Value is TomlTable stepTable)
                    {
                        double l = GetDouble(stepTable, "l", 0);
                        double c = GetDouble(stepTable, "c", 0);
                        double h = GetDouble(stepTable, "h", 0);
                        dict[stepKv.Key] = new OklchColor(l, c, h);
                    }
                }
                palettes[paletteName] = dict;
            }
        }

        // 解析 [semantic]
        var semantic = new Dictionary<string, SemanticResource>(StringComparer.OrdinalIgnoreCase);
        if (root.TryGetValue("semantic", out var semObj) && semObj is TomlTable semTable)
        {
            foreach (var kv in semTable)
            {
                if (kv.Value is TomlTable srTable)
                {
                    var from = srTable.TryGetValue("from", out var fromObj) ? fromObj?.ToString() ?? "" : "";
                    double? alpha = null;
                    if (srTable.TryGetValue("alpha", out var aObj) && double.TryParse(aObj.ToString(), out var ad))
                        alpha = ad;
                    if (string.IsNullOrWhiteSpace(from)) continue; // 忽略无来源
                    semantic[kv.Key] = new SemanticResource(kv.Key, from, alpha);
                }
            }
        }

        return new ThemeDefinition(name, isDark, primaryBase, palettes, semantic);
    }

    /// <summary>序列化并写入文件。</summary>
    public static void SerializeToFile(ThemeDefinition theme, string path)
    {
        File.WriteAllText(path, Serialize(theme));
    }

    /// <summary>从文件读取并反序列化。</summary>
    public static ThemeDefinition DeserializeFile(string path) => Deserialize(File.ReadAllText(path));

    // 对纯数字色阶排序时补零，如 50 -> 0050，保证字符串排序与数值排序一致。
    private static string PadNumeric(string key)
    {
        if (int.TryParse(key, out var n)) return n.ToString("D4");
        return key;
    }

    // 容错获取 double（支持 long / string）。
    private static double GetDouble(TomlTable table, string key, double def)
    {
        if (table.TryGetValue(key, out var obj))
        {
            if (obj is double d) return d;
            if (obj is long l) return l;
            if (double.TryParse(obj.ToString(), out var p)) return p;
        }
        return def;
    }
}
