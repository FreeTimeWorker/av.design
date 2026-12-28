using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AvGallery.Services;
using AvGallery.ViewModels;

namespace AvGallery.Views.AnimationDemo;

public partial class AnimationDemoViewModel : ViewModelBase
{
    private readonly NavigationService _navigationService;

    [ObservableProperty]
    private bool _isAnimationRunning = false;

    [ObservableProperty]
    private string _animationStatus = "欢迎使用动画演示页面";

    public AnimationDemoViewModel()
    {
        _navigationService = App.NavigationService;
    }

    public AnimationDemoViewModel(NavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    [RelayCommand]
    public void GoBack()
    {
        _navigationService?.GoBack();
    }

    [RelayCommand]
    public void StartBasicAnimation()
    {
        IsAnimationRunning = true;
        AnimationStatus = "基础动画运行中...";
    }

    [RelayCommand]
    public void StartTransformAnimation()
    {
        IsAnimationRunning = true;
        AnimationStatus = "变换动画运行中...";
    }

    [RelayCommand]
    public void StartColorAnimation()
    {
        IsAnimationRunning = true;
        AnimationStatus = "颜色动画运行中...";
    }

    [RelayCommand]
    public void StopAllAnimations()
    {
        IsAnimationRunning = false;
        AnimationStatus = "所有动画已停止";
    }
}