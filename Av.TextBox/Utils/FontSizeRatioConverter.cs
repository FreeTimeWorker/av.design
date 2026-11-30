using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace Av.TextBox.Utils;

/// <summary>
/// 将正文字号按指定比例缩放后得到附属文本（如字数统计）的字号。
/// <para>用法：</para>
/// <code>
/// FontSize="{Binding FontSize,
///                     RelativeSource={RelativeSource TemplatedParent},
///                     Converter={StaticResource FontSizeRatio},
///                     ConverterParameter=0.7}"
/// </code>
/// </summary>
public sealed class FontSizeRatioConverter : IValueConverter
{
    /// <summary>单实例，XAML 中通过 <c>StaticResource FontSizeRatio</c> 引用。</summary>
    public static readonly FontSizeRatioConverter Instance = new();

    /// <summary>
    /// 把正文字号（绑定值，须是 <see cref="double"/>）乘以缩放比例（<c>ConverterParameter</c>，按不变文化解析的字符串，如 <c>0.7</c>）后返回。
    /// 两个前提任一不成立（值不是 double、参数为 <c>null</c> 或解析失败）就<b>原样返回绑定值</b>（值为 <c>null</c> 时返回 <c>0.0</c>）——
    /// 即参数写错不会报错，只会得到未缩放的原始字号。<paramref name="targetType"/> 与 <paramref name="culture"/> 被忽略。
    /// </summary>
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is double baseSize &&
            parameter is not null &&
            double.TryParse(parameter.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var ratio))
        {
            return baseSize * ratio;
        }
        return value ?? 0.0;
    }

    /// <summary>不支持反向转换，调用即抛 <see cref="NotSupportedException"/>（字号缩放没有可逆的确定解）。</summary>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
