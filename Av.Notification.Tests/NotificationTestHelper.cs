using System;
using System.Collections.Generic;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Notification.Enums;
using Av.Notification.Services;

namespace Av.Notification.Tests;

/// <summary>
/// Av.Notification 测试辅助。
/// <para>注意：每个 [AvaloniaFact] 测试运行在全新 headless 会话（全新 Application），
/// 但静态服务状态（NotificationService 内部字段）跨测试保留，必须在测试中显式 Destroy() 复位。</para>
/// </summary>
internal static class NotificationTestHelper
{
    /// <summary>创建并显示一个 Window（headless）。</summary>
    public static Window CreateShownWindow(double width = 640, double height = 480)
    {
        var window = new Window { Width = width, Height = height };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    /// <summary>反射读取 NotificationService._placementPanels（服务内部字段，测试观察用）。</summary>
    public static Dictionary<NotificationPlacement, StackPanel> GetPlacementPanels()
    {
        var field = typeof(NotificationService).GetField("_placementPanels", BindingFlags.NonPublic | BindingFlags.Static)!;
        return (Dictionary<NotificationPlacement, StackPanel>)field.GetValue(null)!;
    }

    /// <summary>从指定 Placement 面板取第一条通知（无则 null）。</summary>
    public static Av.Notification.Controls.AvNotification? FirstNotification(NotificationPlacement placement)
    {
        var panels = GetPlacementPanels();
        return panels.TryGetValue(placement, out var panel) && panel.Children.Count > 0
            ? (Av.Notification.Controls.AvNotification)panel.Children[0]
            : null;
    }
}
