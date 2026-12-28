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
using Av.DatePicker.Models;
using Av.TextBox.Controls;
using Av.TextBox.Enums;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvDatePicker：Av UI 设计系统的日期选择控件。
/// <para>
/// 骨架实现（Task C1.3）：基于 <see cref="TemplatedControl"/>（<b>不</b>继承自 <see cref="AvTextBox"/>，
/// 采用组合模式 —— 内部 <c>PART_TextBox</c> 为 <see cref="AvTextBox"/>，<c>PART_CalendarPanel</c>
/// 为 <see cref="AvCalendarPanel"/>）。<br/>
/// 14 个日期语义属性：<see cref="SelectedDate"/> / <see cref="DisplayMonth"/> /
/// <see cref="DisplayMode"/> / <see cref="Format"/> / <see cref="MinDate"/> / <see cref="MaxDate"/> /
/// <see cref="DisabledDates"/> / <see cref="FirstDayOfWeek"/> / <see cref="ShowToday"/> /
/// <see cref="Placeholder"/> / <see cref="IsClearable"/> / <see cref="IsDropDownOpen"/> /
/// <see cref="Shortcuts"/> / <see cref="TodayHighlightBrush"/>；<br/>
/// 9 个路由事件：<see cref="SelectedDateChanged"/> / <see cref="DateSelected"/> /
/// <see cref="MonthChanged"/> / <see cref="DisplayModeChanged"/> / <see cref="DropDownOpened"/> /
/// <see cref="DropDownClosed"/> / <see cref="MinDateReached"/> / <see cref="MaxDateReached"/> / <see cref="ParseError"/>；<br/>
/// 14 个 PART：Root / InputRow / TextBox / TriggerButton / Popup / CalendarPanel / PanelRoot /
/// Header / PrevButton / HeaderText / NextButton / TodayButton / ClearButton / WeekdayRow /
/// DayGrid / Shortcuts（详见 <c>Av.DatePicker.md</c> §6.1）；<br/>
/// 16 个伪类：<c>:pointerover / :pressed / :focus-within / :disabled / :readonly / :error /
/// :empty / :has-value / :today / :clearable / :show-today / :is-open /
/// :mode-date / :mode-week / :mode-month / :mode-year</c>。
/// </para>
/// <para><b>焦点链</b>：TextBox ↔ TriggerButton，Popup 打开时焦点切到 CalendarPanel；ESC 关闭 Popup 但保留 SelectedDate。</para>
/// </summary>
public partial class AvDatePicker : TemplatedControl
{
    #region Static Ctor — 属性联动注册

    static AvDatePicker()
    {
        // 14 属性变化 → 联动
        SelectedDateProperty.Changed.AddClassHandler<AvDatePicker>((o, e) => o.OnSelectedDateChanged(e));
        DisplayMonthProperty.Changed.AddClassHandler<AvDatePicker>((o, e) => o.OnDisplayMonthChanged(e));
        DisplayModeProperty.Changed.AddClassHandler<AvDatePicker>((o, e) => o.OnDisplayModeChanged(e));
        FormatProperty.Changed.AddClassHandler<AvDatePicker>((o, _) => o.RefreshDisplayText());
        MinDateProperty.Changed.AddClassHandler<AvDatePicker>((o, _) => o.RefreshBoundaryDerived());
        MaxDateProperty.Changed.AddClassHandler<AvDatePicker>((o, _) => o.RefreshBoundaryDerived());
        DisabledDatesProperty.Changed.AddClassHandler<AvDatePicker>((o, _) => o.RefreshBoundaryDerived());

        // 5 面板配置属性变化
        FirstDayOfWeekProperty.Changed.AddClassHandler<AvDatePicker>((o, _) => { /* 转发至 CalendarPanel */ });
        ShowTodayProperty.Changed.AddClassHandler<AvDatePicker>((o, _) => o.UpdatePseudoClasses());
        PlaceholderProperty.Changed.AddClassHandler<AvDatePicker>((o, _) => { o.SyncToTextBox(); o.SyncAutomationLabels(); });
        IsClearableProperty.Changed.AddClassHandler<AvDatePicker>((o, _) => { o.SyncToTextBox(); o.UpdatePseudoClasses(); });
        IsDropDownOpenProperty.Changed.AddClassHandler<AvDatePicker>((o, e) => o.OnIsDropDownOpenChanged(e));

        // 复用枚举 / 错误态
        SizeProperty.Changed.AddClassHandler<AvDatePicker>((o, _) => o.UpdatePseudoClasses());
        VariantProperty.Changed.AddClassHandler<AvDatePicker>((o, _) => o.UpdatePseudoClasses());
        HasErrorProperty.Changed.AddClassHandler<AvDatePicker>((o, _) => { o.SyncToTextBox(); o.UpdatePseudoClasses(); });
        ErrorMessageProperty.Changed.AddClassHandler<AvDatePicker>((o, _) => { o.SyncToTextBox(); o.SyncAutomationLabels(); });

        // 画刷
        TodayHighlightBrushProperty.Changed.AddClassHandler<AvDatePicker>((o, _) => { /* 转发至 CalendarPanel */ });

        // 继承 FlowDirection 变化 → 视觉镜像
        FlowDirectionProperty.Changed.AddClassHandler<AvDatePicker>((o, _) => o.UpdatePseudoClasses());

        // 继承 IsEnabled 变化
        IsEnabledProperty.Changed.AddClassHandler<AvDatePicker>((o, _) => { o.UpdatePseudoClasses(); o.RefreshEffectiveIsEnabled(); });
    }

    #endregion

    #region Fields

    /// <summary>内部 <see cref="AvTextBox"/> 引用（PART_TextBox），由 <see cref="OnApplyTemplate"/> 赋值。</summary>
    private AvTextBox? _partTextBox;

    /// <summary>触发按钮（PART_TriggerButton）。</summary>
    private global::Avalonia.Controls.Button? _partTriggerButton;

    /// <summary>点击覆盖层（PART_ClickOverlay）。</summary>
    private global::Avalonia.Controls.Button? _partClickOverlay;

    /// <summary>弹出层（PART_Popup）。</summary>
    private Popup? _partPopup;

    /// <summary>日历面板（PART_CalendarPanel，Task C1.2 提供的纯呈现层）。</summary>
    private AvCalendarPanel? _partCalendarPanel;

    /// <summary>14 个 PART 的引用集合（详见 <c>Av.DatePicker.md</c> §6.1）。</summary>
    private Border? _partRoot;
    private Panel? _partInputRow;
    private Border? _partPanelRoot;
    private Panel? _partHeader;
    private global::Avalonia.Controls.Button? _partPrevButton;
    private TextBlock? _partHeaderText;
    private global::Avalonia.Controls.Button? _partNextButton;
    private global::Avalonia.Controls.Button? _partTodayButton;
    private global::Avalonia.Controls.Button? _partClearButton;
    private ItemsControl? _partWeekdayRow;
    private ItemsControl? _partDayGrid;
    private ItemsControl? _partShortcuts;

    /// <summary>最近一次成功提交（失焦/Enter/关闭面板）的 SelectedDate。</summary>
    private DateTime? _committedDateCache;

    /// <summary>滚动处理 - 支持多个父级ScrollViewer。</summary>
    private bool _isScrollHandlerAttached = false;
    private List<ScrollViewer>? _parentScrollViewers = null;

    /// <summary>最近一次打开 Popup 的时间。</summary>
    private DateTime _lastDropDownOpenTime = DateTime.MinValue;

    #endregion

    #region Ctor

    /// <summary>创建 AvDatePicker 实例。</summary>
    public AvDatePicker()
    {
        UpdatePseudoClasses();
        _committedDate = SelectedDate;
        _committedDateCache = SelectedDate;
        _effectiveIsEnabled = IsEnabled;
        RefreshDisplayText();
        RefreshBoundaryDerived();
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
            nextName = !string.IsNullOrWhiteSpace(Name) ? Name!.Trim() : "日期选择框";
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

    #region 核心联动：SelectedDate / DisplayMonth / DisplayMode 变化

    private void OnSelectedDateChanged(AvaloniaPropertyChangedEventArgs e)
    {
        var oldD = e.OldValue as DateTime?;
        var newD = e.NewValue as DateTime?;

        // 派生属性刷新
        RefreshBoundaryDerived();
        RefreshDisplayText();
        UpdatePseudoClasses();

        // 同步到内部 AvTextBox
        SyncTextBoxText();

        // 触界检测 → 派发 MinDateReached / MaxDateReached
        if (MinDate is DateTime mn && newD is DateTime ndMin && oldD != mn && ndMin.Date == mn.Date)
        {
            RaiseEvent(new RoutedEventArgs(MinDateReachedEvent, this));
        }
        if (MaxDate is DateTime mx && newD is DateTime ndMax && oldD != mx && ndMax.Date == mx.Date)
        {
            RaiseEvent(new RoutedEventArgs(MaxDateReachedEvent, this));
        }

        // 自动跟随：SelectedDate 落出 DisplayMonth → 翻月
        if (newD is DateTime nd)
        {
            var newMonth = new DateTime(nd.Year, nd.Month, 1);
            var curMonth = new DateTime(DisplayMonth.Year, DisplayMonth.Month, 1);
            if (newMonth != curMonth)
            {
                SetCurrentValue(DisplayMonthProperty, newMonth);
                // SetCurrentValue 会触发 OnDisplayMonthChanged，故不在此处再派 MonthChanged
            }
        }

        // 转发到 CalendarPanel
        if (_partCalendarPanel is not null)
        {
            _partCalendarPanel.SelectedDate = newD;
        }

        // 派发 SelectedDateChanged（曾注册但从未触发；编程式/绑定变更同样走此路径）
        RaiseEvent(new DateChangedEventArgs(SelectedDateChangedEvent, this, oldD, newD));
    }

    private void OnDisplayMonthChanged(AvaloniaPropertyChangedEventArgs e)
    {
        var oldM = e.OldValue is DateTime od ? new DateTime(od.Year, od.Month, 1) : DateTime.Today;
        var newM = e.NewValue is DateTime nd ? new DateTime(nd.Year, nd.Month, 1) : DateTime.Today;

        if (oldM == newM) return;

        var delta = (newM.Year - oldM.Year) * 12 + (newM.Month - oldM.Month);

        // 派发 MonthChanged
        RaiseEvent(new MonthChangedEventArgs(MonthChangedEvent, this, oldM, newM, delta));

        // 转发到 CalendarPanel
        if (_partCalendarPanel is not null)
        {
            _partCalendarPanel.DisplayMonth = newM;
        }
    }

    private void OnDisplayModeChanged(AvaloniaPropertyChangedEventArgs e)
    {
        var oldMode = e.OldValue is DatePickerMode om ? om : DatePickerMode.Date;
        var newMode = e.NewValue is DatePickerMode nm ? nm : DatePickerMode.Date;

        if (oldMode == newMode) return;

        RaiseEvent(new DisplayModeChangedEventArgs(DisplayModeChangedEvent, this, oldMode, newMode));
        UpdatePseudoClasses();
        RefreshDisplayText(); // DisplayMode 影响 DisplayText 格式（如 Month 模式 "yyyy年M月"）

        // 转发到 CalendarPanel
        if (_partCalendarPanel is not null)
        {
            _partCalendarPanel.DisplayMode = newMode;
        }
    }

    private void OnIsDropDownOpenChanged(AvaloniaPropertyChangedEventArgs e)
    {
        var oldOpen = e.OldValue is bool ob && ob;
        var newOpen = e.NewValue is bool nb && nb;

        if (oldOpen == newOpen) return;

        // 打开时派发 DropDownOpened；关闭时提交 + 派发 DropDownClosed
        if (newOpen)
        {
            _lastDropDownOpenTime = DateTime.Now;
            RaiseEvent(new RoutedEventArgs(DropDownOpenedEvent, this));
            // 打开 Popup 时：聚焦到 CalendarPanel
            Dispatcher.UIThread.Post(() => FocusCalendarPanel(), DispatcherPriority.Input);
        }
        else
        {
            // 关闭 Popup：更新 CommittedDate
            _committedDate = SelectedDate;
            _committedDateCache = SelectedDate;
            RaiseEvent(new RoutedEventArgs(DropDownClosedEvent, this));
            // 关闭后：焦点回到 PART_TextBox
            Dispatcher.UIThread.Post(() => _partTextBox?.Focus(), DispatcherPriority.Input);
        }
        UpdatePseudoClasses();
        SyncAutomationStatus();
    }

    #endregion

    #region 派生属性刷新

    private void RefreshDisplayText()
    {
        var newText = FormatDisplayText(SelectedDate, DisplayMode, Format);
        if (_displayText == newText) return;
        var old = _displayText;
        _displayText = newText;
        RaisePropertyChanged(DisplayTextProperty, old, _displayText);
        SyncAutomationLabels();
    }

    /// <summary>根据 DisplayMode 格式化显示文本。</summary>
    private static string FormatDisplayText(DateTime? date, DatePickerMode mode, string format)
    {
        if (date is not DateTime d) return string.Empty;

        return mode switch
        {
            DatePickerMode.Week => $"{d.Year}年 第{GetWeekOfYear(d)}周",
            DatePickerMode.Month => $"{d.Year}年{d.Month}月",
            DatePickerMode.Year => $"{d.Year}年",
            _ => FormatDate(d, format),
        };
    }

    private static int GetWeekOfYear(DateTime date)
    {
        var dayOfYear = date.DayOfYear;
        var firstDayOfWeek = System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
        var firstDayOfYear = new DateTime(date.Year, 1, 1);
        var offset = (int)firstDayOfYear.DayOfWeek - (int)firstDayOfWeek;
        if (offset < 0) offset += 7;
        return (dayOfYear + offset - 1) / 7 + 1;
    }

    private void RefreshBoundaryDerived()
    {
        var newIsToday = SelectedDate is DateTime sd && sd.Date == DateTime.Today.Date;
        var newAtMin = MinDate is DateTime mn && SelectedDate is DateTime sdMin && sdMin.Date == mn.Date;
        var newAtMax = MaxDate is DateTime mx && SelectedDate is DateTime sdMax && sdMax.Date == mx.Date;
        var newValid = ComputeIsValid();

        if (newIsToday != _isToday)
        {
            var old = _isToday;
            _isToday = newIsToday;
            RaisePropertyChanged(IsTodayProperty, old, _isToday);
        }
        if (newAtMin != _isAtMinDate)
        {
            var old = _isAtMinDate;
            _isAtMinDate = newAtMin;
            RaisePropertyChanged(IsAtMinDateProperty, old, _isAtMinDate);
        }
        if (newAtMax != _isAtMaxDate)
        {
            var old = _isAtMaxDate;
            _isAtMaxDate = newAtMax;
            RaisePropertyChanged(IsAtMaxDateProperty, old, _isAtMaxDate);
        }
        if (newValid != _isValid)
        {
            var old = _isValid;
            _isValid = newValid;
            RaisePropertyChanged(IsValidProperty, old, _isValid);
        }
        UpdatePseudoClasses();
    }

    private bool ComputeIsValid()
    {
        if (SelectedDate is not DateTime sd) return true;
        if (MinDate is DateTime mn && sd.Date < mn.Date) return false;
        if (MaxDate is DateTime mx && sd.Date > mx.Date) return false;
        if (DisabledDates is not null)
        {
            foreach (var d in DisabledDates)
            {
                if (d.Date == sd.Date) return false;
            }
        }
        return true;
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

    #region 同步到内部 AvTextBox / 解析辅助

    /// <summary>把占位 / 清空 / 错误态代理到内部 <c>PART_TextBox</c>。</summary>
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

    private bool _isUpdatingText = false;

    /// <summary>将 <see cref="DateTime"/> 格式化为字符串（使用 <see cref="Format"/>）。</summary>
    public static string FormatDate(DateTime d, string format)
    {
        try
        {
            return d.ToString(format, CultureInfo.InvariantCulture);
        }
        catch
        {
            return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
    }

    /// <summary>尝试解析文本为 <see cref="DateTime"/>，失败返回 <c>false</c> 并填充错误信息。</summary>
    public bool TryParseDate(string text, out DateTime? value, out string? errorMessage, out Exception? exception)
    {
        value = null;
        errorMessage = null;
        exception = null;

        if (string.IsNullOrWhiteSpace(text)) return true;

        try
        {
            value = DateTime.ParseExact(text, Format, CultureInfo.InvariantCulture);
            return true;
        }
        catch (FormatException fe)
        {
            // 回退到通用解析
            try
            {
                if (DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out var parsed))
                {
                    value = parsed;
                    return true;
                }
            }
            catch
            {
                // 忽略回退异常，使用原始异常
            }
            errorMessage = $"无法按格式 \"{Format}\" 解析 \"{text}\"";
            exception = fe;
            return false;
        }
    }

    #endregion

    #region 焦点管理

    /// <summary>焦点切到 <c>PART_CalendarPanel</c>（由 <see cref="OnIsDropDownOpenChanged"/> 异步调用）。</summary>
    private void FocusCalendarPanel()
    {
        if (!IsDropDownOpen) return;
        _partCalendarPanel?.Focus();
    }

    #endregion

    #region Pseudo Classes

    private static readonly string[] SizeClasses = { ":size-xs", ":size-sm", ":size-md", ":size-lg" };
    private static readonly string[] VariantClasses = { ":variant-outline", ":variant-filled", ":variant-underline" };
    private static readonly string[] ModeClasses = { ":mode-date", ":mode-week", ":mode-month", ":mode-year" };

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

        // 模式
        foreach (var c in ModeClasses) PseudoClasses.Remove(c);
        PseudoClasses.Set(":mode-date", DisplayMode == DatePickerMode.Date);
        PseudoClasses.Set(":mode-week", DisplayMode == DatePickerMode.Week);
        PseudoClasses.Set(":mode-month", DisplayMode == DatePickerMode.Month);
        PseudoClasses.Set(":mode-year", DisplayMode == DatePickerMode.Year);

        // 状态
        PseudoClasses.Set(":error", HasError);
        PseudoClasses.Set(":readonly", true); // 始终只读
        PseudoClasses.Set(":disabled", !IsEnabled);
        PseudoClasses.Set(":empty", SelectedDate is null);
        PseudoClasses.Set(":has-value", SelectedDate is not null);
        PseudoClasses.Set(":today", _isToday);
        PseudoClasses.Set(":clearable", IsClearable);
        PseudoClasses.Set(":show-today", ShowToday);
        PseudoClasses.Set(":is-open", IsDropDownOpen);
    }

    #endregion
}
