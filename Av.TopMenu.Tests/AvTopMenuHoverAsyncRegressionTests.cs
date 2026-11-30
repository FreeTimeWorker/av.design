using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.NavMenu.Models;
using Av.Theme.Runtime;
using Av.TopMenu.Controls;
using Av.TopMenu.Enums;
using Xunit;

namespace Av.TopMenu.Tests;

/// <summary>
/// AvTopMenu 悬停展开/关闭端到端回归测试（异步：await 让步让 DispatcherTimer 真实触发，
/// 真实鼠标事件 + 真实 80ms 悬停延迟）。
///
/// 用户报告（2026-09-03）：demo 页悬停带二级菜单的父项 → 二级菜单不显示、展开箭头一直切换。
/// 自持振荡根因：Popup 启用 IsLightDismissEnabled 时，Light Dismiss 覆盖层铺满整个窗口并拦截命中——
/// 弹出打开的瞬间锚点/菜单栏区域被覆盖层抢走指针（锚点 PointerExited）→ 关闭 → 覆盖层消失 →
/// 锚点重获悬停 → 重开，形成与鼠标无关的「开→关→开」死循环（实测静止悬停 1.2s 翻转 15 次）。
/// 修复：悬停模式（Trigger=Hover）不启用 Light Dismiss（开合由锚点+面板连续悬停驱动，§12.2），
/// Click 模式保留（点击外部关闭，§12.3）。
///
/// 本组用例用真实定时器验证：静止悬停不振荡、移出延迟关闭、移回重开、快速滑过不幽灵展开。
/// headless 下 DispatcherTimer 仅在 UI 线程让步（await）时触发，故用例均为异步方法。
/// </summary>
[Collection("Avalonia")]
public class AvTopMenuHoverAsyncRegressionTests
{
    private const string KeysTomlPath = @"D:\Avalonia_Project\Design\Design\Themes\keys.toml";
    private static ThemeDefinition? _themeDef;

    private static void EnsureThemeLoaded()
    {
        var styles = (Avalonia.Styling.Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.TopMenu/Themes/Generic.axaml"));
        Application.Current!.Styles.Add(styles);

        _themeDef ??= ThemeBuilder.Build(new ThemeBuilder.Options
        {
            Name = "topmenu-hover-async-regression",
            IsDark = false,
            KeysTomlPath = KeysTomlPath,
        }).Theme;
        ThemeManager.Instance.Apply(_themeDef);
    }

    private static (Window window, AvTopMenu menu) Mount(List<IHierarchicalMenuItem> items)
    {
        EnsureThemeLoaded();
        var menu = new AvTopMenu
        {
            ItemsSource = items,
            Trigger = TopMenuTrigger.Hover,
            Width = 320,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var window = new Window { Width = 600, Height = 400 };
        window.Content = menu;
        window.Show();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        return (window, menu);
    }

    private static AvTopMenuItem RootItem(AvTopMenu menu, string key) =>
        menu.GetVisualDescendants().OfType<AvTopMenuItem>().First(i => i.Item?.Key == key);

    private static Point CenterInWindow(Control c, Window window) =>
        c.TranslatePoint(new Point(c.Bounds.Width / 2, c.Bounds.Height / 2), window)!.Value;

    /// <summary>等待条件成立（每轮 await 20ms 让步，让悬停 80ms 定时器有机会触发）。</summary>
    private static async System.Threading.Tasks.Task WaitUntilAsync(Func<bool> cond, int attempts = 80)
    {
        for (int i = 0; i < attempts; i++)
        {
            if (cond()) return;
            await System.Threading.Tasks.Task.Delay(20);
            Dispatcher.UIThread.RunJobs();
        }
    }

    private static int PopupCount(AvTopMenu menu)
    {
        var field = typeof(AvTopMenu).GetField("_popupStack",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        return (int)field.GetValue(menu)!.GetType().GetProperty("Count")!.GetValue(field.GetValue(menu))!;
    }

    /// <summary>
    /// 核心回归：悬停父项展开后鼠标静止，展开状态不得反复开合（自持振荡），
    /// 且面板打开不抢走锚点的悬停。
    /// </summary>
    [AvaloniaFact]
    public async System.Threading.Tasks.Task Hover_Open_Stays_Stable_No_Oscillation()
    {
        var (window, menu) = Mount(TestTopMenuData.BuildThreeLevel());
        var products = RootItem(menu, "products");
        int opened = 0, closed = 0;
        menu.SubMenuOpened += (_, _) => opened++;
        menu.SubMenuClosed += (_, _) => closed++;

        // 悬停父项中心（真实鼠标移动）
        window.MouseMove(new Point(550, 350), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        window.MouseMove(CenterInWindow(products, window), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        await WaitUntilAsync(() => products.IsOpen);

        Assert.True(products.IsOpen, "悬停父项后应展开");
        Assert.True(products.IsPointerOver,
            "弹出面板打开后锚点应保持悬停（Light Dismiss 覆盖层不得抢走锚点指针）");

        // 静止观察 1s：不得出现任何开/合翻转
        int flips = 0;
        bool prev = products.IsOpen;
        for (int i = 0; i < 40; i++)
        {
            await System.Threading.Tasks.Task.Delay(25);
            Dispatcher.UIThread.RunJobs();
            bool now = products.IsOpen;
            if (prev != now) flips++;
            prev = now;
        }

        Assert.True(flips == 0,
            $"鼠标静止悬停时展开状态不应切换：flips={flips} opened={opened} closed={closed}");
        Assert.Equal(1, opened);
        Assert.Equal(0, closed);
    }

    /// <summary>移出（项 + 面板）区域 → 延迟关闭；移回锚点 → 再次展开且稳定。</summary>
    [AvaloniaFact]
    public async System.Threading.Tasks.Task Hover_Leave_Closes_And_Reenter_Reopens()
    {
        var (window, menu) = Mount(TestTopMenuData.BuildThreeLevel());
        var products = RootItem(menu, "products");
        int opened = 0, closed = 0;
        menu.SubMenuOpened += (_, _) => opened++;
        menu.SubMenuClosed += (_, _) => closed++;

        var p = CenterInWindow(products, window);
        window.MouseMove(new Point(550, 350), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        window.MouseMove(p, RawInputModifiers.None);
        await WaitUntilAsync(() => products.IsOpen);
        Assert.Equal(1, opened);

        // 移出到空白 → 延迟关闭
        window.MouseMove(new Point(550, 350), RawInputModifiers.None);
        await WaitUntilAsync(() => !products.IsOpen);
        Assert.False(products.IsOpen, "移出后应延迟关闭");
        Assert.Equal(1, closed);

        // 移回 → 再次打开且稳定
        window.MouseMove(p, RawInputModifiers.None);
        await WaitUntilAsync(() => products.IsOpen);
        Assert.True(products.IsOpen, "移回锚点后应再次展开");
        await System.Threading.Tasks.Task.Delay(300);
        Dispatcher.UIThread.RunJobs();
        Assert.True(products.IsOpen, "再次展开后静止应保持");
        Assert.Equal(2, opened);
        Assert.Equal(1, closed);
    }

    /// <summary>快速滑过父项（停留 &lt; 打开延迟即离开）不得在指针离开后"幽灵展开"。</summary>
    [AvaloniaFact]
    public async System.Threading.Tasks.Task Hover_Quick_Scan_Does_Not_Ghost_Open()
    {
        var (window, menu) = Mount(TestTopMenuData.BuildThreeLevel());
        var products = RootItem(menu, "products");
        var p = CenterInWindow(products, window);

        window.MouseMove(new Point(550, 350), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        // 快速进入再离开（两动作间隔远小于 80ms 打开延迟）
        window.MouseMove(p, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        window.MouseMove(new Point(550, 350), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        await System.Threading.Tasks.Task.Delay(400); // 越过打开延迟 + 余量
        Dispatcher.UIThread.RunJobs();

        Assert.False(products.IsOpen, "快速滑过父项不应幽灵展开");
        Assert.Equal(0, PopupCount(menu));
    }
}
