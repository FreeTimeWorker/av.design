using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Av.Marker.Controls;

/// <summary>
/// AvBadge 定位与外观维护（§11.4 偏移公式 / §2.2 彩色底色）。
/// </summary>
public partial class AvBadge
{
    #region 定位（§11.4）

    /// <summary>
    /// 按偏移公式重算 PART_Badge 的负 Margin：
    /// 徽标中心 = 宿主（内容区域）右上角 + Offset；默认 (0,0) 半身外溢。
    /// 锚定 HorizontalAlignment=Right / VerticalAlignment=Top 时：
    ///   margin.Top    = -BadgeHeight/2 + Offset.Y
    ///   margin.Right  = -BadgeWidth/2  - Offset.X   （正 X 右移，与 §2.2「正 X 右移」语义一致；
    ///                                                 文档 §11.4 示例公式的 X 符号存在笔误，见实现注）
    /// 尺寸取 DesiredSize（不受自身 Margin 影响，避免循环依赖），未测量时退化为 Bounds。
    /// </summary>
    private void UpdateBadgePosition()
    {
        if (_partBadge is null) return;

        var size = _partBadge.DesiredSize;
        if (size.Width <= 0 || size.Height <= 0)
        {
            size = _partBadge.Bounds.Size;
        }

        double right = -(size.Width / 2) - Offset.X;
        double top = -(size.Height / 2) + Offset.Y;
        _partBadge.Margin = new Thickness(0, top, right, 0);
    }

    #endregion

    #region 内边距（§9.2 Badge.PaddingX 为 double 令牌，由代码组装）

    /// <summary>
    /// 维护 PART_Badge 水平内边距：令牌 <c>Av.Double.Badge.PaddingX</c>（6）为 double，
    /// DynamicResource 无法把 double 隐式转换为 Thickness（Avalonia 12 实测抛 InvalidCastException），
    /// 故由代码读取并组装（垂直 0）；Dot 模式圆点无内容，Padding 归零以免撑大圆点。
    /// </summary>
    private void UpdateBadgePadding()
    {
        if (_partBadge is null) return;

        double padX = Dot ? 0 : MarkerShared.GetDoubleToken(this, "Av.Double.Badge.PaddingX", 6);
        _partBadge.Padding = new Thickness(padX, 0, padX, 0);
    }

    #endregion

    #region 彩色底色与文字（§2.2 / §12.2）

    /// <summary>
    /// Color == null → ClearValue，由 States 驱动（:dot → Badge.Dot.Fill，否则模板默认 Badge.Fill）；
    /// Color != null → 直接作为徽标底色；文字按 §12.2 亮度判定（浅底 → 深色主要文字；暗底 → Badge.Check 白字）。
    /// </summary>
    private void UpdateBadgeColor()
    {
        if (_partBadge is null) return;

        var color = Color;
        if (color is null)
        {
            _partBadge.ClearValue(Border.BackgroundProperty);
            if (_partText is not null)
            {
                _partText.ClearValue(TextBlock.ForegroundProperty);
            }
            return;
        }

        _partBadge.Background = color;

        if (_partText is null) return;
        if (color is ISolidColorBrush solid && MarkerShared.RelativeLuminance(solid.Color) >= 0.45)
        {
            // 浅色底：深色主要文字（文档 §2.2 提到的 Badge.Foreground 键未注册且 §6.4 明令禁用，
            // 采用全局文字键 Av.Brush.Text.Primary，语义等价「主要文字」，跨主题可读）
            _partText.Foreground = MarkerShared.ResolveBrush(this, "Av.Brush.Text.Primary") ?? Brushes.Black;
        }
        else
        {
            // 暗色底 / 非 SolidColorBrush：白字
            _partText.Foreground = MarkerShared.ResolveBrush(this, "Av.Brush.Badge.Check") ?? Brushes.White;
        }
    }

    #endregion
}
