using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Av.NavMenu.Controls;
using Av.NavMenu.Enums;
using Av.NavMenu.Events;
using Av.NavMenu.Models;
using Xunit;
using Path = Avalonia.Controls.Shapes.Path;

namespace Av.NavMenu.Tests;

/// <summary>
/// 测试用 ICommand 实现（命令执行验证）。
/// </summary>
internal sealed class TestCommand : ICommand
{
    public int ExecuteCount { get; private set; }
    public object? LastParameter { get; private set; }
    public bool CanExecuteResult { get; set; } = true;

    public bool CanExecute(object? parameter) => CanExecuteResult;

    public void Execute(object? parameter)
    {
        ExecuteCount++;
        LastParameter = parameter;
    }

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);

    public event EventHandler? CanExecuteChanged;
}

/// <summary>
/// 带最小模板的 AvNavMenu 测试夹具：为菜单挂载程序化模板（全部 PART 就位），
/// 使项控件得以创建，从而可通过合成指针/键盘事件驱动用户交互路径。
/// 注意：项控件本身不挂模板（OnApplyTemplate 不会执行，符合"不测模板视觉"约束）。
/// </summary>
internal sealed class NavMenuFixture
{
    private static readonly IPointer SharedPointer = new Pointer(1, PointerType.Mouse, isPrimary: true);
    private static readonly PointerPointProperties PressProps =
        new(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);

    public AvNavMenu Menu { get; }
    public Border Root { get; }
    public StackPanel ItemsHost { get; }

    public NavMenuFixture(List<IHierarchicalMenuItem> items, NavMenuMode mode = NavMenuMode.Inline)
    {
        Menu = new AvNavMenu { ItemsSource = items, Mode = mode };
        StackPanel? host = null;

        Menu.Template = new FuncControlTemplate<AvNavMenu>((_, scope) =>
        {
            var collapseIcon = new Path();
            scope.Register(NavMenuParts.CollapseIcon, collapseIcon);

            var toggle = new Button { Content = collapseIcon };
            scope.Register(NavMenuParts.CollapseToggle, toggle);

            var header = new ContentPresenter();
            scope.Register(NavMenuParts.HeaderPresenter, header);

            host = new StackPanel();
            scope.Register(NavMenuParts.ItemsHost, host);

            var scroller = new ScrollViewer { Content = host };
            scope.Register(NavMenuParts.ScrollViewer, scroller);

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            Grid.SetRow(header, 0);
            Grid.SetRow(scroller, 1);
            Grid.SetRow(toggle, 2);
            grid.Children.Add(header);
            grid.Children.Add(scroller);
            grid.Children.Add(toggle);

            var rootBorder = new Border { Child = grid };
            scope.Register(NavMenuParts.Root, rootBorder);
            return rootBorder;
        });

        Root = new Border { Child = Menu, Width = 240, Height = 600 };
        Root.Measure(new Size(240, 600));
        Root.Arrange(new Rect(0, 0, 240, 600));

        ItemsHost = host!;
    }

    /// <summary>按 Key 取根级项控件。</summary>
    public AvNavMenuItem Item(string key) =>
        ItemsHost.Children.OfType<AvNavMenuItem>().First(c => c.Item!.Key == key);

    /// <summary>合成左键按下事件（直接 Raise 到项控件，绕过命中测试）。</summary>
    public void Click(AvNavMenuItem item)
    {
        var args = new PointerPressedEventArgs(
            source: item,
            pointer: SharedPointer,
            rootVisual: Root,
            rootVisualPosition: new Point(5, 5),
            timestamp: 0,
            properties: PressProps,
            modifiers: KeyModifiers.None,
            clickCount: 1);
        item.RaiseEvent(args);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>合成键盘按键事件（Raise 到菜单，走 OnMenuKeyDown 键盘协议）。</summary>
    public void PressKey(Key key)
    {
        var e = new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = key,
            KeyModifiers = KeyModifiers.None,
            Source = Menu,
        };
        Menu.RaiseEvent(e);
        Dispatcher.UIThread.RunJobs();
    }
}

/// <summary>
/// AvNavMenu 用户交互路径测试（点击选中 / 点击展开折叠 / 键盘导航）。
/// <para>详细规格：<c>Av.NavMenu.md</c> §13.1 / §8 / §12.5 ⑤。</para>
/// </summary>
[Collection("Avalonia")]
public class AvNavMenuInteractionTests
{
    [AvaloniaFact]
    public void Click_Leaf_Selects_With_User_Source()
    {
        var fixture = new NavMenuFixture(TestMenuData.BuildThreeLevel());
        NavMenuSelectionChangedEventArgs? captured = null;
        fixture.Menu.SelectionChanged += (_, e) => captured = e;

        fixture.Click(fixture.Item("dashboard"));

        Assert.Equal("dashboard", fixture.Menu.SelectedKey);
        Assert.Equal("dashboard", fixture.Menu.SelectedItem!.Key);
        Assert.NotNull(captured);
        Assert.Null(captured!.OldKey);
        Assert.Equal("dashboard", captured.NewKey);
        Assert.Equal(NavMenuSelectionSource.User, captured.Source);
    }

    [AvaloniaFact]
    public void Click_Leaf_Executes_Command_With_Item_As_Parameter()
    {
        var command = new TestCommand();
        var leaf = new NavMenuItem("cmd-leaf", "命令项") { Command = command };
        var fixture = new NavMenuFixture(new List<IHierarchicalMenuItem> { leaf });

        fixture.Click(fixture.Item("cmd-leaf"));

        Assert.Equal(1, command.ExecuteCount);
        Assert.Same(leaf, command.LastParameter); // 参数 = CommandParameter ?? 项自身
        Assert.Equal("cmd-leaf", fixture.Menu.SelectedKey);
    }

    [AvaloniaFact]
    public void Click_Leaf_Executes_Command_With_CommandParameter()
    {
        var command = new TestCommand();
        var leaf = new NavMenuItem("cmd-leaf2", "命令项")
        {
            Command = command,
            CommandParameter = "route://demo",
        };
        var fixture = new NavMenuFixture(new List<IHierarchicalMenuItem> { leaf });

        fixture.Click(fixture.Item("cmd-leaf2"));

        Assert.Equal(1, command.ExecuteCount);
        Assert.Equal("route://demo", command.LastParameter);
    }

    [AvaloniaFact]
    public void Click_Leaf_Does_Not_Execute_When_CanExecute_False()
    {
        var command = new TestCommand { CanExecuteResult = false };
        var leaf = new NavMenuItem("cmd-leaf3", "命令项") { Command = command };
        var fixture = new NavMenuFixture(new List<IHierarchicalMenuItem> { leaf });

        fixture.Click(fixture.Item("cmd-leaf3"));

        Assert.Equal(0, command.ExecuteCount);
        // 选中仍生效（命令失败不影响选中）
        Assert.Equal("cmd-leaf3", fixture.Menu.SelectedKey);
    }

    [AvaloniaFact]
    public void Click_Parent_In_Inline_Mode_Toggles_OpenKeys_Without_Selecting()
    {
        var fixture = new NavMenuFixture(TestMenuData.BuildThreeLevel());
        NavMenuOpenKeysChangedEventArgs? captured = null;
        fixture.Menu.OpenKeysChanged += (_, e) => captured = e;

        fixture.Click(fixture.Item("settings"));

        Assert.Contains("settings", fixture.Menu.OpenKeys!);
        Assert.Null(fixture.Menu.SelectedKey); // 父项点击不选中（Ant 默认行为）
        Assert.NotNull(captured);
        Assert.Equal(new[] { "settings" }, captured!.AddedKeys);
        Assert.Empty(captured.RemovedKeys);

        // 再次点击 → 折叠，移除该键（无子孙可清理）
        fixture.Click(fixture.Item("settings"));
        Assert.Empty(fixture.Menu.OpenKeys!);
    }

    [AvaloniaFact]
    public void Click_Parent_Twice_Collapses_And_Removes_With_Descendant_Cleanup()
    {
        var fixture = new NavMenuFixture(TestMenuData.BuildThreeLevel());
        fixture.Menu.OpenKeys = new[] { "settings", "security" }; // 预置两级展开

        var removed = new List<string>();
        fixture.Menu.OpenKeysChanged += (_, e) => removed.AddRange(e.RemovedKeys);

        fixture.Click(fixture.Item("settings")); // 折叠 settings → 子孙 security 一并移除

        Assert.Empty(fixture.Menu.OpenKeys!);
        Assert.Contains("settings", removed);
        Assert.Contains("security", removed);
    }

    [AvaloniaFact]
    public void Click_Disabled_Item_Is_NoOp()
    {
        var command = new TestCommand();
        var disabled = new NavMenuItem("disabled", "禁用") { IsDisabled = true, Command = command };
        var fixture = new NavMenuFixture(new List<IHierarchicalMenuItem> { disabled });
        var eventCount = 0;
        fixture.Menu.SelectionChanged += (_, _) => eventCount++;

        fixture.Click(fixture.Item("disabled"));

        Assert.Null(fixture.Menu.SelectedKey);
        Assert.Equal(0, command.ExecuteCount);
        Assert.Equal(0, eventCount);
    }

    [AvaloniaFact]
    public void Keyboard_Down_Then_Enter_Selects_First_Item_With_Keyboard_Source()
    {
        var fixture = new NavMenuFixture(TestMenuData.BuildThreeLevel());
        NavMenuSelectionChangedEventArgs? captured = null;
        fixture.Menu.SelectionChanged += (_, e) => captured = e;

        fixture.PressKey(Key.Down); // 焦点进入第一项
        fixture.PressKey(Key.Enter);

        Assert.Equal("dashboard", fixture.Menu.SelectedKey);
        Assert.NotNull(captured);
        Assert.Equal(NavMenuSelectionSource.Keyboard, captured!.Source);
    }

    [AvaloniaFact]
    public void Keyboard_Down_Skips_Disabled_Items()
    {
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("a", "A"),
            new NavMenuItem("b", "B") { IsDisabled = true },
            new NavMenuItem("c", "C"),
        };
        var fixture = new NavMenuFixture(items);

        fixture.PressKey(Key.Down); // → a
        fixture.PressKey(Key.Down); // 跳过 b → c
        fixture.PressKey(Key.Enter);

        Assert.Equal("c", fixture.Menu.SelectedKey);
    }

    [AvaloniaFact]
    public void Keyboard_End_Then_Enter_Selects_Last_Item()
    {
        var fixture = new NavMenuFixture(TestMenuData.BuildThreeLevel());

        fixture.PressKey(Key.End);
        fixture.PressKey(Key.Enter);

        Assert.Equal("about", fixture.Menu.SelectedKey);
    }

    [AvaloniaFact]
    public void Keyboard_Enter_Executes_Command()
    {
        var command = new TestCommand();
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("k-cmd", "命令项") { Command = command },
        };
        var fixture = new NavMenuFixture(items);

        fixture.PressKey(Key.Down);
        fixture.PressKey(Key.Enter);

        Assert.Equal(1, command.ExecuteCount);
        Assert.Equal("k-cmd", fixture.Menu.SelectedKey);
    }

    [AvaloniaFact]
    public void Keyboard_Enter_On_Disabled_First_Item_Does_Not_Select()
    {
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("d1", "D1") { IsDisabled = true },
            new NavMenuItem("d2", "D2"),
        };
        var fixture = new NavMenuFixture(items);

        fixture.PressKey(Key.Down); // 跳过 d1 → d2
        fixture.PressKey(Key.Enter);

        Assert.Equal("d2", fixture.Menu.SelectedKey);
    }

    [AvaloniaFact]
    public void Vertical_Click_Parent_Opens_Popup_And_Raises_SubMenuExpanded()
    {
        var fixture = new NavMenuFixture(TestMenuData.BuildThreeLevel(), NavMenuMode.Vertical);
        NavMenuSubMenuEventArgs? expanded = null;
        fixture.Menu.SubMenuExpanded += (_, e) => expanded = e;

        fixture.Click(fixture.Item("settings"));

        Assert.Contains("settings", fixture.Menu.OpenKeys!);
        Assert.NotNull(expanded);
        Assert.Equal("settings", expanded!.Key);
        Assert.Equal("settings", expanded.Item.Key);
        Assert.Null(fixture.Menu.SelectedKey); // 无命令的父项点击不选中
    }

    [AvaloniaFact]
    public void Vertical_Switching_Parent_Closes_Old_Popup_With_SubMenuCollapsed()
    {
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("p1", "父1", new[] { new NavMenuItem("p1-c", "子1") }),
            new NavMenuItem("p2", "父2", new[] { new NavMenuItem("p2-c", "子2") }),
        };
        var fixture = new NavMenuFixture(items, NavMenuMode.Vertical);
        var collapsedKeys = new List<string>();
        fixture.Menu.SubMenuCollapsed += (_, e) => collapsedKeys.Add(e.Key);

        fixture.Click(fixture.Item("p1"));
        Assert.Contains("p1", fixture.Menu.OpenKeys!);

        fixture.Click(fixture.Item("p2")); // 切换到另一父项 → 旧链收起 + 新链打开

        Assert.Contains("p2", fixture.Menu.OpenKeys!);
        Assert.DoesNotContain("p1", fixture.Menu.OpenKeys!);
        Assert.Contains("p1", collapsedKeys); // 旧链触发 SubMenuCollapsed
    }
}
