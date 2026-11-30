using Av.SelectTree.Search;
using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Design.Views.SelectTreeDemo;

/// <summary>Demo 行模型：扁平 Id/ParentId 机构树（拼音检索载体，中文名 + 机构编码）。</summary>
public sealed class OrgUnit
{
    public string Id { get; init; } = "";
    public string ParentId { get; init; } = "";
    public string Name { get; init; } = "";
    public string Code { get; init; } = "";
}

/// <summary>区 4 演示的个性化检索服务：机构编码精确（IgnoreCase）或 名称含关键字——覆盖默认"全拼/简拼/原文"规则。</summary>
public sealed class CodeOrNameProvider : IAvSelectTreeSearchProvider
{
    public IReadOnlyList<string> Derive(object data)
        => new[] { ((OrgUnit)data).Code };

    public bool IsMatch(object data, string keyword)
    {
        var org = (OrgUnit)data;
        return org.Code.Contains(keyword, System.StringComparison.OrdinalIgnoreCase)
            || org.Name.Contains(keyword, System.StringComparison.OrdinalIgnoreCase);
    }
}

public partial class SelectTreeDemoViewModel : ObservableObject
{
    /// <summary>13 节点三枝机构树：R1 农业农村（C1 质检科 → GC1 质量检测中心 / GC2 农药残留检测站；C2 农资监管科 →
    /// GC3 肥料登记管理科）、R2 市场监管（C3 食品安全协调科 → GC4 食品抽检监测大队）、R3 林业（C4 森林病虫害防治站）。</summary>
    public IReadOnlyList<OrgUnit> OrgTree { get; } = new List<OrgUnit>
    {
        new() { Id = "R1", Name = "市农业农村局", Code = "ORG-01" },
        new() { Id = "C1", ParentId = "R1", Name = "农产品质量安全监管科", Code = "QK-001" },
        new() { Id = "GC1", ParentId = "C1", Name = "质量检测中心", Code = "JC-001" },
        new() { Id = "GC2", ParentId = "C1", Name = "农药残留检测站", Code = "NYCL-001" },
        new() { Id = "C2", ParentId = "R1", Name = "农资监管科", Code = "NZ-002" },
        new() { Id = "GC3", ParentId = "C2", Name = "肥料登记管理科", Code = "FL-001" },
        new() { Id = "R2", Name = "市市场监督管理局", Code = "ORG-02" },
        new() { Id = "C3", ParentId = "R2", Name = "食品安全协调科", Code = "SP-001" },
        new() { Id = "GC4", ParentId = "C3", Name = "食品抽检监测大队", Code = "SPJC-001" },
        new() { Id = "R3", Name = "市林业局", Code = "ORG-03" },
        new() { Id = "C4", ParentId = "R3", Name = "森林病虫害防治站", Code = "SL-001" },
    };

    /// <summary>区 4：个性化检索服务实例（编码精确 + 名称包含）。</summary>
    public IAvSelectTreeSearchProvider CustomProvider { get; } = new CodeOrNameProvider();

    // 区 1：单列拼音直筛
    [ObservableProperty]
    private string? _selectedSingleId;

    [ObservableProperty]
    private string _singleSummary = "未选择（试试输入 NCP / 监管 / 检测 / 农业农村）";

    partial void OnSelectedSingleIdChanged(string? value) => SingleSummary = Summarize(value);

    // 区 2：附带列（编码参与匹配不显示）
    [ObservableProperty]
    private string? _selectedAttachedId;

    [ObservableProperty]
    private string _attachedSummary = "未选择（试试输入 QK-001 / JC-001——编码命中但列不显示）";

    partial void OnSelectedAttachedIdChanged(string? value) => AttachedSummary = Summarize(value);

    // 区 3：级联多选 + Tag
    [ObservableProperty]
    private string _cascadeSummary = "未选择（勾选父节点 → 级联全选子孙；取消父 → 级联清空子孙）";

    public void RefreshCascadeSummary(IEnumerable<object> selected)
    {
        var orgs = selected.OfType<OrgUnit>().ToList();
        CascadeSummary = orgs.Count == 0
            ? "未选择（勾选父节点 → 级联全选子孙；取消父 → 级联清空子孙）"
            : $"已选 {orgs.Count} 项：{string.Join(" / ", orgs.Select(o => o.Name))}";
    }

    // 区 4：个性化 provider
    [ObservableProperty]
    private string? _selectedCustomId;

    [ObservableProperty]
    private string _customSummary = "未选择（试试输入 JC-001 / 检测——自定义服务：编码精确 或 名称包含）";

    partial void OnSelectedCustomIdChanged(string? value) => CustomSummary = Summarize(value);

    // 区 5：命中保树形态
    [ObservableProperty]
    private string? _selectedShapeId;

    [ObservableProperty]
    private string _shapeSummary = "未选择（初始全折叠；输入 NCP 后命中路径被强制展开成完整树骨架）";

    partial void OnSelectedShapeIdChanged(string? value) => ShapeSummary = Summarize(value);

    // ==================== 区 6：选择约束与节点禁用 ====================

    /// <summary>区 6 停用机构：市市场监督管理局（非叶）与其下食品安全协调科；其下级食品抽检监测大队仍可选
    /// ——演示"禁用不牵连子树"（Av.Tree.md §6.4）。</summary>
    private static readonly HashSet<string> DisabledOrgIds = new() { "R2", "C3" };

    /// <summary>区 6：SelectablePredicate 绑定目标（运行时规则形态：停用机构不可选）。
    /// 数据字段形态用 IsSelectableMember="字段名" 即可，无需写谓词。</summary>
    public Func<object, bool> IsOrgSelectable => data => data is OrgUnit org && !DisabledOrgIds.Contains(org.Id);

    /// <summary>区 6：单选 + LeafNodesOnly —— 只有末级可选，点上级只展开/折叠。</summary>
    [ObservableProperty]
    private string? _selectedLeafOnlyId;

    [ObservableProperty]
    private string _leafOnlySummary = "未选择（点上级机构只会展开/折叠，不会选中、不会收起面板）";

    partial void OnSelectedLeafOnlyIdChanged(string? value) => LeafOnlySummary = Summarize(value);

    /// <summary>区 6：多选 + 禁用节点（停用机构行置灰、勾选框不可用）。</summary>
    [ObservableProperty]
    private string _disabledSummary = DisabledSummaryIdle;

    public void RefreshDisabledSummary(IEnumerable<object> selected)
    {
        var orgs = selected.OfType<OrgUnit>().ToList();
        DisabledSummary = orgs.Count == 0
            ? DisabledSummaryIdle
            : $"已选 {orgs.Count} 项：{string.Join(" / ", orgs.Select(o => o.Name))}";
    }

    private const string DisabledSummaryIdle =
        "未选择（「市市场监督管理局」「食品安全协调科」已停用：行文字置灰、勾选框不可用；其下级「食品抽检监测大队」仍可选——禁用不牵连子树）";

    private string Summarize(string? id)
    {
        var org = OrgTree.FirstOrDefault(o => o.Id == id);
        return org == null ? "未选择" : $"{org.Name}（{org.Code}）";
    }
}
