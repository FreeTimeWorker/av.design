namespace Av.Pagination.Controls;

/// <summary>
/// AvPagination 模板 PART 常量（文档 §7.4）。
/// 页号与省略号**不**逐个声明 PART：由代码生成到 <see cref="Pages"/> 宿主（复用池 + 宿主委托点击）。
/// </summary>
public static class PaginationParts
{
    /// <summary>根容器（StackPanel，水平居中排布）。</summary>
    public const string Root = "PART_Root";

    /// <summary>"共 N 条"文本（ShowTotal）。</summary>
    public const string Total = "PART_Total";

    /// <summary>每页条数区容器（ShowSizeChanger）。</summary>
    public const string SizeChanger = "PART_SizeChanger";

    /// <summary>每页条数下拉（Av.Select）。</summary>
    public const string PageSizeBox = "PART_PageSizeBox";

    /// <summary>上一页按钮。</summary>
    public const string Prev = "PART_Prev";

    /// <summary>下一页按钮。</summary>
    public const string Next = "PART_Next";

    /// <summary>页号宿主（代码生成页号按钮 / 省略号）。</summary>
    public const string Pages = "PART_Pages";

    /// <summary>快速跳页区容器（ShowQuickJumper）。</summary>
    public const string QuickJumper = "PART_QuickJumper";

    /// <summary>跳页输入框（AvTextBox）。</summary>
    public const string JumpBox = "PART_JumpBox";
}
