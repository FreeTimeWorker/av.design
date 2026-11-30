using System.Collections;
using System.Linq;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.NavMenu.Models;
using Av.Theme.Runtime;
using Av.TopMenu.Controls;
using Av.TopMenu.Enums;
using Xunit;

namespace Av.TopMenu.Tests;

/// <summary>
/// AvTopMenu 悬停展开/关闭互锁回归测试（Trigger=Hover）。
///
/// 用户报告：带二级菜单的父项悬停展开时，二级菜单不显示、展开箭头来回切换。
/// 根因（悬停开关定时器互锁缺陷，2026-09-03 修复）：
/// 1. 指针从弹出面板/级联内容移回「已展开的锚点」时，SchedulePopupOpen 仅比对栈顶——
///    栈顶是级联项时误判"未打开"，安排 80ms 后重开 → CloseConflictingPopups 折叠整链再重建，
///    弹出闪关 + 箭头来回切换；
/// 2. 关闭定时器触发时不复查指针位置——Enter/Exit 事件错过配对时残留的关闭定时器
///    会在指针仍停留在锚点/面板上时把面板关掉（面板"不显示"）；
/// 3. 进入父项后未及 80ms 便离开：打开定时器未被取消 → 指针离开后面板"幽灵展开"。
///
/// headless 环境的 DispatcherTimer 无法真实推进（Dropdown 测试套件同款机制另论），
/// 故本组用例直接驱动调度决策（悬停事件 → 定时器 arming/cancelling → ExecuteHoverClose 决策），
/// 不依赖真实时间流逝。弹出面板内容经 _popupStack 反射获取（headless 下 Popup overlay 可能不挂载）。
/// </summary>
[Collection("Avalonia")]
public class AvTopMenuHoverRegressionTests
{
    private const string KeysTomlPath = @"D:\Avalonia_Project\Design\Design\Themes\keys.toml";
    private static ThemeDefinition? _themeDef;

    private static IPointer? _sharedPointer;
    private static IPointer SharedPointer =>
        _sharedPointer ??= new Avalonia.Input.Pointer(1, PointerType.Mouse, isPrimary: true);

    private static void EnsureThemeLoaded()
    {
        var styles = (Avalonia.Styling.Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.TopMenu/Themes/Generic.axaml"));
        Application.Current!.Styles.Add(styles);

        _themeDef ??= ThemeBuilder.Build(new ThemeBuilder.Options
        {
            Name = "topmenu-hover-regression",
            IsDark = false,
            KeysTomlPath = KeysTomlPath,
        }).Theme;
        ThemeManager.Instance.Apply(_themeDef);
    }

    /// <summary>挂载真实主题的 AvTopMenu（一级项横排在窗口左上）。</summary>
    private static (Window window, AvTopMenu menu) Mount(List<IHierarchicalMenuItem> items)
    {
        EnsureThemeLoaded();
        var menu = new AvTopMenu
        {
            ItemsSource = items,
            Trigger = TopMenuTrigger.Hover,
            Width = 300,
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

    // ============ 反射辅助（_popupStack / 定时器 / 内部方法） ============

    private static readonly FieldInfo StackField =
        typeof(AvTopMenu).GetField("_popupStack", BindingFlags.NonPublic | BindingFlags.Instance)!;

    private static readonly MethodInfo OpenPopupMethod = typeof(AvTopMenu).GetMethod(
        "OpenPopup",
        BindingFlags.NonPublic | BindingFlags.Instance,
        binder: null,
        types: new[] { typeof(AvTopMenuItem) },
        modifiers: null)!;

    private static readonly MethodInfo ExecuteHoverCloseMethod = typeof(AvTopMenu).GetMethod(
        "ExecuteHoverClose", BindingFlags.NonPublic | BindingFlags.Instance)!;

    private static readonly FieldInfo OpenTimerField =
        typeof(AvTopMenu).GetField("_openTimer", BindingFlags.NonPublic | BindingFlags.Instance)!;

    private static readonly FieldInfo CloseTimerField =
        typeof(AvTopMenu).GetField("_closeTimer", BindingFlags.NonPublic | BindingFlags.Instance)!;

    private static int PopupCount(AvTopMenu menu)
    {
        var stack = StackField.GetValue(menu)!;
        return (int)stack.GetType().GetProperty("Count")!.GetValue(stack)!;
    }

    private static object? PeekState(AvTopMenu menu)
    {
        var stack = StackField.GetValue(menu)!;
        return (int)stack.GetType().GetProperty("Count")!.GetValue(stack)! == 0
            ? null
            : stack.GetType().GetMethod("Peek")!.Invoke(stack, null);
    }

    private static AvTopMenuItem? PeekAnchor(AvTopMenu menu)
        => PeekState(menu)?.GetType().GetProperty("Anchor")?.GetValue(PeekState(menu)) as AvTopMenuItem;

    private static Border? PeekBorder(AvTopMenu menu)
        => PeekState(menu)?.GetType().GetProperty("Border")?.GetValue(PeekState(menu)) as Border;

    private static DispatcherTimer? OpenTimer(AvTopMenu menu) => OpenTimerField.GetValue(menu) as DispatcherTimer;

    private static DispatcherTimer? CloseTimer(AvTopMenu menu) => CloseTimerField.GetValue(menu) as DispatcherTimer;

    private static void InvokeOpenPopup(AvTopMenu menu, AvTopMenuItem anchor)
        => OpenPopupMethod.Invoke(menu, new object[] { anchor });

    private static void InvokeExecuteHoverClose(AvTopMenu menu)
        => ExecuteHoverCloseMethod.Invoke(menu, null);

    // ============ 事件辅助 ============

    private static AvTopMenuItem RootItem(AvTopMenu menu, string key) =>
        menu.GetVisualDescendants().OfType<AvTopMenuItem>().First(i => i.Item?.Key == key);

    private static void RaisePointer(Control target, Window window, RoutedEvent<PointerEventArgs> routedEvent)
    {
        target.RaiseEvent(new PointerEventArgs(
            routedEvent, target, SharedPointer, window,
            new Point(5, 5), 0,
            new PointerPointProperties(), KeyModifiers.None));
        Dispatcher.UIThread.RunJobs();
    }

    private static AvTopMenuItem? PopupItem(AvTopMenu menu, string key)
    {
        var stack = StackField.GetValue(menu)!;
        foreach (var state in (IEnumerable)stack)
        {
            var items = state.GetType().GetProperty("Items")!.GetValue(state) as IEnumerable;
            if (items == null) continue;
            foreach (var item in items)
            {
                var control = item as AvTopMenuItem;
                if (control?.Item?.Key == key) return control;
            }
        }
        return null;
    }

    private static void RaiseEnter(Control target, Window window)
        => RaisePointer(target, window, InputElement.PointerEnteredEvent);

    private static void RaiseExit(Control target, Window window)
        => RaisePointer(target, window, InputElement.PointerExitedEvent);

    // ============ 回归用例 ============

    /// <summary>
    /// 指针从面板移回「已展开锚点」→ 取消挂起关闭、保持链打开、不安排重建。
    /// （旧实现：进入已展开锚点时只比对栈顶，链开着却被判"未打开"→ 安排重开 → 整链闪关再重建）
    /// </summary>
    [AvaloniaFact]
    public void Reenter_Open_Anchor_Cancels_Pending_Close_And_Keeps_Chain()
    {
        var (window, menu) = Mount(TestTopMenuData.BuildThreeLevel());
        var products = RootItem(menu, "products");

        // 悬停打开（用内部 OpenPopup 等效 80ms 打开定时器触达后的结果）
        InvokeOpenPopup(menu, products);
        Assert.True(products.IsOpen);
        Assert.Equal(1, PopupCount(menu));

        // 指针悬停在锚点上（进入）→ 未安排任何定时器
        RaiseEnter(products, window);
        Assert.Null(OpenTimer(menu));
        Assert.Null(CloseTimer(menu));

        // 指针离开锚点（正向弹出面板移动）→ 安排关闭
        RaiseExit(products, window);
        Assert.NotNull(CloseTimer(menu));
        Assert.True(CloseTimer(menu)!.IsEnabled, "离开根锚点后应启动关闭定时器");

        // 尚未到关闭延迟，指针回到锚点 → 必须取消关闭定时器、且不安排重开
        RaiseEnter(products, window);
        Assert.Null(CloseTimer(menu));
        Assert.Null(OpenTimer(menu));
        Assert.True(products.IsOpen, "回到已展开锚点后弹出应保持打开（不闪关）");
        Assert.Equal(1, PopupCount(menu));

        // 即便残留的关闭定时器此刻触发，指针在锚点上也不应关闭
        InvokeExecuteHoverClose(menu);
        Assert.True(products.IsOpen);
        Assert.Equal(1, PopupCount(menu));
    }

    /// <summary>
    /// 关闭定时器触发前复查指针：指针仍在弹出面板内容上 → 保持打开；
    /// 完全离开链（锚点 + 面板）后 → 正常关闭。
    /// </summary>
    [AvaloniaFact]
    public void Close_Tick_Keeps_Open_While_Pointer_Over_Popup_Or_Leaves_When_Fully_Out()
    {
        var (window, menu) = Mount(TestTopMenuData.BuildThreeLevel());
        var products = RootItem(menu, "products");

        InvokeOpenPopup(menu, products);
        Assert.Equal(1, PopupCount(menu));
        var popupBorder = PeekBorder(menu);
        Assert.NotNull(popupBorder);

        // 指针离开锚点进入面板：退出锚点（关闭定时器启动）……
        RaiseExit(products, window);
        Assert.NotNull(CloseTimer(menu));
        // ……随后进入面板内容（真实命中链会把 Enter 送到面板 Border 链上）
        RaiseEnter(popupBorder!, window);
        Assert.True(popupBorder!.IsPointerOver, "面板内容应处于指针下（IsPointerOver）");

        // 关闭时刻复查：指针仍在面板上 → 保持打开
        InvokeExecuteHoverClose(menu);
        Assert.True(products.IsOpen, "指针位于弹出面板内容上时关闭 tick 不应关掉面板");
        Assert.Equal(1, PopupCount(menu));

        // 指针彻底离开链：退出面板 + 退出锚点，二者 IsPointerOver 均为 false
        RaiseExit(popupBorder!, window);
        Assert.False(popupBorder.IsPointerOver);
        Assert.False(products.IsPointerOver);

        InvokeExecuteHoverClose(menu);
        Assert.False(products.IsOpen, "指针完全离开（项 + 面板）后关闭 tick 应关闭面板");
        Assert.Equal(0, PopupCount(menu));
    }

    /// <summary>
    /// 级联场景：根锚点的弹出与级联面板都打开时，指针从级联内容回到根锚点，
    /// 不得折叠整链重建（旧实现会安排重开 → 整链闪关 + 根锚点箭头来回切换）。
    /// </summary>
    [AvaloniaFact]
    public void Reenter_Root_Anchor_With_Cascade_Open_Does_Not_Collapse_Chain()
    {
        var (window, menu) = Mount(TestTopMenuData.BuildThreeLevel());
        var products = RootItem(menu, "products");

        // 打开 products → item-b（级联）→ 链深 2
        InvokeOpenPopup(menu, products);
        var itemB = PopupItem(menu, "item-b");
        Assert.NotNull(itemB);
        InvokeOpenPopup(menu, itemB!);
        Assert.Equal(2, PopupCount(menu));
        Assert.Same(itemB, PeekAnchor(menu));
        Assert.True(itemB!.IsOpen);

        // 指针从级联内容（P2 面板内）离开（退出 item-b 或 P2 内容 → 非栈底，不安排关闭）
        RaiseExit(itemB!, window);
        Assert.Null(CloseTimer(menu));

        // 回到根锚点 products：链内已有 products 的弹出 → 保持链现状，不安排重开
        RaiseEnter(products, window);
        Assert.Null(OpenTimer(menu));
        Assert.Null(CloseTimer(menu));
        Assert.Equal(2, PopupCount(menu));
        Assert.True(products.IsOpen, "回到根锚点不应折叠自己的弹出链");
        Assert.True(itemB.IsOpen, "回到根锚点不应折叠级联");

        // 关闭复查同样不受影响（指针在锚点上 → 保持）
        InvokeExecuteHoverClose(menu);
        Assert.Equal(2, PopupCount(menu));
    }

    /// <summary>
    /// 进入父项后未及打开延迟便离开 → 取消打开定时器（防止指针离开后"幽灵展开"）。
    /// </summary>
    [AvaloniaFact]
    public void Early_Exit_Cancels_Pending_Open()
    {
        var (window, menu) = Mount(TestTopMenuData.BuildThreeLevel());
        var products = RootItem(menu, "products");

        // 指针快速滑过父项：进入（启动打开定时器）……
        RaiseEnter(products, window);
        Assert.NotNull(OpenTimer(menu));
        Assert.True(OpenTimer(menu)!.IsEnabled, "进入父项后应启动打开定时器");

        // ……未到延迟即离开 → 打开定时器必须被取消，不得随后展开
        RaiseExit(products, window);
        Assert.Null(OpenTimer(menu));
        Assert.Null(CloseTimer(menu));
        Assert.False(products.IsOpen);
        Assert.Equal(0, PopupCount(menu));

        // 即便残留关闭决策被执行也不产生任何状态变化
        InvokeExecuteHoverClose(menu);
        Assert.False(products.IsOpen);
        Assert.Equal(0, PopupCount(menu));
    }

    /// <summary>Click 模式不受悬停逻辑影响（回归护栏）。</summary>
    [AvaloniaFact]
    public void Click_Trigger_Hover_Does_Not_Schedule_Anything()
    {
        EnsureThemeLoaded();
        var menu = new AvTopMenu
        {
            ItemsSource = TestTopMenuData.BuildThreeLevel(),
            Trigger = TopMenuTrigger.Click,
        };
        var window = new Window { Width = 600, Height = 200 };
        window.Content = menu;
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var products = RootItem(menu, "products");
        RaiseEnter(products, window);
        RaiseExit(products, window);

        Assert.Null(OpenTimer(menu));
        Assert.Null(CloseTimer(menu));
        Assert.False(products.IsOpen);
        Assert.Equal(0, PopupCount(menu));
    }
}
