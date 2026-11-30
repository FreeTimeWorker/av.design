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
using Av.Loading.Controls;
using Xunit;

namespace Av.Loading.Tests;

/// <summary>
/// AvLoading 属性默认值测试（Av.Loading.md §2.1 / §17 矩阵 #1-4）。
/// </summary>
[Collection("Avalonia")]
public class AvLoadingPropertyDefaultsTests
{
    [AvaloniaFact]
    public void Size_Defaults_To_32()
    {
        var loading = new AvLoading();
        Assert.Equal(32d, loading.Size);
    }

    [AvaloniaFact]
    public void StrokeWidth_Defaults_To_3()
    {
        var loading = new AvLoading();
        Assert.Equal(3d, loading.StrokeWidth);
    }

    [AvaloniaFact]
    public void StrokeBrush_Defaults_To_Null()
    {
        var loading = new AvLoading();
        Assert.Null(loading.StrokeBrush);
    }

    [AvaloniaFact]
    public void IsSpinning_Defaults_To_True()
    {
        var loading = new AvLoading();
        Assert.True(loading.IsSpinning);
    }

    [AvaloniaFact]
    public void Size_RoundTrip()
    {
        var loading = new AvLoading { Size = 48 };
        Assert.Equal(48d, loading.Size);
    }

    [AvaloniaFact]
    public void StrokeBrush_RoundTrip()
    {
        var brush = new SolidColorBrush(Colors.Red);
        var loading = new AvLoading { StrokeBrush = brush };
        Assert.Same(brush, loading.StrokeBrush);
    }
}

/// <summary>
/// AvLoading 伪类测试（§7）：:size-sm（≤24）/ :size-md（24&lt;..≤32）/ :size-lg（&gt;32）/ :active。
/// </summary>
[Collection("Avalonia")]
public class AvLoadingPseudoClassTests
{
    [AvaloniaFact]
    public void Default_Size_32_Sets_SizeMd()
    {
        var loading = new AvLoading();
        Assert.Contains(":size-md", loading.Classes);
        Assert.DoesNotContain(":size-sm", loading.Classes);
        Assert.DoesNotContain(":size-lg", loading.Classes);
    }

    [AvaloniaFact]
    public void Size_16_Sets_SizeSm()
    {
        var loading = new AvLoading { Size = 16 };
        Assert.Contains(":size-sm", loading.Classes);
        Assert.DoesNotContain(":size-md", loading.Classes);
    }

    [AvaloniaFact]
    public void Size_24_Boundary_Sets_SizeSm()
    {
        // ≤24 → sm
        var loading = new AvLoading { Size = 24 };
        Assert.Contains(":size-sm", loading.Classes);
        Assert.DoesNotContain(":size-md", loading.Classes);
    }

    [AvaloniaFact]
    public void Size_25_Sets_SizeMd()
    {
        var loading = new AvLoading { Size = 25 };
        Assert.Contains(":size-md", loading.Classes);
        Assert.DoesNotContain(":size-sm", loading.Classes);
    }

    [AvaloniaFact]
    public void Size_48_Sets_SizeLg()
    {
        var loading = new AvLoading { Size = 48 };
        Assert.Contains(":size-lg", loading.Classes);
        Assert.DoesNotContain(":size-md", loading.Classes);
    }

    [AvaloniaFact]
    public void IsSpinning_Toggles_Active_PseudoClass()
    {
        var loading = new AvLoading();
        Assert.Contains(":active", loading.Classes);

        loading.IsSpinning = false;
        Assert.DoesNotContain(":active", loading.Classes);

        loading.IsSpinning = true;
        Assert.Contains(":active", loading.Classes);
    }
}

/// <summary>
/// AvLoading 模板装配测试（依赖主题加载，§6）：PART_Arc 存在且 RenderTransformOrigin 为 (0.5, 0.5)。
/// </summary>
[Collection("Avalonia")]
public class AvLoadingTemplateTests
{
    private static void EnsureThemeLoaded()
    {
        var styles = (Avalonia.Styling.Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.Loading/Themes/Generic.axaml"));
        Application.Current!.Styles.Add(styles);
    }

    private static Arc? FindArc(AvLoading loading)
        => loading.GetVisualDescendants().OfType<Arc>().FirstOrDefault(a => a.Name == "PART_Arc");

    [AvaloniaFact]
    public void Template_Applied_And_PartArc_Found()
    {
        EnsureThemeLoaded();
        var loading = new AvLoading { Size = 32 };
        var window = new Window { Width = 80, Height = 80, Content = loading };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.NotNull(loading.Template);
        Assert.NotNull(FindArc(loading));
    }

    [AvaloniaFact]
    public void PartArc_RenderTransformOrigin_Is_Center()
    {
        EnsureThemeLoaded();
        var loading = new AvLoading { Size = 32 };
        var window = new Window { Width = 80, Height = 80, Content = loading };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var arc = FindArc(loading);
        Assert.NotNull(arc);
        Assert.Equal(new RelativePoint(0.5, 0.5, RelativeUnit.Relative), arc!.RenderTransformOrigin);
    }

    [AvaloniaFact]
    public void PartArc_StrokeThickness_Follows_StrokeWidth()
    {
        EnsureThemeLoaded();
        var loading = new AvLoading { StrokeWidth = 4 };
        var window = new Window { Width = 80, Height = 80, Content = loading };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var arc = FindArc(loading);
        Assert.NotNull(arc);
        Assert.Equal(4d, arc!.StrokeThickness);
    }
}
