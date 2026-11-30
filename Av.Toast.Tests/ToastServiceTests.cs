using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Av.Toast.Controls;
using Av.Toast.Enums;
using Av.Toast.Services;
using Xunit;

namespace Av.Toast.Tests;

/// <summary>
/// ToastService 配置默认值测试（Av.Toast.md §2.3）。
/// <para>文档默认 DefaultPosition=Top / MaxCount=5；代码实现为 TopRight / 10 —— 按"文档规格优先"断言文档值，失败见报告。</para>
/// </summary>
[Collection("Avalonia")]
public class ToastServiceConfigDefaultsTests
{
    [AvaloniaFact]
    public void DefaultDuration_Defaults_To_3000()
    {
        ToastTestHelper.ResetService();
        Assert.Equal(3000, ToastService.DefaultDuration);
    }

    [AvaloniaFact]
    public void DefaultPosition_Defaults_To_Top()
    {
        // 文档 §2.3：DefaultPosition 默认 Top；代码默认 TopRight → 组件与文档不符（预期失败）
        ToastTestHelper.ResetService();
        Assert.Equal(ToastPosition.Top, ToastService.DefaultPosition);
    }

    [AvaloniaFact]
    public void DefaultClosable_Defaults_To_True()
    {
        ToastTestHelper.ResetService();
        Assert.True(ToastService.DefaultClosable);
    }

    [AvaloniaFact]
    public void DefaultShowIcon_Defaults_To_True()
    {
        ToastTestHelper.ResetService();
        Assert.True(ToastService.DefaultShowIcon);
    }

    [AvaloniaFact]
    public void DefaultShowProgress_Defaults_To_False()
    {
        ToastTestHelper.ResetService();
        Assert.False(ToastService.DefaultShowProgress);
    }

    [AvaloniaFact]
    public void DefaultSize_Defaults_To_MD()
    {
        ToastTestHelper.ResetService();
        Assert.Equal(ToastSize.MD, ToastService.DefaultSize);
    }

    [AvaloniaFact]
    public void MaxCount_Defaults_To_Five()
    {
        // 文档 §2.3：MaxCount 默认 5；代码默认 10 → 组件与文档不符（预期失败）
        ToastTestHelper.ResetService();
        Assert.Equal(5, ToastService.MaxCount);
    }

    [AvaloniaFact]
    public void IsInitialized_False_Before_Initialize()
    {
        ToastTestHelper.ResetService();
        Assert.False(ToastService.IsInitialized);
    }

    [AvaloniaFact]
    public void ToastOptions_Defaults()
    {
        var o = new ToastOptions();
        Assert.Equal(string.Empty, o.Message);
        Assert.Equal(ToastType.Info, o.Type);
        Assert.Null(o.Duration);
        Assert.Null(o.Position);
        Assert.Null(o.Size);
        Assert.Null(o.Icon);
        Assert.Null(o.ShowIcon);
        Assert.Null(o.Closable);
        Assert.Null(o.ShowProgress);
        Assert.Null(o.OnClose);
    }
}

/// <summary>
/// ToastService 行为测试（§12）：未初始化抛异常、Show/快捷方法、Clear/Destroy、MaxCount 挤出、ToastRef 契约。
/// </summary>
[Collection("Avalonia")]
public class ToastServiceBehaviorTests
{
    private static readonly FieldInfo HostsField =
        typeof(ToastService).GetField("_hosts", BindingFlags.NonPublic | BindingFlags.Static)!;

    private static AvToastHost? GetHost(ToastPosition position)
        => ((System.Collections.Generic.Dictionary<ToastPosition, AvToastHost>)HostsField.GetValue(null)!)
            .GetValueOrDefault(position);

    [AvaloniaFact]
    public void Show_Without_Initialize_Throws_InvalidOperationException()
    {
        ToastTestHelper.ResetService();
        var ex = Assert.Throws<InvalidOperationException>(() => ToastService.Show("hi"));
        Assert.Contains("Initialize", ex.Message);
    }

    [AvaloniaFact]
    public void Show_Options_Without_Initialize_Throws()
    {
        ToastTestHelper.ResetService();
        Assert.Throws<InvalidOperationException>(() => ToastService.Show(new ToastOptions { Message = "hi" }));
    }

    [AvaloniaFact]
    public void Initialize_Then_Show_Adds_Toast_And_Returns_Ref()
    {
        ToastTestHelper.ResetService();
        var window = ToastTestHelper.CreateShownWindow();
        ToastService.Initialize(window);
        Assert.True(ToastService.IsInitialized);

        var toastRef = ToastService.Show("hello");
        Dispatcher.UIThread.RunJobs();

        Assert.NotNull(toastRef);
        Assert.NotEmpty(toastRef.Id);
        Assert.False(toastRef.IsClosed);
        Assert.Equal(1, ToastService.ActiveToastCount);
        Assert.True(ToastService.HasActiveToasts);
    }

    [AvaloniaFact]
    public void Show_Propagates_Duration_And_Options_To_Item()
    {
        ToastTestHelper.ResetService();
        var window = ToastTestHelper.CreateShownWindow();
        ToastService.Initialize(window);

        ToastService.Show("msg", ToastType.Warning, duration: 7000, position: ToastPosition.TopLeft, size: ToastSize.LG);
        Dispatcher.UIThread.RunJobs();

        var host = GetHost(ToastPosition.TopLeft);
        Assert.NotNull(host);
        var item = host!.Items[0];
        Assert.Equal("msg", item.Message);
        Assert.Equal(ToastType.Warning, item.Type);
        Assert.Equal(7000, item.Duration);
        Assert.Equal(ToastSize.LG, item.Size);
        Assert.Equal(ToastPosition.TopLeft, item.Position);
    }

    [AvaloniaFact]
    public void Quick_Methods_Map_To_Types()
    {
        ToastTestHelper.ResetService();
        var window = ToastTestHelper.CreateShownWindow();
        ToastService.Initialize(window);

        Assert.Equal(ToastType.Info, ToastService.Info("i").Type);
        Assert.Equal(ToastType.Success, ToastService.Success("s").Type);
        Assert.Equal(ToastType.Warning, ToastService.Warning("w").Type);
        Assert.Equal(ToastType.Error, ToastService.Error("e").Type);
    }

    [AvaloniaFact]
    public void Show_Options_Null_Fields_Fall_Back_To_Defaults()
    {
        ToastTestHelper.ResetService();
        ToastService.DefaultDuration = 5500;
        var window = ToastTestHelper.CreateShownWindow();
        ToastService.Initialize(window);

        ToastService.Show(new ToastOptions { Message = "m" }); // 全部 null → 全局默认
        Dispatcher.UIThread.RunJobs();

        // 全局默认位置路由（默认 Top，见 §2.3）
        var item = GetHost(ToastService.DefaultPosition)!.Items[0];
        Assert.Equal(5500, item.Duration);
        Assert.Equal(ToastSize.MD, item.Size);
        Assert.True(item.Closable);
        Assert.True(item.ShowIcon);
        Assert.False(item.ShowProgress);
        ToastTestHelper.ResetService();
    }

    [AvaloniaFact]
    public void Position_Routes_To_Corresponding_Host()
    {
        ToastTestHelper.ResetService();
        var window = ToastTestHelper.CreateShownWindow();
        ToastService.Initialize(window);

        foreach (var position in Enum.GetValues<ToastPosition>())
        {
            ToastService.Show("m", ToastType.Info, null, position);
        }
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(1, GetHost(ToastPosition.Top)!.Items.Count);
        Assert.Equal(1, GetHost(ToastPosition.TopLeft)!.Items.Count);
        Assert.Equal(1, GetHost(ToastPosition.TopRight)!.Items.Count);
        Assert.Equal(1, GetHost(ToastPosition.Bottom)!.Items.Count);
        Assert.Equal(1, GetHost(ToastPosition.BottomLeft)!.Items.Count);
        Assert.Equal(1, GetHost(ToastPosition.BottomRight)!.Items.Count);
        Assert.Equal(6, ToastService.ActiveToastCount);
    }

    [AvaloniaFact]
    public void Clear_Closes_All_Toasts()
    {
        ToastTestHelper.ResetService();
        var window = ToastTestHelper.CreateShownWindow();
        ToastService.Initialize(window);

        var ref1 = ToastService.Show("a");
        var ref2 = ToastService.Show("b");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(2, ToastService.ActiveToastCount);

        ToastService.Clear();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0, ToastService.ActiveToastCount);
        Assert.True(ref1.IsClosed);
        Assert.True(ref2.IsClosed);
    }

    [AvaloniaFact]
    public void Clear_Position_Closes_Only_That_Position()
    {
        ToastTestHelper.ResetService();
        var window = ToastTestHelper.CreateShownWindow();
        ToastService.Initialize(window);

        var topRef = ToastService.Show("top", ToastType.Info, null, ToastPosition.Top);
        var bottomRef = ToastService.Show("bottom", ToastType.Info, null, ToastPosition.Bottom);
        Dispatcher.UIThread.RunJobs();

        ToastService.Clear(ToastPosition.Top);
        Dispatcher.UIThread.RunJobs();

        Assert.True(topRef.IsClosed);
        Assert.False(bottomRef.IsClosed);
        Assert.Equal(1, ToastService.ActiveToastCount);
    }

    [AvaloniaFact]
    public void Destroy_Removes_Hosts_And_IsInitialized_False()
    {
        ToastTestHelper.ResetService();
        var window = ToastTestHelper.CreateShownWindow();
        ToastService.Initialize(window);
        Assert.True(ToastService.IsInitialized);

        ToastService.Destroy();

        Assert.False(ToastService.IsInitialized);
        Assert.Throws<InvalidOperationException>(() => ToastService.Show("x"));
    }

    [AvaloniaFact]
    public void MaxCount_Exceeding_Ejects_Oldest_With_Overflow_Reason()
    {
        ToastTestHelper.ResetService();
        ToastService.MaxCount = 1;
        var window = ToastTestHelper.CreateShownWindow();
        ToastService.Initialize(window); // Host 在 Initialize 时捕获 MaxCount

        var first = ToastService.Show("first");
        var second = ToastService.Show("second");
        Dispatcher.UIThread.RunJobs();

        Assert.True(first.IsClosed);
        Assert.False(second.IsClosed);
        Assert.Equal(1, ToastService.ActiveToastCount);
        Assert.Equal(ToastCloseReason.Overflow, first.OnClose.Result);
        ToastTestHelper.ResetService();
    }

    [AvaloniaFact]
    public async Task ToastRef_Close_Manually_Completes_OnClose_With_Manual()
    {
        ToastTestHelper.ResetService();
        var window = ToastTestHelper.CreateShownWindow();
        ToastService.Initialize(window);

        var toastRef = ToastService.Show("m", ToastType.Success, duration: 60000);
        Dispatcher.UIThread.RunJobs();

        toastRef.Close();
        Dispatcher.UIThread.RunJobs();

        var reason = await toastRef.OnClose;
        Assert.Equal(ToastCloseReason.Manual, reason);
        Assert.True(toastRef.IsClosed);
    }

    [AvaloniaFact]
    public async Task ToastRef_Close_With_Custom_Reason()
    {
        ToastTestHelper.ResetService();
        var window = ToastTestHelper.CreateShownWindow();
        ToastService.Initialize(window);

        var toastRef = ToastService.Show("m", duration: 60000);
        Dispatcher.UIThread.RunJobs();

        toastRef.Close(ToastCloseReason.Click);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(ToastCloseReason.Click, await toastRef.OnClose);
    }

    [AvaloniaFact]
    public void ToastRef_Close_Is_Idempotent()
    {
        ToastTestHelper.ResetService();
        var window = ToastTestHelper.CreateShownWindow();
        ToastService.Initialize(window);

        var toastRef = ToastService.Show("m", duration: 60000);
        Dispatcher.UIThread.RunJobs();

        toastRef.Close();
        Dispatcher.UIThread.RunJobs();
        toastRef.Close(); // 幂等：不抛异常、不重复触发

        Assert.True(toastRef.IsClosed);
    }

    [AvaloniaFact]
    public async Task ToastRef_OnClose_Completes_When_Cleared()
    {
        ToastTestHelper.ResetService();
        var window = ToastTestHelper.CreateShownWindow();
        ToastService.Initialize(window);

        var toastRef = ToastService.Show("m", duration: 60000);
        Dispatcher.UIThread.RunJobs();

        ToastService.Clear();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(ToastCloseReason.Clear, await toastRef.OnClose);
    }

    [AvaloniaFact]
    public void OnClose_Callback_Receives_ClosedBy()
    {
        ToastTestHelper.ResetService();
        var window = ToastTestHelper.CreateShownWindow();
        ToastService.Initialize(window);

        ToastCloseReason? callbackReason = null;
        var toastRef = ToastService.Show(new ToastOptions
        {
            Message = "m",
            Duration = 60000,
            OnClose = reason => callbackReason = reason,
        });
        Dispatcher.UIThread.RunJobs();

        toastRef.Close();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(ToastCloseReason.Manual, callbackReason);
    }

    [AvaloniaFact]
    public async Task Duration_Zero_Toast_Does_Not_Auto_Close()
    {
        ToastTestHelper.ResetService();
        var window = ToastTestHelper.CreateShownWindow();
        ToastService.Initialize(window);

        var toastRef = ToastService.Show("stay", duration: 0);
        Dispatcher.UIThread.RunJobs();

        await Task.Delay(200);
        Dispatcher.UIThread.RunJobs();

        Assert.False(toastRef.IsClosed);
        Assert.Equal(1, ToastService.ActiveToastCount);
    }
}
