namespace Av.TopMenu.Controls;

/// <summary>
/// AvTopMenu 模板 PART 常量。
/// </summary>
public static class TopMenuParts
{
    /// <summary>
    /// 菜单栏外壳部件名，模板中必须是 <c>Border</c>：承载整条菜单栏的背景/边框/圆角/内边距，默认模板设 <c>ClipToBounds=True</c>
    /// （一级项悬停/选中时溢出的内容不会画出菜单栏之外）。
    /// <c>AvTopMenu</c> 模板必须包含它：<c>OnApplyTemplate</c> 用 <c>e.NameScope.Get&lt;Border&gt;</c> 解析，缺失或类型不符即解析失败。
    /// 注意代码解析后未再读取该字段，着色全部由主题样式按模板选择器完成——但"必须存在"这一契约不变。
    /// </summary>
    public const string Root = "PART_Root";

    /// <summary>
    /// 一级项宿主部件名，模板中必须是 <c>StackPanel</c>（默认模板为 <c>Orientation=Horizontal</c>、<c>VerticalAlignment=Stretch</c>、<c>Focusable=False</c>）。
    /// 代码按 <c>ItemsSource</c> 递归构建 <c>AvTopMenuItem</c>（<c>IsRoot=true</c>，<c>Depth=0</c>）挂到此处，重建时先 <c>Children.Clear()</c>；
    /// 子级项不在其中（改由飞出 Popup 承载）。<c>:has-items</c> 假时由样式隐藏整个宿主。必须存在，否则 <c>OnApplyTemplate</c> 解析失败。
    /// </summary>
    public const string ItemsHost = "PART_ItemsHost";
}
