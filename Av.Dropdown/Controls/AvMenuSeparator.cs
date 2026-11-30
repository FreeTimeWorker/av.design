using System.Collections.Generic;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Av.Dropdown.Models;

namespace Av.Dropdown.Controls;

/// <summary>
/// AvMenuSeparator：菜单分隔线（见 Av.Dropdown.md §2.6 / §6.4）。
/// <para>继承 <see cref="TemplatedControl"/>（<see cref="Control"/> 系），无自定义属性；<see cref="Avalonia.Input.InputElement.IsEnabled"/> 恒为 false（不参与交互与导航）；</para>
/// <para>实现 <see cref="Av.Dropdown.Models.IMenuItem"/> 时 <see cref="Av.Dropdown.Models.IMenuItem.IsSeparator"/> 恒为 true。</para>
/// </summary>
public class AvMenuSeparator : TemplatedControl, IMenuItem
{
    static AvMenuSeparator()
    {
        // IsEnabled 恒为 false：不参与交互与导航
        IsEnabledProperty.OverrideDefaultValue<AvMenuSeparator>(false);
    }

    /// <summary>创建 <see cref="AvMenuSeparator"/> 实例。</summary>
    public AvMenuSeparator()
    {
        Focusable = false;
        IsHitTestVisible = false;
    }

    #region IMenuItem 显式契约实现

    object? IMenuItem.Header => null;
    object? IMenuItem.Icon => null;
    ICommand? IMenuItem.Command => null;
    object? IMenuItem.CommandParameter => null;
    bool IMenuItem.IsEnabled => false;
    bool IMenuItem.IsSeparator => true;
    bool? IMenuItem.IsChecked => null;
    string? IMenuItem.InputGestureText => null;
    string? IMenuItem.GroupName => null;
    IEnumerable<IMenuItem>? IMenuItem.Children => null;

    #endregion
}
