namespace Av.Divider.Controls;

/// <summary>
/// AvDivider 模板部件常量（文档 §6.4）。
/// </summary>
public static class DividerParts
{
    /// <summary>模板根（Grid，行列定义由代码维护）。</summary>
    public const string Root = "PART_Root";

    /// <summary>短侧线段（Shapes.Line，Horizontal 左侧 / Vertical 上侧）。</summary>
    public const string LineStart = "PART_LineStart";

    /// <summary>内容承载（ContentPresenter）。</summary>
    public const string Content = "PART_Content";

    /// <summary>长侧线段（Shapes.Line，Horizontal 右侧 / Vertical 下侧）。</summary>
    public const string LineEnd = "PART_LineEnd";
}
