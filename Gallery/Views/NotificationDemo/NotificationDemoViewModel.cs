using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Av.Notification.Enums;
using Av.Notification.Services;

namespace AvGallery.Views.NotificationDemo;

public partial class NotificationDemoViewModel : ObservableObject
{
    [RelayCommand] private void ShowInfo() => NotificationService.Info("信息通知", "这是一条普通的消息通知");
    [RelayCommand] private void ShowSuccess() => NotificationService.Success("成功通知", "操作已成功完成");
    [RelayCommand] private void ShowWarning() => NotificationService.Warning("警告通知", "请注意，这是一条警告信息");
    [RelayCommand] private void ShowError() => NotificationService.Error("错误通知", "发生了一个错误");
    [RelayCommand] private void ClearAll() => NotificationService.Clear();
}