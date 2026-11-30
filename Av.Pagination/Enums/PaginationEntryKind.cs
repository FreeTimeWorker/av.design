namespace Av.Pagination.Enums;

/// <summary>页号窗口条目类型（文档 §3.3）：页号按钮 或 省略号。</summary>
public enum PaginationEntryKind
{
    /// <summary>可点击页号（<see cref="Models.PaginationEntry.PageIndex"/> 有效）。</summary>
    Page,

    /// <summary>省略号（不可点击，仅视觉折叠）。</summary>
    Ellipsis,
}
