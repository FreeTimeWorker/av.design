using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Av.Tabs.Controls;
using Av.Tabs.Enums;
using Xunit;

namespace Av.Tabs.Tests;

/// <summary>
/// AvTabs 键盘导航测试（Av.Tabs.md §8 / §17 用例 19、20、22）。
/// <para>方向键 / Home / End / Ctrl+Tab / Delete 为纯逻辑路径（OnKeyDown）；
/// Enter/Space 需焦点落在 AvTabItem 上——无头窗口无键盘焦点，测试中显式 FocusManager.Focus。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTabsKeyboardTests
{
    [AvaloniaFact]
    public void Arrow_Right_Selects_Next()
    {
        var (tabs, _) = TabsTestHost.Host(
            configure: t => t.SelectedIndex = 0,
            itemsSource: new[] { "A", "B", "C" });

        TabsTestHost.RaiseKeyDown(tabs, Key.Right);

        Assert.Equal(1, tabs.SelectedIndex);
        Assert.Equal("B", tabs.SelectedItem);
    }

    [AvaloniaFact]
    public void Arrow_Left_Selects_Previous()
    {
        var (tabs, _) = TabsTestHost.Host(
            configure: t => t.SelectedIndex = 2,
            itemsSource: new[] { "A", "B", "C" });

        TabsTestHost.RaiseKeyDown(tabs, Key.Left);

        Assert.Equal(1, tabs.SelectedIndex);
    }

    [AvaloniaFact]
    public void Arrow_At_End_Stops_No_Circular()
    {
        // Av.Tabs.md §8：方向键到头停止，不循环
        var (tabs, _) = TabsTestHost.Host(
            configure: t => t.SelectedIndex = 0,
            itemsSource: new[] { "A", "B", "C" });

        TabsTestHost.RaiseKeyDown(tabs, Key.Left);
        Assert.Equal(0, tabs.SelectedIndex);

        tabs.SelectedIndex = 2;
        TabsTestHost.RaiseKeyDown(tabs, Key.Right);
        Assert.Equal(2, tabs.SelectedIndex);
    }

    [AvaloniaFact]
    public void Home_Selects_First_Non_Disabled()
    {
        var (tabs, _) = TabsTestHost.Host(
            configure: t => t.SelectedIndex = 2,
            itemsSource: new[] { "A", "B", "C" });
        TabsTestHost.ItemAt(tabs, 0)!.IsDisabled = true;

        TabsTestHost.RaiseKeyDown(tabs, Key.Home);

        Assert.Equal(1, tabs.SelectedIndex);
    }

    [AvaloniaFact]
    public void End_Selects_Last_Non_Disabled()
    {
        var (tabs, _) = TabsTestHost.Host(
            configure: t => t.SelectedIndex = 0,
            itemsSource: new[] { "A", "B", "C" });
        TabsTestHost.ItemAt(tabs, 2)!.IsDisabled = true;

        TabsTestHost.RaiseKeyDown(tabs, Key.End);

        Assert.Equal(1, tabs.SelectedIndex);
    }

    [AvaloniaFact]
    public void Arrow_Skips_Disabled_Items()
    {
        var (tabs, _) = TabsTestHost.Host(
            configure: t => t.SelectedIndex = 0,
            itemsSource: new[] { "A", "B", "C" });
        TabsTestHost.ItemAt(tabs, 1)!.IsDisabled = true;

        TabsTestHost.RaiseKeyDown(tabs, Key.Right);

        Assert.Equal(2, tabs.SelectedIndex); // 跳过 B
    }

    [AvaloniaFact]
    public void Position_Left_Uses_Up_Down()
    {
        var (tabs, _) = TabsTestHost.Host(
            configure: t => { t.Position = TabsPosition.Left; t.SelectedIndex = 0; },
            itemsSource: new[] { "A", "B", "C" });

        TabsTestHost.RaiseKeyDown(tabs, Key.Down);
        Assert.Equal(1, tabs.SelectedIndex);

        TabsTestHost.RaiseKeyDown(tabs, Key.Up);
        Assert.Equal(0, tabs.SelectedIndex);

        // Left/Right 在纵向位置下无效
        TabsTestHost.RaiseKeyDown(tabs, Key.Right);
        Assert.Equal(0, tabs.SelectedIndex);
    }

    [AvaloniaFact]
    public void Ctrl_Tab_Circulates_Forward()
    {
        var (tabs, _) = TabsTestHost.Host(
            configure: t => t.SelectedIndex = 2,
            itemsSource: new[] { "A", "B", "C" });

        TabsTestHost.RaiseKeyDown(tabs, Key.Tab, KeyModifiers.Control);

        Assert.Equal(0, tabs.SelectedIndex); // 最后一项后回到第一项
    }

    [AvaloniaFact]
    public void Ctrl_Shift_Tab_Circulates_Backward()
    {
        var (tabs, _) = TabsTestHost.Host(
            configure: t => t.SelectedIndex = 0,
            itemsSource: new[] { "A", "B", "C" });

        TabsTestHost.RaiseKeyDown(tabs, Key.Tab, KeyModifiers.Control | KeyModifiers.Shift);

        Assert.Equal(2, tabs.SelectedIndex);
    }

    [AvaloniaFact]
    public void Ctrl_Tab_Does_Nothing_With_Single_Item()
    {
        var (tabs, _) = TabsTestHost.Host(
            configure: t => t.SelectedIndex = 0,
            itemsSource: new[] { "A" });

        TabsTestHost.RaiseKeyDown(tabs, Key.Tab, KeyModifiers.Control);

        Assert.Equal(0, tabs.SelectedIndex);
    }

    [AvaloniaFact]
    public void Enter_Confirms_Selection_On_Focused_Item()
    {
        // Av.Tabs.md §8：Enter/Space 在聚焦项上确认选中
        var (tabs, window) = TabsTestHost.Host(
            configure: t => t.SelectedIndex = 0,
            itemsSource: new[] { "A", "B", "C" });
        window.Activate();
        var item2 = TabsTestHost.ItemAt(tabs, 2)!;
        window.FocusManager?.Focus(item2, NavigationMethod.Directional);
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        TabsTestHost.RaiseKeyDown(tabs, Key.Enter);

        Assert.Equal(2, tabs.SelectedIndex);
    }

    [AvaloniaFact]
    public void Space_Confirms_Selection_On_Focused_Item()
    {
        var (tabs, window) = TabsTestHost.Host(
            configure: t => t.SelectedIndex = 0,
            itemsSource: new[] { "A", "B", "C" });
        window.Activate();
        var item1 = TabsTestHost.ItemAt(tabs, 1)!;
        window.FocusManager?.Focus(item1, NavigationMethod.Directional);
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        TabsTestHost.RaiseKeyDown(tabs, Key.Space);

        Assert.Equal(1, tabs.SelectedIndex);
    }

    [AvaloniaFact]
    public void Delete_Closes_Current_When_Closable()
    {
        // 注：ItemsSource 用可变 ObservableCollection（string[] 是只读 IList，走 IsVisible=false 兜底，见 CloseFlow 测试）
        var source = new System.Collections.ObjectModel.ObservableCollection<string> { "A", "B", "C" };
        var (tabs, _) = TabsTestHost.Host(
            configure: t => { t.Closable = true; t.SelectedIndex = 0; },
            itemsSource: source);

        TabsTestHost.RaiseKeyDown(tabs, Key.Delete);

        Assert.Equal(2, source.Count);
        Assert.Equal("B", tabs.Items[0]);
    }
}
