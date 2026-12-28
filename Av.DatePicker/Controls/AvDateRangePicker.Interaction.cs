using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.DatePicker.Enums;
using Av.DatePicker.Events;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvDateRangePicker 的模板交互逻辑。
/// </summary>
public partial class AvDateRangePicker
{
    #region PART 常量

    /// <summary>根容器。</summary>
    public const string PART_Root = "PART_Root";

    /// <summary>输入框。</summary>
    public const string PART_TextBox = "PART_TextBox";

    /// <summary>触发按钮。</summary>
    public const string PART_TriggerButton = "PART_TriggerButton";

    /// <summary>弹出层。</summary>
    public const string PART_Popup = "PART_Popup";

    /// <summary>面板根容器。</summary>
    public const string PART_PanelRoot = "PART_PanelRoot";

    /// <summary>左侧日历面板。</summary>
    public const string PART_LeftCalendar = "PART_LeftCalendar";

    /// <summary>右侧日历面板。</summary>
    public const string PART_RightCalendar = "PART_RightCalendar";

    /// <summary>快捷栏。</summary>
    public const string PART_Shortcuts = "PART_Shortcuts";

    #endregion

    #region OnApplyTemplate

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        // 释放旧的滚动处理器
        DetachScrollHandler();

        base.OnApplyTemplate(e);

        // 释放旧的 PART 事件
        if (_partTriggerButton is not null)
        {
            _partTriggerButton.Click -= OnTriggerButtonClick;
        }
        if (_partLeftCalendar is not null)
        {
            _partLeftCalendar.RemoveHandler(InputElement.KeyDownEvent, OnCalendarPanelKeyDown);
            _partLeftCalendar.DateSelected -= OnLeftCalendarDateSelected;
            _partLeftCalendar.HoverDateChanged -= OnCalendarHoverDateChanged;
        }
        if (_partRightCalendar is not null)
        {
            _partRightCalendar.RemoveHandler(InputElement.KeyDownEvent, OnCalendarPanelKeyDown);
            _partRightCalendar.DateSelected -= OnRightCalendarDateSelected;
            _partRightCalendar.HoverDateChanged -= OnCalendarHoverDateChanged;
        }

        // 获取新的 PART
        _partRoot = e.NameScope.Find<Border>(PART_Root);
        _partTextBox = e.NameScope.Find<Av.TextBox.Controls.AvTextBox>(PART_TextBox);
        _partTriggerButton = e.NameScope.Find<Button>(PART_TriggerButton);
        _partPopup = e.NameScope.Find<Popup>(PART_Popup);
        _partLeftCalendar = e.NameScope.Find<AvCalendarPanel>(PART_LeftCalendar);
        _partRightCalendar = e.NameScope.Find<AvCalendarPanel>(PART_RightCalendar);

        // 绑定事件
        if (_partTriggerButton is not null)
        {
            _partTriggerButton.Click += OnTriggerButtonClick;
        }
        if (_partLeftCalendar is not null)
        {
            _partLeftCalendar.AddHandler(InputElement.KeyDownEvent, OnCalendarPanelKeyDown,
                RoutingStrategies.Tunnel, handledEventsToo: true);
            _partLeftCalendar.DateSelected += OnLeftCalendarDateSelected;
            _partLeftCalendar.HoverDateChanged += OnCalendarHoverDateChanged;
        }
        if (_partRightCalendar is not null)
        {
            _partRightCalendar.AddHandler(InputElement.KeyDownEvent, OnCalendarPanelKeyDown,
                RoutingStrategies.Tunnel, handledEventsToo: true);
            _partRightCalendar.DateSelected += OnRightCalendarDateSelected;
            _partRightCalendar.HoverDateChanged += OnCalendarHoverDateChanged;
        }

        // 初始化同步
        SyncToTextBox();
        SyncTextBoxText();
        SyncToPanels();

        // 绑定滚动处理器
        AttachScrollHandler();
    }

    #endregion

    #region 事件处理器

    /// <summary>触发按钮点击 → 打开/关闭 Popup。</summary>
    private void OnTriggerButtonClick(object? sender, RoutedEventArgs e)
    {
        if (IsDropDownOpen)
        {
            CloseDropDown();
        }
        else
        {
            OpenDropDown();
        }
    }

    /// <summary>左侧日历日期选择。</summary>
    private void OnLeftCalendarDateSelected(object? sender, DateChangedEventArgs e)
    {
        HandleDateSelected(e.NewDate);
    }

    /// <summary>右侧日历日期选择。</summary>
    private void OnRightCalendarDateSelected(object? sender, DateChangedEventArgs e)
    {
        HandleDateSelected(e.NewDate);
    }

    /// <summary>日历面板鼠标悬停日期变化。</summary>
    private void OnCalendarHoverDateChanged(object? sender, DateChangedEventArgs e)
    {
        if (!_isSelectingEnd) return;
        _hoverDate = e.NewDate;
        SyncToPanels();
    }

    /// <summary>处理日期选择的锁定标志，防止循环。</summary>
    private bool _isHandlingDateSelected = false;

    /// <summary>处理日期选择。</summary>
    private void HandleDateSelected(DateTime? date)
    {
        // 防止循环处理
        if (_isHandlingDateSelected) return;
        _isHandlingDateSelected = true;

        try
        {
            if (date is null) return;

            var selectedDate = date.Value.Date;

            if (!_isSelectingEnd)
            {
                // 第一次点击：设置起始日期
                _tempStartDate = selectedDate;
                StartDate = selectedDate;
                EndDate = null;
                _isSelectingEnd = true;
                UpdatePseudoClasses();
            }
            else
            {
                // 第二次点击：设置结束日期
                var start = _tempStartDate ?? selectedDate;
                var end = selectedDate;

                // 确保 start <= end
                if (start > end) (start, end) = (end, start);

                // 检查 MaxRangeDays 限制
                if (MaxRangeDays.HasValue)
                {
                    var days = (end - start).Days + 1;
                    if (days > MaxRangeDays.Value)
                    {
                        // 超出限制，自动调整结束日期
                        end = start.AddDays(MaxRangeDays.Value - 1);
                    }
                }

                StartDate = start;
                EndDate = end;
                _isSelectingEnd = false;
                _tempStartDate = null;

                // 选择完成，关闭 Popup
                CloseDropDown();
            }
        }
        finally
        {
            _isHandlingDateSelected = false;
        }
    }

    #endregion

    #region 公开方法

    /// <summary>打开弹出层。</summary>
    public void OpenDropDown()
    {
        if (IsDropDownOpen) return;
        SetCurrentValue(IsDropDownOpenProperty, true);
    }

    /// <summary>关闭弹出层。</summary>
    public void CloseDropDown()
    {
        if (!IsDropDownOpen) return;
        SetCurrentValue(IsDropDownOpenProperty, false);
    }

    /// <summary>清空选择。</summary>
    public void Clear()
    {
        StartDate = null;
        EndDate = null;
        _isSelectingEnd = false;
        _tempStartDate = null;
        _hoverDate = null;
        UpdatePseudoClasses();
    }

    /// <summary>应用快捷选项。</summary>
    public void ApplyShortcut(DateRangeShortcut shortcut)
    {
        var today = DateTime.Today;

        switch (shortcut)
        {
            case DateRangeShortcut.Today:
                Range = (today, today);
                break;
            case DateRangeShortcut.Yesterday:
                var yesterday = today.AddDays(-1);
                Range = (yesterday, yesterday);
                break;
            case DateRangeShortcut.ThisWeek:
                var monday = today.AddDays(-(int)today.DayOfWeek + (today.DayOfWeek == DayOfWeek.Sunday ? -6 : 1));
                Range = (monday, today);
                break;
            case DateRangeShortcut.LastWeek:
                var lastMonday = today.AddDays(-(int)today.DayOfWeek + (today.DayOfWeek == DayOfWeek.Sunday ? -6 : 1) - 7);
                var lastSunday = lastMonday.AddDays(6);
                Range = (lastMonday, lastSunday);
                break;
            case DateRangeShortcut.ThisMonth:
                var firstDayOfMonth = new DateTime(today.Year, today.Month, 1);
                Range = (firstDayOfMonth, today);
                break;
            case DateRangeShortcut.LastMonth:
                var firstDayOfLastMonth = new DateTime(today.Year, today.Month, 1).AddMonths(-1);
                var lastDayOfLastMonth = firstDayOfLastMonth.AddMonths(1).AddDays(-1);
                Range = (firstDayOfLastMonth, lastDayOfLastMonth);
                break;
            case DateRangeShortcut.Last7Days:
                Range = (today.AddDays(-6), today);
                break;
            case DateRangeShortcut.Last30Days:
                Range = (today.AddDays(-29), today);
                break;
        }

        CloseDropDown();
    }

    #endregion

    #region 键盘处理

    private void OnCalendarPanelKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || e.Key != Key.Escape || !IsDropDownOpen) return;
        StartDate = _committedRange.Start;
        EndDate = _committedRange.End;
        _isSelectingEnd = false;
        _tempStartDate = null;
        SetCurrentValue(IsDropDownOpenProperty, false);
        e.Handled = true;
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Handled) return;

        switch (e.Key)
        {
            case Key.Enter:
            case Key.Space:
                if (!IsDropDownOpen)
                {
                    OpenDropDown();
                    e.Handled = true;
                }
                break;

            case Key.Escape:
                if (IsDropDownOpen)
                {
                    // 还原到上次提交的值
                    StartDate = _committedRange.Start;
                    EndDate = _committedRange.End;
                    _isSelectingEnd = false;
                    _tempStartDate = null;
                    CloseDropDown();
                    e.Handled = true;
                }
                break;

            case Key.F4:
                if (e.KeyModifiers == KeyModifiers.None)
                {
                    if (IsDropDownOpen)
                        CloseDropDown();
                    else
                        OpenDropDown();
                    e.Handled = true;
                }
                break;

            case Key.Delete:
                if (IsClearable && IsDropDownOpen)
                {
                    Clear();
                    e.Handled = true;
                }
                break;
        }
    }

    #endregion

    #region 滚动处理

    private void AttachScrollHandler()
    {
        if (!_isScrollHandlerAttached)
        {
            var scrollViewers = FindAncestorsOfType<ScrollViewer>().ToList();
            if (scrollViewers.Count > 0)
            {
                _parentScrollViewers = scrollViewers;
                foreach (var scrollViewer in scrollViewers)
                {
                    scrollViewer.ScrollChanged += OnParentScrollChanged;
                }
                _isScrollHandlerAttached = true;
            }
        }
    }

    private void DetachScrollHandler()
    {
        if (_isScrollHandlerAttached && _parentScrollViewers != null)
        {
            foreach (var scrollViewer in _parentScrollViewers)
            {
                scrollViewer.ScrollChanged -= OnParentScrollChanged;
            }
            _parentScrollViewers = null;
            _isScrollHandlerAttached = false;
        }
    }

    private void OnParentScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        // 防止重入
        if (_isHandlingScroll) return;
        _isHandlingScroll = true;
        try
        {
            // 如果下拉框刚打开（100ms内），忽略滚动事件
            if (IsDropDownOpen && (DateTime.Now - _lastDropDownOpenTime).TotalMilliseconds < 100)
            {
                return;
            }

            if (IsDropDownOpen && _partPopup != null)
            {
                // 判断 DateRangePicker 控件是否在可视区域内
                var root = TopLevel.GetTopLevel(this) as Visual;
                if (root != null)
                {
                    var topLeft = this.TranslatePoint(new Point(0, 0), root) ?? new Point(0, 0);
                    var pickerBounds = new Rect(topLeft, this.Bounds.Size);
                    var rootBounds = new Rect(0, 0, root.Bounds.Width, root.Bounds.Height);

                    // 如果完全不可见，则关闭下拉
                    if (!rootBounds.Intersects(pickerBounds))
                    {
                        SetCurrentValue(IsDropDownOpenProperty, false);
                        return;
                    }
                }

                // 强制刷新 Popup 位置
                var oldTarget = _partPopup.PlacementTarget;
                _partPopup.PlacementTarget = null;
                _partPopup.PlacementTarget = oldTarget;
                _partPopup.InvalidateVisual();
            }
        }
        finally
        {
            _isHandlingScroll = false;
        }
    }

    private IEnumerable<T> FindAncestorsOfType<T>() where T : class
    {
        var parent = this.GetVisualParent();
        while (parent != null)
        {
            if (parent is T result)
            {
                yield return result;
            }
            parent = parent.GetVisualParent();
        }
    }

    #endregion
}