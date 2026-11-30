using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Design.State;
using Design.Tools;
using Design.ViewModels;

namespace Design.Views.Profile;



public partial class ProfileViewModel : ViewModelBase, IStateful
{
    public string Title => "Profile ¸öÈËÒ³";
    private readonly Design.Services.NavigationService _navigationService;
    [ObservableProperty]
    private string _profileNote = "";
    public ProfileViewModel()
    {
        _navigationService = App.NavigationService;
    }

    public bool IsStatePersistent => true;

    public void SaveState()
    {
        StateHelper.SaveState("ProfileViewModel",  ProfileNote );
    }

    public void LoadState()
    {
        var state = StateHelper.LoadState<string>("ProfileViewModel");
        if (state != null && state != null)
            ProfileNote = state;
    }

    public void ClearState()
    {
        ProfileNote = "";
        StateHelper.SaveState("ProfileViewModel", new { ProfileNote });
    }

    [RelayCommand]
    public void GoBackToSettings()
    {
        _navigationService.GoBackTo("Settings");
    }
    [RelayCommand]
    public void GoBack()
    {
        _navigationService.GoBack();
    }
}
