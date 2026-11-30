using System;
using System.Collections.Generic;
using System.Linq;
using Av.Theme.Runtime;
using Av.Theme.Tokens;

namespace AvGallery.Views.ThemeEditor;

/// <summary>主题预设卡（P1：只定主色，其余角色自动派生）。</summary>
public sealed record ThemePreset(string Name, string PrimaryHex, string Description);

/// <summary>
/// 主题编辑会话（G4 D3/D4）：持有已解析 TokenGraph 缓存 + 用户覆盖集（可变状态），
/// 每次改动走 Compose（纯内存）并 ThemeManager.Apply——单键编辑即时生效。
/// 撤销/重做（G4.3）：改动一律经 <see cref="Apply"/> 落库，会话在每次 Apply 前比较
/// 「当前覆盖集 vs 上次已应用快照」，有差异即记账（连续 350ms 内的连拍自动合并为一条，
/// 覆盖取色拖动/滑杆微调整段手势一步撤销）；Undo/Redo 走 ApplyCore 绕过记账避免自指。
/// </summary>
public sealed class ThemeEditorSession
{
    private readonly string _keysPath;
    private readonly TokenGraph _graph;

    private readonly Stack<ThemeOverrides> _undo = new();
    private readonly Stack<ThemeOverrides> _redo = new();
    private ThemeOverrides? _lastApplied;
    private DateTime _lastUndoUtc = DateTime.MinValue;

    public ThemeOverrides Overrides { get; private set; }
    public bool IsDark { get; private set; }
    public ThemeDefinition? Current { get; private set; }
    public TokenGraph Graph => _graph;
    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    public ThemeEditorSession(string keysTomlPath, ThemeOverrides initial)
    {
        _keysPath = keysTomlPath;
        Overrides = initial;
        _graph = ThemeBuilder.ParseGraph(new ThemeBuilder.Options { KeysTomlPath = keysTomlPath });
    }

    /// <summary>按当前覆盖集合成并应用（Parse 段已缓存，纯内存）。</summary>
    public ThemeDefinition Apply()
    {
        // 撤销记账：当前覆盖集相对上次已应用状态有差异 => 上次状态入撤销栈。
        // 连续 350ms 内的多次 Apply（同一次拖动/连拍）合并为一条：丢弃窗口内的记账，
        // 只保留手势起点那条，保证「一步手势 = 一条撤销」。
        if (_lastApplied != null && !SameOverrides(_lastApplied, Overrides))
        {
            if (!(_undo.Count > 0 && (DateTime.UtcNow - _lastUndoUtc).TotalMilliseconds < 350))
            {
                _undo.Push(CloneOverrides(_lastApplied));
                if (_undo.Count > 120)
                {
                    var keep = _undo.Take(120).Reverse().ToArray();
                    _undo.Clear();
                    foreach (var s in keep) _undo.Push(s);
                }
                _redo.Clear();
                _lastUndoUtc = DateTime.UtcNow;
            }
        }
        return ApplyCore();
    }

    /// <summary>合成 + 物化，并记录「本次已应用状态」（Undo/Redo 复用，绕过记账）。</summary>
    private ThemeDefinition ApplyCore()
    {
        var name = string.IsNullOrWhiteSpace(Overrides.Name) ? "Edited Theme" : Overrides.Name;
        var opt = new ThemeBuilder.Options
        {
            Name = name,
            IsDark = IsDark,
            KeysTomlPath = _keysPath, // Compose 不再读文件，仅保留语义一致
            Overrides = Overrides,
            ProduceToml = false
        };
        var theme = ThemeBuilder.Compose(opt, _graph).Theme;
        ThemeManager.Instance.Apply(theme);
        Current = theme;
        _lastApplied = CloneOverrides(Overrides);
        return theme;
    }

    public void SetIsDark(bool isDark)
    {
        IsDark = isDark;
        ApplyCore(); // 明暗只是模式切换，覆盖集未变，不进撤销历史
    }

    /// <summary>整体替换覆盖集（加载 *.user.toml 后调用），随后重算（替换前状态可撤销）。</summary>
    public void ReplaceOverrides(ThemeOverrides overrides)
    {
        Overrides = overrides;
        Apply();
    }

    /// <summary>撤销最近一次编辑；返回是否执行了（无历史时 false）。</summary>
    public bool Undo()
    {
        if (_undo.Count == 0) return false;
        _redo.Push(CloneOverrides(Overrides));
        Overrides = _undo.Pop();
        ApplyCore();
        return true;
    }

    /// <summary>重做最近一次被撤销的编辑；返回是否执行了。</summary>
    public bool Redo()
    {
        if (_redo.Count == 0) return false;
        _undo.Push(CloneOverrides(Overrides));
        Overrides = _redo.Pop();
        ApplyCore();
        return true;
    }

    /// <summary>清空撤销/重做历史。</summary>
    public void ClearHistory()
    {
        _undo.Clear();
        _redo.Clear();
    }

    private static ThemeOverrides CloneOverrides(ThemeOverrides src)
    {
        var c = new ThemeOverrides { Name = src.Name };
        foreach (var kv in src.BaseColors) c.BaseColors[kv.Key] = kv.Value;
        foreach (var roleKv in src.PaletteSteps)
        {
            var steps = new Dictionary<string, string>(roleKv.Value, StringComparer.OrdinalIgnoreCase);
            c.PaletteSteps[roleKv.Key] = steps;
        }
        foreach (var kv in src.Overrides) c.Overrides[kv.Key] = kv.Value;
        return c;
    }

    private static bool SameOverrides(ThemeOverrides a, ThemeOverrides b)
    {
        if (!string.Equals(a.Name, b.Name, StringComparison.Ordinal)) return false;
        if (a.BaseColors.Count != b.BaseColors.Count) return false;
        foreach (var kv in a.BaseColors)
            if (!b.BaseColors.TryGetValue(kv.Key, out var v) || !string.Equals(v, kv.Value, StringComparison.OrdinalIgnoreCase))
                return false;
        if (a.PaletteSteps.Count != b.PaletteSteps.Count) return false;
        foreach (var roleKv in a.PaletteSteps)
        {
            if (!b.PaletteSteps.TryGetValue(roleKv.Key, out var other)) return false;
            if (roleKv.Value.Count != other.Count) return false;
            foreach (var stepKv in roleKv.Value)
                if (!other.TryGetValue(stepKv.Key, out var hv) || !string.Equals(hv, stepKv.Value, StringComparison.OrdinalIgnoreCase))
                    return false;
        }
        if (a.Overrides.Count != b.Overrides.Count) return false;
        foreach (var kv in a.Overrides)
            if (!b.Overrides.TryGetValue(kv.Key, out var entry) || entry != kv.Value)
                return false;
        return true;
    }
}

/// <summary>P1 预设主题卡（2026-09-06 内置 8 张；只定主色，其余角色自动派生）。</summary>
public static class ThemePresets
{
    public static IReadOnlyList<ThemePreset> All { get; } = new[]
    {
        new ThemePreset("科技蓝", "#3F65F5", "默认主色，稳重干练"),
        new ThemePreset("翡翠绿", "#0FA968", "数据/农业场景友好"),
        new ThemePreset("天湖蓝", "#0EA5E9", "清爽明亮"),
        new ThemePreset("琥珀橙", "#F59E0B", "政务/告警场景"),
        new ThemePreset("朱砂红", "#E5484D", "强提示/营销场景"),
        new ThemePreset("星云紫", "#8B5CF6", "科技感"),
        new ThemePreset("绯红粉", "#EC4899", "活泼年轻"),
        new ThemePreset("松石青", "#14B8A6", "沉稳内敛")
    };
}
