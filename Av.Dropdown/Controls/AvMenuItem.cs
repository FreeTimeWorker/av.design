using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Av.Dropdown.Models;

namespace Av.Dropdown.Controls;

/// <summary>
/// AvMenuItem：菜单项控件，实现 <see cref="IMenuItem"/>（见 Av.Dropdown.md §2.4 / §7.2 / §12）。
/// <para>标题 / 图标 / 命令 / 可勾选 / 快捷键文本 / 子菜单嵌套 / 分组名。</para>
/// <para>数据驱动模式下由 <see cref="AvMenuItemsControl"/> 的内置模板自动包装 <see cref="IMenuItem"/> 数据；</para>
/// <para>也可直接使用本控件实例作为 <see cref="ItemsControl.ItemsSource"/> 元素。</para>
/// </summary>
public partial class AvMenuItem : TemplatedControl, IMenuItem
{
    #region 静态构造 — 属性联动

    static AvMenuItem()
    {
        IsCheckedProperty.Changed.AddClassHandler<AvMenuItem>((o, _) => o.UpdatePseudoClasses());
        IsSeparatorProperty.Changed.AddClassHandler<AvMenuItem>((o, _) => o.UpdatePseudoClasses());
        ItemsSourceProperty.Changed.AddClassHandler<AvMenuItem>((o, _) => o.OnItemsSourceChanged());
        IsEnabledProperty.Changed.AddClassHandler<AvMenuItem>((o, _) => o.UpdatePseudoClasses());
        IconProperty.Changed.AddClassHandler<AvMenuItem>((o, _) => o.UpdatePseudoClasses());
        GroupNameProperty.Changed.AddClassHandler<AvMenuItem>((o, _) => o.UpdatePseudoClasses());
    }

    #endregion

    #region 构造

    /// <summary>创建 <see cref="AvMenuItem"/> 实例。</summary>
    public AvMenuItem()
    {
        UpdatePseudoClasses();
    }

    #endregion

    #region IMenuItem 显式契约映射（其余成员与控件同名属性直接对应）

    /// <summary>子菜单项集合（契约 <see cref="Av.Dropdown.Models.IMenuItem.Children"/> 映射到 <see cref="ItemsSource"/>）。</summary>
    IEnumerable<IMenuItem>? IMenuItem.Children => ItemsSource as IEnumerable<IMenuItem>;

    #endregion

    #region 伪类更新

    private static readonly string[] CheckedClasses = { ":checked", ":unchecked", ":indeterminate" };

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":submenu", IsSubMenu);
        PseudoClasses.Set(":separator", IsSeparator);
        PseudoClasses.Set(":highlighted", IsHighlighted);
        PseudoClasses.Set(":open", _subMenuOpen);

        foreach (var c in CheckedClasses) PseudoClasses.Remove(c);
        PseudoClasses.Set(":checked", IsChecked == true);
        PseudoClasses.Set(":unchecked", IsChecked == false);
        PseudoClasses.Set(":indeterminate", IsChecked is null);

        // §7.2：勾选/图标槽位按需占位——无图标且无勾选功能的行，文本从内边距起始（对齐常见下拉样式）。
        // 可勾选判定：GroupName 非空（勾选分组）或实际勾选；不含 IsChecked=false 的数据绑定容器
        // （IMenuItem.IsChecked 默认 false，按非 null 判定会让所有数据驱动行缩进）。
        var hasCheckable = !string.IsNullOrEmpty(GroupName) || IsChecked == true;
        var hasIcon = Icon is not null;
        PseudoClasses.Set(":checkable", hasCheckable);
        PseudoClasses.Set(":has-icon", hasIcon);
        if (_partCheckSlot is not null) _partCheckSlot.Width = hasCheckable ? _checkSlotWidth : 0;
        if (_partGapSlot is not null) _partGapSlot.Width = (hasCheckable || hasIcon) ? _gapSlotWidth : 0;
        if (_partIconPresenter is not null) _partIconPresenter.Width = hasIcon ? _iconSlotWidth : 0;
    }

    #endregion
}
