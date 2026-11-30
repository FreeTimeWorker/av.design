using System.Collections.Generic;
using Avalonia;
using Av.NavMenu.Enums;
using Av.NavMenu.Models;
using Av.TopMenu.Enums;

namespace Av.TopMenu.Controls;

/// <summary>
/// AvTopMenu 属性访问器部分。
/// </summary>
public partial class AvTopMenu
{
    /// <inheritdoc cref="ItemsSourceProperty"/>
    public IEnumerable<IHierarchicalMenuItem>? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <inheritdoc cref="SelectedKeyProperty"/>
    public string? SelectedKey
    {
        get => GetValue(SelectedKeyProperty);
        set => SetValue(SelectedKeyProperty, value);
    }

    /// <inheritdoc cref="OpenKeysProperty"/>
    public IEnumerable<string>? OpenKeys
    {
        get => GetValue(OpenKeysProperty);
        set => SetValue(OpenKeysProperty, value);
    }

    /// <inheritdoc cref="ThemeModeProperty"/>
    public NavigationThemeMode ThemeMode
    {
        get => GetValue(ThemeModeProperty);
        set => SetValue(ThemeModeProperty, value);
    }

    /// <inheritdoc cref="TriggerProperty"/>
    public TopMenuTrigger Trigger
    {
        get => GetValue(TriggerProperty);
        set => SetValue(TriggerProperty, value);
    }

    /// <inheritdoc cref="AutoExpandParentProperty"/>
    public bool AutoExpandParent
    {
        get => GetValue(AutoExpandParentProperty);
        set => SetValue(AutoExpandParentProperty, value);
    }

    /// <inheritdoc cref="HasItemsProperty"/>
    public bool HasItems => _hasItems;

    /// <inheritdoc cref="SelectedItemProperty"/>
    public IHierarchicalMenuItem? SelectedItem => _selectedItem;

    /// <summary>按 Key 查找已构建的项控件（重复 Key 以首个为准）。</summary>
    internal AvTopMenuItem? FindItemControl(string key)
        => key != null && _keyToItem.TryGetValue(key, out var control) ? control : null;
}
