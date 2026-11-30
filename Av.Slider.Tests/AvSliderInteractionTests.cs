using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Slider.Controls;
using Av.Slider.Enums;
using Av.Slider.Events;
using Xunit;

namespace Av.Slider.Tests;

/// <summary>
/// AvSlider 工具方法测试：Clamp / SnapToAllowed（Step 对齐 + Snap-to-Tick）+ Thumb.DragDelta 交互。
/// <para>详细规格参见 <c>Av.Slider.md</c> §10（验证管道：Clamp → Snap-to-Tick → Step）。</para>
/// </summary>
[Collection("Avalonia")]
public class AvSliderInteractionTests
{
    #region Clamp 工具

    [Fact]
    public void Clamp_Clamps_Below_Min()
    {
        var s = new AvSlider { Min = 10d, Max = 100d };
        Assert.Equal(10d, s.Clamp(5d));
    }

    [Fact]
    public void Clamp_Clamps_Above_Max()
    {
        var s = new AvSlider { Min = 0d, Max = 100d };
        Assert.Equal(100d, s.Clamp(150d));
    }

    [Fact]
    public void Clamp_Passes_Through_When_In_Range()
    {
        var s = new AvSlider { Min = 0d, Max = 100d };
        Assert.Equal(50d, s.Clamp(50d));
    }

    [Fact]
    public void Clamp_Works_With_Default_Bounds()
    {
        var s = new AvSlider();
        Assert.Equal(42d, s.Clamp(42d));
        Assert.Equal(0d, s.Clamp(-999d));
        Assert.Equal(100d, s.Clamp(999d));
    }

    [Fact]
    public void Clamp_Respects_Boundary_Inclusive()
    {
        var s = new AvSlider { Min = 0d, Max = 100d };
        Assert.Equal(0d, s.Clamp(0d));
        Assert.Equal(100d, s.Clamp(100d));
    }

    #endregion

    #region SnapToAllowed — Step 对齐

    [Fact]
    public void SnapToAllowed_Aligns_To_Step()
    {
        var s = new AvSlider { Min = 0d, Max = 100d, Step = 5d };
        Assert.Equal(25d, s.SnapToAllowed(23d));
        Assert.Equal(25d, s.SnapToAllowed(27d));
        Assert.Equal(0d, s.SnapToAllowed(2d));
    }

    [Fact]
    public void SnapToAllowed_Handles_Negative_Step_Origin()
    {
        var s = new AvSlider { Min = -10d, Max = 10d, Step = 2d };
        Assert.Equal(2d, s.SnapToAllowed(1d));
        Assert.Equal(-2d, s.SnapToAllowed(-1d));
    }

    [Fact]
    public void SnapToAllowed_Defaults_To_Step_One()
    {
        var s = new AvSlider { Min = 0d, Max = 100d };
        Assert.Equal(42d, s.SnapToAllowed(42.3d));
    }

    [Fact]
    public void SnapToAllowed_Clamps_After_Snap()
    {
        var s = new AvSlider { Min = 0d, Max = 10d, Step = 5d };
        Assert.Equal(10d, s.SnapToAllowed(13d));  // snap 到 15 → clamp 到 10
    }

    #endregion

    #region SnapToAllowed — Snap-to-Tick (TickFrequency)

    [Fact]
    public void SnapToAllowed_Snaps_To_TickFrequency()
    {
        var s = new AvSlider { Min = 0d, Max = 100d, TickFrequency = 10d, IsSnapToTick = true };
        Assert.Equal(20d, s.SnapToAllowed(23d));
        Assert.Equal(30d, s.SnapToAllowed(27d));
    }

    [Fact]
    public void SnapToAllowed_Snaps_To_Explicit_Ticks_When_Provided()
    {
        var s = new AvSlider
        {
            Min = 0d,
            Max = 100d,
            Ticks = new[] { 0d, 25d, 50d, 75d, 100d },
            IsSnapToTick = true,
        };
        Assert.Equal(25d, s.SnapToAllowed(24d));
        Assert.Equal(50d, s.SnapToAllowed(48d));
        Assert.Equal(75d, s.SnapToAllowed(73d));
    }

    [Fact]
    public void SnapToAllowed_Ticks_Override_TickFrequency()
    {
        var s = new AvSlider
        {
            Min = 0d,
            Max = 100d,
            TickFrequency = 10d,
            Ticks = new[] { 0d, 50d, 100d },
            IsSnapToTick = true,
        };
        // 显式 Ticks 优先 → 33 应 snap 到 50
        Assert.Equal(50d, s.SnapToAllowed(33d));
    }

    [Fact]
    public void SnapToAllowed_Ignores_Snap_To_Tick_When_Disabled()
    {
        var s = new AvSlider { Min = 0d, Max = 100d, TickFrequency = 10d, IsSnapToTick = false };
        // 未启用 Snap-to-Tick → 仅 Step 对齐
        Assert.Equal(23d, s.SnapToAllowed(23d));
    }

    #endregion

    #region 端到端 — Value 赋值走 Snap 管道

    [Fact]
    public void Setting_Value_Respects_Clamp_And_Step()
    {
        var s = new AvSlider { Min = 0d, Max = 100d, Step = 5d };
        s.Value = 23d;  // 应被 snap 到 25
        Assert.Equal(25d, s.Value);
    }

    [Fact]
    public void Setting_Value_Above_Max_Clamps()
    {
        var s = new AvSlider { Min = 0d, Max = 50d, Step = 5d };
        s.Value = 100d;
        Assert.Equal(50d, s.Value);
    }

    [Fact]
    public void Setting_Value_Below_Min_Clamps()
    {
        var s = new AvSlider { Min = 10d, Max = 100d, Step = 5d };
        s.Value = -100d;
        Assert.Equal(10d, s.Value);
    }

    #endregion

    #region Thumb.DragDelta 端到端 (headless)

    /// <summary>建一个 AvSlider 实例并通过 Window.Show() 触发完整模板应用,返回 slider + 关键 PART。</summary>
    private static (Window window, AvSlider slider, Thumb thumb, Canvas panel) MountHorizontal(
        double width = 200, double height = 40,
        SliderSize size = SliderSize.MD,
        double min = 0d, double max = 100d)
    {
        var slider = new AvSlider
        {
            Width = width,
            Height = height,
            Size = size,
            Min = min,
            Max = max,
            Step = 1d,
        };
        var window = new Window
        {
            Width = width + 20,
            Height = height + 20,
            Content = slider,
        };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var allDescendants = slider.GetVisualDescendants().ToList();
        var allTypes = string.Join(",", allDescendants.Select(d => d.GetType().Name));
        var allNames = string.Join(",", allDescendants.Select(d => (d as Control)?.Name ?? "<null>"));
        var hasTemplate = slider.Template != null;

        var thumb = allDescendants.OfType<Thumb>().FirstOrDefault(t => t.Name == "PART_Thumb");
        if (thumb == null)
        {
            throw new System.InvalidOperationException(
                $"PART_Thumb not found. Template={hasTemplate}, descendantsCount={allDescendants.Count}, " +
                $"types=[{allTypes}], names=[{allNames}]");
        }
        var panel = allDescendants.OfType<Canvas>().FirstOrDefault(c => c.Name == "PART_TrackPanel");
        if (panel == null)
        {
            throw new System.InvalidOperationException(
                $"PART_TrackPanel not found. types=[{allTypes}], names=[{allNames}]");
        }
        return (window, slider, thumb, panel);
    }

    private static VectorEventArgs MakeDragDelta(double dx, double dy)
    {
        return new VectorEventArgs { Vector = new Vector(dx, dy) };
    }

    [AvaloniaFact]
    public void DragDelta_Horizontal_Changes_Value()
    {
        var (_, slider, thumb, panel) = MountHorizontal();
        var startValue = slider.Value;
        Assert.Equal(0d, startValue);

        // 水平 Slider:trackW 实际约 188 (Border 模板 12px margin 后),thumbD=18,usable ≈ 170
        // 右拖 +50px → 新 ratio ≈ 50/170 ≈ 0.294 → Value ≈ 29 (snap)
        thumb.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragDeltaEvent, Vector = new Vector(50, 0) });
        Dispatcher.UIThread.RunJobs();

        Assert.InRange(slider.Value, 27d, 31d);
        // Thumb 应当被定位到 ratio * (trackW - thumbD) 处(留 5px 宽限，因为布局可能有细微差异)
        var expectedX = (slider.Value / 100d) * (panel.Bounds.Width - 18d);
        Assert.InRange(Canvas.GetLeft(thumb), expectedX - 5, expectedX + 5);
    }

    [AvaloniaFact]
    public void DragDelta_Vertical_Y_Negative_Increases_Value()
    {
        var slider = new AvSlider
        {
            Width = 40,
            Height = 200,
            Orientation = SliderOrientation.Vertical,
            Min = 0d,
            Max = 100d,
            Step = 1d,
        };
        var window = new Window
        {
            Width = 60,
            Height = 220,
            Content = slider,
        };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var allDescendants = slider.GetVisualDescendants().ToList();
        var thumb = allDescendants.OfType<Thumb>().FirstOrDefault(t => t.Name == "PART_Thumb");
        if (thumb == null)
        {
            var allTypes = string.Join(",", allDescendants.Select(d => d.GetType().Name));
            var allNames = string.Join(",", allDescendants.Select(d => (d as Control)?.Name ?? "<null>"));
            throw new System.InvalidOperationException(
                $"PART_Thumb not found (vertical). Template={slider.Template != null}, " +
                $"descendantsCount={allDescendants.Count}, types=[{allTypes}], names=[{allNames}]");
        }

        // 垂直 Slider:Y 向上(负)→ Value 增加
        thumb.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragDeltaEvent, Vector = new Vector(0, -50) });
        Dispatcher.UIThread.RunJobs();

        Assert.True(slider.Value > 0d, $"Vertical drag did not change value, got {slider.Value}");
        Assert.InRange(slider.Value, 20d, 40d);
    }

    [AvaloniaFact]
    public void DragDelta_Respects_Clamp()
    {
        var (_, slider, thumb, _) = MountHorizontal();
        // 拖得超大 → Value 应被 clamp 到 Max=100
        thumb.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragDeltaEvent, Vector = new Vector(9999, 0) });
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(100d, slider.Value);

        // 再向左拖超大 → Value 应被 clamp 到 Min=0
        thumb.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragDeltaEvent, Vector = new Vector(-9999, 0) });
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0d, slider.Value);
    }

    #endregion
}
