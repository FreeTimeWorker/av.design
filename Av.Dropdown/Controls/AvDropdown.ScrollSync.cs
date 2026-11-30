using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;

namespace Av.Dropdown.Controls;

/// <summary>
/// AvDropdown 父级滚动同步：ScrollViewer 滚动时强制刷新弹出面板位置（Select 同款机制，见 Select.Events）。
/// <para>Avalonia 的 Popup 不会自动跟随 ScrollViewer 滚动（滚动是内容平移，PlacementTarget 不触发布局变化），
/// 需监听父级 ScrollViewer.ScrollChanged 后强制重定位（PlacementTarget 置空再恢复）；触发器滚出可视区域时关闭面板。</para>
/// </summary>
public partial class AvDropdown
{
    #region 父级滚动跟随

    private List<ScrollViewer>? _parentScrollViewers;
    private DateTime _lastOpenTime = DateTime.MinValue;

    /// <summary>挂接父级 ScrollViewer 滚动监听（面板打开时调用）。</summary>
    internal void AttachScrollHandler()
    {
        if (_parentScrollViewers is not null) return;
        var scrollViewers = this.GetVisualAncestors().OfType<ScrollViewer>().ToList();
        if (scrollViewers.Count == 0) return;
        _parentScrollViewers = scrollViewers;
        foreach (var sv in scrollViewers)
        {
            sv.ScrollChanged += OnParentScrollChanged;
        }
    }

    /// <summary>解挂父级 ScrollViewer 滚动监听（面板关闭时调用）。</summary>
    internal void DetachScrollHandler()
    {
        if (_parentScrollViewers is null) return;
        foreach (var sv in _parentScrollViewers)
        {
            sv.ScrollChanged -= OnParentScrollChanged;
        }
        _parentScrollViewers = null;
    }

    private void OnParentScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (!IsDropDownOpen || _partPopup is null) return;

        // 刚打开 100ms 内忽略（打开动画期间面板初始定位）
        if ((DateTime.Now - _lastOpenTime).TotalMilliseconds < 100) return;

        // 触发器滚出可视区域 → 关闭面板
        var root = TopLevel.GetTopLevel(this) as Visual;
        if (root is not null)
        {
            var topLeft = this.TranslatePoint(new Point(0, 0), root) ?? new Point(0, 0);
            var triggerBounds = new Rect(topLeft, Bounds.Size);
            var rootBounds = new Rect(0, 0, root.Bounds.Width, root.Bounds.Height);
            if (!rootBounds.Intersects(triggerBounds))
            {
                CloseDropDown();
                return;
            }
        }

        // 强制刷新根面板位置（PlacementTarget 置空再恢复，触发 Popup 重定位）
        var oldTarget = _partPopup.PlacementTarget;
        _partPopup.PlacementTarget = null;
        _partPopup.PlacementTarget = oldTarget;
        _partPopup.InvalidateVisual();

        // 级联刷新所有打开的子菜单面板（子面板锚定父项，父项随根面板平移）
        if (_partItemsControl is not null)
        {
            RefreshSubMenuPositions(_partItemsControl);
        }
    }

    private static void RefreshSubMenuPositions(AvMenuItemsControl itemsControl)
    {
        foreach (var item in itemsControl.MenuItems.ToList())
        {
            var subMenu = item.SubMenuControl;
            if (subMenu is null || !subMenu.IsOpen) continue;
            subMenu.RefreshPanelPosition();
            var childItems = subMenu.ItemsControl;
            if (childItems is not null)
            {
                RefreshSubMenuPositions(childItems);
            }
        }
    }

    #endregion
}
