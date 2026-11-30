namespace Av.Space.Controls;

/// <summary>
/// AvSpace 模板部件常量（文档 §6.4）。
/// <para>控件本体即条目宿主（§6.1），无需 PART_ItemsHost 常量；
/// 面板位于 ItemsPanelTemplate 内（x:Name = PART_Panel），经 <c>ItemsPanelRoot</c> 获取实例。</para>
/// </summary>
public static class SpaceParts
{
    /// <summary>条目面板（AvSpacePanel，ItemsPanelTemplate 内命名）。</summary>
    public const string Panel = "PART_Panel";
}

/// <summary>
/// SpaceItemContainer 部件常量（文档 §6.4）。
/// </summary>
public static class SpaceItemContainerParts
{
    /// <summary>业务内容承载（ContentPresenter，StackPanel 子项 0）。</summary>
    public const string Content = "PART_Content";

    /// <summary>分隔符承载（Border，StackPanel 子项 1）。</summary>
    public const string Split = "PART_Split";
}
