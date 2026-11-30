namespace Av.NavMenu.Controls;

/// <summary>
/// AvNavMenu 模板 PART 常量。
/// </summary>
public static class NavMenuParts
{
    /// <summary>
    /// 控件根部件名，模板中必须是 <c>Border</c>（默认模板 <c>ClipToBounds=true</c>）：承载
    /// Background/BorderBrush/BorderThickness/CornerRadius 模板绑定；它不决定宽度，宽度由控件 Width 属性给出（折叠态样式切到 <c>Av.Double.NavMenu.CollapsedWidth</c>）。
    /// AvNavMenu 模板必须包含它，否则 <c>OnApplyTemplate</c> 用 <c>e.NameScope.Get&lt;Border&gt;</c> 解析失败。
    /// </summary>
    public const string Root = "PART_Root";

    /// <summary>
    /// 头部内容槽部件名，模板中必须是 <c>ContentPresenter</c>（Row 0，内容 = <c>Header</c>，高度 = <c>Av.Double.NavMenu.Header.Height</c>）。
    /// <c>Header</c> 为 null 时控件 <c>:has-header</c> 伪类为假 → 样式把整行隐藏（即"无头部"靠伪类而非代码控制可见性）。
    /// 必须存在，否则 <c>OnApplyTemplate</c> 解析失败。
    /// </summary>
    public const string HeaderPresenter = "PART_HeaderPresenter";

    /// <summary>
    /// 菜单项滚动容器部件名，模板中必须是 <c>ScrollViewer</c>（Row 1，横向 <c>Auto</c>、纵向 <c>Auto</c>）。
    /// 横向 Auto 是宽度自适应的兜底：宽度不足时保留行内容自然宽并给出横向滚动条（而不是裁掉文字/图标），
    /// 宽度足够时行被拉伸到视口宽，折叠态居中基准因此与条宽无关（§13.3）。
    /// 无可渲染项时控件 <c>:has-items</c> 伪类为假 → 样式把滚动区隐藏。必须存在，否则 <c>OnApplyTemplate</c> 解析失败。
    /// </summary>
    public const string ScrollViewer = "PART_ScrollViewer";

    /// <summary>
    /// 顶层菜单项宿主部件名，模板中必须是 <c>StackPanel</c>：它不是 ItemsControl，顶层 <c>AvNavMenuItem</c> 由代码
    /// 递归构建后逐个 <c>Children.Add</c>（重建时先 <c>Clear()</c>）。必须存在，否则 <c>OnApplyTemplate</c> 解析失败。
    /// </summary>
    public const string ItemsHost = "PART_ItemsHost";

    /// <summary>
    /// 底部折叠/展开开关部件名，模板中必须是 <c>Button</c>：<c>OnApplyTemplate</c> 每次挂载都会重新接线
    /// <c>Click → 切换 IsCollapsed</c>（旧按钮先解绑，避免模板重应用后一次点击触发两次切换）。
    /// <c>ShowCollapseToggle=false</c> 时控件 <c>:show-collapse-toggle</c> 为假 → 样式隐藏该按钮（按钮仍存在于模板中）。
    /// 必须存在，否则 <c>OnApplyTemplate</c> 解析失败。
    /// </summary>
    public const string CollapseToggle = "PART_CollapseToggle";

    /// <summary>
    /// 折叠开关图标部件名，模板中必须是 <c>Path</c>。**必须声明在 AvNavMenu 的模板作用域**（默认模板把它作为 Button 的 Content）：
    /// 若放进 Button 自己的嵌套模板，名字会注册到 Button 的 NameScope，外层 <c>e.NameScope.Get</c> 解析会失败。
    /// 图标不旋转控件，而是按 <c>IsCollapsed</c> 切换几何数据（<c>NavMenuCollapseIconGeometry</c> / <c>NavMenuExpandIconGeometry</c>，几何级 180° 预烘焙）。
    /// </summary>
    public const string CollapseIcon = "PART_CollapseIcon";
}
