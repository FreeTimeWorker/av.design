using Av.SelectTable;
using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Design.Views.SelectTableDemo;

/// <summary>下拉表格 Demo 数据项（IsSelected = 多选勾选列写回路径，自动列生成时被排除）。</summary>
public sealed class MaterialOption
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Unit { get; set; } = "包";
    public double Stock { get; set; }
    public bool IsSelected { get; set; }

    public override string ToString() => Name;
}

/// <summary>区 6 FormItem 校验模型（BindingPath 目标，Required 由 FormItem 读取）。
/// <see cref="MaterialDisplay"/>/<see cref="MaterialUnitStock"/> 演示「提交后接住整行数据」：
/// 显示值写前者、表格里没显示的隐藏列（Unit/Stock）写后者（见视图 SelectionSubmitted 处理器）。
/// 二者为可观察属性（提交后即时刷新展示）。</summary>
public sealed partial class TableMaterialFormModel : ObservableObject
{
    [Required(ErrorMessage = "请从表格下拉中选择物料")]
    public string? MaterialCode { get; set; }

    [ObservableProperty]
    private string? _materialDisplay;

    [ObservableProperty]
    private string? _materialUnitStock;
}

/// <summary>
/// SelectTable 组件 Demo ViewModel（契约 Av.SelectTable.md §17，G1.4，7 区）：
/// 基础单选 / 多选（勾选列+Tag）/ 客户端跨列过滤（全列 vs 白名单）/ 大表 8000 行虚拟化 + 当前值高亮 + 显式尺寸覆盖 /
/// 服务端模拟（防抖 + 加载态 + 共 N 条 + 错误恢复）/ FormItem 必选校验 / 面板尺寸与令牌说明。
/// 数据源：客户端区共用小物料表；服务端区独立 220 行假数据 + 分页 Loader。
/// </summary>
public partial class SelectTableDemoViewModel : ObservableObject
{
    // ---------- 区 1/2/3/6 共用客户端数据 ----------

    public ObservableCollection<MaterialOption> Materials { get; } = new()
    {
        new() { Code = "M-001", Name = "尿素", Category = "氮肥", Unit = "包", Stock = 1200 },
        new() { Code = "M-002", Name = "氯化钾", Category = "钾肥", Unit = "吨", Stock = 86 },
        new() { Code = "M-003", Name = "复合肥 15-15-15", Category = "复混肥", Unit = "袋", Stock = 540 },
        new() { Code = "M-004", Name = "磷酸一铵", Category = "磷肥", Unit = "吨", Stock = 45 },
        new() { Code = "M-005", Name = "有机肥（粉状）", Category = "有机肥", Unit = "袋", Stock = 300 },
        new() { Code = "M-006", Name = "生物菌剂", Category = "微生物肥", Unit = "瓶", Stock = 220 },
        new() { Code = "M-007", Name = "硝酸铵钙", Category = "氮肥", Unit = "吨", Stock = 30 },
        new() { Code = "M-008", Name = "磷酸二氢钾", Category = "磷钾肥", Unit = "包", Stock = 150 },
        new() { Code = "M-009", Name = "大量元素水溶肥", Category = "水溶肥", Unit = "袋", Stock = 90 },
        new() { Code = "M-010", Name = "尿素（车用）", Category = "氮肥", Unit = "包", Stock = 75 },
    };

    // ---------- 区 1：基础单选（SelectedValue 绑定 → 摘要自动刷新） ----------

    /// <summary>区 1 外壳 DisplayFormatter：显示文本不由单个属性决定时使用（优先级高于 DisplayMember）。
    /// 这里是「名称（编码·分类）」，绑到外壳 Select.DisplayFormatter（Func&lt;object?, string?&gt;）。</summary>
    public Func<object?, string?> FormatMaterialRow =>
        item => item is MaterialOption m ? $"{m.Name}（{m.Code}·{m.Category}）" : null;

    /// <summary>区 5 外壳 DisplayFormatter：「名称｜编码｜库存 N」——与区 1 的「名称（编码·分类）」并列，
    /// 说明 formatter 按场景自定义；服务端翻页/追加回来的行同样走这条口径（提交参数 DisplayText 也用它）。</summary>
    public Func<object?, string?> FormatServerMaterial =>
        item => item is MaterialOption m ? $"{m.Name}｜{m.Code}｜库存 {m.Stock:0}" : null;

    /// <summary>区 6 外壳 DisplayFormatter：表单场景用更紧凑的「名称（编码）」（对比区 1 少一个分类、
    /// 区 5 换成区间分隔符）——回写到「显示值」表单项的就是这条 formatter 的输出（提交参数 DisplayText）。</summary>
    public Func<object?, string?> FormatFormMaterial =>
        item => item is MaterialOption m ? $"{m.Name}（{m.Code}）" : null;

    [ObservableProperty]
    private string? _selectedCode;

    [ObservableProperty]
    private string _singleSummary = "未选择（打开下拉点选一行后显示名称/编码）";

    partial void OnSelectedCodeChanged(string? value)
        => SingleSummary = ResolveSummary(Materials, value, "未选择（打开下拉点选一行后显示名称/编码）");

    // ---------- 区 2：多选（Tag 同步由外壳管；摘要由视图在 SelectionChanged 后刷新） ----------

    [ObservableProperty]
    private string _multiSummary = "已选 0 项";

    /// <summary>多选摘要刷新（视图 SelectionChanged / SelectedItems 集合变化后调用）。</summary>
    public void ApplyMultiState(Av.Select.Select shell)
    {
        var items = shell.SelectedItems?.Cast<MaterialOption>().ToList() ?? new();
        MultiSummary = items.Count == 0
            ? "已选 0 项"
            : $"已选 {items.Count} 项：{string.Join("、", items.Select(m => $"{m.Name}（{m.Code}）"))}";
    }

    // ---------- 区 4：大表 8000 行（虚拟化）+ 当前值高亮 ----------

    /// <summary>大表数据（首屏行 = 默认选中位，演示"再次打开高亮当前值行"在可视区内可见）。</summary>
    public ObservableCollection<MaterialOption> BigMaterials { get; } = BuildBigMaterials();

    [ObservableProperty]
    private string? _bigSelectedCode;

    [ObservableProperty]
    private string _bigSummary = "未选择（8000 行大表：滚动不卡 = 行虚拟化；选中后关闭再打开可见当前值行高亮）";

    partial void OnBigSelectedCodeChanged(string? value)
        => BigSummary = ResolveSummary(BigMaterials, value,
            "未选择（8000 行大表：滚动不卡 = 行虚拟化；选中后关闭再打开可见当前值行高亮）");

    // ---------- 区 5：服务端模拟（防抖 + 分页 + 错误恢复） ----------

    private static readonly string[] _namePool =
        { "尿素", "氯化钾", "磷酸一铵", "复合肥", "有机肥", "生物菌剂", "硝酸铵钙", "磷酸二氢钾", "水溶肥", "硫酸钾" };
    private static readonly string[] _unitPool = { "包", "吨", "袋", "瓶" };

    private readonly System.Collections.Generic.List<MaterialOption> _serverAll = new();

    public SelectTableDemoViewModel()
    {
        for (int i = 0; i < 220; i++)
        {
            _serverAll.Add(new MaterialOption
            {
                Code = $"SVR-{i:D4}",
                Name = $"{_namePool[i % _namePool.Length]}（第 {i / _namePool.Length + 1} 批）",
                Category = _categoryPool[i % _categoryPool.Length],
                Unit = _unitPool[i % _unitPool.Length],
                Stock = (i * 37) % 900,
            });
        }
    }

    private static readonly string[] _categoryPool =
        { "氮肥", "钾肥", "磷肥", "复混肥", "有机肥", "微生物肥", "水溶肥", "磷钾肥" };

    [ObservableProperty]
    private bool _failNextServerLoad;

    [ObservableProperty]
    private string _serverSummary = "未选择";

    /// <summary>面板 ItemsLoader 绑定目标（关键字跨列过滤 + L2 Conditions 服务端求值（AND）+ 分页；
    /// 模拟 300ms 网络延迟；勾选"模拟失败"时抛出）。</summary>
    public System.Func<AvSelectTableQuery, CancellationToken, Task<AvSelectTableResult>> ServerLoader =>
        SearchServerAsync;

    private async Task<AvSelectTableResult> SearchServerAsync(AvSelectTableQuery query, CancellationToken ct)
    {
        await Task.Delay(300, ct).ConfigureAwait(true);
        if (FailNextServerLoad && !string.IsNullOrWhiteSpace(query.FilterText))
        {
            throw new System.InvalidOperationException("模拟服务端错误：本次查询失败（取消勾选「模拟失败」后重新输入关键字即可恢复）");
        }

        var keyword = query.FilterText?.Trim();
        IEnumerable<MaterialOption> matched = _serverAll;
        if (!string.IsNullOrEmpty(keyword))
        {
            matched = matched.Where(m =>
                m.Code.Contains(keyword, System.StringComparison.OrdinalIgnoreCase)
                || m.Name.Contains(keyword, System.StringComparison.Ordinal)
                || m.Category.Contains(keyword, System.StringComparison.Ordinal));
        }
        matched = EvaluateServerConditions(matched, query.Conditions).ToList();

        return new AvSelectTableResult
        {
            Items = matched.Skip(query.PageIndex * query.PageSize).Take(query.PageSize).Cast<object>().ToList(),
            TotalCount = matched.Count(),
        };
    }

    /// <summary>模拟服务端对 Conditions 的求值（AND 语义，demo 用；覆盖 demo 表单实际下发的 Equals/Between 之外，
    /// 顺手实现常用操作符便于后续扩展演示）。属性值经反射取，类型运行时比较。</summary>
    private static IEnumerable<MaterialOption> EvaluateServerConditions(
        IEnumerable<MaterialOption> source, System.Collections.Generic.IReadOnlyList<AvSelectTableCondition> conditions)
    {
        if (conditions.Count == 0) return source;
        return source.Where(m =>
        {
            foreach (var c in conditions)
            {
                var v = GetConditionValue(m, c.Member);
                if (!MatchCondition(v, c)) return false;
            }
            return true;
        });
    }

    private static object? GetConditionValue(MaterialOption m, string member)
        => member switch
        {
            "Code" => m.Code,
            "Name" => m.Name,
            "Category" => m.Category,
            "Unit" => m.Unit,
            "Stock" => m.Stock,
            _ => null,
        };

    private static bool MatchCondition(object? v, AvSelectTableCondition c)
    {
        switch (c.Operator)
        {
            case AvSelectTableFilterOperator.Contains:
                return v is string s && s.Contains(c.Value?.ToString() ?? "", System.StringComparison.OrdinalIgnoreCase);
            case AvSelectTableFilterOperator.StartsWith:
                return v is string st && st.StartsWith(c.Value?.ToString() ?? "", System.StringComparison.OrdinalIgnoreCase);
            case AvSelectTableFilterOperator.Equals:
                return v is string seq
                    ? string.Equals(seq, c.Value?.ToString(), StringComparison.Ordinal)
                    : Equals(v, c.Value);
            case AvSelectTableFilterOperator.NotEquals:
                return !MatchCondition(v, new AvSelectTableCondition
                {
                    Member = c.Member,
                    Operator = AvSelectTableFilterOperator.Equals,
                    Value = c.Value,
                });
            case AvSelectTableFilterOperator.IsNull:
                return v == null;
            case AvSelectTableFilterOperator.IsNotNull:
                return v != null;
            case AvSelectTableFilterOperator.In:
                return c.Value is System.Collections.IEnumerable set &&
                       set.Cast<object?>().Any(item => Equals(item, v) || item?.ToString() == v?.ToString());
            case AvSelectTableFilterOperator.Between:
                if (v is not IComparable cmp || c.Value is not AvSelectTableRangeValue range) return false;
                return (range.Lower == null || Compare(cmp, range.Lower) >= 0)
                    && (range.Upper == null || Compare(cmp, range.Upper) <= 0);
            case AvSelectTableFilterOperator.GreaterThan:
                return v is IComparable gt && Compare(gt, c.Value) > 0;
            case AvSelectTableFilterOperator.GreaterOrEqual:
                return v is IComparable ge && Compare(ge, c.Value) >= 0;
            case AvSelectTableFilterOperator.LessThan:
                return v is IComparable lt && Compare(lt, c.Value) < 0;
            case AvSelectTableFilterOperator.LessOrEqual:
                return v is IComparable le && Compare(le, c.Value) <= 0;
            default:
                return false;
        }
    }

    private static int Compare(IComparable left, object? right)
    {
        if (right == null) return 1;
        // demo 值：double 库存 vs decimal/double 输入；统一按 double 比较
        if (left is double d)
        {
            return d.CompareTo(System.Convert.ToDouble(right, System.Globalization.CultureInfo.InvariantCulture));
        }
        return left.CompareTo(right);
    }

    /// <summary>服务端单选摘要（视图 SelectionChanged 后调用）。</summary>
    public void ApplyServerState(Av.Select.Select shell)
        => ServerSummary = shell.SelectedItem is MaterialOption m ? $"已选：{m.Name}（{m.Code}）" : "未选择";

    // ---------- 区 6：FormItem 必选校验模型 ----------

    public TableMaterialFormModel TableFormModel { get; } = new();

    // ---------- 工具 ----------

    private static ObservableCollection<MaterialOption> BuildBigMaterials()
    {
        var list = new ObservableCollection<MaterialOption>();
        for (int i = 0; i < 8000; i++)
        {
            list.Add(new MaterialOption
            {
                Code = $"MAT-{i:D5}",
                Name = $"{_namePool[i % _namePool.Length]}（批次 {i / _namePool.Length + 1}）",
                Category = _categoryPool[i % _categoryPool.Length],
                Unit = _unitPool[i % _unitPool.Length],
                Stock = (i * 17) % 999,
            });
        }
        return list;
    }

    private static string ResolveSummary(ObservableCollection<MaterialOption> source, string? code, string empty)
    {
        if (string.IsNullOrEmpty(code)) return empty;
        var m = source.FirstOrDefault(x => x.Code == code);
        return m == null ? empty : $"已选：{m.Name}（{m.Code} · {m.Category}）";
    }
}
