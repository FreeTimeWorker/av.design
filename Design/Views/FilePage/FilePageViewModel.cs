using Avalonia.Controls;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Design.RouteConfig;
using Design.Services;
using Design.ViewModels;
using System.Threading.Tasks;

namespace Design.Views.FilePage;

public partial class FilePageViewModel : ViewModelBase
{
    public Window? Window { get; set; }
    private readonly NavigationService _navigationService;

    public FilePageViewModel()
    {
        _navigationService = App.NavigationService;

    }
    [ObservableProperty]
    private string? _selectedFileName;
    [RelayCommand]
    public async Task OpenFile()
    {
        if (Window == null) return;
        var options = new FilePickerOpenOptions
        {
            AllowMultiple = false
        };
        var result = await Window.StorageProvider.OpenFilePickerAsync(options);
        if (result != null && result.Count > 0)
        {
            SelectedFileName = result[0].Path.LocalPath;
        }
    }
    [RelayCommand]
    public void GoToFontTest()
    {
        _navigationService.NavigateTo("FontTest");
    }

    [RelayCommand]
    public void GoToSettingsProfile()
    {
        _navigationService.NavigateTo("Settings/Profile",true);
    }

    [RelayCommand]
    public void GoToSettingsSubPage()
    {
        _navigationService.NavigateTo("Settings/SubPage", true);
    }

    [RelayCommand]
    public void GoToSettings()
    {
        _navigationService.NavigateTo("Settings");
    }

    [RelayCommand]
    public void GoToDataCenter()
    {
        _navigationService.NavigateTo("DataCenter");
    }
    [RelayCommand]
    public void GoToDataCenterTable()
    {
        _navigationService.NavigateTo("DataCenter/TablePage");
    }
    [RelayCommand]
    public void GoToDataCenterTreeTest()
    {
        _navigationService.NavigateTo("DataCenter/TreeTestPage");
    }
    [RelayCommand]
    public void GoToDataCenterEmpty()
    {
        _navigationService.NavigateTo("DataCenter/EmptyPage");
    }
    
    [RelayCommand]
    public void GoToSelectDemo()
    {
        _navigationService.NavigateTo("SelectDemo");
    }

    [RelayCommand]
    public void GoToDataGridCommand()
    {
        _navigationService.NavigateTo(Routes.DataGridDemo);
    }
    
    [RelayCommand]
    public void GoToThemeDemo()
    {
        _navigationService.NavigateTo(Routes.ThemeDemo);
    }
    
    [RelayCommand]
    public void GoToTextBoxDemo()
    {
        _navigationService.NavigateTo(Routes.TextBoxDemo);
    }
    
    [RelayCommand]
    public void GoToAnimationDemo()
    {
        _navigationService.NavigateTo(Routes.AnimationDemo);
    }
    
    [RelayCommand]
    public void GoToFormDemo()
    {
        _navigationService.NavigateTo(Routes.FormDemo);
    }
    
    [RelayCommand]
    public void GoToFormItemDemo()
    {
        _navigationService.NavigateTo(Routes.FormItemDemo);
    }
    
    /// <summary>
    /// 跳转到 NewForm 演示页面
    /// </summary>
    [RelayCommand]
    public void GoToNewFormDemo()
    {
        _navigationService.NavigateTo(Routes.NewFormDemo);
    }
}
