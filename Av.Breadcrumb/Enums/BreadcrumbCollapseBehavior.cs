namespace Av.Breadcrumb.Enums;

/// <summary>
/// 面包屑中间项折叠后的展开方式。
/// </summary>
public enum BreadcrumbCollapseBehavior
{
    /// <summary>
    /// 点击省略号后展开显示全部项（MVP 默认，无外部依赖）。
    /// </summary>
    ExpandAll,

    /// <summary>
    /// 点击省略号后弹出 Dropdown 列表展示被折叠项（可选增强，依赖 E1 Dropdown 组件，规划中）。
    /// <para>当前版本设为该值时行为与 <see cref="ExpandAll"/> 一致（不报错、不警告）。</para>
    /// </summary>
    Dropdown
}
