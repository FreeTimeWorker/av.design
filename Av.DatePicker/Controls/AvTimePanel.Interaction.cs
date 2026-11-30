using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Av.DatePicker.Enums;
using Av.DatePicker.Events;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvTimePanel 的键盘/模板交互逻辑。
/// </summary>
public partial class AvTimePanel
{
    #region PART 常量

    /// <summary>模板部件常量。</summary>
    public static class TimePanelPart
    {
        /// <summary>
        /// 小时列的滚动宿主部件名，模板中应为 <c>ScrollViewer</c>（默认模板 <c>VerticalScrollBarVisibility=Hidden</c>）。
        /// 代码用 <c>NameScope.Find&lt;ScrollViewer&gt;</c> 解析（找不到得到 <c>null</c>，不抛异常）并订阅其 <c>ScrollChanged</c>/<c>PointerReleased</c>/<c>PointerWheelChanged</c>(Tunnel)，
        /// 同时用 <c>Offset = 选中项序号 × 32</c> 把选中项滚到可视区正中（可视区固定 224px = 7 项 × 32px，首尾各有 96px 占位）。
        /// 缺失后果：该列既不能自动居中，也失去滚轮与"滚动停止后确认选中"能力（不报错，静默降级）。
        /// </summary>
        public const string HourScroller = "PART_HourScroller";

        /// <summary>分钟列的滚动宿主部件名，语义与 <see cref="HourScroller"/> 相同（订阅同样的三个事件、同样的居中公式），只是换到 <c>MinuteItems</c>。缺失即该列静默失去滚动交互。</summary>
        public const string MinuteScroller = "PART_MinuteScroller";

        /// <summary>秒列的滚动宿主部件名，语义与 <see cref="HourScroller"/> 相同。默认模板把该列 <c>IsVisible="{TemplateBinding ShowSeconds}"</c>，秒列隐藏时通常一并隐藏在模板之外。</summary>
        public const string SecondScroller = "PART_SecondScroller";

        /// <summary>AM/PM 列的滚动宿主部件名，语义与 <see cref="HourScroller"/> 相同。仅在 <c>Use12Hours=true</c> 时才需要（默认模板 <c>IsVisible="{TemplateBinding Use12Hours}"</c>）；
        /// 12 小时制下 <c>ScrollToSelected</c> 才会去滚它，非 12 小时制时解析到 <c>null</c> 也无影响。</summary>
        public const string AmPmScroller = "PART_AmPmScroller";

        /// <summary>
        /// 小时列的项容器部件名，模板中应为 <c>ItemsControl</c>。
        /// 注意：数据来自模板绑定 <c>ItemsSource="{TemplateBinding HourItems}"</c>，代码只在 <c>OnApplyTemplate</c> 里解析到字段、之后**从未读取**，
        /// 因此它对功能没有作用（缺失不会报错也不会影响渲染）。保留它便于宿主模板/子类定位该列。
        /// </summary>
        public const string HourList = "PART_HourList";

        /// <summary>分钟列的项容器部件名，模板中应为 <c>ItemsControl</c>（数据靠 <c>{TemplateBinding MinuteItems}</c>）。与 <see cref="HourList"/> 一样，代码解析后未再读取，缺失不影响功能。</summary>
        public const string MinuteList = "PART_MinuteList";

        /// <summary>秒列的项容器部件名，模板中应为 <c>ItemsControl</c>（数据靠 <c>{TemplateBinding SecondItems}</c>）。与 <see cref="HourList"/> 一样，代码解析后未再读取，缺失不影响功能。</summary>
        public const string SecondList = "PART_SecondList";

        /// <summary>AM/PM 列的项容器部件名，模板中应为 <c>ItemsControl</c>（数据靠 <c>{TemplateBinding AmPmItems}</c>）。与 <see cref="HourList"/> 一样，代码解析后未再读取，缺失不影响功能。</summary>
        public const string AmPmList = "PART_AmPmList";

        /// <summary>
        /// 快捷时间栏部件名。<b>本常量在当前实现里是未使用的声明</b>：<c>AvTimePanel</c> 既不解析它也不读取它；
        /// 各宿主控件（<c>AvTimePicker</c>/<c>AvDatePicker</c>/<c>AvDateTimePicker</c>/<c>AvDateRangePicker</c>）各自在自己的交互文件里用同名私有常量解析自己的 <c>PART_Shortcuts</c>。
        /// 保留它只为让时间面板的部件名集合保持完整。
        /// </summary>
        public const string ShortcutsPanel = "PART_Shortcuts";
    }

    #endregion

    #region Fields

    /// <summary>滚动停止确认延迟（毫秒）。</summary>
    private const int ScrollConfirmDelay = 150;

    /// <summary>滚动确认定时器。</summary>
    private DispatcherTimer? _scrollConfirmTimer;

    #endregion

    #region OnApplyTemplate

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        // 解绑旧事件
        UnbindTemplateEvents();

        // 获取模板部件
        _partHourScroller = e.NameScope.Find<ScrollViewer>(TimePanelPart.HourScroller);
        _partMinuteScroller = e.NameScope.Find<ScrollViewer>(TimePanelPart.MinuteScroller);
        _partSecondScroller = e.NameScope.Find<ScrollViewer>(TimePanelPart.SecondScroller);
        _partAmPmScroller = e.NameScope.Find<ScrollViewer>(TimePanelPart.AmPmScroller);

        _partHourList = e.NameScope.Find<ItemsControl>(TimePanelPart.HourList);
        _partMinuteList = e.NameScope.Find<ItemsControl>(TimePanelPart.MinuteList);
        _partSecondList = e.NameScope.Find<ItemsControl>(TimePanelPart.SecondList);
        _partAmPmList = e.NameScope.Find<ItemsControl>(TimePanelPart.AmPmList);

        // 绑定新事件
        BindTemplateEvents();

        // 初始滚动到选中项
        Dispatcher.UIThread.Post(ScrollToSelected, DispatcherPriority.Loaded);
    }

    private void UnbindTemplateEvents()
    {
        if (_partHourScroller != null)
        {
            _partHourScroller.ScrollChanged -= OnScrollerScrollChanged;
            _partHourScroller.PointerReleased -= OnScrollerPointerReleased;
            _partHourScroller.RemoveHandler(InputElement.PointerWheelChangedEvent, OnScrollerPointerWheel);
        }
        if (_partMinuteScroller != null)
        {
            _partMinuteScroller.ScrollChanged -= OnScrollerScrollChanged;
            _partMinuteScroller.PointerReleased -= OnScrollerPointerReleased;
            _partMinuteScroller.RemoveHandler(InputElement.PointerWheelChangedEvent, OnScrollerPointerWheel);
        }
        if (_partSecondScroller != null)
        {
            _partSecondScroller.ScrollChanged -= OnScrollerScrollChanged;
            _partSecondScroller.PointerReleased -= OnScrollerPointerReleased;
            _partSecondScroller.RemoveHandler(InputElement.PointerWheelChangedEvent, OnScrollerPointerWheel);
        }
        if (_partAmPmScroller != null)
        {
            _partAmPmScroller.ScrollChanged -= OnScrollerScrollChanged;
            _partAmPmScroller.PointerReleased -= OnScrollerPointerReleased;
            _partAmPmScroller.RemoveHandler(InputElement.PointerWheelChangedEvent, OnScrollerPointerWheel);
        }
    }

    private void BindTemplateEvents()
    {
        if (_partHourScroller != null)
        {
            _partHourScroller.ScrollChanged += OnScrollerScrollChanged;
            _partHourScroller.PointerReleased += OnScrollerPointerReleased;
            _partHourScroller.AddHandler(InputElement.PointerWheelChangedEvent, OnScrollerPointerWheel, RoutingStrategies.Tunnel);
        }
        if (_partMinuteScroller != null)
        {
            _partMinuteScroller.ScrollChanged += OnScrollerScrollChanged;
            _partMinuteScroller.PointerReleased += OnScrollerPointerReleased;
            _partMinuteScroller.AddHandler(InputElement.PointerWheelChangedEvent, OnScrollerPointerWheel, RoutingStrategies.Tunnel);
        }
        if (_partSecondScroller != null)
        {
            _partSecondScroller.ScrollChanged += OnScrollerScrollChanged;
            _partSecondScroller.PointerReleased += OnScrollerPointerReleased;
            _partSecondScroller.AddHandler(InputElement.PointerWheelChangedEvent, OnScrollerPointerWheel, RoutingStrategies.Tunnel);
        }
        if (_partAmPmScroller != null)
        {
            _partAmPmScroller.ScrollChanged += OnScrollerScrollChanged;
            _partAmPmScroller.PointerReleased += OnScrollerPointerReleased;
            _partAmPmScroller.AddHandler(InputElement.PointerWheelChangedEvent, OnScrollerPointerWheel, RoutingStrategies.Tunnel);
        }
    }

    #endregion

    #region 滚动处理

    private void OnScrollerPointerWheel(object? sender, PointerWheelEventArgs e)
    {
        if (sender is not ScrollViewer scroller) return;

        // 拦截滚轮事件，手动控制滚动距离
        e.Handled = true;

        // 计算新的滚动位置（每次滚动一个项的高度）
        var delta = e.Delta.Y > 0 ? -ItemHeight : ItemHeight;
        var newOffset = scroller.Offset.Y + delta;

        // 限制在有效范围内
        var maxOffset = scroller.Extent.Height - scroller.Viewport.Height;
        newOffset = Math.Max(0, Math.Min(maxOffset, newOffset));

        scroller.Offset = new global::Avalonia.Vector(0, newOffset);

        // 滚轮滚动时立即更新选中状态，避免视觉延迟
        // 注意：使用计算出的 newOffset，因为 scroller.Offset.Y 可能还未异步更新
        UpdateSelectionFromScroller(scroller, newOffset);
    }

    private void OnScrollerScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        // 重置确认定时器（用于惯性滚动/触摸拖拽等场景）
        if (_scrollConfirmTimer == null)
        {
            _scrollConfirmTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ScrollConfirmDelay) };
            _scrollConfirmTimer.Tick += OnScrollConfirmTimerTick;
        }

        _scrollConfirmTimer.Stop();
        _scrollConfirmTimer.Start();
    }

    private void OnScrollerPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        // 指针释放时立即确认
        ConfirmScrollSelection();
    }

    private void OnScrollConfirmTimerTick(object? sender, EventArgs e)
    {
        _scrollConfirmTimer?.Stop();
        ConfirmScrollSelection();
    }

    /// <summary>滚轮滚动时立即更新对应列的选中状态。</summary>
    private void UpdateSelectionFromScroller(ScrollViewer scroller, double offset)
    {
        // 标记正在处理滚动确认，避免 ScrollToSelected 干扰
        _isProcessingScrollConfirmation = true;

        try
        {
            // 确定是哪个列的 scroller
            if (scroller == _partHourScroller)
            {
                UpdateHourSelection(offset);
            }
            else if (scroller == _partMinuteScroller)
            {
                UpdateMinuteSelection(offset);
            }
            else if (scroller == _partSecondScroller)
            {
                UpdateSecondSelection(offset);
            }
            else if (scroller == _partAmPmScroller)
            {
                UpdateAmPmSelection(offset);
            }
        }
        finally
        {
            _isProcessingScrollConfirmation = false;
        }
    }

    /// <summary>更新小时选中状态。</summary>
    private void UpdateHourSelection(double? offset = null)
    {
        var hourIndex = GetCenterItemIndex(_partHourScroller, _hourItems.Count, offset);
        if (hourIndex >= 0 && hourIndex < _hourItems.Count)
        {
            var hourItem = _hourItems[hourIndex];
            if (!hourItem.IsDisabled)
            {
                var current = SelectedTime ?? TimeSpan.Zero;
                var newHour = Use12Hours ? Convert12To24Hour(hourItem.Value, current.Hours >= 12) : hourItem.Value;
                var newTime = new TimeSpan(newHour, current.Minutes, current.Seconds);
                newTime = ClampTime(newTime);
                SetCurrentValue(SelectedTimeProperty, newTime);
            }
        }
    }

    /// <summary>更新分钟选中状态。</summary>
    private void UpdateMinuteSelection(double? offset = null)
    {
        var minuteIndex = GetCenterItemIndex(_partMinuteScroller, _minuteItems.Count, offset);
        if (minuteIndex >= 0 && minuteIndex < _minuteItems.Count)
        {
            var minuteItem = _minuteItems[minuteIndex];
            if (!minuteItem.IsDisabled)
            {
                var current = SelectedTime ?? TimeSpan.Zero;
                var newTime = new TimeSpan(current.Hours, minuteItem.Value, current.Seconds);
                newTime = ClampTime(newTime);
                SetCurrentValue(SelectedTimeProperty, newTime);
            }
        }
    }

    /// <summary>更新秒选中状态。</summary>
    private void UpdateSecondSelection(double? offset = null)
    {
        var secondIndex = GetCenterItemIndex(_partSecondScroller, _secondItems.Count, offset);
        if (secondIndex >= 0 && secondIndex < _secondItems.Count)
        {
            var secondItem = _secondItems[secondIndex];
            if (!secondItem.IsDisabled)
            {
                var current = SelectedTime ?? TimeSpan.Zero;
                var newTime = new TimeSpan(current.Hours, current.Minutes, secondItem.Value);
                newTime = ClampTime(newTime);
                SetCurrentValue(SelectedTimeProperty, newTime);
            }
        }
    }

    /// <summary>更新 AM/PM 选中状态。</summary>
    private void UpdateAmPmSelection(double? offset = null)
    {
        var ampmIndex = GetCenterItemIndex(_partAmPmScroller, _amPmItems.Count, offset);
        if (ampmIndex >= 0 && ampmIndex < _amPmItems.Count)
        {
            var isPm = ampmIndex == 1;
            var current = SelectedTime ?? TimeSpan.Zero;
            var currentHour = current.Hours;
            var newHour = isPm
                ? (currentHour < 12 ? currentHour + 12 : currentHour)
                : (currentHour >= 12 ? currentHour - 12 : currentHour);
            var newTime = new TimeSpan(newHour, current.Minutes, current.Seconds);
            newTime = ClampTime(newTime);
            SetCurrentValue(SelectedTimeProperty, newTime);
        }
    }

    /// <summary>根据滚动位置确认选择。</summary>
    private void ConfirmScrollSelection()
    {
        if (_scrollConfirmTimer != null)
        {
            _scrollConfirmTimer.Stop();
        }

        // 标记正在处理滚动确认，避免 ScrollToSelected 干扰
        _isProcessingScrollConfirmation = true;

        try
        {
            // 根据滚动位置选择对应的时间项
            var hourIndex = GetCenterItemIndex(_partHourScroller, _hourItems.Count);
            var minuteIndex = GetCenterItemIndex(_partMinuteScroller, _minuteItems.Count);

            if (hourIndex >= 0 && hourIndex < _hourItems.Count)
            {
                var hourItem = _hourItems[hourIndex];
                if (!hourItem.IsDisabled)
                {
                    var current = SelectedTime ?? TimeSpan.Zero;
                    var newHour = Use12Hours ? Convert12To24Hour(hourItem.Value, current.Hours >= 12) : hourItem.Value;
                    var newTime = new TimeSpan(newHour, current.Minutes, current.Seconds);

                    if (minuteIndex >= 0 && minuteIndex < _minuteItems.Count)
                    {
                        var minuteItem = _minuteItems[minuteIndex];
                        if (!minuteItem.IsDisabled)
                        {
                            newTime = new TimeSpan(newHour, minuteItem.Value, current.Seconds);
                        }
                    }

                    newTime = ClampTime(newTime);
                    SetCurrentValue(SelectedTimeProperty, newTime);
                }
            }

            // 处理秒列
            if (ShowSeconds && _partSecondScroller != null)
            {
                var secondIndex = GetCenterItemIndex(_partSecondScroller, _secondItems.Count);
                if (secondIndex >= 0 && secondIndex < _secondItems.Count)
                {
                    var secondItem = _secondItems[secondIndex];
                    if (!secondItem.IsDisabled)
                    {
                        var current = SelectedTime ?? TimeSpan.Zero;
                        var newTime = new TimeSpan(current.Hours, current.Minutes, secondItem.Value);
                        newTime = ClampTime(newTime);
                        SetCurrentValue(SelectedTimeProperty, newTime);
                    }
                }
            }

            // 处理 AM/PM 列
            if (Use12Hours && _partAmPmScroller != null)
            {
                var ampmIndex = GetCenterItemIndex(_partAmPmScroller, _amPmItems.Count);
                if (ampmIndex >= 0 && ampmIndex < _amPmItems.Count)
                {
                    var isPm = ampmIndex == 1;
                    var current = SelectedTime ?? TimeSpan.Zero;
                    var currentHour = current.Hours;
                    var newHour = isPm
                        ? (currentHour < 12 ? currentHour + 12 : currentHour)
                        : (currentHour >= 12 ? currentHour - 12 : currentHour);
                    var newTime = new TimeSpan(newHour, current.Minutes, current.Seconds);
                    newTime = ClampTime(newTime);
                    SetCurrentValue(SelectedTimeProperty, newTime);
                }
            }
        }
        finally
        {
            _isProcessingScrollConfirmation = false;
        }
    }

    /// <summary>获取 ScrollViewer 中间位置的项索引。</summary>
    /// <param name="scroller">ScrollViewer 实例</param>
    /// <param name="itemCount">项目总数</param>
    /// <param name="offset">可选的滚动偏移值。如果提供，使用此值而非 scroller.Offset.Y（用于滚轮滚动时，因为 Offset 属性是异步更新的）</param>
    private static int GetCenterItemIndex(ScrollViewer? scroller, int itemCount, double? offset = null)
    {
        if (scroller == null || itemCount == 0) return 0;

        // 使用提供的 offset 或从 scroller 获取当前偏移
        var scrollOffset = offset ?? scroller.Offset.Y;

        // 与 ScrollToSelectedItem 的计算保持一致：
        // ScrollToSelectedItem 设置 scrollOffset = selectedIndex * ItemHeight
        // 所以 selectedIndex = scrollOffset / ItemHeight
        var index = (int)Math.Round(scrollOffset / ItemHeight);
        return Math.Max(0, Math.Min(itemCount - 1, index));
    }

    #endregion

    #region Pointer 事件处理（保留点击快速选择）

    private void OnHourItemPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var item = GetTimeItemFromSource(e.Source);
        if (item != null && !item.IsDisabled && item.Kind == TimeItemKind.Hour)
        {
            SelectHour(item.Value);
            ScrollToColumn(0); // 滚动到对应位置
            e.Handled = true;
        }
    }

    private void OnMinuteItemPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var item = GetTimeItemFromSource(e.Source);
        if (item != null && !item.IsDisabled && item.Kind == TimeItemKind.Minute)
        {
            SelectMinute(item.Value);
            ScrollToColumn(1);
            e.Handled = true;
        }
    }

    private void OnSecondItemPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var item = GetTimeItemFromSource(e.Source);
        if (item != null && !item.IsDisabled && item.Kind == TimeItemKind.Second)
        {
            SelectSecond(item.Value);
            ScrollToColumn(2);
            e.Handled = true;
        }
    }

    private void OnAmPmItemPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var item = GetTimeItemFromSource(e.Source);
        if (item != null && item.Kind == TimeItemKind.AmPm)
        {
            SelectAmPm(item.Value == 1);
            ScrollToColumn(3);
            e.Handled = true;
        }
    }

    /// <summary>滚动指定列到当前选中项。</summary>
    private void ScrollToColumn(int column)
    {
        switch (column)
        {
            case 0:
                ScrollToSelectedItem(_partHourScroller, _hourItems);
                break;
            case 1:
                ScrollToSelectedItem(_partMinuteScroller, _minuteItems);
                break;
            case 2:
                ScrollToSelectedItem(_partSecondScroller, _secondItems);
                break;
            case 3:
                ScrollToSelectedItem(_partAmPmScroller, _amPmItems);
                break;
        }
    }

    /// <summary>从事件源向上查找 TimeItem DataContext。</summary>
    private static TimeItem? GetTimeItemFromSource(object? source)
    {
        if (source is null) return null;

        var current = source as Control;
        while (current != null)
        {
            if (current.DataContext is TimeItem item)
                return item;
            current = current.Parent as Control;
        }
        return null;
    }

    #endregion

    #region 选择操作

    /// <summary>选择小时。</summary>
    public void SelectHour(int hour)
    {
        var current = SelectedTime ?? TimeSpan.Zero;
        var newHour = Use12Hours ? Convert12To24Hour(hour, current.Hours >= 12) : hour;
        var newTime = ClampTime(new TimeSpan(newHour, current.Minutes, current.Seconds));
        SetCurrentValue(SelectedTimeProperty, newTime);
    }

    /// <summary>选择分钟。</summary>
    public void SelectMinute(int minute)
    {
        var current = SelectedTime ?? TimeSpan.Zero;
        var newTime = ClampTime(new TimeSpan(current.Hours, minute, current.Seconds));
        SetCurrentValue(SelectedTimeProperty, newTime);
    }

    /// <summary>选择秒。</summary>
    public void SelectSecond(int second)
    {
        var current = SelectedTime ?? TimeSpan.Zero;
        var newTime = ClampTime(new TimeSpan(current.Hours, current.Minutes, second));
        SetCurrentValue(SelectedTimeProperty, newTime);
    }

    /// <summary>选择 AM/PM。</summary>
    public void SelectAmPm(bool isPm)
    {
        var current = SelectedTime ?? TimeSpan.Zero;
        var currentHour = current.Hours;
        var newHour = isPm
            ? (currentHour < 12 ? currentHour + 12 : currentHour)
            : (currentHour >= 12 ? currentHour - 12 : currentHour);
        var newTime = ClampTime(new TimeSpan(newHour, current.Minutes, current.Seconds));
        SetCurrentValue(SelectedTimeProperty, newTime);
    }

    /// <summary>应用快捷项。</summary>
    public void ApplyShortcut(TimePickerShortcut shortcut)
    {
        var current = SelectedTime;
        var newTime = ComputeShortcutTime(shortcut);
        newTime = ClampTime(newTime);
        SetCurrentValue(SelectedTimeProperty, newTime);

        RaiseEvent(new TimeChangedEventArgs(
            TimeSelectedEvent,
            this,
            current,
            newTime,
            TimeChangeSource.Shortcut,
            isUserInitiated: true));
    }

    #endregion

    #region 辅助方法

    private int Convert12To24Hour(int hour12, bool isPm)
    {
        if (hour12 == 12) return isPm ? 12 : 0;
        return isPm ? hour12 + 12 : hour12;
    }

    private TimeSpan ClampTime(TimeSpan time)
    {
        var result = time;

        if (MinTime is TimeSpan mn && result < mn)
            result = mn;

        if (MaxTime is TimeSpan mx && result > mx)
            result = mx;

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

    #endregion

    #region 键盘导航

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Handled) return;

        switch (e.Key)
        {
            case Key.Up:
                NavigateItem(-1);
                e.Handled = true;
                break;
            case Key.Down:
                NavigateItem(1);
                e.Handled = true;
                break;
            case Key.Left:
                NavigateColumn(-1);
                e.Handled = true;
                break;
            case Key.Right:
                NavigateColumn(1);
                e.Handled = true;
                break;
            case Key.Enter:
                ConfirmSelection();
                e.Handled = true;
                break;
            case Key.Home:
                NavigateToFirst();
                e.Handled = true;
                break;
            case Key.End:
                NavigateToLast();
                e.Handled = true;
                break;
        }
    }

    private void NavigateItem(int delta)
    {
        var time = SelectedTime ?? TimeSpan.Zero;

        switch (_focusedColumn)
        {
            case 0:
                var newHour = Use12Hours
                    ? Convert12To24Hour((time.Hours % 12 + delta + 12) % 12 + 1, time.Hours >= 12)
                    : (time.Hours + delta + 24) % 24;
                SelectHour(Use12Hours ? (newHour % 12 == 0 ? 12 : newHour % 12) : newHour);
                break;
            case 1:
                var minuteItems = _minuteItems.Count;
                var minuteIndex = time.Minutes / MinuteStep;
                minuteIndex = (minuteIndex + delta + minuteItems) % minuteItems;
                SelectMinute(minuteIndex * MinuteStep);
                break;
            case 2:
                var secondItems = _secondItems.Count;
                var secondIndex = time.Seconds / SecondStep;
                secondIndex = (secondIndex + delta + secondItems) % secondItems;
                SelectSecond(secondIndex * SecondStep);
                break;
            case 3:
                SelectAmPm(time.Hours < 12);
                break;
        }
    }

    private void NavigateColumn(int delta)
    {
        var maxCol = ShowSeconds ? (Use12Hours ? 3 : 2) : (Use12Hours ? 2 : 1);
        _focusedColumn = (_focusedColumn + delta + maxCol + 1) % (maxCol + 1);
    }

    private void NavigateToFirst()
    {
        if (Use12Hours) SelectHour(12);
        else SelectHour(0);
    }

    private void NavigateToLast()
    {
        if (Use12Hours) SelectHour(11);
        else SelectHour(23);
    }

    private void ConfirmSelection()
    {
        var newTime = SelectedTime ?? TimeSpan.Zero;
        RaiseEvent(new TimeChangedEventArgs(
            TimeSelectedEvent,
            this,
            null,
            newTime,
            TimeChangeSource.Keyboard,
            isUserInitiated: true));
    }

    #endregion
}