namespace Av.NavMenu.Enums;

/// <summary>
/// 选中变化来源。
/// </summary>
public enum NavMenuSelectionSource
{
    /// <summary>用户鼠标点击</summary>
    User,

    /// <summary>键盘导航（Enter/Space 确认）</summary>
    Keyboard,

    /// <summary>程序化赋值 SelectedKey / OpenKeys 联动</summary>
    Programmatic
}
