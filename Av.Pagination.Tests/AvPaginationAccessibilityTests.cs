using System;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Pagination.Controls;
using Av.Pagination.Models;
using Av.Theme.Runtime;
using Xunit;
using static Av.Tests.Common.TestRepoPaths;

namespace Av.Pagination.Tests;

/// <summary>
/// AvPagination 分页按钮/导航/输入框无障碍名称与状态、键盘翻页测试（M15）。
/// </summary>
[Collection("Avalonia")]
public class AvPaginationAccessibilityTests
{
    private static ThemeDefinition? _themeDef;

    private static void EnsureTheme()
    {
        Application.Current!.Styles.Add(
            (Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.Pagination/Themes/Generic.axaml")));

        _themeDef ??= ThemeBuilder.Build(new ThemeBuilder.Options
        {
            Name = "pagination-accessibility-test",
            IsDark = false,
            KeysTomlPath = KeysTomlPath,
        }).Theme;
        ThemeManager.Instance.Apply(_themeDef);
    }

    private static Window Mount(AvPagination pagination)
    {
        var window = new Window { Width = 900, Height = 200, Content = pagination };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static T PartOf<T>(Visual root, string name) where T : Control
        => root.GetVisualDescendants().OfType<T>().FirstOrDefault(c => c.Name == name)
           ?? throw new Xunit.Sdk.XunitException($"PART '{name}' 未找到");

    private static Button PageButton(AvPagination pg, int page)
        => PartOf<StackPanel>(pg, PaginationParts.Pages).Children.OfType<Button>()
            .First(b => b.IsVisible && b.Tag is int p && p == page);

    [AvaloniaFact]
    public void Page_Buttons_Controls_And_Disabled_State_Expose_Automation()
    {
        EnsureTheme();
        var pg = new AvPagination
        {
            TotalCount = 50,
            PageSize = 10,
            PageIndex = 1,
            ShowQuickJumper = true,
        };
        var window = Mount(pg);
        try
        {
            Assert.Equal("分页", AutomationProperties.GetName(pg));
            Assert.Contains("当前第 1 页", AutomationProperties.GetHelpText(pg));

            var page1 = PageButton(pg, 1);
            var page2 = PageButton(pg, 2);
            Assert.Equal("第 1 页", AutomationProperties.GetName(page1));
            Assert.Equal("当前页", AutomationProperties.GetHelpText(page1));
            Assert.Equal("当前页", AutomationProperties.GetItemStatus(page1));
            Assert.Equal("第 2 页", AutomationProperties.GetName(page2));
            Assert.Null(AutomationProperties.GetItemStatus(page2));

            var prev = PartOf<Button>(pg, PaginationParts.Prev);
            var next = PartOf<Button>(pg, PaginationParts.Next);
            Assert.Equal("上一页", AutomationProperties.GetName(prev));
            Assert.Equal("已禁用", AutomationProperties.GetItemStatus(prev));
            Assert.False(prev.IsEnabled);
            Assert.Equal("下一页", AutomationProperties.GetName(next));
            Assert.True(next.IsEnabled);

            Assert.Equal("每页条数", AutomationProperties.GetName(PartOf<Control>(pg, PaginationParts.PageSizeBox)));
            Assert.Equal("跳转页码", AutomationProperties.GetName(PartOf<Control>(pg, PaginationParts.JumpBox)));

            pg.IsDisabled = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("当前页，已禁用", AutomationProperties.GetItemStatus(PageButton(pg, 1)));
            Assert.False(PageButton(pg, 1).IsEnabled);
            Assert.Equal("已禁用", AutomationProperties.GetItemStatus(next));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Keyboard_Right_Moves_Focus_And_Enter_Changes_Page()
    {
        EnsureTheme();
        var pg = new AvPagination
        {
            TotalCount = 30,
            PageSize = 10,
            PageIndex = 1,
            ShowSizeChanger = false,
        };
        var window = Mount(pg);
        try
        {
            var page1 = PageButton(pg, 1);
            var page2 = PageButton(pg, 2);
            Assert.True(page1.Focus(), "测试前置：页码按钮应能获得焦点");
            Dispatcher.UIThread.RunJobs();

            window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
            Dispatcher.UIThread.RunJobs();
            Assert.Same(page2, window.FocusManager?.GetFocusedElement());

            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, pg.PageIndex);
            Assert.Equal("当前页", AutomationProperties.GetItemStatus(PageButton(pg, 2)));
        }
        finally { window.Close(); }
    }
}
