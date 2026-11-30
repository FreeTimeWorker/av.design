namespace Av.Steps.Controls;

/// <summary>
/// AvSteps 模板部件常量（§8.4）。
/// </summary>
public static class StepsParts
{
    /// <summary>条目宿主（ItemsControl）。</summary>
    public const string ItemsHost = "PART_ItemsHost";
}

/// <summary>
/// AvStepItem 模板部件常量（§8.4）。
/// <para>注：LineArrow / CircleLabel / Segment 为 E6.2 布局实现需要而补充的内部部件
/// （Navigation 箭头、圈+标签组合容器、Navigation 分段底色），不在文档 PART 清单内。</para>
/// </summary>
public static class StepItemParts
{
    /// <summary>布局锚点（Grid，2 行 × 2 列）。</summary>
    public const string ItemRoot = "PART_ItemRoot";

    /// <summary>圆圈（Border）。</summary>
    public const string Circle = "PART_Circle";

    /// <summary>序号（TextBlock）。</summary>
    public const string Number = "PART_Number";

    /// <summary>对勾（Path，Finish）。</summary>
    public const string Check = "PART_Check";

    /// <summary>错误图标（Path，Error）。</summary>
    public const string ErrorIcon = "PART_ErrorIcon";

    /// <summary>自定义图标（ContentPresenter）。</summary>
    public const string CustomIcon = "PART_CustomIcon";

    /// <summary>标签区（StackPanel）。</summary>
    public const string Label = "PART_Label";

    /// <summary>标题（TextBlock）。</summary>
    public const string Title = "PART_Title";

    /// <summary>描述（TextBlock）。</summary>
    public const string Description = "PART_Description";

    /// <summary>连线（Border；Navigation 变体下承载箭头）。</summary>
    public const string Line = "PART_Line";

    /// <summary>Navigation 箭头（Path，PART_Line 的子元素）。</summary>
    public const string LineArrow = "PART_LineArrow";

    /// <summary>圈 + 标签组合容器（StackPanel，:label-* 切换方向）。</summary>
    public const string CircleLabel = "PART_CircleLabel";

    /// <summary>Navigation 分段底色（Border，仅 Navigation 变体显示）。</summary>
    public const string Segment = "PART_Segment";
}
