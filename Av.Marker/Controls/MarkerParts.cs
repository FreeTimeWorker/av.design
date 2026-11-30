namespace Av.Marker.Controls;

/// <summary>
/// AvTag 模板部件常量（文档 §7.4）。
/// </summary>
public static class TagParts
{
    /// <summary>标签容器（Border）。</summary>
    public const string Root = "PART_Root";

    /// <summary>内容呈现（ContentPresenter）。</summary>
    public const string Content = "PART_Content";

    /// <summary>关闭按钮（Button，:closable 时显示）。</summary>
    public const string CloseButton = "PART_CloseButton";
}

/// <summary>
/// AvBadge 模板部件常量（文档 §7.4）。
/// </summary>
public static class BadgeParts
{
    /// <summary>透明根（Grid）：内容 + 右上角徽标。</summary>
    public const string Root = "PART_Root";

    /// <summary>被包裹内容（ContentPresenter；OnHost 模式为 null → 隐藏）。</summary>
    public const string Content = "PART_Content";

    /// <summary>徽标本体（Border）。</summary>
    public const string Badge = "PART_Badge";

    /// <summary>徽标文字（TextBlock）。</summary>
    public const string Text = "PART_Text";
}

/// <summary>
/// AvAvatar 模板部件常量（文档 §7.4）。
/// </summary>
public static class AvatarParts
{
    /// <summary>容器（Border）。</summary>
    public const string Root = "PART_Root";

    /// <summary>图片（Image，:has-source 显示）。</summary>
    public const string Image = "PART_Image";

    /// <summary>图标（Path，:has-icon 显示）。</summary>
    public const string Icon = "PART_Icon";

    /// <summary>文字（TextBlock，:has-text 显示）。</summary>
    public const string Text = "PART_Text";
}
