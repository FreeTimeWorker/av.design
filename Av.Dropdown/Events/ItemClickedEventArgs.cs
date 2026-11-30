using Avalonia.Interactivity;
using Av.Dropdown.Models;

namespace Av.Dropdown.Events;

/// <summary>
/// 菜单项激活事件参数（命名空间 Av.Dropdown.Events）。
/// </summary>
public class ItemClickedEventArgs : RoutedEventArgs
{
    public ItemClickedEventArgs(RoutedEvent routedEvent, object? source, IMenuItem? item)
        : base(routedEvent, source) => Item = item;

    /// <summary>被激活的菜单项数据（可能为 null：如分组头/分隔线不可激活，不会触发本事件）</summary>
    public IMenuItem? Item { get; }
}
