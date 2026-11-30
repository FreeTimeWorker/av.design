using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Av.Divider.Controls;
using Av.Divider.Enums;
using Xunit;

namespace Av.Divider.Tests;

/// <summary>
/// AvDivider 布局结构测试（模板应用后 PART_Root 行列定义）。
/// <para>详细规格：<c>Av.Divider.md</c> §6.2 / §8.2 / §8.3 —— 三段分布
/// （短侧 / 内容 / 长侧）：Left→<c>[24][Auto][*]</c>、Center→<c>[*][Auto][*]</c>、Right→<c>[*][Auto][24]</c>；
/// 无内容→<c>[0][0][*]</c>；Vertical 转 3 行。</para>
/// <para>测试自行用最小代码模板模拟主题模板（测试工程不加载 Av 组件主题，保持 FluentTheme）。</para>
/// </summary>
[Collection("Avalonia")]
public class AvDividerLayoutTests
{
    /// <summary>构建含 4 个 PART 的最小模板并挂载到窗口，返回 (divider, rootGrid)。</summary>
    private static (AvDivider divider, Grid rootGrid) Mount()
    {
        var rootGrid = new Grid();
        var lineStart = new Line();
        var content = new ContentPresenter();
        var lineEnd = new Line();

        var divider = new AvDivider
        {
            Template = new FuncControlTemplate<AvDivider>((d, scope) =>
            {
                scope.Register(DividerParts.Root, rootGrid);
                scope.Register(DividerParts.LineStart, lineStart);
                scope.Register(DividerParts.Content, content);
                scope.Register(DividerParts.LineEnd, lineEnd);
                rootGrid.Children.Add(lineStart);
                rootGrid.Children.Add(content);
                rootGrid.Children.Add(lineEnd);
                return rootGrid;
            }),
        };

        var window = new Window { Content = divider };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (divider, rootGrid);
    }

    [AvaloniaFact]
    public void Template_Application_Creates_Three_Column_Definitions_For_Horizontal()
    {
        var (_, rootGrid) = Mount();
        Assert.Equal(3, rootGrid.ColumnDefinitions.Count);
        Assert.Empty(rootGrid.RowDefinitions);
    }

    [AvaloniaFact]
    public void No_Content_Columns_Are_Zero_Zero_Star()
    {
        var (_, rootGrid) = Mount();
        // 无内容模式（§6.2 / §8.2）：[0][0][*] → 单条贯穿线
        Assert.Equal(new GridLength(0), rootGrid.ColumnDefinitions[0].Width);
        Assert.Equal(new GridLength(0), rootGrid.ColumnDefinitions[1].Width);
        Assert.Equal(new GridLength(1, GridUnitType.Star), rootGrid.ColumnDefinitions[2].Width);
    }

    [AvaloniaFact]
    public void Content_Center_Columns_Are_Star_Auto_Star()
    {
        var (divider, rootGrid) = Mount();
        divider.Content = "内容";
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(new GridLength(1, GridUnitType.Star), rootGrid.ColumnDefinitions[0].Width);
        Assert.Equal(GridLength.Auto, rootGrid.ColumnDefinitions[1].Width);
        Assert.Equal(new GridLength(1, GridUnitType.Star), rootGrid.ColumnDefinitions[2].Width);
    }

    [AvaloniaFact]
    public void Content_Left_Columns_Are_ShortLength_Auto_Star()
    {
        var (divider, rootGrid) = Mount();
        divider.Content = "内容";
        divider.ContentPosition = DividerContentPosition.Left;
        Dispatcher.UIThread.RunJobs();

        // 短侧长度令牌缺失 → 回退 24（§6.2 / §8.3）
        Assert.Equal(new GridLength(24), rootGrid.ColumnDefinitions[0].Width);
        Assert.Equal(GridLength.Auto, rootGrid.ColumnDefinitions[1].Width);
        Assert.Equal(new GridLength(1, GridUnitType.Star), rootGrid.ColumnDefinitions[2].Width);
    }

    [AvaloniaFact]
    public void Content_Right_Columns_Are_Star_Auto_ShortLength()
    {
        var (divider, rootGrid) = Mount();
        divider.Content = "内容";
        divider.ContentPosition = DividerContentPosition.Right;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(new GridLength(1, GridUnitType.Star), rootGrid.ColumnDefinitions[0].Width);
        Assert.Equal(GridLength.Auto, rootGrid.ColumnDefinitions[1].Width);
        Assert.Equal(new GridLength(24), rootGrid.ColumnDefinitions[2].Width);
    }

    [AvaloniaFact]
    public void Vertical_Converts_Columns_To_Rows()
    {
        var (divider, rootGrid) = Mount();
        divider.Content = "内容";
        divider.Orientation = DividerOrientation.Vertical;
        Dispatcher.UIThread.RunJobs();

        Assert.Empty(rootGrid.ColumnDefinitions);
        Assert.Equal(3, rootGrid.RowDefinitions.Count);
        // Vertical + Center → [*][Auto][*]
        Assert.Equal(new GridLength(1, GridUnitType.Star), rootGrid.RowDefinitions[0].Height);
        Assert.Equal(GridLength.Auto, rootGrid.RowDefinitions[1].Height);
        Assert.Equal(new GridLength(1, GridUnitType.Star), rootGrid.RowDefinitions[2].Height);
    }

    [AvaloniaFact]
    public void Vertical_Left_Maps_Short_Row_On_Top()
    {
        var (divider, rootGrid) = Mount();
        divider.Content = "内容";
        divider.ContentPosition = DividerContentPosition.Left; // Vertical 下 = 顶部
        divider.Orientation = DividerOrientation.Vertical;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(new GridLength(24), rootGrid.RowDefinitions[0].Height);
        Assert.Equal(GridLength.Auto, rootGrid.RowDefinitions[1].Height);
        Assert.Equal(new GridLength(1, GridUnitType.Star), rootGrid.RowDefinitions[2].Height);
    }

    [AvaloniaFact]
    public void Vertical_Right_Maps_Short_Row_On_Bottom()
    {
        var (divider, rootGrid) = Mount();
        divider.Content = "内容";
        divider.ContentPosition = DividerContentPosition.Right; // Vertical 下 = 底部
        divider.Orientation = DividerOrientation.Vertical;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(new GridLength(1, GridUnitType.Star), rootGrid.RowDefinitions[0].Height);
        Assert.Equal(GridLength.Auto, rootGrid.RowDefinitions[1].Height);
        Assert.Equal(new GridLength(24), rootGrid.RowDefinitions[2].Height);
    }

    [AvaloniaFact]
    public void Content_Cleared_Reverts_To_Zero_Zero_Star()
    {
        var (divider, rootGrid) = Mount();
        divider.Content = "内容";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(GridLength.Auto, rootGrid.ColumnDefinitions[1].Width);

        divider.Content = null;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(new GridLength(0), rootGrid.ColumnDefinitions[0].Width);
        Assert.Equal(new GridLength(0), rootGrid.ColumnDefinitions[1].Width);
        Assert.Equal(new GridLength(1, GridUnitType.Star), rootGrid.ColumnDefinitions[2].Width);
    }
}
