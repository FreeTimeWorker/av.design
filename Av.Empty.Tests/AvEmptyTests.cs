using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Empty.Controls;
using Xunit;

namespace Av.Empty.Tests;

/// <summary>
/// AvEmpty 属性默认值测试（Av.Empty.md §2.1 / §15 矩阵 #1）。
/// </summary>
[Collection("Avalonia")]
public class AvEmptyPropertyDefaultsTests
{
    [AvaloniaFact]
    public void Description_Defaults_To_Null()
    {
        var empty = new AvEmpty();
        Assert.Null(empty.Description);
    }

    [AvaloniaFact]
    public void Icon_Defaults_To_Null()
    {
        var empty = new AvEmpty();
        Assert.Null(empty.Icon);
    }

    [AvaloniaFact]
    public void Content_Defaults_To_Null()
    {
        var empty = new AvEmpty();
        Assert.Null(empty.Content);
    }

    [AvaloniaFact]
    public void Not_Focusable_By_Default()
    {
        var empty = new AvEmpty();
        Assert.False(empty.Focusable);
    }

    [AvaloniaFact]
    public void Description_RoundTrip()
    {
        var empty = new AvEmpty { Description = "暂无数据" };
        Assert.Equal("暂无数据", empty.Description);
    }

    [AvaloniaFact]
    public void Icon_RoundTrip()
    {
        var icon = new TextBlock { Text = "📭" };
        var empty = new AvEmpty { Icon = icon };
        Assert.Same(icon, empty.Icon);
    }

    [AvaloniaFact]
    public void Content_RoundTrip()
    {
        var empty = new AvEmpty { Content = "自定义内容" };
        Assert.Equal("自定义内容", empty.Content);
    }
}

/// <summary>
/// AvEmpty 伪类测试（§7）：:has-description / :no-description（string.IsNullOrEmpty 判定）。
/// </summary>
[Collection("Avalonia")]
public class AvEmptyPseudoClassTests
{
    [AvaloniaFact]
    public void Default_State_Sets_NoDescription()
    {
        var empty = new AvEmpty();
        Assert.Contains(":no-description", empty.Classes);
        Assert.DoesNotContain(":has-description", empty.Classes);
    }

    [AvaloniaFact]
    public void Description_Set_Switches_PseudoClasses()
    {
        var empty = new AvEmpty();
        empty.Description = "暂无数据";

        Assert.Contains(":has-description", empty.Classes);
        Assert.DoesNotContain(":no-description", empty.Classes);
    }

    [AvaloniaFact]
    public void Description_Cleared_Switches_Back()
    {
        var empty = new AvEmpty { Description = "暂无数据" };
        empty.Description = null;

        Assert.Contains(":no-description", empty.Classes);
        Assert.DoesNotContain(":has-description", empty.Classes);
    }

    [AvaloniaFact]
    public void Empty_String_Treated_As_No_Description()
    {
        // 代码用 string.IsNullOrEmpty 判定 → "" 视为无描述
        var empty = new AvEmpty { Description = "" };
        Assert.Contains(":no-description", empty.Classes);
        Assert.DoesNotContain(":has-description", empty.Classes);
    }
}

/// <summary>
/// AvEmpty 模板装配测试（依赖主题加载，§6）：描述文字渲染、图标槽、Content 槽。
/// </summary>
[Collection("Avalonia")]
public class AvEmptyTemplateTests
{
    private static void EnsureThemeLoaded()
    {
        var styles = (Avalonia.Styling.Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.Empty/Themes/Generic.axaml"));
        Application.Current!.Styles.Add(styles);
    }

    private static Window Mount(Control content)
    {
        var window = new Window { Width = 400, Height = 300, Content = content };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    [AvaloniaFact]
    public void Template_Applied_And_Description_Shown()
    {
        EnsureThemeLoaded();
        var empty = new AvEmpty { Description = "暂无数据" };
        Mount(empty);

        Assert.NotNull(empty.Template);
        var text = empty.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(t => t.Text == "暂无数据");
        Assert.NotNull(text);
    }

    [AvaloniaFact]
    public void Icon_Is_Rendered()
    {
        EnsureThemeLoaded();
        var icon = new TextBlock { Text = "📭" };
        var empty = new AvEmpty { Icon = icon };
        Mount(empty);

        Assert.NotNull(empty.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(t => t.Text == "📭"));
    }

    [AvaloniaFact]
    public void Content_Slot_Is_Rendered()
    {
        EnsureThemeLoaded();
        var button = new Button { Content = "刷新" };
        var empty = new AvEmpty { Content = button };
        Mount(empty);

        Assert.NotNull(empty.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Content is string s && s == "刷新"));
    }

    [AvaloniaFact]
    public void Empty_Control_Renders_Without_Exception()
    {
        EnsureThemeLoaded();
        var empty = new AvEmpty(); // 全部属性为 null
        Mount(empty);

        Assert.NotNull(empty.Template);
    }
}
