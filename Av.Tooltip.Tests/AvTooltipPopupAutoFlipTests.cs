using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Av.Tooltip.Controls;
using Av.Tooltip.Enums;
using Xunit;

namespace Av.Tooltip.Tests;

/// <summary>
/// AvTooltipPopup 自动翻转测试：按窗口内真实可用空间判定实际方位（§13.3）。
/// <para>规格：首选方位放不下而<b>对侧放得下</b>时翻转到对侧（对齐方式保持不变）；
/// 放得下则保持首选；测量条件不满足（无 Target / 目标未挂到窗口 / 自身未测量）时不翻转。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTooltipPopupAutoFlipTests
{
    private const double ViewportWidth = 400;
    private const double ViewportHeight = 300;

    /// <summary>
    /// 构造一个已显示的窗口：宿主按钮按 <paramref name="targetTop"/> 纵向定位（Canvas.Top），
    /// 弹层也挂在窗口里（脱离视觉树时 <c>DesiredSize</c> 恒为 0，对空间判断不可用）。
    /// </summary>
    private static (Window window, Button target, AvTooltipPopup popup) CreateFixture(double targetTop, TooltipPlacement placement)
    {
        var target = new Button { Content = "宿主", Width = 60, Height = 24 };
        var popup = new AvTooltipPopup
        {
            Content = new Border { Width = 120, Height = 30 },
            Target = target,
            Placement = placement,
        };

        var canvas = new Canvas { Width = ViewportWidth, Height = ViewportHeight };
        Canvas.SetTop(target, targetTop);
        canvas.Children.Add(target);
        canvas.Children.Add(popup);

        var window = new Window { Width = ViewportWidth, Height = ViewportHeight, Content = canvas };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, target, popup);
    }

    [AvaloniaFact]
    public void Top_Flips_To_Bottom_When_No_Room_Above()
    {
        var (window, _, popup) = CreateFixture(0, TooltipPlacement.Top); // 贴顶 → 上方无空间
        try
        {
            InvokeCheckAutoFlip(popup);

            Assert.Equal(TooltipPlacement.Bottom, popup.ActualPlacement);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void TopLeft_Flips_To_BottomLeft_Keeping_Alignment()
    {
        var (window, _, popup) = CreateFixture(0, TooltipPlacement.TopLeft);
        try
        {
            InvokeCheckAutoFlip(popup);

            Assert.Equal(TooltipPlacement.BottomLeft, popup.ActualPlacement);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Bottom_Flips_To_Top_When_No_Room_Below()
    {
        var (window, _, popup) = CreateFixture(ViewportHeight - 24, TooltipPlacement.Bottom); // 贴底 → 下方无空间
        try
        {
            InvokeCheckAutoFlip(popup);

            Assert.Equal(TooltipPlacement.Top, popup.ActualPlacement);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Preferred_Placement_Kept_When_There_Is_Room()
    {
        var (window, _, popup) = CreateFixture(120, TooltipPlacement.Top); // 上方留足空间
        try
        {
            InvokeCheckAutoFlip(popup);

            Assert.Equal(TooltipPlacement.Top, popup.ActualPlacement);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void No_Target_Keeps_Preferred_Placement()
    {
        var popup = new AvTooltipPopup { Placement = TooltipPlacement.Left };

        InvokeCheckAutoFlip(popup);

        Assert.Equal(TooltipPlacement.Left, popup.ActualPlacement);
    }

    [Theory]
    [InlineData(TooltipPlacement.Top, TooltipPlacement.Bottom)]
    [InlineData(TooltipPlacement.TopLeft, TooltipPlacement.BottomLeft)]
    [InlineData(TooltipPlacement.TopRight, TooltipPlacement.BottomRight)]
    [InlineData(TooltipPlacement.Bottom, TooltipPlacement.Top)]
    [InlineData(TooltipPlacement.BottomLeft, TooltipPlacement.TopLeft)]
    [InlineData(TooltipPlacement.BottomRight, TooltipPlacement.TopRight)]
    [InlineData(TooltipPlacement.Left, TooltipPlacement.Right)]
    [InlineData(TooltipPlacement.LeftTop, TooltipPlacement.RightTop)]
    [InlineData(TooltipPlacement.LeftBottom, TooltipPlacement.RightBottom)]
    [InlineData(TooltipPlacement.Right, TooltipPlacement.Left)]
    [InlineData(TooltipPlacement.RightTop, TooltipPlacement.LeftTop)]
    [InlineData(TooltipPlacement.RightBottom, TooltipPlacement.LeftBottom)]
    public void Flip_Maps_To_Opposite_Side(TooltipPlacement preferred, TooltipPlacement expected)
    {
        var method = typeof(AvTooltipPopup).GetMethod("Flip", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(method);

        Assert.Equal(expected, method!.Invoke(null, new object[] { preferred }));
    }

    /// <summary>CheckAutoFlip 为 internal（由宿主管理器在弹出后调用），通过反射驱动（与既有测试同款）。</summary>
    private static void InvokeCheckAutoFlip(AvTooltipPopup popup)
    {
        var method = typeof(AvTooltipPopup).GetMethod(
            "CheckAutoFlip", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);
        method!.Invoke(popup, null);
    }
}
