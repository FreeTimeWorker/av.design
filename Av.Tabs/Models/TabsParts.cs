namespace Av.Tabs.Models;

/// <summary>
/// AvTabs 模板 PART 常量（与 Tabs.Template.axaml 一一对应）。
/// </summary>
public static class TabsParts
{
    /// <summary>根 Grid（2 行 × 2 列），位置布局由 :position-* 伪类 setter 决定。</summary>
    public const string Root = "PART_Root";

    /// <summary>标签容器 Border（背景 / 边框）。</summary>
    public const string TabArea = "PART_TabArea";

    /// <summary>ScrollViewer（IsScrollable 时横向滚动）。</summary>
    public const string ScrollViewer = "PART_ScrollViewer";

    /// <summary>TabList（Border，承载项层与添加按钮；Segment 变体作为轨道）。</summary>
    public const string TabList = "PART_TabList";

    /// <summary>项呈现器（ItemsPresenter，ZIndex=1，位于指示条之上）。</summary>
    public const string ItemsPresenter = "PART_ItemsPresenter";

    /// <summary>指示条 / Segment 胶囊（Border，ZIndex=0）。</summary>
    public const string InkBar = "PART_InkBar";

    /// <summary>添加按钮（+）。</summary>
    public const string AddButton = "PART_AddButton";

    /// <summary>内容区（ContentPresenter，呈现选中项 Content）。</summary>
    public const string Content = "PART_Content";
}

/// <summary>
/// AvTabItem 模板 PART 常量（与 Tabs.Template.axaml 一一对应）。
/// </summary>
public static class TabItemParts
{
    /// <summary>项根 Border。</summary>
    public const string Root = "PART_Root";

    /// <summary>图标槽（ContentControl，Icon 为 null 时隐藏）。</summary>
    public const string Icon = "PART_Icon";

    /// <summary>标签头（ContentPresenter，呈现 Header）。</summary>
    public const string HeaderHost = "PART_HeaderHost";

    /// <summary>关闭按钮（×）。</summary>
    public const string CloseButton = "PART_CloseButton";
}
