using CommunityToolkit.Mvvm.Input;
using Design.Services;
using Design.ViewModels;

namespace Design.Views.FontTest;

public partial class FontTestViewModel : ViewModelBase
{
    private readonly NavigationService _navigationService;

    public FontTestViewModel(NavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    [RelayCommand]
    public void GoBack()
    {
        _navigationService.GoBack();
    }
}
