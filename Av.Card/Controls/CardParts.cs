namespace Av.Card.Controls;

/// <summary>
/// AvCard 模板部件常量（文档 §6.3，10 个 PART）。
/// </summary>
public static class CardParts
{
    /// <summary>模板根（Border）：圆角 / 背景 / 描边 / 阴影 / 裁切。</summary>
    public const string Root = "PART_Root";

    /// <summary>头部行容器（Border）：下分隔线、可聚焦/点击。</summary>
    public const string Header = "PART_Header";

    /// <summary>折叠箭头（Path）：:collapsible 显示；展开/折叠切换 Data（▾/▴，NavMenu 同款零偏移方案）。</summary>
    public const string CollapseIcon = "PART_CollapseIcon";

    /// <summary>头部内容（ContentPresenter）：Header / HeaderTemplate。</summary>
    public const string HeaderPresenter = "PART_HeaderPresenter";

    /// <summary>右上角操作区（ContentPresenter）：Extra / ExtraTemplate。</summary>
    public const string Extra = "PART_Extra";

    /// <summary>头部键盘焦点环（Border）：:collapsible:focus-visible 显示。</summary>
    public const string FocusRing = "PART_FocusRing";

    /// <summary>主体容器（Border）：折叠高度动画目标。</summary>
    public const string Content = "PART_Content";

    /// <summary>主体内容（ContentPresenter）：Content / ContentTemplate。</summary>
    public const string ContentPresenter = "PART_ContentPresenter";

    /// <summary>底部容器（Border）：上分隔线。</summary>
    public const string Footer = "PART_Footer";

    /// <summary>底部内容（ContentPresenter）：Footer / FooterTemplate。</summary>
    public const string FooterPresenter = "PART_FooterPresenter";

    /// <summary>
    /// 折叠点击区（Border，透明命中层，覆盖头部行 Col 0 + Col 1）。
    /// 注：为 §8.1「点击处理器挂载在包裹 Col 0 + Col 1 的组合容器上」的实现需要而补充的内部部件，
    /// 不在文档 §6.3 的 10 个 PART 清单内（参照 Av.Steps 对内部部件的先例处理）。
    /// </summary>
    public const string HeaderClickArea = "PART_HeaderClickArea";
}
