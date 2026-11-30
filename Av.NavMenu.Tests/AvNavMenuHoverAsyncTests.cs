using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.NavMenu.Controls;
using Av.NavMenu.Models;
using Av.Theme.Runtime;
using Xunit;

namespace Av.NavMenu.Tests;

/// <summary>
/// AvNavMenu 折叠态悬停飞出的端到端回归测试（异步：await 让步让 DispatcherTimer 真实触发，
/// 真实鼠标事件 + 真实 100ms 悬停延迟）。
///
/// 用户报告（2026-09-18）：NavMenu 折叠后悬停菜单项 → 看不到二级菜单、该项图标在"获得焦点"状态下
/// 一直闪动。根因与 Av.TopMenu 2026-09-03 修复的悬停振荡同族：飞出 Popup 启用 Light Dismiss 覆盖层
/// 抢走锚点指针 → 「打开 → 锚点失悬停 → 关闭 → 覆盖层消失 → 锚点重获悬停 → 重开」自持振荡；
/// 叠加悬停打开即抢焦点（图标/焦点环闪动）与 Popup 缺逻辑父级（面板画不出来）。
///
/// 注：headless 下 DispatcherTimer 仅在 UI 线程让步（await）时触发，故用例均为异步方法。
/// </summary>
[Collection("Avalonia")]
public class AvNavMenuHoverAsyncTests
{
    private const string KeysTomlPath = @"D:\Avalonia_Project\Design\Design\Themes\keys.toml";

    private static ThemeDefinition? _themeDef;

    private static void EnsureThemeLoaded()
    {
        Application.Current!.Styles.Add(
            (Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.NavMenu/Themes/Generic.axaml")));

        _themeDef ??= ThemeBuilder.Build(new ThemeBuilder.Options
        {
            Name = "navmenu-hover-async",
            IsDark = false,
            KeysTomlPath = KeysTomlPath,
        }).Theme;
        ThemeManager.Instance.Apply(_themeDef);
    }

    private static (Window window, AvNavMenu menu) Mount(List<IHierarchicalMenuItem> items)
    {
        EnsureThemeLoaded();
        var menu = new AvNavMenu
        {
            ItemsSource = items,
            IsCollapsed = true,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var window = new Window { Width = 420, Height = 400, Content = menu };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        return (window, menu);
    }

    private static AvNavMenuItem Item(AvNavMenu menu, string key) =>
        menu.GetVisualDescendants().OfType<AvNavMenuItem>().First(i => i.Item?.Key == key);

    private static Point CenterInWindow(Control c, Window window) =>
        c.TranslatePoint(new Point(c.Bounds.Width / 2, c.Bounds.Height / 2), window)!.Value;

    /// <summary>窗口内一个远离菜单的空点（用于"移出"）。</summary>
    private static Point Blank(Window window) => new(window.Width - 20, window.Height - 20);

    private static async Task WaitUntilAsync(Func<bool> cond, int attempts = 80)
    {
        for (int i = 0; i < attempts; i++)
        {
            if (cond()) return;
            await Task.Delay(20);
            Dispatcher.UIThread.RunJobs();
        }
    }

    /// <summary>
    /// 归位到干净基线：headless 的指针位置是会话级的（沿用上一用例），新建窗口时静止指针可能已落在
    /// 锚点坐标上而自动展开——故先把指针移到空白并等飞出面板收起，断言取增量而非绝对值。
    /// </summary>
    private static async Task ResetAsync(Window window, AvNavMenu menu, AvNavMenuItem settings)
    {
        window.MouseMove(Blank(window), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        await WaitUntilAsync(() => PopupCount(menu) == 0 && !settings.IsOpen);
        Assert.False(settings.IsOpen, "基线：指针移出后飞出面板应已收起");
    }

    private static readonly FieldInfo StackField =
        typeof(AvNavMenu).GetField("_popupStack", BindingFlags.NonPublic | BindingFlags.Instance)!;

    private static int PopupCount(AvNavMenu menu)
    {
        var stack = StackField.GetValue(menu)!;
        return (int)stack.GetType().GetProperty("Count")!.GetValue(stack)!;
    }

    private static Avalonia.Controls.Primitives.Popup? PeekPopup(AvNavMenu menu)
    {
        var stack = StackField.GetValue(menu)!;
        if ((int)stack.GetType().GetProperty("Count")!.GetValue(stack)! == 0) return null;
        var state = stack.GetType().GetMethod("Peek")!.Invoke(stack, null);
        return state?.GetType().GetProperty("Popup")?.GetValue(state) as Avalonia.Controls.Primitives.Popup;
    }

    /// <summary>
    /// 核心回归：折叠态悬停父项 → 飞出面板打开、面板内容真正挂载（可见），
    /// 且鼠标静止时展开状态不得反复开合（自持振荡），锚点不得被覆盖层抢走悬停。
    /// </summary>
    [AvaloniaFact]
    public async Task Collapsed_Hover_Parent_Opens_Visible_Flyout_Without_Oscillation()
    {
        var (window, menu) = Mount(TestMenuData.BuildThreeLevel());
        var settings = Item(menu, "settings");
        int opened = 0, closed = 0;
        menu.SubMenuExpanded += (_, _) => opened++;
        menu.SubMenuCollapsed += (_, _) => closed++;

        await ResetAsync(window, menu, settings);
        var openedBase = opened;
        var closedBase = closed;

        window.MouseMove(CenterInWindow(settings, window), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        await WaitUntilAsync(() => settings.IsOpen);
        Assert.True(settings.IsOpen, "折叠态悬停父项后应打开飞出面板");

        // 面板可见的必要条件：弹层内容挂载到可视树
        await WaitUntilAsync(() => PeekPopup(menu)?.Child is { } c && c.IsAttachedToVisualTree());
        var popup = PeekPopup(menu);
        Assert.NotNull(popup);
        Assert.True(popup!.Child!.IsAttachedToVisualTree(),
            "飞出面板内容必须挂载到可视树（否则 IsOpen 已置位但面板画不出来）");
        Assert.True(settings.IsPointerOver,
            "面板打开后锚点应保持悬停（Light Dismiss 覆盖层不得抢走锚点指针）");

        // 静止观察 1s：不得出现任何开/合翻转
        int flips = 0;
        bool prev = settings.IsOpen;
        for (int i = 0; i < 40; i++)
        {
            await Task.Delay(25);
            Dispatcher.UIThread.RunJobs();
            bool now = settings.IsOpen;
            if (prev != now) flips++;
            prev = now;
        }

        Assert.True(flips == 0,
            $"鼠标静止悬停时飞出状态不应切换：flips={flips} opened={opened} closed={closed}");
        Assert.Equal(openedBase + 1, opened);
        Assert.Equal(closedBase, closed);
    }

    /// <summary>悬停打开不抢占焦点（否则面板首项/锚点焦点环随开合闪动）。</summary>
    [AvaloniaFact]
    public async Task Collapsed_Hover_Open_Does_Not_Steal_Focus()
    {
        var (window, menu) = Mount(TestMenuData.BuildThreeLevel());
        var settings = Item(menu, "settings");

        await ResetAsync(window, menu, settings);
        window.MouseMove(CenterInWindow(settings, window), RawInputModifiers.None);

        await WaitUntilAsync(() => settings.IsOpen);
        await Task.Delay(200);
        Dispatcher.UIThread.RunJobs();

        var focused = window.FocusManager?.GetFocusedElement();
        Assert.False(focused is Control fc && !menu.IsVisualAncestorOf(fc),
            $"悬停打开后焦点不得进入飞出面板（focused={focused?.GetType().Name}）");
        Assert.DoesNotContain(":focus", settings.Classes);
    }

    /// <summary>移出（项 + 面板）区域 → 延迟关闭；移回锚点 → 再次展开且稳定。</summary>
    [AvaloniaFact]
    public async Task Collapsed_Hover_Leave_Closes_And_Reenter_Reopens()
    {
        var (window, menu) = Mount(TestMenuData.BuildThreeLevel());
        var settings = Item(menu, "settings");
        int opened = 0, closed = 0;
        menu.SubMenuExpanded += (_, _) => opened++;
        menu.SubMenuCollapsed += (_, _) => closed++;

        var p = CenterInWindow(settings, window);
        await ResetAsync(window, menu, settings);
        var openedBase = opened;
        var closedBase = closed;

        window.MouseMove(p, RawInputModifiers.None);
        await WaitUntilAsync(() => settings.IsOpen);
        Assert.Equal(openedBase + 1, opened); // 首次悬停只展开一次

        // 移出到空白 → 延迟关闭
        window.MouseMove(Blank(window), RawInputModifiers.None);
        await WaitUntilAsync(() => !settings.IsOpen);
        Assert.False(settings.IsOpen, "移出后应延迟关闭");
        Assert.Equal(closedBase + 1, closed);

        // 移回 → 再次打开且稳定
        window.MouseMove(p, RawInputModifiers.None);
        await WaitUntilAsync(() => settings.IsOpen);
        Assert.True(settings.IsOpen, "移回锚点后应再次展开");
        await Task.Delay(300);
        Dispatcher.UIThread.RunJobs();
        Assert.True(settings.IsOpen, "再次展开后静止应保持");
        Assert.Equal(openedBase + 2, opened);
        Assert.Equal(closedBase + 1, closed);
    }

    /// <summary>快速滑过父项（停留 &lt; 打开延迟即离开）不得在指针离开后"幽灵展开"。</summary>
    [AvaloniaFact]
    public async Task Collapsed_Hover_Quick_Scan_Does_Not_Ghost_Open()
    {
        var (window, menu) = Mount(TestMenuData.BuildThreeLevel());
        var settings = Item(menu, "settings");
        var p = CenterInWindow(settings, window);
        await ResetAsync(window, menu, settings);

        // 快速进入再离开（两动作间隔远小于 100ms 打开延迟）
        window.MouseMove(p, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        window.MouseMove(Blank(window), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        await Task.Delay(400); // 越过打开延迟 + 余量
        Dispatcher.UIThread.RunJobs();

        Assert.False(settings.IsOpen, "快速滑过父项不应幽灵展开");
        Assert.Equal(0, PopupCount(menu));
    }
}
