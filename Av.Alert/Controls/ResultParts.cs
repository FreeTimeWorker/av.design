namespace Av.Alert.Controls;

/// <summary>
/// AvResult 模板部件常量（文档 §6.4）。
/// </summary>
public static class ResultParts
{
    /// <summary>内容容器（StackPanel，居中排版，Spacing/MaxWidth 令牌）。</summary>
    public const string Root = "PART_Root";

    /// <summary>大图标（Path，Data 由代码按 EffectiveIcon 维护，:status-* 覆盖描边色）。</summary>
    public const string Icon = "PART_Icon";

    /// <summary>标题（ContentPresenter，:has-title 控制显隐）。</summary>
    public const string Title = "PART_Title";

    /// <summary>描述（ContentPresenter，:has-description 控制显隐）。</summary>
    public const string Description = "PART_Description";

    /// <summary>操作区（ContentPresenter，:has-extra 控制显隐）。</summary>
    public const string Extra = "PART_Extra";
}
