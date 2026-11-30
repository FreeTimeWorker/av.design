using System.Windows.Input;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AvGallery.Services;
using AvGallery.ViewModels;

namespace AvGallery.Views.TooltipDemo;

public partial class TooltipDemoViewModel : ViewModelBase
{
    private readonly NavigationService _navigationService;

    [ObservableProperty]
    private bool _isManualOpen;

    [ObservableProperty]
    private bool _isDarkTheme;

    public TooltipDemoViewModel(NavigationService navigationService)
    {
        _navigationService = navigationService;
        _isDarkTheme = Application.Current?.ActualThemeVariant == ThemeVariant.Dark;
    }

    [RelayCommand]
    private void ToggleManual()
    {
        IsManualOpen = !IsManualOpen;
    }

    [RelayCommand]
    private void ToggleTheme()
    {
        if (Application.Current is null) return;

        IsDarkTheme = !IsDarkTheme;
        Application.Current.RequestedThemeVariant = IsDarkTheme ? ThemeVariant.Dark : ThemeVariant.Light;
    }
}
