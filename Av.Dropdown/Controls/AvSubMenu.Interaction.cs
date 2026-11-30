using System.Collections;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;

namespace Av.Dropdown.Controls;

/// <summary>
/// AvSubMenu 交互：模板 PART / 键盘宿主（← Esc Tab）/ 级联收起 / 焦点链（见 Av.Dropdown.md §6.3 / §8 / §9 / §13）。
/// </summary>
public partial class AvSubMenu : IMenuLevelHost
{
    #region PART 字段

    private Border? _partRoot;
    private Popup? _partPopup;
    private Border? _partMenuPanel;
    private AvMenuItemsControl? _partItemsControl;

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _partRoot = e.NameScope.Find<Border>(SubMenuParts.Root);
        _partPopup = e.NameScope.Find<Popup>(SubMenuParts.Popup);
        _partMenuPanel = e.NameScope.Find<Border>(SubMenuParts.MenuPanel);
        _partItemsControl = e.NameScope.Find<AvMenuItemsControl>(SubMenuParts.ItemsControl);

        if (_partItemsControl is not null)
        {
            _partItemsControl.LevelHost = this;
        }

        if (_partPopup is not null)
        {
            // 子面板弹出层锚点：嵌入模式（ParentItem 非空）锚定父项——跨一层 Popup 定位可靠；
            // 独立使用锚定标题行（同层）。锚定第二层 Popup 内容的元素会导致坐标错位（§6.3 修复）
            _partPopup.PlacementTarget = ParentItem is not null ? ParentItem : _partRoot;
        }

        SyncTemplateState();
    }

    private void SyncTemplateState()
    {
        if (_partItemsControl is null) return;
        _partItemsControl.ItemsSource = ItemsSource;
        _partItemsControl.ItemTemplate = ItemTemplate;
    }

    #endregion

    #region 内部链接（父项 / 根）

    /// <summary>挂载本子菜单的父菜单项（由 <see cref="AvMenuItem"/> 在模板应用时设置）。
    /// 设置后子面板弹出层锚定父项（跨一层 Popup 定位可靠，§6.3）。</summary>
    internal AvMenuItem? ParentItem
    {
        get => _parentItem;
        set
        {
            _parentItem = value;
            if (_partPopup is not null && value is not null)
            {
                _partPopup.PlacementTarget = value;
            }
        }
    }

    private AvMenuItem? _parentItem;

    /// <summary>根 AvDropdown（激活 / Tab 收面板用）。</summary>
    internal AvDropdown? RootDropdown { get; set; }

    /// <summary>子菜单项列表控件（滚动级联刷新定位用）。</summary>
    internal AvMenuItemsControl? ItemsControl => _partItemsControl;

    /// <summary>强制刷新子面板位置（父级滚动后调用；Popup 不自动跟随 ScrollViewer 平移，Select 同款机制）。</summary>
    internal void RefreshPanelPosition()
    {
        if (_partPopup is null || !IsOpen) return;
        var oldTarget = _partPopup.PlacementTarget;
        _partPopup.PlacementTarget = null;
        _partPopup.PlacementTarget = oldTarget;
        _partPopup.InvalidateVisual();
    }

    #endregion

    #region HasItems 派生

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == ItemsSourceProperty)
        {
            var has = ItemsSource is IEnumerable e && e.Cast<object?>().Any();
            if (has != _hasItems)
            {
                var old = _hasItems;
                _hasItems = has;
                RaisePropertyChanged(HasItemsProperty, old, _hasItems);
            }
            SyncTemplateState();
        }
        else if (change.Property == ItemTemplateProperty)
        {
            SyncTemplateState();
        }
    }

    #endregion

    #region 键盘宿主（IMenuLevelHost）

    /// <inheritdoc/>
    bool IMenuLevelHost.HandleLeftKey(AvMenuItemsControl level)
    {
        // 子菜单层：收起自身并把高亮/焦点退回父项（§8.2 ←）
        ParentItem?.CloseSubMenuAndRefocus();
        return true;
    }

    /// <inheritdoc/>
    bool IMenuLevelHost.HandleEscapeKey(AvMenuItemsControl level)
    {
        // 收起最内层子菜单（§8.2 Esc），焦点回退父项
        ParentItem?.CloseSubMenuAndRefocus();
        return true;
    }

    /// <inheritdoc/>
    bool IMenuLevelHost.HandleTabKey(AvMenuItemsControl level, bool shift)
    {
        // Tab / Shift+Tab：收起整个菜单面板（§8.2），焦点恢复触发器
        RootDropdown?.CloseDropDown();
        return true;
    }

    /// <inheritdoc/>
    void IMenuLevelHost.NotifyContainerActivated(AvMenuItemsControl level, object? data)
    {
        // 子层自定义项激活：向上委托到根（ItemClicked + CloseOnSelect）
        RootDropdown?.RaiseItemClicked(data as Models.IMenuItem);
        if (RootDropdown is { CloseOnSelect: true })
        {
            RootDropdown.CloseDropDown();
        }
    }

    #endregion

    #region 高亮（由父菜单项在展开/收起时维护）

    /// <summary>设置标题行高亮（由 <see cref="AvMenuItem"/> 在子菜单展开/收起时维护，§7.3）。</summary>
    internal void SetIsHighlightedInternal(bool value)
    {
        if (_isHighlighted == value) return;
        var old = _isHighlighted;
        _isHighlighted = value;
        RaisePropertyChanged(IsHighlightedProperty, old, _isHighlighted);
        UpdatePseudoClasses();
    }

    #endregion

    #region 级联收起 / 焦点

    /// <summary>级联收起：先收起全部子孙子菜单，再收起本层（§13.1 根面板收起时全部级联收起）。</summary>
    internal void CloseCascade()
    {
        if (_partItemsControl is not null)
        {
            foreach (var item in _partItemsControl.MenuItems.ToList())
            {
                item.CloseSubMenu();
            }
            _partItemsControl.ClearHighlight();
        }
        IsOpen = false;
    }

    /// <summary>键盘 → 展开后：高亮第一项并把焦点移入子面板 ItemsControl（§9.1 同一焦点域）。</summary>
    internal void FocusAndHighlightFirst()
    {
        if (_partItemsControl is null) return;
        _partItemsControl.MoveToBoundary(first: true);
        _partItemsControl.Focus();
    }

    #endregion
}
