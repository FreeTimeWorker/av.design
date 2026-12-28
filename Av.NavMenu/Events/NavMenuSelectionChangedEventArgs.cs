using Avalonia.Interactivity;
using Av.NavMenu.Enums;
using Av.NavMenu.Models;

namespace Av.NavMenu.Events;

/// <summary>选中变化事件参数。</summary>
public class NavMenuSelectionChangedEventArgs : RoutedEventArgs
{
    /// <summary>
    /// 初始化 <see cref="NavMenuSelectionChangedEventArgs"/> 实例。
    /// </summary>
    /// <param name="oldKey">旧选中 Key；首次选中时为 <c>null</c>。</param>
    /// <param name="newKey">新选中 Key；取消选中时为 <c>null</c>。</param>
    /// <param name="selectedItem">新选中项原始模型；<paramref name="newKey"/> 为 <c>null</c> 时为 <c>null</c>。</param>
    /// <param name="source">变化来源。</param>
    public NavMenuSelectionChangedEventArgs(
        string? oldKey, string? newKey, IHierarchicalMenuItem? selectedItem, NavMenuSelectionSource source)
    {
        OldKey = oldKey;
        NewKey = newKey;
        SelectedItem = selectedItem;
        Source = source;
    }

    /// <summary>旧选中 Key（首次选中为 null）</summary>
    public string? OldKey { get; }

    /// <summary>新选中 Key（取消选中为 null）</summary>
    public string? NewKey { get; }

    /// <summary>新选中项原始模型（NewKey 为 null 时为 null）</summary>
    public IHierarchicalMenuItem? SelectedItem { get; }

    /// <summary>变化来源（User / Keyboard / Programmatic）</summary>
    public new NavMenuSelectionSource Source { get; }
}
