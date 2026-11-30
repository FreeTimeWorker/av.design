using System.Collections.Generic;
using Avalonia.Interactivity;

namespace Av.CheckBox.Events;

/// <summary>
/// AvCheckBoxGroup <c>SelectionChanged</c> 事件参数：附带增删值与最终选中值集合。
/// </summary>
public sealed class CheckBoxGroupSelectionChangedEventArgs : RoutedEventArgs
{
    /// <summary>新增选中的值。</summary>
    public IReadOnlyList<object?> AddedItems { get; }

    /// <summary>取消选中的值。</summary>
    public IReadOnlyList<object?> RemovedItems { get; }

    /// <summary>变更后的完整选中值集合。</summary>
    public IReadOnlyList<object?> CurrentValues { get; }

    /// <summary>创建实例。</summary>
    public CheckBoxGroupSelectionChangedEventArgs(
        RoutedEvent routedEvent,
        object source,
        IReadOnlyList<object?> addedItems,
        IReadOnlyList<object?> removedItems,
        IReadOnlyList<object?> currentValues)
        : base(routedEvent, source)
    {
        AddedItems = addedItems;
        RemovedItems = removedItems;
        CurrentValues = currentValues;
    }
}
