using Avalonia.Interactivity;
using Av.NavMenu.Models;

namespace Av.NavMenu.Events;

/// <summary>子菜单展开/折叠事件参数。</summary>
public class NavMenuSubMenuEventArgs : RoutedEventArgs
{
    /// <summary>
    /// 初始化 <see cref="NavMenuSubMenuEventArgs"/> 实例。
    /// </summary>
    /// <param name="key">父项 Key。</param>
    /// <param name="item">父项原始模型。</param>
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
