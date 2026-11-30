using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Design.State;
using Design.ViewModels;
using Design.Tools;

namespace Design.Views.SubPage;

public partial class SubPageViewModel : ViewModelBase, IStateful
{
    public string Title => "SubPage 子级页面";
    public string RouteType => "当前为设置子级页面：Settings/SubPage";
    private readonly Design.Services.NavigationService _navigationService;
    [ObservableProperty]
    private string _subPageNote = "";
    public SubPageViewModel()
    {
        _navigationService = App.NavigationService;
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

    public bool IsStatePersistent => true;

    public void SaveState()
    {
        StateHelper.SaveState("SubPageViewModel", SubPageNote);
    }

    public void LoadState()
    {
        var state = StateHelper.LoadState<string>("SubPageViewModel");
        if (state != null && state != null)
            SubPageNote = state;
    }

    public void ClearState()
    {
        SubPageNote = "";
        StateHelper.SaveState("SubPageViewModel", new { SubPageNote });
    }
}
