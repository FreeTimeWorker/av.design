using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Card.Controls;
using Xunit;
using Path = Avalonia.Controls.Shapes.Path;

namespace Av.Card.Tests;

/// <summary>
/// 折叠面板箭头（PART_CollapseIcon）两态几何回归测试（NavMenu 同款折叠方案）。
/// <para>规格：展开（▾）与折叠（▴）是统一图标注册表里的两枚几何（Av.Geometry.Icon.ChevronDown /
/// Av.Geometry.Icon.ChevronUp，24 画布、纵横比一致 2:1），由代码按状态切换 Path.Data；两几何
/// 经 Stretch=Uniform 在 Path 盒内各自居中后渲染带一致 → 状态切换零偏移。不使用控件
/// RenderTransform 旋转（轴心与几何中心的偏差是历史视觉错位根因，NavMenu 已弃用同款做法）。</para>
/// </summary>
[Collection("Avalonia")]
public class CollapseIconGeometryTests
{
    private const string IconsDictUri = "avares://Av.Card/Themes/Card.Icons.axaml";
    private const string ExpandedKey = "Av.Geometry.Icon.ChevronDown";
    private const string CollapsedKey = "Av.Geometry.Icon.ChevronUp";

    private static void EnsureThemeLoaded()
    {
        var styles = (Avalonia.Styling.Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.Card/Themes/Generic.axaml"));
        Application.Current!.Styles.Add(styles);
    }

    private static Window Mount(Control content)
    {
        var window = new Window { Width = 500, Height = 400, Content = content };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static StreamGeometry LoadIcon(string key)
    {
        var dict = (ResourceDictionary)AvaloniaXamlLoader.Load(new Uri(IconsDictUri));
        return Assert.IsType<StreamGeometry>(dict[key]);
    }

    private static object? Resolve(AvCard card, string key)
        => Avalonia.Controls.ResourceNodeExtensions.TryFindResource(card, key, out var value) ? value : null;

    /// <summary>模拟 Path.Stretch=Uniform：把几何 AABB 等比缩放到 w×h 内并居中。</summary>
    private static Rect StretchUniform(Rect data, double w, double h)
    {
        var scale = Math.Min(w / data.Width, h / data.Height);
        var sw = data.Width * scale;
        var sh = data.Height * scale;
        return new Rect((w - sw) / 2, (h - sh) / 2, sw, sh);
    }

    private static Path IconOf(AvCard card)
        => card.GetVisualDescendants().OfType<Path>().First(p => p.Name == CardParts.CollapseIcon);

    [AvaloniaFact]
    public void Geometry_Pair_Are_Identically_Bounded_And_Centered()
    {
        // 两态几何：24 画布 ChevronDown/ChevronUp，纵横比一致（12×6），AABB 大小相同但纵向位置不同；
        // Stretch=Uniform 在 16×16 Path 盒内各自居中 → 渲染带一致（同大小同中心），状态切换零偏移
        var expanded = LoadIcon(ExpandedKey);
        var collapsed = LoadIcon(CollapsedKey);

        // AABB 大小一致（宽 12、高 6），起点可在 24 画布内任意位置
        Assert.Equal(expanded.Bounds.Width, collapsed.Bounds.Width, 2d);
        Assert.Equal(expanded.Bounds.Height, collapsed.Bounds.Height, 2d);

        foreach (var g in new[] { expanded, collapsed })
        {
            Assert.True(g.Bounds.X >= -0.01 && g.Bounds.Y >= -0.01,
                $"几何起点越出左上 ({g.Bounds.X},{g.Bounds.Y})");
            Assert.True(g.Bounds.Right <= 24.01 && g.Bounds.Bottom <= 24.01,
                $"几何右/下越出 24 画布 ({g.Bounds.Right},{g.Bounds.Bottom})");
        }

        // Stretch=Uniform 到 16×16 Path 盒后：渲染带中心 == Path 盒中心 (8,8)，且两态渲染带重合
        var stretchedExpanded = StretchUniform(expanded.Bounds, 16, 16);
        var stretchedCollapsed = StretchUniform(collapsed.Bounds, 16, 16);
        Assert.Equal(8, stretchedExpanded.Center.X, 3);
        Assert.Equal(8, stretchedExpanded.Center.Y, 3);
        Assert.Equal(8, stretchedCollapsed.Center.X, 3);
        Assert.Equal(8, stretchedCollapsed.Center.Y, 3);
        Assert.Equal(stretchedExpanded, stretchedCollapsed);
    }

    [AvaloniaFact]
    public void Collapse_Toggle_Switches_Data_Without_RenderTransform_And_Keeps_Visual_Position()
    {
        EnsureThemeLoaded();
        var card = new AvCard { Header = "标题", IsCollapsible = true };
        var window = Mount(card);

        var icon = IconOf(card);
        Assert.True(icon.IsVisible);
        // 无控件旋转（NavMenu 方案）：不依赖 RenderTransform 表达状态
        Assert.Null(icon.RenderTransform);

        // 展开态：Data = Av.Geometry.Icon.ChevronDown（与资源同实例），Path 盒 16×16
        var expanded = Resolve(card, ExpandedKey);
        Assert.Same(expanded, icon.Data);
        Assert.Equal(16, icon.Bounds.Width, 2d);
        Assert.Equal(16, icon.Bounds.Height, 2d);

        // 视觉渲染带（Stretch=Uniform）中心 == Path 控件中心
        var visualExpanded = StretchUniform(((Geometry)icon.Data!).Bounds, icon.Bounds.Width, icon.Bounds.Height);
        var center = new Point(icon.Bounds.Width / 2, icon.Bounds.Height / 2);
        Assert.Equal(center.X, visualExpanded.Center.X, 3);
        Assert.Equal(center.Y, visualExpanded.Center.Y, 3);

        // 折叠态：Data 切到 Av.Geometry.Icon.ChevronUp，布局盒与绝对位置不变（零偏移）
        var iconRect = icon.Bounds;
        var topLeft = icon.TranslatePoint(new Point(0, 0), window)!.Value;

        card.IsCollapsed = true;
        Dispatcher.UIThread.RunJobs();

        var collapsed = Resolve(card, CollapsedKey);
        Assert.Same(collapsed, icon.Data); // 状态切换 = Data 切换
        Assert.Equal(iconRect, icon.Bounds); // 布局盒不变
        Assert.Equal(topLeft, icon.TranslatePoint(new Point(0, 0), window)!.Value); // 绝对位置不变

        // 两态渲染带一致（两几何纵横比一致且在 Path 盒内各自 Uniform 居中 → Stretch 结果逐像素一致）
        var visualCollapsed = StretchUniform(((Geometry)icon.Data!).Bounds, icon.Bounds.Width, icon.Bounds.Height);
        Assert.Equal(visualExpanded, visualCollapsed);
    }
}
