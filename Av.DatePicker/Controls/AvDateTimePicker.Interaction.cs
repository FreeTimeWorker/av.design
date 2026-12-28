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
/// AvDateTimePicker 的模板交互逻辑。
/// </summary>
public partial class AvDateTimePicker
{
    #region PART 常量

    /// <summary>根容器。</summary>
    public const string PART_RootGrid = "PART_RootGrid";

    /// <summary>输入框。</summary>
    public const string PART_TextBox = "PART_TextBox";

    /// <summary>触发按钮。</summary>
    public const string PART_TriggerButton = "PART_TriggerButton";

    /// <summary>弹出层。</summary>
    public const string PART_Popup = "PART_Popup";

    /// <summary>日历面板。</summary>
    public const string PART_CalendarPanel = "PART_CalendarPanel";

    /// <summary>时间面板。</summary>
    public const string PART_TimePanel = "PART_TimePanel";

    /// <summary>清空按钮。</summary>
    public const string PART_ClearButton = "PART_ClearButton";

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
        if (_partCalendarPanel is not null)
        {
            _partCalendarPanel.RemoveHandler(InputElement.KeyDownEvent, OnPanelKeyDown);
            _partCalendarPanel.DateSelected -= OnCalendarDateSelected;
        }
        if (_partTimePanel is not null)
        {
            _partTimePanel.RemoveHandler(InputElement.KeyDownEvent, OnPanelKeyDown);
            _partTimePanel.TimeSelected -= OnTimeSelected;
            _partTimePanel.SelectedTimeChanged -= OnTimePanelSelectedTimeChanged;
        }

        // 获取新的 PART
        _partRoot = e.NameScope.Find<Border>(PART_RootGrid);
        _partTextBox = e.NameScope.Find<Av.TextBox.Controls.AvTextBox>(PART_TextBox);
        _partTriggerButton = e.NameScope.Find<Button>(PART_TriggerButton);
        _partPopup = e.NameScope.Find<Popup>(PART_Popup);
        _partCalendarPanel = e.NameScope.Find<AvCalendarPanel>(PART_CalendarPanel);
        _partTimePanel = e.NameScope.Find<AvTimePanel>(PART_TimePanel);

        // 绑定事件
        if (_partTriggerButton is not null)
        {
            _partTriggerButton.Click += OnTriggerButtonClick;
        }
        if (_partCalendarPanel is not null)
        {
            _partCalendarPanel.AddHandler(InputElement.KeyDownEvent, OnPanelKeyDown,
                RoutingStrategies.Tunnel, handledEventsToo: true);
            _partCalendarPanel.DateSelected += OnCalendarDateSelected;
        }
        if (_partTimePanel is not null)
        {
            _partTimePanel.AddHandler(InputElement.KeyDownEvent, OnPanelKeyDown,
                RoutingStrategies.Tunnel, handledEventsToo: true);
            _partTimePanel.TimeSelected += OnTimeSelected;
            _partTimePanel.SelectedTimeChanged += OnTimePanelSelectedTimeChanged;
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

    private void OnPanelKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || e.Key != Key.Escape || !IsDropDownOpen) return;
        SetCurrentValue(IsDropDownOpenProperty, false);
        e.Handled = true;
    }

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

    /// <summary>日历面板日期选择 → 更新日期部分。</summary>
    private void OnCalendarDateSelected(object? sender, DateChangedEventArgs e)
    {
        // 忽略 SyncToPanels 期间触发的事件（代码设置/绑定更新）
        if (_isSyncingToPanels) return;

        if (e.NewDate is DateTime newDate)
        {
            // 保留时间部分，更新日期部分
            var currentTime = SelectedDateTime?.TimeOfDay ?? TimeSpan.Zero;
            var newDateTime = newDate.Date.Add(currentTime);

            SelectedDateTime = newDateTime;

            // 派发 DatePartChanged
            RaiseEvent(new DateChangedEventArgs(DatePartChangedEvent, this, e.OldDate, e.NewDate, e.ChangeSource));
        }
    }

    /// <summary>时间面板时间选择 → 更新时间部分。</summary>
    private void OnTimeSelected(object? sender, TimeChangedEventArgs e)
    {
        // 忽略 SyncToPanels 期间触发的事件（代码设置/绑定更新）
        if (_isSyncingToPanels) return;

        if (e.NewTime is TimeSpan newTime)
        {
            // 保留日期部分，更新时间部分
            var currentDate = SelectedDateTime?.Date ?? DateTime.Today;
            var newDateTime = currentDate.Add(newTime);

            SelectedDateTime = newDateTime;

            // 派发 TimePartChanged
            RaiseEvent(new TimeChangedEventArgs(TimePartChangedEvent, this, e.OldTime, e.NewTime, e.ChangeSource, true));
        }
    }

    /// <summary>时间面板滚轮滚动 → 实时同步时间部分。</summary>
    private void OnTimePanelSelectedTimeChanged(object? sender, TimeChangedEventArgs e)
    {
        // 忽略 SyncToPanels 期间触发的事件（代码设置/绑定更新）
        if (_isSyncingToPanels) return;

        if (e.NewTime is TimeSpan newTime)
        {
            // 保留日期部分，更新时间部分
            var currentDate = SelectedDateTime?.Date ?? DateTime.Today;
            var newDateTime = currentDate.Add(newTime);

            SelectedDateTime = newDateTime;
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
        var oldCommitted = _committedDateTimeCache; // 先取旧缓存：IsDropDownOpen=false 会同步提交缓存为当前值
        SetCurrentValue(IsDropDownOpenProperty, false);

        // 派发 DateTimeSelected
        RaiseEvent(new DateTimeChangedEventArgs(DateTimeSelectedEvent, this, oldCommitted, SelectedDateTime));
    }

    #endregion

    #region 键盘处理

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
                    SelectedDateTime = _committedDateTimeCache;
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
                // 判断 DateTimePicker 控件是否在可视区域内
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