using System;
using System.Linq;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Av.Notification.Controls;
using Av.Notification.Enums;
using Av.Notification.Models;
using Av.Notification.Services;
using Xunit;

namespace Av.Notification.Tests;

/// <summary>
/// NotificationService 配置默认值测试（§12 / §2.4）。
/// </summary>
[Collection("Avalonia")]
public class NotificationServiceConfigDefaultsTests
{
    [AvaloniaFact]
    public void DefaultPlacement_Defaults_To_TopRight()
    {
        NotificationService.Destroy();
        Assert.Equal(NotificationPlacement.TopRight, NotificationService.DefaultPlacement);
    }

    [AvaloniaFact]
    public void DefaultDuration_Defaults_To_4500()
    {
        NotificationService.Destroy();
        Assert.Equal(4500, NotificationService.DefaultDuration);
    }

    [AvaloniaFact]
    public void DefaultShowClose_Defaults_To_True()
    {
        NotificationService.Destroy();
        Assert.True(NotificationService.DefaultShowClose);
    }

    [AvaloniaFact]
    public void NotificationOptions_Defaults()
    {
        var o = new NotificationOptions();
        Assert.Equal(NotificationType.Info, o.Type);
        Assert.Equal(NotificationPlacement.TopRight, o.Placement);
        Assert.Equal(4500, o.Duration);
        Assert.True(o.ShowClose);
        Assert.True(o.Closable);
        Assert.Null(o.Title);
        Assert.Null(o.Message);
        Assert.Null(o.OnClose);
        Assert.Null(o.OnClick);
    }
}

/// <summary>
/// NotificationService 行为测试（§12）：未初始化抛异常、初始化后 Show 添加、位置路由、Clear/Destroy、自动关闭。
/// </summary>
[Collection("Avalonia")]
public class NotificationServiceBehaviorTests
{
    private static void Reset() => NotificationService.Destroy();

    [AvaloniaFact]
    public void Show_Without_Initialize_Throws_InvalidOperationException()
    {
        Reset();
        var ex = Assert.Throws<InvalidOperationException>(() =>
            NotificationService.Show("t", "m"));
        Assert.Contains("Initialize", ex.Message);
    }

    [AvaloniaFact]
    public void Show_Options_Without_Initialize_Throws()
    {
        Reset();
        Assert.Throws<InvalidOperationException>(() =>
            NotificationService.Show(new NotificationOptions { Title = "t" }));
    }

    [AvaloniaFact]
    public void Initialize_Then_Show_Adds_Notification_To_Panel()
    {
        Reset();
        var window = NotificationTestHelper.CreateShownWindow();
        NotificationService.Initialize(window);

        NotificationService.Show("标题", "正文");
        Dispatcher.UIThread.RunJobs();

        var panels = NotificationTestHelper.GetPlacementPanels();
        Assert.Equal(6, panels.Count); // 每 Placement 一个面板
        Assert.Single(panels[NotificationPlacement.TopRight].Children);
        Assert.Empty(panels[NotificationPlacement.TopLeft].Children);
    }

    [AvaloniaFact]
    public void Initialize_Same_TopLevel_Is_Idempotent()
    {
        Reset();
        var window = NotificationTestHelper.CreateShownWindow();
        NotificationService.Initialize(window);
        NotificationService.Initialize(window); // 幂等：直接返回

        NotificationService.Show("t", "m");
        Dispatcher.UIThread.RunJobs();

        var panels = NotificationTestHelper.GetPlacementPanels();
        Assert.Single(panels[NotificationPlacement.TopRight].Children);
    }

    [AvaloniaFact]
    public void Initialize_With_Different_TopLevel_Recreates_Container()
    {
        Reset();
        var window1 = NotificationTestHelper.CreateShownWindow();
        NotificationService.Initialize(window1);
        NotificationService.Show("t1", "m1");
        Dispatcher.UIThread.RunJobs();
        Assert.Single(NotificationTestHelper.GetPlacementPanels()[NotificationPlacement.TopRight].Children);

        var window2 = NotificationTestHelper.CreateShownWindow();
        NotificationService.Initialize(window2); // 不同 TopLevel → 先 Destroy 再初始化

        NotificationService.Show("t2", "m2");
        Dispatcher.UIThread.RunJobs();

        var panels = NotificationTestHelper.GetPlacementPanels();
        // 旧容器被清空，新容器仅含新通知
        Assert.Single(panels[NotificationPlacement.TopRight].Children);
        var n = NotificationTestHelper.FirstNotification(NotificationPlacement.TopRight);
        Assert.Equal("t2", n!.Title);
    }

    [AvaloniaFact]
    public void Show_Propagates_Title_Message_Type()
    {
        Reset();
        var window = NotificationTestHelper.CreateShownWindow();
        NotificationService.Initialize(window);

        NotificationService.Show("我的标题", "我的正文", NotificationType.Warning, NotificationPlacement.BottomLeft);
        Dispatcher.UIThread.RunJobs();

        var n = NotificationTestHelper.FirstNotification(NotificationPlacement.BottomLeft);
        Assert.NotNull(n);
        Assert.Equal("我的标题", n!.Title);
        Assert.Equal("我的正文", n.Message);
        Assert.Equal(NotificationType.Warning, n.Type);
    }

    [AvaloniaFact]
    public void Show_Duration_Overrides_Global_Default()
    {
        Reset();
        var window = NotificationTestHelper.CreateShownWindow();
        NotificationService.Initialize(window);

        NotificationService.Show("t", "m", duration: 7000);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(7000, NotificationTestHelper.FirstNotification(NotificationPlacement.TopRight)!.Duration);
    }

    [AvaloniaFact]
    public void Show_Null_Duration_Uses_Global_Default()
    {
        Reset();
        NotificationService.DefaultDuration = 2500;
        var window = NotificationTestHelper.CreateShownWindow();
        NotificationService.Initialize(window);

        NotificationService.Show("t", "m"); // duration 未指定 → 全局默认
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(2500, NotificationTestHelper.FirstNotification(NotificationPlacement.TopRight)!.Duration);
        NotificationService.DefaultDuration = 4500;
    }

    [AvaloniaFact]
    public void Show_Options_ShowClose_False_Propagates()
    {
        Reset();
        var window = NotificationTestHelper.CreateShownWindow();
        NotificationService.Initialize(window);

        NotificationService.Show(new NotificationOptions { Title = "t", ShowClose = false });
        Dispatcher.UIThread.RunJobs();

        Assert.False(NotificationTestHelper.FirstNotification(NotificationPlacement.TopRight)!.ShowClose);
    }

    [AvaloniaFact]
    public void Placement_Routes_To_Corresponding_Panels()
    {
        Reset();
        var window = NotificationTestHelper.CreateShownWindow();
        NotificationService.Initialize(window);

        foreach (var placement in Enum.GetValues<NotificationPlacement>())
        {
            NotificationService.Show("t", "m", NotificationType.Info, placement);
        }
        Dispatcher.UIThread.RunJobs();

        var panels = NotificationTestHelper.GetPlacementPanels();
        foreach (var placement in Enum.GetValues<NotificationPlacement>())
        {
            Assert.Equal(1, panels[placement].Children.Count);
        }
        Assert.Equal(6, panels.Values.Sum(p => p.Children.Count));
    }

    [AvaloniaFact]
    public void NotificationId_Is_Formatted_And_Distinct()
    {
        Reset();
        var window = NotificationTestHelper.CreateShownWindow();
        NotificationService.Initialize(window);

        NotificationService.Show("t1", "m1");
        NotificationService.Show("t2", "m2");
        Dispatcher.UIThread.RunJobs();

        var panel = NotificationTestHelper.GetPlacementPanels()[NotificationPlacement.TopRight];
        var id1 = ((AvNotification)panel.Children[0]).NotificationId;
        var id2 = ((AvNotification)panel.Children[1]).NotificationId;

        Assert.Matches(new Regex(@"^notif_\d{6}$"), id1);
        Assert.Matches(new Regex(@"^notif_\d{6}$"), id2);
        Assert.NotEqual(id1, id2);
    }

    [AvaloniaFact]
    public void Quick_Methods_Map_To_Types()
    {
        Reset();
        var window = NotificationTestHelper.CreateShownWindow();
        NotificationService.Initialize(window);

        NotificationService.Info("i", "m");
        NotificationService.Success("s", "m");
        NotificationService.Warning("w", "m");
        NotificationService.Error("e", "m");
        Dispatcher.UIThread.RunJobs();

        var panel = NotificationTestHelper.GetPlacementPanels()[NotificationPlacement.TopRight];
        Assert.Equal(NotificationType.Info, ((AvNotification)panel.Children[0]).Type);
        Assert.Equal(NotificationType.Success, ((AvNotification)panel.Children[1]).Type);
        Assert.Equal(NotificationType.Warning, ((AvNotification)panel.Children[2]).Type);
        Assert.Equal(NotificationType.Error, ((AvNotification)panel.Children[3]).Type);
    }

    [AvaloniaFact]
    public void Clear_Empties_All_Panels()
    {
        Reset();
        var window = NotificationTestHelper.CreateShownWindow();
        NotificationService.Initialize(window);

        NotificationService.Show("t1", "m1");
        NotificationService.Show("t2", "m2", NotificationType.Success, NotificationPlacement.BottomLeft);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(2, NotificationTestHelper.GetPlacementPanels().Values.Sum(p => p.Children.Count));

        NotificationService.Clear();

        Assert.Equal(0, NotificationTestHelper.GetPlacementPanels().Values.Sum(p => p.Children.Count));
    }

    [AvaloniaFact]
    public void Destroy_Then_Show_Throws()
    {
        Reset();
        var window = NotificationTestHelper.CreateShownWindow();
        NotificationService.Initialize(window);
        NotificationService.Show("t", "m");
        Dispatcher.UIThread.RunJobs();

        NotificationService.Destroy();

        Assert.Throws<InvalidOperationException>(() => NotificationService.Show("t", "m"));
    }

    [AvaloniaFact]
    public async Task Duration_Zero_Does_Not_Auto_Close()
    {
        Reset();
        var window = NotificationTestHelper.CreateShownWindow();
        NotificationService.Initialize(window);

        NotificationService.Show(new NotificationOptions { Title = "t", Duration = 0 });
        Dispatcher.UIThread.RunJobs();
        Assert.Single(NotificationTestHelper.GetPlacementPanels()[NotificationPlacement.TopRight].Children);

        await Task.Delay(200);
        Dispatcher.UIThread.RunJobs();

        // 0 = 不自动关闭，通知仍在
        Assert.Single(NotificationTestHelper.GetPlacementPanels()[NotificationPlacement.TopRight].Children);
    }

    [AvaloniaFact]
    public async Task Duration_Positive_Auto_Closes_And_Removes()
    {
        Reset();
        var window = NotificationTestHelper.CreateShownWindow();
        NotificationService.Initialize(window);

        NotificationService.Show(new NotificationOptions { Title = "t", Duration = 30 });
        Dispatcher.UIThread.RunJobs();
        Assert.Single(NotificationTestHelper.GetPlacementPanels()[NotificationPlacement.TopRight].Children);

        await Task.Delay(300);
        Dispatcher.UIThread.RunJobs();

        Assert.Empty(NotificationTestHelper.GetPlacementPanels()[NotificationPlacement.TopRight].Children);
    }
}
