using System.Collections.Generic;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using SelectShell = Av.Select.Select;
using Xunit;

namespace Av.SelectTable.Tests;

/// <summary>
/// AvSelectTable 无障碍名称、弹层内焦点保持与 Esc 关闭测试（M13）。
/// </summary>
[Collection("Avalonia")]
public class SelectTableAccessibilityTests
{
    private static void RaiseKey(Control source, Key key, KeyModifiers modifiers = KeyModifiers.None)
    {
        source.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = key,
            KeyModifiers = modifiers,
            Source = source,
        });
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Automation_Name_Defaults_And_Preserves_Explicit()
    {
        var panel = new AvSelectTable();
        Assert.Equal("表格选择面板", AutomationProperties.GetName(panel));

        var explicitName = new AvSelectTable();
        AutomationProperties.SetName(explicitName, "物料选择");
        Assert.Equal("物料选择", AutomationProperties.GetName(explicitName));
    }

    [AvaloniaFact]
    public void Tab_Cycles_Focus_Within_Panel()
    {
        var first = new Button { Content = "查询" };
        var second = new Button { Content = "重置" };
        var panel = new AvSelectTable
        {
            ItemsSource = new List<object> { "甲", "乙" },
            FilterFormContent = new StackPanel { Children = { first, second } },
        };
        var window = TestHost.Mount(panel, 700, 460);
        try
        {
            TestHost.DataGridOf(window);
            Assert.True(first.Focus(), "测试前置：第一个按钮应能获得焦点");

            RaiseKey(first, Key.Tab);
            Assert.Same(second, window.FocusManager?.GetFocusedElement());

            RaiseKey(second, Key.Tab);
            Assert.Same(first, window.FocusManager?.GetFocusedElement());

            RaiseKey(first, Key.Tab, KeyModifiers.Shift);
            Assert.Same(second, window.FocusManager?.GetFocusedElement());
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Escape_From_Inside_Panel_Closes_Shell_And_Restores_Focus()
    {
        var button = new Button { Content = "查询" };
        var panel = new AvSelectTable
        {
            ItemsSource = new List<object> { "甲", "乙" },
            FilterFormContent = new StackPanel { Children = { button } },
        };
        var select = new SelectShell { DropDownContent = panel, Width = 380 };
        var window = TestHost.Mount(select, 800, 560);
        try
        {
            select.Focus();
            select.IsDropDownOpen = true;
            TestHost.WaitUntil(() => select.IsDropDownOpen, "弹层应已打开");
            TestHost.DataGridOf(window);

            Assert.True(button.Focus(), "测试前置：面板内按钮应能获得焦点");
            Dispatcher.UIThread.RunJobs();
            Assert.True(select.IsDropDownOpen);

            RaiseKey(button, Key.Escape);
            Assert.False(select.IsDropDownOpen);
            Assert.True(select.IsFocused, "Esc 关闭弹层后焦点应回到外壳 Select");
        }
        finally { window.Close(); }
    }
}
