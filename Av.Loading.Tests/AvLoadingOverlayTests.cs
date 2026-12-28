using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Loading.Controls;
using Xunit;
using static Av.Tests.Common.TestRepoPaths;

namespace Av.Loading.Tests;

/// <summary>
/// G3.1 通用 Loading Overlay 附加属性（AvLoading.IsLoading / Tip → Adorner 叠加层）。
/// 按 §7.5.6 单方法集成：Adorner 装配 + 跨测试 Application 重置有已知干扰，全流程在同一
/// AvaloniaFact 内分阶段验证（默认值 / 挂载 / 卸载 / Tip 前后置 / 挂树前赋值补挂）。
/// 规格：组件开发后续计划.md Task G3.1。
/// </summary>
[Collection("Avalonia")]
public class AvLoadingOverlayTests
{
    [AvaloniaFact]
    public void Overlay_Attach_Tip_Detach_And_LateAttach_Workflow()
    {
        // ---- 0. 附加属性默认值 ----
        var probe = new Border();
        Assert.False(AvLoading.GetIsLoading(probe));
        Assert.Null(AvLoading.GetTip(probe));

        // ---- 主题注入（Adorner 叠加层模板 + 令牌可解析；缺失 DynamicResource 会触发 Fluent 资源递归，须全量 keys 主题） ----
        var styles = (Avalonia.Styling.Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.Loading/Themes/Generic.axaml"));
        Application.Current!.Styles.Add(styles);
        var theme = Av.Theme.Runtime.ThemeBuilder.Build(new Av.Theme.Runtime.ThemeBuilder.Options
        {
            Name = "loading-overlay-tests",
            IsDark = false,
            KeysTomlPath = KeysTomlPath,
        }).Theme;
        Av.Theme.Runtime.ThemeManager.Instance.Apply(theme);

        // ---- 1. 挂载 / 卸载 / Tip ----
        var target = new Border { Width = 200, Height = 120, Background = Avalonia.Media.Brushes.White };
        var window = new Window { Width = 320, Height = 240, Content = new Grid { Children = { target } } };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        Assert.Null(AdornerLayer.GetAdorner(target)); // 未开加载时不应有叠加层

        AvLoading.SetIsLoading(target, true);
        Dispatcher.UIThread.RunJobs();
        var overlay = AdornerLayer.GetAdorner(target) as AvLoadingOverlay;
        Assert.NotNull(overlay);
        Assert.Null(overlay!.Tip);
        Assert.True(overlay.IsVisible);

        // Tip 在显示期间赋值 → 刷新
        AvLoading.SetTip(target, "正在加载数据…");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("正在加载数据…", overlay.Tip);
        var tipText = overlay.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(t => t.Name == "PART_Tip");
        Assert.NotNull(tipText);
        Assert.True(tipText!.IsVisible, "有提示文案时 PART_Tip 应可见");

        // Tip 清空 → 文案隐藏（只留转圈）
        AvLoading.SetTip(target, null);
        Dispatcher.UIThread.RunJobs();
        Assert.Null(overlay.Tip);
        Assert.False(tipText.IsVisible, "提示清空后 PART_Tip 应隐藏");

        // 卸载
        AvLoading.SetIsLoading(target, false);
        Dispatcher.UIThread.RunJobs();
        Assert.Null(AdornerLayer.GetAdorner(target)); // 关闭加载后叠加层应移除
        window.Close();

        // ---- 2. Tip 先置、再开加载 → 文案随叠加层出现 ----
        var target2 = new Border { Width = 200, Height = 120, Background = Avalonia.Media.Brushes.White };
        var window2 = new Window { Width = 320, Height = 240, Content = new Grid { Children = { target2 } } };
        window2.Show();
        Dispatcher.UIThread.RunJobs();
        AvLoading.SetTip(target2, "保存中…");
        AvLoading.SetIsLoading(target2, true);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("保存中…", (AdornerLayer.GetAdorner(target2) as AvLoadingOverlay)!.Tip);
        AvLoading.SetIsLoading(target2, false); // 收尾卸载（窗口关闭自动卸由 DetachedFromVisualTree 兜底）
        window2.Close();

        // ---- 3. 挂树前赋值 → 上树后补挂 ----
        var target3 = new Border { Width = 200, Height = 120, Background = Avalonia.Media.Brushes.White };
        AvLoading.SetIsLoading(target3, true); // 尚未入树：挂起等待 attach
        var window3 = new Window { Width = 320, Height = 240, Content = new Grid { Children = { target3 } } };
        window3.Show();
        Dispatcher.UIThread.RunJobs();
        Assert.NotNull(AdornerLayer.GetAdorner(target3) as AvLoadingOverlay); // 挂树后应补挂叠加层
        AvLoading.SetIsLoading(target3, false);
        window3.Close();
    }
}
