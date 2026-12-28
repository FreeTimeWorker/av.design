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
/// AvTimePicker：Av UI 设计系统的时间选择控件。
/// <para>
/// 骨架实现（Task C2.3）：基于 <see cref="TemplatedControl"/>（<b>不</b>继承自 <see cref="AvTextBox"/>，
/// 采用组合模式 —— 内部 <c>PART_TextBox</c> 为 <see cref="AvTextBox"/>，<c>PART_TimePanel</c>
/// 为 <see cref="AvTimePanel"/>）。<br/>
/// 12 个时间语义属性：<see cref="SelectedTime"/> / <see cref="Format"/> / <see cref="MinuteStep"/> /
/// <see cref="SecondStep"/> / <see cref="Use12Hours"/> / <see cref="MinTime"/> / <see cref="MaxTime"/> /
/// <see cref="DisabledTimes"/> / <see cref="Placeholder"/> / <see cref="IsClearable"/> /
/// <see cref="IsDropDownOpen"/> / <see cref="Shortcuts"/>；<br/>
/// 7 个路由事件：<see cref="SelectedTimeChanged"/> / <see cref="TimeSelected"/> /
/// <see cref="DropDownOpened"/> / <see cref="DropDownClosed"/> / <see cref="MinTimeReached"/> /
/// <see cref="MaxTimeReached"/> / <see cref="ParseError"/>；<br/>
/// 7 个 PART：Root / TextBox / TriggerButton / Popup / TimePanel / ClearButton / Shortcuts
/// （详见 <c>Av.DatePicker.md</c> §6.1）；<br/>
/// 12 个伪类：<c>:pointerover / :focus-within / :disabled / :readonly / :error /
/// :empty / :has-value / :clearable / :is-open / :use-12-hours / :show-seconds /
/// :size-* / :variant-*</c>。
/// </para>
/// <para><b>焦点链</b>：TextBox ↔ TriggerButton，Popup 打开时焦点切到 TimePanel；ESC 关闭 Popup 但保留 SelectedTime。</para>
/// </summary>
public partial class AvTimePicker : TemplatedControl
{
    #region Static Ctor — 属性联动注册

    static AvTimePicker()
    {
        // 12 属性变化 → 联动
        SelectedTimeProperty.Changed.AddClassHandler<AvTimePicker>((o, e) => o.OnSelectedTimeChanged(e));
        FormatProperty.Changed.AddClassHandler<AvTimePicker>((o, _) => { o.RefreshDisplayText(); o.UpdatePseudoClasses(); });
        MinuteStepProperty.Changed.AddClassHandler<AvTimePicker>((o, _) => o.SyncToTimePanel());
        SecondStepProperty.Changed.AddClassHandler<AvTimePicker>((o, _) => o.SyncToTimePanel());
        Use12HoursProperty.Changed.AddClassHandler<AvTimePicker>((o, _) => { o.SyncToTimePanel(); o.UpdatePseudoClasses(); });
        MinTimeProperty.Changed.AddClassHandler<AvTimePicker>((o, _) => { o.RefreshBoundaryDerived(); o.SyncToTimePanel(); });
        MaxTimeProperty.Changed.AddClassHandler<AvTimePicker>((o, _) => { o.RefreshBoundaryDerived(); o.SyncToTimePanel(); });
        DisabledTimesProperty.Changed.AddClassHandler<AvTimePicker>((o, _) => o.SyncToTimePanel());

        // 面板配置属性变化
        PlaceholderProperty.Changed.AddClassHandler<AvTimePicker>((o, _) => { o.SyncToTextBox(); o.SyncAutomationLabels(); });
        IsClearableProperty.Changed.AddClassHandler<AvTimePicker>((o, _) => { o.SyncToTextBox(); o.UpdatePseudoClasses(); });
        IsDropDownOpenProperty.Changed.AddClassHandler<AvTimePicker>((o, e) => o.OnIsDropDownOpenChanged(e));
        ShortcutsProperty.Changed.AddClassHandler<AvTimePicker>((o, _) => o.SyncToTimePanel());

        // 复用枚举 / 错误态
        SizeProperty.Changed.AddClassHandler<AvTimePicker>((o, _) => o.UpdatePseudoClasses());
        VariantProperty.Changed.AddClassHandler<AvTimePicker>((o, _) => o.UpdatePseudoClasses());
        HasErrorProperty.Changed.AddClassHandler<AvTimePicker>((o, _) => { o.SyncToTextBox(); o.UpdatePseudoClasses(); });
        ErrorMessageProperty.Changed.AddClassHandler<AvTimePicker>((o, _) => { o.SyncToTextBox(); o.SyncAutomationLabels(); });

        // 继承 IsEnabled 变化
        IsEnabledProperty.Changed.AddClassHandler<AvTimePicker>((o, _) => { o.UpdatePseudoClasses(); o.RefreshEffectiveIsEnabled(); });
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

    /// <summary>时间面板（PART_TimePanel）。</summary>
    private AvTimePanel? _partTimePanel;

    /// <summary>清空按钮（PART_ClearButton）。</summary>
    private global::Avalonia.Controls.Button? _partClearButton;

    /// <summary>快捷栏（PART_Shortcuts）。</summary>
    private ItemsControl? _partShortcuts;

    /// <summary>根容器。</summary>
    private Border? _partRoot;

    /// <summary>最近一次成功提交（失焦/Enter/关闭面板）的 SelectedTime。</summary>
    private TimeSpan? _committedTimeCache;

    /// <summary>最近一次打开 Popup 的时间。</summary>
    private DateTime _lastDropDownOpenTime = DateTime.MinValue;

    #endregion

    #region Ctor

    /// <summary>创建 AvTimePicker 实例。</summary>
    public AvTimePicker()
    {
        UpdatePseudoClasses();
        _committedTime = SelectedTime;
        _committedTimeCache = SelectedTime;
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
            nextName = !string.IsNullOrWhiteSpace(Name) ? Name!.Trim() : "时间选择框";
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

    #region 核心联动：SelectedTime 变化

    private void OnSelectedTimeChanged(AvaloniaPropertyChangedEventArgs e)
    {
        var oldT = e.OldValue as TimeSpan?;
        var newT = e.NewValue as TimeSpan?;

        // 派生属性刷新
        RefreshBoundaryDerived();
        RefreshDisplayText();
        UpdatePseudoClasses();

        // 同步到内部 AvTextBox
        SyncTextBoxText();

        // 触界检测 → 派发 MinTimeReached / MaxTimeReached
        if (MinTime is TimeSpan mn && newT is TimeSpan ntMin && oldT != mn && ntMin == mn)
        {
            RaiseEvent(new RoutedEventArgs(MinTimeReachedEvent, this));
        }
        if (MaxTime is TimeSpan mx && newT is TimeSpan ntMax && oldT != mx && ntMax == mx)
        {
            RaiseEvent(new RoutedEventArgs(MaxTimeReachedEvent, this));
        }

        // 转发到 TimePanel
        if (_partTimePanel is not null)
        {
            _partTimePanel.SelectedTime = newT;
        }

        // 派发 SelectedTimeChanged
        RaiseEvent(new TimeChangedEventArgs(
            SelectedTimeChangedEvent,
            this,
            oldT,
            newT,
            TimeChangeSource.Unknown,
            isUserInitiated: false));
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

            // 如果 SelectedTime 为 null，默认选择当前时间
            if (SelectedTime is null)
            {
                var now = DateTime.Now.TimeOfDay;
                // 应用步长对齐
                var alignedTime = AlignToStep(now);
                SetCurrentValue(SelectedTimeProperty, alignedTime);
            }

            RaiseEvent(new RoutedEventArgs(DropDownOpenedEvent, this));
            // 打开 Popup 时：聚焦到 TimePanel
            Dispatcher.UIThread.Post(() => FocusTimePanel(), DispatcherPriority.Input);
        }
        else
        {
            // 关闭 Popup：更新 CommittedTime
            _committedTime = SelectedTime;
            _committedTimeCache = SelectedTime;
            RaiseEvent(new RoutedEventArgs(DropDownClosedEvent, this));
            // 关闭后：焦点回到 PART_TextBox
            Dispatcher.UIThread.Post(() => _partTextBox?.Focus(), DispatcherPriority.Input);
        }
        UpdatePseudoClasses();
        SyncAutomationStatus();
    }

    /// <summary>将时间对齐到步长。</summary>
    private TimeSpan AlignToStep(TimeSpan time)
    {
        var result = time;

        // 分钟步长对齐
        if (MinuteStep > 1)
        {
            var minutes = (int)Math.Round(result.Minutes / (double)MinuteStep) * MinuteStep;
            result = new TimeSpan(result.Hours, Math.Min(59, minutes), result.Seconds);
        }

        // 秒步长对齐
        if (SecondStep > 1)
        {
            var seconds = (int)Math.Round(result.Seconds / (double)SecondStep) * SecondStep;
            result = new TimeSpan(result.Hours, result.Minutes, Math.Min(59, seconds));
        }

        // 应用边界夹紧
        if (MinTime is TimeSpan mn && result < mn)
            result = mn;
        if (MaxTime is TimeSpan mx && result > mx)
            result = mx;

        return result;
    }

    #endregion

    #region 派生属性刷新

    private void RefreshDisplayText()
    {
        var newText = FormatTime(SelectedTime, Format, Use12Hours);
        if (_displayText == newText) return;
        var old = _displayText;
        _displayText = newText;
        RaisePropertyChanged(DisplayTextProperty, old, _displayText);
        SyncAutomationLabels();
    }

    /// <summary>根据 Format 和 Use12Hours 格式化显示文本。</summary>
    private static string FormatTime(TimeSpan? time, string format, bool use12Hours)
    {
        if (time is not TimeSpan t) return string.Empty;

        // 创建一个 DateTime 来格式化（使用今天的日期）
        var dt = DateTime.Today.Add(t);

        // 如果使用 12 小时制且格式中没有 tt，自动调整
        var actualFormat = format;
        if (use12Hours && !format.Contains("tt", StringComparison.OrdinalIgnoreCase))
        {
            actualFormat = format.Contains("HH")
                ? format.Replace("HH", "hh")
                : format;
            if (!actualFormat.Contains("tt", StringComparison.OrdinalIgnoreCase))
            {
                actualFormat += " tt";
            }
        }

        try
        {
            return dt.ToString(actualFormat, CultureInfo.InvariantCulture);
        }
        catch
        {
            return dt.ToString("HH:mm", CultureInfo.InvariantCulture);
        }
    }

    private void RefreshBoundaryDerived()
    {
        var newAtMin = MinTime is TimeSpan mn && SelectedTime is TimeSpan stMin && stMin == mn;
        var newAtMax = MaxTime is TimeSpan mx && SelectedTime is TimeSpan stMax && stMax == mx;
        var newValid = ComputeIsValid();

        if (newAtMin != _isAtMinTime)
        {
            var old = _isAtMinTime;
            _isAtMinTime = newAtMin;
            RaisePropertyChanged(IsAtMinTimeProperty, old, _isAtMinTime);
        }
        if (newAtMax != _isAtMaxTime)
        {
            var old = _isAtMaxTime;
            _isAtMaxTime = newAtMax;
            RaisePropertyChanged(IsAtMaxTimeProperty, old, _isAtMaxTime);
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
        if (SelectedTime is not TimeSpan st) return true;
        if (MinTime is TimeSpan mn && st < mn) return false;
        if (MaxTime is TimeSpan mx && st > mx) return false;
        if (DisabledTimes is not null)
        {
            foreach (var d in DisabledTimes)
            {
                if (d == st) return false;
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

    #region 同步到内部 AvTextBox / TimePanel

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

    /// <summary>把时间相关属性同步到 <c>PART_TimePanel</c>。</summary>
    private void SyncToTimePanel()
    {
        if (_partTimePanel is null) return;
        _partTimePanel.SelectedTime = SelectedTime;
        _partTimePanel.Format = Format;
        _partTimePanel.MinuteStep = MinuteStep;
        _partTimePanel.SecondStep = SecondStep;
        _partTimePanel.Use12Hours = Use12Hours;
        _partTimePanel.MinTime = MinTime;
        _partTimePanel.MaxTime = MaxTime;
        _partTimePanel.DisabledTimes = DisabledTimes;
        _partTimePanel.Shortcuts = Shortcuts;
    }

    #endregion

    #region 焦点管理

    /// <summary>焦点切到 <c>PART_TimePanel</c>（由 <see cref="OnIsDropDownOpenChanged"/> 异步调用）。</summary>
    private void FocusTimePanel()
    {
        if (!IsDropDownOpen) return;
        _partTimePanel?.Focus();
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
        PseudoClasses.Set(":readonly", true); // 始终只读
        PseudoClasses.Set(":disabled", !IsEnabled);
        PseudoClasses.Set(":empty", SelectedTime is null);
        PseudoClasses.Set(":has-value", SelectedTime is not null);
        PseudoClasses.Set(":clearable", IsClearable);
        PseudoClasses.Set(":is-open", IsDropDownOpen);
        PseudoClasses.Set(":use-12-hours", Use12Hours);
        PseudoClasses.Set(":show-seconds", Format.Contains("ss"));
    }

    #endregion
}
