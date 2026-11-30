using System;
using System.Collections.Generic;
using System.Linq;

namespace Av.Theme.Runtime;

/// <summary>
/// 覆盖来源条目：语义资源键的覆盖值（D6——与 SemanticResource.Source 同一语法）。
/// </summary>
/// <param name="From">
/// 来源表达式，语法与 <see cref="SemanticResource.Source"/> 完全一致：
/// <c>palette:Primary:500</c> / <c>color:Av.Color.Primary.500</c> / <c>brush:Av.Brush.Primary.500</c> / <c>oklch:L:C:H</c> / <c>literal:值</c>。
/// 不允许为空（用户文件缺 <c>from</c> 会在解析期抛 FormatException）。
/// </param>
/// <param name="Alpha">
/// 可选透明度（0~1）；非 null 时在发射阶段用它**替换**结果色的 A 通道（<c>A = round(Alpha × 255)</c>，RGB 取来源色），null 表示沿用来源自身的 alpha。
/// 越界值（&lt;0 或 &gt;1）在解析用户文件时被拒。
/// </param>
public readonly record struct SourceEntry(string From, double? Alpha);

/// <summary>
/// 用户主题覆盖集（增量模型，D1/D2 + G4.3 L2 档级通道）。
/// 只记录「用户改了什么」：L1 角色基准色覆盖 + L2 色阶逐档覆盖 + L3 逐键覆盖（键 → 来源表达式）。
/// 合成语义：先按库默认 keys.toml 完整推导，再以本覆盖集改写（未涉及的键保持推导值）。
/// 该对象同时充当编辑器会话的可变状态：UI 改动只写本集合，重算由 ThemeBuilder.Compose 完成。
/// </summary>
public sealed class ThemeOverrides
{
    /// <summary>主题名（导出为 [meta].name，进 ThemeDefinition.Name）。</summary>
    public string Name { get; set; } = "Untitled";

    /// <summary>L1 角色基准色覆盖：角色名（Primary/Secondary/Neutral/Info/Success/Warning/Error）→ #RRGGBB。</summary>
    public Dictionary<string, string> BaseColors { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// L2 色阶逐档覆盖：角色名 → 档位（50..900）→ #RRGGBB。
    /// 直接改写该档颜色（色板微调器落点），引用 palette:Role:Step 的键随档位变化自动联动。
    /// </summary>
    public Dictionary<string, Dictionary<string, string>> PaletteSteps { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>L3 逐键覆盖：资源键全名（Av.*）→ 来源表达式。</summary>
    public Dictionary<string, SourceEntry> Overrides { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>是否无任何改动（导出时可为空文件提示用户）。</summary>
    public bool IsEmpty => BaseColors.Count == 0 && Overrides.Count == 0 &&
                           PaletteSteps.Values.All(d => d.Count == 0);

    /// <summary>清空全部覆盖（保留 Name）。</summary>
    public void ClearAll()
    {
        BaseColors.Clear();
        Overrides.Clear();
        PaletteSteps.Clear();
    }
}
