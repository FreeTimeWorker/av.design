namespace Av.Alert.Controls;

/// <summary>
/// AvAlert 模板部件常量（文档 §6.4）。
/// </summary>
public static class AlertParts
{
    /// <summary>容器（Border，背景/边框/圆角/内边距，:type-* 覆盖）。</summary>
    public const string Root = "PART_Root";

    /// <summary>左强调条（Border，颜色 = 类型 Icon 色，:type-* 覆盖）。</summary>
    public const string Accent = "PART_Accent";

    /// <summary>类型图标（Path，Data 由代码按 Type 维护，ShowIcon 直绑显隐）。</summary>
    public const string Icon = "PART_Icon";

    /// <summary>标题（ContentPresenter，:has-title 控制显隐）。</summary>
    public const string Title = "PART_Title";

    /// <summary>正文（ContentPresenter，:has-description 控制显隐）。</summary>
    public const string Description = "PART_Description";

    /// <summary>右侧操作区（ContentPresenter，:has-action 控制显隐）。</summary>
    public const string Action = "PART_Action";

    /// <summary>关闭按钮（Button，Closable 直绑显隐，点击 → Close()）。</summary>
    public const string CloseButton = "PART_CloseButton";
}
