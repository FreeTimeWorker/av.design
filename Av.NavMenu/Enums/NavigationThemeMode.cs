namespace Av.NavMenu.Enums;

/// <summary>
/// 菜单自身主题模式。
/// </summary>
public enum NavigationThemeMode
{
    /// <summary>跟随全局主题（ThemeManager.Current 的 PaletteMode）</summary>
    Auto,

    /// <summary>强制亮色（仅影响菜单自身表面）</summary>
    Light,

    /// <summary>强制暗色（仅影响菜单自身表面）</summary>
    Dark
}
