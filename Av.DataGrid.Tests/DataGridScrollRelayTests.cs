using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;

namespace Av.DataGrid.Tests;

/// <summary>
/// DataGrid.ScrollChanged 中继事件测试（G1.3，SelectTable 服务端滚动触底加载依赖）：
/// 滚动时转发绝对量（OffsetY/ViewportHeight/ExtentHeight）——Avalonia ScrollChangedEventArgs 只带增量，
/// 触底判定需要绝对量，故由 DataGrid 从内部 ScrollViewer 现取。
/// </summary>
public class DataGridScrollRelayTests
{
    private sealed record Row(int Id, string Name);

    [AvaloniaFact]
    public void ScrollChanged_Relays_Absolute_Values_From_Inner_ScrollViewer()
    {
        var styles = (IStyle)AvaloniaXamlLoader.Load(new Uri("avares://Av.DataGrid/Themes/Generic.axaml"));
        var dg = new DataGrid
        {
            ItemsSource = Enumerable.Range(0, 200).Select(i => new Row(i, $"行{i}")).ToList(),
            BodyRowHeight = new GridLength(36, GridUnitType.Pixel),
            HeaderRowHeight = new GridLength(36, GridUnitType.Pixel),
            Height = 200,
        };
        var received = new List<DataGrid.DataGridScrollChangedEventArgs>();
        dg.ScrollChanged += (_, e) => received.Add(e);

        var window = new Window { Width = 300, Height = 240, Content = dg };
        window.Styles.Add(styles);
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();

            // 滚动到底 → 中继应收到绝对量事件
            var sv = FindInnerScrollViewer(window, dg);
            TestHost.WaitUntilScrollable(sv);
            sv.Offset = new Vector(0, Math.Max(0, sv.Extent.Height - sv.Viewport.Height));
            Dispatcher.UIThread.RunJobs();

            TestHost.WaitUntil(() => received.Count > 0, "滚动后应收到中继事件");
            var last = received[^1];
            Assert.True(last.ExtentHeight > last.ViewportHeight, "Extent 应大于 Viewport（内容可滚动）");
            Assert.True(last.OffsetY > 0, "滚动到底后 OffsetY 应 > 0");
            Assert.True(last.ViewportHeight > 0);
        }
        finally { window.Close(); }
    }

    private static ScrollViewer FindInnerScrollViewer(Window window, DataGrid dg)
    {
        TestHost.WaitUntil(() =>
        {
            var sv = dg.GetVisualDescendants().OfType<ScrollViewer>()
                .FirstOrDefault(s => s.Name == "PART_ScrollViewer");
            return sv != null;
        }, "DataGrid 内部 ScrollViewer 未出现（模板未应用）");
        return dg.GetVisualDescendants().OfType<ScrollViewer>().First(s => s.Name == "PART_ScrollViewer");
    }

    /// <summary>本工程局部轮询助手（避免引用 Av.SelectTable.Tests）。</summary>
    private static class TestHost
    {
        public static void WaitUntil(Func<bool> condition, string message, int maxTries = 80)
        {
            for (int i = 0; i < maxTries; i++)
            {
                if (condition()) return;
                Dispatcher.UIThread.RunJobs();
            }
            throw new Xunit.Sdk.XunitException($"等待超时：{message}");
        }

        public static void WaitUntilScrollable(ScrollViewer sv)
            => WaitUntil(() => sv.Extent.Height > sv.Viewport.Height, "ScrollViewer 应撑出滚动区域");
    }
}
