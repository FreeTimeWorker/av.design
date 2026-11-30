using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Dropdown.Controls;
using Av.Dropdown.Enums;
using Xunit;

namespace Av.Dropdown.Tests;

/// <summary>
/// AvDropdown 12 方位弹出位置回归测试（§11.3）：验证 Placement → PlacementMode 映射的实际效果。
/// <para>语义：TopLeft = 上方左对齐（面板左边缘≈触发器左边缘），TopRight = 上方右对齐（面板右边缘≈触发器右边缘），
/// 与 Av.Tooltip 的 TooltipPlacement 完全对齐（Av.Dropdown.md §2.2）。</para>
/// </summary>
[Collection("Avalonia")]
public class AvDropdownPlacementTests
{
    private static (Rect Panel, Rect Trigger) MeasurePlacement(DropdownPlacement placement)
    {
        var dd = new AvDropdown
        {
            Content = "触发器",
            Placement = placement,
            ItemsSource = new object[]
            {
                new TestMenuItem { Header = "菜单项 A" },
                new TestMenuItem { Header = "菜单项 B" },
            },
        };

        var window = new Window { Width = 1000, Height = 800 };
        window.Styles.Add(new FluentTheme());
        window.Styles.Add((Styles)AvaloniaXamlLoader.Load(
            new Uri("avares://Av.Dropdown/Themes/Generic.axaml")));

        // 触发器居中，四周留足空间避免自动翻转
        var host = new Grid();
        host.Children.Add(dd);
        host.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        host.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        host.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        host.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        host.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        host.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetRow(dd, 1);
        Grid.SetColumn(dd, 1);
        window.Content = host;
        window.Show();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        dd.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var popup = dd.GetVisualDescendants().OfType<Popup>().FirstOrDefault();
        Assert.NotNull(popup);
        var panel = popup!.Child as Visual;
        Assert.NotNull(panel);

        var panelOrigin = panel!.TranslatePoint(new Point(0, 0), window);
        var triggerOrigin = dd.TranslatePoint(new Point(0, 0), window);
        Assert.NotNull(panelOrigin);
        Assert.NotNull(triggerOrigin);

        return (new Rect(panelOrigin!.Value, panel.Bounds.Size), new Rect(triggerOrigin!.Value, dd.Bounds.Size));
    }

    private static void Check(DropdownPlacement placement, Func<Rect, Rect, bool> ok, string expected)
    {
        var (p, t) = MeasurePlacement(placement);
        Assert.True(ok(p, t),
            $"{placement}: 期望「{expected}」，实际 面板[{p.Left:F0},{p.Top:F0},{p.Right:F0},{p.Bottom:F0}] 触发器[{t.Left:F0},{t.Top:F0},{t.Right:F0},{t.Bottom:F0}]");
    }

    [AvaloniaFact]
    public void Top_Series_Panel_Above_Trigger()
    {
        Check(DropdownPlacement.Top, (p, t) => p.Bottom <= t.Top + 1, "面板在触发器上方");
        Check(DropdownPlacement.TopLeft, (p, t) => p.Bottom <= t.Top + 1, "面板在触发器上方");
        Check(DropdownPlacement.TopRight, (p, t) => p.Bottom <= t.Top + 1, "面板在触发器上方");
    }

    [AvaloniaFact]
    public void Bottom_Series_Panel_Below_Trigger()
    {
        Check(DropdownPlacement.Bottom, (p, t) => p.Top >= t.Bottom - 1, "面板在触发器下方");
        Check(DropdownPlacement.BottomLeft, (p, t) => p.Top >= t.Bottom - 1, "面板在触发器下方");
        Check(DropdownPlacement.BottomRight, (p, t) => p.Top >= t.Bottom - 1, "面板在触发器下方");
    }

    [AvaloniaFact]
    public void Left_Series_Panel_Left_Of_Trigger()
    {
        Check(DropdownPlacement.Left, (p, t) => p.Right <= t.Left + 1, "面板在触发器左侧");
        Check(DropdownPlacement.LeftTop, (p, t) => p.Right <= t.Left + 1, "面板在触发器左侧");
        Check(DropdownPlacement.LeftBottom, (p, t) => p.Right <= t.Left + 1, "面板在触发器左侧");
    }

    [AvaloniaFact]
    public void Right_Series_Panel_Right_Of_Trigger()
    {
        Check(DropdownPlacement.Right, (p, t) => p.Left >= t.Right - 1, "面板在触发器右侧");
        Check(DropdownPlacement.RightTop, (p, t) => p.Left >= t.Right - 1, "面板在触发器右侧");
        Check(DropdownPlacement.RightBottom, (p, t) => p.Left >= t.Right - 1, "面板在触发器右侧");
    }

    [AvaloniaFact]
    public void TopAndBottom_EdgeAlignment_Matches_Semantics()
    {
        // 左对齐：面板左边缘≈触发器左边缘；右对齐：面板右边缘≈触发器右边缘
        Check(DropdownPlacement.TopLeft, (p, t) => Math.Abs(p.Left - t.Left) < 2, "面板左边缘≈触发器左边缘");
        Check(DropdownPlacement.TopRight, (p, t) => Math.Abs(p.Right - t.Right) < 2, "面板右边缘≈触发器右边缘");
        Check(DropdownPlacement.BottomLeft, (p, t) => Math.Abs(p.Left - t.Left) < 2, "面板左边缘≈触发器左边缘");
        Check(DropdownPlacement.BottomRight, (p, t) => Math.Abs(p.Right - t.Right) < 2, "面板右边缘≈触发器右边缘");
    }

    [AvaloniaFact]
    public void LeftAndRight_EdgeAlignment_Matches_Semantics()
    {
        // 顶对齐：面板顶部≈触发器顶部；底对齐：面板底部≈触发器底部
        Check(DropdownPlacement.LeftTop, (p, t) => Math.Abs(p.Top - t.Top) < 2, "面板顶部≈触发器顶部");
        Check(DropdownPlacement.LeftBottom, (p, t) => Math.Abs(p.Bottom - t.Bottom) < 2, "面板底部≈触发器底部");
        Check(DropdownPlacement.RightTop, (p, t) => Math.Abs(p.Top - t.Top) < 2, "面板顶部≈触发器顶部");
        Check(DropdownPlacement.RightBottom, (p, t) => Math.Abs(p.Bottom - t.Bottom) < 2, "面板底部≈触发器底部");
    }
}
