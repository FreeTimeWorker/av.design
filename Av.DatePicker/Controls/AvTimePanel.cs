using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Av.DatePicker.Enums;
using Av.DatePicker.Events;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvTimePanel：AvTimePicker 的核心子控件（Task C2.2），提供三列滚动选择器（时/分/秒）。
/// <para>
/// 骨架实现：继承 <see cref="TemplatedControl"/>。接收 <see cref="SelectedTime"/>；
/// 支持滚轮滚动 + 键盘导航；可选 12 小时制（AM/PM 第四列）。
/// </para>
/// <para>
/// 本类为 partial，详见：
/// <list type="bullet">
///   <item><c>AvTimePanel.Properties.cs</c> — 属性声明</item>
///   <item><c>AvTimePanel.Events.cs</c> — 路由事件</item>
///   <item><c>AvTimePanel.Interaction.cs</c> — 键盘/模板交互</item>
/// </list>
/// </para>
/// </summary>
public partial class AvTimePanel : TemplatedControl
{
    #region Static Ctor — 属性联动注册

    static AvTimePanel()
    {
        // SelectedTime 变化 → 刷新时间项 + 触发事件
        SelectedTimeProperty.Changed.AddClassHandler<AvTimePanel>((o, e) => o.OnSelectedTimeChanged(e));

        // Format 变化 → 刷新 ShowSeconds 派生 + 时间项 + 伪类
        FormatProperty.Changed.AddClassHandler<AvTimePanel>((o, _) =>
        {
            o.RaisePropertyChanged(ShowSecondsProperty, !o.ShowSeconds, o.ShowSeconds);
            o.RebuildAllItems();
            o.UpdatePseudoClasses();
        });

        // MinuteStep / SecondStep 变化 → 刷新分/秒项
        MinuteStepProperty.Changed.AddClassHandler<AvTimePanel>((o, _) => o.RebuildMinuteItems());
        SecondStepProperty.Changed.AddClassHandler<AvTimePanel>((o, _) => o.RebuildSecondItems());

        // Use12Hours 变化 → 刷新所有时间项 + 伪类
        Use12HoursProperty.Changed.AddClassHandler<AvTimePanel>((o, _) =>
        {
            o.RebuildAllItems();
            o.UpdatePseudoClasses();
        });

        // MinTime / MaxTime 变化 → 刷新所有时间项
        MinTimeProperty.Changed.AddClassHandler<AvTimePanel>((o, _) => o.RebuildAllItems());
        MaxTimeProperty.Changed.AddClassHandler<AvTimePanel>((o, _) => o.RebuildAllItems());
        DisabledTimesProperty.Changed.AddClassHandler<AvTimePanel>((o, _) => o.RebuildAllItems());

        // IsEnabled 变化 → 伪类
        IsEnabledProperty.Changed.AddClassHandler<AvTimePanel>((o, _) => o.UpdatePseudoClasses());
    }

    #endregion

    #region Fields

    private readonly AvaloniaList<TimeItem> _hourItems = new();
    private readonly AvaloniaList<TimeItem> _minuteItems = new();
    private readonly AvaloniaList<TimeItem> _secondItems = new();
    private readonly AvaloniaList<TimeItem> _amPmItems = new();

    private ScrollViewer? _partHourScroller;
    private ScrollViewer? _partMinuteScroller;
    private ScrollViewer? _partSecondScroller;
    private ScrollViewer? _partAmPmScroller;

    private ItemsControl? _partHourList;
    private ItemsControl? _partMinuteList;
    private ItemsControl? _partSecondList;
    private ItemsControl? _partAmPmList;

    /// <summary>当前焦点列（0=小时 / 1=分钟 / 2=秒 / 3=AM-PM）。</summary>
    private int _focusedColumn = 0;

    /// <summary>每列可见项数（用于计算滚动位置）。</summary>
    private const int VisibleItemCount = 7;

    /// <summary>每项高度（与主题 token 对齐）。</summary>
    private const double ItemHeight = 32;

    /// <summary>顶部/底部占位高度（让首尾项能滚动到中间）：224/2 - 32/2 = 96。</summary>
    private const double PaddingHeight = 96;

    /// <summary>标记：正在处理滚动确认，跳过 ScrollToSelected。</summary>
    private bool _isProcessingScrollConfirmation = false;

    #endregion

    #region Ctor

    /// <summary>创建 AvTimePanel 实例。</summary>
    public AvTimePanel()
    {
        // 初始生成时间项
        RebuildAllItems();
        UpdatePseudoClasses();
    }

    #endregion

    #region 核心联动：SelectedTime 变化

    private void OnSelectedTimeChanged(AvaloniaPropertyChangedEventArgs e)
    {
        var oldTime = e.OldValue as TimeSpan?;
        var newTime = e.NewValue as TimeSpan?;

        // 触界检测
        if (MinTime is TimeSpan mn && newTime == mn && oldTime != mn)
        {
            RaiseEvent(new RoutedEventArgs(MinTimeReachedEvent, this));
        }
        if (MaxTime is TimeSpan mx && newTime == mx && oldTime != mx)
        {
            RaiseEvent(new RoutedEventArgs(MaxTimeReachedEvent, this));
        }

        // 派发 SelectedTimeChanged
        RaiseEvent(new TimeChangedEventArgs(
            SelectedTimeChangedEvent,
            this,
            oldTime,
            newTime,
            TimeChangeSource.Unknown,
            isUserInitiated: false));

        // 刷新时间项选中态
        RefreshItemsSelection();
        UpdatePseudoClasses();

        // 滚动到选中项（但跳过滚动确认期间，避免冲突）
        if (!_isProcessingScrollConfirmation)
        {
            ScrollToSelected();
        }
    }

    #endregion

    #region 时间项生成

    private void RebuildAllItems()
    {
        RebuildHourItems();
        RebuildMinuteItems();
        RebuildSecondItems();
        RebuildAmPmItems();
    }

    private void RebuildHourItems()
    {
        _hourItems.Clear();
        var selectedHour = SelectedTime?.Hours ?? 0;
        var maxHour = Use12Hours ? 12 : 23;
        var minHour = Use12Hours ? 1 : 0;

        for (int h = minHour; h <= maxHour; h++)
        {
            var hour = Use12Hours && h == 12 ? 0 : h; // 12 小时制下 12 点 = 0 点
            var isDisabled = IsHourDisabled(h);
            var isSelected = Use12Hours
                ? (selectedHour % 12 == h % 12)
                : (selectedHour == h);

            _hourItems.Add(new TimeItem
            {
                Value = h,
                DisplayText = h.ToString("00"),
                IsSelected = isSelected,
                IsDisabled = isDisabled,
                Kind = TimeItemKind.Hour,
            });
        }
    }

    private void RebuildMinuteItems()
    {
        _minuteItems.Clear();
        var selectedMinute = SelectedTime?.Minutes ?? 0;
        var step = Math.Max(1, MinuteStep);

        for (int m = 0; m < 60; m += step)
        {
            var isDisabled = IsMinuteDisabled(m);
            _minuteItems.Add(new TimeItem
            {
                Value = m,
                DisplayText = m.ToString("00"),
                IsSelected = selectedMinute == m,
                IsDisabled = isDisabled,
                Kind = TimeItemKind.Minute,
            });
        }
    }

    private void RebuildSecondItems()
    {
        _secondItems.Clear();
        var selectedSecond = SelectedTime?.Seconds ?? 0;
        var step = Math.Max(1, SecondStep);

        for (int s = 0; s < 60; s += step)
        {
            var isDisabled = IsSecondDisabled(s);
            _secondItems.Add(new TimeItem
            {
                Value = s,
                DisplayText = s.ToString("00"),
                IsSelected = selectedSecond == s,
                IsDisabled = isDisabled,
                Kind = TimeItemKind.Second,
            });
        }
    }

    private void RebuildAmPmItems()
    {
        _amPmItems.Clear();
        if (!Use12Hours) return;

        var selectedHour = SelectedTime?.Hours ?? 0;
        var isPm = selectedHour >= 12;

        _amPmItems.Add(new TimeItem
        {
            Value = 0, // AM
            DisplayText = "AM",
            IsSelected = !isPm,
            IsDisabled = false,
            Kind = TimeItemKind.AmPm,
        });
        _amPmItems.Add(new TimeItem
        {
            Value = 1, // PM
            DisplayText = "PM",
            IsSelected = isPm,
            IsDisabled = false,
            Kind = TimeItemKind.AmPm,
        });
    }

    private void RefreshItemsSelection()
    {
        var selectedHour = SelectedTime?.Hours ?? 0;
        var selectedMinute = SelectedTime?.Minutes ?? 0;
        var selectedSecond = SelectedTime?.Seconds ?? 0;
        var isPm = selectedHour >= 12;

        // 刷新小时选中态（直接更新属性，避免替换对象）
        for (int i = 0; i < _hourItems.Count; i++)
        {
            var item = _hourItems[i];
            var isSelected = Use12Hours
                ? (selectedHour % 12 == (item.Value == 12 ? 0 : item.Value) % 12)
                : (selectedHour == item.Value);
            item.IsSelected = isSelected;
        }

        // 刷新分钟选中态
        for (int i = 0; i < _minuteItems.Count; i++)
        {
            var item = _minuteItems[i];
            item.IsSelected = selectedMinute == item.Value;
        }

        // 刷新秒选中态
        for (int i = 0; i < _secondItems.Count; i++)
        {
            var item = _secondItems[i];
            item.IsSelected = selectedSecond == item.Value;
        }

        // 刷新 AM/PM 选中态
        if (Use12Hours)
        {
            for (int i = 0; i < _amPmItems.Count; i++)
            {
                var item = _amPmItems[i];
                item.IsSelected = (item.Value == 1) == isPm;
            }
        }
    }

    #endregion

    #region 禁用检测

    private bool IsHourDisabled(int hour)
    {
        // 基于 MinTime/MaxTime 检测
        if (MinTime is TimeSpan mn)
        {
            var minHour = Use12Hours ? (mn.Hours % 12) : mn.Hours;
            if (hour < minHour) return true;
        }
        if (MaxTime is TimeSpan mx)
        {
            var maxHour = Use12Hours ? (mx.Hours % 12) : mx.Hours;
            if (hour > maxHour) return true;
        }
        return false;
    }

    private bool IsMinuteDisabled(int minute)
    {
        if (MinTime is TimeSpan mn && MaxTime is TimeSpan mx)
        {
            // 如果分钟在范围内但小时已触界，可能需要禁用
            var selectedHour = SelectedTime?.Hours ?? 0;
            if (selectedHour == mn.Hours && minute < mn.Minutes) return true;
            if (selectedHour == mx.Hours && minute > mx.Minutes) return true;
        }
        return false;
    }

    private bool IsSecondDisabled(int second)
    {
        if (MinTime is TimeSpan mn && MaxTime is TimeSpan mx)
        {
            var selectedHour = SelectedTime?.Hours ?? 0;
            var selectedMinute = SelectedTime?.Minutes ?? 0;
            if (selectedHour == mn.Hours && selectedMinute == mn.Minutes && second < mn.Seconds) return true;
            if (selectedHour == mx.Hours && selectedMinute == mx.Minutes && second > mx.Seconds) return true;
        }
        return false;
    }

    #endregion

    #region 滚动到选中项

    private void ScrollToSelected()
    {
        // 让选中项居中显示
        ScrollToSelectedItem(_partHourScroller, _hourItems);
        ScrollToSelectedItem(_partMinuteScroller, _minuteItems);
        ScrollToSelectedItem(_partSecondScroller, _secondItems);
        if (Use12Hours)
        {
            ScrollToSelectedItem(_partAmPmScroller, _amPmItems);
        }
    }

    private void ScrollToSelectedItem(ScrollViewer? scroller, IReadOnlyList<TimeItem> items)
    {
        if (scroller == null) return;

        int selectedIndex = -1;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].IsSelected)
            {
                selectedIndex = i;
                break;
            }
        }

        if (selectedIndex >= 0)
        {
            // 让选中项居中显示
            // 选中项中心 Y 坐标 = selectedIndex * ItemHeight + ItemHeight/2 + PaddingHeight（相对于内容顶部）
            // viewport 中心 Y 坐标（相对于可视区域顶部）= viewportHeight/2
            // 要让选中项居中：scrollOffset = selectedIndex * ItemHeight
            // 因为：viewportCenter = scrollOffset + viewportHeight/2 = selectedIndex * ItemHeight + ItemHeight/2 + PaddingHeight
            //       => scrollOffset = selectedIndex * ItemHeight + ItemHeight/2 + PaddingHeight - viewportHeight/2
            // 但更简单的公式是：scrollOffset = selectedIndex * ItemHeight（选中项在 viewport 正中间）
            // 
            // 验证：当 scrollOffset = selectedIndex * ItemHeight 时，
            // 选中项中心相对于可视区域顶部的位置 = selectedIndex * ItemHeight + ItemHeight/2 + PaddingHeight - scrollOffset
            //                                         = ItemHeight/2 + PaddingHeight = 16 + 96 = 112 = viewportHeight/2 ✓
            var offset = selectedIndex * ItemHeight;
            scroller.Offset = new global::Avalonia.Vector(0, Math.Max(0, offset));
        }
    }

    #endregion

    #region 伪类更新

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":has-value", SelectedTime != null);
        PseudoClasses.Set(":use-12-hours", Use12Hours);
        PseudoClasses.Set(":show-seconds", ShowSeconds);
        PseudoClasses.Set(":disabled", !IsEnabled);
    }

    #endregion
}