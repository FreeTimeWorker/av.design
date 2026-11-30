using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Breadcrumb.Controls;
using Av.Breadcrumb.Models;
using Xunit;
using Path = Avalonia.Controls.Shapes.Path;

namespace Av.Breadcrumb.Tests;

/// <summary>
/// AvBreadcrumb 视觉/交互回归测试（2026-09-03 用户反馈驱动）：
/// 1. 图标示例（内联 Geometry）不显示——PART_Icon 是裸 ContentControl，Geometry 内容无呈现路径；
///    修复：模板增加 PART_IconPath（Geometry 直接走 Path 渲染），代码按 Icon 类型分派。
/// 2. 悬停/选中反馈带着分隔符一起——:pointerover 把 Opacity 0.75 设在整项（含尾部分隔符）；
///    修复：悬停淡化只作用于文本与图标区，分隔符不参与。
/// 3. 点击省略号不展开 / 点击导航不生效——真实鼠标管线回归（原测试仅覆盖键盘 Enter）。
/// 4. 伪类/样式类遵循主题驱动约定（全部走模板内命名 PART + 主题令牌，无硬编码样式分支）。
/// </summary>
[Collection("Avalonia")]
public class AvBreadcrumbRegressionTests
{
    private const string HomeIcon =
        "M 3 9.5 L 8 5 L 13 9.5 V 15 H 10.5 V 11 H 5.5 V 15 H 3 Z";

    private static T PartOf<T>(AvBreadcrumbItem item, string name) where T : Control =>
        item.GetVisualDescendants().OfType<T>().FirstOrDefault(c => c.Name == name)
        ?? throw new Xunit.Sdk.XunitException($"PART '{name}' 未在项模板中找到");

    private static Point CenterIn(Control target, Window window) =>
        target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window)!.Value;

    /// <summary>真实鼠标管线：移动到目标中心并按下/抬起（命中测试 + 路由均走系统输入）。</summary>
    private static void RealClick(Window window, Point point)
    {
        window.MouseMove(point, RawInputModifiers.None);
        window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    private static void ClearTransitions(AvBreadcrumbItem item)
    {
        // 关闭状态过渡，使伪类生效后的属性值为瞬时终值（headless 无时钟推进，断言稳定）
        item.Transitions = null;
        foreach (var c in item.GetVisualDescendants().OfType<Control>())
        {
            c.Transitions = null;
        }
    }

    #region 1. Geometry 图标渲染

    [AvaloniaFact]
    public void Geometry_Icon_Renders_Via_Path_Not_Fallback_Text()
    {
        var geometry = StreamGeometry.Parse(HomeIcon);
        var bc = new AvBreadcrumb
        {
            ItemsSource = new object[]
            {
                new BreadcrumbItem { Text = "首页", Icon = geometry },
                new BreadcrumbItem { Text = "产品中心" },
            },
        };
        TestSupport.Mount(bc);

        var c0 = Assert.IsType<AvBreadcrumbItem>(bc.ContainerFromIndex(0));
        var iconPath = PartOf<Path>(c0, BreadcrumbItemParts.IconPath);

        // 几何图标：Path 呈现（Data = 原几何），裸 ContentControl 槽位不承载内容
        Assert.True(iconPath.IsVisible, "Geometry 图标应走 PART_IconPath 渲染");
        Assert.Same(geometry, iconPath.Data);
        var iconSlot = PartOf<ContentControl>(c0, BreadcrumbItemParts.Icon);
        Assert.False(iconSlot.IsVisible, "Geometry 图标不应再落入 ContentControl 文本回退槽");
    }

    [AvaloniaFact]
    public void NonGeometry_Icon_Stays_In_ContentControl_Slot()
    {
        var bc = new AvBreadcrumb
        {
            ItemsSource = new object[]
            {
                new BreadcrumbItem { Text = "首页", Icon = "★" },
            },
        };
        TestSupport.Mount(bc);

        var c0 = Assert.IsType<AvBreadcrumbItem>(bc.ContainerFromIndex(0));
        var iconSlot = PartOf<ContentControl>(c0, BreadcrumbItemParts.Icon);
        var iconPath = PartOf<Path>(c0, BreadcrumbItemParts.IconPath);

        Assert.True(iconSlot.IsVisible);
        Assert.Equal("★", iconSlot.Content);
        Assert.False(iconPath.IsVisible, "非 Geometry 图标不应出现在 Path 槽位");
        Assert.Null(iconPath.Data);
    }

    #endregion

    #region 2. 悬停反馈不包含分隔符

    [AvaloniaFact]
    public void Hover_Dims_Link_Content_But_Not_Separator_Or_Item_Root()
    {
        var bc = new AvBreadcrumb { ItemsSource = new[] { "首页", "产品中心", "分类" } };
        var window = TestSupport.Mount(bc);

        var c0 = Assert.IsType<AvBreadcrumbItem>(bc.ContainerFromIndex(0));
        ClearTransitions(c0);

        var content = PartOf<ContentPresenter>(c0, BreadcrumbItemParts.ContentPresenter);
        var separator = PartOf<ContentControl>(c0, BreadcrumbItemParts.Separator);

        // 悬停文本区（ContentPresenter 中心，避开分隔符间隙）
        window.MouseMove(CenterIn(content, window), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        Assert.Contains(":pointerover", c0.Classes);
        Assert.Equal(1.0, c0.Opacity);                       // 整项（含分隔符）不再整体淡化
        Assert.Equal(0.75, content.Opacity);                 // 悬停淡化只作用于文本
        Assert.Equal(1.0, separator.Opacity);                // 分隔符不参与选中反馈
    }

    #endregion

    #region 3. 真实鼠标点击管线（省略号展开 / 导航触发）

    [AvaloniaFact]
    public void Real_Mouse_Click_Ellipsis_Expands()
    {
        var bc = new AvBreadcrumb { ItemsSource = new[] { "首页", "产品", "分类", "详情", "规格" }, MaxVisible = 3 };
        var window = TestSupport.Mount(bc);

        var ellipsis = Assert.IsType<AvBreadcrumbItem>(bc.ContainerFromIndex(1));
        Assert.True(ellipsis.IsEllipsis);

        RealClick(window, CenterIn(ellipsis, window));

        Assert.True(bc.IsExpanded);
        Assert.Equal(5, bc.Items.Count); // 展开后全量渲染
    }

    [AvaloniaFact]
    public void Real_Mouse_Click_Link_Runs_Command_And_Raises_ItemClicked()
    {
        var cmd = new RecordingCommand();
        var first = new BreadcrumbItem { Text = "首页", Command = cmd, CommandParameter = "Home" };
        var bc = new AvBreadcrumb { ItemsSource = new object[] { first, new BreadcrumbItem { Text = "产品中心" } } };
        var window = TestSupport.Mount(bc);

        var clicked = false;
        bc.ItemClicked += (_, _) => clicked = true;

        var c0 = Assert.IsType<AvBreadcrumbItem>(bc.ContainerFromIndex(0));
        var content = PartOf<ContentPresenter>(c0, BreadcrumbItemParts.ContentPresenter);
        RealClick(window, CenterIn(content, window));

        Assert.Equal(1, cmd.ExecuteCount);
        Assert.Equal("Home", cmd.LastParameter);
        Assert.True(clicked);
    }

    [AvaloniaFact]
    public void Real_Mouse_Click_Current_Last_Item_Does_Nothing()
    {
        var bc = new AvBreadcrumb { ItemsSource = new[] { "首页", "产品中心", "当前页" } };
        var window = TestSupport.Mount(bc);

        var clicked = false;
        bc.ItemClicked += (_, _) => clicked = true;

        var last = Assert.IsType<AvBreadcrumbItem>(bc.ContainerFromIndex(2));
        Assert.True(last.IsLast);
        RealClick(window, CenterIn(last, window));

        Assert.False(clicked); // 最后一项（当前页）不可触发
    }

    #endregion
}
