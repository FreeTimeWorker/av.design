using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Styling;
using Av.Marker.Enums;

namespace Av.Marker.Controls;

/// <summary>
/// AvAvatar 底色/文字合成与圆角裁剪（§2.4 / §12.2 / §13）。
/// </summary>
public partial class AvAvatar
{
    #region 底色与文字（§2.4 / §12.2 / §13）

    /// <summary>
    /// 维护 PART_Root 底色与 PART_Text 文字色（优先级，§13.4）：
    /// ① Color != null → 直接作为底色，文字按亮度判定（亮底 → Avatar.Foreground 深字；暗底 → Avatar.Check 白字）；
    /// ② Text 模式 → FNV-1a 确定性哈希 9 色板底色（白字 Avatar.Check，§13）；
    /// ③ 图标/无内容模式 → 模板默认 Av.Brush.Avatar.Background（ClearValue 让样式生效）。
    /// </summary>
    private void UpdateAppearance()
    {
        if (_partRoot is null) return;

        var color = Color;
        if (color is not null)
        {
            _partRoot.Background = color;
            if (_partText is not null)
            {
                if (color is ISolidColorBrush solid && MarkerShared.RelativeLuminance(solid.Color) >= 0.45)
                {
                    // 亮底 → 深色主要文字（§12.2 亮度判定，Avatar.Foreground）
                    _partText.Foreground = MarkerShared.ResolveBrush(this, "Av.Brush.Avatar.Foreground") ?? Brushes.Black;
                }
                else
                {
                    // 暗底 / 非 SolidColorBrush → 白字（Avatar.Check）
                    _partText.Foreground = MarkerShared.ResolveBrush(this, "Av.Brush.Avatar.Check") ?? Brushes.White;
                }
            }
        }
        else if (IsTextMode)
        {
            // §13：确定性哈希色板（同名同色，跨进程稳定；不用 string.GetHashCode，§20 Q5）
            var text = Text!.ToString()!;
            _partRoot.Background = new SolidColorBrush(MarkerShared.PaletteColor(text));
            if (_partText is not null)
            {
                _partText.Foreground = MarkerShared.ResolveBrush(this, "Av.Brush.Avatar.Check") ?? Brushes.White;
            }
        }
        else
        {
            // 图标/无内容模式 → 模板默认 Avatar.Background（中性容器）
            _partRoot.ClearValue(Border.BackgroundProperty);
            if (_partText is not null)
            {
                _partText.ClearValue(TextBlock.ForegroundProperty);
            }
        }
    }

    #endregion

    #region 圆角裁剪几何（§7.3）

    /// <summary>
    /// 维护 PART_Root 的圆角裁剪：Avalonia 12 的 Border 不自动把子元素裁剪到 CornerRadius（实测 Clip 恒为 null），
    /// 图片（UniformToFill）会溢出圆角，故由代码设置 RectangleGeometry 圆角裁剪。
    /// Circle 形状半径 = 直径一半；Square 用令牌 Av.Corner.Avatar.Corner（默认 6）。
    /// </summary>
    private void UpdateRootClip()
    {
        if (_partRoot is null) return;

        var size = _partRoot.Bounds.Size;
        if (size.Width <= 0 || size.Height <= 0)
        {
            // 布局前：按 Size 档位直径估算（§10.3），布局后 SizeChanged 会重算
            double d = MarkerShared.GetDoubleToken(this, $"Av.Double.Avatar.Size{SizeSuffix(Size)}", FallbackSize(Size));
            size = new Size(d, d);
        }

        double radius = Shape == AvatarShape.Circle
            ? Math.Min(size.Width, size.Height) / 2   // 圆形：半径 = 直径一半（9999 语义，几何上等价）
            : MarkerShared.GetDoubleToken(this, "Av.Corner.Avatar.Corner", 6);

        _partRoot.Clip = new RectangleGeometry(new Rect(0, 0, size.Width, size.Height), radius, radius);
    }

    /// <summary>Size 档位后缀（令牌键片段，如 SizeMD）。</summary>
    private static string SizeSuffix(AvatarSize size) => size switch
    {
        AvatarSize.XS => "XS",
        AvatarSize.SM => "SM",
        AvatarSize.LG => "LG",
        _ => "MD",
    };

    /// <summary>直径回退表（令牌缺失时兜底，§10.3 规格）。</summary>
    private static double FallbackSize(AvatarSize size) => size switch
    {
        AvatarSize.XS => 24,
        AvatarSize.SM => 32,
        AvatarSize.LG => 48,
        _ => 40,
    };

    #endregion
}
