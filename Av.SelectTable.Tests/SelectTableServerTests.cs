using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;

namespace Av.SelectTable.Tests;

/// <summary>
/// AvSelectTable 服务端查询契约测试（G1.3）：首屏页0/Loader 参数/防抖合并/滚动触底累积追加/TotalCount 停载/
/// Loader 异常与缺失 Error 态/空结果。规格：Document/Av.SelectTable.md §9.1/§10 v0.2。
/// </summary>
public class SelectTableServerTests
{
    private const int Total = 200;

    /// <summary>分页假 Loader：async 先让出（RunJobs 续跑，避免同步回调重入 DataGrid 滚动事件栈）。</summary>
    private static Func<AvSelectTableQuery, CancellationToken, Task<AvSelectTableResult>> MakeLoader(
        List<AvSelectTableQuery> log, int total, string codePrefix = "QC")
    {
        var all = Enumerable.Range(0, total)
            .Select(i => new Material { Code = $"{codePrefix}-{i:D4}", Name = $"物料{i:D4}", Category = "分页源" })
            .Cast<object>()
            .ToList();
        return async (q, ct) =>
        {
            await Task.Yield();
            ct.ThrowIfCancellationRequested();
            log.Add(q);
            var items = all.Skip(q.PageIndex * q.PageSize).Take(q.PageSize).ToList();
            return new AvSelectTableResult { Items = items, TotalCount = total };
        };
    }

    private static ScrollViewer InnerScrollViewer(Window window, Av.DataGrid.DataGrid grid)
    {
        TestHost.WaitUntil(() =>
        {
            var sv = window.GetVisualDescendants().OfType<ScrollViewer>()
                .FirstOrDefault(s => s.Name == "PART_ScrollViewer");
            return sv != null && sv.Extent.Height > sv.Viewport.Height;
        }, "DataGrid 内部 ScrollViewer 应撑出滚动（Extent > Viewport）");
        return window.GetVisualDescendants().OfType<ScrollViewer>()
            .First(s => s.Name == "PART_ScrollViewer");
    }

    [AvaloniaFact]
    public void Server_Opening_Loads_Page_Zero_With_Query_Params()
    {
        var log = new List<AvSelectTableQuery>();
        var panel = new AvSelectTable
        {
            FilterMode = SelectTableFilterMode.Server,
            DebounceMilliseconds = 0,
            ItemsLoader = MakeLoader(log, Total),
        };
        var window = TestHost.Mount(panel);
        try
        {
            panel.OnDropDownOpening();
            var grid = TestHost.DataGridOf(window);
            TestHost.WaitUntil(() => grid.ItemsSource?.Cast<object>().Count() == 50, "首屏应加载第 1 页 50 行");

            var q = Assert.Single(log);
            Assert.Equal(0, q.PageIndex);
            Assert.Equal(50, q.PageSize);
            Assert.Null(q.FilterText);
            Assert.Empty(q.Conditions);

            Assert.Equal(Total, panel.TotalCount);
            Assert.False(panel.IsLoading);
            Assert.Null(panel.LoadError);

            // 信息条"共 N 条"
            var info = TestHost.WaitDescendant<TextBlock>(window, "PART_InfoText");
            Assert.Equal($"共 {Total} 条", info.Text);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Server_Keyword_Reloads_Page_Zero_Immediately_When_No_Debounce()
    {
        var log = new List<AvSelectTableQuery>();
        var panel = new AvSelectTable
        {
            FilterMode = SelectTableFilterMode.Server,
            DebounceMilliseconds = 0,
            ItemsLoader = MakeLoader(log, Total),
        };
        var window = TestHost.Mount(panel);
        try
        {
            panel.OnDropDownOpening();
            var grid = TestHost.DataGridOf(window);
            TestHost.WaitUntil(() => log.Count == 1, "首屏加载");

            panel.ApplyFilter("尿素");
            TestHost.WaitUntil(() => log.Count == 2, "关键字应即时触发页0重载");
            Assert.Equal("尿素", log[1].FilterText);
            Assert.Equal(0, log[1].PageIndex);

            panel.ApplyFilter(null);
            TestHost.WaitUntil(() => log.Count == 3, "清空关键字应恢复全量首页加载");
            Assert.Null(log[2].FilterText);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Server_Keyword_Debounce_Coalesces_Rapid_Typing()
    {
        var log = new List<AvSelectTableQuery>();
        var panel = new AvSelectTable
        {
            FilterMode = SelectTableFilterMode.Server,
            DebounceMilliseconds = 120,
            ItemsLoader = MakeLoader(log, Total),
        };
        var window = TestHost.Mount(panel);
        try
        {
            panel.OnDropDownOpening();
            TestHost.WaitUntil(() => log.Count == 1, "首屏加载");

            // 窗口期内连续输入：只应触发一次（取最后关键字）
            panel.ApplyFilter("尿");
            Thread.Sleep(30);
            panel.ApplyFilter("尿素");
            Thread.Sleep(200); // 越过防抖窗口
            Dispatcher.UIThread.RunJobs();
            TestHost.WaitUntil(() => log.Count == 2, "防抖后应合并为一次加载");

            Assert.Equal(2, log.Count);
            Assert.Equal("尿素", log[1].FilterText);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Server_Scroll_To_Bottom_Appends_Pages_Until_Total_Then_Stops()
    {
        var log = new List<AvSelectTableQuery>();
        var panel = new AvSelectTable
        {
            FilterMode = SelectTableFilterMode.Server,
            DebounceMilliseconds = 0,
            ItemsLoader = MakeLoader(log, Total),
        };
        var window = TestHost.Mount(panel, width: 640, height: 520);
        try
        {
            panel.OnDropDownOpening();
            var grid = TestHost.DataGridOf(window);
            TestHost.WaitUntil(() => grid.ItemsSource?.Cast<object>().Count() == 50, "首屏 50 行");
            var sv = InnerScrollViewer(window, grid);

            // 反复触底 → 累积追加直至 TotalCount（200 = 4 页 × 50）
            for (int expectedPage = 1; expectedPage < 4; expectedPage++)
            {
                sv.Offset = new Vector(0, Math.Max(0, sv.Extent.Height - sv.Viewport.Height));
                int expect = (expectedPage + 1) * 50;
                TestHost.WaitUntil(() => grid.ItemsSource?.Cast<object>().Count() == expect,
                    $"触底应追加到第 {expectedPage + 1} 页（{expect} 行）");
            }
            Assert.Equal(200, panel.TotalCount);
            Assert.Equal(200, grid.ItemsSource!.Cast<object>().Count());
            Assert.Equal(new[] { 0, 1, 2, 3 }, log.Select(q => q.PageIndex).ToArray());

            // 已加载 = TotalCount：再次触底不应再请求
            int calls = log.Count;
            sv.Offset = new Vector(0, 0);   // 回顶（非触底）
            Dispatcher.UIThread.RunJobs();
            sv.Offset = new Vector(0, Math.Max(0, sv.Extent.Height - sv.Viewport.Height)); // 触底
            Dispatcher.UIThread.RunJobs();
            TestHost.WaitUntil(() => !panel.IsLoading, "停载后不应有加载中");
            Assert.Equal(calls, log.Count);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Server_Loader_Exception_Sets_Error_State_And_Raises_Event()
    {
        var panel = new AvSelectTable
        {
            FilterMode = SelectTableFilterMode.Server,
            DebounceMilliseconds = 0,
            ItemsLoader = (_, _) => Task.FromException<AvSelectTableResult>(new InvalidOperationException("远端超时")),
        };
        SelectTableLoadFailedEventArgs? failed = null;
        panel.LoadFailed += (_, e) => failed = e;

        var window = TestHost.Mount(panel);
        try
        {
            panel.OnDropDownOpening();
            TestHost.WaitUntil(() => panel.LoadError != null, "Loader 异常应进入错误态");
            Assert.False(panel.IsLoading);
            Assert.Contains("远端超时", panel.LoadError);
            Assert.NotNull(failed);
            Assert.Contains("远端超时", failed!.Message);

            var errorText = TestHost.WaitDescendant<TextBlock>(window, "PART_ErrorText");
            Assert.True(errorText.IsVisible);
            Assert.Contains("远端超时", errorText.Text);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Server_Mode_Without_Loader_Sets_Error_State()
    {
        var panel = new AvSelectTable { FilterMode = SelectTableFilterMode.Server };
        var window = TestHost.Mount(panel);
        try
        {
            panel.OnDropDownOpening();
            TestHost.WaitUntil(() => panel.LoadError != null, "缺 ItemsLoader 应进入错误态");
            Assert.Contains("ItemsLoader", panel.LoadError);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Server_Empty_Result_Shows_Empty_State_And_Zero_Info()
    {
        var log = new List<AvSelectTableQuery>();
        var panel = new AvSelectTable
        {
            FilterMode = SelectTableFilterMode.Server,
            DebounceMilliseconds = 0,
            ItemsLoader = MakeLoader(log, 0),
        };
        var window = TestHost.Mount(panel);
        try
        {
            panel.OnDropDownOpening();
            var grid = TestHost.DataGridOf(window);
            TestHost.WaitUntil(() => log.Count == 1, "空源也完成一次加载");
            TestHost.WaitUntil(() => panel.TotalCount == 0, "TotalCount 应为 0");

            Assert.Null(grid.ItemsSource);
            var empty = TestHost.WaitDescendant<TextBlock>(window, "PART_EmptyText");
            Assert.True(empty.IsVisible, "空结果应显示空态");
            var info = TestHost.WaitDescendant<TextBlock>(window, "PART_InfoText");
            Assert.Equal("共 0 条", info.Text);
        }
        finally { window.Close(); }
    }
}
