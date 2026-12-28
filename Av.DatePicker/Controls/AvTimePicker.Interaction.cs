using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.DatePicker.Enums;
using Av.DatePicker.Events;
using Av.TextBox.Controls;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvTimePicker 的模板应用 / PART 绑定 / 事件转发 / 键盘交互 / 焦点链 / 解析入口。
/// <para>详见 <c>Av.TimePicker.md</c> §6（模板 PART） / §8（键盘） / §9（焦点链）。</para>
/// </summary>
public partial class AvTimePicker
{
    #region 7 个 PART 常量

    /// <summary>模板部件：根容器 Border。</summary>
    public const string PART_Root = "PART_Root";

    /// <summary>模板部件：内部 AvTextBox。</summary>
    public const string PART_TextBox = "PART_TextBox";

    /// <summary>模板部件：触发按钮。</summary>
    public const string PART_TriggerButton = "PART_TriggerButton";

    /// <summary>模板部件：点击覆盖层（用于触发弹出面板）。</summary>
    public const string PART_ClickOverlay = "PART_ClickOverlay";

    /// <summary>模板部件：弹出层 Popup。</summary>
    public const string PART_Popup = "PART_Popup";

    /// <summary>模板部件：时间面板（AvTimePanel 实例）。</summary>
    public const string PART_TimePanel = "PART_TimePanel";

    /// <summary>模板部件："清空"按钮。</summary>
    public const string PART_ClearButton = "PART_ClearButton";

    /// <summary>模板部件：快捷栏 ItemsControl。</summary>
    public const string PART_Shortcuts = "PART_Shortcuts";

    #endregion

    #region OnApplyTemplate

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        // 解绑旧 PART
        UnbindTemplateParts();

        base.OnApplyTemplate(e);

        // 缓存 7 个 PART 引用
        _partRoot = e.NameScope.Find<Border>(PART_Root);
        _partTextBox = e.NameScope.Find<AvTextBox>(PART_TextBox);
        _partTriggerButton = e.NameScope.Find<global::Avalonia.Controls.Button>(PART_TriggerButton);
        _partClickOverlay = e.NameScope.Find<global::Avalonia.Controls.Button>(PART_ClickOverlay);
        _partPopup = e.NameScope.Find<Popup>(PART_Popup);
        _partTimePanel = e.NameScope.Find<AvTimePanel>(PART_TimePanel);
        _partClearButton = e.NameScope.Find<global::Avalonia.Controls.Button>(PART_ClearButton);
        _partShortcuts = e.NameScope.Find<ItemsControl>(PART_Shortcuts);

        // 绑定事件
        BindTemplateParts();

        // 同步初始状态
        SyncTemplateState();
    }

    private void UnbindTemplateParts()
    {
        if (_partTriggerButton is not null) _partTriggerButton.Click -= OnTriggerButtonClick;
        if (_partClickOverlay is not null) _partClickOverlay.Click -= OnClickOverlayClick;
        if (_partClearButton is not null) _partClearButton.Click -= OnClearButtonClick;
        if (_partTimePanel is not null)
        {
            _partTimePanel.RemoveHandler(InputElement.KeyDownEvent, OnTimePanelKeyDown);
            _partTimePanel.TimeSelected -= OnTimePanelTimeSelected;
            _partTimePanel.MinTimeReached -= OnTimePanelMinTimeReached;
            _partTimePanel.MaxTimeReached -= OnTimePanelMaxTimeReached;
        }
        if (_partPopup is not null)
        {
            _partPopup.Closed -= OnPopupClosed;
        }
        if (_partTextBox is not null)
        {
            _partTextBox.RemoveHandler(InputElement.KeyDownEvent, OnTextBoxKeyDown);
            _partTextBox.TextChanged -= OnTextBoxTextChanged;
            _partTextBox.Cleared -= OnTextBoxCleared;
            _partTextBox.RemoveHandler(InputElement.PointerPressedEvent, OnTextBoxPointerPressed);
        }
        DetachScrollHandler();
    }

    private void BindTemplateParts()
    {
        if (_partTriggerButton is not null) _partTriggerButton.Click += OnTriggerButtonClick;
        if (_partClickOverlay is not null) _partClickOverlay.Click += OnClickOverlayClick;
        if (_partClearButton is not null) _partClearButton.Click += OnClearButtonClick;
        if (_partTimePanel is not null)
        {
            // 把当前属性值同步到 TimePanel
            SyncToTimePanel();

            // 监听 TimePanel 事件
            _partTimePanel.AddHandler(InputElement.KeyDownEvent, OnTimePanelKeyDown,
                RoutingStrategies.Tunnel, handledEventsToo: true);
            _partTimePanel.TimeSelected += OnTimePanelTimeSelected;
            _partTimePanel.MinTimeReached += OnTimePanelMinTimeReached;
            _partTimePanel.MaxTimeReached += OnTimePanelMaxTimeReached;
        }
        if (_partPopup is not null)
        {
            _partPopup.Closed += OnPopupClosed;
        }
        if (_partTextBox is not null)
        {
            // 同步代理属性 + Text
            SyncToTextBox();
            SyncTextBoxText();

            // 监听 TextBox 键盘
            _partTextBox.AddHandler(InputElement.KeyDownEvent, OnTextBoxKeyDown, handledEventsToo: true);
            // 监听文本变化
            _partTextBox.TextChanged += OnTextBoxTextChanged;
            // 监听清空事件
            _partTextBox.Cleared += OnTextBoxCleared;
            // 监听点击事件（用于打开面板）
            _partTextBox.AddHandler(InputElement.PointerPressedEvent, OnTextBoxPointerPressed, RoutingStrategies.Tunnel);
        }

        AttachScrollHandler();
    }

    private void SyncTemplateState()
    {
        // Clear 按钮可见性
        if (_partClearButton is not null) _partClearButton.IsVisible = IsClearable;
    }

    #endregion

    #region 事件转发：TimePanel → AvTimePicker

    private void OnTimePanelKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || e.Key != Key.Escape || !IsDropDownOpen) return;
        SetCurrentValue(IsDropDownOpenProperty, false);
        e.Handled = true;
    }

    private void OnTimePanelTimeSelected(object? sender, TimeChangedEventArgs e)
    {
        // 用户在面板中确认选择 → 写回 SelectedTime + 派发 TimeSelected
        SetCurrentValue(SelectedTimeProperty, e.NewTime);

        // 派发 TimeSelected
        RaiseEvent(new TimeChangedEventArgs(
            TimeSelectedEvent,
            this,
            e.OldTime,
            e.NewTime,
            e.ChangeSource,
            isUserInitiated: e.IsUserInitiated));

        // 注意：不再自动关闭 Popup，让用户可以继续选择时分秒
        // 用户可以通过 ESC、点击外部或 Enter 键关闭面板
    }

    private void OnTimePanelMinTimeReached(object? sender, RoutedEventArgs e)
    {
        RaiseEvent(new RoutedEventArgs(MinTimeReachedEvent, this));
    }

    private void OnTimePanelMaxTimeReached(object? sender, RoutedEventArgs e)
    {
        RaiseEvent(new RoutedEventArgs(MaxTimeReachedEvent, this));
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        if (IsDropDownOpen)
        {
            SetCurrentValue(IsDropDownOpenProperty, false);
        }
    }

    #endregion

    #region 触发按钮 / 清空按钮事件

    private void OnTriggerButtonClick(object? sender, RoutedEventArgs e)
    {
        if (!IsEnabled) return;
        SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
    }

    private void OnClickOverlayClick(object? sender, RoutedEventArgs e)
    {
        if (!IsEnabled) return;
        SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
    }

    private void OnClearButtonClick(object? sender, RoutedEventArgs e)
    {
        if (!IsEnabled) return;
        var oldT = SelectedTime;
        SetCurrentValue(SelectedTimeProperty, null);
        // 派发 TimeSelected（Source=ClearButton）
        RaiseEvent(new TimeChangedEventArgs(
            TimeSelectedEvent,
            this,
            oldT, null,
            TimeChangeSource.ClearButton,
            isUserInitiated: true));
    }

    #endregion

    #region 内部 AvTextBox 键盘 — Enter/Space/Esc/Delete/F4

    private void OnTextBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled) return;
        if (!IsEnabled) return;

        var ctrl = (e.KeyModifiers & KeyModifiers.Control) != 0;
        var alt = (e.KeyModifiers & KeyModifiers.Alt) != 0;

        switch (e.Key)
        {
            case Key.Enter:
            case Key.Space:
                // 打开 Popup
                if (!IsDropDownOpen) SetCurrentValue(IsDropDownOpenProperty, true);
                e.Handled = true;
                break;
            case Key.F4:
                // 切换 Popup
                SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
                e.Handled = true;
                break;
            case Key.Escape:
                if (IsDropDownOpen)
                {
                    // 关闭 Popup 但保留 SelectedTime
                    SetCurrentValue(IsDropDownOpenProperty, false);
                    e.Handled = true;
                }
                else if (SelectedTime != _committedTime)
                {
                    // 还原到 CommittedTime
                    SetCurrentValue(SelectedTimeProperty, _committedTime);
                    e.Handled = true;
                }
                break;
            case Key.Down:
                if (alt)
                {
                    // Alt+↓ 打开 Popup
                    if (!IsDropDownOpen) SetCurrentValue(IsDropDownOpenProperty, true);
                    e.Handled = true;
                }
                break;
            case Key.Up:
                if (alt)
                {
                    // Alt+↑ 关闭 Popup
                    if (IsDropDownOpen) SetCurrentValue(IsDropDownOpenProperty, false);
                    e.Handled = true;
                }
                break;
            case Key.Delete:
                if (IsClearable && SelectedTime is not null)
                {
                    OnClearButtonClick(this, new RoutedEventArgs());
                    e.Handled = true;
                }
                break;
        }
    }

    #endregion

    #region 公共方法 — 编程式打开/关闭 / 解析入口 / 快捷

    /// <summary>编程式打开下拉面板（等价于点击触发按钮）。</summary>
    public void OpenDropDown()
    {
        if (!IsDropDownOpen) SetCurrentValue(IsDropDownOpenProperty, true);
    }

    /// <summary>编程式关闭下拉面板。</summary>
    public void CloseDropDown()
    {
        if (IsDropDownOpen) SetCurrentValue(IsDropDownOpenProperty, false);
    }

    /// <summary>尝试解析文本为 <see cref="TimeSpan"/>，写入 <see cref="SelectedTime"/>。失败时触发 <see cref="ParseError"/>。</summary>
    public bool TryApplyDisplayText(string? text = null)
    {
        var input = text ?? _displayText;
        if (string.IsNullOrWhiteSpace(input))
        {
            SetCurrentValue(SelectedTimeProperty, null);
            return true;
        }

        if (TryParseTime(input, out var newTime, out var errorMessage, out var ex))
        {
            SetCurrentValue(SelectedTimeProperty, newTime);
            return true;
        }

        // 解析失败 → 派发 ParseError
        RaiseEvent(new ParseErrorEventArgs(
            ParseErrorEvent, this,
            input, Format,
            errorMessage ?? "解析失败",
            ex ?? new FormatException($"无法按格式 \"{Format}\" 解析 \"{input}\"")));
        return false;
    }

    /// <summary>尝试解析文本为时间。</summary>
    private bool TryParseTime(string text, out TimeSpan? value, out string? errorMessage, out Exception? exception)
    {
        value = null;
        errorMessage = null;
        exception = null;

        if (string.IsNullOrWhiteSpace(text)) return true;

        try
        {
            // 尝试使用 DateTime.ParseExact 解析
            if (DateTime.TryParseExact(text, Format, CultureInfo.InvariantCulture, DateTimeStyles.NoCurrentDateDefault, out var dt))
            {
                value = dt.TimeOfDay;
                return true;
            }

            // 回退到 TimeSpan.TryParse
            if (TimeSpan.TryParse(text, CultureInfo.InvariantCulture, out var ts))
            {
                value = ts;
                return true;
            }

            // 最后尝试 DateTime.TryParse
            if (DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.NoCurrentDateDefault, out var dtFallback))
            {
                value = dtFallback.TimeOfDay;
                return true;
            }

            errorMessage = $"无法按格式 \"{Format}\" 解析 \"{text}\"";
            exception = new FormatException(errorMessage);
            return false;
        }
        catch (FormatException fe)
        {
            errorMessage = $"无法按格式 \"{Format}\" 解析 \"{text}\"";
            exception = fe;
            return false;
        }
    }

    /// <summary>通过 <see cref="TimePickerShortcut"/> 枚举选中时间（用于快捷栏）。</summary>
    public void ApplyShortcut(TimePickerShortcut shortcut)
    {
        if (!IsEnabled) return;
        var target = ComputeShortcutTime(shortcut);

        // 应用边界夹紧
        target = ClampTime(target);

        var oldTime = SelectedTime;
        SetCurrentValue(SelectedTimeProperty, target);

        // 派发 TimeSelected（Source=Shortcut）
        RaiseEvent(new TimeChangedEventArgs(
            TimeSelectedEvent,
            this,
            oldTime, target,
            TimeChangeSource.Shortcut,
            isUserInitiated: true));

        // 关闭 Popup
        if (IsDropDownOpen)
        {
            SetCurrentValue(IsDropDownOpenProperty, false);
        }
    }

    private TimeSpan ComputeShortcutTime(TimePickerShortcut shortcut)
    {
        var now = DateTime.Now.TimeOfDay;
        return shortcut switch
        {
            TimePickerShortcut.Now => now,
            TimePickerShortcut.NextHour => new TimeSpan((now.Hours + 1) % 24, 0, 0),
            TimePickerShortcut.PrevHour => new TimeSpan(now.Hours, 0, 0),
            TimePickerShortcut.Morning9 => new TimeSpan(9, 0, 0),
            TimePickerShortcut.Afternoon2 => new TimeSpan(14, 0, 0),
            TimePickerShortcut.EndOfDay => new TimeSpan(23, 59, 59),
            TimePickerShortcut.Midnight => TimeSpan.Zero,
            TimePickerShortcut.Noon => new TimeSpan(12, 0, 0),
            _ => now,
        };
    }

    private TimeSpan ClampTime(TimeSpan time)
    {
        var result = time;

        if (MinTime is TimeSpan mn && result < mn)
            result = mn;

        if (MaxTime is TimeSpan mx && result > mx)
            result = mx;

        // 步长对齐
        if (MinuteStep > 1)
        {
            var minutes = (int)Math.Round(result.Minutes / (double)MinuteStep) * MinuteStep;
            result = new TimeSpan(result.Hours, Math.Min(59, minutes), result.Seconds);
        }

        if (SecondStep > 1)
        {
            var seconds = (int)Math.Round(result.Seconds / (double)SecondStep) * SecondStep;
            result = new TimeSpan(result.Hours, result.Minutes, Math.Min(59, seconds));
        }

        return result;
    }

    #endregion

    #region 文本输入处理

    private void OnTextBoxTextChanged(object? sender, Av.TextBox.Controls.TextChangedEventArgs e)
    {
        if (_isUpdatingText) return;
        if (_partTextBox == null) return;

        var text = _partTextBox.Text;
        if (string.IsNullOrWhiteSpace(text))
        {
            // 空文本：清空 SelectedTime
            if (SelectedTime is not null)
            {
                SetCurrentValue(SelectedTimeProperty, null);
            }
            return;
        }

        // 尝试解析时间
        if (TryParseTime(text, out var newTime, out var errorMessage, out var ex))
        {
            // 解析成功：更新 SelectedTime
            SetCurrentValue(SelectedTimeProperty, newTime);
            // 清除错误状态
            if (HasError)
            {
                SetCurrentValue(HasErrorProperty, false);
            }
        }
        else
        {
            // 解析失败：设置错误状态但不阻止输入
            SetCurrentValue(HasErrorProperty, true);
            SetCurrentValue(ErrorMessageProperty, errorMessage);
        }
    }

    private void OnTextBoxCleared(object? sender, RoutedEventArgs e)
    {
        // AvTextBox 清空按钮被点击
        SetCurrentValue(SelectedTimeProperty, null);
        SetCurrentValue(HasErrorProperty, false);
    }

    private void OnTextBoxPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // 点击文本框时：如果面板未打开，则打开面板
        if (!IsEnabled) return;

        // 只处理左键点击
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;

        // 如果面板未打开，打开它
        if (!IsDropDownOpen)
        {
            SetCurrentValue(IsDropDownOpenProperty, true);
            e.Handled = true;
        }
    }

    #endregion

    #region 滚动处理

    private bool _isScrollHandlerAttached = false;
    private List<ScrollViewer>? _parentScrollViewers = null;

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
        // 如果下拉框刚打开（100ms内），忽略滚动事件
        if (IsDropDownOpen && (DateTime.Now - _lastDropDownOpenTime).TotalMilliseconds < 100)
        {
            return;
        }

        if (IsDropDownOpen && _partPopup != null)
        {
            // 判断 TimePicker 控件是否在可视区域内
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