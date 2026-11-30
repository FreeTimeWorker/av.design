using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.DatePicker.Enums;
using Av.DatePicker.Events;
using Av.DatePicker.Models;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvCalendarPanel 的模板应用 / 交互 / 键盘导航 / 伪类更新逻辑。
/// </summary>
public partial class AvCalendarPanel
{
    #region 公开方法 — 单元格生成器入口

    /// <summary>重建 6×7 网格（按 <see cref="DisplayMode"/> 切换日/周/月/年单元格）。</summary>
    public void RebuildDayCells()
    {
        _dayCells.Clear();
        var cells = DayCellGenerator.Generate(
            DisplayMonth,
            DisplayMode,
            SelectedDate,
            MinDate,
            MaxDate,
            DisabledDates,
            IsSundayDisabled,
            IsWeekendHighlighted,
            FirstDayOfWeek,
            RangeStartDate,
            RangeEndDate,
            HoverDate);
        foreach (var c in cells) _dayCells.Add(c);

        RebuildWeekdayLabels();
        RebuildWeekNumbers();
        // 样式通过 CalendarDayButton 绑定自动处理
    }

    /// <summary>仅刷新选中态（避免重建整网格）—— 在 <see cref="SelectedDate"/> 变化时调用。</summary>
    public void RefreshDayCellsSelection()
    {
        for (int i = 0; i < _dayCells.Count; i++)
        {
            var c = _dayCells[i];
            var sd = SelectedDate;
            var newSelected = sd is DateTime d && IsCellMatchingDate(c, d);
            if (c.IsSelected != newSelected)
            {
                _dayCells[i] = new DayCell
                {
                    Date = c.Date,
                    DisplayText = c.DisplayText,
                    SecondaryText = c.SecondaryText,
                    IsCurrentMonth = c.IsCurrentMonth,
                    IsToday = c.IsToday,
                    IsSelected = newSelected,
                    IsDisabled = c.IsDisabled,
                    IsWeekend = c.IsWeekend,
                    Kind = c.Kind,
                };
            }
        }
        // 样式通过 CalendarDayButton 绑定自动处理
    }

    private static bool IsCellMatchingDate(DayCell c, DateTime d)
    {
        return c.Kind switch
        {
            DayCellKind.Day => c.Date.Date == d.Date,
            DayCellKind.Month => c.Date.Year == d.Year && c.Date.Month == d.Month,
            DayCellKind.Year => c.Date.Year == d.Year,
            _ => false,
        };
    }

    private void RebuildWeekdayLabels()
    {
        _weekdayLabels.Clear();
        var start = ResolveFirstDayOfWeek(FirstDayOfWeek);
        // 7 个日缩写（zh-CN: 日/一/二/三/四/五/六；en-US: Sun/Mon/Tue/Wed/Thu/Fri/Sat）
        for (int i = 0; i < 7; i++)
        {
            var dow = (DayOfWeek)(((int)start + i) % 7);
            _weekdayLabels.Add(FormatWeekday(dow));
        }
    }

    private void RebuildWeekNumbers()
    {
        _weekNumbers.Clear();
        if (!ShowWeekNumbers) return;
        var firstOfMonth = new DateTime(DisplayMonth.Year, DisplayMonth.Month, 1);
        var start = ResolveFirstDayOfWeek(FirstDayOfWeek);
        int diff = ((int)firstOfMonth.DayOfWeek - (int)start + 7) % 7;
        var gridStart = firstOfMonth.AddDays(-diff);
        for (int i = 0; i < 6; i++)
        {
            var weekStart = gridStart.AddDays(i * 7);
            _weekNumbers.Add(ISOWeek.GetWeekOfYear(weekStart));
        }
    }

    private static string FormatWeekday(DayOfWeek dow)
    {
        // zh-CN 简化为单字（与 Av.DatePicker.md §14 资源表一致）
        var ci = CultureInfo.CurrentCulture;
        if (ci.TwoLetterISOLanguageName == "zh")
        {
            return dow switch
            {
                DayOfWeek.Sunday => "日",
                DayOfWeek.Monday => "一",
                DayOfWeek.Tuesday => "二",
                DayOfWeek.Wednesday => "三",
                DayOfWeek.Thursday => "四",
                DayOfWeek.Friday => "五",
                DayOfWeek.Saturday => "六",
                _ => string.Empty,
            };
        }
        // 其它语言：3 字母缩写
        return ci.DateTimeFormat.GetAbbreviatedDayName(dow);
    }

    private static DayOfWeek ResolveFirstDayOfWeek(FirstDayOfWeek mode)
    {
        // 映射 FirstDayOfWeek.Auto/Sunday/Monday/Saturday（详见 Av.DatePicker.md §3.2）
        if (mode != FirstDayOfWeek.Auto)
        {
            return mode switch
            {
                FirstDayOfWeek.Sunday => DayOfWeek.Sunday,
                FirstDayOfWeek.Monday => DayOfWeek.Monday,
                FirstDayOfWeek.Saturday => DayOfWeek.Saturday,
                _ => DayOfWeek.Monday,
            };
        }
        try
        {
            return CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
        }
        catch
        {
            return DayOfWeek.Monday;
        }
    }

    /// <summary>对外暴露 6×7 网格（模板内 <c>ItemsControl#PART_DayGrid</c> 通过 ItemsSource 绑定）。</summary>
    public IReadOnlyList<DayCell> DayCells => _dayCells;

    /// <summary>对外暴露星期行（模板内 <c>ItemsControl#PART_WeekdayRow</c> 通过 ItemsSource 绑定）。</summary>
    public IReadOnlyList<string> WeekdayLabels => _weekdayLabels;

    /// <summary>对外暴露周序号列（模板内 <c>ItemsControl#PART_WeekNumberColumn</c> 通过 ItemsSource 绑定）。</summary>
    public IReadOnlyList<int> WeekNumbers => _weekNumbers;

    #endregion

    #region OnApplyTemplate

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        UnbindTemplateParts();
        base.OnApplyTemplate(e);

        // 缓存 PART 引用
        _partPrevButton = e.NameScope.Find<global::Avalonia.Controls.Button>("PART_PrevButton");
        _partNextButton = e.NameScope.Find<global::Avalonia.Controls.Button>("PART_NextButton");
        _partTodayButton = e.NameScope.Find<global::Avalonia.Controls.Button>("PART_TodayButton");
        _partThisWeekButton = e.NameScope.Find<global::Avalonia.Controls.Button>("PART_ThisWeekButton");
        _partThisMonthButton = e.NameScope.Find<global::Avalonia.Controls.Button>("PART_ThisMonthButton");
        _partThisYearButton = e.NameScope.Find<global::Avalonia.Controls.Button>("PART_ThisYearButton");
        _partHeaderText = e.NameScope.Find<TextBlock>("PART_HeaderText");
        _partDayGrid7x6 = e.NameScope.Find<ItemsControl>("PART_DayGrid7x6");
        _partWeekGrid = e.NameScope.Find<ItemsControl>("PART_WeekGrid");
        _partDayGrid4x3 = e.NameScope.Find<ItemsControl>("PART_DayGrid4x3");

        BindTemplateParts();
        SyncTemplateState();
    }

    private void UnbindTemplateParts()
    {
        if (_partPrevButton is not null) _partPrevButton.Click -= OnPrevButtonClick;
        if (_partNextButton is not null) _partNextButton.Click -= OnNextButtonClick;
        if (_partTodayButton is not null) _partTodayButton.Click -= OnTodayButtonClick;
        if (_partThisWeekButton is not null) _partThisWeekButton.Click -= OnTodayButtonClick;
        if (_partThisMonthButton is not null) _partThisMonthButton.Click -= OnTodayButtonClick;
        if (_partThisYearButton is not null) _partThisYearButton.Click -= OnTodayButtonClick;
        if (_partDayGrid7x6 is not null) _partDayGrid7x6.RemoveHandler(Button.ClickEvent, OnDayGridButtonClick);
        if (_partWeekGrid is not null) _partWeekGrid.RemoveHandler(Button.ClickEvent, OnDayGridButtonClick);
        if (_partDayGrid4x3 is not null) _partDayGrid4x3.RemoveHandler(Button.ClickEvent, OnDayGridButtonClick);
    }

    private void BindTemplateParts()
    {
        if (_partPrevButton is not null) _partPrevButton.Click += OnPrevButtonClick;
        if (_partNextButton is not null) _partNextButton.Click += OnNextButtonClick;
        if (_partTodayButton is not null) _partTodayButton.Click += OnTodayButtonClick;
        if (_partThisWeekButton is not null) _partThisWeekButton.Click += OnTodayButtonClick;
        if (_partThisMonthButton is not null) _partThisMonthButton.Click += OnTodayButtonClick;
        if (_partThisYearButton is not null) _partThisYearButton.Click += OnTodayButtonClick;
        if (_partDayGrid7x6 is not null) _partDayGrid7x6.AddHandler(Button.ClickEvent, OnDayGridButtonClick);
        if (_partWeekGrid is not null) _partWeekGrid.AddHandler(Button.ClickEvent, OnDayGridButtonClick);
        if (_partDayGrid4x3 is not null) _partDayGrid4x3.AddHandler(Button.ClickEvent, OnDayGridButtonClick);
    }

    private void OnDayGridButtonClick(object? sender, RoutedEventArgs e)
    {
        if (IsReadOnly || !IsEnabled) return;
        if (e.Source is not Button btn) return;

        // 获取按钮绑定的日期（通过 Tag）
        if (btn.Tag is DateTime date)
        {
            OnDayCellClick(date);
            e.Handled = true;
        }
    }

    private void SyncTemplateState()
    {
        // 同步 HeaderText
        UpdateHeaderText();
        // 样式现在通过 CalendarDayButton 的绑定自动处理，无需手动更新
    }

    private void UpdateHeaderText()
    {
        if (_partHeaderText is null) return;
        _partHeaderText.Text = DisplayMode switch
        {
            DatePickerMode.Year => $"{DisplayMonth.Year} 年",
            DatePickerMode.Month => $"{DisplayMonth.Year} 年",
            _ => $"{DisplayMonth.Year} 年 {DisplayMonth.Month} 月",
        };
    }

    #endregion

    #region 按钮事件 — Prev / Next / Today

    private void OnPrevButtonClick(object? sender, RoutedEventArgs e)
    {
        if (IsReadOnly || !IsEnabled) return;
        var delta = DisplayMode switch
        {
            DatePickerMode.Year => -10,   // 翻 10 年
            DatePickerMode.Month => -12,  // 翻 1 年
            _ => -1,                       // 翻 1 月
        };
        SetCurrentValue(DisplayMonthProperty, DisplayMonth.AddMonths(delta));
    }

    private void OnNextButtonClick(object? sender, RoutedEventArgs e)
    {
        if (IsReadOnly || !IsEnabled) return;
        var delta = DisplayMode switch
        {
            DatePickerMode.Year => 10,
            DatePickerMode.Month => 12,
            _ => 1,
        };
        SetCurrentValue(DisplayMonthProperty, DisplayMonth.AddMonths(delta));
    }

    private void OnTodayButtonClick(object? sender, RoutedEventArgs e)
    {
        if (IsReadOnly || !IsEnabled) return;
        var today = DateTime.Today;
        SetCurrentValue(SelectedDateProperty, today);
        // DisplayMonth 自动跟随（OnSelectedDateChanged 内会处理）
    }

    #endregion

    #region 单元格点击 / 键盘导航

    /// <summary>由模板中的 DayCell Button 点击事件调用（详见 <c>Themes/CalendarPanel.Template.axaml</c>）。</summary>
    public void OnDayCellClick(DateTime date, DateChangeSource source = DateChangeSource.UserClick)
    {
        if (IsReadOnly || !IsEnabled) return;

        // 禁用日期不可点
        if (MinDate is DateTime mn && date.Date < mn.Date) return;
        if (MaxDate is DateTime mx && date.Date > mx.Date) return;
        if (DisabledDates is not null)
        {
            foreach (var d in DisabledDates) { if (d.Date == date.Date) return; }
        }

        SetCurrentValue(SelectedDateProperty, date);
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (IsReadOnly || !IsEnabled) return;
        if (e.Handled) return;

        var shift = (e.KeyModifiers & KeyModifiers.Shift) != 0;
        var ctrl = (e.KeyModifiers & KeyModifiers.Control) != 0;

        switch (e.Key)
        {
            case Key.Up:
                HandleArrowKey(0, -1);
                e.Handled = true;
                break;
            case Key.Down:
                HandleArrowKey(0, +1);
                e.Handled = true;
                break;
            case Key.Left:
                HandleArrowKey(-1, 0);
                e.Handled = true;
                break;
            case Key.Right:
                HandleArrowKey(+1, 0);
                e.Handled = true;
                break;
            case Key.Enter:
            case Key.Space:
                if (_focusedCellIndex >= 0 && _focusedCellIndex < _dayCells.Count)
                {
                    var cell = _dayCells[_focusedCellIndex];
                    if (!cell.IsDisabled)
                    {
                        SetCurrentValue(SelectedDateProperty, cell.Date);
                        e.Handled = true;
                    }
                }
                break;
            case Key.PageUp:
                SetCurrentValue(DisplayMonthProperty, DisplayMonth.AddMonths(shift ? -12 : -1));
                e.Handled = true;
                break;
            case Key.PageDown:
                SetCurrentValue(DisplayMonthProperty, DisplayMonth.AddMonths(shift ? +12 : +1));
                e.Handled = true;
                break;
            case Key.Home:
                if (ctrl)
                {
                    // 跳到 DisplayMonth 第一天
                    var firstOfMonth = new DateTime(DisplayMonth.Year, DisplayMonth.Month, 1);
                    if (!IsDateDisabled(firstOfMonth))
                        SetCurrentValue(SelectedDateProperty, firstOfMonth);
                }
                else
                {
                    // 跳到当前周首日
                    var firstDayOfWeek = ResolveFirstDayOfWeek(FirstDayOfWeek);
                    var today = DateTime.Today;
                    int diff = ((int)today.DayOfWeek - (int)firstDayOfWeek + 7) % 7;
                    var weekStart = today.AddDays(-diff);
                    if (!IsDateDisabled(weekStart))
                        SetCurrentValue(SelectedDateProperty, weekStart);
                }
                e.Handled = true;
                break;
            case Key.End:
                if (ctrl)
                {
                    var lastOfMonth = new DateTime(DisplayMonth.Year, DisplayMonth.Month, 1).AddMonths(1).AddDays(-1);
                    if (!IsDateDisabled(lastOfMonth))
                        SetCurrentValue(SelectedDateProperty, lastOfMonth);
                }
                e.Handled = true;
                break;
            case Key.Escape:
                // v1.0：还原到进入面板时的值（此处简化为清空光标）
                _focusedCellIndex = -1;
                e.Handled = true;
                break;
        }
    }

    private void HandleArrowKey(int dx, int dy)
    {
        if (_dayCells.Count == 0) return;
        // 初始光标：取 SelectedDate 所在单元格，否则取 DisplayMonth 第一天
        if (_focusedCellIndex < 0)
        {
            _focusedCellIndex = FindFocusedCellIndex();
        }
        if (_focusedCellIndex < 0) _focusedCellIndex = 0;

        int row = _focusedCellIndex / 7;
        int col = _focusedCellIndex % 7;
        row += dy;
        col += dx;
        // 7×6 网格内：行越界 → 翻月；列越界 → 不动（保持当前行）
        if (row < 0)
        {
            SetCurrentValue(DisplayMonthProperty, DisplayMonth.AddMonths(-1));
            _focusedCellIndex = 5 * 7 + col; // 末行同列
            return;
        }
        if (row > 5)
        {
            SetCurrentValue(DisplayMonthProperty, DisplayMonth.AddMonths(+1));
            _focusedCellIndex = 0 * 7 + col; // 首行同列
            return;
        }
        col = Math.Clamp(col, 0, 6);
        _focusedCellIndex = row * 7 + col;
    }

    private int FindFocusedCellIndex()
    {
        for (int i = 0; i < _dayCells.Count; i++)
        {
            if (_dayCells[i].IsSelected) return i;
        }
        // 退路：DisplayMonth 第一天
        for (int i = 0; i < _dayCells.Count; i++)
        {
            if (_dayCells[i].Date.Date == new DateTime(DisplayMonth.Year, DisplayMonth.Month, 1).Date
                && _dayCells[i].IsCurrentMonth)
                return i;
        }
        return -1;
    }

    private bool IsDateDisabled(DateTime date)
    {
        if (MinDate is DateTime mn && date.Date < mn.Date) return true;
        if (MaxDate is DateTime mx && date.Date > mx.Date) return true;
        if (DisabledDates is not null)
        {
            foreach (var d in DisabledDates) { if (d.Date == date.Date) return true; }
        }
        return false;
    }

    #endregion

    #region Pseudo Classes

    private void UpdatePseudoClasses()
    {
        // 模式伪类
        PseudoClasses.Set(":mode-date", DisplayMode == DatePickerMode.Date);
        PseudoClasses.Set(":mode-week", DisplayMode == DatePickerMode.Week);
        PseudoClasses.Set(":mode-month", DisplayMode == DatePickerMode.Month);
        PseudoClasses.Set(":mode-year", DisplayMode == DatePickerMode.Year);

        // 状态
        PseudoClasses.Set(":readonly", IsReadOnly);
        PseudoClasses.Set(":disabled", !IsEnabled);
        PseudoClasses.Set(":weekend-highlighted", IsWeekendHighlighted);
        PseudoClasses.Set(":show-week-numbers", ShowWeekNumbers);
        PseudoClasses.Set(":show-today", ShowToday);
        PseudoClasses.Set(":today", IsToday);
        PseudoClasses.Set(":at-min", IsAtMinDate);
        PseudoClasses.Set(":at-max", IsAtMaxDate);
        PseudoClasses.Set(":invalid", !IsValid);
    }

    #endregion
}
