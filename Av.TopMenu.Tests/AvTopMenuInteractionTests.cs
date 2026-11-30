using System.Windows.Input;
using Avalonia;
using Avalonia.Headless.XUnit;
using Av.NavMenu.Enums;
using Av.NavMenu.Events;
using Av.NavMenu.Models;
using Av.TopMenu.Controls;
using Av.TopMenu.Enums;
using Xunit;

namespace Av.TopMenu.Tests;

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
/// AvTopMenu 用户交互路径测试（叶子点击选中 / 命令执行 / 禁用项拒绝）。
/// 弹出面板（Popup）与键盘焦点路径在 headless 无窗口环境下不稳定，按约束放宽为状态断言或跳过。
/// <para>详细规格：<c>Av.TopMenu.md</c> §12.2 / §12.3 / §11 边界规则 ⑤。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTopMenuInteractionTests
{
    [AvaloniaFact]
    public void Click_Leaf_Selects_With_User_Source()
    {
        var fixture = new TopMenuFixture(TestTopMenuData.BuildThreeLevel());
        NavMenuSelectionChangedEventArgs? captured = null;
        fixture.Menu.SelectionChanged += (_, e) => captured = e;

        fixture.Click(fixture.Item("home"));

        Assert.Equal("home", fixture.Menu.SelectedKey);
        Assert.Equal("home", fixture.Menu.SelectedItem!.Key);
        Assert.NotNull(captured);
        Assert.Null(captured!.OldKey);
        Assert.Equal("home", captured.NewKey);
        Assert.Equal(NavMenuSelectionSource.User, captured.Source);
    }

    [AvaloniaFact]
    public void Click_Leaf_Executes_Command_With_Item_As_Parameter()
    {
        var command = new TestCommand();
        var leaf = new NavMenuItem("cmd-leaf", "命令项") { Command = command };
        var fixture = new TopMenuFixture(new List<IHierarchicalMenuItem> { leaf });

        fixture.Click(fixture.Item("cmd-leaf"));

        Assert.Equal(1, command.ExecuteCount);
        Assert.Same(leaf, command.LastParameter);
        Assert.Equal("cmd-leaf", fixture.Menu.SelectedKey);
    }

    [AvaloniaFact]
    public void Click_Leaf_Executes_Command_With_CommandParameter()
    {
        var command = new TestCommand();
        var leaf = new NavMenuItem("cmd-leaf2", "命令项")
        {
            Command = command,
            CommandParameter = "route://top",
        };
        var fixture = new TopMenuFixture(new List<IHierarchicalMenuItem> { leaf });

        fixture.Click(fixture.Item("cmd-leaf2"));

        Assert.Equal(1, command.ExecuteCount);
        Assert.Equal("route://top", command.LastParameter);
    }

    [AvaloniaFact]
    public void Click_Leaf_Does_Not_Execute_When_CanExecute_False()
    {
        var command = new TestCommand { CanExecuteResult = false };
        var leaf = new NavMenuItem("cmd-leaf3", "命令项") { Command = command };
        var fixture = new TopMenuFixture(new List<IHierarchicalMenuItem> { leaf });

        fixture.Click(fixture.Item("cmd-leaf3"));

        Assert.Equal(0, command.ExecuteCount);
        Assert.Equal("cmd-leaf3", fixture.Menu.SelectedKey); // 选中不受命令失败影响
    }

    [AvaloniaFact]
    public void Click_Disabled_Item_Is_NoOp()
    {
        var command = new TestCommand();
        var disabled = new NavMenuItem("disabled", "禁用") { IsDisabled = true, Command = command };
        var fixture = new TopMenuFixture(new List<IHierarchicalMenuItem> { disabled });
        var eventCount = 0;
        fixture.Menu.SelectionChanged += (_, _) => eventCount++;

        fixture.Click(fixture.Item("disabled"));

        Assert.Null(fixture.Menu.SelectedKey);
        Assert.Equal(0, command.ExecuteCount);
        Assert.Equal(0, eventCount);
    }

    [AvaloniaFact]
    public void Click_Parent_Toggles_Popup_And_Syncs_OpenKeys()
    {
        // 依赖 headless Popup 可用性；若环境不支持 Popup，本用例可能失败/被跳过
        var fixture = new TopMenuFixture(TestTopMenuData.BuildThreeLevel(), TopMenuTrigger.Click);
        NavMenuOpenKeysChangedEventArgs? captured = null;
        fixture.Menu.OpenKeysChanged += (_, e) => captured = e;

        fixture.Click(fixture.Item("products"));

        Assert.Contains("products", fixture.Menu.OpenKeys!);
        Assert.NotNull(captured);
        Assert.Contains("products", captured!.AddedKeys);
        Assert.Null(fixture.Menu.SelectedKey); // 父项点击不选中
    }
}
