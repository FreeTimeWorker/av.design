namespace Av.Pagination.Enums;

/// <summary>
/// 分页尺寸档位（文档 §3.1）：联动页号按钮边长与字号令牌
/// （<c>Av.Double.Pagination.Item.Size(SM|LG)</c> / <c>Av.Double.Pagination.Item.FontSize(SM|LG)</c>）。
/// </summary>
public enum PaginationSize
{
    /// <summary>紧凑（工具栏/嵌入式，24px）。</summary>
    SM,

    /// <summary>默认（32px）。</summary>
    MD,

    /// <summary>宽松（触屏/移动，40px）。</summary>
    LG,
}
