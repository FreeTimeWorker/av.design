namespace Av.NavMenu.Controls;

/// <summary>
/// AvNavMenuItem 模板 PART 常量。
/// </summary>
public static class NavMenuItemParts
{
    /// <summary>
    /// 行容器部件名，模板中必须是 <c>Border</c>：承载整行背景/边框（悬停、按下、选中、焦点态由样式按 :pointerover/:pressed/:selected/:focus 着色）
    /// 与左侧缩进（<c>UpdateIndent</c> 写入 <c>Margin.Left = IndentWidth × Depth</c>）。
    /// AvNavMenuItem 模板必须包含它：<c>OnApplyTemplate</c> 用 <c>e.NameScope.Get&lt;Border&gt;</c> 解析，缺失或类型不符即解析失败。
    /// </summary>
    public const string ItemRoot = "PART_ItemRoot";

    /// <summary>
    /// 图标承载部件名，模板中必须是 <c>ContentPresenter</c>（模板固定其宽高 = <c>IconSize</c>，默认 16）。
    /// 代码按 <c>Icon</c> 运行时类型放入内容：<c>Geometry</c>→<c>Path</c>、<c>string</c>→字体图标 <c>TextBlock</c>、<c>IImage</c>→<c>Image</c>；
    /// 无图标时把它 <c>IsVisible=false</c>（留空会把标题推到右侧），折叠态且 <c>FallbackToTextIcon=true</c> 时回退为标题首字符图标。
    /// 必须存在，否则 <c>OnApplyTemplate</c> 解析失败。
    /// </summary>
    public const string ItemIcon = "PART_ItemIcon";

    /// <summary>
    /// 标题承载部件名，模板中必须是 <c>ContentPresenter</c>：默认内容为 <c>Title</c> 文本；
    /// 设置 <c>AvNavMenu.ItemTemplate</c> 后改为「模板 + DataContext = 该 IHierarchicalMenuItem」，并同时打上 <c>no-icon</c>/<c>no-arrow</c> 类隐藏图标与箭头。
    /// 折叠态（<c>:collapsed</c>）下由样式整体隐藏（只剩图标条）。必须存在，否则 <c>OnApplyTemplate</c> 解析失败。
    /// </summary>
    public const string ItemTitle = "PART_ItemTitle";

    /// <summary>
    /// 展开箭头部件名，模板中必须是 <c>Path</c>：展开/折叠不旋转控件，而是切换几何数据
    /// （<c>NavMenuArrowGeometry</c> / <c>NavMenuArrowCollapsedGeometry</c>，数据级 90° 预烘焙旋转）。
    /// <c>:leaf</c>（无子级）、<c>:collapsed</c>（图标条）与 <c>no-arrow</c>（自定义 ItemTemplate）时由样式隐藏。
    /// 必须存在，否则 <c>OnApplyTemplate</c> 解析失败。
    /// </summary>
    public const string ItemArrow = "PART_ItemArrow";

    /// <summary>
    /// 子级宿主部件名，模板中必须是 <c>Panel</c>（默认模板为 <c>ClipToBounds=true</c> 的 <c>StackPanel</c>）。
    /// Inline 模式代码把子 <c>AvNavMenuItem</c> 挂到此处并按 <c>DesiredSize.Height</c> 做 <c>Height</c> 0→h 展开动画；
    /// Vertical 模式与折叠态下由样式隐藏（子级改由飞出 Popup 承载）。
    /// 模板重应用会换成新宿主，代码按「宿主与子级失配」恢复重新挂载，因此必须存在（否则 <c>OnApplyTemplate</c> 解析失败）。
    /// </summary>
    public const string ItemChildrenHost = "PART_ItemChildrenHost";
}
