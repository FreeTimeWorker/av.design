using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Tomlyn;
using Tomlyn.Model;

namespace Av.Theme.Runtime;

/// <summary>
/// 用户主题覆盖文件（*.user.toml）的加载/保存（D2 + G4.3，schema 见需求文档 §4.2 / v0.2 档级通道）。
/// 格式：
///   [meta]     name = "主题名"
///   [base]     Primary = "#3F65F5"            # L1 角色基准色覆盖（可选）
///   [palette]  "Primary.500" = "#3F65F5"      # L2 色阶逐档覆盖（可选）
///   [override] "Av.Brush.Select.Background" = { from = "palette:Neutral:100", alpha = 0.9 }
/// 只存改动；from 语法与 SemanticResource.Source 一致（D6，四处同一语言）。
/// </summary>
public static class ThemeUserFile
{
    private static readonly HashSet<string> KnownRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Primary", "Secondary", "Neutral", "Info", "Success", "Warning", "Error"
    };

    /// <summary>10 档档位名（与 PaletteGenerator 一致；校验 + 稳定输出用）。</summary>
    private static readonly string[] PaletteStepNames =
        { "50", "100", "200", "300", "400", "500", "600", "700", "800", "900" };

    /// <summary>从 *.user.toml 解析覆盖集。文件缺失抛 FileNotFoundException；格式/值非法抛 FormatException。</summary>
    public static ThemeOverrides Load(string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException("User theme file not found", path);
        return Parse(File.ReadAllText(path), path);
    }

    /// <summary>从 TOML 文本解析覆盖集（内存态，供测试/粘贴导入）。</summary>
    public static ThemeOverrides Parse(string toml, string? sourceName = null)
    {
        sourceName ??= "<memory>";
        TomlTable root;
        try
        {
            root = TomlSerializer.Deserialize<TomlTable>(toml) ?? throw new FormatException("Invalid TOML root");
        }
        catch (TomlException tex)
        {
            throw new FormatException($"user.toml parse error ({sourceName}): {tex.Message}", tex);
        }

        var overrides = new ThemeOverrides();

        // [meta] name
        if (root.TryGetValue("meta", out var metaObj) && metaObj is TomlTable metaTable)
        {
            if (metaTable.TryGetValue("name", out var nObj) && nObj is string name)
                overrides.Name = name;
        }

        // [base] 角色基准色（hex）
        if (root.TryGetValue("base", out var baseObj) && baseObj is TomlTable baseTable)
        {
            foreach (var kv in baseTable)
            {
                if (!KnownRoles.Contains(kv.Key))
                    throw new FormatException($"user.toml [base] contains unknown role '{kv.Key}' (expected Primary/Secondary/Neutral/Info/Success/Warning/Error).");
                var hex = kv.Value?.ToString();
                if (string.IsNullOrWhiteSpace(hex))
                    throw new FormatException($"user.toml [base] role '{kv.Key}' has empty value.");
                // 立即校验合法性（与 ThemeBuilder.FromHex 同规则），失败抛 ArgumentException -> 包装为 FormatException。
                try
                {
                    ThemeBuilder.FromHex(hex);
                }
                catch (Exception ex)
                {
                    throw new FormatException($"user.toml [base] role '{kv.Key}' has invalid hex '{hex}': {ex.Message}");
                }
                overrides.BaseColors[kv.Key] = hex;
            }
        }

        // [palette] 色阶逐档覆盖（G4.3 v0.2）：键 = "Role.Step"，值 = #hex
        if (root.TryGetValue("palette", out var palObj) && palObj is TomlTable palTable)
        {
            foreach (var kv in palTable)
            {
                var seg = kv.Key.Split('.');
                if (seg.Length != 2 || !KnownRoles.Contains(seg[0]) ||
                    Array.IndexOf(PaletteStepNames, seg[1]) < 0)
                    throw new FormatException(
                        $"user.toml [palette] key '{kv.Key}' is not a valid role.step " +
                        $"(role in Primary/Secondary/Neutral/Info/Success/Warning/Error, step in 50..900).");
                var hex = kv.Value?.ToString();
                if (string.IsNullOrWhiteSpace(hex))
                    throw new FormatException($"user.toml [palette] '{kv.Key}' has empty value.");
                try
                {
                    ThemeBuilder.FromHex(hex);
                }
                catch (Exception ex)
                {
                    throw new FormatException($"user.toml [palette] '{kv.Key}' has invalid hex '{hex}': {ex.Message}");
                }
                if (!overrides.PaletteSteps.TryGetValue(seg[0], out var stepDict))
                    overrides.PaletteSteps[seg[0]] = stepDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                stepDict[seg[1]] = hex;
            }
        }

        // [override] 逐键覆盖
        if (root.TryGetValue("override", out var ovObj) && ovObj is TomlTable ovTable)
        {
            foreach (var kv in ovTable)
            {
                if (kv.Key.IndexOf('.') < 0)
                    throw new FormatException($"user.toml [override] key '{kv.Key}' is not a full Av.* resource key.");
                if (kv.Value is not TomlTable entry)
                    throw new FormatException($"user.toml [override] entry '{kv.Key}' must be a table {{ from = ..., alpha? = ... }}.");
                var from = entry.TryGetValue("from", out var fObj) ? fObj?.ToString() : null;
                if (string.IsNullOrWhiteSpace(from))
                    throw new FormatException($"user.toml [override] entry '{kv.Key}' missing 'from'.");
                double? alpha = null;
                if (entry.TryGetValue("alpha", out var aObj) && aObj != null)
                {
                    if (aObj is double ad) alpha = ad;
                    else if (aObj is long al) alpha = al;
                    else if (double.TryParse(aObj.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var ap)) alpha = ap;
                    else throw new FormatException($"user.toml [override] entry '{kv.Key}' has invalid alpha '{aObj}'.");
                    if (alpha is < 0 or > 1)
                        throw new FormatException($"user.toml [override] entry '{kv.Key}' alpha must be within 0~1.");
                }
                overrides.Overrides[kv.Key] = new SourceEntry(from, alpha);
            }
        }

        return overrides;
    }

    /// <summary>序列化并写入 *.user.toml（幂等：Load(Save(x)) == x）。</summary>
    public static void Save(string path, ThemeOverrides overrides)
    {
        if (overrides is null) throw new ArgumentNullException(nameof(overrides));
        File.WriteAllText(path, Serialize(overrides));
    }

    /// <summary>序列化为 TOML 文本。</summary>
    public static string Serialize(ThemeOverrides overrides)
    {
        var root = new TomlTable();

        var meta = new TomlTable { ["name"] = overrides.Name };
        root["meta"] = meta;

        if (overrides.BaseColors.Count > 0)
        {
            var baseTable = new TomlTable();
            foreach (var role in KnownRoles) // 固定顺序输出，保证文件稳定可 diff
            {
                if (overrides.BaseColors.TryGetValue(role, out var hex))
                    baseTable[role] = NormalizeHex(hex);
            }
            root["base"] = baseTable;
        }

        if (overrides.PaletteSteps.Count > 0)
        {
            var palTable = new TomlTable();
            // 固定 角色(KnownRoles) × 档位(PaletteStepNames) 顺序输出，保证文件稳定可 diff
            foreach (var role in KnownRoles)
            {
                if (!overrides.PaletteSteps.TryGetValue(role, out var steps)) continue;
                foreach (var step in PaletteStepNames)
                {
                    if (steps.TryGetValue(step, out var hex))
                        palTable[$"{role}.{step}"] = NormalizeHex(hex);
                }
            }
            root["palette"] = palTable;
        }

        if (overrides.Overrides.Count > 0)
        {
            var ovTable = new TomlTable();
            foreach (var kv in overrides.Overrides)
            {
                var entry = new TomlTable { ["from"] = kv.Value.From };
                if (kv.Value.Alpha is >= 0 and <= 1) entry["alpha"] = kv.Value.Alpha.Value;
                ovTable[kv.Key] = entry;
            }
            root["override"] = ovTable;
        }

        return TomlSerializer.Serialize(root);
    }

    /// <summary>统一 #RRGGBB 大写形式（经 FromHex 合法化后重取 RGB）。</summary>
    private static string NormalizeHex(string hex)
    {
        var okl = ThemeBuilder.FromHex(hex);
        var rgb = okl.ToRgb();
        return $"#{rgb.R:X2}{rgb.G:X2}{rgb.B:X2}";
    }
}
