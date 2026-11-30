namespace Av.NavMenu.Enums;

/// <summary>
/// NavMenu 子菜单交互模式。
/// </summary>
public enum NavMenuMode
{
    /// <summary>内联模式：点击父项展开/折叠，子级在容器内联占位（Height 动画）</summary>
    Inline,

    /// <summary>垂直模式：悬停父项弹出子菜单（Popup 飞出面板）</summary>
    Vertical
}
