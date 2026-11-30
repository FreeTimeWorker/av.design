namespace Av.Drawer.Models;

/// <summary>
/// Drawer 配置选项。
/// </summary>
public class DrawerOptions
{
    /// <summary>抽屉内容。</summary>
    public object? Content { get; set; }

    /// <summary>抽屉标题。</summary>
    public string? Title { get; set; }

    /// <summary>方向；null 使用全局默认。</summary>
    public Enums.DrawerPlacement? Placement { get; set; }

    /// <summary>宽度/高度；null 使用全局默认。</summary>
    public double? Size { get; set; }

    /// <summary>点击遮罩是否关闭；null 使用全局默认。</summary>
    public bool? CloseOnMask { get; set; }

    /// <summary>按 ESC 是否关闭；null 使用全局默认。</summary>
    public bool? CloseOnEscape { get; set; }

    /// <summary>是否显示遮罩；null 使用全局默认。</summary>
    public bool? HasMask { get; set; }

    /// <summary>是否推挤主内容；null 使用全局默认。</summary>
    public bool? IsPush { get; set; }

    /// <summary>是否显示关闭按钮；null 使用全局默认。</summary>
    public bool? ShowCloseButton { get; set; }
}
