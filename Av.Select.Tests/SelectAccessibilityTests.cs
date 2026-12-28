using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Xunit;
using static Av.Tests.Common.TestRepoPaths;

namespace Av.Select.Tests;

/// <summary>
/// Select 无障碍名称/展开状态与键盘路径测试（M13）。
/// </summary>
[Collection("Avalonia")]
public class SelectAccessibilityTests
{
    private static void EnsureThemeLoaded()
    {
        var styles = (Avalonia.Styling.Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.Select/Themes/Generic.axaml"));
        Application.Current!.Styles.Add(styles);

        var theme = Av.Theme.Runtime.ThemeBuilder.Build(new Av.Theme.Runtime.ThemeBuilder.Options
        {
            Name = "select-accessibility-tests",
            IsDark = false,
            KeysTomlPath = KeysTomlPath,
        }).Theme;
        Av.Theme.Runtime.ThemeManager.Instance.Apply(theme);
    }

    private static Window Mount(Select select)
    {
        EnsureThemeLoaded();
        var window = new Window { Width = 420, Height = 340, Content = select };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static void PressKey(Control target, Key key)
    {
        target.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = key,
            Source = target,
        });
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Automation_Name_Uses_Placeholder_Selected_Value_And_Preserves_Explicit()
    {
        var select = new Select { Placeholder = "请选择城市" };
        Assert.Equal("请选择城市", AutomationProperties.GetName(select));

        select.SelectedItem = "北京";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("请选择城市", AutomationProperties.GetName(select));
        Assert.Equal("北京", AutomationProperties.GetHelpText(select));

        var noPlaceholder = new Select { Placeholder = "" };
        Assert.Equal("选择框", AutomationProperties.GetName(noPlaceholder));
        noPlaceholder.SelectedItem = "上海";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("上海", AutomationProperties.GetName(noPlaceholder));

        var explicitName = new Select { Placeholder = "请选择" };
        AutomationProperties.SetName(explicitName, "城市选择");
        explicitName.Placeholder = "请选择城市";
        Assert.Equal("城市选择", AutomationProperties.GetName(explicitName));
    }

    [AvaloniaFact]
    public void ItemStatus_Reflects_DropDownOpen_And_Preserves_Explicit()
    {
        var select = new Select();
        Assert.Equal("已折叠", AutomationProperties.GetItemStatus(select));

        select.IsDropDownOpen = true;
        Assert.Equal("已展开", AutomationProperties.GetItemStatus(select));

        select.IsDropDownOpen = false;
        Assert.Equal("已折叠", AutomationProperties.GetItemStatus(select));

        var explicitStatus = new Select();
        AutomationProperties.SetItemStatus(explicitStatus, "自定义状态");
        explicitStatus.IsDropDownOpen = true;
        Assert.Equal("自定义状态", AutomationProperties.GetItemStatus(explicitStatus));
    }

    [AvaloniaFact]
    public void Keyboard_Down_Opens_Enter_Selects_And_Escape_Closes()
    {
        var select = new Select
        {
            ItemsSource = new[] { "苹果", "香蕉", "樱桃" },
            Width = 200,
        };
        var window = Mount(select);
        try
        {
            select.Focus();
            PressKey(select, Key.Down);
            Assert.True(select.IsDropDownOpen);
            Dispatcher.UIThread.RunJobs();

            PressKey(select, Key.Enter);
            Assert.Equal("苹果", select.SelectedItem);
            Assert.False(select.IsDropDownOpen);

            PressKey(select, Key.Down);
            Assert.True(select.IsDropDownOpen);
            PressKey(select, Key.Escape);
            Assert.False(select.IsDropDownOpen);
            Assert.True(select.IsKeyboardFocusWithin);
        }
        finally { window.Close(); }
    }
}
