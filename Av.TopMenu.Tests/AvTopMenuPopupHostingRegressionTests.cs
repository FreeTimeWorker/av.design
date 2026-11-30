using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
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
/// AvTopMenu 弹出面板「挂载/显示」回归测试。
///
/// 用户报告（2026-09-03 实机，修复振荡后复查）：悬停/点击父项后箭头保持展开态，但子菜单面板
/// 始终不显示——Click/Hover 同样，即与触发方式无关的显示层问题。
/// 根因：代码创建的 Popup 未设置逻辑父级 → 弹层内容不会挂入窗口 overlay 宿主
/// （headless 对照实验实证：无 SetParent 时 Popup.Child 不挂载，SetParent 后挂载），
/// 表现为 IsOpen 已置位但面板画不出来。修复：打开时 ((ISetLogicalParent)popup).SetParent(this)，
/// 关闭（CleanupPopupState）时解除；与 Dropdown/Tooltip 同款做法（Avalonia 内置 ToolTip.Open 一致）。
///
/// 本组用例把「面板可见」的最小必要条件固化为 headless 可断言指标：
/// 弹层内容 Border 挂载到可视树 + 逻辑父级为菜单；关闭后解除挂载与逻辑父子关系。
/// </summary>
[Collection("Avalonia")]
public class AvTopMenuPopupHostingRegressionTests
{
    private const string KeysTomlPath = @"D:\Avalonia_Project\Design\Design\Themes\keys.toml";
    private static ThemeDefinition? _themeDef;

    private static void EnsureThemeLoaded()
    {
        var styles = (Avalonia.Styling.Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.TopMenu/Themes/Generic.axaml"));
        Application.Current!.Styles.Add(styles);

        _themeDef ??= ThemeBuilder.Build(new ThemeBuilder.Options
        {
            Name = "topmenu-popup-hosting-regression",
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

    private static async System.Threading.Tasks.Task WaitUntilAsync(Func<bool> cond, int attempts = 100)
    {
        for (int i = 0; i < attempts; i++)
        {
            if (cond()) return;
            await System.Threading.Tasks.Task.Delay(20);
            Dispatcher.UIThread.RunJobs();
        }
    }

    private static readonly FieldInfo StackField =
        typeof(AvTopMenu).GetField("_popupStack", BindingFlags.NonPublic | BindingFlags.Instance)!;

    private static object? PeekState(AvTopMenu menu)
    {
        var stack = StackField.GetValue(menu)!;
        return (int)stack.GetType().GetProperty("Count")!.GetValue(stack)! == 0
            ? null
            : stack.GetType().GetMethod("Peek")!.Invoke(stack, null);
    }

    private static Popup? PeekPopup(AvTopMenu menu)
        => PeekState(menu)?.GetType().GetProperty("Popup")?.GetValue(PeekState(menu)) as Popup;

    private static AvTopMenuItem? FirstPopupItem(AvTopMenu menu)
    {
        var state = PeekState(menu);
        if (state == null) return null;
        var items = (System.Collections.IEnumerable)state.GetType().GetProperty("Items")!.GetValue(state)!;
        return items.Cast<AvTopMenuItem>().FirstOrDefault();
    }

    private static IInputElement? Focused(Window window)
        => window.FocusManager?.GetFocusedElement();

    /// <summary>
    /// 核心回归：悬停父项展开后，面板内容必须真正挂载到可视树（显示的必要条件），
    /// 且弹层逻辑父级 = 菜单（挂载前提），淡入结束后 Opacity=1。
    /// </summary>
    [AvaloniaFact]
    public async System.Threading.Tasks.Task Hover_Open_Panel_Content_Attaches_And_Parented()
    {
        var (window, menu) = Mount(TestTopMenuData.BuildThreeLevel());
        var products = RootItem(menu, "products");

        window.MouseMove(new Point(550, 350), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        window.MouseMove(CenterInWindow(products, window), RawInputModifiers.None);

        await WaitUntilAsync(() => PeekPopup(menu) is { IsOpen: true });
        var popup = PeekPopup(menu);
        Assert.True(products.IsOpen, "悬停父项后应展开");

        // 挂载需要 overlay 宿主创建 + 布局帧
        await WaitUntilAsync(() => popup!.Child is { } child && child.IsAttachedToVisualTree());
        var border = (Border)popup!.Child!;

        Assert.True(border.IsAttachedToVisualTree(),
            "弹层内容必须挂载到可视树（无逻辑父级时永远不挂载 → 面板不可见）");
        Assert.True(ReferenceEquals(popup.GetLogicalParent(), menu),
            "弹层逻辑父级应为菜单（挂载/主题继承的前提）");

        // 淡入动画完成后 Opacity 应为 1（内容已挂载，动画有时钟驱动）
        await WaitUntilAsync(() => border.Opacity == 1);
        Assert.True(border.Opacity == 1, "面板淡入完成后 Opacity 应为 1");
    }

    /// <summary>
    /// 关闭（移出 → 延迟收起）后：弹层内容解除挂载、逻辑父子关系解除——下次打开重建不悬空。
    /// </summary>
    [AvaloniaFact]
    public async System.Threading.Tasks.Task Close_Detaches_Panel_Content_And_Logical_Parent()
    {
        var (window, menu) = Mount(TestTopMenuData.BuildThreeLevel());
        var products = RootItem(menu, "products");
        var p = CenterInWindow(products, window);

        window.MouseMove(new Point(550, 350), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        window.MouseMove(p, RawInputModifiers.None);
        await WaitUntilAsync(() => PeekPopup(menu) is { IsOpen: true });
        var popup = PeekPopup(menu)!;
        await WaitUntilAsync(() => popup.Child!.IsAttachedToVisualTree());

        // 移出到空白 → 延迟关闭
        window.MouseMove(new Point(550, 350), RawInputModifiers.None);
        await WaitUntilAsync(() => !products.IsOpen);

        Assert.False(popup.Child!.IsAttachedToVisualTree(),
            "关闭后弹层内容应解除挂载");
        Assert.Null(popup.GetLogicalParent());
    }

    /// <summary>
    /// 二次展开复用同一路径：关闭后再悬停，新弹层同样挂载（每次打开重建不泄漏/不悬空）。
    /// </summary>
    [AvaloniaFact]
    public async System.Threading.Tasks.Task Reopen_After_Close_Attaches_Again()
    {
        var (window, menu) = Mount(TestTopMenuData.BuildThreeLevel());
        var products = RootItem(menu, "products");
        var p = CenterInWindow(products, window);

        window.MouseMove(new Point(550, 350), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        window.MouseMove(p, RawInputModifiers.None);
        await WaitUntilAsync(() => PeekPopup(menu) is { IsOpen: true });
        var first = PeekPopup(menu)!;
        await WaitUntilAsync(() => first.Child!.IsAttachedToVisualTree());

        window.MouseMove(new Point(550, 350), RawInputModifiers.None);
        await WaitUntilAsync(() => !products.IsOpen);

        // 重新悬停 → 新弹层实例打开并挂载
        window.MouseMove(p, RawInputModifiers.None);
        await WaitUntilAsync(() => PeekPopup(menu) is { IsOpen: true });
        var second = PeekPopup(menu)!;
        await WaitUntilAsync(() => second.Child!.IsAttachedToVisualTree());

        Assert.False(ReferenceEquals(first, second), "重开应重建弹层实例");
        Assert.True(second.Child!.IsAttachedToVisualTree(), "重开的新弹层应挂载");
        Assert.True(ReferenceEquals(second.GetLogicalParent(), menu));
    }

    /// <summary>
    /// 焦点环回归：悬停（指针）打开后，焦点不得被抢占进面板——否则首项一打开就带 :focus
    /// 描边框（用户 2026-09-03 反馈"首项黑色边框多余"，悬停本身已有背景色）。
    /// </summary>
    [AvaloniaFact]
    public async System.Threading.Tasks.Task Hover_Open_Does_Not_Focus_First_Popup_Item()
    {
        var (window, menu) = Mount(TestTopMenuData.BuildThreeLevel());
        var products = RootItem(menu, "products");

        window.MouseMove(new Point(550, 350), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        window.MouseMove(CenterInWindow(products, window), RawInputModifiers.None);

        await WaitUntilAsync(() => PeekPopup(menu) is { IsOpen: true });
        var first = FirstPopupItem(menu);
        Assert.NotNull(first);
        await WaitUntilAsync(() => ((Control)first!).IsAttachedToVisualTree());

        var focused = Focused(window);
        bool focusInPanel = focused is Control fc && !menu.IsVisualAncestorOf(fc);
        Assert.False(focusInPanel,
            $"悬停打开后焦点不得抢占进面板（focused={focused?.GetType().Name}）");
        Assert.False(first!.Classes.Contains(":focus"),
            "悬停打开后面板首项不得带 :focus 焦点环描边");
    }

    /// <summary>
    /// 键盘协议保持：悬停/点击打开不抢占焦点后，焦点在链外时按 ↓ 应进入面板首项
    /// （与历史"打开即聚焦首项"的键盘行为对齐，§9.3）。
    /// </summary>
    [AvaloniaFact]
    public async System.Threading.Tasks.Task Arrow_Down_After_Hover_Open_Enters_First_Popup_Item()
    {
        var (window, menu) = Mount(TestTopMenuData.BuildThreeLevel());
        var products = RootItem(menu, "products");

        window.MouseMove(new Point(550, 350), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        window.MouseMove(CenterInWindow(products, window), RawInputModifiers.None);

        await WaitUntilAsync(() => PeekPopup(menu) is { IsOpen: true });
        var first = FirstPopupItem(menu);
        Assert.NotNull(first);
        await WaitUntilAsync(() => ((Control)first!).IsAttachedToVisualTree());

        // 焦点落在根级锚点（模拟真实键盘起点），再按 ↓ → 焦点应进入面板首项
        window.FocusManager?.Focus(products, NavigationMethod.Directional, KeyModifiers.None);
        Dispatcher.UIThread.RunJobs();
        window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        Assert.True(ReferenceEquals(Focused(window), first),
            "弹出链开着且焦点在链外时按 ↓ 应进入面板首项");
    }
}
