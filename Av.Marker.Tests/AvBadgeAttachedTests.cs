using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Av.Marker.Controls;
using Xunit;

namespace Av.Marker.Tests;

/// <summary>
/// AvBadge.OnHost 附加属性模式契约测试（AdornerLayer 挂载）。
/// <para>详细规格：<c>Av.Marker.md</c> §2.3 / §11。headless 下断言
/// <c>AdornerLayer.GetAdorner(host)</c> 是否被设置（挂载成功）与附加属性值是否正确传播。</para>
/// </summary>
[Collection("Avalonia")]
public class AvBadgeAttachedTests
{
    #region 附加属性存取

    [AvaloniaFact]
    public void OnHost_Set_Get_Roundtrip()
    {
        var host = new Button();
        Assert.Null(AvBadge.GetOnHost(host));

        AvBadge.SetOnHost(host, 5);
        Assert.Equal(5, AvBadge.GetOnHost(host));
    }

    [AvaloniaFact]
    public void HostMax_Default_Is_99()
    {
        var host = new Button();
        Assert.Equal(99, AvBadge.GetHostMax(host));
    }

    [AvaloniaFact]
    public void HostDot_Default_Is_False()
    {
        var host = new Button();
        Assert.False(AvBadge.GetHostDot(host));
    }

    [AvaloniaFact]
    public void HostColor_Default_Is_Null()
    {
        var host = new Button();
        Assert.Null(AvBadge.GetHostColor(host));
    }

    [AvaloniaFact]
    public void HostOffset_Default_Is_Zero()
    {
        var host = new Button();
        Assert.Equal(new Point(0, 0), AvBadge.GetHostOffset(host));
    }

    [AvaloniaFact]
    public void Host_Max_Dot_Color_Offset_Set_Get_Roundtrip()
    {
        var host = new Button();
        AvBadge.SetHostMax(host, 5);
        AvBadge.SetHostDot(host, true);
        AvBadge.SetHostColor(host, Brushes.Red);
        AvBadge.SetHostOffset(host, new Point(3, 4));

        Assert.Equal(5, AvBadge.GetHostMax(host));
        Assert.True(AvBadge.GetHostDot(host));
        Assert.Same(Brushes.Red, AvBadge.GetHostColor(host));
        Assert.Equal(new Point(3, 4), AvBadge.GetHostOffset(host));
    }

    #endregion

    #region AdornerLayer 挂载行为

    [AvaloniaFact]
    public void OnHost_Set_After_Attach_Mounts_Badge_Adorner()
    {
        var host = new Button { Content = "host" };
        var window = new Window { Content = host };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        AvBadge.SetOnHost(host, 5);
        Dispatcher.UIThread.RunJobs();

        var adorner = AdornerLayer.GetAdorner(host);
        var badge = Assert.IsType<AvBadge>(adorner);
        Assert.Equal(5, badge.Value);
        Assert.Equal(99, badge.Max);      // HostMax 默认
        Assert.False(badge.Dot);          // HostDot 默认
        Assert.False(badge.IsHitTestVisible); // §11.3：不拦截宿主指针
        Assert.False(badge.Focusable);
    }

    [AvaloniaFact]
    public void OnHost_Set_Before_Attach_Mounts_Badge_After_Show()
    {
        var host = new Button { Content = "host" };
        AvBadge.SetOnHost(host, "新"); // 挂载前设置 → 延迟到 AttachedToVisualTree

        var window = new Window { Content = host };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var adorner = AdornerLayer.GetAdorner(host);
        var badge = Assert.IsType<AvBadge>(adorner);
        Assert.Equal("新", badge.Value);
        Assert.Equal("新", badge.DisplayText);
    }

    [AvaloniaFact]
    public void Host_Max_Propagates_To_Badge()
    {
        var host = new Button { Content = "host" };
        AvBadge.SetHostMax(host, 10);
        AvBadge.SetOnHost(host, 100);

        var window = new Window { Content = host };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var badge = Assert.IsType<AvBadge>(AdornerLayer.GetAdorner(host));
        Assert.Equal(10, badge.Max);
        Assert.Equal("10+", badge.DisplayText); // 100 > 10 → 截断
    }

    [AvaloniaFact]
    public void OnHost_Null_Unmounts_Badge()
    {
        var host = new Button { Content = "host" };
        var window = new Window { Content = host };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        AvBadge.SetOnHost(host, 5);
        Dispatcher.UIThread.RunJobs();
        Assert.IsType<AvBadge>(AdornerLayer.GetAdorner(host));

        AvBadge.SetOnHost(host, null);
        Dispatcher.UIThread.RunJobs();

        Assert.Null(AdornerLayer.GetAdorner(host));
    }

    [AvaloniaFact]
    public void OnHost_Value_Change_Updates_Existing_Badge_Without_Recreating()
    {
        var host = new Button { Content = "host" };
        var window = new Window { Content = host };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        AvBadge.SetOnHost(host, 5);
        Dispatcher.UIThread.RunJobs();
        var first = Assert.IsType<AvBadge>(AdornerLayer.GetAdorner(host));

        AvBadge.SetOnHost(host, 6);
        Dispatcher.UIThread.RunJobs();

        var second = Assert.IsType<AvBadge>(AdornerLayer.GetAdorner(host));
        Assert.Same(first, second); // 更新而非重建
        Assert.Equal(6, second.Value);
    }

    [AvaloniaFact]
    public void HostMax_Change_Updates_Existing_Badge()
    {
        var host = new Button { Content = "host" };
        var window = new Window { Content = host };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        AvBadge.SetOnHost(host, 100);
        Dispatcher.UIThread.RunJobs();
        var badge = Assert.IsType<AvBadge>(AdornerLayer.GetAdorner(host));
        Assert.Equal(99, badge.Max);       // HostMax 默认 99
        Assert.Equal("99+", badge.DisplayText); // 100 > 99 → 截断

        AvBadge.SetHostMax(host, 50);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(50, badge.Max);
        Assert.Equal("50+", badge.DisplayText);
    }

    #endregion
}
