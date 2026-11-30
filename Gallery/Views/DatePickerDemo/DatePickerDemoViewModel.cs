using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AvGallery.Services;
using AvGallery.ViewModels;
using Av.DatePicker.Enums;
using Av.DatePicker.Events;

namespace AvGallery.Views.DatePickerDemo;

/// <summary>
/// AvDatePicker 组件演示 ViewModel（5 区演示，覆盖 C1.4 任务规定的 14 项核心属性）。
/// <para>覆盖：SelectedDate / Placeholder / Format / IsClearable / MinDate / MaxDate / DisplayMode /
/// DisabledDates / Shortcuts / DateSelected 事件。</para>
/// </summary>
public partial class DatePickerDemoViewModel : ViewModelBase
{
    private readonly NavigationService _navigationService;

    public DatePickerDemoViewModel(NavigationService navigationService)
    {
        _navigationService = navigationService;

        // 初始化禁用日期集合
        WeekendDisabled = BuildCurrentMonthWeekends(DateTime.Today);
        TodayDisabled = new ObservableCollection<DateTime> { DateTime.Today };

        // 初始化常用快捷方式
        CommonShortcuts = new ObservableCollection<object>
        {
            DatePickerShortcut.Today,
            DatePickerShortcut.Yesterday,
            DatePickerShortcut.ThisWeek,
            DatePickerShortcut.LastWeek,
            DatePickerShortcut.ThisMonth,
            DatePickerShortcut.LastMonth
        };

        // 初始化 DisplayMode 选项
        DisplayModes = new ObservableCollection<DatePickerMode>
        {
            DatePickerMode.Date,
            DatePickerMode.Week,
            DatePickerMode.Month,
            DatePickerMode.Year
        };
        SelectedDisplayMode = DatePickerMode.Date;
    }

    // ===== 区 1：基础用法 =====
    [ObservableProperty] private DateTime? _basicDate = DateTime.Today;
    [ObservableProperty] private DateTime? _placeholderDate;
    [ObservableProperty] private DateTime? _formatDefaultDate = new DateTime(2026, 7, 7);
    [ObservableProperty] private DateTime? _clearableDate = new DateTime(2026, 7, 7);

    // ===== 区 2：限制范围 =====
    [ObservableProperty] private DateTime? _rangeBoundedDate = new DateTime(2026, 7, 7);
    [ObservableProperty] private DateTime? _displayModeDate = DateTime.Today;
    [ObservableProperty] private DateTime? _displayModeWeek = DateTime.Today;
    [ObservableProperty] private DateTime? _displayModeMonth = DateTime.Today;

    [ObservableProperty] private DatePickerMode _selectedDisplayMode = DatePickerMode.Date;
    [ObservableProperty] private DateTime? _displayModeSelectedDate = DateTime.Today;
    public ObservableCollection<DatePickerMode> DisplayModes { get; }

    // ===== 区 3：禁用日期 =====
    [ObservableProperty] private ObservableCollection<DateTime> _weekendDisabled;
    [ObservableProperty] private ObservableCollection<DateTime> _todayDisabled;
    [ObservableProperty] private DateTime? _weekendPickedDate;
    [ObservableProperty] private DateTime? _todayDisabledPickedDate;

    // ===== 区 4：快捷选择 =====
    [ObservableProperty] private DateTime? _shortcutDate = DateTime.Today;
    [ObservableProperty] private string _shortcutLog = "等待用户操作…";
    public ObservableCollection<object> CommonShortcuts { get; }

    /// <summary>由 code-behind 订阅 DateSelected 事件时调用，写入滚动日志。</summary>
    public void OnShortcutDateSelected(object? sender, DateChangedEventArgs e)
    {
        ShortcutLog =
            $"[{DateTime.Now:HH:mm:ss}] DateSelected: {e.OldDate:yyyy-MM-dd} → {e.NewDate:yyyy-MM-dd} ({e.ChangeSource})";
    }

    // ===== 区 5：自定义格式 =====
    [ObservableProperty] private DateTime? _isoDate = new DateTime(2026, 7, 7);
    [ObservableProperty] private DateTime? _chineseDate = new DateTime(2026, 7, 7);
    [ObservableProperty] private DateTime? _usDate = new DateTime(2026, 7, 7);
    [ObservableProperty] private DateTime? _weekdayDate = new DateTime(2026, 7, 7);

    // ===== 命令 =====
    [RelayCommand]
    private void FillSample()
    {
        var today = DateTime.Today;
        BasicDate = today;
        PlaceholderDate = null;
        FormatDefaultDate = today;
        ClearableDate = today;

        RangeBoundedDate = today;
        DisplayModeDate = today;
        DisplayModeWeek = today;
        DisplayModeMonth = today;

        WeekendPickedDate = today.AddDays(2); // 取工作日
        TodayDisabledPickedDate = today == WeekendPickedDate ? today.AddDays(1) : today;

        ShortcutDate = today;
        ShortcutLog = $"[{DateTime.Now:HH:mm:ss}] 已填充示例：5 区受控字段全部设置为 {today:yyyy-MM-dd}";

        IsoDate = today;
        ChineseDate = today;
        UsDate = today;
        WeekdayDate = today;
    }

    [RelayCommand]
    private void ClearAll()
    {
        BasicDate = null;
        PlaceholderDate = null;
        FormatDefaultDate = null;
        ClearableDate = null;

        RangeBoundedDate = null;
        DisplayModeDate = null;
        DisplayModeWeek = null;
        DisplayModeMonth = null;
        DisplayModeSelectedDate = null;

        WeekendPickedDate = null;
        TodayDisabledPickedDate = null;

        ShortcutDate = null;
        ShortcutLog = "等待用户操作…";

        IsoDate = null;
        ChineseDate = null;
        UsDate = null;
        WeekdayDate = null;
    }

    [RelayCommand]
    private void GoBack() => _navigationService.GoBack();

    // ===== 工具方法 =====

    /// <summary>
    /// 动态生成本月（含跨月 ±7 天）所有周六/周日的日期集合，用于区 3 "周末禁用" 演示。
    /// </summary>
    private static ObservableCollection<DateTime> BuildCurrentMonthWeekends(DateTime anchor)
    {
        var result = new ObservableCollection<DateTime>();
        // 取本月第一天往前推 7 天到下月最后一天往后推 7 天
        var start = new DateTime(anchor.Year, anchor.Month, 1).AddDays(-7);
        var end = new DateTime(anchor.Year, anchor.Month, 1).AddMonths(1).AddDays(-1).AddDays(7);
        for (var d = start; d <= end; d = d.AddDays(1))
        {
            if (d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday)
            {
                result.Add(d.Date);
            }
        }
        return result;
    }
}
