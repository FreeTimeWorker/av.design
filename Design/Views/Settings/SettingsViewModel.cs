using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Design.RouteConfig;
using Design.State;
using Design.ViewModels;
using System;
using System.Xml;

namespace Design.Views.Settings
{
    public partial class SettingsViewModel : SubPageContainerViewModel
    {
        private readonly Design.Services.NavigationService _navigationService;
        [ObservableProperty]
        private object? currentSubPageViewModel;

        public SettingsViewModel()
        {
            _navigationService = App.NavigationService;
            CurrentSubPageViewModel = CreateSubPageViewModel("Profile"); // 默认显示 Profile
        }

        private object? CreateSubPageViewModel(string subPage)
        {
            // 使用ViewLocator动态创建ViewModel
            var vmTypeName = $"Design.Views.{subPage}.{subPage}ViewModel";
            var vmType = Type.GetType(vmTypeName);
            if (vmType != null)
            {
                return Activator.CreateInstance(vmType);
            }
            return null;
        }

        [RelayCommand]
        public void GoToProfile()
        {
            CurrentSubPageViewModel = CreateSubPageViewModel("Profile");
            (CurrentSubPageViewModel as IStateful)?.LoadState(); // 加载状态
        }

        [RelayCommand]
        public void GoToSubPage()
        {
            CurrentSubPageViewModel = CreateSubPageViewModel("SubPage");
            (CurrentSubPageViewModel as IStateful)?.LoadState();
        }

        [RelayCommand]
        public void GoBackToHome()
        {
            _navigationService.NavigateTo(Routes.FilePage);
        }

        public override void ShowSubPage(string subPage,bool loadState=false)
        {
            if (loadState)
            {
                CurrentSubPageViewModel = CreateSubPageViewModel(subPage);
                (CurrentSubPageViewModel as IStateful)?.LoadState();
            }
        }
    }
}
