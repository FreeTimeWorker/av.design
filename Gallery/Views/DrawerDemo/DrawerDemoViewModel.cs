using System.Threading.Tasks;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Av.Drawer.Models;
using Av.Drawer.Services;
using DrawerPlacement = Av.Drawer.Enums.DrawerPlacement;

namespace AvGallery.Views.DrawerDemo;

public partial class DrawerDemoViewModel : ObservableObject
{
    private readonly Services.NavigationService? _navigationService;

    public DrawerDemoViewModel() { }

    public DrawerDemoViewModel(Services.NavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    [ObservableProperty]
    private DrawerPlacement _selectedPlacement = DrawerPlacement.Right;

    [ObservableProperty]
    private double _selectedSize = 378;

    [ObservableProperty]
    private bool _closeOnMask = true;

    [ObservableProperty]
    private bool _closeOnEscape = true;

    [ObservableProperty]
    private bool _hasMask = true;

    [ObservableProperty]
    private bool _isPush;

    #region 区 1：基础用法

    [RelayCommand]
    private async Task ShowRightDrawer()
    {
        await DrawerService.ShowAsync("这是右侧抽屉的内容区域。", "右侧抽屉");
    }

    #endregion

    #region 区 2：方向

    [RelayCommand]
    private async Task ShowLeftDrawer()
    {
        await DrawerService.ShowAsync("这是左侧抽屉的内容区域。", "左侧抽屉", DrawerPlacement.Left);
    }

    [RelayCommand]
    private async Task ShowTopDrawer()
    {
        await DrawerService.ShowAsync("这是顶部抽屉的内容区域。", "顶部抽屉", DrawerPlacement.Top, 200);
    }

    [RelayCommand]
    private async Task ShowBottomDrawer()
    {
        await DrawerService.ShowAsync("这是底部抽屉的内容区域。", "底部抽屉", DrawerPlacement.Bottom, 200);
    }

    #endregion

    #region 区 3：尺寸

    [RelayCommand]
    private async Task ShowSmallDrawer()
    {
        await DrawerService.ShowAsync("小尺寸抽屉（宽度 200）", "小尺寸", DrawerPlacement.Right, 200);
    }

    [RelayCommand]
    private async Task ShowMediumDrawer()
    {
        await DrawerService.ShowAsync("中等尺寸抽屉（宽度 378）", "中等尺寸", DrawerPlacement.Right, 378);
    }

    [RelayCommand]
    private async Task ShowLargeDrawer()
    {
        await DrawerService.ShowAsync("大尺寸抽屉（宽度 500）", "大尺寸", DrawerPlacement.Right, 500);
    }

    #endregion

    #region 区 5：遮罩关闭

    [RelayCommand]
    private async Task ShowMaskClosable()
    {
        await DrawerService.ShowAsync("点击遮罩可关闭此抽屉", "遮罩可关闭", closeOnMask: true);
    }

    [RelayCommand]
    private async Task ShowMaskNotClosable()
    {
        await DrawerService.ShowAsync("点击遮罩不可关闭，只能通过关闭按钮或 ESC 关闭", "遮罩不可关闭", closeOnMask: false);
    }

    #endregion

    #region 区 6：ESC 关闭

    [RelayCommand]
    private async Task ShowEscapeClosable()
    {
        await DrawerService.ShowAsync("按 ESC 可关闭此抽屉", "ESC 可关闭", closeOnEscape: true);
    }

    [RelayCommand]
    private async Task ShowEscapeNotClosable()
    {
        await DrawerService.ShowAsync("按 ESC 不可关闭，只能通过关闭按钮关闭", "ESC 不可关闭", closeOnEscape: false);
    }

    #endregion

    #region 区 7：无遮罩

    [RelayCommand]
    private async Task ShowNoMask()
    {
        await DrawerService.ShowAsync(new DrawerOptions
        {
            Content = "无遮罩抽屉，可以看到背后的内容",
            Title = "无遮罩",
            HasMask = false,
        });
    }

    #endregion

    #region 区 8：推挤模式

    [RelayCommand]
    private async Task ShowPushDrawer()
    {
        await DrawerService.ShowAsync(new DrawerOptions
        {
            Content = "推挤模式下，抽屉会推挤主内容而非覆盖",
            Title = "推挤模式",
            IsPush = true,
        });
    }

    #endregion

    #region 区 9：无标题

    [RelayCommand]
    private async Task ShowNoTitle()
    {
        await DrawerService.ShowAsync("没有标题的抽屉，只有内容区域。", title: null);
    }

    #endregion

    #region 区 10：无关闭按钮

    [RelayCommand]
    private async Task ShowNoCloseButton()
    {
        await DrawerService.ShowAsync(new DrawerOptions
        {
            Content = "没有关闭按钮的抽屉，只能通过遮罩或 ESC 关闭",
            Title = "无关闭按钮",
            ShowCloseButton = false,
        });
    }

    #endregion

    #region 区 11：自定义内容

    [RelayCommand]
    private async Task ShowCustomContent()
    {
        var panel = new StackPanel { Spacing = 16 };
        panel.Children.Add(new TextBlock { Text = "这是自定义内容区域" });
        panel.Children.Add(new TextBox { PlaceholderText = "输入内容..." });
        panel.Children.Add(new Button { Content = "操作按钮" });

        await DrawerService.ShowAsync(panel, "自定义内容抽屉");
    }

    #endregion
}
