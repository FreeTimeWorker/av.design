namespace Av.Tabs.Enums;

/// <summary>
/// 标签视觉变体。
/// </summary>
public enum TabsVariant
{
    /// <summary>线条式（默认）：底部主色指示条 + 滑动动画</summary>
    Line,

    /// <summary>卡片式：独立卡片选中态，无滑动指示条</summary>
    Card,

    /// <summary>分段式：灰色轨道 + 白色胶囊背景滑动，选中文字主色</summary>
    Segment
}
