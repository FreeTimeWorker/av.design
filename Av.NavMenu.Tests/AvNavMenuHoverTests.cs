using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.NavMenu.Controls;
using Av.NavMenu.Enums;
using Av.NavMenu.Models;
using Av.Theme.Runtime;
using Xunit;

namespace Av.NavMenu.Tests;

/// <summary>
/// AvNavMenu 折叠态/垂直态悬停飞出：调度决策回归测试（同步驱动，不依赖真实定时器）。
///
/// 用户报告（2026-09-18）：NavMenu 折叠后悬停菜单项 → 看不到二级菜单，该项图标在"获得焦点"的
/// 状态下一直闪动。根因与 Av.TopMenu 2026-09-03 的悬停振荡同一族（NavMenu 是那份修复之前的形态）：
/// 1. 飞出 Popup 启用 <c>IsLightDismissEnabled</c> → 覆盖层铺满窗口抢走锚点指针 → 「开→关→开」自持振荡；
/// 2. 悬停打开即 <c>FocusPopupFirst</c> 抢焦点 → 焦点在锚点/面板首项间反复进出（图标/焦点环闪动）；
/// 3. 代码创建的 Popup 未设逻辑父级 → 内容不挂入 overlay 宿主，面板始终不可见（"看不到二级菜单"）；
/// 4. 悬停开关定时器互锁缺陷：进入已展开锚点不取消挂起关闭（闪关）、面板内子父项被判成"另一个根项"
///    （整链折叠重建）、快速滑过仍"幽灵展开"。
///
/// 本组用例直接驱动调度决策（悬停事件 → 定时器 arming/cancelling → ExecuteHoverClose 决策），
/// headless 下 DispatcherTimer 只在 UI 线程让步时触发，故不依赖真实时间。
/// </summary>
[Collection("Avalonia")]
public class AvNavMenuHoverRegressionTests
{
    private const string KeysTomlPath = @"D:\Avalonia_Project\Design\Design\Themes\keys.toml";

    private static ThemeDefinition? _themeDef;

    private static void EnsureThemeLoaded()
    {
        // Avalonia.Headless.XUnit 每个测试方法重建 Application：样式每次注入（Styles 不能复用实例）
        Application.Current!.Styles.Add(
            (Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.NavMenu/Themes/Generic.axaml")));

        _themeDef ??= ThemeBuilder.Build(new ThemeBuilder.Options
        {
            Name = "navmenu-hover-regression",
            IsDark = false,
            KeysTomlPath = KeysTomlPath,
        }).Theme;
        ThemeManager.Instance.Apply(_themeDef);
    }

    private static readonly IPointer SharedPointer = new Avalonia.Input.Pointer(1, PointerType.Mouse, isPrimary: true);

    private static (Window window, AvNavMenu menu) Mount(List<IHierarchicalMenuItem> items, NavMenuMode mode = NavMenuMode.Inline)
    {
        EnsureThemeLoaded();
        var menu = new AvNavMenu
        {
            ItemsSource = items,
            Mode = mode,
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

    private static void RaisePointer(Control target, Window window, Avalonia.Interactivity.RoutedEvent routedEvent)
    {
        target.RaiseEvent(new PointerEventArgs(
            routedEvent, target, SharedPointer, window,
            new Point(5, 5), 0,
            new PointerPointProperties(), KeyModifiers.None));
        Dispatcher.UIThread.RunJobs();
    }

    private static void RaiseEnter(Control target, Window window)
        => RaisePointer(target, window, InputElement.PointerEnteredEvent);

    private static void RaiseExit(Control target, Window window)
        => RaisePointer(target, window, InputElement.PointerExitedEvent);

    private static readonly FieldInfo StackField =
        typeof(AvNavMenu).GetField("_popupStack", BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly FieldInfo OpenTimerField =
        typeof(AvNavMenu).GetField("_openTimer", BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly FieldInfo CloseTimerField =
        typeof(AvNavMenu).GetField("_closeTimer", BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly MethodInfo ExecuteHoverCloseMethod =
        typeof(AvNavMenu).GetMethod("ExecuteHoverClose", BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly MethodInfo OpenPopupMethod =
        typeof(AvNavMenu).GetMethod("OpenPopupCore", BindingFlags.NonPublic | BindingFlags.Instance, null,
            new[] { typeof(AvNavMenuItem), typeof(bool) }, null)!;

    private static int PopupCount(AvNavMenu menu)
    {
        var stack = StackField.GetValue(menu)!;
        return (int)stack.GetType().GetProperty("Count")!.GetValue(stack)!;
    }

    private static DispatcherTimer? OpenTimer(AvNavMenu menu) => (DispatcherTimer?)OpenTimerField.GetValue(menu);
    private static DispatcherTimer? CloseTimer(AvNavMenu menu) => (DispatcherTimer?)CloseTimerField.GetValue(menu);

    /// <summary>直接打开飞出（等效"打开延迟已到"），focusFirst=false 与悬停打开一致。</summary>
    private static void InvokeOpenPopup(AvNavMenu menu, AvNavMenuItem anchor)
    {
        OpenPopupMethod.Invoke(menu, new object[] { anchor, false });
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>合成左侧按下（真实点击入口，不走命中测试）。</summary>
    private static void Click(AvNavMenuItem item)
    {
        item.RaiseEvent(new PointerPressedEventArgs(
            source: item,
            pointer: SharedPointer,
            rootVisual: item,
            rootVisualPosition: new Point(5, 5),
            timestamp: 0,
            properties: new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed),
            modifiers: KeyModifiers.None,
            clickCount: 1));
        Dispatcher.UIThread.RunJobs();
    }

    private static void InvokeExecuteHoverClose(AvNavMenu menu)
    {
        ExecuteHoverCloseMethod.Invoke(menu, null);
        Dispatcher.UIThread.RunJobs();
    }

    private static AvNavMenuItem? PopupItem(AvNavMenu menu, string key)
    {
        var stack = StackField.GetValue(menu)!;
        foreach (var state in (IEnumerable)stack)
        {
            var items = state.GetType().GetProperty("Items")!.GetValue(state) as IEnumerable;
            if (items == null) continue;
            foreach (var item in items)
            {
                if (item is AvNavMenuItem control && control.Item?.Key == key) return control;
            }
        }
        return null;
    }

    private static Border? PeekBorder(AvNavMenu menu)
    {
        var stack = StackField.GetValue(menu)!;
        if ((int)stack.GetType().GetProperty("Count")!.GetValue(stack)! == 0) return null;
        var state = stack.GetType().GetMethod("Peek")!.Invoke(stack, null);
        return state?.GetType().GetProperty("Border")?.GetValue(state) as Border;
    }

    private static Avalonia.Controls.Primitives.Popup? PeekPopup(AvNavMenu menu)
    {
        var stack = StackField.GetValue(menu)!;
        if ((int)stack.GetType().GetProperty("Count")!.GetValue(stack)! == 0) return null;
        var state = stack.GetType().GetMethod("Peek")!.Invoke(stack, null);
        return state?.GetType().GetProperty("Popup")?.GetValue(state) as Avalonia.Controls.Primitives.Popup;
    }

    private static AvNavMenuItem? PeekAnchor(AvNavMenu menu)
    {
        var stack = StackField.GetValue(menu)!;
        if ((int)stack.GetType().GetProperty("Count")!.GetValue(stack)! == 0) return null;
        var state = stack.GetType().GetMethod("Peek")!.Invoke(stack, null);
        return state?.GetType().GetProperty("Anchor")?.GetValue(state) as AvNavMenuItem;
    }

    // ============ 回归用例 ============

    /// <summary>
    /// 悬停打开不得抢占焦点（否则面板首项/锚点一打开就带 :focus 描边框，随开合闪动）。
    /// 键盘/点击入口仍移入焦点（见 <see cref="Click_Open_Focuses_First_Popup_Item"/>）。
    /// <para>口径说明：headless 下面板内容难以真正承接焦点（弹层宿主不在常规焦点链上），故本用例只能
    /// 断言"焦点未被移出菜单/锚点无 :focus"，重点护栏是 <see cref="Click_Open_Focuses_First_Popup_Item"/>
    /// 与"悬停入口 focusFirst=false"的实现约定（TopMenu 同款，实机由用户复核）。</para>
    /// </summary>
    [AvaloniaFact]
    public void Hover_Open_Does_Not_Focus_First_Popup_Item()
    {
        var (window, menu) = Mount(TestMenuData.BuildThreeLevel());
        var settings = Item(menu, "settings");

        InvokeOpenPopup(menu, settings);
        Assert.True(settings.IsOpen);

        var first = PopupItem(menu, "profile");
        Assert.NotNull(first);
        var focused = window.FocusManager?.GetFocusedElement();
        Assert.False(focused is Control fc && !menu.IsVisualAncestorOf(fc),
            $"悬停打开后焦点不得被抢占进面板（focused={focused?.GetType().Name}）");
        Assert.False(first!.Classes.Contains(":focus"), "悬停打开后面板首项不得带 :focus 焦点环描边");
    }

    /// <summary>点击/键盘入口保持原有焦点协议：打开即焦点移入面板首项（§9.4）。</summary>
    [AvaloniaFact]
    public void Click_Open_Focuses_First_Popup_Item()
    {
        var (window, menu) = Mount(TestMenuData.BuildThreeLevel());
        var settings = Item(menu, "settings");

        Click(settings); // 真实点击入口 → HandleItemPressed → OpenPopup(focusFirst: true)

        var first = PopupItem(menu, "profile");
        Assert.NotNull(first);
        Assert.True(ReferenceEquals(window.FocusManager?.GetFocusedElement(), first),
            "点击/键盘打开应把焦点移入面板首项");
    }

    /// <summary>
    /// 悬停飞出不得启用 Light Dismiss：其覆盖层会抢走锚点指针 → 「开→关→开」自持振荡
    /// （面板闪开闪合、锚点图标/高亮不停切换）。开合由「锚点 + 面板」连续悬停驱动。
    /// </summary>
    [AvaloniaFact]
    public void Hover_Popup_Does_Not_Enable_Light_Dismiss()
    {
        var (window, menu) = Mount(TestMenuData.BuildThreeLevel());
        var settings = Item(menu, "settings");

        InvokeOpenPopup(menu, settings);

        var popup = PeekPopup(menu);
        Assert.NotNull(popup);
        Assert.False(popup!.IsLightDismissEnabled,
            "悬停飞出面板不得启用 Light Dismiss（覆盖层抢指针会造成自持振荡）");
    }

    /// <summary>
    /// 面板可见的必要条件：弹层内容真正挂载到可视树 + 逻辑父级为菜单。
    /// （无逻辑父级时 Popup.Child 不挂入 overlay 宿主 → IsOpen 已置位但面板画不出来。）
    /// </summary>
    [AvaloniaFact]
    public void Popup_Content_Is_Attached_And_Logically_Parented()
    {
        var (window, menu) = Mount(TestMenuData.BuildThreeLevel());
        var settings = Item(menu, "settings");

        InvokeOpenPopup(menu, settings);

        var popup = PeekPopup(menu);
        Assert.NotNull(popup);
        Assert.True(ReferenceEquals(popup!.GetLogicalParent(), menu),
            "弹层逻辑父级应为菜单（挂载/主题继承的前提）");

        var border = PeekBorder(menu);
        Assert.NotNull(border);
        Assert.True(border!.IsAttachedToVisualTree(),
            "弹层内容必须挂载到可视树（无逻辑父级时永远不挂载 → 面板不可见）");
    }

    /// <summary>关闭后解除挂载与逻辑父子关系，下次打开重建不悬空。</summary>
    [AvaloniaFact]
    public void Close_Detaches_Panel_Content_And_Logical_Parent()
    {
        var (window, menu) = Mount(TestMenuData.BuildThreeLevel());
        var settings = Item(menu, "settings");

        InvokeOpenPopup(menu, settings);
        var popup = PeekPopup(menu)!;
        var border = PeekBorder(menu)!;
        Assert.True(border.IsAttachedToVisualTree());

        InvokeExecuteHoverClose(menu);

        Assert.Equal(0, PopupCount(menu));
        Assert.False(border.IsAttachedToVisualTree(), "关闭后弹层内容应解除挂载");
        Assert.Null(popup.GetLogicalParent());
        Assert.False(settings.IsOpen);
    }

    /// <summary>
    /// 指针从面板移回「已展开锚点」→ 取消挂起关闭、保持链打开、不安排重建。
    /// （旧实现：进入已展开锚点时只比对最深锚点，链开着却被判"未打开"→ 安排重开 → 整链闪关再重建）
    /// </summary>
    [AvaloniaFact]
    public void Reenter_Open_Anchor_Cancels_Pending_Close_And_Keeps_Chain()
    {
        var (window, menu) = Mount(TestMenuData.BuildThreeLevel());
        var settings = Item(menu, "settings");

        InvokeOpenPopup(menu, settings);
        Assert.True(settings.IsOpen);
        Assert.Equal(1, PopupCount(menu));

        // 指针悬停在锚点上（进入）→ 未安排任何定时器
        RaiseEnter(settings, window);
        Assert.Null(OpenTimer(menu));
        Assert.Null(CloseTimer(menu));

        // 指针离开锚点（正向面板移动）→ 安排关闭
        RaiseExit(settings, window);
        Assert.NotNull(CloseTimer(menu));
        Assert.True(CloseTimer(menu)!.IsEnabled, "离开根锚点后应启动关闭定时器");

        // 尚未到关闭延迟，指针回到锚点 → 必须取消关闭定时器、且不安排重开
        RaiseEnter(settings, window);
        Assert.Null(CloseTimer(menu));
        Assert.Null(OpenTimer(menu));
        Assert.True(settings.IsOpen, "回到已展开锚点后飞出应保持打开（不闪关）");
        Assert.Equal(1, PopupCount(menu));

        // 即便残留的关闭决策此刻被触发，指针在锚点上也不应关闭
        InvokeExecuteHoverClose(menu);
        Assert.True(settings.IsOpen);
        Assert.Equal(1, PopupCount(menu));
    }

    /// <summary>
    /// 关闭决策触发前复查指针：指针仍在面板内容上 → 保持打开；完全离开链（锚点 + 面板）后 → 正常关闭。
    /// </summary>
    [AvaloniaFact]
    public void Close_Tick_Keeps_Open_While_Pointer_Over_Popup_Or_Leaves_When_Fully_Out()
    {
        var (window, menu) = Mount(TestMenuData.BuildThreeLevel());
        var settings = Item(menu, "settings");

        InvokeOpenPopup(menu, settings);
        Assert.Equal(1, PopupCount(menu));
        var popupBorder = PeekBorder(menu);
        Assert.NotNull(popupBorder);

        // 指针离开锚点进入面板：退出锚点（关闭定时器启动）……
        RaiseExit(settings, window);
        Assert.NotNull(CloseTimer(menu));
        // ……随后进入面板内容
        RaiseEnter(popupBorder!, window);
        Assert.True(popupBorder!.IsPointerOver, "面板内容应处于指针下（IsPointerOver）");

        // 关闭时刻复查：指针仍在面板上 → 保持打开
        InvokeExecuteHoverClose(menu);
        Assert.True(settings.IsOpen, "指针位于飞出面板内容上时关闭决策不应关掉面板");
        Assert.Equal(1, PopupCount(menu));

        // 指针彻底离开链：退出面板 + 退出锚点
        RaiseExit(popupBorder!, window);
        Assert.False(popupBorder.IsPointerOver);
        Assert.False(settings.IsPointerOver);

        InvokeExecuteHoverClose(menu);
        Assert.False(settings.IsOpen, "指针完全离开（项 + 面板）后应关闭面板");
        Assert.Equal(0, PopupCount(menu));
    }

    /// <summary>
    /// 级联场景：根锚点面板与级联面板都打开时，指针从级联内容回到根锚点，
    /// 不得折叠整链重建（旧实现会安排重开 → 整链闪关 + 锚点图标/箭头来回切换）。
    /// </summary>
    [AvaloniaFact]
    public void Reenter_Root_Anchor_With_Cascade_Open_Does_Not_Collapse_Chain()
    {
        var (window, menu) = Mount(TestMenuData.BuildThreeLevel());
        var settings = Item(menu, "settings");

        InvokeOpenPopup(menu, settings);
        var security = PopupItem(menu, "security");
        Assert.NotNull(security);
        InvokeOpenPopup(menu, security!);

        Assert.Equal(2, PopupCount(menu));
        Assert.Same(security, PeekAnchor(menu));
        Assert.True(security!.IsOpen);

        // 指针从级联内容离开（退出面板内项 → 非栈底锚点，不安排关闭）
        RaiseExit(security, window);
        Assert.Null(CloseTimer(menu));

        // 回到根锚点 settings：链内已有其面板 → 保持链现状，不安排重开
        RaiseEnter(settings, window);
        Assert.Null(OpenTimer(menu));
        Assert.Null(CloseTimer(menu));
        Assert.Equal(2, PopupCount(menu));
        Assert.True(settings.IsOpen, "回到根锚点不应折叠自己的飞出链");
        Assert.True(security.IsOpen, "回到根锚点不应折叠级联");

        InvokeExecuteHoverClose(menu);
        Assert.Equal(2, PopupCount(menu));
    }

    /// <summary>
    /// 面板内悬停子父项触发级联时，父面板不得被折叠（旧实现把面板内项误判成"另一个一级项"
    /// → 整链关闭后新建：二级面板消失 + 图标/箭头来回切换）。
    /// </summary>
    [AvaloniaFact]
    public void Cascade_On_Panel_Item_Keeps_Parent_Panel()
    {
        var (window, menu) = Mount(TestMenuData.BuildThreeLevel());
        var settings = Item(menu, "settings");

        InvokeOpenPopup(menu, settings);
        var security = PopupItem(menu, "security")!;
        var profileBefore = PopupItem(menu, "profile");
        Assert.NotNull(profileBefore);
        var expanded = 0;
        menu.SubMenuExpanded += (_, _) => expanded++;

        InvokeOpenPopup(menu, security);

        Assert.Equal(2, PopupCount(menu));
        Assert.Equal(1, expanded); // 仅级联面板触发一次 SubMenuExpanded（根面板未被折叠重建）
        Assert.True(settings.IsOpen, "级联展开不得折叠根锚点面板");
        Assert.Same(profileBefore, PopupItem(menu, "profile")); // 根面板内容仍是原实例（未重建）
        Assert.Same(security, PeekAnchor(menu));
    }

    /// <summary>
    /// 进入父项后未及打开延迟便离开 → 取消打开定时器（防止指针离开后"幽灵展开"）。
    /// </summary>
    [AvaloniaFact]
    public void Early_Exit_Cancels_Pending_Open()
    {
        var (window, menu) = Mount(TestMenuData.BuildThreeLevel());
        var settings = Item(menu, "settings");

        RaiseEnter(settings, window);
        Assert.NotNull(OpenTimer(menu));
        Assert.True(OpenTimer(menu)!.IsEnabled, "进入父项后应启动打开定时器");

        RaiseExit(settings, window);
        Assert.Null(OpenTimer(menu));
        Assert.Null(CloseTimer(menu));
        Assert.False(settings.IsOpen);
        Assert.Equal(0, PopupCount(menu));

        InvokeExecuteHoverClose(menu);
        Assert.False(settings.IsOpen);
        Assert.Equal(0, PopupCount(menu));
    }

    /// <summary>
    /// 面板内嵌套父项不得在面板里内联展开：其子级由级联飞出面板承载。
    /// （旧实现把容器 Mode 透传给面板项 → 已展开的嵌套父项在面板行下再长出一棵内联子树。）
    /// </summary>
    [AvaloniaFact]
    public void Popup_Item_Does_Not_Expand_Inline_When_Nested_Key_Already_Open()
    {
        var (window, menu) = Mount(TestMenuData.BuildThreeLevel());
        menu.OpenKeys = new[] { "settings", "security" }; // 收起前 security 处于展开态
        Dispatcher.UIThread.RunJobs();

        InvokeOpenPopup(menu, Item(menu, "settings"));

        var security = PopupItem(menu, "security");
        Assert.NotNull(security);
        // 面板行下不得长出内联子树（三级项 security-log 只能出现在级联面板里）
        Assert.Empty(security!.GetVisualDescendants().OfType<AvNavMenuItem>());
    }

    /// <summary>叶子项/禁用项不安排打开（回归护栏）。</summary>
    [AvaloniaFact]
    public void Hover_Leaf_And_Disabled_Parent_Do_Not_Schedule_Open()
    {
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("leaf", "叶子"),
            new NavMenuItem("disabled-parent", "禁用父项", new[] { new NavMenuItem("dc", "子") })
            {
                IsDisabled = true,
            },
        };
        var (window, menu) = Mount(items);

        RaiseEnter(Item(menu, "leaf"), window);
        RaiseEnter(Item(menu, "disabled-parent"), window);

        Assert.Null(OpenTimer(menu));
        Assert.Equal(0, PopupCount(menu));
    }
}
