using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Av.Slider.Controls;
using Av.Slider.Events;
using Av.Slider.Enums;

namespace AvGallery.Views.SliderDemo;

/// <summary>
/// AvSlider / AvRangeSlider 组件演示页 code-behind。
/// <para>演示 ValueChanged 事件订阅 + DragStarted/DragCompleted + RangeChanged + 非受控 code-behind 操作。</para>
/// </summary>
public partial class SliderDemoView : UserControl
{
    public SliderDemoView()
    {
        InitializeComponent();
    }

    /// <summary>Slider ValueChanged 事件回调（受控值变更）。</summary>
    private void OnControlledValueChanged(object? sender, SliderValueChangeEventArgs e)
    {
        if (DataContext is SliderDemoViewModel vm)
        {
            vm.ControlledDisplay =
                $"old={e.OldValue:F1} → new={e.NewValue:F1} | src={e.ChangeSource}";
        }
    }

    /// <summary>RangeSlider RangeChanged 事件回调（Lower/Upper 任一变化）。</summary>
    private void OnRangeChanged(object? sender, RangeValueChangeEventArgs e)
    {
        if (DataContext is SliderDemoViewModel vm)
        {
            vm.RangeEventDisplay =
                $"[{e.ChangedThumb}] L:{e.OldLowerValue:F0}→{e.NewLowerValue:F0} | " +
                $"U:{e.OldUpperValue:F0}→{e.NewUpperValue:F0} | src={e.ChangeSource}";
        }
    }

    /// <summary>DragStarted 事件回调（参数为 RoutedEventArgs，从 sender 拿 Value）。</summary>
    private void OnDragStarted(object? sender, RoutedEventArgs e)
    {
        if (sender is AvSlider s)
        {
            UpdateDragLog($"DragStarted @ {s.Value:F1}");
        }
    }

    /// <summary>DragCompleted 事件回调。</summary>
    private void OnDragCompleted(object? sender, RoutedEventArgs e)
    {
        if (sender is AvSlider s)
        {
            UpdateDragLog($"DragCompleted @ {s.Value:F1}");
        }
    }

    private void UpdateDragLog(string msg)
    {
        if (DragLogText is null) return;
        DragLogText.Text = $"{DateTime.Now:HH:mm:ss.fff}  {msg}";
    }

    /// <summary>+10 按钮。</summary>
    private void OnSliderAdd(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (UncontrolledSlider is null) return;
        var newVal = UncontrolledSlider.Value + 10;
        if (newVal > 100) newVal = 100;
        UncontrolledSlider.Value = newVal;
    }

    /// <summary>-10 按钮。</summary>
    private void OnSliderSub(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (UncontrolledSlider is null) return;
        var newVal = UncontrolledSlider.Value - 10;
        if (newVal < 0) newVal = 0;
        UncontrolledSlider.Value = newVal;
    }

    /// <summary>重置按钮。</summary>
    private void OnSliderReset(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (UncontrolledSlider is null) return;
        UncontrolledSlider.Value = 0;
    }
}
