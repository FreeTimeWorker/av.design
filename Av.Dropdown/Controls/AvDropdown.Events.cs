using Avalonia.Interactivity;
using Av.Dropdown.Events;
using Av.Dropdown.Models;

namespace Av.Dropdown.Controls;

/// <summary>
/// AvDropdown 路由事件（见 Av.Dropdown.md §4.1）。
/// </summary>
public partial class AvDropdown
{
    /// <summary>菜单面板展开动画开始后触发。Bubble。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> DropDownOpenedEvent =
        RoutedEvent.Register<AvDropdown, RoutedEventArgs>(nameof(DropDownOpened), RoutingStrategies.Bubble);

    /// <summary>菜单面板收起后触发。Bubble。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> DropDownClosedEvent =
        RoutedEvent.Register<AvDropdown, RoutedEventArgs>(nameof(DropDownClosed), RoutingStrategies.Bubble);

    /// <summary>任意可交互菜单项被激活（鼠标点击 / 键盘 Enter / Space）时触发，沿视觉树冒泡。Bubble。</summary>
    public static readonly RoutedEvent<ItemClickedEventArgs> ItemClickedEvent =
        RoutedEvent.Register<AvDropdown, ItemClickedEventArgs>(nameof(ItemClicked), RoutingStrategies.Bubble);

    /// <inheritdoc cref="DropDownOpenedEvent"/>
    public event EventHandler<RoutedEventArgs>? DropDownOpened
    {
        add => AddHandler(DropDownOpenedEvent, value);
        remove => RemoveHandler(DropDownOpenedEvent, value);
    }

    /// <inheritdoc cref="DropDownClosedEvent"/>
    public event EventHandler<RoutedEventArgs>? DropDownClosed
    {
        add => AddHandler(DropDownClosedEvent, value);
        remove => RemoveHandler(DropDownClosedEvent, value);
    }

    /// <inheritdoc cref="ItemClickedEvent"/>
    public event EventHandler<ItemClickedEventArgs>? ItemClicked
    {
        add => AddHandler(ItemClickedEvent, value);
        remove => RemoveHandler(ItemClickedEvent, value);
    }

    /// <summary>在自身触发 <see cref="ItemClickedEvent"/>（激活管线跨 Popup 边界后由代码显式冒泡到根）。</summary>
    internal void RaiseItemClicked(IMenuItem? item)
    {
        RaiseEvent(new ItemClickedEventArgs(ItemClickedEvent, this, item));
    }
}
