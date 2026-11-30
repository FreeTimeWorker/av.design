using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Av.Marker.Enums;

namespace Av.Marker.Controls;

/// <summary>
/// AvTag 彩色外观合成与尺寸度量（文档 §12 / §10.1）。
/// </summary>
public partial class AvTag
{
    #region 尺寸度量（§10.1）

    /// <summary>水平内边距回退表（令牌缺失时兜底，§10.1 规格）。</summary>
    private static double FallbackPaddingH(TagSize size) => size switch
    {
        TagSize.XS => 6,
        TagSize.SM => 8,
        TagSize.LG => 12,
        _ => 10,
    };

    /// <summary>Size 档位后缀（令牌键片段，如 PaddingHMD）。</summary>
    private static string SizeSuffix(TagSize size) => size switch
    {
        TagSize.XS => "XS",
        TagSize.SM => "SM",
        TagSize.LG => "LG",
        _ => "MD",
    };

    /// <summary>
    /// 维护 PART_Root 水平内边距：令牌 <c>Av.Double.Tag.PaddingH{size}</c> 为 double（§9.1），
    /// DynamicResource 无法把 double 隐式转换为 Thickness（Avalonia 12 实测会抛 InvalidCastException），
    /// 故由代码读取令牌并组装 Padding（垂直 0，内容垂直居中）。令牌缺失时按 §10.1 规格回退。
    /// </summary>
    private void UpdateRootMetrics()
    {
        if (_partRoot is null) return;

        double padH = MarkerShared.GetDoubleToken(this, $"Av.Double.Tag.PaddingH{SizeSuffix(Size)}", FallbackPaddingH(Size));
        _partRoot.Padding = new Thickness(padH, 0, padH, 0);
    }

    #endregion

    #region 彩色外观合成（§12）

    /// <summary>
    /// 按文档 §12.3 分工刷新彩色外观：
    /// Color == null → ClearValue 清除本地值，让 States 样式重新生效（§12.1 默认外观）；
    /// Color != null → SetValue 本地值覆盖（优先级高于样式），按变体合成（§12.2）。
    /// </summary>
    private void UpdateColoredAppearance()
    {
        if (_partRoot is null || _partContent is null) return;

        var color = Color;
        if (color is null)
        {
            _partRoot.ClearValue(Border.BackgroundProperty);
            _partRoot.ClearValue(Border.BorderBrushProperty);
            _partContent.ClearValue(TextBlock.ForegroundProperty);
            return;
        }

        switch (Variant)
        {
            case TagVariant.Solid:
                // Solid：背景 = Color 原样，无边框，文字按亮度判定（§12.2）
                _partRoot.Background = color;
                _partRoot.BorderBrush = Brushes.Transparent;
                _partContent.Foreground = ResolveSolidTextBrush(color);
                break;

            case TagVariant.Outline:
                // Outline：透明底 + Color 边框与文字（深色文字直接可用，§12.2）
                _partRoot.Background = Brushes.Transparent;
                _partRoot.BorderBrush = color;
                _partContent.Foreground = color;
                break;

            case TagVariant.Soft:
                if (color is ISolidColorBrush solid)
                {
                    // Soft：Color 以 12% alpha 合成于 Tag.Background 之上、边框 40%、文字原样（§12.2）
                    var baseColor = (MarkerShared.ResolveBrush(this, "Av.Brush.Tag.Background") as ISolidColorBrush)?.Color
                                    ?? Colors.White;
                    var c = solid.Color;
                    _partRoot.Background = new SolidColorBrush(MarkerShared.Composite(c, 0.12, baseColor));
                    _partRoot.BorderBrush = new SolidColorBrush(MarkerShared.Composite(c, 0.40, baseColor));
                    _partContent.Foreground = color;
                }
                else
                {
                    // 非 SolidColorBrush：无法透明度合成 → 原样作背景（退化为实底观感，§12.2 已知边界）
                    _partRoot.Background = color;
                    _partRoot.BorderBrush = Brushes.Transparent;
                    _partContent.Foreground = color;
                }
                break;
        }
    }

    /// <summary>Solid 变体彩色底文字：亮度判定（L ≥ 0.45 → 深色 Tag.Foreground；否则白色 Tag.Solid.Check，§12.2）。</summary>
    private IBrush ResolveSolidTextBrush(IBrush color)
    {
        var check = MarkerShared.ResolveBrush(this, "Av.Brush.Tag.Solid.Check");
        var foreground = MarkerShared.ResolveBrush(this, "Av.Brush.Tag.Foreground");

        if (color is ISolidColorBrush solid)
        {
            return MarkerShared.RelativeLuminance(solid.Color) >= 0.45
                ? foreground ?? Brushes.Black
                : check ?? Brushes.White;
        }
        // 非 SolidColorBrush 无法判定亮度 → 按浅底处理（深字，多数浅色渐变底适用）
        return foreground ?? Brushes.Black;
    }

    #endregion
}
