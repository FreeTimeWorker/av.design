using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvGallery.Views.MarkerDemo;

/// <summary>
/// Marker（Tag / Badge / Avatar）Demo ViewModel（文档 §18，共 12 区，100% 覆盖三控件全部公开属性）。
/// 双构造函数：parameterless（设计期）+ Services.NavigationService（运行时注入，与 StepsDemoViewModel 同构）。
/// </summary>
public partial class MarkerDemoViewModel : ObservableObject
{
    private readonly Services.NavigationService? _navigationService;

    public MarkerDemoViewModel() { }

    public MarkerDemoViewModel(Services.NavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    #region 区 4：Tag 可关闭（Closed 事件日志）

    [ObservableProperty]
    private string _tagCloseLog = "点击标签上的关闭按钮试试…";

    public void AppendTagCloseLog(string message)
    {
        TagCloseLog += message + "\n";
    }

    #endregion

    #region 区 5：Badge 计数（Value 双向增减）

    [ObservableProperty]
    private int _cartCount = 5;

    [RelayCommand]
    private void AddTen() => CartCount += 10;

    [RelayCommand]
    private void SubtractTen() => CartCount = Math.Max(0, CartCount - 10);

    #endregion

    #region 区 6：Badge 截断（Value 滑动 + Max 自定义）

    [ObservableProperty]
    private double _truncateValue = 100;

    [ObservableProperty]
    private double _customMax = 10;

    #endregion

    #region 区 8：Badge OnHost（附加属性 + Host* 微调）

    [ObservableProperty]
    private int _unread = 3;

    [ObservableProperty]
    private double _hostMax = 99;

    [ObservableProperty]
    private bool _isHostDot;

    [ObservableProperty]
    private Point _hostOffset = new(0, 0);

    [ObservableProperty]
    private double _offsetX;

    [ObservableProperty]
    private double _offsetY;

    partial void OnOffsetXChanged(double value) => HostOffset = new Point(value, OffsetY);

    partial void OnOffsetYChanged(double value) => HostOffset = new Point(OffsetX, value);

    [ObservableProperty]
    private IBrush? _hostColorBrush;

    /// <summary>HostColor 预设：传入主题语义色资源键（null → 主题默认主色）。</summary>
    [RelayCommand]
    private void SetHostColor(string? brushKey)
    {
        HostColorBrush = ResolveThemeBrush(brushKey);
    }

    private static IBrush? ResolveThemeBrush(string? key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        if (Application.Current is { } app && app.TryFindResource(key, out var value) && value is IBrush brush)
        {
            return brush;
        }
        return null;
    }

    #endregion

    #region 区 12：Avatar 尺寸形状（Size × Shape 矩阵 + Color 覆盖）

    [ObservableProperty]
    private IBrush? _avatarColorBrush;

    [RelayCommand]
    private void SetAvatarColor(string? brushKey)
    {
        AvatarColorBrush = ResolveThemeBrush(brushKey);
    }

    #endregion
}
