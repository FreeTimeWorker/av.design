namespace Av.Breadcrumb.Models;

/// <summary>
/// 折叠省略号内部标记项（internal，仅 <c>Av.Breadcrumb</c> 内部使用）。
/// <para>作为渲染序列中的占位实例，容器生成时被识别并注入 <c>IsEllipsis = true</c>；
/// <see cref="ToString"/> 返回省略号文本，供内容回退/自动化名称兜底。</para>
/// </summary>
internal sealed class BreadcrumbCollapsedItem
{
    /// <summary>省略号显示文本（来自 <c>AvBreadcrumb.EllipsisText</c>）。</summary>
    public string Text { get; }

    public BreadcrumbCollapsedItem(string? text)
    {
        Text = string.IsNullOrEmpty(text) ? "…" : text;
    }

    /// <inheritdoc/>
    public override string ToString() => Text;
}
