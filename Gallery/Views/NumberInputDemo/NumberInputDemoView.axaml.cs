using Avalonia.Controls;
using Av.NumberInput.Events;
using Av.NumberInput.Enums;

namespace AvGallery.Views.NumberInputDemo;

/// <summary>
/// AvNumberInput 组件演示页 code-behind。
/// <para>演示 ValueChanged 事件订阅 + 非受控计数器场景。</para>
/// </summary>
public partial class NumberInputDemoView : UserControl
{
    public NumberInputDemoView()
    {
        InitializeComponent();
    }

    /// <summary>受控值变更（捕获 OldValue/NewValue/Source 等）。</summary>
    private void OnControlledValueChanged(object? sender, ValueChangedEventArgs e)
    {
        if (DataContext is NumberInputDemoViewModel vm)
        {
            vm.ControlledDisplay =
                $"old={e.OldValue:F1} → new={e.NewValue:F1} | src={e.ChangeSource} | user={e.IsUserInitiated}";
        }
    }

    /// <summary>+10 按钮。</summary>
    private void OnCounterAdd(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (CounterInput is null) return;
        var newVal = CounterInput.Value + 10;
        if (newVal > 99) newVal = 99;
        CounterInput.Value = newVal;
    }

    /// <summary>-5 按钮。</summary>
    private void OnCounterSub(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (CounterInput is null) return;
        var newVal = CounterInput.Value - 5;
        if (newVal < 0) newVal = 0;
        CounterInput.Value = newVal;
    }

    /// <summary>清零按钮。</summary>
    private void OnCounterReset(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (CounterInput is null) return;
        CounterInput.Value = 0;
    }
}
