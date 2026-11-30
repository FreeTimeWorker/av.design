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
using Av.DatePicker.Models;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvCalendarPanel：AvDatePicker 的核心子控件（Task C1.2），也是 Av UI 设计系统中可独立使用的
/// 纯呈现层日历面板。
/// <para>
/// 骨架实现：继承 <see cref="TemplatedControl"/>（不依赖 <see cref="TemplatedControl"/> 之外的复杂基类）。
/// 接收 <see cref="DisplayMonth"/> / <see cref="SelectedDate"/>；emit <see cref="DateSelected"/>；
/// 支持 <see cref="DisplayMode"/> = Date / Week / Month / Year 四种视图模式；
/// 内部 6×7 网格 <see cref="DayCell"/> 生成器按 <see cref="DisplayMode"/> 切换日 / 周 / 月 / 年单元格；
/// 键盘导航支持 ↑↓←→ 移动 / Enter 选中 / PageUp/PageDown 翻月 / Shift+PageUp/PageDown 翻年。
/// </para>
/// <para>
/// 与 <c>AvDatePicker</c> 主控件的差异（见 <c>Av.DatePicker.md</c> §13）：
/// <list type="bullet">
///   <item>无 <c>Format</c> / <c>IsReadOnly</c> / <c>HasError</c> / <c>ErrorMessage</c> / <c>Placeholder</c> / <c>IsClearable</c>（输入框属性）</item>
///   <item>新增 <see cref="IsSundayDisabled"/> / <see cref="IsWeekendHighlighted"/> / <see cref="ShowWeekNumbers"/>（面板级配置）</item>
/// </list>
/// </para>
/// <para>本类为 partial，详见 <c>AvCalendarPanel.Properties.cs</c> / <c>.Events.cs</c> / <c>.DayCell.cs</c> / <c>.Interaction.cs</c>。</para>
/// </summary>
public partial class AvCalendarPanel : TemplatedControl
{
    #region Static Ctor — 属性联动注册

    static AvCalendarPanel()
    {
        // SelectedDate 变化 → 推派生属性（IsAtMin/Max/Today）+ 触发 DateSelected
        SelectedDateProperty.Changed.AddClassHandler<AvCalendarPanel>((o, e) => o.OnSelectedDateChanged(e));

        // DisplayMonth 变化 → 触发 MonthChanged + 重算 DayCells
        DisplayMonthProperty.Changed.AddClassHandler<AvCalendarPanel>((o, e) => o.OnDisplayMonthChanged(e));

        // DisplayMode 变化 → 触发 DisplayModeChanged + 伪类
        DisplayModeProperty.Changed.AddClassHandler<AvCalendarPanel>((o, e) => o.OnDisplayModeChanged(e));

        // FirstDayOfWeek 变化 → 重算 DayCells
        FirstDayOfWeekProperty.Changed.AddClassHandler<AvCalendarPanel>((o, _) => o.RebuildDayCells());

        // MinDate / MaxDate 变化 → 重算 DayCells（单元格禁用态）
        MinDateProperty.Changed.AddClassHandler<AvCalendarPanel>((o, _) => o.RebuildDayCells());
        MaxDateProperty.Changed.AddClassHandler<AvCalendarPanel>((o, _) => o.RebuildDayCells());
        DisabledDatesProperty.Changed.AddClassHandler<AvCalendarPanel>((o, _) => o.RebuildDayCells());

        // 伪类联动
        DisplayModeProperty.Changed.AddClassHandler<AvCalendarPanel>((o, _) => o.UpdatePseudoClasses());
        FirstDayOfWeekProperty.Changed.AddClassHandler<AvCalendarPanel>((o, _) => { });
        ShowTodayProperty.Changed.AddClassHandler<AvCalendarPanel>((o, _) => o.UpdatePseudoClasses());
        IsSundayDisabledProperty.Changed.AddClassHandler<AvCalendarPanel>((o, _) => o.RebuildDayCells());
        IsWeekendHighlightedProperty.Changed.AddClassHandler<AvCalendarPanel>((o, _) => o.UpdatePseudoClasses());
        ShowWeekNumbersProperty.Changed.AddClassHandler<AvCalendarPanel>((o, _) => { o.UpdatePseudoClasses(); o.RebuildDayCells(); });
        IsReadOnlyProperty.Changed.AddClassHandler<AvCalendarPanel>((o, _) => o.UpdatePseudoClasses());
        IsEnabledProperty.Changed.AddClassHandler<AvCalendarPanel>((o, _) => o.UpdatePseudoClasses());

        // 范围预览属性联动
        RangeStartDateProperty.Changed.AddClassHandler<AvCalendarPanel>((o, _) => o.RebuildDayCells());
        RangeEndDateProperty.Changed.AddClassHandler<AvCalendarPanel>((o, _) => o.RebuildDayCells());
        HoverDateProperty.Changed.AddClassHandler<AvCalendarPanel>((o, _) => o.RebuildDayCells());
    }

    #endregion

    #region Fields

    /// <summary>内部日单元格集合（6 行 × 7 列 = 42），用于 <c>ItemsControl#PART_DayGrid</c> 数据源。</summary>
    private readonly AvaloniaList<DayCell> _dayCells = new();

    /// <summary>内部周序号列（6 行，可选显示 ISO 周号）。</summary>
    private readonly AvaloniaList<int> _weekNumbers = new();

    /// <summary>星期行（7 项，按 <see cref="FirstDayOfWeek"/> 推断顺序）。</summary>
    private readonly AvaloniaList<string> _weekdayLabels = new();

    /// <summary>当前键盘光标所在单元格索引（0..41；用于方向键导航）。</summary>
    private int _focusedCellIndex = -1;

    /// <summary>模板应用时缓存的 PART 引用。</summary>
    private global::Avalonia.Controls.Button? _partPrevButton;
    private global::Avalonia.Controls.Button? _partNextButton;
    private global::Avalonia.Controls.Button? _partTodayButton;
    private global::Avalonia.Controls.Button? _partThisWeekButton;
    private global::Avalonia.Controls.Button? _partThisMonthButton;
    private global::Avalonia.Controls.Button? _partThisYearButton;
    private TextBlock? _partHeaderText;
    private ItemsControl? _partDayGrid7x6;
    private ItemsControl? _partWeekGrid;
    private ItemsControl? _partDayGrid4x3;

    #endregion

    #region Ctor

    /// <summary>创建 AvCalendarPanel 实例。</summary>
    public AvCalendarPanel()
    {
        // 初始填充 42 个空 DayCell（按需刷新）
        RebuildDayCells();
        UpdatePseudoClasses();
    }

    #endregion

    #region 属性访问器 — 见 AvCalendarPanel.Properties.cs

    // 12 个 StyledProperty 公开属性访问器见 partial Properties.cs
    // 4 个 DirectProperty 只读属性访问器见 partial Properties.cs

    #endregion

    #region 核心联动：SelectedDate / DisplayMonth / DisplayMode 变化

    private void OnSelectedDateChanged(AvaloniaPropertyChangedEventArgs e)
    {
        var oldD = e.OldValue as DateTime?;
        var newD = e.NewValue as DateTime?;

        // 触界检测 → 派发 MinDateReached / MaxDateReached
        if (MinDate is DateTime mn && newD == mn && oldD != mn)
        {
            RaiseEvent(new RoutedEventArgs(MinDateReachedEvent, this));
        }
        if (MaxDate is DateTime mx && newD == mx && oldD != mx)
        {
            RaiseEvent(new RoutedEventArgs(MaxDateReachedEvent, this));
        }

        // 自动跟随：SelectedDate 落出 DisplayMonth → 翻月
        if (newD is DateTime nd)
        {
            var newMonth = new DateTime(nd.Year, nd.Month, 1);
            if (newMonth != new DateTime(DisplayMonth.Year, DisplayMonth.Month, 1))
            {
                SetCurrentValue(DisplayMonthProperty, newMonth);
                // SetCurrentValue 会触发 OnDisplayMonthChanged，故不在此处再派 MonthChanged
            }
        }

        // 派发 DateSelected（Direct 路由）
        RaiseEvent(new DateChangedEventArgs(
            DateSelectedEvent,
            this,
            oldD,
            newD,
            DateChangeSource.Unknown,
            isUserInitiated: false));

        // 刷新日单元格（高亮/选中态）
        RefreshDayCellsSelection();
        UpdatePseudoClasses();
    }

    private void OnDisplayMonthChanged(AvaloniaPropertyChangedEventArgs e)
    {
        var oldM = e.OldValue is DateTime od ? new DateTime(od.Year, od.Month, 1) : DateTime.Today;
        var newM = e.NewValue is DateTime nd ? new DateTime(nd.Year, nd.Month, 1) : DateTime.Today;

        if (oldM == newM) return;

        var delta = (newM.Year - oldM.Year) * 12 + (newM.Month - oldM.Month);

        // 派发 MonthChanged
        RaiseEvent(new MonthChangedEventArgs(MonthChangedEvent, this, oldM, newM, delta));

        // 重建单元格
        RebuildDayCells();

        // 同步 HeaderText
        UpdateHeaderText();
    }

    private void OnDisplayModeChanged(AvaloniaPropertyChangedEventArgs e)
    {
        var oldMode = e.OldValue is DatePickerMode om ? om : DatePickerMode.Date;
        var newMode = e.NewValue is DatePickerMode nm ? nm : DatePickerMode.Date;

        if (oldMode == newMode) return;

        RaiseEvent(new DisplayModeChangedEventArgs(DisplayModeChangedEvent, this, oldMode, newMode));

        // 更新伪类（确保在 RebuildDayCells 之前）
        UpdatePseudoClasses();

        RebuildDayCells();
        // 同步模板状态（包括 Today 按钮文本、HeaderText）
        SyncTemplateState();
    }

    #endregion
}
