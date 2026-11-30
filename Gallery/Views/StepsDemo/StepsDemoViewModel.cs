using System;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Av.Steps.Enums;
using Av.Steps.Models;

namespace AvGallery.Views.StepsDemo;

/// <summary>
/// Steps 演示用业务对象（区 6 ItemsSource 模式，§15）。
/// </summary>
public class OrderStep
{
    public string? Name { get; set; }
    public string? Detail { get; set; }
}

/// <summary>
/// Steps 步骤条 Demo ViewModel（文档 §15，共 10 区）。
/// 双构造函数：parameterless（设计期）+ Services.NavigationService（运行时注入，参照 SkeletonDemoViewModel 模式）。
/// </summary>
public partial class StepsDemoViewModel : ObservableObject
{
    private readonly Services.NavigationService? _navigationService;

    public StepsDemoViewModel() { }

    public StepsDemoViewModel(Services.NavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    #region 区 1：基础横向（受控 Current）

    [ObservableProperty]
    private int _current;

    [ObservableProperty]
    private string _currentText = "Current = 0";

    partial void OnCurrentChanged(int value)
    {
        CurrentText = $"Current = {value}";
    }

    [RelayCommand]
    private void Previous()
    {
        Current = Math.Max(0, Current - 1);
    }

    [RelayCommand]
    private void Next()
    {
        Current = Math.Min(3, Current + 1);
    }

    #endregion

    #region 区 4：Navigation 变体（可点击跳转）

    [ObservableProperty]
    private int _navigationCurrent;

    /// <summary>点击 Navigation 分段跳转：命令参数 = 被点击步的 StepItem（含推导后的 Index）。</summary>
    [RelayCommand]
    private void JumpTo(StepItem item)
    {
        NavigationCurrent = item.Index;
    }

    #endregion

    #region 区 5：错误状态（Status 联动 Current=2）

    [ObservableProperty]
    private bool _isError;

    [ObservableProperty]
    private StepsStatus _status = StepsStatus.Process;

    partial void OnIsErrorChanged(bool value)
    {
        // Status=Error 只作用于当前步（文档 §16 Q1）
        Status = value ? StepsStatus.Error : StepsStatus.Process;
    }

    #endregion

    #region 区 6：可点击跳转 + 命令（ItemsSource 模式，日志记录 Index/Data）

    public ObservableCollection<OrderStep> OrderSteps { get; } = new()
    {
        new() { Name = "下单", Detail = "提交订单并生成订单号" },
        new() { Name = "支付", Detail = "完成在线支付" },
        new() { Name = "发货", Detail = "仓库打包并发出" },
        new() { Name = "完成", Detail = "确认收货，订单完成" },
    };

    [ObservableProperty]
    private string _clickLog = "点击步骤后在此显示日志…";

    /// <summary>StepCommand 参数为 StepItem，其 Data 即 ItemsSource 模式下的原始业务对象（§4.2 / §16 Q2）。</summary>
    [RelayCommand]
    private void LogStep(StepItem item)
    {
        var data = item.Data as OrderStep;
        ClickLog = $"Index={item.Index}，Data={data?.Name}（{data?.Detail}）";
    }

    #endregion

    #region 区 8：受控 Current（双向绑定 + CurrentChanged 事件日志）

    [ObservableProperty]
    private int _controlledCurrent;

    [ObservableProperty]
    private string _controlledLog = "CurrentChanged 事件日志：\n（点击步骤或按钮驱动）";

    public void AppendControlledLog(string message)
    {
        ControlledLog += message + "\n";
    }

    [RelayCommand]
    private void ControlledPrevious()
    {
        ControlledCurrent = Math.Max(0, ControlledCurrent - 1);
    }

    [RelayCommand]
    private void ControlledNext()
    {
        ControlledCurrent = Math.Min(3, ControlledCurrent + 1);
    }

    #endregion
}
