using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;

namespace Av.Theme.Icons;

/// <summary>
/// 数据图标键 → 主题几何资源 的转换器（统一图标语言的"数据表达"通道）。
/// <para>
/// 约定：数据层只存图标名（如 "lock"、"check"），本转换器映射到主题键
/// <c>Av.Geometry.Icon.{首字母大写图标名}</c>（keys.toml tokens/icons.toml 注册、ThemeManager 物化为 Geometry，
/// 组件/主题/页面资源均可提供兜底并整体覆盖）。
/// 由此用户内容与字体完全解耦：emoji/iconfont 等字形方案在字体缺失环境下会裂，几何方案不受字体影响。
/// </para>
/// </summary>
public sealed class IconKeyConverter : IValueConverter
{
    /// <summary>无状态单例，供 XAML <c>{x:Static icons:IconKeyConverter.Instance}</c> 直接复用（无需在资源里声明实例）。</summary>
    public static IconKeyConverter Instance { get; } = new();

    /// <summary>
    /// 图标名 → 主题几何：<paramref name="value"/> 取字符串图标名（如 <c>"lock"</c>），返回资源字典中
    /// <c>Av.Geometry.Icon.{首字母大写图标名}</c>（<c>"lock"</c> → <c>Av.Geometry.Icon.Lock</c>）对应的 Geometry 对象，
    /// 无 <c>Geometry</c> 的宿主要用 <c>Path.Data</c> 之类的目标属性承接。
    /// 以下情况一律返回 null（不抛异常）：value 不是 string 或为空串、<c>Application.Current</c> 为 null、资源键不存在。
    /// <paramref name="targetType"/> / <paramref name="parameter"/> / <paramref name="culture"/> 均被忽略。
    /// </summary>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string key || key.Length == 0)
            return null;

        var resourceKey = "Av.Geometry.Icon." + char.ToUpperInvariant(key[0]) + key.Substring(1);

        var app = Application.Current;
        if (app == null)
            return null;

        return ResourceNodeExtensions.TryFindResource(app, resourceKey, out var resource) ? resource : null;
    }

    /// <summary>
    /// 反向转换不支持：几何资源是共享的注册表对象，"几何 → 图标名"无法唯一还原，因此始终抛 <see cref="NotSupportedException"/>。
    /// 需要双向绑定图标名的场景请直接绑定字符串本身。
    /// </summary>
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
