using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Av.Dialog.Enums;
using Av.Dialog.Models;
using Av.Dialog.Services;
using System.Threading.Tasks;

namespace AvGallery.Views.DialogDemo;

public partial class DialogDemoViewModel : ObservableObject
{
    private readonly Services.NavigationService? _navigationService;

    public DialogDemoViewModel() { }

    public DialogDemoViewModel(Services.NavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    [ObservableProperty]
    private string _lastResult = string.Empty;

    [ObservableProperty]
    private bool _closeOnMask = true;

    [ObservableProperty]
    private bool _closeOnEscape = true;

    [ObservableProperty]
    private bool _showCloseButton = true;

    [ObservableProperty]
    private DialogSize _selectedSize = DialogSize.MD;

    #region 区 1：基础用法

    [RelayCommand]
    private async Task ShowAlertAsync()
    {
        var result = await DialogService.AlertAsync("这是一条信息提示", "提示");
        LastResult = $"Alert 返回：{result}";
    }

    [RelayCommand]
    private async Task ShowConfirmAsync()
    {
        var confirmed = await DialogService.ConfirmAsync("确定要执行此操作吗？", "确认");
        LastResult = $"Confirm 返回：{(confirmed ? "是" : "否")}";
    }

    #endregion

    #region 区 2：消息类型

    [RelayCommand]
    private async Task ShowInfoAsync()
    {
        var result = await DialogService.ShowMessageAsync("这是一条信息提示", MessageBoxType.Info);
        LastResult = $"Info 返回：{result}";
    }

    [RelayCommand]
    private async Task ShowWarningAsync()
    {
        var result = await DialogService.WarnAsync("请注意，此操作不可逆");
        LastResult = $"Warning 返回：{result}";
    }

    [RelayCommand]
    private async Task ShowErrorAsync()
    {
        var result = await DialogService.ErrorAsync("操作失败，请重试");
        LastResult = $"Error 返回：{result}";
    }

    [RelayCommand]
    private async Task ShowQuestionAsync()
    {
        var result = await DialogService.ShowMessageAsync("是否继续执行？", MessageBoxType.Question, MessageBoxButtons.YesNo, "确认");
        LastResult = $"Question 返回：{result}";
    }

    #endregion

    #region 区 3：按钮组

    [RelayCommand]
    private async Task ShowOKAsync()
    {
        var result = await DialogService.ShowMessageAsync("仅确定按钮", MessageBoxType.Info, MessageBoxButtons.OK);
        LastResult = $"OK 返回：{result}";
    }

    [RelayCommand]
    private async Task ShowOKCancelAsync()
    {
        var result = await DialogService.ShowMessageAsync("确定 + 取消按钮", MessageBoxType.Info, MessageBoxButtons.OKCancel);
        LastResult = $"OKCancel 返回：{result}";
    }

    [RelayCommand]
    private async Task ShowYesNoAsync()
    {
        var result = await DialogService.ShowMessageAsync("是 + 否按钮", MessageBoxType.Question, MessageBoxButtons.YesNo);
        LastResult = $"YesNo 返回：{result}";
    }

    [RelayCommand]
    private async Task ShowYesNoCancelAsync()
    {
        var result = await DialogService.ShowMessageAsync("是 + 否 + 取消按钮", MessageBoxType.Question, MessageBoxButtons.YesNoCancel);
        LastResult = $"YesNoCancel 返回：{result}";
    }

    #endregion

    #region 区 4：尺寸

    [RelayCommand]
    private async Task ShowSizeSMAsync()
    {
        var result = await DialogService.ShowMessageAsync(new MessageBoxOptions
        {
            Message = "SM 小尺寸对话框",
            Type = MessageBoxType.Info,
            Size = DialogSize.SM,
        });
        LastResult = $"SM 返回：{result}";
    }

    [RelayCommand]
    private async Task ShowSizeMDAsync()
    {
        var result = await DialogService.ShowMessageAsync(new MessageBoxOptions
        {
            Message = "MD 中尺寸对话框（默认）",
            Type = MessageBoxType.Info,
            Size = DialogSize.MD,
        });
        LastResult = $"MD 返回：{result}";
    }

    [RelayCommand]
    private async Task ShowSizeLGAsync()
    {
        var result = await DialogService.ShowMessageAsync(new MessageBoxOptions
        {
            Message = "LG 大尺寸对话框",
            Type = MessageBoxType.Info,
            Size = DialogSize.LG,
        });
        LastResult = $"LG 返回：{result}";
    }

    [RelayCommand]
    private async Task ShowSizeFullWidthAsync()
    {
        var result = await DialogService.ShowMessageAsync(new MessageBoxOptions
        {
            Message = "FullWidth 全宽对话框",
            Type = MessageBoxType.Info,
            Size = DialogSize.FullWidth,
        });
        LastResult = $"FullWidth 返回：{result}";
    }

    #endregion

    #region 区 5：自定义内容

    [RelayCommand]
    private async Task ShowCustomContentAsync()
    {
        var result = await DialogService.ShowAsync("这是自定义内容区域，可以放置任意控件。", "自定义内容", DialogSize.MD);
        LastResult = $"自定义内容返回：{result}";
    }

    #endregion

    #region 区 6：自定义按钮

    [RelayCommand]
    private async Task ShowCustomButtonsAsync()
    {
        var result = await DialogService.ShowAsync(new DialogOptions
        {
            Title = "自定义按钮",
            Content = "通过 DialogButton 配置多个按钮",
            Buttons = new System.Collections.Generic.List<DialogButton>
            {
                new("跳过", DialogResult.No),
                new("覆盖", DialogResult.Yes, true),
                new("取消", DialogResult.Cancel),
            },
            DefaultButton = DialogResult.Yes,
            CancelButton = DialogResult.Cancel,
        });
        LastResult = $"自定义按钮返回：{result}";
    }

    #endregion

    #region 区 7：遮罩关闭

    [RelayCommand]
    private async Task ShowMaskClosableAsync()
    {
        var result = await DialogService.ShowMessageAsync(new MessageBoxOptions
        {
            Message = "点击遮罩可关闭",
            Type = MessageBoxType.Info,
            CloseOnMask = true,
        });
        LastResult = $"MaskClosable=true 返回：{result}";
    }

    [RelayCommand]
    private async Task ShowMaskNotClosableAsync()
    {
        var result = await DialogService.ShowMessageAsync(new MessageBoxOptions
        {
            Message = "点击遮罩不可关闭，只能通过按钮关闭",
            Type = MessageBoxType.Warning,
            CloseOnMask = false,
        });
        LastResult = $"MaskClosable=false 返回：{result}";
    }

    #endregion

    #region 区 8：ESC 关闭

    [RelayCommand]
    private async Task ShowEscapeClosableAsync()
    {
        var result = await DialogService.ShowMessageAsync(new MessageBoxOptions
        {
            Message = "按 ESC 可关闭",
            Type = MessageBoxType.Info,
            CloseOnEscape = true,
        });
        LastResult = $"ESC=true 返回：{result}";
    }

    [RelayCommand]
    private async Task ShowEscapeNotClosableAsync()
    {
        var result = await DialogService.ShowMessageAsync(new MessageBoxOptions
        {
            Message = "按 ESC 不可关闭，只能通过按钮关闭",
            Type = MessageBoxType.Warning,
            CloseOnEscape = false,
        });
        LastResult = $"ESC=false 返回：{result}";
    }

    #endregion

    #region 区 9：无标题

    [RelayCommand]
    private async Task ShowNoTitleAsync()
    {
        var result = await DialogService.ShowAsync("没有标题的对话框", title: null);
        LastResult = $"无标题返回：{result}";
    }

    #endregion

    #region 区 10：无关闭按钮

    [RelayCommand]
    private async Task ShowNoCloseButtonAsync()
    {
        var result = await DialogService.ShowAsync(new DialogOptions
        {
            Title = "无关闭按钮",
            Content = "右上角没有关闭按钮，只能通过下方按钮关闭",
            ShowCloseButton = false,
            Buttons = new System.Collections.Generic.List<DialogButton>
            {
                new("确定", DialogResult.OK, true),
            },
        });
        LastResult = $"无关闭按钮返回：{result}";
    }

    #endregion

    #region 区 11：异步等待

    [RelayCommand]
    private async Task ShowAsyncAwaitAsync()
    {
        LastResult = "等待用户响应中...";
        var result = await DialogService.ConfirmAsync("请选择「是」或「否」，结果将通过异步等待返回");
        LastResult = $"异步等待结果：{(result ? "是" : "否")}（DialogResult.{(result ? "Yes" : "No")}）";
    }

    #endregion
}
