namespace Av.Marker.Enums;

/// <summary>
/// 标签视觉变体。
/// </summary>
public enum TagVariant
{
    /// <summary>实底：背景填满（默认主色实底 + 白字；彩色时背景 = Color）</summary>
    Solid,

    /// <summary>描边：透明底 + 边框（彩色时边框/文字 = Color）</summary>
    Outline,

    /// <summary>淡底：浅色底 + 细边（彩色时 Color 低透明度合成）</summary>
    Soft
}
