using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvGallery.Views.SkeletonDemo;

public partial class SkeletonDemoViewModel : ObservableObject
{
    private readonly Services.NavigationService? _navigationService;

    public SkeletonDemoViewModel() { }

    public SkeletonDemoViewModel(Services.NavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    [ObservableProperty]
    private bool _isLoading = true;

    [ObservableProperty]
    private bool _isAnimated = true;
}
