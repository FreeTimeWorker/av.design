using Avalonia.Controls;
using AvGallery.Services;
using AvGallery.Views.Shared;
using Av.Toast.Services;
using Av.Dialog.Services;
using Av.Drawer.Services;
using Av.Notification.Services;
using System;

namespace AvGallery.Views.Main;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new AppShellViewModel(App.NavigationService, App.ThemeService);
        Opened += OnOpened;
    }

    private void OnOpened(object? sender, EventArgs e)
    {
        ToastService.Initialize(this);
        DialogService.Initialize(this);
        DrawerService.Initialize(this);
        NotificationService.Initialize(this);
    }
}
