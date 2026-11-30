using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Av.Progress.Enums;

namespace AvGallery.Views.ProgressDemo;

public partial class ProgressDemoViewModel : ObservableObject
{
    private readonly Services.NavigationService? _navigationService;

    public ProgressDemoViewModel() { }

    public ProgressDemoViewModel(Services.NavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    [ObservableProperty]
    private double _lineValue = 30;

    [ObservableProperty]
    private double _circleValue = 75;

    [ObservableProperty]
    private double _statusValue = 50;

    [ObservableProperty]
    private ProgressStatus _currentStatus = ProgressStatus.Active;

    [ObservableProperty]
    private double _dynamicValue;

    [ObservableProperty]
    private bool _isRunning;

    public string ToggleButtonText => IsRunning ? "停止" : "启动";

    partial void OnIsRunningChanged(bool value)
    {
        OnPropertyChanged(nameof(ToggleButtonText));
    }

    #region 区 1：基础用法

    [RelayCommand]
    private void IncreaseLine()
    {
        LineValue = System.Math.Min(100, LineValue + 10);
    }

    [RelayCommand]
    private void DecreaseLine()
    {
        LineValue = System.Math.Max(0, LineValue - 10);
    }

    #endregion

    #region 区 2：圆形进度条

    [RelayCommand]
    private void IncreaseCircle()
    {
        CircleValue = System.Math.Min(100, CircleValue + 10);
    }

    [RelayCommand]
    private void DecreaseCircle()
    {
        CircleValue = System.Math.Max(0, CircleValue - 10);
    }

    #endregion

    #region 区 3：状态

    [RelayCommand]
    private void SetStatusActive()
    {
        CurrentStatus = ProgressStatus.Active;
    }

    [RelayCommand]
    private void SetStatusSuccess()
    {
        CurrentStatus = ProgressStatus.Success;
        StatusValue = 100;
    }

    [RelayCommand]
    private void SetStatusWarning()
    {
        CurrentStatus = ProgressStatus.Warning;
        StatusValue = 60;
    }

    [RelayCommand]
    private void SetStatusError()
    {
        CurrentStatus = ProgressStatus.Error;
        StatusValue = 30;
    }

    #endregion

    #region 区 4：动态进度

    [RelayCommand]
    private async Task ToggleDynamic()
    {
        if (IsRunning)
        {
            IsRunning = false;
            return;
        }

        IsRunning = true;
        DynamicValue = 0;

        while (IsRunning && DynamicValue < 100)
        {
            await Task.Delay(100);
            DynamicValue = System.Math.Min(100, DynamicValue + 2);
        }

        IsRunning = false;
    }

    #endregion
}
