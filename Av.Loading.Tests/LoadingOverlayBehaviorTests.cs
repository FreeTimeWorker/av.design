using System;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Loading.Controls;
using Xunit;
using static Av.Tests.Common.TestRepoPaths;

namespace Av.Loading.Tests;

/// <summary>AvLoadingOverlay 提示文本、显示/隐藏与无障碍联动测试（M19）。</summary>
[Collection("Avalonia")]
public class LoadingOverlayTemplateTests
{
    [AvaloniaFact]
    public void Tip_Updates_Text_Visibility_And_Automation_Name()
    {
        TextBlock? tip = null;
        var overlay = new AvLoadingOverlay();
        overlay.Template = new FuncControlTemplate<AvLoadingOverlay>((_, scope) =>
        {
            tip = new TextBlock { Name = "PART_Tip" };
            scope.Register("PART_Tip", tip);
            return new Border { Child = tip };
        });

        var window = new Window { Width = 200, Height = 100, Content = overlay };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            Assert.NotNull(tip);
            Assert.False(tip!.IsVisible);
            Assert.Equal("加载中", AutomationProperties.GetName(overlay));

            overlay.Tip = "正在保存…";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("正在保存…", tip.Text);
            Assert.True(tip.IsVisible);
            Assert.Equal("正在保存…", AutomationProperties.GetName(overlay));

            overlay.Tip = "正在同步数据";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("正在同步数据", tip.Text);
            Assert.True(tip.IsVisible);

            overlay.Tip = "   ";
            Dispatcher.UIThread.RunJobs();
            Assert.False(tip.IsVisible);
            Assert.Equal("加载中", AutomationProperties.GetName(overlay));
        }
        finally
        {
            window.Close();
        }
    }
}

/// <summary>
/// 容器局部 Loading 遮罩：显示/隐藏、文本、作用范围与宿主窗口关闭自动卸载（M19）。
/// 全屏遮罩服务（LoadingService）在当前组件中未实现（见 Document/Av.Loading.md §13），
/// 本测试只覆盖已实现的容器局部遮罩路径。
/// </summary>
[Collection("Avalonia")]
public class LoadingOverlayContainerTests
{
    [AvaloniaFact]
    public void Overlay_Is_Container_Scoped_Updates_Tip_And_Detaches_On_Window_Close()
    {
        var styles = (Avalonia.Styling.Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.Loading/Themes/Generic.axaml"));
        Application.Current!.Styles.Add(styles);
        var theme = Av.Theme.Runtime.ThemeBuilder.Build(new Av.Theme.Runtime.ThemeBuilder.Options
        {
            Name = "loading-overlay-container-tests",
            IsDark = false,
            KeysTomlPath = KeysTomlPath,
        }).Theme;
        Av.Theme.Runtime.ThemeManager.Instance.Apply(theme);

        var targetA = new Border { Width = 100, Height = 60, Background = Brushes.White };
        var targetB = new Border { Width = 100, Height = 60, Background = Brushes.White };
        var panel = new StackPanel { Children = { targetA, targetB } };
        var window = new Window { Width = 320, Height = 240, Content = panel };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        AvLoading.SetIsLoading(targetA, true);
        Dispatcher.UIThread.RunJobs();
        var overlay = AdornerLayer.GetAdorner(targetA) as AvLoadingOverlay;
        Assert.NotNull(overlay);
        Assert.True(overlay!.IsVisible);
        Assert.Null(AdornerLayer.GetAdorner(targetB));

        AvLoading.SetTip(targetA, "正在加载数据…");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("正在加载数据…", overlay.Tip);
        var tipText = overlay.GetVisualDescendants().OfType<TextBlock>()
            .FirstOrDefault(t => t.Name == "PART_Tip");
        Assert.NotNull(tipText);
        Assert.True(tipText!.IsVisible);
        Assert.Equal("正在加载数据…", tipText.Text);

        AvLoading.SetTip(targetA, "已完成 50%");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("已完成 50%", tipText.Text);

        AvLoading.SetIsLoading(targetA, false);
        Dispatcher.UIThread.RunJobs();
        Assert.Null(AdornerLayer.GetAdorner(targetA));

        AvLoading.SetIsLoading(targetA, true);
        Dispatcher.UIThread.RunJobs();
        Assert.NotNull(AdornerLayer.GetAdorner(targetA));

        window.Close();
        Dispatcher.UIThread.RunJobs();
        Assert.Null(AdornerLayer.GetAdorner(targetA));

        AvLoading.SetIsLoading(targetA, false);
    }
}
