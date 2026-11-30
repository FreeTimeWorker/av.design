using System;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AvGallery.Services;
using AvGallery.ViewModels;
using Av.DatePicker.Enums;
using Av.DatePicker.Events;

namespace AvGallery.Views.DateTimePickerDemo;

/// <summary>
/// AvDateTimePicker 组件演示 ViewModel。
/// </summary>
public partial class DateTimePickerDemoViewModel : ViewModelBase
{
    private readonly NavigationService _navigationService;

    public DateTimePickerDemoViewModel(NavigationService navigationService)
    {
        _navigationService = navigationService;

        // 初始化日期快捷选项
        DateShortcuts = new ObservableCollection<object>
        {
            DatePickerShortcut.Today,
            DatePickerShortcut.Yesterday,
            DatePickerShortcut.ThisWeek,
            DatePickerShortcut.ThisMonth
        };

        // 初始化时间快捷选项
        TimeShortcuts = new ObservableCollection<object>
        {
            TimePickerShortcut.Now,
            TimePickerShortcut.Morning9,
            TimePickerShortcut.Noon,
            TimePickerShortcut.Afternoon2
        };
    }

    // ===== 区 1：基础用法 =====
    [ObservableProperty] private DateTime? _basicDateTime = DateTime.Now;

    // ===== 区 2：格式化 =====
    [ObservableProperty] private string _dateFormat = "yyyy-MM-dd";
    [ObservableProperty] private string _timeFormat = "HH:mm";
    [ObservableProperty] private DateTime? _formatDateTime = DateTime.Now;

    // ===== 区 3：12/24 小时制 =====
    [ObservableProperty] private bool _use12Hours;
    [ObservableProperty] private DateTime? _twelveHourDateTime = DateTime.Now;

    // ===== 区 4：步长设置 =====
    [ObservableProperty] private int _minuteStep = 15;
    [ObservableProperty] private DateTime? _stepDateTime = DateTime.Now;

    // ===== 区 5：日期范围 =====
    [ObservableProperty] private DateTime? _minDate = DateTime.Today;
    [ObservableProperty] private DateTime? _maxDate = DateTime.Today.AddMonths(3);
    [ObservableProperty] private DateTime? _rangeBoundedDateTime = DateTime.Now;

    // ===== 区 6：时间范围 =====
    [ObservableProperty] private TimeSpan? _minTime = new TimeSpan(9, 0, 0);
    [ObservableProperty] private TimeSpan? _maxTime = new TimeSpan(18, 0, 0);
    [ObservableProperty] private DateTime? _timeRangeDateTime = DateTime.Now;

    // ===== 区 7：快捷选择 =====
    [ObservableProperty] private DateTime? _shortcutDateTime = DateTime.Now;
    [ObservableProperty] private string _shortcutLog = "等待用户操作…";
    public ObservableCollection<object> DateShortcuts { get; }
    public ObservableCollection<object> TimeShortcuts { get; }

    /// <summary>由 code-behind 订阅 DateTimeSelected 事件时调用。</summary>
    public void OnDateTimeSelected(object? sender, DateTimeChangedEventArgs e)
    {
        ShortcutLog =
            $"[{DateTime.Now:HH:mm:ss}] DateTimeSelected: {e.OldDateTime:yyyy-MM-dd HH:mm} → {e.NewDateTime:yyyy-MM-dd HH:mm}";
    }

    // ===== 区 8：错误态 =====
    [ObservableProperty] private bool _hasError;
    [ObservableProperty] private string _errorMessage = "请选择有效日期时间";
    [ObservableProperty] private DateTime? _errorDateTime;

    // ===== 区 9：双向绑定演示 =====
    [ObservableProperty] private DateTime? _boundDateTime = DateTime.Now;

    // ===== 命令 =====
    [RelayCommand]
    private void FillSample()
    {
        var now = DateTime.Now;
        BasicDateTime = now;
        FormatDateTime = now;
        TwelveHourDateTime = now;
        StepDateTime = now;
        RangeBoundedDateTime = now;
        TimeRangeDateTime = now;
        ShortcutDateTime = now;
        ErrorDateTime = now;
        BoundDateTime = now;
        ShortcutLog = $"[{DateTime.Now:HH:mm:ss}] 已填充示例";
    }

    [RelayCommand]
    private void ClearAll()
    {
        BasicDateTime = null;
        FormatDateTime = null;
        TwelveHourDateTime = null;
        StepDateTime = null;
        RangeBoundedDateTime = null;
        TimeRangeDateTime = null;
        ShortcutDateTime = null;
        ErrorDateTime = null;
        BoundDateTime = null;
        ShortcutLog = "等待用户操作…";
    }

    [RelayCommand]
    private void GoBack() => _navigationService.GoBack();

    [RelayCommand]
    private void ToggleError() => HasError = !HasError;

    [RelayCommand]
    private void SetCurrentDateTime() => BoundDateTime = DateTime.Now;
}