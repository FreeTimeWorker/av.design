using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using SelectShell = Av.Select.Select;
using Xunit;

namespace Av.SelectTree.Tests;

/// <summary>
/// AvSelectTree 无障碍名称、弹层内焦点保持与 Esc 关闭测试（M13）。
/// </summary>
[Collection("Avalonia")]
public class SelectTreeAccessibilityTests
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
        var panel = new AvSelectTree();
        Assert.Equal("树选择面板", AutomationProperties.GetName(panel));

        var explicitName = new AvSelectTree();
        AutomationProperties.SetName(explicitName, "机构选择");
        Assert.Equal("机构选择", AutomationProperties.GetName(explicitName));
    }

    [AvaloniaFact]
    public void Tab_Keeps_Focus_Within_Panel()
    {
        var panel = new AvSelectTree
        {
            ItemsSource = OrgSamples.All(),
            TreeCellBinding = "Name",
        };
        var window = TestHost.Mount(panel);
        try
        {
            TestHost.TreeOf(window);
            Assert.True(panel.Focus(), "测试前置：面板自身应可获得焦点");

            RaiseKey(panel, Key.Tab);
            var focusedAfterTab = window.FocusManager?.GetFocusedElement() as Control;
            Assert.NotNull(focusedAfterTab);
            Assert.True(ReferenceEquals(focusedAfterTab, panel) || panel.IsKeyboardFocusWithin,
                "Tab 后焦点应仍留在面板内");

            RaiseKey(panel, Key.Tab, KeyModifiers.Shift);
            Assert.True(panel.IsKeyboardFocusWithin, "Shift+Tab 后焦点应仍留在面板内");
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Escape_From_Inside_Panel_Closes_Shell_And_Restores_Focus()
    {
        var panel = new AvSelectTree
        {
            ItemsSource = OrgSamples.All(),
            TreeCellBinding = "Name",
        };
        var select = new SelectShell { DropDownContent = panel, Width = 380 };
        var window = TestHost.Mount(select, 800, 560);
        try
        {
            select.Focus();
            select.IsDropDownOpen = true;
            TestHost.WaitUntil(() => select.IsDropDownOpen, "弹层应已打开");
            TestHost.TreeOf(window);

            Assert.True(panel.Focus(), "测试前置：面板应能获得焦点");
            Dispatcher.UIThread.RunJobs();
            Assert.True(select.IsDropDownOpen);

            RaiseKey(panel, Key.Escape);
            Assert.False(select.IsDropDownOpen);
            Assert.True(select.IsFocused, "Esc 关闭弹层后焦点应回到外壳 Select");
        }
        finally { window.Close(); }
    }
}
