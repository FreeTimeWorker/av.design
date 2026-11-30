using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using Avalonia.Data.Converters;

namespace Av.Select;

// Select 控件的值转换器

#region Value Converters

/// <summary>
/// Select显示文本转换器 - 支持MultiBinding
/// </summary>
public class SelectDisplayTextConverter : IMultiValueConverter
{
    /// <summary>共享实例（单例）：模板绑定复用同一个转换器，避免每次绑定新建对象。</summary>
    public static readonly SelectDisplayTextConverter Instance = new();

    /// <summary>把值转成显示文本。<para><c>values[0]</c> = 源对象；<c>values[1]</c>（或 <c>parameter</c>）= 显示成员名；
    /// <c>values[2]</c> = 自定义显示函数（可选，<c>Func&lt;object?, string?&gt;</c>，优先于成员名）。
    /// 都未指定、或取属性失败时，回退为 <c>ToString()</c>。</para></summary>
    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values == null || values.Count == 0 || values[0] == null)
            return "";

        var value = values[0]!;
        var displayMember = values.Count > 1 ? values[1] as string : parameter as string;

        // 自定义显示函数优先（与 Select.GetDisplayText 同一优先级口径：返回 null/空串视为"未处理"）
        if (values.Count > 2 && values[2] is Func<object?, string?> formatter)
        {
            try
            {
                var formatted = formatter(value);
                if (!string.IsNullOrEmpty(formatted)) return formatted;
            }
            catch
            {
                // formatter 异常回退默认链
            }
        }

        if (!string.IsNullOrEmpty(displayMember))
        {
            try
            {
                var property = value.GetType().GetProperty(displayMember);
                return property?.GetValue(value)?.ToString() ?? "";
            }
            catch
            {
                return value.ToString() ?? "";
            }
        }

        return value.ToString() ?? "";
    }
}

/// <summary>
/// Select项目选中状态转换器 - 仅用于旧模板（多选）
/// </summary>
public class SelectItemIsSelectedConverter : IMultiValueConverter
{
    /// <summary>共享实例（单例）：模板绑定复用同一个转换器。</summary>
    public static readonly SelectItemIsSelectedConverter Instance = new();

    /// <summary>判断下拉项是否处于选中态（旧模板，仅多选）。
    /// <para><c>values[0]</c> = 选中项集合，<c>values[1]</c> = 当前项；集合为空或项为空时返回 <c>false</c>。</para></summary>
    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values == null || values.Count < 2 || values[1] == null) 
            return false;

        var selectedItems = values[0] as IEnumerable;
        var currentItem = values[1];

        if (selectedItems == null || currentItem == null) 
            return false;

        return selectedItems.Cast<object>().Contains(currentItem);
    }
}

/// <summary>
/// 新版：同时支持单选与多选的 IsSelected 计算
/// values: [ IsMultiSelect(bool), SelectedItems(IEnumerable), SelectedItem(object), CurrentItem(object) ]
/// </summary>
public class SelectItemIsSelectedAdvancedConverter : IMultiValueConverter
{
    /// <summary>共享实例（单例）：模板绑定复用同一个转换器。</summary>
    public static readonly SelectItemIsSelectedAdvancedConverter Instance = new();

    /// <summary>判断下拉项是否处于选中态（当前模板，单选/多选通用）。
    /// <para><c>values[0]</c> = IsMultiSelect、<c>values[1]</c> = SelectedItems、<c>values[2]</c> = SelectedItem、<c>values[3]</c> = 当前项。
    /// 多选按集合包含判断，单选按相等判断；参数不足或当前项为空时返回 <c>false</c>。</para></summary>
    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values == null || values.Count < 4)
            return false;

        var isMulti = values[0] is bool b && b;
        var selectedItems = values[1] as IEnumerable;
        var selectedItem = values[2];
        var currentItem = values[3];

        if (currentItem == null)
            return false;

        if (isMulti)
        {
            return selectedItems != null && selectedItems.Cast<object>().Contains(currentItem);
        }
        else
        {
            return selectedItem != null && Equals(selectedItem, currentItem);
        }
    }
}
#endregion