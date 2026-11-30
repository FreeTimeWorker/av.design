using System.Collections.Generic;
using System.Windows.Input;

namespace Av.Dropdown.Models;

/// <summary>
/// 分组头标记项（呈现层内部使用）。
/// <para>由 <see cref="Av.Dropdown.Controls.AvMenuItemsControl"/> 在生成容器时按 <see cref="IMenuItem.GroupName"/> 相邻分组自动插入，</para>
/// <para>使用 <c>Av.Brush.Dropdown.GroupHeader.Label</c> 色 + <c>Av.Double.Dropdown.GroupHeader.FontSize</c> 呈现，不参与导航与激活。</para>
/// </summary>
public sealed class GroupHeaderItem : IMenuItem
{
    /// <summary>创建分组头标记项。</summary>
    public GroupHeaderItem(string header) => Header = header;

    /// <inheritdoc/>
    public object? Header { get; }

    /// <inheritdoc/>
    public object? Icon => null;

    /// <inheritdoc/>
    public ICommand? Command => null;

    /// <inheritdoc/>
    public object? CommandParameter => null;

    /// <inheritdoc/>
    public bool IsEnabled => false;

    /// <inheritdoc/>
    public bool IsSeparator => false;

    /// <inheritdoc/>
    public bool? IsChecked => null;

    /// <inheritdoc/>
    public string? InputGestureText => null;

    /// <inheritdoc/>
    public string? GroupName => null;

    /// <inheritdoc/>
    public IEnumerable<IMenuItem>? Children => null;
}
