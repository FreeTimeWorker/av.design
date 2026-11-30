using System;
using System.Collections.Generic;
using Avalonia;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvTimePanel 的 StyledProperty / DirectProperty 声明 + 公开访问器。
/// <para>详细规格见 <c>Av.TimePicker.md</c> §13。</para>
/// </summary>
public partial class AvTimePanel
{
    #region Styled Properties

    /// <summary>当前选中时间。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<TimeSpan?> SelectedTimeProperty =
        AvaloniaProperty.Register<AvTimePanel, TimeSpan?>(nameof(SelectedTime));

    /// <summary>显示/解析格式。默认 <c>"HH:mm"</c>。</summary>
    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<AvTimePanel, string>(nameof(Format), "HH:mm");

    /// <summary>分钟列步长。默认 <c>1</c>。</summary>
    public static readonly StyledProperty<int> MinuteStepProperty =
        AvaloniaProperty.Register<AvTimePanel, int>(nameof(MinuteStep), 1);

    /// <summary>秒列步长。默认 <c>1</c>。</summary>
    public static readonly StyledProperty<int> SecondStepProperty =
        AvaloniaProperty.Register<AvTimePanel, int>(nameof(SecondStep), 1);

    /// <summary>是否使用 12 小时制。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> Use12HoursProperty =
        AvaloniaProperty.Register<AvTimePanel, bool>(nameof(Use12Hours), false);

    /// <summary>最小可选时间。默认 <c>null</c>（无下界）。</summary>
    public static readonly StyledProperty<TimeSpan?> MinTimeProperty =
        AvaloniaProperty.Register<AvTimePanel, TimeSpan?>(nameof(MinTime));

    /// <summary>最大可选时间。默认 <c>null</c>（无上界）。</summary>
    public static readonly StyledProperty<TimeSpan?> MaxTimeProperty =
        AvaloniaProperty.Register<AvTimePanel, TimeSpan?>(nameof(MaxTime));

    /// <summary>不可选时间集合。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<IList<TimeSpan>?> DisabledTimesProperty =
        AvaloniaProperty.Register<AvTimePanel, IList<TimeSpan>?>(nameof(DisabledTimes));

    /// <summary>快捷入口集合。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<IList<object>?> ShortcutsProperty =
        AvaloniaProperty.Register<AvTimePanel, IList<object>?>(nameof(Shortcuts));

    #endregion

    #region Direct (Read-only) Properties

    /// <summary>小时项集合（用于模板绑定）。</summary>
    public static readonly DirectProperty<AvTimePanel, IReadOnlyList<TimeItem>> HourItemsProperty =
        AvaloniaProperty.RegisterDirect<AvTimePanel, IReadOnlyList<TimeItem>>(
            nameof(HourItems),
            o => o.HourItems);

    /// <summary>分钟项集合（用于模板绑定）。</summary>
    public static readonly DirectProperty<AvTimePanel, IReadOnlyList<TimeItem>> MinuteItemsProperty =
        AvaloniaProperty.RegisterDirect<AvTimePanel, IReadOnlyList<TimeItem>>(
            nameof(MinuteItems),
            o => o.MinuteItems);

    /// <summary>秒项集合（用于模板绑定）。</summary>
    public static readonly DirectProperty<AvTimePanel, IReadOnlyList<TimeItem>> SecondItemsProperty =
        AvaloniaProperty.RegisterDirect<AvTimePanel, IReadOnlyList<TimeItem>>(
            nameof(SecondItems),
            o => o.SecondItems);

    /// <summary>AM/PM 项集合（用于模板绑定，仅 Use12Hours=true 时使用）。</summary>
    public static readonly DirectProperty<AvTimePanel, IReadOnlyList<TimeItem>> AmPmItemsProperty =
        AvaloniaProperty.RegisterDirect<AvTimePanel, IReadOnlyList<TimeItem>>(
            nameof(AmPmItems),
            o => o.AmPmItems);

    /// <summary>是否显示秒列（由 Format 决定）。</summary>
    public static readonly DirectProperty<AvTimePanel, bool> ShowSecondsProperty =
        AvaloniaProperty.RegisterDirect<AvTimePanel, bool>(
            nameof(ShowSeconds),
            o => o.ShowSeconds);

    #endregion

    #region 属性访问器 — StyledProperty

    /// <inheritdoc cref="SelectedTimeProperty"/>
    public TimeSpan? SelectedTime
    {
        get => GetValue(SelectedTimeProperty);
        set => SetValue(SelectedTimeProperty, value);
    }

    /// <inheritdoc cref="FormatProperty"/>
    public string Format
    {
        get => GetValue(FormatProperty);
        set => SetValue(FormatProperty, value);
    }

    /// <inheritdoc cref="MinuteStepProperty"/>
    public int MinuteStep
    {
        get => GetValue(MinuteStepProperty);
        set => SetValue(MinuteStepProperty, value);
    }

    /// <inheritdoc cref="SecondStepProperty"/>
    public int SecondStep
    {
        get => GetValue(SecondStepProperty);
        set => SetValue(SecondStepProperty, value);
    }

    /// <inheritdoc cref="Use12HoursProperty"/>
    public bool Use12Hours
    {
        get => GetValue(Use12HoursProperty);
        set => SetValue(Use12HoursProperty, value);
    }

    /// <inheritdoc cref="MinTimeProperty"/>
    public TimeSpan? MinTime
    {
        get => GetValue(MinTimeProperty);
        set => SetValue(MinTimeProperty, value);
    }

    /// <inheritdoc cref="MaxTimeProperty"/>
    public TimeSpan? MaxTime
    {
        get => GetValue(MaxTimeProperty);
        set => SetValue(MaxTimeProperty, value);
    }

    /// <inheritdoc cref="DisabledTimesProperty"/>
    public IList<TimeSpan>? DisabledTimes
    {
        get => GetValue(DisabledTimesProperty);
        set => SetValue(DisabledTimesProperty, value);
    }

    /// <inheritdoc cref="ShortcutsProperty"/>
    public IList<object>? Shortcuts
    {
        get => GetValue(ShortcutsProperty);
        set => SetValue(ShortcutsProperty, value);
    }

    #endregion

    #region 属性访问器 — DirectProperty 只读派生

    /// <inheritdoc cref="HourItemsProperty"/>
    public IReadOnlyList<TimeItem> HourItems => _hourItems;

    /// <inheritdoc cref="MinuteItemsProperty"/>
    public IReadOnlyList<TimeItem> MinuteItems => _minuteItems;

    /// <inheritdoc cref="SecondItemsProperty"/>
    public IReadOnlyList<TimeItem> SecondItems => _secondItems;

    /// <inheritdoc cref="AmPmItemsProperty"/>
    public IReadOnlyList<TimeItem> AmPmItems => _amPmItems;

    /// <inheritdoc cref="ShowSecondsProperty"/>
    public bool ShowSeconds => Format.Contains("ss");

    #endregion
}