using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AvGallery.Services;
using AvGallery.ViewModels;
using Av.DatePicker.Enums;
using Av.DatePicker.Events;
using System.Collections.ObjectModel;

namespace AvGallery.Views.TimePickerDemo;

/// <summary>
/// AvTimePicker 组件演示 ViewModel（11 区演示，覆盖 C2.4 任务规定的全部核心属性）。
/// <para>覆盖：SelectedTime / Format / MinuteStep / SecondStep / Use12Hours / MinTime / MaxTime /
/// DisabledTimes / Placeholder / IsClearable / Shortcuts / TimeSelected 事件。</para>
/// </summary>
public partial class TimePickerDemoViewModel : ViewModelBase
{
    private readonly NavigationService _navigationService;

    public TimePickerDemoViewModel(NavigationService navigationService)
    {
        _navigationService = navigationService;

        // 初始化常用快捷方式
        CommonShortcuts = new ObservableCollection<object>
        {
            TimePickerShortcut.Now,
            TimePickerShortcut.NextHour,
            TimePickerShortcut.Morning9,
            TimePickerShortcut.Noon,
            TimePickerShortcut.Afternoon2
        };
    }

    // ===== 区 1：基础用法 =====
    [ObservableProperty] private TimeSpan? _basicTime = DateTime.Now.TimeOfDay;
    [ObservableProperty] private TimeSpan? _placeholderTime;
    [ObservableProperty] private TimeSpan? _clearableTime = new TimeSpan(14, 30, 0);

    // ===== 区 2：格式化 =====
    [ObservableProperty] private TimeSpan? _hhmmTime = new TimeSpan(14, 30, 0);
    [ObservableProperty] private TimeSpan? _hhmmssTime = new TimeSpan(14, 30, 45);

    // ===== 区 3：12/24 小时制 =====
    [ObservableProperty] private bool _use12Hours = true;
    [ObservableProperty] private TimeSpan? _twelveHourTime = new TimeSpan(14, 30, 0);

    // ===== 区 4：步长设置 =====
    [ObservableProperty] private int _minuteStep = 15;
    [ObservableProperty] private TimeSpan? _stepTime = new TimeSpan(14, 30, 0);

    // ===== 区 5：范围限制 =====
    [ObservableProperty] private TimeSpan? _minTime = new TimeSpan(9, 0, 0);
    [ObservableProperty] private TimeSpan? _maxTime = new TimeSpan(18, 0, 0);
    [ObservableProperty] private TimeSpan? _rangeBoundedTime = new TimeSpan(14, 30, 0);

    // ===== 区 6：禁用时间 =====
    [ObservableProperty] private ObservableCollection<TimeSpan> _disabledTimes = new()
    {
        new TimeSpan(12, 0, 0),  // 午休
        new TimeSpan(12, 30, 0),
        new TimeSpan(13, 0, 0)
    };
    [ObservableProperty] private TimeSpan? _disabledPickedTime;

    // ===== 区 7：快捷选择 =====
    [ObservableProperty] private TimeSpan? _shortcutTime = DateTime.Now.TimeOfDay;
    [ObservableProperty] private string _shortcutLog = "等待用户操作…";
    public ObservableCollection<object> CommonShortcuts { get; }

    /// <summary>由 code-behind 订阅 TimeSelected 事件时调用，写入滚动日志。</summary>
    public void OnShortcutTimeSelected(object? sender, TimeChangedEventArgs e)
    {
        ShortcutLog =
            $"[{DateTime.Now:HH:mm:ss}] TimeSelected: {e.OldTime:hh\\:mm\\:ss} → {e.NewTime:hh\\:mm\\:ss} ({e.Source})";
    }

    // ===== 区 8：禁用与只读 =====
    [ObservableProperty] private bool _isDisabled;
    [ObservableProperty] private TimeSpan? _disabledDemoTime = new TimeSpan(10, 0, 0);

    // ===== 区 9：错误态 =====
    [ObservableProperty] private bool _hasError;
    [ObservableProperty] private string _errorMessage = "请选择有效时间";
    [ObservableProperty] private TimeSpan? _errorTime;

    // ===== 区 10：双向绑定演示 =====
    [ObservableProperty] private TimeSpan? _boundTime = new TimeSpan(9, 0, 0);

    // ===== 命令 =====
    [RelayCommand]
    private void FillSample()
    {
        var now = DateTime.Now.TimeOfDay;
        BasicTime = now;
        PlaceholderTime = null;
        ClearableTime = now;

        HhmmTime = now;
        HhmmssTime = now;

        TwelveHourTime = now;

        StepTime = now;
        RangeBoundedTime = now;

        DisabledPickedTime = now;

        ShortcutTime = now;
        ShortcutLog = $"[{DateTime.Now:HH:mm:ss}] 已填充示例";

        ErrorTime = now;
        BoundTime = now;
    }

    [RelayCommand]
    private void ClearAll()
    {
        BasicTime = null;
        PlaceholderTime = null;
        ClearableTime = null;

        HhmmTime = null;
        HhmmssTime = null;

        TwelveHourTime = null;

        StepTime = null;
        RangeBoundedTime = null;

        DisabledPickedTime = null;

        ShortcutTime = null;
        ShortcutLog = "等待用户操作…";

        ErrorTime = null;
        BoundTime = null;
    }

    [RelayCommand]
    private void GoBack() => _navigationService.GoBack();

    [RelayCommand]
    private void ToggleError()
    {
        HasError = !HasError;
    }

    [RelayCommand]
    private void SetCurrentTime()
    {
        BoundTime = DateTime.Now.TimeOfDay;
    }
}