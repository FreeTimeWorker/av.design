using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Av.NavMenu.Enums;
using Av.NavMenu.Models;

namespace Av.NavMenu.Controls;

/// <summary>
/// AvNavMenu 属性访问器部分。
/// </summary>
public partial class AvNavMenu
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

    /// <inheritdoc cref="IsCollapsedProperty"/>
    public bool IsCollapsed
    {
        get => GetValue(IsCollapsedProperty);
        set => SetValue(IsCollapsedProperty, value);
    }

    /// <inheritdoc cref="ModeProperty"/>
    public NavMenuMode Mode
    {
        get => GetValue(ModeProperty);
        set => SetValue(ModeProperty, value);
    }

    /// <inheritdoc cref="ThemeModeProperty"/>
    public NavigationThemeMode ThemeMode
    {
        get => GetValue(ThemeModeProperty);
        set => SetValue(ThemeModeProperty, value);
    }

    /// <inheritdoc cref="CollapsedWidthProperty"/>
    public double CollapsedWidth
    {
        get => GetValue(CollapsedWidthProperty);
        set => SetValue(CollapsedWidthProperty, value);
    }

    /// <inheritdoc cref="ItemHeightProperty"/>
    public double? ItemHeight
    {
        get => GetValue(ItemHeightProperty);
        set => SetValue(ItemHeightProperty, value);
    }

    /// <inheritdoc cref="IconSizeProperty"/>
    public double? IconSize
    {
        get => GetValue(IconSizeProperty);
        set => SetValue(IconSizeProperty, value);
    }

    /// <inheritdoc cref="IndentWidthProperty"/>
    public double IndentWidth
    {
        get => GetValue(IndentWidthProperty);
        set => SetValue(IndentWidthProperty, value);
    }

    /// <inheritdoc cref="AutoExpandParentProperty"/>
    public bool AutoExpandParent
    {
        get => GetValue(AutoExpandParentProperty);
        set => SetValue(AutoExpandParentProperty, value);
    }

    /// <inheritdoc cref="HeaderProperty"/>
    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <inheritdoc cref="ShowCollapseToggleProperty"/>
    public bool ShowCollapseToggle
    {
        get => GetValue(ShowCollapseToggleProperty);
        set => SetValue(ShowCollapseToggleProperty, value);
    }

    /// <inheritdoc cref="ItemTemplateProperty"/>
    public IDataTemplate? ItemTemplate
    {
        get => GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    /// <inheritdoc cref="IconTemplateProperty"/>
    public IDataTemplate? IconTemplate
    {
        get => GetValue(IconTemplateProperty);
        set => SetValue(IconTemplateProperty, value);
    }

    /// <inheritdoc cref="FallbackToTextIconProperty"/>
    public bool FallbackToTextIcon
    {
        get => GetValue(FallbackToTextIconProperty);
        set => SetValue(FallbackToTextIconProperty, value);
    }

    /// <inheritdoc cref="HasItemsProperty"/>
    public bool HasItems => _hasItems;

    /// <inheritdoc cref="SelectedItemProperty"/>
    public IHierarchicalMenuItem? SelectedItem => _selectedItem;

    /// <summary>
    /// 折叠宽度管理（§13.3）：IsCollapsed 时 Width → CollapsedWidth，展开时回到令牌默认 240。
    /// 用户显式设置 Width（XAML 属性或绑定，LocalValue 优先级）后以用户为准，不再自动切换（§13.3 / Q8）。
    /// </summary>
    private bool _userSetWidth;

    private void OnWidthChanged(AvaloniaPropertyChangedEventArgs e)
    {
        // 仅跟踪用户显式赋值（LocalValue 覆盖 XAML 属性与普通绑定；SetCurrentValue 为 CurrentValue 优先级，不在此列）
        if (e.Priority == BindingPriority.LocalValue && e.NewValue is double w && !double.IsNaN(w))
        {
            _userSetWidth = true;
        }
    }

    private void UpdateWidth()
    {
        if (_userSetWidth) return;

        double target;
        if (IsCollapsed)
        {
            target = CollapsedWidth;
        }
        else
        {
            // 展开态默认宽度 = 令牌 Av.Double.NavMenu.Width（240）
            target = ResourceNodeExtensions.TryFindResource(this, "Av.Double.NavMenu.Width", out var value) && value is double d
                ? d
                : 240;
        }

        var current = GetValue(WidthProperty);
        if (current is double c && Math.Abs(c - target) < 0.01) return;
        SetCurrentValue(WidthProperty, target);
    }

    /// <summary>
    /// 视觉属性透传：ItemHeight / IconSize / IndentWidth / ItemTemplate / IconTemplate → 全部项控件。
    /// </summary>
    private void PropagateVisualProps()
    {
        foreach (var control in EnumerateItems())
        {
            ApplyVisualProps(control);
        }
    }

    private void ApplyVisualProps(AvNavMenuItem control)
    {
        if (ItemHeight is { } rowHeight) control.RowHeight = rowHeight;
        else control.ClearValue(AvNavMenuItem.RowHeightProperty);

        if (IconSize is { } iconSize) control.IconSize = iconSize;
        else control.ClearValue(AvNavMenuItem.IconSizeProperty);

        control.IndentWidth = IndentWidth;
        control.ItemTemplate = ItemTemplate;
        control.IconTemplate = IconTemplate;
        control.FallbackToTextIcon = FallbackToTextIcon;
    }

    /// <summary>折叠态透传到所有项（:collapsed 伪类 + 子级清理）。</summary>
    private void PropagateCollapsed()
    {
        foreach (var control in EnumerateItems())
        {
            control.IsContainerCollapsed = IsCollapsed;
        }
    }

    /// <summary>模式透传到所有项。</summary>
    private void PropagateMode()
    {
        foreach (var control in EnumerateItems())
        {
            control.Mode = Mode;
        }
    }

    /// <summary>
    /// 遍历当前已构建的项控件（顶层 + 递归子级，含飞出面板项除外）。
    /// </summary>
    private IEnumerable<AvNavMenuItem> EnumerateItems()
    {
        foreach (var root in _rootItems)
        {
            yield return root;
            foreach (var descendant in EnumerateChildren(root))
            {
                yield return descendant;
            }
        }
    }

    private static IEnumerable<AvNavMenuItem> EnumerateChildren(AvNavMenuItem parent)
    {
        foreach (var child in parent.ChildControls)
        {
            yield return child;
            foreach (var grandchild in EnumerateChildren(child))
            {
                yield return grandchild;
            }
        }
    }

    /// <summary>按 Key 查找已构建的项控件（重复 Key 以首个为准）。</summary>
    internal AvNavMenuItem? FindItemControl(string key)
        => key != null && _keyToItem.TryGetValue(key, out var control) ? control : null;
}
