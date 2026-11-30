namespace Av.Card.Enums;

/// <summary>
/// 卡片尺寸档位（文档 §3.1 / §11）。
/// </summary>
public enum CardSize
{
    /// <summary>极小：内边距 8，头部字号 12，圆角 4</summary>
    XS,

    /// <summary>小：内边距 12，头部字号 14，圆角 6</summary>
    SM,

    /// <summary>中（默认）：内边距 16，头部字号 16，圆角 8</summary>
    MD,

    /// <summary>大：内边距 20，头部字号 18，圆角 12</summary>
    LG
}
