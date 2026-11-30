using System;
using System.Collections.ObjectModel;
using Av.DatePicker.Enums;
using Av.DatePicker.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AvGallery.Services;

namespace AvGallery.Views.DateRangePickerDemo;

public partial class DateRangePickerDemoViewModel : ObservableObject
{
    private readonly NavigationService _navigationService;

    [ObservableProperty] private DateTime? _startDate;
    [ObservableProperty] private DateTime? _endDate;
    [ObservableProperty] private string _format = "yyyy-MM-dd";
    [ObservableProperty] private string _separator = " ~ ";
    [ObservableProperty] private DateTime? _minDate;
    [ObservableProperty] private DateTime? _maxDate;
    [ObservableProperty] private int? _maxRangeDays;
    [ObservableProperty] private bool _hasError;
    [ObservableProperty] private string? _errorMessage;
    [ObservableProperty] private ObservableCollection<IDateRangeShortcutItem> _shortcuts;

    public DateRangePickerDemoViewModel(NavigationService navigationService)
    {
        _navigationService = navigationService;
        var today = DateTime.Today;
        StartDate = today.AddDays(-6);
        EndDate = today;
        MinDate = today.AddDays(-365);
        MaxDate = today.AddDays(365);
        Shortcuts = new ObservableCollection<IDateRangeShortcutItem>
        {
            new DefaultDateRangeShortcutItem("今天", DateRangeShortcut.Today),
            new DefaultDateRangeShortcutItem("本周", DateRangeShortcut.ThisWeek),
            new DefaultDateRangeShortcutItem("本月", DateRangeShortcut.ThisMonth),
            new DefaultDateRangeShortcutItem("近7天", DateRangeShortcut.Last7Days),
            new DefaultDateRangeShortcutItem("近30天", DateRangeShortcut.Last30Days),
        };
    }

    [RelayCommand] private void GoBack() => _navigationService.GoBack();
    [RelayCommand] private void FillSample() { var t = DateTime.Today; StartDate = t.AddDays(-7); EndDate = t; }
    [RelayCommand] private void ClearAll() { StartDate = null; EndDate = null; }
    [RelayCommand] private void SetMaxRange7Days() => MaxRangeDays = 7;
    [RelayCommand] private void SetMaxRange30Days() => MaxRangeDays = 30;
    [RelayCommand] private void ClearMaxRange() => MaxRangeDays = null;
    [RelayCommand] private void ToggleError() { HasError = !HasError; ErrorMessage = HasError ? "请选择有效的日期范围" : null; }
}

public class DefaultDateRangeShortcutItem : IDateRangeShortcutItem
{
    public string Label { get; }
    public DateRangeShortcut Shortcut { get; }
    public DefaultDateRangeShortcutItem(string label, DateRangeShortcut shortcut) { Label = label; Shortcut = shortcut; }
    public (DateTime Start, DateTime End)? GetRange() => Shortcut switch
    {
        DateRangeShortcut.Today => (DateTime.Today, DateTime.Today),
        DateRangeShortcut.Yesterday => (DateTime.Today.AddDays(-1), DateTime.Today.AddDays(-1)),
        DateRangeShortcut.ThisWeek => (GetMonday(DateTime.Today), DateTime.Today),
        DateRangeShortcut.LastWeek => (GetMonday(DateTime.Today.AddDays(-7)), GetMonday(DateTime.Today.AddDays(-7)).AddDays(6)),
        DateRangeShortcut.ThisMonth => (new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1), DateTime.Today),
        DateRangeShortcut.LastMonth => new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-1) is var f ? (f, f.AddMonths(1).AddDays(-1)) : null,
        DateRangeShortcut.Last7Days => (DateTime.Today.AddDays(-6), DateTime.Today),
        DateRangeShortcut.Last30Days => (DateTime.Today.AddDays(-29), DateTime.Today),
        _ => null
    };
    private static DateTime GetMonday(DateTime d) => d.AddDays(-((7 + (int)d.DayOfWeek - 1) % 7)).Date;
}