using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Xunit;

namespace Av.Select.Tests;

/// <summary>
/// SelectItemContainer（下拉项容器）契约测试（2026-09-05 容器化重构）。
/// 契约：IsSelected/IsHighlighted → :selected/:highlighted 伪类（背景由样式驱动，不再代码刷色）；
/// custom 类容器（内容不自绘状态）由组件样式兜底画 hover 中性底（Option.Hover）、选中淡底
/// （Option.Selected）、选中+悬停加深（Option.Selected.Hover）；非 custom（默认 SelectItem 内容，
/// 自绘 accent 文字+勾）选中不铺底；:highlighted 键盘高亮对所有容器覆盖生效。
/// 断言落点为容器 Background（样式 setter 的直接目标）；模板根 Border 经 TemplateBinding 联动，
/// 其 150ms BrushTransition 属动画层，不在本测试断言范围。
/// </summary>
[Collection("Avalonia")]
public class SelectItemContainerTests
{
    [AvaloniaFact]
    public void IsSelected_And_IsHighlighted_Drive_PseudoClasses()
    {
        var c = new SelectItemContainer();
        Assert.DoesNotContain(":selected", c.Classes);
        Assert.DoesNotContain(":highlighted", c.Classes);

        c.IsSelected = true;
        Assert.Contains(":selected", c.Classes);
        Assert.DoesNotContain(":highlighted", c.Classes);

        c.IsHighlighted = true;
        Assert.Contains(":selected", c.Classes);
        Assert.Contains(":highlighted", c.Classes);

        c.IsSelected = false;
        c.IsHighlighted = false;
        Assert.DoesNotContain(":selected", c.Classes);
        Assert.DoesNotContain(":highlighted", c.Classes);
    }

    // ---- 渲染行为（真实 Av.Select 组件样式 + fallback 画刷） ----

    private static Window Host(SelectItemContainer container)
    {
        var window = new Window { Width = 320, Height = 200, Content = container };
        window.Styles.Add((IStyle)AvaloniaXamlLoader.Load(new Uri("avares://Av.Select/Themes/Generic.axaml")));
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    /// <summary>画笔断言统一走 ISolidColorBrush 接口（可变 SolidColorBrush 与不可变 ImmutableSolidColorBrush 均实现）。</summary>
    private static ISolidColorBrush? RootBrush(SelectItemContainer c) => c.Background as ISolidColorBrush;

    /// <summary>控件中心在窗口坐标中的位置（用于真实 MouseMove 触发 :pointerover）。</summary>
    private static Point CenterInWindow(Control c, Window w)
        => c.TranslatePoint(new Point(c.Bounds.Width / 2, c.Bounds.Height / 2), w)!.Value;

    [AvaloniaFact]
    public void Custom_Selected_Gets_Tonal_Background()
    {
        var container = new SelectItemContainer { Content = new TextBlock { Text = "选项" } };
        container.Classes.Add("custom");
        var window = Host(container);
        try
        {
            container.IsSelected = true;
            Dispatcher.UIThread.RunJobs();

            var brush = RootBrush(container);
            Assert.NotNull(brush);
            Assert.Equal(Color.Parse("#1A448BFE"), brush!.Color); // fallback Av.Brush.Select.Option.Selected
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Custom_Hover_Gets_Neutral_Background()
    {
        var container = new SelectItemContainer { Content = new TextBlock { Text = "选项" } };
        container.Classes.Add("custom");
        var window = Host(container);
        try
        {
            window.MouseMove(CenterInWindow(container, window), RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            var brush = RootBrush(container);
            Assert.NotNull(brush);
            Assert.Equal(Color.Parse("#14000000"), brush!.Color); // fallback Av.Brush.Select.Option.Hover
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Custom_Selected_Hover_Deepens_Background()
    {
        var container = new SelectItemContainer { Content = new TextBlock { Text = "选项" } };
        container.Classes.Add("custom");
        var window = Host(container);
        try
        {
            container.IsSelected = true;
            window.MouseMove(CenterInWindow(container, window), RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            var brush = RootBrush(container);
            Assert.NotNull(brush);
            Assert.Equal(Color.Parse("#29448BFE"), brush!.Color); // fallback Av.Brush.Select.Option.Selected.Hover
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Simple_Container_Selected_Keeps_No_Background()
    {
        // 默认 SelectItem 内容（非 custom）：选中靠内容自绘 accent 文字+勾，容器不铺选中底
        var container = new SelectItemContainer { Content = new TextBlock { Text = "选项" } };
        var window = Host(container);
        try
        {
            container.IsSelected = true;
            Dispatcher.UIThread.RunJobs();

            // 背景不是选中淡色/悬停色即视为"未铺底"（null=透明与 Transparent 皆可）
            var bg = container.Background as ISolidColorBrush;
            Assert.NotEqual(Color.Parse("#1A448BFE"), bg?.Color ?? Colors.Transparent);
            Assert.NotEqual(Color.Parse("#29448BFE"), bg?.Color ?? Colors.Transparent);
            Assert.NotEqual(Color.Parse("#14000000"), bg?.Color ?? Colors.Transparent);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Keyboard_Highlight_Apply_Then_Clear_Falls_Back_To_Selected_Background()
    {
        // 键盘高亮由 Select 代码托管（背景本地值 + :highlighted 钩子）；清除时 ClearValue 交还样式驱动
        var container = new SelectItemContainer { Content = new TextBlock { Text = "选项" } };
        container.Classes.Add("custom");
        var window = Host(container);
        try
        {
            container.IsSelected = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Color.Parse("#1A448BFE"), RootBrush(container)!.Color);

            // ApplyKeyboardHighlight 语义：本地背景覆盖选中淡底，IsHighlighted 伪类随置
            container.Background = Brushes.Gold;
            container.IsHighlighted = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Contains(":highlighted", container.Classes);
            Assert.Equal(Brushes.Gold.Color, RootBrush(container)!.Color);

            // RemoveKeyboardHighlight 语义：ClearValue 归还样式 → 回退选中淡底（无存原色 hack）
            container.ClearValue(Avalonia.Controls.Primitives.TemplatedControl.BackgroundProperty);
            container.IsHighlighted = false;
            Dispatcher.UIThread.RunJobs();
            Assert.DoesNotContain(":highlighted", container.Classes);
            Assert.Equal(Color.Parse("#1A448BFE"), RootBrush(container)!.Color);
        }
        finally { window.Close(); }
    }
}
