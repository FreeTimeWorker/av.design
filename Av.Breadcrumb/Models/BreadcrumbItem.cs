using System.Windows.Input;

namespace Av.Breadcrumb.Models;

/// <summary>
/// AvBreadcrumb 内置数据模型。
/// <para>用户也可直接用 string，或自定义类型 + TextPath/IconPath/CommandPath/CommandParameterPath/IsCurrentPath/IsDisabledPath 路径映射替代。</para>
/// </summary>
public sealed class BreadcrumbItem
{
    /// <summary>显示文本。</summary>
    public string? Text { get; set; }

    /// <summary>图标内容（Geometry / 图标资源键 / 任意对象 + 模板）。</summary>
    public object? Icon { get; set; }

    /// <summary>点击时执行的命令。</summary>
    public ICommand? Command { get; set; }

    /// <summary>命令参数。</summary>
    public object? CommandParameter { get; set; }

    /// <summary>当前页标记（渲染 Active 色且不可点击）。</summary>
    public bool IsCurrent { get; set; }

    /// <summary>禁用该项。</summary>
    public bool IsDisabled { get; set; }
}
