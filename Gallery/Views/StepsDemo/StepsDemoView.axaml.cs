using System;
using Avalonia.Controls;
using Av.Steps.Events;

namespace AvGallery.Views.StepsDemo;

/// <summary>
/// Steps 步骤条 Demo 视图（文档 §15）。
/// 区 8 的 CurrentChanged 事件日志：DataContext 由导航在视图构造后注入，故在 DataContextChanged 时挂钩。
/// </summary>
public partial class StepsDemoView : UserControl
{
    private StepsDemoViewModel? _demoVm;

    public StepsDemoView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        // 导航缓存 VM 实例，重新进入页面会再次赋值 DataContext；先解绑再绑定避免重复订阅
        ControlledSteps.CurrentChanged -= OnControlledStepsCurrentChanged;

        _demoVm = DataContext as StepsDemoViewModel;
        if (_demoVm is not null)
        {
            ControlledSteps.CurrentChanged += OnControlledStepsCurrentChanged;
        }
    }

    private void OnControlledStepsCurrentChanged(object? sender, CurrentChangedEventArgs e)
    {
        _demoVm?.AppendControlledLog($"CurrentChanged: {e.OldValue} → {e.NewValue}");
    }
}
