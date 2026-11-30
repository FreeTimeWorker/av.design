using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Skeleton.Controls;
using Xunit;

namespace Av.Skeleton.Tests;

/// <summary>
/// AvSkeleton 属性默认值测试（Av.Skeleton.md §2.1 / §15 矩阵 #1）。
/// </summary>
[Collection("Avalonia")]
public class AvSkeletonPropertyDefaultsTests
{
    [AvaloniaFact]
    public void IsLoading_Defaults_To_True()
    {
        var s = new AvSkeleton();
        Assert.True(s.IsLoading);
    }

    [AvaloniaFact]
    public void IsCircle_Defaults_To_False()
    {
        var s = new AvSkeleton();
        Assert.False(s.IsCircle);
    }

    [AvaloniaFact]
    public void IsAnimated_Defaults_To_True()
    {
        var s = new AvSkeleton();
        Assert.True(s.IsAnimated);
    }

    [AvaloniaFact]
    public void Rows_Defaults_To_One()
    {
        var s = new AvSkeleton();
        Assert.Equal(1, s.Rows);
    }

    [AvaloniaFact]
    public void Rows_RoundTrip()
    {
        var s = new AvSkeleton { Rows = 3 };
        Assert.Equal(3, s.Rows);
    }
}

/// <summary>
/// AvSkeleton 伪类测试（§7）：:loading / :circle / :animated。
/// </summary>
[Collection("Avalonia")]
public class AvSkeletonPseudoClassTests
{
    [AvaloniaFact]
    public void Default_State_Sets_Loading_And_Animated()
    {
        var s = new AvSkeleton();
        Assert.Contains(":loading", s.Classes);
        Assert.Contains(":animated", s.Classes);
        Assert.DoesNotContain(":circle", s.Classes);
    }

    [AvaloniaFact]
    public void IsLoading_False_Removes_Loading_PseudoClass()
    {
        var s = new AvSkeleton();
        s.IsLoading = false;
        Assert.DoesNotContain(":loading", s.Classes);

        s.IsLoading = true;
        Assert.Contains(":loading", s.Classes);
    }

    [AvaloniaFact]
    public void IsCircle_Toggles_Circle_PseudoClass()
    {
        var s = new AvSkeleton();
        s.IsCircle = true;
        Assert.Contains(":circle", s.Classes);

        s.IsCircle = false;
        Assert.DoesNotContain(":circle", s.Classes);
    }

    [AvaloniaFact]
    public void IsAnimated_Toggles_Animated_PseudoClass()
    {
        var s = new AvSkeleton();
        s.IsAnimated = false;
        Assert.DoesNotContain(":animated", s.Classes);

        s.IsAnimated = true;
        Assert.Contains(":animated", s.Classes);
    }
}

/// <summary>
/// AvSkeleton 模板装配测试（依赖主题加载，§6）。
/// <para>测试应用缺少主题令牌管线，先在 Application.Resources 注入 Skeleton 令牌，
/// 再动态加载 avares://Av.Skeleton/Themes/Generic.axaml 到 Styles。</para>
/// </summary>
[Collection("Avalonia")]
public class AvSkeletonTemplateTests
{
    private static void EnsureThemeLoaded()
    {
        var app = Application.Current!;
        app.Resources["Av.Corner.Skeleton"] = new CornerRadius(4);
        app.Resources["Av.Brush.Skeleton.Bg"] = new SolidColorBrush(Colors.Gray);
        app.Resources["Av.Brush.Skeleton.BgAnimated"] = new SolidColorBrush(Colors.LightGray);
        var styles = (Avalonia.Styling.Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.Skeleton/Themes/Generic.axaml"));
        app.Styles.Add(styles);
    }

    private static Border? FindRoot(AvSkeleton skeleton)
        => skeleton.GetVisualDescendants().OfType<Border>().FirstOrDefault(b => b.Name == "PART_Root");

    [AvaloniaFact]
    public void Template_Applied_And_Root_Found()
    {
        EnsureThemeLoaded();
        var skeleton = new AvSkeleton { Width = 200, Height = 20 };
        var window = new Window { Width = 300, Height = 100, Content = skeleton };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.NotNull(skeleton.Template);
        Assert.NotNull(FindRoot(skeleton));
    }

    [AvaloniaFact]
    public void Circle_Mode_Sets_Root_CornerRadius_To_9999()
    {
        EnsureThemeLoaded();
        var skeleton = new AvSkeleton { IsCircle = true, Width = 48, Height = 48 };
        var window = new Window { Width = 100, Height = 100, Content = skeleton };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var root = FindRoot(skeleton);
        Assert.NotNull(root);
        Assert.Equal(new CornerRadius(9999), root!.CornerRadius);
    }

    [AvaloniaFact]
    public void Default_CornerRadius_Resolves_To_Token_Value()
    {
        // 注入 Av.Corner.Skeleton=4 后，模板 DynamicResource 解析为 4（§15 矩阵 #6）
        EnsureThemeLoaded();
        var skeleton = new AvSkeleton { Width = 100, Height = 16 };
        var window = new Window { Width = 150, Height = 80, Content = skeleton };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var root = FindRoot(skeleton);
        Assert.NotNull(root);
        Assert.Equal(new CornerRadius(4), root!.CornerRadius);
    }

    [AvaloniaFact]
    public void Animated_Sets_Root_Background_To_Animated_Brush()
    {
        EnsureThemeLoaded();
        var skeleton = new AvSkeleton { IsAnimated = true, Width = 100, Height = 16 };
        var window = new Window { Width = 150, Height = 80, Content = skeleton };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var root = FindRoot(skeleton);
        Assert.NotNull(root);
        Assert.Same(Application.Current!.Resources["Av.Brush.Skeleton.BgAnimated"], root!.Background);
    }

    [AvaloniaFact]
    public void IsLoading_False_Hides_Control_And_Sets_Opacity_Zero()
    {
        // §15 矩阵 #3：:not(:loading) → Opacity=0 且 IsVisible=false（样式层行为）
        EnsureThemeLoaded();
        var skeleton = new AvSkeleton { IsLoading = false, Width = 100, Height = 16 };
        var window = new Window { Width = 150, Height = 80, Content = skeleton };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0d, skeleton.Opacity);
        Assert.False(skeleton.IsVisible);
    }

    [AvaloniaFact]
    public void Root_Is_Not_Focusable()
    {
        // §15 矩阵 #11：Focusable=false（主题 Setter），IsTabStop=false → 不进入 Tab 链。
        // 实测：Focusable=false 成立；IsTabStop 默认仍为 true（主题未设置）→ 与文档不符（预期失败，见报告）。
        EnsureThemeLoaded();
        var skeleton = new AvSkeleton { Width = 100, Height = 16 };
        var window = new Window { Width = 150, Height = 80, Content = skeleton };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.False(skeleton.Focusable);
        Assert.False(skeleton.IsTabStop);
    }
}
