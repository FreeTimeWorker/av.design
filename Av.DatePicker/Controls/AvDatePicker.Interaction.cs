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
using Av.DatePicker.Models;
using Av.TextBox.Controls;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvDatePicker 的模板应用 / PART 绑定 / 事件转发 / 键盘交互 / 焦点链 / 解析入口。
/// <para>详见 <c>Av.DatePicker.md</c> §6（模板 PART） / §8（键盘） / §9（焦点链）。</para>
/// </summary>
public partial class AvDatePicker
{
    #region 14 个 PART 常量

    /// <summary>模板部件：根容器 Border。</summary>
    public const string PART_Root = "PART_Root";

    /// <summary>模板部件：输入行 Grid（左 AvTextBox + 右 TriggerButton）。</summary>
    public const string PART_InputRow = "PART_InputRow";

    /// <summary>模板部件：内部 AvTextBox。</summary>
    public const string PART_TextBox = "PART_TextBox";

    /// <summary>模板部件：触发按钮。</summary>
    public const string PART_TriggerButton = "PART_TriggerButton";

    /// <summary>模板部件：点击覆盖层（用于触发弹出面板）。</summary>
    public const string PART_ClickOverlay = "PART_ClickOverlay";

    /// <summary>模板部件：弹出层 Popup。</summary>
    public const string PART_Popup = "PART_Popup";

    /// <summary>模板部件：日历面板（AvCalendarPanel 实例）。</summary>
    public const string PART_CalendarPanel = "PART_CalendarPanel";

    /// <summary>模板部件：面板根 Border。</summary>
    public const string PART_PanelRoot = "PART_PanelRoot";

    /// <summary>模板部件：标题行 Grid。</summary>
    public const string PART_Header = "PART_Header";

    /// <summary>模板部件：上个月/上一年 Button。</summary>
    public const string PART_PrevButton = "PART_PrevButton";

    /// <summary>模板部件：月份/年份文字 TextBlock。</summary>
    public const string PART_HeaderText = "PART_HeaderText";

    /// <summary>模板部件：下个月/下一年 Button。</summary>
    public const string PART_NextButton = "PART_NextButton";

    /// <summary>模板部件："今天"按钮。</summary>
    public const string PART_TodayButton = "PART_TodayButton";

    /// <summary>模板部件："清空"按钮（与 AvTextBox 的 Clear 按钮区分）。</summary>
    public const string PART_ClearButton = "PART_ClearButton";

    /// <summary>模板部件：星期行 ItemsControl。</summary>
    public const string PART_WeekdayRow = "PART_WeekdayRow";

    /// <summary>模板部件：日期网格 ItemsControl。</summary>
    public const string PART_DayGrid = "PART_DayGrid";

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

        // 缓存 14 个 PART 引用
        _partRoot = e.NameScope.Find<Border>(PART_Root);
        _partInputRow = e.NameScope.Find<Panel>(PART_InputRow);
        _partTextBox = e.NameScope.Find<AvTextBox>(PART_TextBox);
        _partTriggerButton = e.NameScope.Find<global::Avalonia.Controls.Button>(PART_TriggerButton);
        _partClickOverlay = e.NameScope.Find<global::Avalonia.Controls.Button>(PART_ClickOverlay);
        _partPopup = e.NameScope.Find<Popup>(PART_Popup);
        _partCalendarPanel = e.NameScope.Find<AvCalendarPanel>(PART_CalendarPanel);
        _partPanelRoot = e.NameScope.Find<Border>(PART_PanelRoot);
        _partHeader = e.NameScope.Find<Panel>(PART_Header);
        _partPrevButton = e.NameScope.Find<global::Avalonia.Controls.Button>(PART_PrevButton);
        _partHeaderText = e.NameScope.Find<TextBlock>(PART_HeaderText);
        _partNextButton = e.NameScope.Find<global::Avalonia.Controls.Button>(PART_NextButton);
        _partTodayButton = e.NameScope.Find<global::Avalonia.Controls.Button>(PART_TodayButton);
        _partClearButton = e.NameScope.Find<global::Avalonia.Controls.Button>(PART_ClearButton);
        _partWeekdayRow = e.NameScope.Find<ItemsControl>(PART_WeekdayRow);
        _partDayGrid = e.NameScope.Find<ItemsControl>(PART_DayGrid);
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
        if (_partPrevButton is not null) _partPrevButton.Click -= OnPrevButtonClick;
        if (_partNextButton is not null) _partNextButton.Click -= OnNextButtonClick;
        if (_partTodayButton is not null) _partTodayButton.Click -= OnTodayButtonClick;
        if (_partClearButton is not null) _partClearButton.Click -= OnClearButtonClick;
        if (_partCalendarPanel is not null)
        {
            _partCalendarPanel.RemoveHandler(InputElement.KeyDownEvent, OnCalendarPanelKeyDown);
            _partCalendarPanel.DateSelected -= OnCalendarPanelDateSelected;
            _partCalendarPanel.MonthChanged -= OnCalendarPanelMonthChanged;
            _partCalendarPanel.DisplayModeChanged -= OnCalendarPanelDisplayModeChanged;
            _partCalendarPanel.MinDateReached -= OnCalendarPanelMinDateReached;
            _partCalendarPanel.MaxDateReached -= OnCalendarPanelMaxDateReached;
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
        if (_partPrevButton is not null) _partPrevButton.Click += OnPrevButtonClick;
        if (_partNextButton is not null) _partNextButton.Click += OnNextButtonClick;
        if (_partTodayButton is not null) _partTodayButton.Click += OnTodayButtonClick;
        if (_partClearButton is not null) _partClearButton.Click += OnClearButtonClick;
        if (_partCalendarPanel is not null)
        {
            // 把当前属性值同步到 CalendarPanel
            _partCalendarPanel.SelectedDate = SelectedDate;
            _partCalendarPanel.DisplayMonth = new DateTime(DisplayMonth.Year, DisplayMonth.Month, 1);
            _partCalendarPanel.DisplayMode = DisplayMode;
            _partCalendarPanel.MinDate = MinDate;
            _partCalendarPanel.MaxDate = MaxDate;
            _partCalendarPanel.DisabledDates = DisabledDates;
            _partCalendarPanel.FirstDayOfWeek = FirstDayOfWeek;
            _partCalendarPanel.ShowToday = ShowToday;
            _partCalendarPanel.Shortcuts = Shortcuts;

            // 监听 CalendarPanel 事件
            _partCalendarPanel.AddHandler(InputElement.KeyDownEvent, OnCalendarPanelKeyDown,
                RoutingStrategies.Tunnel, handledEventsToo: true);
            _partCalendarPanel.DateSelected += OnCalendarPanelDateSelected;
            _partCalendarPanel.MonthChanged += OnCalendarPanelMonthChanged;
            _partCalendarPanel.DisplayModeChanged += OnCalendarPanelDisplayModeChanged;
            _partCalendarPanel.MinDateReached += OnCalendarPanelMinDateReached;
            _partCalendarPanel.MaxDateReached += OnCalendarPanelMaxDateReached;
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
        // Today 按钮可见性
        if (_partTodayButton is not null) _partTodayButton.IsVisible = ShowToday;
        // Clear 按钮可见性
        if (_partClearButton is not null) _partClearButton.IsVisible = IsClearable;
    }

    #endregion

    #region 事件转发：CalendarPanel → AvDatePicker

    private void OnCalendarPanelDateSelected(object? sender, DateChangedEventArgs e)
    {
        // 用户在面板中确认选择 → 写回 SelectedDate + 关闭 Popup + 派发 DateSelected
        SetCurrentValue(SelectedDateProperty, e.NewDate);

        // 派发 DateSelected
        RaiseEvent(new DateChangedEventArgs(
            DateSelectedEvent,
            this,
            e.OldDate,
            e.NewDate,
            e.ChangeSource,
            isUserInitiated: e.IsUserInitiated));

        // 关闭 Popup（延迟执行以避免焦点问题）
        if (IsDropDownOpen)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (IsDropDownOpen)
                {
                    SetCurrentValue(IsDropDownOpenProperty, false);
                }
            }, DispatcherPriority.Background);
        }
    }

    private void OnCalendarPanelMonthChanged(object? sender, MonthChangedEventArgs e)
    {
        // CalendarPanel 的 MonthChanged 已经在 AvDatePicker.OnDisplayMonthChanged 中转发
        // 这里不再重复派发
    }

    private void OnCalendarPanelDisplayModeChanged(object? sender, DisplayModeChangedEventArgs e)
    {
        // 同步 DisplayMode（已在 OnDisplayModeChanged 中转发）
    }

    private void OnCalendarPanelMinDateReached(object? sender, RoutedEventArgs e)
    {
        RaiseEvent(new RoutedEventArgs(MinDateReachedEvent, this));
    }

    private void OnCalendarPanelMaxDateReached(object? sender, RoutedEventArgs e)
    {
        RaiseEvent(new RoutedEventArgs(MaxDateReachedEvent, this));
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        if (IsDropDownOpen)
        {
            SetCurrentValue(IsDropDownOpenProperty, false);
        }
    }

    #endregion

    #region 触发按钮 / 标题按钮事件

    private void OnTriggerButtonClick(object? sender, RoutedEventArgs e)
    {
        if (!IsEnabled) return;
        SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
    }

    private void OnPrevButtonClick(object? sender, RoutedEventArgs e)
    {
        if (!IsEnabled) return;
        if (_partCalendarPanel is not null) return; // CalendarPanel 自己处理
        var delta = DisplayMode switch
        {
            DatePickerMode.Year => -10,
            DatePickerMode.Month => -12,
            _ => -1,
        };
        SetCurrentValue(DisplayMonthProperty, DisplayMonth.AddMonths(delta));
    }

    private void OnNextButtonClick(object? sender, RoutedEventArgs e)
    {
        if (!IsEnabled) return;
        if (_partCalendarPanel is not null) return;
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
        if (!IsEnabled) return;
        var today = DateTime.Today;
        var oldDate = SelectedDate; // 先取旧值：SetCurrentValue 后 SelectedDate 已等于目标值
        SetCurrentValue(SelectedDateProperty, today);
        // 派发 DateSelected（Source=TodayButton）
        RaiseEvent(new DateChangedEventArgs(
            DateSelectedEvent,
            this,
            oldDate, today,
            DateChangeSource.TodayButton,
            isUserInitiated: true));
        // 关闭 Popup
        if (IsDropDownOpen)
        {
            SetCurrentValue(IsDropDownOpenProperty, false);
        }
    }

    private void OnClearButtonClick(object? sender, RoutedEventArgs e)
    {
        if (!IsEnabled) return;
        var oldD = SelectedDate;
        SetCurrentValue(SelectedDateProperty, null);
        // 派发 DateSelected（Source=ClearButton）
        RaiseEvent(new DateChangedEventArgs(
            DateSelectedEvent,
            this,
            oldD, null,
            DateChangeSource.ClearButton,
            isUserInitiated: true));
    }

    #endregion

    #region 内部 AvTextBox 键盘 — Enter/Space/Esc/Delete/F4

    private void OnCalendarPanelKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || e.Key != Key.Escape || !IsDropDownOpen) return;
        SetCurrentValue(IsDropDownOpenProperty, false);
        e.Handled = true;
    }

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
                    // 关闭 Popup 但保留 SelectedDate
                    SetCurrentValue(IsDropDownOpenProperty, false);
                    e.Handled = true;
                }
                else if (SelectedDate != _committedDate)
                {
                    // 还原到 CommittedDate
                    SetCurrentValue(SelectedDateProperty, _committedDate);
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
                if (IsClearable && SelectedDate is not null)
                {
                    OnClearButtonClick(this, new RoutedEventArgs());
                    e.Handled = true;
                }
                break;
        }
    }

    #endregion

    #region 公共方法 — 编程式打开/关闭 / 解析入口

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

    /// <summary>解析 DisplayText 为 <see cref="DateTime"/>，写入 <see cref="SelectedDate"/>。失败时触发 <see cref="ParseError"/>。</summary>
    public bool TryApplyDisplayText(string? text = null)
    {
        var input = text ?? _displayText;
        if (TryParseDate(input, out var newDate, out var errorMessage, out var ex))
        {
            SetCurrentValue(SelectedDateProperty, newDate);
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

    /// <summary>通过 <see cref="DatePickerShortcut"/> 枚举选中日期（用于快捷栏）。</summary>
    public void ApplyShortcut(DatePickerShortcut shortcut)
    {
        if (!IsEnabled) return;
        DateTime? target = shortcut switch
        {
            DatePickerShortcut.Today => DateTime.Today,
            DatePickerShortcut.Yesterday => DateTime.Today.AddDays(-1),
            DatePickerShortcut.ThisWeek => StartOfThisWeek(),
            DatePickerShortcut.LastWeek => StartOfThisWeek().AddDays(-7),
            DatePickerShortcut.ThisMonth => new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1),
            DatePickerShortcut.LastMonth => new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-1),
            DatePickerShortcut.Last7Days => DateTime.Today,
            DatePickerShortcut.Last30Days => DateTime.Today,
            _ => null,
        };

        if (target is null) return;

        var oldDate = SelectedDate; // 先取旧值：SetCurrentValue 后 SelectedDate 已等于目标值
        SetCurrentValue(SelectedDateProperty, target);

        // 派发 DateSelected（Source=Shortcut）
        RaiseEvent(new DateChangedEventArgs(
            DateSelectedEvent,
            this,
            oldDate, target,
            DateChangeSource.Shortcut,
            isUserInitiated: true));

        // 关闭 Popup
        if (IsDropDownOpen)
        {
            SetCurrentValue(IsDropDownOpenProperty, false);
        }
    }

    private DateTime StartOfThisWeek()
    {
        var today = DateTime.Today;
        var start = today.AddDays(-(int)today.DayOfWeek);
        return start;
    }

    #endregion

    #region 点击覆盖层事件

    private void OnClickOverlayClick(object? sender, RoutedEventArgs e)
    {
        if (!IsEnabled) return;
        SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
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
            // 空文本：清空 SelectedDate
            if (SelectedDate is not null)
            {
                SetCurrentValue(SelectedDateProperty, null);
            }
            return;
        }

        // 尝试解析日期
        if (TryParseDate(text, out var newDate, out var errorMessage, out var ex))
        {
            // 解析成功：更新 SelectedDate
            SetCurrentValue(SelectedDateProperty, newDate);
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
        SetCurrentValue(SelectedDateProperty, null);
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
            // 判断 DatePicker 控件是否在可视区域内
            var root = TopLevel.GetTopLevel(this) as Visual;
            if (root != null)
            {
                var topLeft = this.TranslatePoint(new Point(0, 0), root) ?? new Point(0, 0);
                var datePickerBounds = new Rect(topLeft, this.Bounds.Size);
                var rootBounds = new Rect(0, 0, root.Bounds.Width, root.Bounds.Height);

                // 如果完全不可见，则关闭下拉
                if (!rootBounds.Intersects(datePickerBounds))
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
