using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Av.Tooltip.Controls;
using Av.Tooltip.Enums;
using Xunit;

namespace Av.Tooltip.Tests;

/// <summary>
/// AvTooltip 附加属性默认值测试。
/// <para>详细规格：<c>Av.Tooltip.md</c> §2.1。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTooltipAttachedDefaultsTests
{
    [AvaloniaFact]
    public void Defaults_Are_Consistent()
    {
        var host = new Button();

        Assert.Null(AvTooltip.GetContent(host));
        Assert.Equal(TooltipPlacement.Top, AvTooltip.GetPlacement(host));
        Assert.Equal(300, AvTooltip.GetShowDelay(host));
        Assert.Equal(100, AvTooltip.GetHideDelay(host));
        Assert.Equal(TooltipTrigger.Hover, AvTooltip.GetTrigger(host));
        Assert.False(AvTooltip.GetIsOpen(host));
        Assert.True(AvTooltip.GetShowArrow(host));
        Assert.Equal(0, AvTooltip.GetHorizontalOffset(host));
        Assert.Equal(0, AvTooltip.GetVerticalOffset(host));
        Assert.Equal(TooltipSize.MD, AvTooltip.GetSize(host));
        Assert.Equal(300, AvTooltip.GetMaxWidth(host));
        Assert.Null(AvTooltip.GetTip(host));
    }
}

/// <summary>
/// AvTooltip 附加属性 Get/Set 访问器测试。
/// </summary>
[Collection("Avalonia")]
public class AvTooltipAttachedSetterTests
{
    [AvaloniaFact]
    public void Content_Set_Get_Roundtrip()
    {
        var host = new Button();
        AvTooltip.SetContent(host, "提示文字");
        Assert.Equal("提示文字", AvTooltip.GetContent(host));

        AvTooltip.SetContent(host, null);
        Assert.Null(AvTooltip.GetContent(host));
    }

    [AvaloniaFact]
    public void Placement_Set_Get_Roundtrip()
    {
        var host = new Button();
        AvTooltip.SetPlacement(host, TooltipPlacement.BottomRight);
        Assert.Equal(TooltipPlacement.BottomRight, AvTooltip.GetPlacement(host));
    }

    [AvaloniaFact]
    public void ShowDelay_And_HideDelay_Set_Get_Roundtrip()
    {
        var host = new Button();
        AvTooltip.SetShowDelay(host, 1000);
        AvTooltip.SetHideDelay(host, 500);
        Assert.Equal(1000, AvTooltip.GetShowDelay(host));
        Assert.Equal(500, AvTooltip.GetHideDelay(host));
    }

    [AvaloniaFact]
    public void Trigger_Set_Get_Roundtrip()
    {
        var host = new Button();
        AvTooltip.SetTrigger(host, TooltipTrigger.Manual);
        Assert.Equal(TooltipTrigger.Manual, AvTooltip.GetTrigger(host));

        AvTooltip.SetTrigger(host, TooltipTrigger.Focus);
        Assert.Equal(TooltipTrigger.Focus, AvTooltip.GetTrigger(host));
    }

    [AvaloniaFact]
    public void IsOpen_Set_Get_Roundtrip()
    {
        var host = new Button();
        AvTooltip.SetIsOpen(host, true);
        Assert.True(AvTooltip.GetIsOpen(host));
        AvTooltip.SetIsOpen(host, false);
        Assert.False(AvTooltip.GetIsOpen(host));
    }

    [AvaloniaFact]
    public void ShowArrow_Set_Get_Roundtrip()
    {
        var host = new Button();
        AvTooltip.SetShowArrow(host, false);
        Assert.False(AvTooltip.GetShowArrow(host));
    }

    [AvaloniaFact]
    public void Offsets_Set_Get_Roundtrip()
    {
        var host = new Button();
        AvTooltip.SetHorizontalOffset(host, 12.5);
        AvTooltip.SetVerticalOffset(host, -6.5);
        Assert.Equal(12.5, AvTooltip.GetHorizontalOffset(host));
        Assert.Equal(-6.5, AvTooltip.GetVerticalOffset(host));
    }

    [AvaloniaFact]
    public void Size_Set_Get_Roundtrip()
    {
        var host = new Button();
        AvTooltip.SetSize(host, TooltipSize.LG);
        Assert.Equal(TooltipSize.LG, AvTooltip.GetSize(host));
    }

    [AvaloniaFact]
    public void MaxWidth_Set_Get_Roundtrip()
    {
        var host = new Button();
        AvTooltip.SetMaxWidth(host, 480);
        Assert.Equal(480, AvTooltip.GetMaxWidth(host));
    }

    [AvaloniaFact]
    public void Tip_Alias_Is_Independent_From_Content()
    {
        var host = new Button();
        AvTooltip.SetTip(host, "tip内容");
        Assert.Equal("tip内容", AvTooltip.GetTip(host));
        Assert.Null(AvTooltip.GetContent(host)); // Content 与 Tip 是独立附加属性

        AvTooltip.SetContent(host, "content内容");
        Assert.Equal("content内容", AvTooltip.GetContent(host));
        Assert.Equal("tip内容", AvTooltip.GetTip(host));
    }

    [AvaloniaFact]
    public void Multiple_Hosts_Are_Independent()
    {
        var hostA = new Button();
        var hostB = new Button();

        AvTooltip.SetContent(hostA, "A");
        AvTooltip.SetPlacement(hostA, TooltipPlacement.Right);
        AvTooltip.SetContent(hostB, "B");

        Assert.Equal("A", AvTooltip.GetContent(hostA));
        Assert.Equal(TooltipPlacement.Right, AvTooltip.GetPlacement(hostA));
        Assert.Equal("B", AvTooltip.GetContent(hostB));
        Assert.Equal(TooltipPlacement.Top, AvTooltip.GetPlacement(hostB));
    }

    [AvaloniaFact]
    public void Setting_Content_To_Null_Is_Safe()
    {
        var host = new Button();
        AvTooltip.SetContent(host, "内容");
        AvTooltip.SetContent(host, null); // 应触发 Hide + Detach，不抛异常
        Assert.Null(AvTooltip.GetContent(host));
    }
}

/// <summary>
/// AvTooltip Manual 触发模式测试（IsOpen 附加属性外部控制）。
/// <para>详细规格：<c>Av.Tooltip.md</c> §12.3。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTooltipManualModeTests
{
    private static (Window window, Button host) CreateHost()
    {
        var host = new Button { Content = "宿主" };
        var window = new Window { Content = host };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, host);
    }

    [AvaloniaFact]
    public void IsOpen_True_Shows_And_False_Hides_In_Manual_Mode()
    {
        var (window, host) = CreateHost();
        try
        {
            AvTooltip.SetContent(host, "提示");
            AvTooltip.SetTrigger(host, TooltipTrigger.Manual);

            AvTooltip.SetIsOpen(host, true);
            Dispatcher.UIThread.RunJobs();
            Assert.True(AvTooltip.GetIsOpen(host));

            AvTooltip.SetIsOpen(host, false);
            Dispatcher.UIThread.RunJobs();
            Assert.False(AvTooltip.GetIsOpen(host));
        }
        finally
        {
            window.Close();
        }
    }
}

/// <summary>
/// AvTooltip Hover 触发模式测试（ShowDelay/HideDelay=0 时立即显示/隐藏）。
/// <para>详细规格：<c>Av.Tooltip.md</c> §12.1 / §12.4。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTooltipHoverModeTests
{
    private static readonly IPointer SharedPointer = new Pointer(1, PointerType.Mouse, isPrimary: true);

    private static (Window window, Button host) CreateHost()
    {
        var host = new Button { Content = "宿主" };
        var window = new Window { Content = host };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, host);
    }

    private static void RaisePointerEntered(Button host, Visual rootVisual)
    {
        var args = new PointerEventArgs(
            InputElement.PointerEnteredEvent,
            host, SharedPointer, rootVisual,
            new Point(1, 1), 0,
            new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other),
            KeyModifiers.None);
        host.RaiseEvent(args);
    }

    private static void RaisePointerExited(Button host, Visual rootVisual)
    {
        var args = new PointerEventArgs(
            InputElement.PointerExitedEvent,
            host, SharedPointer, rootVisual,
            new Point(1, 1), 0,
            new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other),
            KeyModifiers.None);
        host.RaiseEvent(args);
    }

    [AvaloniaFact]
    public void PointerEntered_Shows_And_PointerExited_Hides_With_Zero_Delay()
    {
        var (window, host) = CreateHost();
        try
        {
            AvTooltip.SetContent(host, "提示");
            AvTooltip.SetShowDelay(host, 0);
            AvTooltip.SetHideDelay(host, 0);

            RaisePointerEntered(host, window);
            Dispatcher.UIThread.RunJobs();
            Assert.True(AvTooltip.GetIsOpen(host));

            RaisePointerExited(host, window);
            Dispatcher.UIThread.RunJobs();
            Assert.False(AvTooltip.GetIsOpen(host));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void PointerEntered_Without_Content_Does_Not_Show()
    {
        var (window, host) = CreateHost();
        try
        {
            AvTooltip.SetShowDelay(host, 0);

            RaisePointerEntered(host, window);
            Dispatcher.UIThread.RunJobs();

            Assert.False(AvTooltip.GetIsOpen(host));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Pending_Show_Delay_Changed_To_Zero_Shows_Immediately()
    {
        var (window, host) = CreateHost();
        try
        {
            AvTooltip.SetContent(host, "提示");
            AvTooltip.SetShowDelay(host, 5000);

            RaisePointerEntered(host, window);
            Dispatcher.UIThread.RunJobs();
            Assert.False(AvTooltip.GetIsOpen(host)); // 还在等 5 秒

            AvTooltip.SetShowDelay(host, 0); // 待发计时器按新延迟重排 → 立即显示
            Dispatcher.UIThread.RunJobs();

            Assert.True(AvTooltip.GetIsOpen(host));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Pending_Hide_Delay_Changed_To_Zero_Hides_Immediately()
    {
        var (window, host) = CreateHost();
        try
        {
            AvTooltip.SetContent(host, "提示");
            AvTooltip.SetShowDelay(host, 0);
            AvTooltip.SetHideDelay(host, 5000);

            RaisePointerEntered(host, window);
            Dispatcher.UIThread.RunJobs();
            Assert.True(AvTooltip.GetIsOpen(host));

            RaisePointerExited(host, window);
            Dispatcher.UIThread.RunJobs();
            Assert.True(AvTooltip.GetIsOpen(host)); // 还在等 5 秒

            AvTooltip.SetHideDelay(host, 0); // 待发计时器按新延迟重排 → 立即隐藏
            Dispatcher.UIThread.RunJobs();

            Assert.False(AvTooltip.GetIsOpen(host));
        }
        finally
        {
            window.Close();
        }
    }
}

/// <summary>
/// AvTooltip Focus 触发模式测试（宿主获得/失去焦点即时显示/隐藏）。
/// <para>详细规格：<c>Av.Tooltip.md</c> §12.2。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTooltipFocusModeTests
{
    private static (Window window, Button host) CreateHost()
    {
        var host = new Button { Content = "宿主" };
        var window = new Window { Content = host };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, host);
    }

    [AvaloniaFact]
    public void GotFocus_Shows_And_LostFocus_Hides()
    {
        var (window, host) = CreateHost();
        try
        {
            AvTooltip.SetContent(host, "提示");
            AvTooltip.SetTrigger(host, TooltipTrigger.Focus);

            host.RaiseEvent(new FocusChangedEventArgs(InputElement.GotFocusEvent) { Source = host });
            Dispatcher.UIThread.RunJobs();
            Assert.True(AvTooltip.GetIsOpen(host));

            host.RaiseEvent(new FocusChangedEventArgs(InputElement.LostFocusEvent) { Source = host });
            Dispatcher.UIThread.RunJobs();
            Assert.False(AvTooltip.GetIsOpen(host));
        }
        finally
        {
            window.Close();
        }
    }
}

/// <summary>
/// AvTooltip 枚举基础测试（纯逻辑，无 UI 依赖）。
/// </summary>
public class AvTooltipEnumTests
{
    [Fact]
    public void TooltipPlacement_Has_12_Members()
    {
        Assert.Equal(12, System.Enum.GetValues<TooltipPlacement>().Length);
    }

    [Fact]
    public void TooltipSize_Has_3_Members()
    {
        Assert.Equal(3, System.Enum.GetValues<TooltipSize>().Length);
        Assert.Contains(TooltipSize.SM, System.Enum.GetValues<TooltipSize>());
        Assert.Contains(TooltipSize.MD, System.Enum.GetValues<TooltipSize>());
        Assert.Contains(TooltipSize.LG, System.Enum.GetValues<TooltipSize>());
    }

    [Fact]
    public void TooltipTrigger_Has_3_Members()
    {
        Assert.Equal(3, System.Enum.GetValues<TooltipTrigger>().Length);
        Assert.Contains(TooltipTrigger.Hover, System.Enum.GetValues<TooltipTrigger>());
        Assert.Contains(TooltipTrigger.Focus, System.Enum.GetValues<TooltipTrigger>());
        Assert.Contains(TooltipTrigger.Manual, System.Enum.GetValues<TooltipTrigger>());
    }
}
