using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.NavMenu.Controls;
using Av.NavMenu.Enums;
using Av.NavMenu.Models;
using Av.Theme.Runtime;
using Xunit;
using Path = Avalonia.Controls.Shapes.Path;

namespace Av.NavMenu.Tests;

/// <summary>
/// NavMenu 布局/几何断言测试（视觉回归护栏）。
/// 把"看着别扭"的视觉错位变成可量化断言：
/// 1. 几何资源必须居中于 Path（12x12）概念框内——超界 + 旋转 90°/180° 会让图标内容在按钮内跳变。
///    实测根因：Arrow 原 Data y6-14 偏下且下边界超 12、Collapse 原 x7-15 偏右、Expand 原 x3-17 严重超界，
///    导致箭头/折叠图标相对外部控件位置偏移（用户反馈"箭头位置不对"）。
/// 2. 折叠开关按钮：展开态贴左下、折叠态水平居中（AntD 惯例，§7.1）。
/// 3. 折叠态图标条：项图标水平居中、标题与箭头隐藏（§13.3）。
/// 4. 行内箭头右对齐不溢出；展开子级宿主高度 = 子项行高之和且子项不重叠。
/// 令牌经 ThemeManager 注入真实 keys.toml 值（240/64/28/40…），断言使用生产值而非魔法数。
/// </summary>
[Collection("Avalonia")]
public class AvNavMenuLayoutTests
{
    private const string KeysTomlPath = @"D:\Avalonia_Project\Design\Design\Themes\keys.toml";

    private static ThemeDefinition? _themeDef;

    private static void EnsureTheme()
    {
        // Avalonia.Headless.XUnit 每个测试方法重建 Application：样式与令牌每次注入，
        // Styles 不能复用同一实例（会抛 "The Styles already has a owner"）；ThemeDefinition 是纯数据可缓存。
        Application.Current!.Styles.Add(
            (Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.NavMenu/Themes/Generic.axaml")));

        _themeDef ??= ThemeBuilder.Build(new ThemeBuilder.Options
        {
            Name = "navmenu-layout-test",
            IsDark = false,
            KeysTomlPath = KeysTomlPath,
        }).Theme;
        ThemeManager.Instance.Apply(_themeDef);
    }

    private static Window Mount(AvNavMenu menu)
    {
        menu.HorizontalAlignment = HorizontalAlignment.Left; // 锚定左侧，绝对坐标断言有明确基准
        var window = new Window { Width = 400, Height = 600, Content = menu };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static AvNavMenuItem ItemOf(AvNavMenu menu, string key)
        => menu.GetVisualDescendants().OfType<AvNavMenuItem>().First(i => i.Item?.Key == key);

    private static T PartOf<T>(Visual root, string name) where T : Control
        => root.GetVisualDescendants().OfType<T>().FirstOrDefault(c => c.Name == name)
           ?? throw new Xunit.Sdk.XunitException($"PART '{name}' 未找到");

    private static StreamGeometry LoadGeometry(string dictionaryUri, string key)
    {
        var dict = (ResourceDictionary)AvaloniaXamlLoader.Load(new Uri(dictionaryUri));
        return (StreamGeometry)dict[key]!;
    }

    #region 几何资源（箭头 / 折叠开关图标）

    [AvaloniaFact]
    public void Arrow_Geometry_Is_Centered_Inside_12px_Path()
    {
        var nav = LoadGeometry("avares://Av.NavMenu/Themes/NavMenu.Resources.axaml", "NavMenuArrowGeometry");
        var top = LoadGeometry("avares://Av.TopMenu/Themes/TopMenu.Resources.axaml", "TopMenuArrowGeometry");

        foreach (var g in new[] { nav, top })
        {
            // Fluent 实心箭头（与 Av.Tree 同款，缩放居中于 12×12）：AABB 中心 (6,6)；
            // 原线条 chevron（M 9 6 L 5 10 L 9 14）中心 (7,10) 偏下 4px 且下边界 14 超界
            AssertGeometryCentered(g, 12, 6, 6, "箭头几何");
        }
    }

    [AvaloniaFact]
    public void Collapse_And_Expand_Icon_Geometries_Are_Centered_And_Consistent()
    {
        var collapse = LoadGeometry("avares://Av.NavMenu/Themes/NavMenu.Resources.axaml", "NavMenuCollapseIconGeometry");
        var expand = LoadGeometry("avares://Av.NavMenu/Themes/NavMenu.Resources.axaml", "NavMenuExpandIconGeometry");

        // 折叠开关（◀ 展开态 / ▶ 折叠态）改为 Tree 披露三角单箭头：两态均居中于 12x12（中心 ≈(6,6)）、
        // 不越界（含控制点全部夹取在框内）。折叠态 = 代码切换几何 Data（NavMenuExpandIconGeometry 为 ◀ 绕 (6,6)
        // 预烘焙的 180° 版本）——**不用控件 RenderTransform**（2026-09-12 实测：渲染不套用
        // RenderTransformOrigin，绕元素原点旋转会把图标移出盒子并被 Button 裁切）。几何中心与盒子中心重合
        // → 切换零偏移（单三角非 180° 对称图形，不能要求两态 Bounds 逐像素相等，只要求尺寸一致 + 各自居中）。
        AssertGeometryCentered(collapse, 12, 6, 6, "折叠开关图标");
        AssertGeometryCentered(expand, 12, 6, 6, "展开开关图标");
        Assert.Equal(collapse.Bounds.Width, expand.Bounds.Width, 2d);
        Assert.Equal(collapse.Bounds.Height, expand.Bounds.Height, 2d);
    }

    #endregion

    #region 折叠开关按钮位置（§7.1 AntD 惯例）

    [AvaloniaFact]
    public void Expanded_CollapseToggle_Sits_Bottom_Left()
    {
        EnsureTheme();
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        Mount(menu);

        var toggle = PartOf<Button>(menu, NavMenuParts.CollapseToggle);
        Assert.Equal(240, menu.Bounds.Width, 1d);     // Av.Double.NavMenu.Width
        Assert.Equal(8, toggle.Bounds.X, 1d);         // Left + Margin 8（展开态左下）
        Assert.Equal(28, toggle.Bounds.Width, 1d);    // Av.Double.NavMenu.CollapseButton.Size
        Assert.Equal(22, toggle.Bounds.Center.X, 1d); // 8 + 28/2
    }

    [AvaloniaFact]
    public void Collapsed_CollapseToggle_Is_Centered_In_Bar()
    {
        EnsureTheme();
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        Mount(menu);

        menu.IsCollapsed = true;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(64, menu.Bounds.Width, 1d); // Av.Double.NavMenu.CollapsedWidth
        var toggle = PartOf<Button>(menu, NavMenuParts.CollapseToggle);
        Assert.Equal(28, toggle.Bounds.Width, 1d);
        // 折叠态按钮水平居中于图标条（AntD 惯例；2026-09-18 用户重新定案，推翻"两态绝对位置一致"，
        // 代价：切换折叠/展开时按钮横向位移 ≈10px；展开态仍为左下 x=8，见 Expanded_CollapseToggle_Sits_Bottom_Left）
        Assert.Equal(menu.Bounds.Width / 2, toggle.Bounds.Center.X, 1d);
    }

    [AvaloniaFact]
    public void CollapseIcon_Stays_Centered_Inside_Toggle_When_Toggling()
    {
        EnsureTheme();
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        var window = Mount(menu);

        var toggle = PartOf<Button>(menu, NavMenuParts.CollapseToggle);
        var icon = PartOf<Path>(menu, NavMenuParts.CollapseIcon);

        // 展开态：图标布局框居中于按钮。
        // 注意：折叠后图标带 RenderTransform，TranslatePoint 只应用绕 (0,0) 的矩阵、不含 RenderTransformOrigin，
        // 会误报偏移；故统一用 Bounds 链（纯布局坐标）计算中心（渲染不偏移由几何 Data 居中保证）。
        var iconCenter = LayoutOffset(icon, window) + new Point(icon.Bounds.Width / 2, icon.Bounds.Height / 2);
        var toggleCenter = LayoutOffset(toggle, window) + new Point(toggle.Bounds.Width / 2, toggle.Bounds.Height / 2);
        Assert.Equal(toggleCenter.X, iconCenter.X, 1.5);
        Assert.Equal(toggleCenter.Y, iconCenter.Y, 1.5);

        menu.IsCollapsed = true; // 图标改切几何 Data（▶ = ◀ 的 180° 预烘焙版）
        Dispatcher.UIThread.RunJobs();

        // 无控件旋转 → 布局框不因变换而偏移；图标布局框仍居中于按钮
        // （视觉不偏移由"几何居中 + 无 RenderTransform"共同保证，见 AvNavMenuTemplateTests.AssertGeometryFitsIconBox）
        var iconCenter2 = LayoutOffset(icon, window) + new Point(icon.Bounds.Width / 2, icon.Bounds.Height / 2);
        var toggleCenter2 = LayoutOffset(toggle, window) + new Point(toggle.Bounds.Width / 2, toggle.Bounds.Height / 2);
        Assert.Equal(toggleCenter2.X, iconCenter2.X, 1.5);
        Assert.Equal(toggleCenter2.Y, iconCenter2.Y, 1.5);
        // 折叠态按钮水平居中于图标条（AntD 惯例，2026-09-18 定案）
        Assert.Equal(menu.Bounds.Width / 2, toggle.Bounds.Center.X, 1d);
    }

    /// <summary>元素布局框左上角相对指定祖先的偏移（纯 Bounds 链，不含 RenderTransform）。</summary>
    private static Point LayoutOffset(Visual child, Visual ancestor)
    {
        double x = 0, y = 0;
        for (var v = child; v != null && v != ancestor; v = (Visual)v.GetVisualParent()!)
        {
            x += v.Bounds.X;
            y += v.Bounds.Y;
        }
        return new Point(x, y);
    }

    #endregion

    #region AvNavMenuItem 行布局（§13.3 / 行内箭头）

    [AvaloniaFact]
    public void Collapsed_Item_Icon_Is_Centered_In_Bar()
    {
        EnsureTheme();
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("d", "仪表盘") { Icon = "◆" },
            new NavMenuItem("s", "设置", new[] { new NavMenuItem("c", "子项") }) { Icon = "⚙" },
        };
        var menu = new AvNavMenu { ItemsSource = items };
        Mount(menu);

        var settings = ItemOf(menu, "s");
        var icon = PartOf<ContentPresenter>(settings, NavMenuItemParts.ItemIcon);
        var title = PartOf<ContentPresenter>(settings, NavMenuItemParts.ItemTitle);
        var arrow = PartOf<Path>(settings, NavMenuItemParts.ItemArrow);

        // 展开态基准：图标中心 21（1px 边框 + Padding.Left 12 + 半宽 8），紧贴行左
        var expandedCenter = icon.TranslatePoint(new Point(icon.Bounds.Width / 2, icon.Bounds.Height / 2), menu)!.Value.X;
        Assert.Equal(21, expandedCenter, 2d);

        menu.IsCollapsed = true;
        Dispatcher.UIThread.RunJobs();

        // 折叠态：图标水平居中于图标条（AntD 惯例，2026-09-18 用户重新定案，推翻"两态绝对位置一致"；
        // 代价 = 切换折叠/展开时图标横向位移 ≈11px）。居中基准 = 行内容区中心（项 Padding 12,0,12,0 不变），
        // 8px 的 IconMargin 右间距在折叠态被清零，否则"居中单元"会被整体推左 4px。
        Assert.True(settings.IsContainerCollapsed);
        Assert.True(icon.IsVisible);
        var collapsedCenter = icon.TranslatePoint(new Point(icon.Bounds.Width / 2, icon.Bounds.Height / 2), menu)!.Value.X;
        Assert.Equal(menu.Bounds.Width / 2, collapsedCenter, 1d);
        // 图标列与底部折叠开关同轴（折叠态两者都居中）
        var toggle = PartOf<Button>(menu, NavMenuParts.CollapseToggle);
        Assert.Equal(collapsedCenter, toggle.Bounds.Center.X, 1d);
        // 标题与箭头隐藏（:collapsed 选择器）
        Assert.False(title.IsVisible);
        Assert.False(arrow.IsVisible);
    }

    [AvaloniaFact]
    public void Expanded_Item_Icon_Sits_At_Row_Left()
    {
        EnsureTheme();
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("d", "仪表盘") { Icon = "◆" },
        };
        var menu = new AvNavMenu { ItemsSource = items };
        Mount(menu);

        var dashboard = ItemOf(menu, "d");
        var icon = PartOf<ContentPresenter>(dashboard, NavMenuItemParts.ItemIcon);
        var root = PartOf<Border>(dashboard, NavMenuItemParts.ItemRoot);

        Assert.True(icon.IsVisible);
        // 展开态：图标紧贴行内容区最左侧（1px 边框 + Padding.Left 12），标题跟随其后
        var iconLeft = icon.TranslatePoint(new Point(0, 0), menu)!.Value.X;
        var rootLeft = root.TranslatePoint(new Point(0, 0), menu)!.Value.X;
        Assert.Equal(rootLeft + root.BorderThickness.Left + root.Padding.Left, iconLeft, 1d);
        // 与折叠态对比（Collapsed_Item_Icon_Is_Centered_In_Bar）：展开态图标紧贴行左（中心 21），
        // 折叠态改为居中于图标条（中心 = 条宽/2）——切换折叠/展开时图标横向位移是 2026-09-18 定案的已知代价。
        var iconCenter = icon.TranslatePoint(new Point(icon.Bounds.Width / 2, 0), menu)!.Value.X;
        Assert.Equal(21, iconCenter, 2d);
    }

    #region 宽度自适应（§13.3）：居中与条宽无关 / 左侧恒可见 / 宽度不足走横向滚动

    [AvaloniaFact]
    public void Collapsed_Centering_Is_Independent_Of_Bar_Width()
    {
        // CollapsedWidth 可配（Gallery 有 48..80 滑杆）：改条宽不得让"图标 / 折叠开关居中"跑偏，
        // 也不得把行内容挤出图标条（2026-09-18 用户要求：宽度调整不影响居中，左侧任何时候可见）。
        EnsureTheme();
        foreach (var width in new[] { 48d, 56d, 64d, 80d, 96d })
        {
            var menu = new AvNavMenu
            {
                ItemsSource = new List<IHierarchicalMenuItem>
                {
                    new NavMenuItem("d", "仪表盘") { Icon = "◆" },
                    new NavMenuItem("s", "系统设置", new[] { new NavMenuItem("p", "个人资料") }) { Icon = "⚙" },
                },
                IsCollapsed = true,
                CollapsedWidth = width,
            };
            Mount(menu);

            var item = ItemOf(menu, "s");
            var icon = PartOf<ContentPresenter>(item, NavMenuItemParts.ItemIcon);
            var toggle = PartOf<Button>(menu, NavMenuParts.CollapseToggle);
            var scroller = PartOf<ScrollViewer>(menu, NavMenuParts.ScrollViewer);

            Assert.Equal(width, menu.Bounds.Width, 1d);
            // 图标：中心 = 条中心，且完整落在条内（折叠态行自然宽 42 ≤ 条宽 → 行被拉伸到条宽）
            Assert.Equal(width / 2, icon.TranslatePoint(new Point(icon.Bounds.Width / 2, 0), menu)!.Value.X, 1d);
            var iconLeft = icon.TranslatePoint(new Point(0, 0), menu)!.Value.X;
            Assert.True(iconLeft >= 0 && iconLeft + icon.Bounds.Width <= width + 0.5,
                $"条宽 {width} 下图标越出图标条: left={iconLeft} w={icon.Bounds.Width}");
            // 折叠开关：中心 = 条中心，且未被挤压（28 = Av.Double.NavMenu.CollapseButton.Size）
            Assert.Equal(28, toggle.Bounds.Width, 1d);
            Assert.Equal(width / 2, toggle.Bounds.Center.X, 1d);
            Assert.True(toggle.Bounds.X >= 0 && toggle.Bounds.Right <= width + 0.5,
                $"条宽 {width} 下折叠开关越出图标条: {toggle.Bounds}");
            // 宽度足够 → 不出现横向滚动区（横向 Auto 只兜底宽度不足）
            Assert.True(scroller.Extent.Width <= scroller.Viewport.Width + 0.5,
                $"条宽 {width} 下不应出现横向滚动: Extent={scroller.Extent.Width} Viewport={scroller.Viewport.Width}");
        }
    }

    [AvaloniaFact]
    public void Collapsed_Tiny_Bar_Keeps_Toggle_Unsqeezed_And_Content_Visible()
    {
        // 条宽 < 开关 28 + 左右 Margin 8(44) 时旧实现在挤压按钮：实测 36/30 时按钮被压到 20/14，
        // 内部 28px 底色与图标被按钮边界左右裁掉（用户记忆中的"宽度太窄 → 左边被遮挡"）。
        // 修复：折叠态水平 Margin 归零（所需宽度 44 → 28）。条宽 < 行自然宽 42 时行保留自然宽 + 出横向滚动，
        // 图标仍在条内可见（不再把行压进负宽内容区）。
        EnsureTheme();
        foreach (var width in new[] { 44d, 40d, 36d })
        {
            var menu = new AvNavMenu
            {
                ItemsSource = new List<IHierarchicalMenuItem>
                {
                    new NavMenuItem("d", "仪表盘") { Icon = "◆" },
                    new NavMenuItem("s", "系统设置", new[] { new NavMenuItem("p", "个人资料") }) { Icon = "⚙" },
                },
                IsCollapsed = true,
                CollapsedWidth = width,
            };
            Mount(menu);

            var toggle = PartOf<Button>(menu, NavMenuParts.CollapseToggle);
            Assert.Equal(28, toggle.Bounds.Width, 1d); // 不再被挤压
            Assert.Equal(width / 2, toggle.Bounds.Center.X, 1d);
            Assert.True(toggle.Bounds.X >= 0 && toggle.Bounds.Right <= width + 0.5,
                $"条宽 {width} 下折叠开关被裁: {toggle.Bounds}");

            var icon = PartOf<ContentPresenter>(ItemOf(menu, "s"), NavMenuItemParts.ItemIcon);
            var iconLeft = icon.TranslatePoint(new Point(0, 0), menu)!.Value.X;
            Assert.True(iconLeft >= 0 && iconLeft + icon.Bounds.Width <= width + 0.5,
                $"条宽 {width} 下图标被裁: left={iconLeft} w={icon.Bounds.Width}");
        }
    }

    [AvaloniaFact]
    public void Narrow_Expanded_Width_Keeps_Left_Edge_Visible()
    {
        // 窄宽度下行内容起点（图标 / 标题首字）必须仍在视口内——图标恒贴行内容区左缘（13）、标题从 37 起，
        // 两个绝对位置与条宽无关；装不下的部分落到横向滚动区，而不是把内容往左推出可视区。
        EnsureTheme();
        foreach (var width in new[] { 100d, 80d, 60d })
        {
            var menu = new AvNavMenu
            {
                ItemsSource = new List<IHierarchicalMenuItem>
                {
                    new NavMenuItem("long", "农业农村公共库数据同步工具") { Icon = "◆" },
                },
                Width = width,
            };
            Mount(menu);

            var item = ItemOf(menu, "long");
            var icon = PartOf<ContentPresenter>(item, NavMenuItemParts.ItemIcon);
            var title = PartOf<ContentPresenter>(item, NavMenuItemParts.ItemTitle);

            var iconLeft = icon.TranslatePoint(new Point(0, 0), menu)!.Value.X;
            var titleLeft = title.TranslatePoint(new Point(0, 0), menu)!.Value.X;
            Assert.Equal(13, iconLeft, 1d);  // 1(边框) + 12(行 Padding.Left)
            Assert.Equal(37, titleLeft, 1d); // 13 + 图标 16 + IconMargin 8
            Assert.True(iconLeft >= 0 && iconLeft + icon.Bounds.Width <= width + 0.5,
                $"条宽 {width} 下图标被裁: left={iconLeft} w={icon.Bounds.Width}");
            Assert.True(titleLeft >= 0 && titleLeft < width,
                $"条宽 {width} 下标题起点被推出视口: {titleLeft}");
        }
    }

    [AvaloniaFact]
    public void Narrow_Expanded_Width_Scrolls_Horizontally_Instead_Of_Cutting_Title()
    {
        // 宽度不够显示文字 → 保留标题自然宽 + 出现横向滚动条（用户口径：宽度不足只调横向滚动条，确保可用），
        // 文字不再被省略号吞掉；滚到末尾可读全，回到起点左侧仍在。
        EnsureTheme();
        var menu = new AvNavMenu
        {
            ItemsSource = new List<IHierarchicalMenuItem>
            {
                new NavMenuItem("long", "农业农村公共库数据同步工具") { Icon = "◆" },
            },
            Width = 120,
        };
        Mount(menu);

        var scroller = PartOf<ScrollViewer>(menu, NavMenuParts.ScrollViewer);
        var item = ItemOf(menu, "long");
        var row = PartOf<Border>(item, NavMenuItemParts.ItemRoot);
        var title = PartOf<ContentPresenter>(item, NavMenuItemParts.ItemTitle);

        Assert.Equal(ScrollBarVisibility.Auto, scroller.HorizontalScrollBarVisibility);
        Assert.True(scroller.Extent.Width > scroller.Viewport.Width + 1,
            $"宽度不足时应可横向滚动: Extent={scroller.Extent.Width} Viewport={scroller.Viewport.Width}");
        Assert.Equal(scroller.Extent.Width, row.Bounds.Width, 1d); // 行保留自然宽（不被压回视口）
        var natural = NaturalTextWidth(title);
        Assert.True(title.Bounds.Width >= natural - 1,
            $"标题应拿满自然宽（不再省略）: {title.Bounds.Width} < {natural}");

        // 滚到末尾：标题整段可读
        scroller.Offset = new Vector(scroller.Extent.Width - scroller.Viewport.Width, scroller.Offset.Y);
        Dispatcher.UIThread.RunJobs();
        var titleRight = title.TranslatePoint(new Point(title.Bounds.Width, 0), menu)!.Value.X;
        Assert.True(titleRight <= menu.Bounds.Width + 0.5,
            $"滚到末尾后标题仍越界: {titleRight} > 条宽 {menu.Bounds.Width}");

        // 回到起点：左侧图标仍可见
        scroller.Offset = new Vector(0, scroller.Offset.Y);
        Dispatcher.UIThread.RunJobs();
        var icon = PartOf<ContentPresenter>(item, NavMenuItemParts.ItemIcon);
        Assert.True(icon.TranslatePoint(new Point(0, 0), menu)!.Value.X >= 0, "回到起点后左侧图标应可见");
    }

    [AvaloniaFact]
    public void Default_Width_Has_No_Horizontal_ScrollBar()
    {
        // 回归护栏：横向 Auto 只兜底宽度不足——默认 240 + 常规标题必须不出现横向滚动条。
        EnsureTheme();
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        Mount(menu);

        var scroller = PartOf<ScrollViewer>(menu, NavMenuParts.ScrollViewer);
        Assert.True(scroller.Extent.Width <= scroller.Viewport.Width + 0.5,
            $"默认宽度不应出现横向滚动: Extent={scroller.Extent.Width} Viewport={scroller.Viewport.Width}");
    }

    [AvaloniaFact]
    public void Collapsed_Centering_Survives_Vertical_Overflow()
    {
        // 纵向溢出时居中基准不得变化：Fluent 滚动条为覆盖式（不占布局宽）→ 视口宽 = 条宽 → 中心仍是条中心。
        EnsureTheme();
        var items = new List<IHierarchicalMenuItem>();
        for (int i = 0; i < 12; i++) items.Add(new NavMenuItem($"k{i}", $"菜单项 {i}") { Icon = "◆" });
        var menu = new AvNavMenu { ItemsSource = items, IsCollapsed = true, Height = 200 };
        Mount(menu);

        var scroller = PartOf<ScrollViewer>(menu, NavMenuParts.ScrollViewer);
        Assert.True(scroller.Extent.Height > scroller.Viewport.Height + 1, "前置条件：应存在纵向溢出");
        Assert.Equal(menu.Bounds.Width, scroller.Viewport.Width, 1d); // 滚动条不占宽
        var icon = PartOf<ContentPresenter>(ItemOf(menu, "k1"), NavMenuItemParts.ItemIcon);
        Assert.Equal(menu.Bounds.Width / 2,
            icon.TranslatePoint(new Point(icon.Bounds.Width / 2, 0), menu)!.Value.X, 1d);
    }

    [AvaloniaFact]
    public void Indented_Row_Is_Reachable_By_Horizontal_Scroll_At_Narrow_Width()
    {
        // 子级缩进（IndentWidth × Depth）把整行推到右侧：窄宽度下三级行内容会落到视口之外，
        // 修复后它落在横向滚动区里（可滚到、起点仍在视口内），不被静默裁掉。
        EnsureTheme();
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("s", "系统设置", new[]
            {
                new NavMenuItem("p", "个人资料"),
                new NavMenuItem("sec", "安全中心", new[] { new NavMenuItem("log", "操作日志") }),
            }),
        };
        var menu = new AvNavMenu { ItemsSource = items, Width = 90, OpenKeys = new[] { "s", "sec" } };
        Mount(menu);
        Settle();

        var scroller = PartOf<ScrollViewer>(menu, NavMenuParts.ScrollViewer);
        var log = ItemOf(menu, "log");
        var row = PartOf<Border>(log, NavMenuItemParts.ItemRoot);
        var title = PartOf<ContentPresenter>(log, NavMenuItemParts.ItemTitle);

        Assert.Equal(40, row.TranslatePoint(new Point(0, 0), menu)!.Value.X, 1d); // 缩进 20 × 2
        Assert.Equal(0, scroller.Offset.X, 1d); // 起点：行首（缩进）可见
        Assert.True(scroller.Extent.Width > scroller.Viewport.Width + 1,
            $"三级行超出视口时应可横向滚动: Extent={scroller.Extent.Width} Viewport={scroller.Viewport.Width}");

        scroller.Offset = new Vector(scroller.Extent.Width - scroller.Viewport.Width, scroller.Offset.Y);
        Dispatcher.UIThread.RunJobs();
        var titleRight = title.TranslatePoint(new Point(title.Bounds.Width, 0), menu)!.Value.X;
        Assert.True(titleRight <= menu.Bounds.Width + 0.5,
            $"滚到末尾后三级行标题仍越界: {titleRight} > 条宽 {menu.Bounds.Width}");
    }

    /// <summary>标题文本的自然宽度（同字体同字号游离探针无限宽测量；presenter.Bounds 在拉伸/省略下不可信）。</summary>
    private static double NaturalTextWidth(ContentPresenter title)
    {
        var text = title.GetVisualChildren().OfType<TextBlock>().FirstOrDefault()
            ?? throw new Xunit.Sdk.XunitException("标题 TextBlock 未找到（模板未应用？）");
        var probe = new TextBlock
        {
            Text = text.Text,
            FontFamily = text.FontFamily,
            FontSize = text.FontSize,
            FontWeight = text.FontWeight,
        };
        probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return probe.DesiredSize.Width;
    }

    #endregion

    #region 折叠态无图标项的文字兜底图标（§13.3）

    [AvaloniaFact]
    public void Collapsed_Iconless_Item_Uses_First_Title_Char_As_Icon()
    {
        EnsureTheme();
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("a", "识别任务"),
            new NavMenuItem("b", "任务记录"),
        };
        var menu = new AvNavMenu { ItemsSource = items };
        Mount(menu);

        menu.IsCollapsed = true;
        Dispatcher.UIThread.RunJobs();

        foreach (var (key, expected) in new[] { ("a", "识"), ("b", "任") })
        {
            var item = ItemOf(menu, key);
            var presenter = PartOf<ContentPresenter>(item, NavMenuItemParts.ItemIcon);
            Assert.True(presenter.IsVisible, "折叠态无图标项图标槽应可见（文字兜底）");
            var text = Assert.IsType<TextBlock>(presenter.Content);
            Assert.Equal(expected, text.Text);
            Assert.Contains("navmenu-texticon", text.Classes);
            // 放大档：字号令牌 Av.Double.NavMenu.Item.TextIconSize(16) 大于标题字号 MD(14)
            Assert.Equal(16, text.FontSize, 1d);
        }
    }

    [AvaloniaFact]
    public void Expanded_Iconless_Item_Has_No_Fallback_Icon()
    {
        EnsureTheme();
        var items = new List<IHierarchicalMenuItem> { new NavMenuItem("a", "识别任务") };
        var menu = new AvNavMenu { ItemsSource = items };
        Mount(menu);

        // 展开态标题可见，文字兜底图标冗余 → 图标槽保持隐藏（TopMenu 同款"无图标不占位"）
        var presenter = PartOf<ContentPresenter>(ItemOf(menu, "a"), NavMenuItemParts.ItemIcon);
        Assert.False(presenter.IsVisible);
        Assert.Null(presenter.Content);
    }

    [AvaloniaFact]
    public void Fallback_To_Text_Icon_Can_Be_Disabled()
    {
        EnsureTheme();
        var items = new List<IHierarchicalMenuItem> { new NavMenuItem("a", "识别任务") };
        var menu = new AvNavMenu { ItemsSource = items, FallbackToTextIcon = false, IsCollapsed = true };
        Mount(menu);

        var presenter = PartOf<ContentPresenter>(ItemOf(menu, "a"), NavMenuItemParts.ItemIcon);
        Assert.False(presenter.IsVisible); // 显式关闭 → 保持空白（旧行为）
    }

    [AvaloniaFact]
    public void Fallback_Icon_Follows_Title_Change_And_Takes_Whole_Grapheme()
    {
        EnsureTheme();
        var model = new NavMenuItem("a", "识别任务");
        var items = new List<IHierarchicalMenuItem> { model };
        var menu = new AvNavMenu { ItemsSource = items, IsCollapsed = true };
        Mount(menu);

        var presenter = PartOf<ContentPresenter>(ItemOf(menu, "a"), NavMenuItemParts.ItemIcon);
        Assert.Equal("识", Assert.IsType<TextBlock>(presenter.Content).Text);

        // 代理对（U+20BB7）必须整个字素簇取，不能截出半个字符
        model.Title = "𠮷野家";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("𠮷", Assert.IsType<TextBlock>(presenter.Content).Text);
    }

    [AvaloniaFact]
    public void Configured_Icon_Wins_Over_Text_Fallback()
    {
        EnsureTheme();
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("a", "仪表盘") { Icon = "◆" },
            new NavMenuItem("b", "识别任务"),
        };
        var menu = new AvNavMenu { ItemsSource = items, IsCollapsed = true };
        Mount(menu);

        // 有图标 → 字体图标；无图标 → 文字兜底，两者同处图标槽
        Assert.Equal("◆", Assert.IsType<TextBlock>(PartOf<ContentPresenter>(ItemOf(menu, "a"), NavMenuItemParts.ItemIcon).Content).Text);
        Assert.Equal("识", Assert.IsType<TextBlock>(PartOf<ContentPresenter>(ItemOf(menu, "b"), NavMenuItemParts.ItemIcon).Content).Text);
    }

    #endregion

    #region 侧栏靠左（折叠/展开两态均不居中浮动）

    [AvaloniaFact]
    public void Menu_Stays_Left_Aligned_In_Wider_Container_Both_States()
    {
        // 组件宽度是显式 Width（240/折叠 64）：Avalonia 对「显式 Width + Stretch」按居中排布，
        // 放在更宽的容器里会浮到中间（用户反馈"缩起来后位置在中间，看着很丑"）。
        // 主题 Setter HorizontalAlignment=Left 后恒贴左缘（不显式设对齐以验证主题默认值）。
        EnsureTheme();
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        var window = new Window { Width = 600, Height = 600, Content = menu };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0, menu.Bounds.X, 1d);
        Assert.Equal(240, menu.Bounds.Width, 1d);

        menu.IsCollapsed = true;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(64, menu.Bounds.Width, 1d);
        Assert.Equal(0, menu.Bounds.X, 1d); // 折叠态同样贴左，不居中
    }

    #endregion

    [AvaloniaFact]
    public void Expanded_Item_Arrow_Aligns_To_Row_Right()
    {
        EnsureTheme();
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        Mount(menu);

        var settings = ItemOf(menu, "settings");
        var root = PartOf<Border>(settings, NavMenuItemParts.ItemRoot);
        var arrow = PartOf<Path>(settings, NavMenuItemParts.ItemArrow);
        var title = PartOf<ContentPresenter>(settings, NavMenuItemParts.ItemTitle);

        Assert.True(arrow.IsVisible); // 有子级 → 箭头可见
        Assert.Equal(12, root.Padding.Right, 0.1d); // Av.Thickness.NavMenu.Item.Padding
        // 箭头右对齐于行内容区且不溢出（TranslatePoint 参数为相对调用者自身的点）
        var arrowRight = arrow.TranslatePoint(new Point(arrow.Bounds.Width, 0), menu)!.Value.X;
        var rootRight = root.TranslatePoint(new Point(root.Bounds.Width, 0), menu)!.Value.X;
        Assert.True(arrowRight <= rootRight - 1, $"箭头溢出行右缘: arrow.Right={arrowRight} root.Right={rootRight}");
        Assert.True(arrowRight >= rootRight - root.Padding.Right - 16,
            $"箭头未贴右: arrow.Right={arrowRight} 内容区右缘={rootRight - root.Padding.Right}");
        // 标题在箭头左侧（title 与 arrow 同为 Grid 子元素，同父坐标系可直接比较）
        Assert.True(title.Bounds.Right <= arrow.Bounds.Left + 1);
    }

    [AvaloniaFact]
    public void Open_Children_Host_Height_Matches_Child_Rows_No_Overlap()
    {
        EnsureTheme();
        var menu = new AvNavMenu
        {
            ItemsSource = TestMenuData.BuildThreeLevel(),
            OpenKeys = new[] { "settings" }, // 预置展开（程序化跳变，无动画）
        };
        Mount(menu);
        for (int i = 0; i < 10; i++) Dispatcher.UIThread.RunJobs(); // 等待子项模板就绪后的重试展开

        var settings = ItemOf(menu, "settings");
        var host = PartOf<StackPanel>(settings, NavMenuItemParts.ItemChildrenHost);
        var profile = ItemOf(menu, "profile");
        var security = ItemOf(menu, "security");

        Assert.True(host.IsVisible);
        Assert.True(host.Bounds.Height > 0, "子级宿主高度为 0（子项被 ClipToBounds 裁剪）");
        // 高度 = 子项行高之和（40×2=80），而非 0 / 最大子项 / 重叠
        Assert.Equal(80, host.Bounds.Height, 2d);
        Assert.Equal(40, profile.Bounds.Height, 1d); // Av.Double.NavMenu.Item.Height
        Assert.Equal(40, security.Bounds.Height, 1d);
        Assert.True(profile.Bounds.Bottom <= security.Bounds.Top + 0.5); // StackPanel 垂直排列不重叠
    }

    [AvaloniaFact]
    public void Selected_Item_Title_Is_SemiBold()
    {
        EnsureTheme();
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        Mount(menu);

        menu.SelectedKey = "settings";
        Dispatcher.UIThread.RunJobs();

        var settings = ItemOf(menu, "settings");
        var title = PartOf<ContentPresenter>(settings, NavMenuItemParts.ItemTitle);
        Assert.Equal(FontWeight.SemiBold, title.FontWeight); // :selected → SemiBold（§7.2）
    }

    #endregion

    #region 断言辅助

    [AvaloniaFact]
    public void OpenPopup_Does_Not_Paint_Anchor_As_Selected()
    {
        // 面板打开本身不染色锚点（用户需求：只有被悬停的项高亮；锚点高亮只来自 :pointerover）。
        EnsureTheme();
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("v-1", "首页") { Icon = "◉" },
            new NavMenuItem("v-2", "系统管理", new[] { new NavMenuItem("v-2-1", "用户管理") }) { Icon = "⚙" },
        };
        var menu = new AvNavMenu { ItemsSource = items, Mode = NavMenuMode.Vertical };
        Mount(menu);

        var parent = ItemOf(menu, "v-2");
        // 反射调用 OpenPopup（internal，模拟悬停父项弹出子菜单面板）
        var method = typeof(AvNavMenu).GetMethod("OpenPopup",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        method.Invoke(menu, new object[] { parent });
        Dispatcher.UIThread.RunJobs();

        Assert.True(parent.IsOpen);
        Assert.DoesNotContain(":selected", parent.Classes);
        var root = PartOf<Border>(parent, NavMenuItemParts.ItemRoot);
        var anchorColor = (root.Background as ISolidColorBrush)?.Color;
        Assert.True(anchorColor is null || anchorColor.Value.A == 0,
            $"面板打开后锚点背景应透明，实际={root.Background}");
    }

    [AvaloniaFact]
    public void Hover_Uses_Grey_And_Clears_On_PointerOut()
    {
        // 悬停 = 中性浅灰（与 TopMenu/Dropdown 同一交互语言）；离开后恢复透明（不高亮残留）。
        // 真实指针命中链把 :pointerover 挂在行 Border 上，事件直接 Raise 到行 Border（与命中目标一致）。
        EnsureTheme();
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        var window = Mount(menu);

        var settings = ItemOf(menu, "settings");
        var row = RowOf(settings);

        var hoverToken = TokenColor(menu, "Av.Brush.NavMenu.Item.Bg.Hover");
        Assert.True(Transparent(RowColor(settings)), "初始行背景应透明");

        var pointer = new Pointer(1, PointerType.Mouse, isPrimary: true);
        row.RaiseEvent(new PointerEventArgs(
            InputElement.PointerEnteredEvent, row, pointer, window,
            new Point(5, 5), 0,
            new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.LeftButtonPressed),
            KeyModifiers.None));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(hoverToken, RowColor(settings)); // 悬停 = 中性灰（不再 = 选中色）

        row.RaiseEvent(new PointerEventArgs(
            InputElement.PointerExitedEvent, row, pointer, window,
            new Point(5, 5), 0,
            new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.LeftButtonPressed),
            KeyModifiers.None));
        Dispatcher.UIThread.RunJobs();
        Assert.True(Transparent(RowColor(settings)),
            $"指针离开后背景应透明，实际={RowOf(settings).Background}");
    }

    [AvaloniaFact]
    public void OpenPopup_Registers_Popup_State()
    {
        // 面板状态注册（headless 下 Popup overlay 不 attach/布局，面板项模板与内联子项同机制，
        // 宽度整行覆盖由 StackPanel Stretch 保证；视觉由真实应用 av-inspect 验证）。
        EnsureTheme();
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("v-2", "系统管理", new[] { new NavMenuItem("v-2-1", "用户管理") }) { Icon = "⚙" },
        };
        var menu = new AvNavMenu { ItemsSource = items, Mode = NavMenuMode.Vertical };
        Mount(menu);

        var parent = ItemOf(menu, "v-2");
        var method = typeof(AvNavMenu).GetMethod("OpenPopup",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        method.Invoke(menu, new object[] { parent });
        Dispatcher.UIThread.RunJobs();

        // Popup 内容挂在 overlay 层，反射取 _popupStack → PopupState.Items
        var stackField = typeof(AvNavMenu).GetField("_popupStack",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        var stack = stackField.GetValue(menu)!;
        var peek = stack.GetType().GetMethod("Peek")!.Invoke(stack, null)!;
        var popupItems = (List<AvNavMenuItem>)peek.GetType().GetProperty("Items")!.GetValue(peek)!;
        Assert.Single(popupItems);
        Assert.Equal("v-2-1", popupItems[0].Item?.Key);
    }

    #region 嵌套内联展开：祖先宿主高度连锁（三级菜单）

    [AvaloniaFact]
    public void Third_Level_Expansion_Grows_Ancestor_Hosts()
    {
        // 回归：三级菜单无法展开——子级宿主高度是展开时锁定的显式像素值，
        // 更内层再展开后祖先宿主不增长，第三级行被父宿主 ClipToBounds 裁掉（看似没展开）。
        // 修复：子级高度收敛后沿 ParentItem 链上溯重测祖先宿主高度。
        EnsureTheme();
        var menu = new AvNavMenu
        {
            ItemsSource = TestMenuData.BuildThreeLevel(),
            OpenKeys = new[] { "settings" }, // 先只展开一级
        };
        Mount(menu);
        Settle();

        var settings = ItemOf(menu, "settings");
        var settingsHost = PartOf<StackPanel>(settings, NavMenuItemParts.ItemChildrenHost);
        var security = ItemOf(menu, "security");
        var securityHost = PartOf<StackPanel>(security, NavMenuItemParts.ItemChildrenHost);

        // 一级展开基线：settings 行 40 + 宿主（profile 40 + security 40 = 80）
        Assert.Equal(80, settingsHost.Bounds.Height, 2d);
        Assert.Equal(120, settings.Bounds.Height, 2d);

        // 展开二级 security（含三级叶子 security-log）
        menu.OpenKeys = new[] { "settings", "security" };
        Settle();

        Assert.True(securityHost.IsVisible);
        Assert.Equal(40, securityHost.Bounds.Height, 2d); // security-log 行高
        Assert.Equal(40, ItemOf(menu, "security-log").Bounds.Height, 2d);
        // 祖先宿主连锁增长：settings 宿主 80 → 120（profile 40 + security 40 行 + 40 宿主）
        Assert.Equal(120, settingsHost.Bounds.Height, 2d);
        Assert.Equal(160, settings.Bounds.Height, 2d);
    }

    [AvaloniaFact]
    public void Third_Level_Collapse_Shrinks_Ancestor_Hosts()
    {
        EnsureTheme();
        var menu = new AvNavMenu
        {
            ItemsSource = TestMenuData.BuildThreeLevel(),
            OpenKeys = new[] { "settings", "security" },
        };
        Mount(menu);
        Settle();

        var settingsHost = PartOf<StackPanel>(ItemOf(menu, "settings"), NavMenuItemParts.ItemChildrenHost);
        var securityHost = PartOf<StackPanel>(ItemOf(menu, "security"), NavMenuItemParts.ItemChildrenHost);
        Assert.Equal(120, settingsHost.Bounds.Height, 2d);
        Assert.True(securityHost.IsVisible);

        // 折叠二级：security 宿主清空，settings 宿主应连锁收缩回 80
        menu.OpenKeys = new[] { "settings" };
        Settle();

        Assert.False(securityHost.IsVisible);
        // 隐藏后的宿主不再参与布局（Bounds 保留折叠前旧值），断言显式 Height 归零
        Assert.Equal(0, securityHost.Height, 2d);
        Assert.Equal(80, settingsHost.Bounds.Height, 2d);
        Assert.Equal(120, ItemOf(menu, "settings").Bounds.Height, 2d);
    }

    #endregion

    #region 悬停命中范围（真实鼠标，只高亮指针下那一行）

    [AvaloniaFact]
    public void Hover_SubItem_Highlights_Only_Its_Own_Row_Not_Ancestors()
    {
        // 回归：鼠标移到二级子项上时，:pointerover 沿可视祖先链传播到父级项控件，
        // 旧样式挂在控件级 → 父级行同样被染色。修复后悬停样式挂行 Border 级，
        // 子行不在父行 Border 的命中链上，只有指针下那一行有背景。
        EnsureTheme();
        var menu = new AvNavMenu
        {
            ItemsSource = TestMenuData.BuildThreeLevel(),
            OpenKeys = new[] { "settings" },
        };
        var window = Mount(menu);
        Settle();

        var settings = ItemOf(menu, "settings");
        var profile = ItemOf(menu, "profile");
        var security = ItemOf(menu, "security");
        var hoverToken = TokenColor(menu, "Av.Brush.NavMenu.Item.Bg.Hover");

        // 移动到二级叶子 profile 行
        window.MouseMove(RowCenter(profile, window), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(hoverToken, RowColor(profile));   // 只有 profile
        Assert.True(Transparent(RowColor(settings)), "悬停子项时父级行不应高亮");
        Assert.True(Transparent(RowColor(security)), "悬停子项时同级其他行不应高亮");

        // 移动到二级父项 security 行
        window.MouseMove(RowCenter(security, window), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(hoverToken, RowColor(security));
        Assert.True(Transparent(RowColor(settings)), "悬停 security 时 settings 行不应高亮");
        Assert.True(Transparent(RowColor(profile)), "前一行悬停应已清除");

        // 移回一级 settings 行
        window.MouseMove(RowCenter(settings, window), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(hoverToken, RowColor(settings));
        Assert.True(Transparent(RowColor(profile)) && Transparent(RowColor(security)));

        // 移出菜单（菜单宽 240 之外）→ 全部清除
        window.MouseMove(new Point(380, 300), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.True(Transparent(RowColor(settings)), "移出菜单后不应残留高亮");
    }

    [AvaloniaFact]
    public void Hover_ThirdLevel_Row_Highlights_Only_That_Row()
    {
        EnsureTheme();
        var menu = new AvNavMenu
        {
            ItemsSource = TestMenuData.BuildThreeLevel(),
            OpenKeys = new[] { "settings", "security" }, // 一、二级均展开，含三级叶子
        };
        var window = Mount(menu);
        Settle();

        var settings = ItemOf(menu, "settings");
        var security = ItemOf(menu, "security");
        var log = ItemOf(menu, "security-log");
        var hoverToken = TokenColor(menu, "Av.Brush.NavMenu.Item.Bg.Hover");

        window.MouseMove(RowCenter(log, window), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(hoverToken, RowColor(log)); // 只有三级行高亮
        Assert.True(Transparent(RowColor(security)), "悬停三级项时二级父项不应高亮");
        Assert.True(Transparent(RowColor(settings)), "悬停三级项时一级祖项不应高亮");
    }

    #endregion

    #region 行级辅助（悬停 / 高度断言共用）

    private static Border RowOf(AvNavMenuItem item) => PartOf<Border>(item, NavMenuItemParts.ItemRoot);

    private static Color? RowColor(AvNavMenuItem item)
        => (PartOf<Border>(item, NavMenuItemParts.ItemRoot).Background as ISolidColorBrush)?.Color;

    private static bool Transparent(Color? c) => c is null || c.Value.A == 0;

    private static Color TokenColor(AvNavMenu menu, string key)
    {
        Assert.True(menu.TryFindResource(key, out var value), $"令牌 {key} 未解析（主题未应用？）");
        var brush = Assert.IsAssignableFrom<ISolidColorBrush>(value);
        return brush.Color;
    }

    /// <summary>行中心在窗口坐标系内的位置（真实 MouseMove 命中测试坐标）。</summary>
    private static Point RowCenter(AvNavMenuItem item, Window window)
    {
        var row = RowOf(item);
        return row.TranslatePoint(new Point(row.Bounds.Width / 2, row.Bounds.Height / 2), window)!.Value;
    }

    /// <summary>多跑几轮 Dispatcher，等待子项模板就绪后的重试展开/高度收敛。</summary>
    private static void Settle()
    {
        for (int i = 0; i < 20; i++) Dispatcher.UIThread.RunJobs();
    }

    #endregion

    private static void AssertGeometryInside(StreamGeometry g, double box, string name)
    {
        var b = g.Bounds;
        Assert.True(b.X >= -0.01 && b.Y >= -0.01, $"{name}: 起点越出左上 ({b.X},{b.Y})");
        Assert.True(b.Right <= box + 0.01, $"{name}: 右边界 {b.Right} 超出 Path 尺寸 {box}（几何超界 → 旋转 90°/180° 视觉偏移）");
        Assert.True(b.Bottom <= box + 0.01, $"{name}: 下边界 {b.Bottom} 超出 Path 尺寸 {box}");
    }

    private static void AssertGeometryCentered(StreamGeometry g, double box, double cx, double cy, string name)
    {
        AssertGeometryInside(g, box, name);
        var c = g.Bounds.Center;
        Assert.InRange(c.X, cx - 1.0, cx + 1.0);
        Assert.InRange(c.Y, cy - 1.0, cy + 1.0);
    }

    #endregion
}
