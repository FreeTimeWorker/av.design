using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AvGallery.Services;
using AvGallery.ViewModels;
using Av.Switch.Enums;

namespace AvGallery.Views.SwitchDemo;

public partial class SwitchDemoViewModel : ViewModelBase
{
    private readonly NavigationService _navigationService;

    public SwitchDemoViewModel(NavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    // 基础用法
    [ObservableProperty] private bool? _basicIsChecked = true;
    [ObservableProperty] private bool? _uncheckedSwitch = false;

    // 尺寸变体
    [ObservableProperty] private bool? _sizeSmIsChecked = true;
    [ObservableProperty] private bool? _sizeMdIsChecked = true;
    [ObservableProperty] private bool? _sizeLgIsChecked = true;

    // 标签位置
    [ObservableProperty] private bool? _labelRightIsChecked = true;
    [ObservableProperty] private bool? _labelLeftIsChecked = true;
    [ObservableProperty] private double _customLabelSpacing = 16;
    [ObservableProperty] private bool? _customSpacingIsChecked = true;

    // 内容槽
    [ObservableProperty] private bool? _onOffLabelIsChecked = true;

    // 加载状态
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private SwitchLoadingState _loadingState = SwitchLoadingState.None;
    [ObservableProperty] private bool? _loadingSwitchIsChecked = true;

    // 错误态
    [ObservableProperty] private bool _hasError;
    [ObservableProperty] private string _errorMessage = "开关状态异常";
    [ObservableProperty] private bool? _errorSwitchIsChecked = false;

    // 禁用态
    [ObservableProperty] private bool? _disabledIsChecked = true;

    // 事件展示
    [ObservableProperty] private string _lastEvent = "（尚未触发）";
    [ObservableProperty] private string _lastOldValue = "-";
    [ObservableProperty] private string _lastNewValue = "-";

    [RelayCommand]
    private void GoBack() => _navigationService.GoBack();

    [RelayCommand]
    private void ToggleLoading() => IsLoading = !IsLoading;

    [RelayCommand]
    private void SetLoadingSuccess()
    {
        LoadingState = SwitchLoadingState.Success;
    }

    [RelayCommand]
    private void SetLoadingError()
    {
        LoadingState = SwitchLoadingState.Error;
    }

    [RelayCommand]
    private void ToggleError()
    {
        HasError = !HasError;
        ErrorMessage = HasError ? "开关状态异常" : "";
    }

    public void UpdateEventLog(string oldValue, string newValue)
    {
        LastOldValue = oldValue;
        LastNewValue = newValue;
        LastEvent = $"IsChecked: {oldValue} → {newValue}";
    }
}