using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Pagination.Controls;
using Av.Pagination.Enums;
using Av.Pagination.Events;
using Av.Theme.Runtime;
using Xunit;

namespace Av.Pagination.Tests;

/// <summary>
/// Av.Pagination 模板/交互测试（文档 §15 用例 7~10 / 13~18）：
/// 真实主题（Generic.axaml）+ 真实令牌（ThemeBuilder 注入 keys.toml）下验证
/// PART 装配、页号生成、点击/键盘、下拉与跳页联动、尺寸与禁用、几何居中、令牌可解析。
/// </summary>
[Collection("Avalonia")]
public class AvPaginationInteractionTests
{
    private const string KeysTomlPath = @"D:\Avalonia_Project\Design\Design\Themes\keys.toml";

    private static ThemeDefinition? _themeDef;

    private static void EnsureTheme()
    {
        Application.Current!.Styles.Add(
            (Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.Pagination/Themes/Generic.axaml")));

        _themeDef ??= ThemeBuilder.Build(new ThemeBuilder.Options
        {
            Name = "pagination-test",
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

    private static List<Button> PageButtons(AvPagination pg)
        => PartOf<StackPanel>(pg, PaginationParts.Pages).Children.OfType<Button>().Where(b => b.IsVisible).ToList();

    private static Button PageButton(AvPagination pg, int page)
        => PageButtons(pg).First(b => b.Tag is int p && p == page);

    private static void Click(Window window, Control control)
    {
        var center = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window);
        Assert.NotNull(center);
        window.MouseDown(center!.Value, MouseButton.Left);
        window.MouseUp(center.Value, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    #region 模板装配 / 页号生成

    [AvaloniaFact]
    public void Template_Applies_And_Renders_Page_Window()
    {
        EnsureTheme();
        var pg = new AvPagination { TotalCount = 200, PageSize = 10, IsDisabled = false };
        var window = Mount(pg);
        try
        {
            Assert.NotNull(pg.Template);
            Assert.NotNull(PartOf<StackPanel>(pg, PaginationParts.Root));
            Assert.NotNull(PartOf<Button>(pg, PaginationParts.Prev));
            Assert.NotNull(PartOf<Button>(pg, PaginationParts.Next));

            // 首页窗口：1 2 3 4 … 20
            Assert.Equal(new[] { 1, 2, 3, 4, 20 }, PageButtons(pg).Select(b => (int)b.Tag!).ToArray());
            Assert.Single(PartOf<StackPanel>(pg, PaginationParts.Pages)
                .Children.OfType<TextBlock>().Where(t => t.IsVisible)); // 一个省略号

            // 当前页高亮类
            Assert.Contains("active", PageButton(pg, 1).Classes);
            Assert.DoesNotContain("active", PageButton(pg, 2).Classes);

            // 总条数文案
            Assert.Equal("共 200 条", PartOf<TextBlock>(pg, PaginationParts.Total).Text);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Page_Window_Repaints_After_Paging()
    {
        EnsureTheme();
        var pg = new AvPagination { TotalCount = 200, PageSize = 10 };
        var window = Mount(pg);
        try
        {
            pg.PageIndex = 10;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new[] { 1, 9, 10, 11, 20 }, PageButtons(pg).Select(b => (int)b.Tag!).ToArray());
            Assert.Contains("active", PageButton(pg, 10).Classes);

            // 页号控件复用：同一批实例未被重建（池化）
            var first = PageButton(pg, 1);
            pg.PageIndex = 11;
            Dispatcher.UIThread.RunJobs();
            Assert.Same(first, PageButton(pg, 1));
        }
        finally
        {
            window.Close();
        }
    }

    #endregion

    #region 点击交互

    [AvaloniaFact]
    public void Click_Page_Button_Updates_Page_And_Raises_Page_Reason()
    {
        EnsureTheme();
        var pg = new AvPagination { TotalCount = 200, PageSize = 10 };
        var window = Mount(pg);
        try
        {
            PaginationChangedEventArgs? captured = null;
            pg.PageChanged += (_, e) => captured = e;

            Click(window, PageButton(pg, 3));

            Assert.Equal(3, pg.PageIndex);
            Assert.NotNull(captured);
            Assert.Equal(1, captured!.OldPageIndex);
            Assert.Equal(3, captured.NewPageIndex);
            Assert.Equal(PaginationChangeReason.Page, captured.Reason);
            Assert.True(HasPseudoClass(pg, ":first-page") == false);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Prev_Next_Buttons_Page_And_Stop_At_Boundaries()
    {
        EnsureTheme();
        var pg = new AvPagination { TotalCount = 30, PageSize = 10 };
        var window = Mount(pg);
        try
        {
            var prev = PartOf<Button>(pg, PaginationParts.Prev);
            var next = PartOf<Button>(pg, PaginationParts.Next);

            // 首页：上一页禁用
            Assert.False(prev.IsEnabled);
            Assert.True(next.IsEnabled);

            var reasons = new List<PaginationChangeReason>();
            pg.PageChanged += (_, e) => reasons.Add(e.Reason);

            Click(window, next);
            Assert.Equal(2, pg.PageIndex);
            Assert.Equal(new[] { PaginationChangeReason.Next }, reasons);

            Click(window, prev);
            Assert.Equal(1, pg.PageIndex);
            Assert.Equal(new[] { PaginationChangeReason.Next, PaginationChangeReason.Prev }, reasons);

            // 末页：下一页禁用
            pg.PageIndex = 3;              // 程序化赋值 = 真实变化 → 同样触发事件（文档 §5.1）
            Dispatcher.UIThread.RunJobs();
            Assert.True(prev.IsEnabled);
            Assert.False(next.IsEnabled);

            reasons.Clear();
            Click(window, PageButton(pg, 3)); // 点当前页：无事件
            Assert.Empty(reasons);
            Assert.Equal(3, pg.PageIndex);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Size_Changer_Changes_PageSize_And_Raises_PageSize_Reason()
    {
        EnsureTheme();
        var pg = new AvPagination { TotalCount = 100, PageSize = 10 };
        var window = Mount(pg);
        try
        {
            var box = PartOf<Av.Select.Select>(pg, PaginationParts.PageSizeBox);
            Assert.Equal(10, box.SelectedItem);

            PaginationChangedEventArgs? captured = null;
            pg.PageChanged += (_, e) => captured = e;

            box.SelectSingleItem(20); // 走 Av.Select 的公开选择入口（与用户点选同一条链路）
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(20, pg.PageSize);
            Assert.Equal(5, pg.PageCount);
            Assert.NotNull(captured);
            Assert.Equal(PaginationChangeReason.PageSize, captured!.Reason);
            Assert.Equal(10, captured.OldPageSize);
            Assert.Equal(20, captured.NewPageSize);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Quick_Jumper_Jumps_On_Enter_And_Clamps()
    {
        EnsureTheme();
        var pg = new AvPagination { TotalCount = 200, PageSize = 10, ShowQuickJumper = true };
        var window = Mount(pg);
        try
        {
            var box = PartOf<Av.TextBox.Controls.AvTextBox>(pg, PaginationParts.JumpBox);
            var reasons = new List<PaginationChangeReason>();
            pg.PageChanged += (_, e) => reasons.Add(e.Reason);

            box.Focus();
            Dispatcher.UIThread.RunJobs();
            box.Text = "7";
            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(7, pg.PageIndex);
            Assert.Equal(new[] { PaginationChangeReason.Jump }, reasons);

            // 越界：钳制到末页（20）
            box.Text = "999";
            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(20, pg.PageIndex);

            // 非数字：忽略且回显当前页
            box.Text = "abc";
            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(20, pg.PageIndex);
            Assert.Equal("20", box.Text);
        }
        finally
        {
            window.Close();
        }
    }

    #endregion

    #region 禁用 / 开关 / 尺寸

    [AvaloniaFact]
    public void Disabled_Blocks_Interaction_And_Marks_PseudoClass()
    {
        EnsureTheme();
        var pg = new AvPagination { TotalCount = 200, PageSize = 10 };
        var window = Mount(pg);
        try
        {
            var raised = 0;
            pg.PageChanged += (_, _) => raised++;

            pg.IsDisabled = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Contains(":disabled", pg.Classes);
            Assert.False(PartOf<Button>(pg, PaginationParts.Next).IsEnabled);

            Click(window, PageButton(pg, 3)); // 禁用：不翻页、不触发
            Assert.Equal(1, pg.PageIndex);
            Assert.Equal(0, raised);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Section_Switches_Hide_Parts()
    {
        EnsureTheme();
        var pg = new AvPagination { TotalCount = 200, PageSize = 10 };
        var window = Mount(pg);
        try
        {
            Assert.True(PartOf<TextBlock>(pg, PaginationParts.Total).IsVisible);
            Assert.True(PartOf<StackPanel>(pg, PaginationParts.SizeChanger).IsVisible);
            Assert.False(PartOf<StackPanel>(pg, PaginationParts.QuickJumper).IsVisible);

            pg.ShowTotal = false;
            pg.ShowSizeChanger = false;
            pg.ShowQuickJumper = true;
            Dispatcher.UIThread.RunJobs();

            Assert.False(PartOf<TextBlock>(pg, PaginationParts.Total).IsVisible);
            Assert.False(PartOf<StackPanel>(pg, PaginationParts.SizeChanger).IsVisible);
            Assert.True(PartOf<StackPanel>(pg, PaginationParts.QuickJumper).IsVisible);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Size_Shifts_Item_Box_Via_Tokens()
    {
        EnsureTheme();
        var pg = new AvPagination { TotalCount = 200, PageSize = 10 };
        var window = Mount(pg);
        try
        {
            Assert.Equal(32, PageButton(pg, 1).Bounds.Width, 1d); // Av.Double.Pagination.Item.Size

            pg.Size = PaginationSize.SM;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(24, PageButton(pg, 1).Bounds.Width, 1d); // …Item.SizeSM
            Assert.Contains(":size-sm", pg.Classes);

            pg.Size = PaginationSize.LG;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(40, PageButton(pg, 1).Bounds.Width, 1d); // …Item.SizeLG
        }
        finally
        {
            window.Close();
        }
    }

    #endregion

    #region 几何与令牌

    [AvaloniaFact]
    public void Nav_Icons_Are_Centered_And_Mirrored()
    {
        var dict = (ResourceDictionary)AvaloniaXamlLoader.Load(
            new Uri("avares://Av.Pagination/Themes/Pagination.Resources.axaml"));
        var prev = Assert.IsType<StreamGeometry>(dict["PaginationPrevIconGeometry"]);
        var next = Assert.IsType<StreamGeometry>(dict["PaginationNextIconGeometry"]);

        // 两份几何同尺寸、各自居中于 12x12 盒（中心 (6,6)）——不依赖 Stretch/RenderTransform，
        // 因此不会出现"图标被移出盒子再被 Button 裁切"（NavMenu 折叠开关实测回归同类问题）
        Assert.Equal(prev.Bounds.Width, next.Bounds.Width, 0.01d);
        Assert.Equal(prev.Bounds.Height, next.Bounds.Height, 0.01d);
        Assert.Equal(6d, prev.Bounds.Center.X, 0.5d);
        Assert.Equal(6d, prev.Bounds.Center.Y, 0.5d);
        Assert.Equal(6d, next.Bounds.Center.X, 0.5d);
        Assert.Equal(6d, next.Bounds.Center.Y, 0.5d);
        Assert.True(prev.Bounds.Left >= 0 && prev.Bounds.Right <= 12.01, "上一页几何超界");
        Assert.True(next.Bounds.Left >= 0 && next.Bounds.Right <= 12.01, "下一页几何超界");
    }

    [AvaloniaFact]
    public void Theme_Tokens_Resolve_And_Interactive_States_Differ()
    {
        EnsureTheme();

        static object? Resolve(string key)
        {
            Application.Current!.TryFindResource(key, out var value);
            return value;
        }

        var background = Assert.IsAssignableFrom<ISolidColorBrush>(Resolve("Av.Brush.Pagination.Item.Background"));
        var hover = Assert.IsAssignableFrom<ISolidColorBrush>(Resolve("Av.Brush.Pagination.Item.Background.Hover"));
        var active = Assert.IsAssignableFrom<ISolidColorBrush>(Resolve("Av.Brush.Pagination.Item.Background.Active"));
        var activeHover = Assert.IsAssignableFrom<ISolidColorBrush>(Resolve("Av.Brush.Pagination.Item.Background.Active.Hover"));

        // 通用推导会把 Hover 推成纸面白（悬停零反馈）、把 Active 推成实色主色（过重）→ PaginationRule 必须接管
        Assert.NotEqual(background.Color, hover.Color);
        Assert.NotEqual(background.Color, active.Color);
        Assert.NotEqual(active.Color, activeHover.Color);

        Assert.NotNull(Resolve("Av.Brush.Pagination.Total.Foreground"));
        Assert.NotNull(Resolve("Av.Brush.Pagination.Ellipsis.Foreground"));
        Assert.NotNull(Resolve("Av.Brush.Pagination.Disabled.Foreground"));

        // 尺寸令牌全部可解析（13 个）
        foreach (var key in new[]
                 {
                     "Av.Double.Pagination.Item.Size", "Av.Double.Pagination.Item.SizeSM", "Av.Double.Pagination.Item.SizeLG",
                     "Av.Double.Pagination.Item.MinWidth", "Av.Double.Pagination.Item.FontSize",
                     "Av.Double.Pagination.Item.FontSizeSM", "Av.Double.Pagination.Item.FontSizeLG",
                     "Av.Double.Pagination.Item.IconSize", "Av.Double.Pagination.Item.IconStroke",
                     "Av.Double.Pagination.Item.Spacing", "Av.Double.Pagination.QuickJumper.Width",
                     "Av.Double.Pagination.SizeChanger.Width", "Av.Double.Pagination.Focus.RingThickness",
                 })
        {
            var value = Resolve(key);
            Assert.True(value is double, $"令牌 {key} 未解析为 double（实际 {value?.GetType().Name ?? "null"}）");
        }
    }

    [AvaloniaFact]
    public void Pagination_Stays_Left_In_Wider_Container()
    {
        EnsureTheme();
        var pg = new AvPagination { TotalCount = 200, PageSize = 10 };
        var window = Mount(pg);
        try
        {
            // 模板根按控件 HorizontalAlignment 排布：默认贴左（不居中浮动）
            var root = PartOf<StackPanel>(pg, PaginationParts.Root);
            Assert.True(root.Bounds.X <= 1d, $"模板根未贴左：X={root.Bounds.X:F1}");
        }
        finally
        {
            window.Close();
        }
    }

    #endregion

    private static bool HasPseudoClass(Control control, string pseudoClass)
        => control.Classes.Contains(pseudoClass);
}
