using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using Av.Tabs.Controls;
using Av.Tabs.Enums;
using Xunit;

namespace Av.Tabs.Tests;

/// <summary>
/// AvTabs 真实主题模板装配测试：加载生产主题（Generic.axaml → Tabs.Template.axaml）
/// 应用模板，验证 ItemsPresenter 面板方向随 Position 切换、选中项内容挂载。
/// <para>回归 1：ItemsPanel 曾由样式 Setter 提供，存在时序竞态——ItemsPresenter 面板在模板
/// 应用时按属性当前值创建，创建后不随 ItemsPanel 变化重建，导致默认 Top 的标签栏渲染为
/// 纵向 StackPanel（标签竖排）。程序化测试夹具（TabsTestHost.BuildTemplate）在 ItemsPresenter
/// 上显式设置 ItemsPanel，掩盖了该问题。</para>
/// <para>回归 2：XAML 声明式场景下 SelectedIndex 属性先于子元素设置（Items 尚空），曾因
/// "设置时越界即回滚 -1"导致 Items 就绪后不再自动选中，内容区空白。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTabsTemplateTests
{
    private static bool _themeLoaded;

    private static void EnsureThemeLoaded()
    {
        if (_themeLoaded) return;
        _themeLoaded = true;
        var styles = (Avalonia.Styling.Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.Tabs/Themes/Generic.axaml"));
        Application.Current!.Styles.Add(styles);
        Dispatcher.UIThread.RunJobs();
    }

    private static Window Mount(AvTabs tabs)
    {
        var window = new Window { Width = 500, Height = 400, Content = tabs };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static StackPanel GetPanel(AvTabs tabs)
    {
        // 主题模板已应用 → OnApplyTemplate 执行完毕
        Assert.NotNull(tabs.Template);

        // ItemsPresenter 由 ItemsControl 内部管理，用 AvTabs 保存的 PART 引用读取
        var field = typeof(AvTabs).GetField("_partItemsPresenter",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var presenter = Assert.IsType<ItemsPresenter>(field!.GetValue(tabs));
        Assert.NotNull(presenter.Panel);
        return Assert.IsType<StackPanel>(presenter.Panel);
    }

    [AvaloniaFact]
    public void Real_Template_Assembles_Correctly()
    {
        EnsureThemeLoaded();

        // 1. 默认 Top → 标签面板横向（回归 1：修复前为纵向 StackPanel）
        var tabs = new AvTabs { ItemsSource = new[] { "A", "B", "C" } };
        Mount(tabs);
        Assert.Equal(Orientation.Horizontal, GetPanel(tabs).Orientation);

        // 2. Position=Left → 面板纵向；切回 Top → 恢复横向
        tabs.Position = TabsPosition.Left;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(Orientation.Vertical, GetPanel(tabs).Orientation);

        tabs.Position = TabsPosition.Top;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(Orientation.Horizontal, GetPanel(tabs).Orientation);

        // 3. XAML 声明式时序：SelectedIndex 先于 Items → 选中保留且内容挂载（回归 2）
        var tabs2 = new AvTabs();
        tabs2.SelectedIndex = 0; // Items 尚空 → 暂存
        tabs2.ItemsSource = new[] { "A", "B", "C" };
        Mount(tabs2);
        Assert.Equal(0, tabs2.SelectedIndex);

        var contentField = typeof(AvTabs).GetField("_partContent",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var cp = Assert.IsType<ContentPresenter>(contentField!.GetValue(tabs2));
        Assert.Equal("A", cp.Content);

        // 4. 指示条贴底（Top 位置）：InkBar 在 Canvas 内，Canvas 忽略 VerticalAlignment，
        //    厚度轴位置由代码控制（回归 3：修复前贴 Canvas 顶部 y=0）
        var inkField = typeof(AvTabs).GetField("_partInkBar",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var ink = Assert.IsType<Border>(inkField!.GetValue(tabs2));
        var tt = Assert.IsType<TranslateTransform>(ink.RenderTransform);
        var presenter = GetPresenter(tabs2);
        Assert.Equal(presenter.Bounds.Height - ink.Height, tt.Y, 1);

        // 5. 指示条位移跟随选中项（回归 4：修复前 TranslatePoint 为 null 时回退 (0,0)
        //    导致指示条滞留在首项位置）
        tabs2.SelectedIndex = 2;
        Dispatcher.UIThread.RunJobs();
        var target = Assert.IsType<AvTabItem>(tabs2.ContainerFromIndex(2));
        var expectedX = target.TranslatePoint(new Avalonia.Point(0, 0), presenter) ?? default;
        Assert.Equal(expectedX.X, tt.X, 1);
    }

    private static ItemsPresenter GetPresenter(AvTabs tabs)
    {
        var field = typeof(AvTabs).GetField("_partItemsPresenter",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        return Assert.IsType<ItemsPresenter>(field!.GetValue(tabs));
    }
}
