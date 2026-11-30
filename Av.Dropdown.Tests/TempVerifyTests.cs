using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Dropdown.Controls;
using Xunit;

namespace Av.Dropdown.Tests;

/// <summary>临时验证：完整模拟 demo 区 5（ScrollViewer + 数据驱动 + 悬停/点击）子菜单展开（验证后删除）。</summary>
[Collection("Avalonia")]
public class TempVerifyTests
{
    private static (Window Window, AvDropdown Dropdown, ScrollViewer Scroll) Mount()
    {
        var png = new TestMenuItem { Header = "PNG 格式" };
        var image = new TestMenuItem { Header = "图片 ▸", Children = new TestMenuItem[] { png } };
        var pdf = new TestMenuItem { Header = "PDF 文档" };
        var export = new TestMenuItem { Header = "导出 ▸", Children = new TestMenuItem[] { image, pdf } };
        var dd = new AvDropdown { Content = "导出菜单 ▼", ItemsSource = new object[] { export } };

        var window = new Window { Width = 800, Height = 600 };
        window.Styles.Add(new FluentTheme());
        window.Styles.Add((Styles)AvaloniaXamlLoader.Load(
            new Uri("avares://Av.Dropdown/Themes/Generic.axaml")));

        var stack = new StackPanel { Spacing = 8 };
        stack.Children.Add(new Border { Height = 300, Background = Brushes.LightGray });
        stack.Children.Add(dd);
        stack.Children.Add(new Border { Height = 300, Background = Brushes.LightGray });
        var scroll = new ScrollViewer { Content = stack };
        window.Content = scroll;
        window.Show();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        return (window, dd, scroll);
    }

    private static AvMenuItemsControl? FindMenu(Window window, AvDropdown dd)
    {
        var popup = dd.GetVisualDescendants().OfType<Popup>().FirstOrDefault();
        if (popup?.Child is Visual v)
        {
            var found = v.GetVisualDescendants().OfType<AvMenuItemsControl>().FirstOrDefault();
            if (found is not null) return found;
        }
        return window.GetVisualDescendants().OfType<AvMenuItemsControl>().FirstOrDefault();
    }

    private static void Hover(InputElement target)
    {
        var pointer = new Pointer(1, PointerType.Mouse, true);
        var args = new PointerEventArgs(
            InputElement.PointerEnteredEvent, target, pointer, target, new Point(), 0,
            new PointerPointProperties(), KeyModifiers.None);
        target.RaiseEvent(args);
    }

    [AvaloniaFact]
    public void Verify_Demo_Style_SubMenu_Expands()
    {
        var (window, dd, scroll) = Mount();
        _ = scroll;

        dd.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var rootMenu = FindMenu(window, dd);
        Assert.NotNull(rootMenu);

        var exportItem = rootMenu!.GetVisualDescendants().OfType<AvMenuItem>().First();
        Hover(exportItem);
        System.Threading.Thread.Sleep(250); // 200ms 悬停延迟
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var subMenu1 = exportItem.GetVisualDescendants().OfType<AvSubMenu>().FirstOrDefault();
        Assert.True(subMenu1 is { IsOpen: true }, $"悬停一级后二级未展开（IsOpen={subMenu1?.IsOpen}）");
    }
}
