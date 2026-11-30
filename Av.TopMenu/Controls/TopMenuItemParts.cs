namespace Av.TopMenu.Controls;

/// <summary>
/// AvTopMenuItem 模板 PART 常量。
/// </summary>
public static class TopMenuItemParts
{
    /// <summary>
    /// 项行容器部件名，模板中必须是 <c>Border</c>：承载整行背景/边框/圆角/内边距，并由 <c>Height="{TemplateBinding RowHeight}"</c> 决定行高。
    /// 悬停/按下/选中/焦点态由样式按 <c>:pointerover</c>/<c>:pressed</c>/<c>:selected</c>/<c>:focus</c> 着色，
    /// 一级项与弹出子级项共用同一模板（由 <c>:root</c>/<c>:sub</c> 伪类区分内边距与圆角）。
    /// <c>AvTopMenuItem</c> 模板必须包含它：<c>OnApplyTemplate</c> 用 <c>e.NameScope.Get&lt;Border&gt;</c> 解析，缺失或类型不符即解析失败。
    /// 注意代码解析后未再读取该字段，着色全部由主题样式完成——但"必须存在"这一契约不变。
    /// </summary>
    public const string ItemRoot = "PART_ItemRoot";

    /// <summary>
    /// 图标承载部件名，模板中必须是 <c>ContentPresenter</c>（默认模板固定 <c>Width</c>/<c>Height</c> = <c>IconSize</c>，并带 <c>IconMargin</c>、<c>IsHitTestVisible=False</c>）。
    /// 代码按 <c>Icon</c> 运行时类型分派内容：<c>Geometry</c>→<c>Path</c>、<c>string</c>→字体图标 <c>TextBlock</c>、<c>IImage</c>→<c>Image</c>，其余不渲染；
    /// 无图标（或不可识别类型）时置 <c>IsVisible=false</c>——留空会把标题推到右侧。颜色一律走主题类样式，随主题热切换。
    /// 必须存在，否则 <c>OnApplyTemplate</c> 解析失败。
    /// </summary>
    public const string ItemIcon = "PART_ItemIcon";

    /// <summary>
    /// 标题承载部件名，模板中必须是 <c>ContentPresenter</c>（默认 <c>HorizontalAlignment=Stretch</c> + 文本尾部省略号，<c>IsHitTestVisible=False</c>）。
    /// 默认内容为 <c>Title</c> 文本；设置 <c>ItemTemplate</c> 后改为「模板 + DataContext = 该 IHierarchicalMenuItem」，并同时打上 <c>no-icon</c>/<c>no-arrow</c> 类隐藏图标与箭头。
    /// 禁用态（<c>:disabled</c>）与选中态（<c>:selected</c>）的文字色由样式决定。必须存在，否则 <c>OnApplyTemplate</c> 解析失败。
    /// </summary>
    public const string ItemTitle = "PART_ItemTitle";

    /// <summary>
    /// 展开箭头部件名，模板中必须是 <c>Path</c>：展开/折叠与"有无子级"都不旋转控件，而是切换几何 <c>Data</c>
    /// （数据级旋转，绕几何中心，切换零偏移——避免控件级 RenderTransform 的轴心问题）。
    /// <c>:leaf</c>（无子级）时由样式隐藏；一级项与弹出子级项用不同朝向的几何。必须存在，否则 <c>OnApplyTemplate</c> 解析失败。
    /// </summary>
    public const string ItemArrow = "PART_ItemArrow";
}
