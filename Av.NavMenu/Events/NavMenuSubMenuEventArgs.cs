using Avalonia.Interactivity;
using Av.NavMenu.Models;

namespace Av.NavMenu.Events;

/// <summary>子菜单展开/折叠事件参数。</summary>
public class NavMenuSubMenuEventArgs : RoutedEventArgs
{
    public NavMenuSubMenuEventArgs(string key, IHierarchicalMenuItem item)
    {
        Key = key;
        Item = item;
    }

    /// <summary>父项 Key</summary>
    public string Key { get; }

    /// <summary>父项原始模型</summary>
    public IHierarchicalMenuItem Item { get; }
}
