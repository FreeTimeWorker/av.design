namespace Av.Dropdown.Controls;

/// <summary>
/// AvDropdown 模板 PART 常量（见 Av.Dropdown.md §6.5）。
/// </summary>
public static class DropdownParts
{
    /// <summary>模板部件：根容器 Border（触发器区域，接收点击/悬停）。</summary>
    public const string Root = "PART_Root";

    /// <summary>模板部件：触发器内容 ContentPresenter。</summary>
    public const string ContentPresenter = "PART_ContentPresenter";

    /// <summary>模板部件：弹出层 Popup。</summary>
    public const string Popup = "PART_Popup";

    /// <summary>模板部件：菜单面板 Border。</summary>
    public const string MenuPanel = "PART_MenuPanel";

    /// <summary>模板部件：滚动容器 ScrollViewer。</summary>
    public const string ScrollViewer = "PART_ScrollViewer";

    /// <summary>模板部件：根菜单项列表 ItemsControl。</summary>
    public const string ItemsControl = "PART_ItemsControl";
}

/// <summary>
/// AvMenuItem 模板 PART 常量（见 Av.Dropdown.md §6.5）。
/// </summary>
public static class MenuItemParts
{
    /// <summary>模板部件：项容器 Border。</summary>
    public const string Root = "PART_Root";

    /// <summary>模板部件：勾选标记 Path（:checked 时可见）。</summary>
    public const string CheckIcon = "PART_CheckIcon";

    /// <summary>模板部件：勾选槽位 Border（仅可勾选项占位，见 §7.2）。</summary>
    public const string CheckSlot = "PART_CheckSlot";

    /// <summary>模板部件：勾选/图标间距槽位 Border（有图标或可勾选时占位）。</summary>
    public const string GapSlot = "PART_GapSlot";

    /// <summary>模板部件：图标 ContentPresenter。</summary>
    public const string IconPresenter = "PART_IconPresenter";

    /// <summary>模板部件：标题 ContentPresenter。</summary>
    public const string HeaderPresenter = "PART_HeaderPresenter";

    /// <summary>模板部件：快捷键文本 TextBlock。</summary>
    public const string GestureText = "PART_GestureText";

    /// <summary>模板部件：子菜单箭头 Path。</summary>
    public const string Arrow = "PART_Arrow";

    /// <summary>模板部件：子菜单容器 AvSubMenu（AvMenuItem 直接子控件，IsVisible=False；由 AvSubMenu 自身的 PART_Popup 弹出）。</summary>
    public const string SubMenu = "PART_SubMenu";
}

/// <summary>
/// AvSubMenu 模板 PART 常量（见 Av.Dropdown.md §6.5）。
/// </summary>
public static class SubMenuParts
{
    /// <summary>模板部件：根 Border（标题行，悬停/高亮背景）。</summary>
    public const string Root = "PART_Root";

    /// <summary>模板部件：标题 ContentPresenter。</summary>
    public const string HeaderPresenter = "PART_HeaderPresenter";

    /// <summary>模板部件：展开箭头 Path。</summary>
    public const string Arrow = "PART_Arrow";

    /// <summary>模板部件：子菜单弹出层 Popup。</summary>
    public const string Popup = "PART_Popup";

    /// <summary>模板部件：子面板 Border（同菜单面板外观）。</summary>
    public const string MenuPanel = "PART_MenuPanel";

    /// <summary>模板部件：滚动容器 ScrollViewer。</summary>
    public const string ScrollViewer = "PART_ScrollViewer";

    /// <summary>模板部件：递归子项列表 ItemsControl。</summary>
    public const string ItemsControl = "PART_ItemsControl";
}

/// <summary>
/// AvMenuSeparator 模板 PART 常量（见 Av.Dropdown.md §6.5）。
/// </summary>
public static class MenuSeparatorParts
{
    /// <summary>模板部件：分隔线 Border。</summary>
    public const string Line = "PART_Line";
}
