using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Design.RouteConfig;
using Design.Services;
using Design.State;
using Design.ViewModels;
using System;

namespace Design.Views.DataCenter
{
    public partial class DataCenterViewModel : SubPageContainerViewModel
    {
        private readonly Design.Services.NavigationService _navigationService;
        [ObservableProperty]
        private object? currentSubPageViewModel;

        public DataCenterViewModel()
        {
            _navigationService = App.NavigationService;
            CurrentSubPageViewModel = CreateSubPageViewModel(Routes.DataCenterTable); // 默认显示 DataCenterTable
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
        public void GoToDataTable()
        {
            _navigationService.NavigateTo(Routes.DataCenterTable,true);
        }

        [RelayCommand]
        public void GoToTreeeTest()
        {
            _navigationService.NavigateTo(Routes.DataCenterTreeTest,true);
        }

        [RelayCommand]
        public void GoBackToHome()
        {
            _navigationService.NavigateTo(Routes.FilePage);
        }

        public override void ShowSubPage(string subPage, bool loadState = false)
        {
            CurrentSubPageViewModel = CreateSubPageViewModel(subPage);
            if (loadState)
            {
                (CurrentSubPageViewModel as IStateful)?.LoadState();
            }
        }
    }
}
