using System;
using Avalonia.Interactivity;
using Av.DatePicker.Events;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvTimePicker 的 7 个路由事件（Direct 策略）。
/// <para>详细规格见 <c>Av.TimePicker.md</c> §4（事件列表 / 触发时机矩阵）。</para>
/// </summary>
public partial class AvTimePicker
{
    #region SelectedTimeChanged — 选中时间变更

    /// <summary><see cref="AvTimePicker.SelectedTime"/> 变化时立即触发（含受控同步），Direct 路由。</summary>
    public static readonly RoutedEvent<TimeChangedEventArgs> SelectedTimeChangedEvent =
        RoutedEvent.Register<AvTimePicker, TimeChangedEventArgs>(
            nameof(SelectedTimeChanged), RoutingStrategies.Direct);

    /// <summary><see cref="AvTimePicker.SelectedTime"/> 变更事件。</summary>
    public event EventHandler<TimeChangedEventArgs>? SelectedTimeChanged
    {
        add => AddHandler(SelectedTimeChangedEvent, value);
        remove => RemoveHandler(SelectedTimeChangedEvent, value);
    }

    #endregion

    #region TimeSelected — 用户在面板中确认选择

    /// <summary>用户在面板中<strong>确认</strong>选择时触发（关闭面板或点快捷），Direct 路由。</summary>
    public static readonly RoutedEvent<TimeChangedEventArgs> TimeSelectedEvent =
        RoutedEvent.Register<AvTimePicker, TimeChangedEventArgs>(
            nameof(TimeSelected), RoutingStrategies.Direct);

    /// <summary>时间确认事件（粒度粗，仅 1 次；用于业务提交/数据持久化）。</summary>
    public event EventHandler<TimeChangedEventArgs>? TimeSelected
    {
        add => AddHandler(TimeSelectedEvent, value);
        remove => RemoveHandler(TimeSelectedEvent, value);
    }

    #endregion

    #region DropDownOpened — 弹出层打开

    /// <summary>弹出层打开时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> DropDownOpenedEvent =
        RoutedEvent.Register<AvTimePicker, RoutedEventArgs>(
            nameof(DropDownOpened), RoutingStrategies.Direct);

    /// <summary>下拉打开事件。</summary>
    public event EventHandler<RoutedEventArgs>? DropDownOpened
    {
        add => AddHandler(DropDownOpenedEvent, value);
        remove => RemoveHandler(DropDownOpenedEvent, value);
    }

    #endregion

    #region DropDownClosed — 弹出层关闭

    /// <summary>弹出层关闭时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> DropDownClosedEvent =
        RoutedEvent.Register<AvTimePicker, RoutedEventArgs>(
            nameof(DropDownClosed), RoutingStrategies.Direct);

    /// <summary>下拉关闭事件。</summary>
    public event EventHandler<RoutedEventArgs>? DropDownClosed
    {
        add => AddHandler(DropDownClosedEvent, value);
        remove => RemoveHandler(DropDownClosedEvent, value);
    }

    #endregion

    #region MinTimeReached — 触达 MinTime

    /// <summary><see cref="AvTimePicker.SelectedTime"/> 触达 <see cref="AvTimePicker.MinTime"/> 时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> MinTimeReachedEvent =
        RoutedEvent.Register<AvTimePicker, RoutedEventArgs>(
            nameof(MinTimeReached), RoutingStrategies.Direct);

    /// <summary>触达最小时间事件。</summary>
    public event EventHandler<RoutedEventArgs>? MinTimeReached
    {
        add => AddHandler(MinTimeReachedEvent, value);
        remove => RemoveHandler(MinTimeReachedEvent, value);
    }

    #endregion

    #region MaxTimeReached — 触达 MaxTime

    /// <summary><see cref="AvTimePicker.SelectedTime"/> 触达 <see cref="AvTimePicker.MaxTime"/> 时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> MaxTimeReachedEvent =
        RoutedEvent.Register<AvTimePicker, RoutedEventArgs>(
            nameof(MaxTimeReached), RoutingStrategies.Direct);

    /// <summary>触达最大时间事件。</summary>
    public event EventHandler<RoutedEventArgs>? MaxTimeReached
    {
        add => AddHandler(MaxTimeReachedEvent, value);
        remove => RemoveHandler(MaxTimeReachedEvent, value);
    }

    #endregion

    #region ParseError — 文本解析失败

    /// <summary>文本解析失败时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<ParseErrorEventArgs> ParseErrorEvent =
        RoutedEvent.Register<AvTimePicker, ParseErrorEventArgs>(
            nameof(ParseError), RoutingStrategies.Direct);

    /// <summary>解析错误事件。</summary>
    public event EventHandler<ParseErrorEventArgs>? ParseError
    {
        add => AddHandler(ParseErrorEvent, value);
        remove => RemoveHandler(ParseErrorEvent, value);
    }

    #endregion
}