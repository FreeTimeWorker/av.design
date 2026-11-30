using Avalonia;
using Avalonia.Interactivity;
using Av.DatePicker.Events;

namespace Av.DatePicker.Controls
{
    /// <summary>
    /// AvDateTimePicker 的路由事件声明。
    /// </summary>
    public partial class AvDateTimePicker
    {
        /// <summary>SelectedDateTime 变更时立即触发。</summary>
        public static readonly RoutedEvent<DateTimeChangedEventArgs> SelectedDateTimeChangedEvent =
            RoutedEvent.Register<AvDateTimePicker, DateTimeChangedEventArgs>(
                nameof(SelectedDateTimeChanged),
                RoutingStrategies.Direct);

        /// <summary>用户确认选择时触发（关闭面板或点快捷）。</summary>
        public static readonly RoutedEvent<DateTimeChangedEventArgs> DateTimeSelectedEvent =
            RoutedEvent.Register<AvDateTimePicker, DateTimeChangedEventArgs>(
                nameof(DateTimeSelected),
                RoutingStrategies.Direct);

        /// <summary>弹出层打开时触发。</summary>
        public static readonly RoutedEvent<RoutedEventArgs> DropDownOpenedEvent =
            RoutedEvent.Register<AvDateTimePicker, RoutedEventArgs>(
                nameof(DropDownOpened),
                RoutingStrategies.Direct);

        /// <summary>弹出层关闭时触发。</summary>
        public static readonly RoutedEvent<RoutedEventArgs> DropDownClosedEvent =
            RoutedEvent.Register<AvDateTimePicker, RoutedEventArgs>(
                nameof(DropDownClosed),
                RoutingStrategies.Direct);

        /// <summary>日期部分变更时触发。</summary>
        public static readonly RoutedEvent<DateChangedEventArgs> DatePartChangedEvent =
            RoutedEvent.Register<AvDateTimePicker, DateChangedEventArgs>(
                nameof(DatePartChanged),
                RoutingStrategies.Direct);

        /// <summary>时间部分变更时触发。</summary>
        public static readonly RoutedEvent<TimeChangedEventArgs> TimePartChangedEvent =
            RoutedEvent.Register<AvDateTimePicker, TimeChangedEventArgs>(
                nameof(TimePartChanged),
                RoutingStrategies.Direct);

        #region 事件访问器

        /// <summary><inheritdoc cref="SelectedDateTimeChangedEvent"/></summary>
        public event EventHandler<DateTimeChangedEventArgs>? SelectedDateTimeChanged
        {
            add => AddHandler(SelectedDateTimeChangedEvent, value);
            remove => RemoveHandler(SelectedDateTimeChangedEvent, value);
        }

        /// <summary><inheritdoc cref="DateTimeSelectedEvent"/></summary>
        public event EventHandler<DateTimeChangedEventArgs>? DateTimeSelected
        {
            add => AddHandler(DateTimeSelectedEvent, value);
            remove => RemoveHandler(DateTimeSelectedEvent, value);
        }

        /// <summary><inheritdoc cref="DropDownOpenedEvent"/></summary>
        public event EventHandler<RoutedEventArgs>? DropDownOpened
        {
            add => AddHandler(DropDownOpenedEvent, value);
            remove => RemoveHandler(DropDownOpenedEvent, value);
        }

        /// <summary><inheritdoc cref="DropDownClosedEvent"/></summary>
        public event EventHandler<RoutedEventArgs>? DropDownClosed
        {
            add => AddHandler(DropDownClosedEvent, value);
            remove => RemoveHandler(DropDownClosedEvent, value);
        }

        /// <summary><inheritdoc cref="DatePartChangedEvent"/></summary>
        public event EventHandler<DateChangedEventArgs>? DatePartChanged
        {
            add => AddHandler(DatePartChangedEvent, value);
            remove => RemoveHandler(DatePartChangedEvent, value);
        }

        /// <summary><inheritdoc cref="TimePartChangedEvent"/></summary>
        public event EventHandler<TimeChangedEventArgs>? TimePartChanged
        {
            add => AddHandler(TimePartChangedEvent, value);
            remove => RemoveHandler(TimePartChangedEvent, value);
        }

        #endregion
    }
}

namespace Av.DatePicker.Events
{
    /// <summary>
    /// DateTimeChanged 事件参数。
    /// </summary>
    public class DateTimeChangedEventArgs : RoutedEventArgs
    {
        /// <summary>变更前的日期时间。</summary>
        public DateTime? OldDateTime { get; }

        /// <summary>变更后的日期时间。</summary>
        public DateTime? NewDateTime { get; }

        /// <summary>创建 DateTimeChangedEventArgs 实例。</summary>
        public DateTimeChangedEventArgs(RoutedEvent routedEvent, object source, DateTime? oldDateTime, DateTime? newDateTime)
            : base(routedEvent, source)
        {
            OldDateTime = oldDateTime;
            NewDateTime = newDateTime;
        }
    }
}