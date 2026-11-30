using System.Collections.Generic;
using System.Windows.Input;

namespace Av.Dropdown.Models;

/// <summary>
/// 菜单项数据契约。数据驱动模式下由 ViewModel 实现，或直接使用 <see cref="Av.Dropdown.Controls.AvMenuItem"/> / <see cref="Av.Dropdown.Controls.AvMenuSeparator"/>。
/// <para>建议实现类同时实现 <see cref="System.ComponentModel.INotifyPropertyChanged"/>（IsEnabled / IsChecked / Header 变更即时反映）；</para>
/// <para>勾选模式（IsChecked 三态切换 / 同组单选联动）要求 IsChecked 提供可写实现。</para>
/// </summary>
public interface IMenuItem
{
    /// <summary>标题：string 直接显示；object 走 HeaderTemplate / ToString 兜底</summary>
    object? Header { get; }

    /// <summary>图标（可选）</summary>
    object? Icon { get; }

    /// <summary>激活时执行的命令；CanExecute=false 时该项禁用</summary>
    ICommand? Command { get; }

    /// <summary>命令参数</summary>
    object? CommandParameter { get; }

    /// <summary>是否可用（false 时不可高亮/激活，键盘导航跳过）</summary>
    bool IsEnabled { get; }

    /// <summary>是否为分隔线（true 时忽略其他呈现属性）</summary>
    bool IsSeparator { get; }

    /// <summary>选中态三态：null / false / true</summary>
    bool? IsChecked { get; }

    /// <summary>快捷键提示文本（仅展示）</summary>
    string? InputGestureText { get; }

    /// <summary>分组名：同组渲染分组头；同组可勾选项单选联动</summary>
    string? GroupName { get; }

    /// <summary>子菜单项（null/空 = 叶子项；非空 = 子菜单项）</summary>
    IEnumerable<IMenuItem>? Children { get; }
}
