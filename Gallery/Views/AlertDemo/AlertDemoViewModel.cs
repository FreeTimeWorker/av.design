using System;
using Avalonia.Media;
using Av.Alert.Enums;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvGallery.Views.AlertDemo;

/// <summary>
/// Alert / Result 组件 Demo ViewModel（文档 Av.Alert.md §15，共 10 区：Alert 5 区 + Result 5 区，100% 覆盖 11 个公开属性）。
/// 双构造函数：parameterless（设计期）+ Services.NavigationService（运行时注入，参照 StepsDemoViewModel 模式）。
/// </summary>
public partial class AlertDemoViewModel : ObservableObject
{
    private readonly Services.NavigationService? _navigationService;

    public AlertDemoViewModel() { }

    public AlertDemoViewModel(Services.NavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    #region 区 1：基础类型（Type 实时切换，观察颜色过渡动画）

    /// <summary>全部 AlertType 枚举值（区 1 ComboBox 数据源）。</summary>
    public AlertType[] AlertTypes { get; } = Enum.GetValues<AlertType>();

    [ObservableProperty]
    private AlertType _type = AlertType.Info;

    [ObservableProperty]
    private string _typeText = "信息提示";

    partial void OnTypeChanged(AlertType value)
    {
        TypeText = value switch
        {
            AlertType.Success => "操作成功",
            AlertType.Warning => "注意",
            AlertType.Error => "操作失败",
            _ => "信息提示",
        };
    }

    #endregion

    #region 区 3：可关闭与图标（Closable / ShowIcon 开关 + Closed 事件日志 + 重新显示）

    [ObservableProperty]
    private bool _closable = true;

    [ObservableProperty]
    private bool _showIcon = true;

    /// <summary>可关闭提示条显隐（Close() 置 false；「重新显示」按钮置回 true，§17 Q1）。</summary>
    [ObservableProperty]
    private bool _closableAlertVisible = true;

    [ObservableProperty]
    private string _closedLog = "关闭记录：暂无";

    /// <summary>记录 Closed 事件（由视图 code-behind 在 Closed 事件中调用，区 3）。</summary>
    public void AppendClosedLog()
    {
        var time = DateTime.Now.ToString("HH:mm:ss.fff");
        ClosedLog = $"[{time}] 提示已关闭\n" + ClosedLog;
    }

    [RelayCommand]
    private void ReShowClosableAlert()
    {
        ClosableAlertVisible = true;
    }

    #endregion

    #region 区 4：操作区（Action）

    [ObservableProperty]
    private string _actionLog = "操作记录：暂无";

    [RelayCommand]
    private void ShowDetail()
    {
        ActionLog = "· 点击了查看详情\n" + ActionLog;
    }

    [RelayCommand]
    private void Undo()
    {
        ActionLog = "· 点击了撤销\n" + ActionLog;
    }

    #endregion

    #region 区 7：Result 标题与描述（Status 切换联动标题）

    /// <summary>全部 ResultStatus 枚举值（区 7 ComboBox 数据源）。</summary>
    public ResultStatus[] ResultStatuses { get; } = Enum.GetValues<ResultStatus>();

    [ObservableProperty]
    private ResultStatus _resultStatus = ResultStatus.Success;

    [ObservableProperty]
    private string _resultTitle = "支付成功";

    /// <summary>Status 切换联动标题（§15 区 7；状态语义由标题文字承载，§12.1）。</summary>
    partial void OnResultStatusChanged(ResultStatus value)
    {
        ResultTitle = value switch
        {
            ResultStatus.Info => "操作提示",
            ResultStatus.Warning => "注意：存在风险项",
            ResultStatus.Error => "操作失败",
            ResultStatus.NotFound404 => "页面不存在",
            ResultStatus.ServerError500 => "服务器开小差了",
            _ => "支付成功",
        };
    }

    #endregion

    #region 区 8：自定义图标（Icon 几何覆盖默认，颜色仍跟 Status）

    /// <summary>自定义星形几何（区 8 覆盖默认图标用，§15 区 8）。</summary>
    public Geometry StarIcon { get; } = StreamGeometry.Parse(
        "M12,2 L14.9,8.6 L22,9.2 L16.8,13.9 L18.5,21 L12,17.3 L5.5,21 L7.2,13.9 L2,9.2 L9.1,8.6 Z");

    [ObservableProperty]
    private bool _useCustomIcon = true;

    /// <summary>当前生效的自定义图标：开关打开时返回星形几何，关闭时返回 null（Icon=null 恢复 Status 默认，§15 区 8）。</summary>
    public Geometry? CustomIcon => UseCustomIcon ? StarIcon : null;

    partial void OnUseCustomIconChanged(bool value)
    {
        OnPropertyChanged(nameof(CustomIcon));
    }

    #endregion

    #region 区 9：Extra 操作区（按钮组 + RelayCommand 日志）

    [ObservableProperty]
    private string _extraLog = "操作记录：暂无";

    [RelayCommand]
    private void GoHome()
    {
        ExtraLog = "· 点击了返回首页\n" + ExtraLog;
    }

    [RelayCommand]
    private void ViewOrder()
    {
        ExtraLog = "· 点击了查看订单\n" + ExtraLog;
    }

    [RelayCommand]
    private void Retry()
    {
        ExtraLog = "· 点击了重试\n" + ExtraLog;
    }

    [RelayCommand]
    private void GoBack()
    {
        ExtraLog = "· 点击了返回上一页\n" + ExtraLog;
    }

    #endregion
}
