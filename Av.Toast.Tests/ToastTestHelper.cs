using System;
using System.Reflection;
using Avalonia.Controls;
using Avalonia.Threading;
using Av.Toast.Controls;
using Av.Toast.Enums;

namespace Av.Toast.Tests;

/// <summary>
/// Av.Toast 测试辅助。
/// <para>AvToastItem.Close / AvToastHost.AddToast / RemoveToast / ClearAll 均为 internal，
/// 测试程序集无 InternalsVisibleTo，故通过反射调用（方法签名稳定，属于对被测组件的只读观察手段）。</para>
/// <para>注意：每个 [AvaloniaFact] 测试运行在全新 headless 会话，但 ToastService 静态状态跨测试保留，必须显式复位。</para>
/// </summary>
internal static class ToastTestHelper
{
    private static readonly MethodInfo CloseMethod =
        typeof(AvToastItem).GetMethod("Close", BindingFlags.Instance | BindingFlags.NonPublic)!;

    private static readonly MethodInfo AddToastMethod =
        typeof(AvToastHost).GetMethod("AddToast", BindingFlags.Instance | BindingFlags.NonPublic)!;

    private static readonly MethodInfo RemoveToastMethod =
        typeof(AvToastHost).GetMethod("RemoveToast", BindingFlags.Instance | BindingFlags.NonPublic)!;

    private static readonly MethodInfo ClearAllMethod =
        typeof(AvToastHost).GetMethod("ClearAll", BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <summary>反射调用 AvToastItem.Close(reason)（internal）。</summary>
    public static void CloseItem(AvToastItem item, ToastCloseReason reason)
        => CloseMethod.Invoke(item, new object[] { reason });

    /// <summary>反射调用 AvToastHost.AddToast(item)（internal）。</summary>
    public static void AddToast(AvToastHost host, AvToastItem item)
        => AddToastMethod.Invoke(host, new object[] { item });

    /// <summary>反射调用 AvToastHost.RemoveToast(item, reason)（internal）。</summary>
    public static void RemoveToast(AvToastHost host, AvToastItem item, ToastCloseReason reason)
        => RemoveToastMethod.Invoke(host, new object[] { item, reason });

    /// <summary>反射调用 AvToastHost.ClearAll()（internal）。</summary>
    public static void ClearAll(AvToastHost host)
        => ClearAllMethod.Invoke(host, null);

    /// <summary>创建并显示一个 Window（headless）。</summary>
    public static Window CreateShownWindow(double width = 640, double height = 480)
    {
        var window = new Window { Width = width, Height = height };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    /// <summary>
    /// 复位 ToastService 静态状态与全局配置（每个服务测试开头调用）。
    /// <para>注意：AvToastHost.ClearAll() 在宿主含 Toast 时存在"集合已修改"缺陷（Close 同步触发 OnToastClosed 移除元素，
    /// 见报告组件缺陷#1），因此 Destroy() 前必须先逐个 RemoveToast 排空，避免复位动作本身崩溃。</para>
    /// </summary>
    public static void ResetService()
    {
        var hostsField = typeof(Av.Toast.Services.ToastService)
            .GetField("_hosts", BindingFlags.NonPublic | BindingFlags.Static)!;
        var hosts = (System.Collections.Generic.Dictionary<ToastPosition, AvToastHost>)hostsField.GetValue(null)!;
        foreach (var host in hosts.Values)
        {
            while (host.Items.Count > 0)
            {
                RemoveToast(host, host.Items[0], ToastCloseReason.Manual);
            }
        }

        Av.Toast.Services.ToastService.Destroy();
        Av.Toast.Services.ToastService.DefaultDuration = 3000;
        // 全局配置复位为组件默认值（文档 §2.3：DefaultPosition=Top / MaxCount=5）
        Av.Toast.Services.ToastService.DefaultPosition = ToastPosition.Top;
        Av.Toast.Services.ToastService.DefaultClosable = true;
        Av.Toast.Services.ToastService.DefaultShowIcon = true;
        Av.Toast.Services.ToastService.DefaultShowProgress = false;
        Av.Toast.Services.ToastService.DefaultSize = ToastSize.MD;
        Av.Toast.Services.ToastService.MaxCount = 5;
    }
}
