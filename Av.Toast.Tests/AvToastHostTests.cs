using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Av.Toast.Controls;
using Av.Toast.Enums;
using Av.Toast.Events;
using Xunit;

namespace Av.Toast.Tests;

/// <summary>
/// AvToastHost 属性默认值测试（Av.Toast.md §2.2）。
/// <para>文档默认 Position=Top / MaxCount=5；代码实现为 TopRight / 10 —— 按"文档规格优先"原则断言文档值，失败见报告。</para>
/// </summary>
[Collection("Avalonia")]
public class AvToastHostPropertyDefaultsTests
{
    [AvaloniaFact]
    public void Position_Defaults_To_Top()
    {
        // 文档 §2.2：Position 默认 Top；代码默认 TopRight → 组件与文档不符（预期失败）
        var host = new AvToastHost();
        Assert.Equal(ToastPosition.Top, host.Position);
    }

    [AvaloniaFact]
    public void MaxCount_Defaults_To_Five()
    {
        // 文档 §2.2：MaxCount 默认 5；代码默认 10 → 组件与文档不符（预期失败）
        var host = new AvToastHost();
        Assert.Equal(5, host.MaxCount);
    }

    [AvaloniaFact]
    public void Spacing_Defaults_To_MinusOne()
    {
        var host = new AvToastHost();
        Assert.Equal(-1d, host.Spacing);
    }

    [AvaloniaFact]
    public void OffsetX_Defaults_To_24()
    {
        var host = new AvToastHost();
        Assert.Equal(24d, host.OffsetX);
    }

    [AvaloniaFact]
    public void OffsetY_Defaults_To_24()
    {
        var host = new AvToastHost();
        Assert.Equal(24d, host.OffsetY);
    }

    [AvaloniaFact]
    public void Items_Defaults_To_Empty()
    {
        var host = new AvToastHost();
        Assert.Empty(host.Items);
    }

    [AvaloniaFact]
    public void Empty_PseudoClass_Present_By_Default()
    {
        var host = new AvToastHost();
        Assert.Contains(":empty", host.Classes);
    }
}

/// <summary>
/// AvToastHost 管理行为测试（§13）：Items 增删、MaxCount 挤出、ClearAll、ItemsChanged 事件、:empty 伪类。
/// <para>AddToast/RemoveToast/ClearAll 为 internal，经反射调用。</para>
/// </summary>
[Collection("Avalonia")]
public class AvToastHostManagementTests
{
    [AvaloniaFact]
    public void AddToast_Adds_To_Items_And_Children()
    {
        var host = new AvToastHost();
        var item = new AvToastItem { ToastId = "t1" };

        ToastTestHelper.AddToast(host, item);

        Assert.Single(host.Items);
        Assert.Same(item, host.Items[0]);
        Assert.Same(item, host.Children[0]);
        Assert.DoesNotContain(":empty", host.Classes);
    }

    [AvaloniaFact]
    public void RemoveToast_Removes_And_Closes_Item()
    {
        var host = new AvToastHost();
        var item = new AvToastItem { ToastId = "t1" };
        ToastTestHelper.AddToast(host, item);

        ToastClosedEventArgs? args = null;
        item.Closed += (_, e) => args = e;

        ToastTestHelper.RemoveToast(host, item, ToastCloseReason.Manual);

        Assert.Empty(host.Items);
        Assert.Empty(host.Children);
        Assert.NotNull(args);
        Assert.Equal(ToastCloseReason.Manual, args!.ClosedBy);
    }

    [AvaloniaFact]
    public void RemoveToast_Unknown_Item_Is_NoOp()
    {
        var host = new AvToastHost();
        var item = new AvToastItem { ToastId = "t1" };
        ToastTestHelper.AddToast(host, item);
        var foreign = new AvToastItem { ToastId = "foreign" };

        ToastTestHelper.RemoveToast(host, foreign, ToastCloseReason.Manual);

        Assert.Single(host.Items); // 外部项不在容器中 → 不处理
    }

    [AvaloniaFact]
    public void ClearAll_Closes_All_With_Clear_Reason()
    {
        var host = new AvToastHost();
        var item1 = new AvToastItem { ToastId = "t1" };
        var item2 = new AvToastItem { ToastId = "t2" };
        ToastTestHelper.AddToast(host, item1);
        ToastTestHelper.AddToast(host, item2);

        var reason1 = ToastCloseReason.Timeout;
        item1.Closed += (_, e) => reason1 = e.ClosedBy;
        var reason2 = ToastCloseReason.Timeout;
        item2.Closed += (_, e) => reason2 = e.ClosedBy;

        ToastTestHelper.ClearAll(host);

        Assert.Empty(host.Items);
        Assert.Equal(ToastCloseReason.Clear, reason1);
        Assert.Equal(ToastCloseReason.Clear, reason2);
        Assert.Contains(":empty", host.Classes);
    }

    [AvaloniaFact]
    public void MaxCount_Exceeding_Removes_Oldest_With_Overflow()
    {
        var host = new AvToastHost { MaxCount = 2 };
        var oldest = new AvToastItem { ToastId = "old" };
        var mid = new AvToastItem { ToastId = "mid" };
        var newest = new AvToastItem { ToastId = "new" };

        ToastCloseReason? oldestReason = null;
        oldest.Closed += (_, e) => oldestReason = e.ClosedBy;

        ToastTestHelper.AddToast(host, oldest);
        ToastTestHelper.AddToast(host, mid);
        ToastTestHelper.AddToast(host, newest); // 超出 MaxCount=2 → 挤出最早

        Assert.Equal(2, host.Items.Count);
        Assert.Equal("mid", host.Items[0].ToastId);
        Assert.Equal("new", host.Items[1].ToastId);
        Assert.Equal(ToastCloseReason.Overflow, oldestReason);
    }

    [AvaloniaFact]
    public void MaxCount_Property_Change_Enforces_Immediately()
    {
        var host = new AvToastHost { MaxCount = 10 };
        var item1 = new AvToastItem { ToastId = "a" };
        var item2 = new AvToastItem { ToastId = "b" };
        var item3 = new AvToastItem { ToastId = "c" };
        ToastTestHelper.AddToast(host, item1);
        ToastTestHelper.AddToast(host, item2);
        ToastTestHelper.AddToast(host, item3);
        Assert.Equal(3, host.Items.Count);

        host.MaxCount = 1; // MaxCountProperty.Changed → EnforceMaxCount

        Assert.Single(host.Items);
        Assert.Equal("c", host.Items[0].ToastId);
    }

    [AvaloniaFact]
    public void Item_Close_Removes_From_Host()
    {
        // §13.2 自动清理：通知 Closed 后由 OnToastClosed 从容器移除
        var host = new AvToastHost();
        var item = new AvToastItem { ToastId = "t1" };
        ToastTestHelper.AddToast(host, item);

        ToastTestHelper.CloseItem(item, ToastCloseReason.Timeout);
        Dispatcher.UIThread.RunJobs();

        Assert.Empty(host.Items);
        Assert.Empty(host.Children);
    }

    [AvaloniaFact]
    public void ItemsChanged_Raised_On_Add_And_Remove()
    {
        var host = new AvToastHost();
        var changes = 0;
        host.ItemsChanged += (_, _) => changes++;

        var item = new AvToastItem { ToastId = "t1" };
        ToastTestHelper.AddToast(host, item);
        ToastTestHelper.RemoveToast(host, item, ToastCloseReason.Manual);

        Assert.Equal(2, changes);
    }
}

/// <summary>
/// AvToastHost 六方向定位 Arrange 测试（§11.3 / §13.2）。
/// <para>headless 下 Toast 无模板 → DesiredSize=0，ArrangeOverride 回退 itemWidth=300 / itemHeight=40，
/// 配合显式 host 尺寸可精确断言坐标。</para>
/// </summary>
[Collection("Avalonia")]
public class AvToastHostArrangeTests
{
    private static AvToastHost MountHost(ToastPosition position)
    {
        var host = new AvToastHost
        {
            Position = position,
            Width = 640,
            Height = 480,
        };
        var item = new AvToastItem { ToastId = "t1" };
        ToastTestHelper.AddToast(host, item);

        var window = new Window { Width = 680, Height = 520, Content = host };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return host;
    }

    private static void AssertPosition(ToastPosition position, double expectedX, double expectedY)
    {
        var host = MountHost(position);
        var item = host.Items[0];

        Assert.InRange(item.Bounds.X, expectedX - 2, expectedX + 2);
        Assert.InRange(item.Bounds.Y, expectedY - 2, expectedY + 2);
    }

    [AvaloniaFact]
    public void Top_Centers_Horizontally()
    {
        // x = (640 - 300) / 2 = 170，y = 24
        AssertPosition(ToastPosition.Top, 170, 24);
    }

    [AvaloniaFact]
    public void TopLeft_Pins_To_Left_Edge()
    {
        AssertPosition(ToastPosition.TopLeft, 24, 24);
    }

    [AvaloniaFact]
    public void TopRight_Pins_To_Right_Edge()
    {
        // x = 640 - 300 - 24 = 316
        AssertPosition(ToastPosition.TopRight, 316, 24);
    }

    [AvaloniaFact]
    public void Bottom_Centers_Horizontally_And_Pins_Bottom()
    {
        // x = 170，y = 480 - 24 - 40 = 416
        AssertPosition(ToastPosition.Bottom, 170, 416);
    }

    [AvaloniaFact]
    public void BottomLeft_Pins_Bottom_Left()
    {
        AssertPosition(ToastPosition.BottomLeft, 24, 416);
    }

    [AvaloniaFact]
    public void BottomRight_Pins_Bottom_Right()
    {
        AssertPosition(ToastPosition.BottomRight, 316, 416);
    }

    [AvaloniaFact]
    public void Bottom_Stacking_Grows_Upward()
    {
        var host = new AvToastHost { Position = ToastPosition.Bottom, Width = 640, Height = 480 };
        var first = new AvToastItem { ToastId = "first" };
        var second = new AvToastItem { ToastId = "second" };
        ToastTestHelper.AddToast(host, first);
        ToastTestHelper.AddToast(host, second);

        var window = new Window { Width = 680, Height = 520, Content = host };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        // 底部堆叠：后加入的在更上方（y 更小）。间距默认 12。
        // first: y = 480 - 24 - 40 = 416；second: y = 416 - (40 + 12) = 364
        Assert.InRange(first.Bounds.Y, 414, 418);
        Assert.InRange(second.Bounds.Y, 362, 366);
    }

    [AvaloniaFact]
    public void Spacing_Property_Is_Used_When_Positive()
    {
        var host = new AvToastHost { Position = ToastPosition.Top, Width = 640, Height = 480, Spacing = 20 };
        var first = new AvToastItem { ToastId = "a" };
        var second = new AvToastItem { ToastId = "b" };
        ToastTestHelper.AddToast(host, first);
        ToastTestHelper.AddToast(host, second);

        var window = new Window { Width = 680, Height = 520, Content = host };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        // 顶部堆叠：first.y=24，second.y = 24 + 40 + 20 = 84
        Assert.InRange(first.Bounds.Y, 22, 26);
        Assert.InRange(second.Bounds.Y, 82, 86);
    }
}
