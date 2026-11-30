using Avalonia.Interactivity;

namespace Av.NavMenu.Events;

/// <summary>展开集合变化事件参数。</summary>
public class NavMenuOpenKeysChangedEventArgs : RoutedEventArgs
{
    public NavMenuOpenKeysChangedEventArgs(
        IReadOnlyList<string> addedKeys, IReadOnlyList<string> removedKeys)
    {
        AddedKeys = addedKeys;
        RemovedKeys = removedKeys;
    }

    /// <summary>本次新增的 Key 列表</summary>
    public IReadOnlyList<string> AddedKeys { get; }

    /// <summary>本次移除的 Key 列表</summary>
    public IReadOnlyList<string> RemovedKeys { get; }
}
