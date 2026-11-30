using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Av.Progress.Controls;
using Av.Progress.Enums;
using Xunit;

namespace Av.Progress.Tests;

/// <summary>
/// AvProgress Line 轨道比例逻辑测试（模板应用后 PART_TrackGrid 双列星号宽度）。
/// <para>详细规格：<c>Av.Progress.md</c> §11.2 / §15 用例 11 ——
/// <c>ColumnDefinitions[0].Width = Percent（Star）</c>、<c>[1] = Max(0, 100-Percent)（Star）</c>，
/// 仅在 Type == Line 且模板已应用时生效。</para>
/// <para>测试自行用最小代码模板模拟主题模板（测试工程不加载 Av 组件主题，保持 FluentTheme）。</para>
/// </summary>
[Collection("Avalonia")]
public class AvProgressTrackGridTests
{
    /// <summary>构建含 PART_TrackGrid（双列 Grid）的最小模板并挂载到窗口，返回 progress 与 trackGrid。</summary>
    private static (AvProgress progress, Grid trackGrid) MountTrackGrid()
    {
        var trackGrid = new Grid();
        trackGrid.ColumnDefinitions.Add(new ColumnDefinition());
        trackGrid.ColumnDefinitions.Add(new ColumnDefinition());

        var progress = new AvProgress
        {
            Template = new FuncControlTemplate<AvProgress>((p, scope) =>
            {
                scope.Register("PART_TrackGrid", trackGrid);
                return trackGrid;
            }),
        };

        var window = new Window { Content = progress };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (progress, trackGrid);
    }

    [AvaloniaFact]
    public void TrackGrid_Columns_Follow_Percent()
    {
        var (progress, trackGrid) = MountTrackGrid();
        Assert.Equal(2, trackGrid.ColumnDefinitions.Count);

        progress.Value = 50;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(new GridLength(50, GridUnitType.Star), trackGrid.ColumnDefinitions[0].Width);
        Assert.Equal(new GridLength(50, GridUnitType.Star), trackGrid.ColumnDefinitions[1].Width);
    }

    [AvaloniaFact]
    public void TrackGrid_Columns_At_Zero_Percent()
    {
        var (progress, trackGrid) = MountTrackGrid();

        progress.Value = 0;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(new GridLength(0, GridUnitType.Star), trackGrid.ColumnDefinitions[0].Width);
        Assert.Equal(new GridLength(100, GridUnitType.Star), trackGrid.ColumnDefinitions[1].Width);
    }

    [AvaloniaFact]
    public void TrackGrid_Columns_Clamped_At_Overflow_Value()
    {
        var (progress, trackGrid) = MountTrackGrid();

        progress.Value = 150;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(new GridLength(100, GridUnitType.Star), trackGrid.ColumnDefinitions[0].Width);
        Assert.Equal(new GridLength(0, GridUnitType.Star), trackGrid.ColumnDefinitions[1].Width);
    }

    [AvaloniaFact]
    public void TrackGrid_Not_Updated_In_Circle_Type()
    {
        var (progress, trackGrid) = MountTrackGrid();
        // 模板应用时按初始 Percent=0 更新过一次：[0 star, 100 star]
        Assert.Equal(new GridLength(0, GridUnitType.Star), trackGrid.ColumnDefinitions[0].Width);

        progress.Type = ProgressType.Circle;
        progress.Value = 50;
        Dispatcher.UIThread.RunJobs();

        // Circle 模式不更新 Line 轨道比例（列宽保持上一次 Line 更新的值）
        Assert.Equal(new GridLength(0, GridUnitType.Star), trackGrid.ColumnDefinitions[0].Width);
        Assert.Equal(new GridLength(100, GridUnitType.Star), trackGrid.ColumnDefinitions[1].Width);
    }
}
