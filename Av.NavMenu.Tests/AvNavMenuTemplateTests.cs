using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.NavMenu.Controls;
using Xunit;
using Path = Avalonia.Controls.Shapes.Path;

namespace Av.NavMenu.Tests;

/// <summary>
/// AvNavMenu 真实主题模板装配测试：加载生产主题（Generic.axaml → NavMenu.Template.axaml）
/// 应用模板，验证 OnApplyTemplate 解析全部 PART 不抛异常、折叠图标随 IsCollapsed 切换几何 Data。
/// 回归 1：PART_CollapseIcon 曾嵌套在 Button 模板内（独立 NameScope），外层作用域
/// e.NameScope.Get 抛 KeyNotFoundException，而测试夹具的程序化模板未复现该结构。
/// 回归 2（2026-09-12）：折叠图标曾用控件 RenderTransform 旋转 180°——实测 Avalonia 12 渲染**不套用**
/// RenderTransformOrigin(0.5,0.5)，旋转绕元素原点 (0,0) 生效，图标被画到自身盒子左上之外，再被
/// Button（ClipToBounds=true）裁掉左半（用户反馈"图标被截断、不在最中间"）。改为几何数据级 180°
/// （NavMenuExpandIconGeometry，已绕 (6,6) 预烘焙）切换 Data，无控件 RenderTransform。
/// </summary>
[Collection("Avalonia")]
public class AvNavMenuTemplateTests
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

    [AvaloniaFact]
    public void Real_Template_Applies_And_Collapse_Icon_Swaps_Geometry()
    {
        EnsureThemeLoaded();
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        Mount(menu);

        // 主题模板已应用 → OnApplyTemplate 执行完毕且未抛 KeyNotFoundException
        Assert.NotNull(menu.Template);

        var toggle = menu.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == NavMenuParts.CollapseToggle);
        var icon = menu.GetVisualDescendants().OfType<Path>().FirstOrDefault(p => p.Name == NavMenuParts.CollapseIcon);
        Assert.NotNull(toggle);
        Assert.NotNull(icon);

        Assert.True(menu.TryFindResource("NavMenuCollapseIconGeometry", out var collapseGeometry));
        Assert.True(menu.TryFindResource("NavMenuExpandIconGeometry", out var expandGeometry));

        // 展开态：◀（点击收起）
        Assert.Same(collapseGeometry, icon!.Data);
        AssertGeometryFitsIconBox(icon);

        menu.IsCollapsed = true;
        Dispatcher.UIThread.RunJobs();

        // 折叠态：▶（几何数据级 180°，非控件旋转）
        Assert.Same(expandGeometry, icon.Data);
        AssertGeometryFitsIconBox(icon);

        menu.IsCollapsed = false;
        Dispatcher.UIThread.RunJobs();
        Assert.Same(collapseGeometry, icon.Data);
    }

    /// <summary>
    /// 根因断言：图标必须"无控件 RenderTransform + 几何 AABB 落在 Path 盒子内"。
    /// 只要加了控件旋转（轴心不在几何中心），渲染就会把内容移出盒子并被 Button 裁切。
    /// </summary>
    private static void AssertGeometryFitsIconBox(Path icon)
    {
        Assert.Null(icon.RenderTransform);

        var box = new Rect(icon.Bounds.Size);
        var data = icon.Data!.Bounds;
        Assert.True(box.Contains(data),
            $"图标几何 {data} 超出 Path 盒子 {box} → 会被 Button(ClipToBounds) 裁切");
        // 居中容差 1px（几何以 (6,6) 为 AABB 中心烘焙）
        Assert.Equal(box.Center.X, data.Center.X, 1d);
        Assert.Equal(box.Center.Y, data.Center.Y, 1d);
    }
}
