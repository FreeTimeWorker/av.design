using System;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Skeleton.Controls;
using Xunit;

namespace Av.Skeleton.Tests;

/// <summary>AvSkeleton 动画/形状/尺寸属性与加载完成切换测试（M19）。</summary>
[Collection("Avalonia")]
public class SkeletonInteractionTests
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

    private static Window Mount(AvSkeleton skeleton)
    {
        var window = new Window { Width = 300, Height = 120, Content = skeleton };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    [AvaloniaFact]
    public void Animated_Toggle_Updates_Root_Background()
    {
        EnsureThemeLoaded();
        var skeleton = new AvSkeleton { Width = 100, Height = 16, IsAnimated = true };
        var window = Mount(skeleton);
        try
        {
            var root = FindRoot(skeleton);
            Assert.NotNull(root);
            Assert.Same(Application.Current!.Resources["Av.Brush.Skeleton.BgAnimated"], root!.Background);

            skeleton.IsAnimated = false;
            Dispatcher.UIThread.RunJobs();
            Assert.Same(Application.Current.Resources["Av.Brush.Skeleton.Bg"], root.Background);

            skeleton.IsAnimated = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Same(Application.Current.Resources["Av.Brush.Skeleton.BgAnimated"], root.Background);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Width_Height_And_Circle_Changes_Update_Root_Template()
    {
        EnsureThemeLoaded();
        var skeleton = new AvSkeleton { Width = 120, Height = 24, IsCircle = false };
        var window = Mount(skeleton);
        try
        {
            var root = FindRoot(skeleton);
            Assert.NotNull(root);
            Assert.Equal(120, root!.Width);
            Assert.Equal(24, root.Height);
            Assert.Equal(new CornerRadius(4), root.CornerRadius);

            skeleton.Width = 80;
            skeleton.Height = 12;
            skeleton.IsCircle = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(80, root.Width);
            Assert.Equal(12, root.Height);
            Assert.Equal(new CornerRadius(9999), root.CornerRadius);

            skeleton.IsCircle = false;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new CornerRadius(4), root.CornerRadius);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Loading_Complete_Hides_And_Restores_Visibility_With_Automation()
    {
        EnsureThemeLoaded();
        var skeleton = new AvSkeleton { Width = 100, Height = 16, IsLoading = true };
        var window = Mount(skeleton);
        try
        {
            Assert.True(skeleton.IsVisible);
            Assert.Equal(1d, skeleton.Opacity);
            Assert.Equal("内容加载中", AutomationProperties.GetName(skeleton));
            Assert.Equal("加载中", AutomationProperties.GetItemStatus(skeleton));

            skeleton.IsLoading = false;
            Dispatcher.UIThread.RunJobs();
            Assert.False(skeleton.IsVisible);
            Assert.Equal(0d, skeleton.Opacity);
            Assert.Equal("内容加载完成", AutomationProperties.GetName(skeleton));
            Assert.Equal("已加载完成", AutomationProperties.GetItemStatus(skeleton));

            skeleton.IsLoading = true;
            Dispatcher.UIThread.RunJobs();
            Assert.True(skeleton.IsVisible);
            Assert.Equal(1d, skeleton.Opacity);
            Assert.Equal("内容加载中", AutomationProperties.GetName(skeleton));
            Assert.Equal("加载中", AutomationProperties.GetItemStatus(skeleton));
        }
        finally
        {
            window.Close();
        }
    }
}
