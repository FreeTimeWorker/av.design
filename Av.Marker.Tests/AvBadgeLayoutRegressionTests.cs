using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Marker.Controls;
using Xunit;

namespace Av.Marker.Tests;

/// <summary>
/// AvBadge 半身外溢布局回归测试（2026-09-03 用户反馈驱动）：
/// 角标只显示了与按钮重叠的部分、按钮外的溢出部分被裁剪。
/// <para>契约（§11.2/§11.4）：徽标中心 = 宿主右上角 + Offset；默认 (0,0) 半身外溢于宿主右上方。
/// OnHost 模式经 AdornerLayer 挂载，Avalonia 12 AdornerLayer.IsClipEnabled 默认 true（把徽标裁剪到宿主
/// bounds，且真实渲染的组合标志在 adorner 加入图层那一刻捕获）——半身外溢必须在挂载**之前**关闭裁剪，
/// 否则溢出部分不可见。headless 布局/Clip 断言覆盖 arrange 路径，真实组合路径由代码顺序保证。</para>
/// </summary>
[Collection("Avalonia")]
public class AvBadgeLayoutRegressionTests
{
    private static readonly object s_lock = new();
    private static string? s_themeFailure;

    /// <summary>挂载控件到窗口（注入 Av.Marker 组件主题，§9.5），完成三次布局队列后返回窗口。</summary>
    private static Window Mount(Control content, double width = 360, double height = 160)
    {
        var window = new Window { Width = width, Height = height, Content = content };

        lock (s_lock)
        {
            if (s_themeFailure is null)
            {
                try
                {
                    var styles = (Styles)AvaloniaXamlLoader.Load(
                        new Uri("avares://Av.Marker/Themes/Generic.axaml"));
                    window.Styles.Add(styles);
                }
                catch (Exception ex)
                {
                    s_themeFailure = ex.Message;
                }
            }

            if (s_themeFailure is not null)
            {
                Assert.Skip($"Av.Marker 主题无法在 headless 环境加载：{s_themeFailure}");
            }
        }

        window.Show();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static Border PartBadge(AvBadge badge) =>
        badge.GetVisualDescendants().OfType<Border>().FirstOrDefault(b => b.Name == BadgeParts.Badge)
        ?? throw new Xunit.Sdk.XunitException("PART_Badge 未在徽标模板中找到（主题未生效？）");

    private static Point Corner(Control target, double xRatio, double yRatio, Visual root) =>
        target.TranslatePoint(new Point(target.Bounds.Width * xRatio, target.Bounds.Height * yRatio), root)!.Value;

    private static Border AssertBadgeOverflowTopRight(AvBadge badge, Control hostOrBadge, Window window)
    {
        var pill = PartBadge(badge);
        Assert.True(pill.IsVisible, "徽标应可见");

        // 半身外溢根因回归（2026-09-03）：ContentControl 默认 ClipToBounds=true，渲染期把超出控件边界的
        // 溢出部分裁掉（headless 布局测试不可见，必须在真实渲染验证）。关闭后溢出部分才会绘制。
        Assert.False(badge.ClipToBounds,
            "徽标控件必须关闭 ClipToBounds，否则半身外溢部分在渲染期被裁（只显示与宿主重叠的部分）");

        // 徽标（adorner）自身不得残留布局期裁剪（IsClipEnabled=false 生效）
        Assert.Null(badge.Clip);

        // 徽标几何中心 == 宿主右上角（§11.4，Offset 默认 (0,0)）
        var pillCenter = Corner(pill, 0.5, 0.5, window);
        var hostCorner = Corner(hostOrBadge, 1.0, 0.0, window);
        Assert.True(Math.Abs(pillCenter.X - hostCorner.X) < 1.5,
            $"徽标中心 X 应锚定宿主右上角：center={pillCenter.X:F2} corner={hostCorner.X:F2}");
        Assert.True(Math.Abs(pillCenter.Y - hostCorner.Y) < 1.5,
            $"徽标中心 Y 应锚定宿主右上角：center={pillCenter.Y:F2} corner={hostCorner.Y:F2}");

        // 半身外溢：徽标顶部高于宿主顶部、右侧越过宿主右缘（溢出部分布局存在、未被裁掉）
        var pillTop = Corner(pill, 0.5, 0.0, window).Y;
        var hostTop = Corner(hostOrBadge, 0.5, 0.0, window).Y;
        var pillRight = Corner(pill, 1.0, 0.5, window).X;
        var hostRight = Corner(hostOrBadge, 1.0, 0.5, window).X;
        Assert.True(pillTop < hostTop - 0.5, $"徽标应高于宿主顶部：pillTop={pillTop:F2} hostTop={hostTop:F2}");
        Assert.True(pillRight > hostRight + 0.5, $"徽标应越过宿主右缘：pillRight={pillRight:F2} hostRight={hostRight:F2}");
        return pill;
    }

    #region OnHost 模式（§8 场景：按钮右上角计数）

    [AvaloniaFact]
    public void OnHost_Button_Half_Overflow_Outside_Host_Is_Laid_Out_Unclipped()
    {
        var host = new Button { Content = "消息" };
        AvBadge.SetOnHost(host, 5); // 挂载前设置（demo 同款用法）
        var window = Mount(host);

        var badge = Assert.IsType<AvBadge>(AdornerLayer.GetAdorner(host));
        AssertBadgeOverflowTopRight(badge, host, window);
    }

    [AvaloniaFact]
    public void OnHost_Set_After_Show_Half_Overflow_Outside_Host_Is_Laid_Out_Unclipped()
    {
        var host = new Button { Content = "消息" };
        var window = Mount(host);

        AvBadge.SetOnHost(host, 5); // 挂载后设置
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var badge = Assert.IsType<AvBadge>(AdornerLayer.GetAdorner(host));
        AssertBadgeOverflowTopRight(badge, host, window);
    }

    #endregion

    #region 独立包裹模式（§5 场景：AvBadge 包按钮计数）

    [AvaloniaFact]
    public void Standalone_Wrap_Half_Overflow_Outside_Control_Is_Laid_Out_Unclipped()
    {
        var badge = new AvBadge { Value = 5, Content = new Button { Content = "购物车" } };
        var window = Mount(badge);

        AssertBadgeOverflowTopRight(badge, badge, window);
    }

    #endregion
}
