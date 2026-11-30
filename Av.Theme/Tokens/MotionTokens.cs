using System;
using Avalonia.Animation.Easings;

namespace Av.Theme.Tokens;

/// <summary>
/// 运动类令牌（Duration / Easing）的统一物化助手。
/// 主题字典与动画资源发射器必须产出**同类型**的值：Duration → TimeSpan、Easing → Easing 对象，
/// 否则 XAML 中强类型属性的 DynamicResource 绑定会因拿到字符串而抛 InvalidCastException。
/// </summary>
public static class MotionTokens
{
    /// <summary>
    /// 把主题缓动名解析为 Avalonia Easing 对象。先试 <see cref="Easing.Parse"/>，
    /// 失败再按主题系统常用名映射（CubicOut → CubicEaseOut 等），最后回退 CubicEaseInOut。
    /// </summary>
    public static object MaterializeEasing(string raw)
    {
        if (!string.IsNullOrWhiteSpace(raw))
        {
            try
            {
                var parsed = Easing.Parse(raw);
                if (parsed != null) return parsed;
            }
            catch
            {
                // 名称不识别时走映射
            }
        }
        Easing? normalized = raw switch
        {
            "Linear" or "LinearEasing" => new LinearEasing(),
            "CubicIn" or "CubicEaseIn" or "Accelerate" => new CubicEaseIn(),
            "CubicOut" or "CubicEaseOut" or "Decelerate" => new CubicEaseOut(),
            "CubicInOut" or "CubicEaseInOut" or "Standard" => new CubicEaseInOut(),
            "BackIn" or "BackEaseIn" => new BackEaseIn(),
            "BackOut" or "BackEaseOut" or "Emphasized" => new BackEaseOut(),
            _ => null!
        };
        return normalized ?? new CubicEaseInOut();
    }
}
