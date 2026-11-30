using Av.Pagination.Enums;

namespace Av.Pagination.Models;

/// <summary>
/// 页号窗口条目（文档 §4.2）：<see cref="Kind"/> = Page 时 <see cref="PageIndex"/> 有效。
/// 由 <c>AvPagination.VisiblePages</c> 暴露，模板/代码按此生成页号按钮与省略号。
/// </summary>
/// <param name="Kind">条目类型（页号 / 省略号）。</param>
/// <param name="PageIndex">页码（1 基）；省略号条目为 0。</param>
public readonly record struct PaginationEntry(PaginationEntryKind Kind, int PageIndex)
{
    /// <summary>可点击页号条目。</summary>
    public static PaginationEntry Page(int pageIndex) => new(PaginationEntryKind.Page, pageIndex);

    /// <summary>省略号条目。</summary>
    public static PaginationEntry Ellipsis { get; } = new(PaginationEntryKind.Ellipsis, 0);

    /// <summary>是否为省略号。</summary>
    public bool IsEllipsis => Kind == PaginationEntryKind.Ellipsis;
}
