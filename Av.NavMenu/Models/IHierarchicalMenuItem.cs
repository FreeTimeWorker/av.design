namespace Av.NavMenu.Models;

/// <summary>
/// 层级菜单数据模型接口。实现类建议同时实现 <see cref="System.ComponentModel.INotifyPropertyChanged"/>
/// （属性变化实时刷新 UI）与 <see cref="System.Collections.Specialized.INotifyCollectionChanged"/>
/// （Children 集合运行时增删实时刷新），参考 <see cref="NavMenuItem"/>。
/// </summary>
public interface IHierarchicalMenuItem
{
    /// <summary>唯一标识，菜单内不可重复（重复 Key 视为非法，见 §12 边界规则）。</summary>
    string Key { get; }

    /// <summary>显示标题。为 null/空时不渲染标题文本。</summary>
    string? Title { get; }

    /// <summary>
    /// 图标数据（Geometry / string 字体图标 / IImage / 任意）。默认由 §6.3 规则分派渲染，
    /// 也可用 <see cref="Av.NavMenu.Controls.AvNavMenu.IconTemplate"/> 完全自定义。
    /// </summary>
    object? Icon { get; }

    /// <summary>子级集合；null 或空集合视为叶子节点。</summary>
    IReadOnlyList<IHierarchicalMenuItem>? Children { get; }

    /// <summary>是否禁用。禁用项不可选中、不可聚焦、不可执行命令（视觉见 §15）。</summary>
    bool IsDisabled { get; }

    /// <summary>是否可见。false 时该项及其整棵子树都不渲染、不进入扁平列表。</summary>
    bool IsVisible { get; }

    /// <summary>点击/键盘确认时执行的命令；null 时静默跳过（不抛异常）。</summary>
    System.Windows.Input.ICommand? Command { get; }

    /// <summary>命令参数；null 时以项自身（IHierarchicalMenuItem）作为参数执行。</summary>
    object? CommandParameter { get; }

    /// <summary>任意附加数据（如路由字符串 / ViewModel 引用），组件不解释、原样透传。</summary>
    object? Tag { get; }
}
