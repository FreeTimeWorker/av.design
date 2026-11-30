namespace Av.TopMenu.Enums;

/// <summary>
/// TopMenu 一级菜单展开触发方式。
/// </summary>
public enum TopMenuTrigger
{
    /// <summary>悬停触发：指针悬停父项（延迟）展开子菜单，移出「项 + 面板」区域延迟关闭（默认）</summary>
    Hover,

    /// <summary>点击触发：点击父项展开/收起，点击外部（Light Dismiss）或再次点击收起</summary>
    Click
}
