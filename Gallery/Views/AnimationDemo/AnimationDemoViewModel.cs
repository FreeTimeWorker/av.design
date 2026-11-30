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
    private string _animationStatus = "��ӭʹ�ö�����ʾҳ��";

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
        AnimationStatus = "��������������...";
    }

    [RelayCommand]
    public void StartTransformAnimation()
    {
        IsAnimationRunning = true;
        AnimationStatus = "�任����������...";
    }

    [RelayCommand]
    public void StartColorAnimation()
    {
        IsAnimationRunning = true;
        AnimationStatus = "��ɫ����������...";
    }

    [RelayCommand]
    public void StopAllAnimations()
    {
        IsAnimationRunning = false;
        AnimationStatus = "���ж�����ֹͣ";
    }
}