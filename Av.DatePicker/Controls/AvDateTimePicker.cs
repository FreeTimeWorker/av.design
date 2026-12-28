using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Av.DatePicker.Enums;
using Av.DatePicker.Events;
using Av.TextBox.Controls;
using Av.TextBox.Enums;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvDateTimePicker：Av UI 设计系统的日期时间选择控件。
/// <para>
/// 组合实现（Task C3.2）：基于 <see cref="TemplatedControl"/>，内部组合 <see cref="AvTextBox"/> +
/// <see cref="AvCalendarPanel"/> + <see cref="AvTimePanel"/>。<br/>
/// 左侧日历 + 右侧时间面板，一次性选择日期+时间。<br/>
/// 核心属性：<see cref="SelectedDateTime"/> / <see cref="DateFormat"/> / <see cref="TimeFormat"/> 等；
/// 日期相关属性代理到 <see cref="AvCalendarPanel"/>；时间相关属性代理到 <see cref="AvTimePanel"/>。
/// </para>
/// <para>本类为 partial，详见 <c>AvDateTimePicker.Properties.cs</c> / <c>.Events.cs</c> / <c>.Interaction.cs</c>。</para>
/// </summary>
public partial class AvDateTimePicker : TemplatedControl
{
    #region Static Ctor — 属性联动注册

    static AvDateTimePicker()
    {
        // 核心属性变化 → 联动
        SelectedDateTimeProperty.Changed.AddClassHandler<AvDateTimePicker>((o, e) => o.OnSelectedDateTimeChanged(e));
        DateFormatProperty.Changed.AddClassHandler<AvDateTimePicker>((o, _) => o.RefreshDisplayText());
        TimeFormatProperty.Changed.AddClassHandler<AvDateTimePicker>((o, _) => { o.RefreshDisplayText(); o.UpdatePseudoClasses(); });

        // 日期相关属性 → 转发到 CalendarPanel
        DisplayMonthProperty.Changed.AddClassHandler<AvDateTimePicker>((o, e) => o.OnDisplayMonthChanged(e));
        DisplayModeProperty.Changed.AddClassHandler<AvDateTimePicker>((o, e) => o.OnDisplayModeChanged(e));
        MinDateProperty.Changed.AddClassHandler<AvDateTimePicker>((o, _) => o.SyncToPanels());
        MaxDateProperty.Changed.AddClassHandler<AvDateTimePicker>((o, _) => o.SyncToPanels());
        DisabledDatesProperty.Changed.AddClassHandler<AvDateTimePicker>((o, _) => o.SyncToPanels());
        FirstDayOfWeekProperty.Changed.AddClassHandler<AvDateTimePicker>((o, _) => o.SyncToPanels());
        ShowTodayProperty.Changed.AddClassHandler<AvDateTimePicker>((o, _) => o.UpdatePseudoClasses());
        DateShortcutsProperty.Changed.AddClassHandler<AvDateTimePicker>((o, _) => o.SyncToPanels());

        // 时间相关属性 → 转发到 TimePanel
        MinuteStepProperty.Changed.AddClassHandler<AvDateTimePicker>((o, _) => o.SyncToPanels());
        SecondStepProperty.Changed.AddClassHandler<AvDateTimePicker>((o, _) => o.SyncToPanels());
        Use12HoursProperty.Changed.AddClassHandler<AvDateTimePicker>((o, _) => { o.SyncToPanels(); o.UpdatePseudoClasses(); });
        MinTimeProperty.Changed.AddClassHandler<AvDateTimePicker>((o, _) => o.SyncToPanels());
        MaxTimeProperty.Changed.AddClassHandler<AvDateTimePicker>((o, _) => o.SyncToPanels());
        DisabledTimesProperty.Changed.AddClassHandler<AvDateTimePicker>((o, _) => o.SyncToPanels());
        TimeShortcutsProperty.Changed.AddClassHandler<AvDateTimePicker>((o, _) => o.SyncToPanels());

        // 视觉属性 → 转发到 TextBox
        PlaceholderProperty.Changed.AddClassHandler<AvDateTimePicker>((o, _) => { o.SyncToTextBox(); o.SyncAutomationLabels(); });
        IsClearableProperty.Changed.AddClassHandler<AvDateTimePicker>((o, _) => { o.SyncToTextBox(); o.UpdatePseudoClasses(); });
        HasErrorProperty.Changed.AddClassHandler<AvDateTimePicker>((o, _) => { o.SyncToTextBox(); o.UpdatePseudoClasses(); });
        ErrorMessageProperty.Changed.AddClassHandler<AvDateTimePicker>((o, _) => { o.SyncToTextBox(); o.SyncAutomationLabels(); });

        // 尺寸/变体 → 伪类
        SizeProperty.Changed.AddClassHandler<AvDateTimePicker>((o, _) => o.UpdatePseudoClasses());
        VariantProperty.Changed.AddClassHandler<AvDateTimePicker>((o, _) => o.UpdatePseudoClasses());

        // Popup 状态
        IsDropDownOpenProperty.Changed.AddClassHandler<AvDateTimePicker>((o, e) => o.OnIsDropDownOpenChanged(e));

        // IsEnabled
        IsEnabledProperty.Changed.AddClassHandler<AvDateTimePicker>((o, _) => { o.UpdatePseudoClasses(); o.RefreshEffectiveIsEnabled(); });
    }

    #endregion

    #region Fields

    /// <summary>内部 <see cref="AvTextBox"/> 引用（PART_TextBox）。</summary>
    private AvTextBox? _partTextBox;

    /// <summary>触发按钮（PART_TriggerButton）。</summary>
    private global::Avalonia.Controls.Button? _partTriggerButton;

    /// <summary>弹出层（PART_Popup）。</summary>
    private Popup? _partPopup;

    /// <summary>日历面板（PART_CalendarPanel）。</summary>
    private AvCalendarPanel? _partCalendarPanel;

    /// <summary>时间面板（PART_TimePanel）。</summary>
    private AvTimePanel? _partTimePanel;

    /// <summary>根容器。</summary>
    private Border? _partRoot;

    /// <summary>最近一次成功提交的 SelectedDateTime。</summary>
    private DateTime? _committedDateTimeCache;

    /// <summary>最近一次打开 Popup 的时间。</summary>
    private DateTime _lastDropDownOpenTime = DateTime.MinValue;

    /// <summary>滚动处理 - 支持多个父级ScrollViewer。</summary>
    private bool _isScrollHandlerAttached = false;
    private List<ScrollViewer>? _parentScrollViewers = null;

    /// <summary>防止滚动处理重入。</summary>
    private bool _isHandlingScroll = false;

    #endregion

    #region Ctor

    /// <summary>创建 AvDateTimePicker 实例。</summary>
    public AvDateTimePicker()
    {
        UpdatePseudoClasses();
        _committedDateTime = SelectedDateTime;
        _committedDateTimeCache = SelectedDateTime;
        _effectiveIsEnabled = IsEnabled;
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
            nextName = !string.IsNullOrWhiteSpace(Name) ? Name!.Trim() : "日期时间选择框";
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

    #region 核心联动：SelectedDateTime 变化

    private void OnSelectedDateTimeChanged(AvaloniaPropertyChangedEventArgs e)
    {
        var oldDT = e.OldValue as DateTime?;
        var newDT = e.NewValue as DateTime?;

        // 派生属性刷新
        RefreshDisplayText();
        UpdatePseudoClasses();

        // 同步到内部 AvTextBox
        SyncTextBoxText();

        // 同步到子面板
        SyncToPanels();

        // 派发 SelectedDateTimeChanged
        RaiseEvent(new DateTimeChangedEventArgs(
            SelectedDateTimeChangedEvent,
            this,
            oldDT,
            newDT));
    }

    private void OnDisplayMonthChanged(AvaloniaPropertyChangedEventArgs e)
    {
        if (_partCalendarPanel is not null)
        {
            _partCalendarPanel.DisplayMonth = DisplayMonth;
        }
    }

    private void OnDisplayModeChanged(AvaloniaPropertyChangedEventArgs e)
    {
        if (_partCalendarPanel is not null)
        {
            _partCalendarPanel.DisplayMode = DisplayMode;
        }
        UpdatePseudoClasses();
    }

    private void OnIsDropDownOpenChanged(AvaloniaPropertyChangedEventArgs e)
    {
        var oldOpen = e.OldValue is bool ob && ob;
        var newOpen = e.NewValue is bool nb && nb;

        if (oldOpen == newOpen) return;

        if (newOpen)
        {
            _lastDropDownOpenTime = DateTime.Now;
            RaiseEvent(new RoutedEventArgs(DropDownOpenedEvent, this));
            Dispatcher.UIThread.Post(() => FocusCalendarPanel(), DispatcherPriority.Input);
        }
        else
        {
            _committedDateTime = SelectedDateTime;
            _committedDateTimeCache = SelectedDateTime;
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
        var newText = FormatDateTime(SelectedDateTime, DateFormat, TimeFormat);
        if (_displayText == newText) return;
        var old = _displayText;
        _displayText = newText;
        RaisePropertyChanged(DisplayTextProperty, old, _displayText);
        SyncAutomationLabels();
    }

    /// <summary>格式化日期时间显示文本。</summary>
    private static string FormatDateTime(DateTime? dateTime, string dateFormat, string timeFormat)
    {
        if (dateTime is not DateTime dt) return string.Empty;

        var datePart = dt.ToString(dateFormat, CultureInfo.InvariantCulture);
        var timePart = dt.ToString(timeFormat, CultureInfo.InvariantCulture);
        return string.IsNullOrEmpty(timePart) ? datePart : $"{datePart} {timePart}";
    }

    private void RefreshEffectiveIsEnabled()
    {
        var newVal = IsEnabled;
        if (newVal == _effectiveIsEnabled) return;
        var old = _effectiveIsEnabled;
        _effectiveIsEnabled = newVal;
        RaisePropertyChanged(EffectiveIsEnabledProperty, old, newVal);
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
        _isUpdatingText = true;
        try
        {
            _partTextBox.Text = _displayText;
        }
        finally
        {
            _isUpdatingText = false;
        }
    }

#pragma warning disable CS0414 // Field is assigned but its value is never used — intended as re-entrancy guard for future TextChanged handling
    private bool _isUpdatingText = false;
#pragma warning restore CS0414

    /// <summary>同步到子面板时的锁定标志，防止循环更新。</summary>
    private bool _isSyncingToPanels = false;

    /// <summary>把日期/时间属性同步到子面板。</summary>
    private void SyncToPanels()
    {
        // 防止循环更新
        if (_isSyncingToPanels) return;
        _isSyncingToPanels = true;

        try
        {
            // 日历面板
            if (_partCalendarPanel is not null)
            {
                _partCalendarPanel.SelectedDate = SelectedDateTime?.Date;
                _partCalendarPanel.DisplayMonth = DisplayMonth;
                _partCalendarPanel.DisplayMode = DisplayMode;
                _partCalendarPanel.MinDate = MinDate;
                _partCalendarPanel.MaxDate = MaxDate;
                _partCalendarPanel.DisabledDates = DisabledDates;
                _partCalendarPanel.FirstDayOfWeek = FirstDayOfWeek;
                _partCalendarPanel.Shortcuts = DateShortcuts;
            }

            // 时间面板
            if (_partTimePanel is not null)
            {
                _partTimePanel.SelectedTime = SelectedDateTime?.TimeOfDay;
                _partTimePanel.Format = TimeFormat;
                _partTimePanel.MinuteStep = MinuteStep;
                _partTimePanel.SecondStep = SecondStep;
                _partTimePanel.Use12Hours = Use12Hours;
                _partTimePanel.MinTime = MinTime;
                _partTimePanel.MaxTime = MaxTime;
                _partTimePanel.DisabledTimes = DisabledTimes;
                _partTimePanel.Shortcuts = TimeShortcuts;
            }
        }
        finally
        {
            _isSyncingToPanels = false;
        }
    }

    #endregion

    #region 焦点管理

    /// <summary>焦点切到 <c>PART_CalendarPanel</c>。</summary>
    private void FocusCalendarPanel()
    {
        if (!IsDropDownOpen) return;
        _partCalendarPanel?.Focus();
    }

    #endregion

    #region Pseudo Classes

    private static readonly string[] SizeClasses = { ":size-xs", ":size-sm", ":size-md", ":size-lg" };
    private static readonly string[] VariantClasses = { ":variant-outline", ":variant-filled", ":variant-underline" };

    private void UpdatePseudoClasses()
    {
        // 尺寸
        foreach (var c in SizeClasses) PseudoClasses.Remove(c);
        PseudoClasses.Set(":size-xs", Size == TextBoxSize.XS);
        PseudoClasses.Set(":size-sm", Size == TextBoxSize.SM);
        PseudoClasses.Set(":size-md", Size == TextBoxSize.MD);
        PseudoClasses.Set(":size-lg", Size == TextBoxSize.LG);

        // 变体
        foreach (var c in VariantClasses) PseudoClasses.Remove(c);
        PseudoClasses.Set(":variant-outline", Variant == TextBoxVariant.Outline);
        PseudoClasses.Set(":variant-filled", Variant == TextBoxVariant.Filled);
        PseudoClasses.Set(":variant-underline", Variant == TextBoxVariant.Underline);

        // 状态
        PseudoClasses.Set(":error", HasError);
        PseudoClasses.Set(":readonly", true);
        PseudoClasses.Set(":disabled", !IsEnabled);
        PseudoClasses.Set(":empty", SelectedDateTime is null);
        PseudoClasses.Set(":has-value", SelectedDateTime is not null);
        PseudoClasses.Set(":clearable", IsClearable);
        PseudoClasses.Set(":is-open", IsDropDownOpen);
        PseudoClasses.Set(":use-12-hours", Use12Hours);
        PseudoClasses.Set(":show-seconds", TimeFormat.Contains("ss"));
    }

    #endregion
}