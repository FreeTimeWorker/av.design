using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace Av.FormItem.Utils
{
    /// <summary>
    /// 字符串转换工具类
    /// </summary>
    public static class StringConverters
    {
        /// <summary>
        /// 检查字符串是否为null或空的转换器
        /// </summary>
        public static readonly IValueConverter IsNotNullOrEmpty = new IsNotNullOrEmptyConverter();
    }

    /// <summary>
    /// 字符串非空检查转换器
    /// </summary>
    public class IsNotNullOrEmptyConverter : IValueConverter
    {
        /// <summary>
        /// 把绑定值转成 <see cref="bool"/>：仅当值<b>是 <see cref="string"/> 且非 null 非空串</b> 时返回 <c>true</c>。
        /// 非字符串类型（含数字、集合、<c>null</c>）一律返回 <c>false</c>——不做 <c>ToString()</c> 兜底，
        /// 因此绑定目标类型不是 string 时结果可能不符合直觉。<c>targetType</c> 与 <paramref name="parameter"/> 被忽略。
        /// </summary>
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is string str && !string.IsNullOrEmpty(str);
        }

        /// <summary>不支持反向转换，调用即抛 <see cref="NotSupportedException"/>（该转换器只用于单向显示判断）。</summary>
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}