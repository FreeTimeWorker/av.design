using Avalonia.Interactivity;

namespace Av.NavMenu.Events;

/// <summary>展开集合变化事件参数。</summary>
public class NavMenuOpenKeysChangedEventArgs : RoutedEventArgs
{
    /// <summary>
    /// 初始化 <see cref="NavMenuOpenKeysChangedEventArgs"/> 实例。
    /// </summary>
    /// <param name="addedKeys">本次新增的 Key 列表。</param>
    /// <param name="removedKeys">本次移除的 Key 列表。</param>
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
