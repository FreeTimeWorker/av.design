using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.NavMenu.Controls;
using Av.NavMenu.Models;
using Xunit;
using Path = Avalonia.Controls.Shapes.Path;

namespace Av.NavMenu.Tests;

/// <summary>
/// 菜单项展开箭头几何对齐回归测试。
/// <para>规格：箭头为「12×12 正方形内居中」的 Fluent 实心箭头（与 Av.Tree 同款几何）；
/// 收起/展开 = 切换 Path.Data（TransformedGeometry 数据级旋转，绕几何中心 (6,6)），无控件 RenderTransform。
/// 二者保证两状态几何中心恒为 (6,6)，切换零偏移。
/// 回归：曾用线条 chevron <c>M 9 2 L 4 6 L 9 10</c> + 控件旋转，轴心偏离几何中心导致两状态错位。</para>
/// </summary>
[Collection("Avalonia")]
public class ArrowGeometryAlignmentTests
{
    private static void EnsureThemeLoaded()
    {
        var styles = (Avalonia.Styling.Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.NavMenu/Themes/Generic.axaml"));
        Application.Current!.Styles.Add(styles);
    }

    private static Window Mount(Control content)
    {
        var window = new Window { Width = 400, Height = 600, Content = content };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static AvNavMenuItem FirstParentItem(AvNavMenu menu) =>
        menu.GetVisualDescendants().OfType<AvNavMenuItem>().First(i => i.Item?.HasChildren() == true);

    private static Path ArrowOf(AvNavMenuItem item) =>
        item.GetVisualDescendants().OfType<Path>().First(p => p.Name == NavMenuItemParts.ItemArrow);

    [AvaloniaFact]
    public void Arrow_Geometry_Is_Centered_Square_And_Unstroked()
    {
        EnsureThemeLoaded();
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        Mount(menu);

        var arrow = ArrowOf(FirstParentItem(menu));
        var bounds = Assert.IsType<StreamGeometry>(arrow.Data).Bounds;

        // 图标在 12×12 Path 正方形内部居中：AABB 不越界、中心 ≈ (6,6)
        Assert.True(bounds.X >= -0.01 && bounds.Y >= -0.01, $"箭头几何起点越出左上 ({bounds.X},{bounds.Y})");
        Assert.True(bounds.Right <= 12.01 && bounds.Bottom <= 12.01, $"箭头几何右/下越界 ({bounds.Right},{bounds.Bottom})");
        Assert.Equal(6, bounds.Center.X, 0);
        Assert.Equal(6, bounds.Center.Y, 0);

        // 无 Stroke：Path.Bounds == Data.AABB，几何中心 (6,6) 即旋转轴心
        // （回归：旧线条 chevron 带 Stroke=1.6，Bounds 被不对称膨胀，旋转中心偏离几何中心 → 两状态错位）
        Assert.Equal(0, arrow.StrokeThickness);
    }

    [AvaloniaFact]
    public void Arrow_Visual_Center_Unchanged_Across_States()
    {
        EnsureThemeLoaded();
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        Mount(menu);

        var item = FirstParentItem(menu);
        var arrow = ArrowOf(item);

        // 无控件旋转：旋转轴心问题（RenderTransform 绕非几何中心）根因已消除
        Assert.Null(arrow.RenderTransform);

        // 收起态：Data = 源几何绕 (6,6) 旋转 90° 的 TransformedGeometry（▸），中心仍 (6,6)
        var collapsed = arrow.Data;
        Assert.Equal(6, collapsed.Bounds.Center.X, 0);
        Assert.Equal(6, collapsed.Bounds.Center.Y, 0);

        // 展开态：Data 切换为源 ▾（StreamGeometry），中心仍 (6,6)——切换零偏移
        item.IsOpen = true;
        Dispatcher.UIThread.RunJobs();
        var expanded = Assert.IsType<StreamGeometry>(arrow.Data);
        Assert.Equal(6, expanded.Bounds.Center.X, 0);
        Assert.Equal(6, expanded.Bounds.Center.Y, 0);
    }
}
