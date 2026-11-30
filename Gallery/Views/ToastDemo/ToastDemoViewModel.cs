using CommunityToolkit.Mvvm.ComponentModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Av.Toast.Enums;
using Av.Toast.Services;

namespace AvGallery.Views.ToastDemo;

public partial class ToastDemoViewModel : ObservableObject
{
    private readonly Services.NavigationService? _navigationService;

    public ToastDemoViewModel() { }

    public ToastDemoViewModel(Services.NavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    [ObservableProperty]
    private int _duration = 3000;

    [ObservableProperty]
    private ToastPosition _position = ToastPosition.Top;

    [ObservableProperty]
    private ToastSize _size = ToastSize.MD;

    [ObservableProperty]
    private bool _showProgress;

    [ObservableProperty]
    private bool _closable = true;

    [ObservableProperty]
    private string _lastCloseReason = string.Empty;

    #region 区 1：基础用法

    [RelayCommand]
    private void ShowInfo() => ToastService.Info("这是一条信息提示");

    [RelayCommand]
    private void ShowSuccess() => ToastService.Success("操作成功完成");

    [RelayCommand]
    private void ShowWarning() => ToastService.Warning("请注意，此操作不可逆");

    [RelayCommand]
    private void ShowError() => ToastService.Error("操作失败，请重试");

    #endregion

    #region 区 2：自定义时长

    [RelayCommand]
    private void ShowDuration1s() => ToastService.Info("1 秒后自动关闭", duration: 1000);

    [RelayCommand]
    private void ShowDuration3s() => ToastService.Info("3 秒后自动关闭", duration: 3000);

    [RelayCommand]
    private void ShowDuration5s() => ToastService.Success("5 秒后自动关闭", duration: 5000);

    [RelayCommand]
    private void ShowDurationNever() => ToastService.Warning("不会自动关闭，请手动关闭", duration: 0);

    #endregion

    #region 区 3：弹出位置

    [RelayCommand]
    private void ShowTopLeft() => ToastService.Info("TopLeft 位置", position: ToastPosition.TopLeft);

    [RelayCommand]
    private void ShowTop() => ToastService.Info("Top 位置", position: ToastPosition.Top);

    [RelayCommand]
    private void ShowTopRight() => ToastService.Info("TopRight 位置", position: ToastPosition.TopRight);

    [RelayCommand]
    private void ShowBottomLeft() => ToastService.Info("BottomLeft 位置", position: ToastPosition.BottomLeft);

    [RelayCommand]
    private void ShowBottom() => ToastService.Info("Bottom 位置", position: ToastPosition.Bottom);

    [RelayCommand]
    private void ShowBottomRight() => ToastService.Info("BottomRight 位置", position: ToastPosition.BottomRight);

    #endregion

    #region 区 4：尺寸

    [RelayCommand]
    private void ShowSizeSM() => ToastService.Info("SM 小尺寸 Toast", size: ToastSize.SM);

    [RelayCommand]
    private void ShowSizeMD() => ToastService.Info("MD 中尺寸 Toast", size: ToastSize.MD);

    [RelayCommand]
    private void ShowSizeLG() => ToastService.Info("LG 大尺寸 Toast", size: ToastSize.LG);

    #endregion

    #region 区 5：进度条

    [RelayCommand]
    private void ShowWithProgress() => ToastService.Show(new ToastOptions
    {
        Message = "带进度条的 Toast",
        Type = ToastType.Info,
        Duration = 5000,
        ShowProgress = true,
    });

    [RelayCommand]
    private void ShowSuccessWithProgress() => ToastService.Show(new ToastOptions
    {
        Message = "成功操作带进度条",
        Type = ToastType.Success,
        Duration = 3000,
        ShowProgress = true,
    });

    #endregion

    #region 区 7：不可关闭

    [RelayCommand]
    private void ShowNotClosable() => ToastService.Show(new ToastOptions
    {
        Message = "不可关闭的 Toast（3 秒后自动消失）",
        Type = ToastType.Warning,
        Duration = 3000,
        Closable = false,
    });

    #endregion

    #region 区 9：ToastRef 控制

    [RelayCommand]
    private async Task ShowWithRef()
    {
        var toastRef = ToastService.Show(new ToastOptions
        {
            Message = "ToastRef 控制 — 等待关闭",
            Type = ToastType.Info,
            Duration = 0,
            ShowProgress = true,
        });

        var reason = await toastRef.OnClose;
        LastCloseReason = $"关闭原因：{reason}";
    }

    [RelayCommand]
    private void ShowAndManualClose()
    {
        var toastRef = ToastService.Warning("3 秒后自动关闭，或点击按钮手动关闭", duration: 3000);
        // toastRef 可保存到字段，供其他命令调用 Close()
    }

    #endregion

    #region 区 10：全局配置

    [RelayCommand]
    private void SetDefaultDuration3s()
    {
        ToastService.DefaultDuration = 3000;
        ToastService.Info("全局默认时长已设为 3 秒");
    }

    [RelayCommand]
    private void SetDefaultDuration5s()
    {
        ToastService.DefaultDuration = 5000;
        ToastService.Info("全局默认时长已设为 5 秒");
    }

    [RelayCommand]
    private void SetDefaultPositionTop()
    {
        ToastService.DefaultPosition = ToastPosition.Top;
        ToastService.Info("全局默认位置已设为 Top");
    }

    [RelayCommand]
    private void SetDefaultPositionTopRight()
    {
        ToastService.DefaultPosition = ToastPosition.TopRight;
        ToastService.Info("全局默认位置已设为 TopRight");
    }

    #endregion

    #region 区 11：批量与清空

    [RelayCommand]
    private void ShowBatch()
    {
        for (int i = 1; i <= 10; i++)
        {
            var type = (ToastType)((i - 1) % 4);
            ToastService.Show($"批量 Toast #{i}", type: type, duration: 5000);
        }
    }

    [RelayCommand]
    private void ClearAll() => ToastService.Clear();

    #endregion
}
