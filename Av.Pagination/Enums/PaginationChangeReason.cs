namespace Av.Pagination.Enums;

/// <summary>
/// 分页变化来源（文档 §3.2）：消费者可据此区分"翻页"与"改每页条数"，
/// 减少事件分支（对照 Ant 的 onChange / onShowSizeChange 双事件）。
/// </summary>
public enum PaginationChangeReason
{
    /// <summary>点击页号按钮。</summary>
    Page,

    /// <summary>点击上一页。</summary>
    Prev,

    /// <summary>点击下一页。</summary>
    Next,

    /// <summary>快速跳页输入提交。</summary>
    Jump,

    /// <summary>切换每页条数（可能同时改变页码）。</summary>
    PageSize,
}
