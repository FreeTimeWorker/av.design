using System.Globalization;
using Avalonia;

namespace Av.Marker.Controls;

/// <summary>
/// AvBadge 只读派生属性（§5）：DisplayText / IsEmpty。
/// </summary>
public partial class AvBadge
{
    #region Direct Properties（§5.1）

    private string _displayText = string.Empty;

    /// <summary>徽标显示文本（PART_Text.Text 数据源）。计算规则见 §5.2，任何相关输入变化（Value / Max）即重算。</summary>
    public static readonly DirectProperty<AvBadge, string> DisplayTextProperty =
        AvaloniaProperty.RegisterDirect<AvBadge, string>(nameof(DisplayText), o => o._displayText);

    private bool _isEmpty = true;

    /// <summary>徽标是否为空态：Value 为 null 或 ToString() 后为空字符串 → true（PART_Badge 隐藏，:has-value 伪类移除）。数字 0 不是空态。</summary>
    public static readonly DirectProperty<AvBadge, bool> IsEmptyProperty =
        AvaloniaProperty.RegisterDirect<AvBadge, bool>(nameof(IsEmpty), o => o._isEmpty);

    /// <summary>徽标显示文本（只读派生，§5.2）。</summary>
    public string DisplayText => _displayText;

    /// <summary>徽标是否为空态（只读派生）。</summary>
    public bool IsEmpty => _isEmpty;

    #endregion

    #region 派生重算（§5.2）

    /// <summary>
    /// Value / Max 变化时重算 DisplayText 与 IsEmpty，并回写 DirectProperty + 模板。
    /// 计算规则（§5.2 伪代码）：Max 钳制到 ≥1；数值（IConvertible 或可解析字符串）→ 超限显示 "{Max}+"；其余原样 ToString()。
    /// </summary>
    private void RecomputeDisplay()
    {
        // Max 有效范围钳制：Max < 1 按 1 处理（避免除零/负上限，§2.2）
        int effectiveMax = Math.Max(Max, 1);

        // 数值判定：Value 为数值类型或可解析字符串（InvariantCulture，允许小数/负数）
        string newText;
        // 截断比较用「原始 Max」：§5.2 表格要求 Max=0、Value=1 → "1+"（任何正数超限），
        // 若用钳制后的 effectiveMax 比较则 1 > 1 不成立、输出 "1"，与表格矛盾（文档歧义见实现注）；
        // 显示仍用 effectiveMax，保证 Max<1 时显示 "1+" 而非 "0+"。
        if (TryParseNumeric(Value, out double numeric) && numeric > Max)
        {
            newText = $"{effectiveMax}+";
        }
        else
        {
            // 非数值 / 未超限：原样显示；null → 空
            newText = Value?.ToString() ?? string.Empty;
        }

        bool newEmpty = string.IsNullOrEmpty(newText);

        // 回写 DirectProperty（值未变时仍走一次 RaisePropertyChanged 以便模板/外部绑定收敛）
        RaisePropertyChanged(DisplayTextProperty, _displayText, newText);
        RaisePropertyChanged(IsEmptyProperty, _isEmpty, newEmpty);

        _displayText = newText;
        _isEmpty = newEmpty;

        ApplyDisplayToTemplate();
    }

    /// <summary>
    /// 数值判定（§5.2 实现提示）：数值类型直接 Convert.ToDouble（catch 溢出/非数值型）；
    /// string 用 double.TryParse（InvariantCulture）；其余类型返回 false。
    /// </summary>
    private static bool TryParseNumeric(object? value, out double numeric)
    {
        numeric = 0;
        if (value is null) return false;

        if (value is string s)
        {
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out numeric);
        }

        if (value is IConvertible)
        {
            try
            {
                numeric = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                return true;
            }
            catch
            {
                return false;
            }
        }
        return false;
    }

    #endregion
}
