using Avalonia.Interactivity;

namespace Av.Dropdown.Controls;

/// <summary>
/// AvMenuItem 路由事件（见 Av.Dropdown.md §4.2）。
/// </summary>
public partial class AvMenuItem
{
    /// <summary>该项被激活时触发（激活 = 点击 / 键盘 Enter / Space；先执行 <see cref="Command"/>，再触发事件）。Bubble。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> ClickEvent =
        RoutedEvent.Register<AvMenuItem, RoutedEventArgs>(nameof(Click), RoutingStrategies.Bubble);

    /// <inheritdoc cref="ClickEvent"/>
    public event EventHandler<RoutedEventArgs>? Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }

    /// <summary>在自身触发 <see cref="ClickEvent"/>（供 <see cref="Activate"/> 激活管线调用）。</summary>
    internal void RaiseClick()
    {
        RaiseEvent(new RoutedEventArgs(ClickEvent, this));
    }
}
