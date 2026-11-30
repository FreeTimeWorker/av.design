using Avalonia.Media;

namespace Av.Alert.Controls;

/// <summary>
/// AvAlert 类型图标几何常量（文档 §6.3，描边型 24×24 视口，渲染时 Stretch=Uniform 缩放）。
/// <para>语义约定：Info=圆圈+i、Success=圆圈+对勾、Warning=三角+!、Error=圆圈+✕。</para>
/// </summary>
public static class AvAlertIcons
{
    /// <summary>Info：圆圈 + i。</summary>
    public static readonly Geometry Info =
        StreamGeometry.Parse("M12,2.5 a9.5,9.5 0 1,0 0,19 a9.5,9.5 0 1,0 0,-19 M12,10.5 v4.5 M12,7 v0.5");

    /// <summary>Success：圆圈 + 对勾。</summary>
    public static readonly Geometry Success =
        StreamGeometry.Parse("M12,2.5 a9.5,9.5 0 1,0 0,19 a9.5,9.5 0 1,0 0,-19 M7.5,12.5 l3,3 L16.5,9");

    /// <summary>Warning：三角 + !。</summary>
    public static readonly Geometry Warning =
        StreamGeometry.Parse("M12,3.5 L21.5,18.5 a1.5,1.5 0 0,1 -1.3,2.3 H3.8 a1.5,1.5 0 0,1 -1.3,-2.3 Z M12,9.5 v4.5 M12,16.5 v0.4");

    /// <summary>Error：圆圈 + ✕。</summary>
    public static readonly Geometry Error =
        StreamGeometry.Parse("M12,2.5 a9.5,9.5 0 1,0 0,19 a9.5,9.5 0 1,0 0,-19 M8.8,8.8 l6.4,6.4 M15.2,8.8 l-6.4,6.4");

    /// <summary>关闭按钮 × 图标（12 视口，Stroke=CloseIcon 色，StrokeThickness=1.5）。</summary>
    public static readonly Geometry Close =
        StreamGeometry.Parse("M4,4 l8,8 M12,4 l-8,8");
}

/// <summary>
/// AvResult 状态大图标几何常量（文档 §6.3）。
/// <para>前 4 套复用 <see cref="AvAlertIcons"/>（同一实例，保证引用相等可断言）；404/500 为本类独有。</para>
/// </summary>
public static class AvResultIcons
{
    /// <summary>Success：圆圈 + 对勾（复用 AvAlertIcons.Success）。</summary>
    public static readonly Geometry Success = AvAlertIcons.Success;

    /// <summary>Info：圆圈 + i（复用 AvAlertIcons.Info）。</summary>
    public static readonly Geometry Info = AvAlertIcons.Info;

    /// <summary>Warning：三角 + !（复用 AvAlertIcons.Warning）。</summary>
    public static readonly Geometry Warning = AvAlertIcons.Warning;

    /// <summary>Error：圆圈 + ✕（复用 AvAlertIcons.Error）。</summary>
    public static readonly Geometry Error = AvAlertIcons.Error;

    /// <summary>NotFound404：放大镜（圆圈 + 手柄）。</summary>
    public static readonly Geometry NotFound404 =
        StreamGeometry.Parse("M10.5,4 a6.5,6.5 0 1,0 0,13 a6.5,6.5 0 1,0 0,-13 M15.5,15.5 L20,20");

    /// <summary>ServerError500：圆圈 + !。</summary>
    public static readonly Geometry ServerError500 =
        StreamGeometry.Parse("M12,2.5 a9.5,9.5 0 1,0 0,19 a9.5,9.5 0 1,0 0,-19 M12,7 v6 M12,16.5 v0.4");
}
