using System.ComponentModel;
using Av.DatePicker.Controls;
using Av.DatePicker.Enums;
using Av.DatePicker.Events;
using Av.DatePicker.Models;
using Xunit;

namespace Av.DatePicker.Tests;

/// <summary>
/// 枚举 / 模型纯逻辑测试（不依赖 Avalonia 运行时，使用 [Fact]）。
/// 覆盖：全部枚举值、TimeItem 的 INotifyPropertyChanged、BuiltInTimeShortcut 计算、快捷项接口。
/// </summary>
public class EnumModelTests
{
    #region 枚举值

    [Fact]
    public void DatePickerMode_Values()
    {
        Assert.Equal(0, (int)DatePickerMode.Date);
        Assert.Equal(1, (int)DatePickerMode.Week);
        Assert.Equal(2, (int)DatePickerMode.Month);
        Assert.Equal(3, (int)DatePickerMode.Year);
    }

    [Fact]
    public void CalendarView_Is_Flags_Enum()
    {
        Assert.True(Attribute.IsDefined(typeof(CalendarView), typeof(FlagsAttribute)));
        Assert.Equal(0, (int)CalendarView.None);
        Assert.Equal(1, (int)CalendarView.Days);
        Assert.Equal(2, (int)CalendarView.Months);
        Assert.Equal(4, (int)CalendarView.Years);
        Assert.Equal(8, (int)CalendarView.Decade);
    }

    [Fact]
    public void FirstDayOfWeek_Values()
    {
        Assert.Equal(0, (int)FirstDayOfWeek.Auto);
        Assert.Equal(1, (int)FirstDayOfWeek.Sunday);
        Assert.Equal(2, (int)FirstDayOfWeek.Monday);
        Assert.Equal(3, (int)FirstDayOfWeek.Saturday);
    }

    [Fact]
    public void DatePickerShortcut_Values()
    {
        Assert.Equal(9, Enum.GetValues<DatePickerShortcut>().Length);
        Assert.Equal(0, (int)DatePickerShortcut.Today);
        Assert.Equal(1, (int)DatePickerShortcut.Yesterday);
        Assert.Equal(2, (int)DatePickerShortcut.ThisWeek);
        Assert.Equal(3, (int)DatePickerShortcut.LastWeek);
        Assert.Equal(4, (int)DatePickerShortcut.ThisMonth);
        Assert.Equal(5, (int)DatePickerShortcut.LastMonth);
        Assert.Equal(6, (int)DatePickerShortcut.Last7Days);
        Assert.Equal(7, (int)DatePickerShortcut.Last30Days);
        Assert.Equal(8, (int)DatePickerShortcut.Custom);
    }

    [Fact]
    public void TimePickerShortcut_Values()
    {
        Assert.Equal(8, Enum.GetValues<TimePickerShortcut>().Length);
        Assert.Equal(0, (int)TimePickerShortcut.Now);
        Assert.Equal(1, (int)TimePickerShortcut.NextHour);
        Assert.Equal(2, (int)TimePickerShortcut.PrevHour);
        Assert.Equal(3, (int)TimePickerShortcut.Morning9);
        Assert.Equal(4, (int)TimePickerShortcut.Afternoon2);
        Assert.Equal(5, (int)TimePickerShortcut.EndOfDay);
        Assert.Equal(6, (int)TimePickerShortcut.Midnight);
        Assert.Equal(7, (int)TimePickerShortcut.Noon);
    }

    [Fact]
    public void TimeChangeSource_Values()
    {
        Assert.Equal(0, (int)TimeChangeSource.Unknown);
        Assert.Equal(1, (int)TimeChangeSource.UserClick);
        Assert.Equal(2, (int)TimeChangeSource.Scroll);
        Assert.Equal(3, (int)TimeChangeSource.Keyboard);
        Assert.Equal(4, (int)TimeChangeSource.Shortcut);
        Assert.Equal(5, (int)TimeChangeSource.ClearButton);
        Assert.Equal(6, (int)TimeChangeSource.MinReached);
        Assert.Equal(7, (int)TimeChangeSource.MaxReached);
        Assert.Equal(8, (int)TimeChangeSource.ParseError);
    }

    [Fact]
    public void DateChangeSource_Values()
    {
        Assert.Equal(0, (int)DateChangeSource.Unknown);
        Assert.Equal(1, (int)DateChangeSource.UserClick);
        Assert.Equal(2, (int)DateChangeSource.Keyboard);
        Assert.Equal(3, (int)DateChangeSource.Shortcut);
        Assert.Equal(4, (int)DateChangeSource.TodayButton);
        Assert.Equal(5, (int)DateChangeSource.ClearButton);
        Assert.Equal(6, (int)DateChangeSource.MinReached);
        Assert.Equal(7, (int)DateChangeSource.MaxReached);
        Assert.Equal(8, (int)DateChangeSource.ParserError);
    }

    [Fact]
    public void DateRangeShortcut_Values()
    {
        Assert.Equal(9, Enum.GetValues<DateRangeShortcut>().Length);
        Assert.Equal(0, (int)DateRangeShortcut.Today);
        Assert.Equal(8, (int)DateRangeShortcut.Custom);
    }

    [Fact]
    public void TimeItemKind_Values()
    {
        Assert.Equal(0, (int)TimeItemKind.Hour);
        Assert.Equal(1, (int)TimeItemKind.Minute);
        Assert.Equal(2, (int)TimeItemKind.Second);
        Assert.Equal(3, (int)TimeItemKind.AmPm);
    }

    [Fact]
    public void DayCellKind_Values()
    {
        Assert.Equal(0, (int)DayCellKind.Day);
        Assert.Equal(1, (int)DayCellKind.Month);
        Assert.Equal(2, (int)DayCellKind.Year);
        Assert.Equal(3, (int)DayCellKind.Week);
    }

    #endregion

    #region TimeItem INotifyPropertyChanged

    [Fact]
    public void TimeItem_Implements_INotifyPropertyChanged()
    {
        Assert.IsAssignableFrom<INotifyPropertyChanged>(new TimeItem { Value = 1 });
    }

    [Fact]
    public void TimeItem_IsSelected_Raises_PropertyChanged()
    {
        var item = new TimeItem { Value = 1, DisplayText = "01", Kind = TimeItemKind.Hour };
        string? changed = null;
        item.PropertyChanged += (_, e) => changed = e.PropertyName;

        item.IsSelected = true;

        Assert.Equal(nameof(TimeItem.IsSelected), changed);

        // 同值不重复触发
        changed = null;
        item.IsSelected = true;
        Assert.Null(changed);
    }

    [Fact]
    public void TimeItem_InitOnly_Properties_RoundTrip()
    {
        var item = new TimeItem
        {
            Value = 15,
            DisplayText = "15",
            IsDisabled = true,
            Kind = TimeItemKind.Minute,
        };

        Assert.Equal(15, item.Value);
        Assert.Equal("15", item.DisplayText);
        Assert.True(item.IsDisabled);
        Assert.Equal(TimeItemKind.Minute, item.Kind);
        Assert.False(item.IsSelected);
    }

    #endregion

    #region BuiltInTimeShortcut

    [Fact]
    public void BuiltInTimeShortcut_Fixed_Values()
    {
        Assert.Equal(TimeSpan.Zero, new BuiltInTimeShortcut(TimePickerShortcut.Midnight, "0:00").ComputeTime());
        Assert.Equal(new TimeSpan(12, 0, 0), new BuiltInTimeShortcut(TimePickerShortcut.Noon, "12:00").ComputeTime());
        Assert.Equal(new TimeSpan(9, 0, 0), new BuiltInTimeShortcut(TimePickerShortcut.Morning9, "9:00").ComputeTime());
        Assert.Equal(new TimeSpan(14, 0, 0), new BuiltInTimeShortcut(TimePickerShortcut.Afternoon2, "14:00").ComputeTime());
        Assert.Equal(new TimeSpan(23, 59, 59), new BuiltInTimeShortcut(TimePickerShortcut.EndOfDay, "23:59").ComputeTime());
    }

    [Fact]
    public void BuiltInTimeShortcut_Now_Returns_Current_Time()
    {
        var before = DateTime.Now.TimeOfDay;
        var result = new BuiltInTimeShortcut(TimePickerShortcut.Now, "now").ComputeTime();
        var after = DateTime.Now.TimeOfDay;

        Assert.True(result >= before && result <= after,
            $"Now 应在捕获区间内 [{before} .. {after}]，实际 {result}");
    }

    [Fact]
    public void BuiltInTimeShortcut_Hour_Rounding()
    {
        var now = DateTime.Now.TimeOfDay;
        var next = new BuiltInTimeShortcut(TimePickerShortcut.NextHour, "next").ComputeTime();
        var prev = new BuiltInTimeShortcut(TimePickerShortcut.PrevHour, "prev").ComputeTime();

        Assert.Equal(new TimeSpan((now.Hours + 1) % 24, 0, 0), next);
        Assert.Equal(new TimeSpan(now.Hours, 0, 0), prev);
    }

    [Fact]
    public void BuiltInTimeShortcut_Exposes_Kind_And_Label()
    {
        var item = new BuiltInTimeShortcut(TimePickerShortcut.Morning9, "9:00 AM");
        Assert.Equal(TimePickerShortcut.Morning9, item.Kind);
        Assert.Equal("9:00 AM", item.Label);
    }

    #endregion

    #region 快捷项接口可实例化

    private sealed class DateShortcutImpl : IDatePickerShortcutItem
    {
        public string Label => "L";
        public DateTime Date { get; set; } = new(2026, 8, 1);
        public bool IsEnabled { get; set; } = true;
    }

    private sealed class RangeShortcutImpl : IDateRangeShortcutItem
    {
        public string Label => "R";
        public DateRangeShortcut Shortcut => DateRangeShortcut.Custom;
        public (DateTime Start, DateTime End)? GetRange() => (new DateTime(2026, 8, 1), new DateTime(2026, 8, 10));
    }

    private sealed class TimeShortcutImpl : ITimePickerShortcutItem
    {
        public string Label => "T";
        public TimeSpan ComputeTime(TimeSpan? currentTime = null) => currentTime ?? TimeSpan.Zero;
    }

    [Fact]
    public void Shortcut_Interfaces_Are_Implementable()
    {
        IDatePickerShortcutItem d = new DateShortcutImpl();
        IDateRangeShortcutItem r = new RangeShortcutImpl();
        ITimePickerShortcutItem t = new TimeShortcutImpl();

        Assert.Equal(new DateTime(2026, 8, 1), d.Date);
        Assert.Equal(new DateTime(2026, 8, 10), r.GetRange()!.Value.End);
        Assert.Equal(TimeSpan.Zero, t.ComputeTime());
    }

    #endregion
}
