using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Av.Inspector;

/// <summary>
/// 任意属性读取：按名字在 AvaloniaPropertyRegistry 中匹配（含继承链上的 direct/styled/attached 属性），
/// 返回渲染管线解析后的当前值（DynamicResource 已解析为实际值，而非资源键）。
/// </summary>
public static class PropertyReader
{
    /// <summary>找不到属性时返回 null。</summary>
    public static object? Read(AvaloniaObject o, string name)
    {
        var type = o.GetType();

        // GetRegistered 含继承链（基类注册的属性如 Control.Background 也可命中）
        foreach (var p in AvaloniaPropertyRegistry.Instance.GetRegistered(type))
        {
            if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return ReadValue(o, p);
            }
        }
        foreach (var p in AvaloniaPropertyRegistry.Instance.GetRegisteredAttached(type))
        {
            if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return ReadValue(o, p);
            }
        }
        return null;
    }

    /// <summary>读取该对象上的全部已注册属性（/tree?props=* 用，开销较大）。</summary>
    public static Dictionary<string, object?> ReadAll(AvaloniaObject o)
    {
        var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        var type = o.GetType();
        foreach (var p in AvaloniaPropertyRegistry.Instance.GetRegistered(type))
        {
            var v = ReadValue(o, p);
            if (v != null)
            {
                dict[p.Name] = v;
            }
        }
        return dict;
    }

    private static object? ReadValue(AvaloniaObject o, AvaloniaProperty p)
    {
        try
        {
            var v = o.GetValue(p);
            if (v == null || v == AvaloniaProperty.UnsetValue)
            {
                return null;
            }
            return Format(v);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>值格式化：颜色/画刷 → "#AARRGGBB"，字体 → 族名，其余 → ToString。</summary>
    private static object? Format(object v)
    {
        try
        {
            return v switch
            {
                IBrush => v.ToString(),          // SolidColorBrush.ToString() = "#AARRGGBB"
                Color c => c.ToString(),
                FontFamily f => f.Name,
                Thickness t => t.ToString(),     // "l,t,r,b"
                CornerRadius cr => cr.ToString(),// "tl,tr,br,bl"
                BoxShadow => v.ToString(),
                GridLength => v.ToString(),
                double d => d,
                int i => i,
                bool b => b,
                string s => s,
                Enum e => e.ToString(),
                _ => v.ToString(),
            };
        }
        catch
        {
            return null;
        }
    }
}
