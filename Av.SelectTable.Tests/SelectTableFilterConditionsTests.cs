using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Xunit;

namespace Av.SelectTable.Tests;

/// <summary>
/// AvSelectTable L2 条件筛选测试（G1.5）：Conditions 引用替换 → 服务端页0重查 / 条件随 Query.Conditions 下发
/// （引用语义）/ 打开面板与关键字重查保留条件（L1+L2 AND，§18#10）/ 空值条件清理 / Client 模式忽略 /
/// FilterFormContent 表单区可见性（§18#7 使用方自建 + 常驻顶部）。
/// 规格：Document/Av.SelectTable.md §9.0/§10/§18#7/#10。
/// </summary>
public class SelectTableFilterConditionsTests
{
    /// <summary>分页假 Loader（async 让出后回填，log 记录每次 Query）。</summary>
    private static Func<AvSelectTableQuery, CancellationToken, Task<AvSelectTableResult>> MakeLoader(
        List<AvSelectTableQuery> log, int total)
    {
        var all = Enumerable.Range(0, total)
            .Select(i => new Material { Code = $"QC-{i:D4}", Name = $"物料{i:D4}", Category = "分页源" })
            .Cast<object>()
            .ToList();
        return async (q, ct) =>
        {
            await Task.Yield();
            ct.ThrowIfCancellationRequested();
            log.Add(q);
            return new AvSelectTableResult
            {
                Items = all.Skip(q.PageIndex * q.PageSize).Take(q.PageSize).ToList(),
                TotalCount = total,
            };
        };
    }

    private static AvSelectTable BuildServerPanel(List<AvSelectTableQuery> log, int total = 200)
        => new()
        {
            FilterMode = SelectTableFilterMode.Server,
            DebounceMilliseconds = 0,
            ItemsLoader = MakeLoader(log, total),
        };

    private static AvSelectTableCondition C(string member, AvSelectTableFilterOperator op, object? value = null)
        => new() { Member = member, Operator = op, Value = value };

    // ---------- Conditions 引用替换 → 重查 ----------

    [AvaloniaFact]
    public void Conditions_Assignment_Triggers_Page_Zero_Reload_With_Conditions()
    {
        var log = new List<AvSelectTableQuery>();
        var panel = BuildServerPanel(log);
        var window = TestHost.Mount(panel);
        try
        {
            panel.Conditions = new[]
            {
                C("Category", AvSelectTableFilterOperator.Equals, "氮肥"),
                C("Stock", AvSelectTableFilterOperator.Between, new AvSelectTableRangeValue(100, 500)),
                C("Code", AvSelectTableFilterOperator.In, new object[] { "QC-0001", "QC-0002" }),
            };
            TestHost.WaitUntil(() => log.Count == 1, "Conditions 赋值应立即触发页 0 重查");

            var q = Assert.Single(log);
            Assert.Equal(0, q.PageIndex);
            Assert.Equal(3, q.Conditions.Count);
            Assert.Equal("Category", q.Conditions[0].Member);
            Assert.Equal(AvSelectTableFilterOperator.Equals, q.Conditions[0].Operator);
            Assert.Equal("氮肥", q.Conditions[0].Value);
            Assert.Equal("Stock", q.Conditions[1].Member);
            var range = Assert.IsType<AvSelectTableRangeValue>(q.Conditions[1].Value);
            Assert.Equal(100, range.Lower);
            Assert.Equal(500, range.Upper);
            Assert.Equal(new object[] { "QC-0001", "QC-0002" }, q.Conditions[2].Value);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Clearing_Conditions_Reloads_Without_Conditions()
    {
        var log = new List<AvSelectTableQuery>();
        var panel = BuildServerPanel(log);
        var window = TestHost.Mount(panel);
        try
        {
            panel.Conditions = new[] { C("Category", AvSelectTableFilterOperator.Equals, "氮肥") };
            TestHost.WaitUntil(() => log.Count == 1, "条件重查");
            panel.Conditions = null;
            TestHost.WaitUntil(() => log.Count == 2, "清空条件应重查全量");
            Assert.Empty(log[1].Conditions);
        }
        finally { window.Close(); }
    }

    // ---------- 打开面板 / 关键字重查保留条件（L1+L2 AND） ----------

    [AvaloniaFact]
    public void Opening_Panel_Keeps_Assigned_Conditions()
    {
        var log = new List<AvSelectTableQuery>();
        var panel = BuildServerPanel(log);
        var window = TestHost.Mount(panel);
        try
        {
            // 先赋值条件（触发一次加载），再打开面板：首屏查询必须携带同一条件
            panel.Conditions = new[] { C("Category", AvSelectTableFilterOperator.Equals, "氮肥") };
            TestHost.WaitUntil(() => log.Count == 1, "条件赋值加载");
            log.Clear();

            panel.OnDropDownOpening();
            TestHost.WaitUntil(() => log.Count == 1, "打开面板应首载");
            var q = Assert.Single(log);
            Assert.Equal(0, q.PageIndex);
            var cond = Assert.Single(q.Conditions);
            Assert.Equal("Category", cond.Member);
            Assert.Equal("氮肥", cond.Value);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Keyword_Reload_Combines_With_Conditions_As_And()
    {
        var log = new List<AvSelectTableQuery>();
        var panel = BuildServerPanel(log);
        var window = TestHost.Mount(panel);
        try
        {
            panel.Conditions = new[] { C("Category", AvSelectTableFilterOperator.Equals, "氮肥") };
            TestHost.WaitUntil(() => log.Count == 1, "条件加载");
            log.Clear();

            panel.ApplyFilter("尿素");
            TestHost.WaitUntil(() => log.Count == 1, "关键字重查");

            var q = Assert.Single(log);
            Assert.Equal("尿素", q.FilterText);
            var cond = Assert.Single(q.Conditions);   // FilterText + Conditions 并存下发（服务端 AND 求值，§18#10）
            Assert.Equal("Category", cond.Member);
        }
        finally { window.Close(); }
    }

    // ---------- 空值条件清理 ----------

    [AvaloniaFact]
    public void Empty_Value_Conditions_Are_Skipped_Before_Dispatch()
    {
        var log = new List<AvSelectTableQuery>();
        var panel = BuildServerPanel(log);
        var window = TestHost.Mount(panel);
        try
        {
            panel.Conditions = new[]
            {
                C("Name", AvSelectTableFilterOperator.Contains, "   "),   // 空白文本 → 跳过
                C("Stock", AvSelectTableFilterOperator.Equals, null),     // null 值（非 IsNull）→ 跳过
                C("", AvSelectTableFilterOperator.Equals, "空成员"),       // 空 Member → 跳过
                C("Name", AvSelectTableFilterOperator.IsNull),            // IsNull 允许 null 值 → 保留
                C("Category", AvSelectTableFilterOperator.Contains, "氮"), // 正常条件 → 保留
            };
            TestHost.WaitUntil(() => log.Count == 1, "重查");

            var conds = Assert.Single(log).Conditions;
            Assert.Equal(2, conds.Count);
            Assert.Equal("Name", conds[0].Member);
            Assert.Equal(AvSelectTableFilterOperator.IsNull, conds[0].Operator);
            Assert.Equal("Category", conds[1].Member);
        }
        finally { window.Close(); }
    }

    // ---------- Client 模式忽略（L2 服务端求值边界） ----------

    [AvaloniaFact]
    public void Conditions_Are_Ignored_In_Client_Mode()
    {
        var log = new List<AvSelectTableQuery>();
        var panel = new AvSelectTable
        {
            FilterMode = SelectTableFilterMode.Client,
            ItemsLoader = MakeLoader(log, 50), // Client 模式不应调用 Loader
        };
        var window = TestHost.Mount(panel);
        try
        {
            panel.Conditions = new[] { C("Category", AvSelectTableFilterOperator.Equals, "氮肥") };
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(log);

            // Client 模式打开面板也走本地路径，Loader 不被调用
            panel.OnDropDownOpening();
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(log);
        }
        finally { window.Close(); }
    }

    // ---------- FilterFormContent 表单区可见性（§18#7 常驻顶部） ----------

    [AvaloniaFact]
    public void FilterFormContent_Controls_Host_Visibility()
    {
        var panel = BuildServerPanel(new List<AvSelectTableQuery>());
        var window = TestHost.Mount(panel);
        try
        {
            var host = TestHost.WaitDescendant<ContentPresenter>(window, "PART_FilterFormHost");
            Assert.False(host.IsVisible, "无内容时表单区不占位");

            var form = new StackPanel();
            panel.FilterFormContent = form;
            Dispatcher.UIThread.RunJobs();
            Assert.True(host.IsVisible, "有内容时表单区应可见");
            Assert.Same(form, host.Content);

            panel.FilterFormContent = null;
            Dispatcher.UIThread.RunJobs();
            Assert.False(host.IsVisible, "内容清空后表单区应隐藏");
        }
        finally { window.Close(); }
    }
}
