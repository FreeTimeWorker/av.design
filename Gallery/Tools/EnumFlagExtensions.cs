using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Collections.ObjectModel;
using Avalonia.Data.Converters;
using Avalonia.Data;
using System.Globalization;

namespace AvGallery.Tools;

/// <summary>
/// EnumFlag 扩展方法，简化Flag枚举的处理
/// </summary>
public static class EnumFlagExtensions
{
    /// <summary>
    /// 将Flag枚举转换为描述文本列表
    /// </summary>
    /// <typeparam name="T">枚举类型</typeparam>
    /// <param name="flagValue">Flag枚举值</param>
    /// <returns>描述文本列表</returns>
    public static List<string> ToDescriptionList<T>(this T flagValue) where T : struct, Enum
    {
        var enumType = typeof(T);
        var hasFlags = enumType.GetCustomAttributes(typeof(FlagsAttribute), false).Length > 0;
        
        var result = new List<string>();
        var enumValues = Enum.GetValues<T>();
        
        if (hasFlags)
        {
            // Flag枚举处理：检查每个位是否被设置
            foreach (var enumVal in enumValues)
            {
                var numericValue = System.Convert.ToInt64(enumVal);
                if (numericValue != 0 && flagValue.HasFlag(enumVal))
                {
                    var description = GetEnumDescription(enumVal);
                    result.Add(description);
                }
            }
        }
        else
        {
            // 普通枚举处理：直接匹配相等的值
            foreach (var enumVal in enumValues)
            {
                if (flagValue.Equals(enumVal))
                {
                    var description = GetEnumDescription(enumVal);
                    result.Add(description);
                    break; // 普通枚举只会有一个匹配值
                }
            }
        }
        
        return result;
    }

    /// <summary>
    /// 将Flag枚举转换为描述文本
    /// </summary>
    /// <typeparam name="T">枚举类型</typeparam>
    /// <param name="flagValue">Flag枚举值</param>
    /// <param name="separator">分隔符，默认为 ", "</param>
    /// <returns>描述文本</returns>
    public static string ToDescriptionString<T>(this T flagValue, string separator = ", ") where T : struct, Enum
    {
        var descriptions = flagValue.ToDescriptionList();
        return descriptions.Count > 0 ? string.Join(separator, descriptions) : "无";
    }

    /// <summary>
    /// 从枚举值列表创建Flag组合值
    /// </summary>
    /// <typeparam name="T">枚举类型</typeparam>
    /// <param name="values">枚举值列表</param>
    /// <returns>组合的Flag值</returns>
    public static T CombineFlags<T>(this IEnumerable<T> values) where T : struct, Enum
    {
        var enumType = typeof(T);
        if (enumType.GetCustomAttributes(typeof(FlagsAttribute), false).Length == 0)
            throw new ArgumentException("类型必须是Flag枚举");

        long result = 0;
        foreach (var value in values)
        {
            result |= System.Convert.ToInt64(value);
        }
        
        return (T)Enum.ToObject(typeof(T), result);
    }

    /// <summary>
    /// 将Flag枚举拆分为单个枚举值列表
    /// </summary>
    /// <typeparam name="T">枚举类型</typeparam>
    /// <param name="flagValue">Flag枚举值</param>
    /// <returns>单个枚举值列表</returns>
    public static List<T> ToFlagList<T>(this T flagValue) where T : struct, Enum
    {
        var enumType = typeof(T);
        if (enumType.GetCustomAttributes(typeof(FlagsAttribute), false).Length == 0)
            throw new ArgumentException("类型必须是Flag枚举");

        var result = new List<T>();
        var enumValues = Enum.GetValues<T>();
        
        foreach (var enumVal in enumValues)
        {
            var numericValue = System.Convert.ToInt64(enumVal);
            if (numericValue != 0 && flagValue.HasFlag(enumVal))
            {
                result.Add(enumVal);
            }
        }
        
        return result;
    }

    /// <summary>
    /// 生成枚举的选项列表（用于下拉框等）
    /// </summary>
    /// <typeparam name="T">枚举类型</typeparam>
    /// <param name="excludeNone">是否排除None值，默认为true</param>
    /// <returns>EnumOption列表</returns>
    public static List<EnumOption<T>> ToOptionList<T>(bool excludeNone = true) where T : struct, Enum
    {
        return Enum.GetValues<T>()
            .Where(e => !excludeNone || System.Convert.ToInt64(e) != 0)
            .Select(e => new EnumOption<T> 
            { 
                Value = e, 
                Description = GetEnumDescription(e) 
            })
            .ToList();
    }

    /// <summary>
    /// 获取枚举的Description特性值
    /// </summary>
    private static string GetEnumDescription(Enum value)
    {
        var field = value.GetType().GetField(value.ToString());
        var attr = field?.GetCustomAttributes(typeof(DescriptionAttribute), false).FirstOrDefault() as DescriptionAttribute;
        return attr?.Description ?? value.ToString();
    }
}

/// <summary>
/// 枚举选项类，用于下拉框绑定
/// </summary>
/// <typeparam name="T">枚举类型</typeparam>
public class EnumOption<T>
{
    public T Value { get; set; } = default!;
    public string Description { get; set; } = string.Empty;
}

/// <summary>
/// EnumFlag与ObservableCollection之间的双向转换器
/// 用于处理多选控件与Flag枚举属性的绑定
/// </summary>
public class EnumFlagToCollectionConverter : IValueConverter
{
    public static readonly EnumFlagToCollectionConverter Instance = new();
    
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is Enum enumValue)
        {
            var enumType = enumValue.GetType();
            if (enumType.GetCustomAttributes(typeof(FlagsAttribute), false).Length > 0)
            {
                // 将Flag枚举转换为ObservableCollection
                var collection = new ObservableCollection<object>();
                var enumValues = Enum.GetValues(enumType);
                
                foreach (var enumVal in enumValues)
                {
                    var numericValue = System.Convert.ToInt64(enumVal);
                    if (numericValue != 0 && enumValue.HasFlag((Enum)enumVal))
                    {
                        collection.Add(enumVal);
                    }
                }
                
                return collection;
            }
        }
        
        return new ObservableCollection<object>();
    }
    
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is ObservableCollection<object> collection && collection.Count > 0)
        {
            var firstItem = collection.FirstOrDefault();
            if (firstItem != null)
            {
                var enumType = firstItem.GetType();
                if (enumType.IsEnum && enumType.GetCustomAttributes(typeof(FlagsAttribute), false).Length > 0)
                {
                    // 将集合转换为Flag枚举
                    long result = 0;
                    foreach (var item in collection)
                    {
                        if (item != null)
                        {
                            result |= System.Convert.ToInt64(item);
                        }
                    }
                    
                    return Enum.ToObject(enumType, result);
                }
            }
        }
        
        // 返回默认值（通常是None）
        if (targetType.IsEnum)
        {
            return Enum.ToObject(targetType, 0);
        }
        
        return null;
    }
}


/// <summary>
/// 通用的Flag枚举到描述文本转换器
/// 支持任何带有[Flags]特性的枚举类型
/// </summary>
public class EnumFlagToDescriptionConverter : IValueConverter
{
    public static readonly EnumFlagToDescriptionConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is Enum enumValue)
        {
            // 检查是否为Flag枚举
            var enumType = enumValue.GetType();
            if (enumType.GetCustomAttributes(typeof(FlagsAttribute), false).Length > 0)
            {
                // Flag枚举处理：直接处理描述逻辑，不依赖扩展方法
                if (System.Convert.ToInt64(enumValue) == 0)
                    return "无";

                var descriptions = new List<string>();
                var enumValues = Enum.GetValues(enumType);

                foreach (var enumVal in enumValues)
                {
                    var numericValue = System.Convert.ToInt64(enumVal);
                    if (numericValue != 0 && enumValue.HasFlag((Enum)enumVal))
                    {
                        var field = enumType.GetField(enumVal.ToString()!);
                        var attr = field?.GetCustomAttributes(typeof(DescriptionAttribute), false).FirstOrDefault() as DescriptionAttribute;
                        var description = attr?.Description ?? enumVal.ToString()!;
                        descriptions.Add(description);
                    }
                }

                return descriptions.Count > 0 ? string.Join(", ", descriptions) : "无";
            }
            else
            {
                // 普通枚举，获取单个描述
                var field = enumType.GetField(enumValue.ToString());
                var attr = field?.GetCustomAttributes(typeof(DescriptionAttribute), false).FirstOrDefault() as DescriptionAttribute;
                return attr?.Description ?? enumValue.ToString();
            }
        }
        return "";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException("EnumFlagConverter 仅支持单向转换（枚举→文本）");
}