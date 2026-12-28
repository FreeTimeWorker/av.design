using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Av.DatePicker.Events;
using Av.TextBox.Enums;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvDateRangePicker：Av UI 设计系统的日期范围选择控件。
/// <para>
/// 组合实现：基于 <see cref="TemplatedControl"/>，内部组合 <see cref="Av.TextBox.Controls.AvTextBox"/> +
/// 双 <see cref="AvCalendarPanel"/> 面板。<br/>
/// 支持选择日期范围、快捷选项、范围限制等功能。
/// </para>
/// <para>本类为 partial，详见 <c>AvDateRangePicker.Properties.cs</c> / <c>.Events.cs</c> / <c>.Interaction.cs</c>。</para>
/// </summary>
public partial class AvDateRangePicker : TemplatedControl
{
    #region Static Ctor — 属性联动注册

    static AvDateRangePicker()
    {
        // 核心属性变化 → 联动
        StartDateProperty.Changed.AddClassHandler<AvDateRangePicker>((o, e) => o.OnStartDateChanged(e));
        EndDateProperty.Changed.AddClassHandler<AvDateRangePicker>((o, e) => o.OnEndDateChanged(e));
        FormatProperty.Changed.AddClassHandler<AvDateRangePicker>((o, _) => o.RefreshDisplayText());
        SeparatorProperty.Changed.AddClassHandler<AvDateRangePicker>((o, _) => o.RefreshDisplayText());

        // 范围属性
        MinDateProperty.Changed.AddClassHandler<AvDateRangePicker>((o, _) => o.SyncToPanels());
        MaxDateProperty.Changed.AddClassHandler<AvDateRangePicker>((o, _) => o.SyncToPanels());
        MaxRangeDaysProperty.Changed.AddClassHandler<AvDateRangePicker>((o, _) => o.SyncToPanels());
        DisabledDatesProperty.Changed.AddClassHandler<AvDateRangePicker>((o, _) => o.SyncToPanels());
        FirstDayOfWeekProperty.Changed.AddClassHandler<AvDateRangePicker>((o, _) => o.SyncToPanels());
        ShowTodayProperty.Changed.AddClassHandler<AvDateRangePicker>((o, _) => o.UpdatePseudoClasses());
        ShortcutsProperty.Changed.AddClassHandler<AvDateRangePicker>((o, _) => o.SyncToPanels());

        // 视觉属性
        PlaceholderProperty.Changed.AddClassHandler<AvDateRangePicker>((o, _) => { o.SyncToTextBox(); o.SyncAutomationLabels(); });
        IsClearableProperty.Changed.AddClassHandler<AvDateRangePicker>((o, _) => { o.SyncToTextBox(); o.UpdatePseudoClasses(); });
        HasErrorProperty.Changed.AddClassHandler<AvDateRangePicker>((o, _) => { o.SyncToTextBox(); o.UpdatePseudoClasses(); });
        ErrorMessageProperty.Changed.AddClassHandler<AvDateRangePicker>((o, _) => { o.SyncToTextBox(); o.SyncAutomationLabels(); });

        // Popup 状态
        IsDropDownOpenProperty.Changed.AddClassHandler<AvDateRangePicker>((o, e) => o.OnIsDropDownOpenChanged(e));

        // IsEnabled
        IsEnabledProperty.Changed.AddClassHandler<AvDateRangePicker>((o, _) => o.UpdatePseudoClasses());
    }

    #endregion

    #region Fields

    /// <summary>内部 <see cref="Av.TextBox.Controls.AvTextBox"/> 引用（PART_TextBox）。</summary>
    private Av.TextBox.Controls.AvTextBox? _partTextBox;

    /// <summary>触发按钮（PART_TriggerButton）。</summary>
    private Button? _partTriggerButton;

    /// <summary>弹出层（PART_Popup）。</summary>
    private Popup? _partPopup;

    /// <summary>左侧日历面板（PART_LeftCalendar）。</summary>
    private AvCalendarPanel? _partLeftCalendar;

    /// <summary>右侧日历面板（PART_RightCalendar）。</summary>
    private AvCalendarPanel? _partRightCalendar;

    /// <summary>根容器。</summary>
    private Border? _partRoot;

    /// <summary>最近一次成功提交的范围。</summary>
    private (DateTime? Start, DateTime? End) _committedRange;

    /// <summary>是否正在选择结束日期。</summary>
    private bool _isSelectingEnd;

    /// <summary>临时起始日期（在选择结束日期过程中）。</summary>
    private DateTime? _tempStartDate;

    /// <summary>鼠标悬停日期（用于范围预览）。</summary>
    private DateTime? _hoverDate;

    /// <summary>最近一次打开 Popup 的时间。</summary>
    private DateTime _lastDropDownOpenTime = DateTime.MinValue;

    /// <summary>滚动处理 - 支持多个父级ScrollViewer。</summary>
    private bool _isScrollHandlerAttached = false;
    private System.Collections.Generic.List<ScrollViewer>? _parentScrollViewers = null;

    /// <summary>防止滚动处理重入。</summary>
    private bool _isHandlingScroll = false;

    #endregion

    #region Ctor

    /// <summary>创建 AvDateRangePicker 实例。</summary>
    public AvDateRangePicker()
    {
        UpdatePseudoClasses();
        RefreshDisplayText();
        SyncAutomationLabels();
        SyncAutomationStatus();
    }

    private string? _autoAutomationName;
    private string? _autoItemStatus;
    private string? _autoHelpText;

    private void SyncAutomationLabels()
    {
        var currentName = AutomationProperties.GetName(this);
        var currentHelp = AutomationProperties.GetHelpText(this);

        var placeholder = string.IsNullOrWhiteSpace(Placeholder) ? null : Placeholder!.Trim();
        var display = string.IsNullOrWhiteSpace(DisplayText) ? null : DisplayText.Trim();
        var error = string.IsNullOrWhiteSpace(ErrorMessage) ? null : ErrorMessage!.Trim();
        string nextName;
        string? nextHelp;
        if (placeholder != null)
        {
            nextName = placeholder;
            nextHelp = error ?? display;
        }
        else if (display != null)
        {
            nextName = display;
            nextHelp = error;
        }
        else
        {
            nextName = !string.IsNullOrWhiteSpace(Name) ? Name!.Trim() : "日期范围选择框";
            nextHelp = error;
        }

        if (string.IsNullOrEmpty(currentName) || currentName == _autoAutomationName)
        {
            _autoAutomationName = nextName;
            if (currentName != nextName) AutomationProperties.SetName(this, nextName);
        }

        if (string.IsNullOrEmpty(currentHelp) || currentHelp == _autoHelpText)
        {
            _autoHelpText = nextHelp;
            if (nextHelp == null)
            {
                if (!string.IsNullOrEmpty(currentHelp)) AutomationProperties.SetHelpText(this, string.Empty);
            }
            else if (currentHelp != nextHelp)
            {
                AutomationProperties.SetHelpText(this, nextHelp);
            }
        }
    }

    private void SyncAutomationStatus()
    {
        var current = AutomationProperties.GetItemStatus(this);
        if (!string.IsNullOrEmpty(current) && current != _autoItemStatus) return;

        var next = IsDropDownOpen ? "已展开" : "已折叠";
        _autoItemStatus = next;
        if (current != next) AutomationProperties.SetItemStatus(this, next);
    }

    #endregion

    #region 核心联动：日期范围变化

    private void OnStartDateChanged(AvaloniaPropertyChangedEventArgs e)
    {
        var oldDate = e.OldValue as DateTime?;
        var newDate = e.NewValue as DateTime?;

        RefreshDisplayText();
        SyncTextBoxText();
        UpdatePseudoClasses();
        SyncToPanels();

        // 派发 StartDateChanged
        RaiseEvent(new DateChangedEventArgs(
            StartDateChangedEvent,
            this,
            oldDate,
            newDate));

        // 派发 RangeChanged
        RaiseRangeChangedEvent(oldDate, newDate, EndDate, EndDate);
    }

    private void OnEndDateChanged(AvaloniaPropertyChangedEventArgs e)
    {
        var oldDate = e.OldValue as DateTime?;
        var newDate = e.NewValue as DateTime?;

        RefreshDisplayText();
        SyncTextBoxText();
        UpdatePseudoClasses();
        SyncToPanels();

        // 派发 EndDateChanged
        RaiseEvent(new DateChangedEventArgs(
            EndDateChangedEvent,
            this,
            oldDate,
            newDate));

        // 派发 RangeChanged
        RaiseRangeChangedEvent(StartDate, StartDate, oldDate, newDate);
    }

    private void RaiseRangeChangedEvent(
        DateTime? oldStart, DateTime? newStart,
        DateTime? oldEnd, DateTime? newEnd)
    {
        // 只有当起始或结束日期真正变化时才派发
        if (oldStart != newStart || oldEnd != newEnd)
        {
            RaiseEvent(new DateRangeChangedEventArgs(
                RangeChangedEvent,
                this,
                oldStart, newStart,
                oldEnd, newEnd));
        }
    }

    private void OnIsDropDownOpenChanged(AvaloniaPropertyChangedEventArgs e)
    {
        var oldOpen = e.OldValue is bool ob && ob;
        var newOpen = e.NewValue is bool nb && nb;

        if (oldOpen == newOpen) return;

        if (newOpen)
        {
            // 记录打开时间
            _lastDropDownOpenTime = DateTime.Now;
            // 打开 Popup：记录当前范围，重置选择状态
            _committedRange = (StartDate, EndDate);
            _isSelectingEnd = false;
            _tempStartDate = null;
            _hoverDate = null;
            // 标记需要初始化面板月份
            _hasInitializedPanelMonths = false;
            // 同步面板状态（此时会设置 DisplayMonth）
            SyncToPanels();
            _hasInitializedPanelMonths = true;
            RaiseEvent(new RoutedEventArgs(DropDownOpenedEvent, this));
            Dispatcher.UIThread.Post(() => FocusCalendar(), DispatcherPriority.Input);
        }
        else
        {
            // 关闭 Popup：确认选择
            _committedRange = (StartDate, EndDate);
            _isSelectingEnd = false;
            _tempStartDate = null;
            _hoverDate = null;
            _hasInitializedPanelMonths = false;
            RaiseEvent(new RoutedEventArgs(DropDownClosedEvent, this));
            Dispatcher.UIThread.Post(() => _partTextBox?.Focus(), DispatcherPriority.Input);
        }
        UpdatePseudoClasses();
        SyncAutomationStatus();
    }

    #endregion

    #region 派生属性刷新

    private void RefreshDisplayText()
    {
        var newText = FormatRange(StartDate, EndDate, Format, Separator);
        if (_displayText == newText) return;
        var old = _displayText;
        _displayText = newText;
        RaisePropertyChanged(DisplayTextProperty, old, _displayText);
        SyncAutomationLabels();
    }

    /// <summary>格式化日期范围显示文本。</summary>
    private static string FormatRange(DateTime? start, DateTime? end, string format, string separator)
    {
        if (start is null && end is null) return string.Empty;
        if (start is not null && end is null)
            return start.Value.ToString(format);
        if (start is null && end is not null)
            return end.Value.ToString(format);

        return $"{start!.Value.ToString(format)}{separator}{end!.Value.ToString(format)}";
    }

    #endregion

    #region 同步到子控件

    /// <summary>把视觉属性代理到内部 <c>PART_TextBox</c>。</summary>
    private void SyncToTextBox()
    {
        if (_partTextBox is null) return;
        _partTextBox.Placeholder = Placeholder;
        _partTextBox.IsClearable = IsClearable;
        _partTextBox.HasError = HasError;
        _partTextBox.ErrorMessage = ErrorMessage;
    }

    /// <summary>把当前 <c>DisplayText</c> 同步到 <c>PART_TextBox.Text</c>。</summary>
    private void SyncTextBoxText()
    {
        if (_partTextBox is null) return;
        _partTextBox.Text = _displayText;
    }

    /// <summary>同步到子面板时的锁定标志，防止循环更新。</summary>
    private bool _isSyncingToPanels = false;

    /// <summary>是否已经初始化过面板的 DisplayMonth。</summary>
    private bool _hasInitializedPanelMonths = false;

    /// <summary>把日期范围属性同步到子面板。</summary>
    private void SyncToPanels()
    {
        // 防止循环更新
        if (_isSyncingToPanels) return;
        _isSyncingToPanels = true;

        try
        {
            // 只有在下拉框关闭时或首次打开时，才更新 DisplayMonth
            // 选择过程中不改变面板显示月份，让用户保持当前视图
            bool shouldUpdateDisplayMonth = !IsDropDownOpen || !_hasInitializedPanelMonths;

            // 计算左侧面板显示月份
            DateTime leftDisplayMonth;
            if (StartDate.HasValue)
            {
                // 有起始日期时，显示起始日期所在月份
                leftDisplayMonth = new DateTime(StartDate.Value.Year, StartDate.Value.Month, 1);
            }
            else
            {
                // 无起始日期时，显示当前月
                leftDisplayMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            }

            // 计算右侧面板显示月份
            // 默认是左侧 +1 个月
            DateTime rightDisplayMonth = leftDisplayMonth.AddMonths(1);

            // 如果有结束日期，且结束日期不在左侧月份或右侧（左侧+1）月份，
            // 则右侧面板显示结束日期所在月份
            if (EndDate.HasValue)
            {
                var endDateMonth = new DateTime(EndDate.Value.Year, EndDate.Value.Month, 1);
                if (endDateMonth > rightDisplayMonth)
                {
                    // 结束日期在右侧面板之后，右侧面板显示结束日期所在月份
                    rightDisplayMonth = endDateMonth;
                }
            }

            // 左侧日历
            if (_partLeftCalendar is not null)
            {
                if (shouldUpdateDisplayMonth)
                {
                    _partLeftCalendar.DisplayMonth = leftDisplayMonth;
                }

                // 范围选择模式：不设置 SelectedDate，只使用范围属性
                // 这样可以避免单独的选中状态显示
                _partLeftCalendar.SelectedDate = null;
                _partLeftCalendar.RangeStartDate = _tempStartDate ?? StartDate;
                _partLeftCalendar.RangeEndDate = EndDate;
                _partLeftCalendar.HoverDate = _isSelectingEnd ? _hoverDate : null;
                _partLeftCalendar.MinDate = MinDate;
                _partLeftCalendar.MaxDate = MaxDate;
                _partLeftCalendar.DisabledDates = DisabledDates;
                _partLeftCalendar.FirstDayOfWeek = FirstDayOfWeek;
                _partLeftCalendar.ShowToday = ShowToday;
            }

            // 右侧日历
            if (_partRightCalendar is not null)
            {
                if (shouldUpdateDisplayMonth)
                {
                    _partRightCalendar.DisplayMonth = rightDisplayMonth;
                }

                // 范围选择模式：不设置 SelectedDate，只使用范围属性
                _partRightCalendar.SelectedDate = null;
                _partRightCalendar.RangeStartDate = _tempStartDate ?? StartDate;
                _partRightCalendar.RangeEndDate = EndDate;
                _partRightCalendar.HoverDate = _isSelectingEnd ? _hoverDate : null;
                _partRightCalendar.MinDate = MinDate;
                _partRightCalendar.MaxDate = MaxDate;
                _partRightCalendar.DisabledDates = DisabledDates;
                _partRightCalendar.FirstDayOfWeek = FirstDayOfWeek;
                _partRightCalendar.ShowToday = ShowToday;
            }
        }
        finally
        {
            _isSyncingToPanels = false;
        }
    }

    #endregion

    #region 焦点管理

    /// <summary>焦点切到 <c>PART_LeftCalendar</c>。</summary>
    private void FocusCalendar()
    {
        if (!IsDropDownOpen) return;
        _partLeftCalendar?.Focus();
    }

    #endregion

    #region Pseudo Classes

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":disabled", !IsEnabled);
        PseudoClasses.Set(":error", HasError);
        PseudoClasses.Set(":is-open", IsDropDownOpen);
        PseudoClasses.Set(":empty", StartDate is null && EndDate is null);
        PseudoClasses.Set(":has-range", StartDate is not null && EndDate is not null);
        PseudoClasses.Set(":selecting-end", _isSelectingEnd);
        PseudoClasses.Set(":clearable", IsClearable);
    }

    #endregion
}