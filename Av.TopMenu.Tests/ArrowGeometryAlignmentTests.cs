using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.NavMenu.Models;
using Av.TopMenu.Controls;
using Xunit;
using Path = Avalonia.Controls.Shapes.Path;

namespace Av.TopMenu.Tests;

/// <summary>
/// 菜单项展开箭头几何对齐回归测试（与 Av.NavMenu 同款 Fluent 实心几何，规格一致）。
/// </summary>
[Collection("Avalonia")]
public class ArrowGeometryAlignmentTests
{
    private static void EnsureThemeLoaded()
    {
        var styles = (Avalonia.Styling.Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.TopMenu/Themes/Generic.axaml"));
        Application.Current!.Styles.Add(styles);
    }

    private static Window Mount(Control content)
    {
        var window = new Window { Width = 800, Height = 120, Content = content };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static AvTopMenuItem FirstParentItem(AvTopMenu menu) =>
        menu.GetVisualDescendants().OfType<AvTopMenuItem>().First(i => i.Item?.HasChildren() == true);

    private static Path ArrowOf(AvTopMenuItem item) =>
        item.GetVisualDescendants().OfType<Path>().First(p => p.Name == TopMenuItemParts.ItemArrow);

    [AvaloniaFact]
    public void Arrow_Geometry_Is_Centered_Square_And_Unstroked()
    {
        EnsureThemeLoaded();
        var menu = new AvTopMenu { ItemsSource = TestTopMenuData.BuildThreeLevel() };
        Mount(menu);

        var arrow = ArrowOf(FirstParentItem(menu));
        var bounds = Assert.IsType<StreamGeometry>(arrow.Data).Bounds;

        // 图标在 12×12 Path 正方形内部居中：AABB 不越界、中心 ≈ (6,6)
        Assert.True(bounds.X >= -0.01 && bounds.Y >= -0.01, $"箭头几何起点越出左上 ({bounds.X},{bounds.Y})");
        Assert.True(bounds.Right <= 12.01 && bounds.Bottom <= 12.01, $"箭头几何右/下越界 ({bounds.Right},{bounds.Bottom})");
        Assert.Equal(6, bounds.Center.X, 0);
        Assert.Equal(6, bounds.Center.Y, 0);

        // 无 Stroke：Path.Bounds == Data.AABB，几何中心 (6,6) 即旋转轴心
        Assert.Equal(0, arrow.StrokeThickness);
    }

    [AvaloniaFact]
    public void Arrow_Visual_Center_Unchanged_Across_States()
    {
        EnsureThemeLoaded();
        var menu = new AvTopMenu { ItemsSource = TestTopMenuData.BuildThreeLevel() };
        Mount(menu);

        var item = FirstParentItem(menu);
        var arrow = ArrowOf(item);

        // 无控件旋转：旋转轴心问题（RenderTransform 绕非几何中心）根因已消除
        Assert.Null(arrow.RenderTransform);

        // 一级项收起态：源 ▾（StreamGeometry），中心 (6,6)
        Assert.IsType<StreamGeometry>(arrow.Data);

        // 一级项打开态：Data 切换为旋转 180° 的 ▴（TransformedGeometry），中心仍 (6,6)——切换零偏移
        item.IsOpen = true;
        Dispatcher.UIThread.RunJobs();
        var opened = arrow.Data;
        Assert.Equal(6, opened.Bounds.Center.X, 0);
        Assert.Equal(6, opened.Bounds.Center.Y, 0);
    }
}
