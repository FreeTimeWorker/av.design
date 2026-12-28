using Avalonia;
using Avalonia.Controls;

namespace Av.Form.Extensions;

/// <summary>
/// FormItem网格扩展附加属性
/// 用于支持FormItem的跨行跨列功能
/// </summary>
public static class FormItemGridExtensions
{
    /// <summary>
    /// FormItem占用的列数附加属性
    /// </summary>
    public static readonly AttachedProperty<int> ColumnSpanProperty =
        AvaloniaProperty.RegisterAttached<Control, int>(
            "ColumnSpan", typeof(FormItemGridExtensions), 1, validate: ValidateSpan);

    /// <summary>
    /// FormItem占用的行数附加属性
    /// </summary>
    public static readonly AttachedProperty<int> RowSpanProperty =
        AvaloniaProperty.RegisterAttached<Control, int>(
            "RowSpan", typeof(FormItemGridExtensions), 1, validate: ValidateSpan);

    /// <summary>
    /// FormItem在网格中的列索引附加属性（通常由NewForm内部设置）
    /// </summary>
    public static readonly AttachedProperty<int> ColumnProperty =
        AvaloniaProperty.RegisterAttached<Control, int>(
            "Column", typeof(FormItemGridExtensions), 0, validate: ValidatePosition);

    /// <summary>
    /// FormItem在网格中的行索引附加属性（通常由NewForm内部设置）
    /// </summary>
    public static readonly AttachedProperty<int> RowProperty =
        AvaloniaProperty.RegisterAttached<Control, int>(
            "Row", typeof(FormItemGridExtensions), 0, validate: ValidatePosition);

    #region 获取器方法

    /// <summary>
    /// 获取FormItem的列跨度
    /// </summary>
    public static int GetColumnSpan(Control element)
    {
        return element.GetValue(ColumnSpanProperty);
    }

    /// <summary>
    /// 设置FormItem的列跨度
    /// </summary>
    public static void SetColumnSpan(Control element, int value)
    {
        element.SetValue(ColumnSpanProperty, value);
    }

    /// <summary>
    /// 获取FormItem的行跨度
    /// </summary>
    public static int GetRowSpan(Control element)
    {
        return element.GetValue(RowSpanProperty);
    }

    /// <summary>
    /// 设置FormItem的行跨度
    /// </summary>
    public static void SetRowSpan(Control element, int value)
    {
        element.SetValue(RowSpanProperty, value);
    }

    /// <summary>
    /// 获取FormItem的列索引
    /// </summary>
    public static int GetColumn(Control element)
    {
        return element.GetValue(ColumnProperty);
    }

    /// <summary>
    /// 设置FormItem的列索引
    /// </summary>
    public static void SetColumn(Control element, int value)
    {
        element.SetValue(ColumnProperty, value);
    }

    /// <summary>
    /// 获取FormItem的行索引
    /// </summary>
    public static int GetRow(Control element)
    {
        return element.GetValue(RowProperty);
    }

    /// <summary>
    /// 设置FormItem的行索引
    /// </summary>
    public static void SetRow(Control element, int value)
    {
        element.SetValue(RowProperty, value);
    }

    #endregion

    #region 验证方法

    /// <summary>
    /// 验证跨度值（列跨度和行跨度）
    /// </summary>
    private static bool ValidateSpan(int span)
    {
        return span >= 1 && span <= 24; // 限制最大跨度为24列（参考Bootstrap网格系统）
    }

    /// <summary>
    /// 验证位置值（行索引和列索引）
    /// </summary>
    private static bool ValidatePosition(int position)
    {
        return position >= 0; // 位置不能为负数
    }

    #endregion

    #region 实用方法

    /// <summary>
    /// 检查FormItem是否有跨列设置
    /// </summary>
    public static bool HasColumnSpan(Control element)
    {
        return GetColumnSpan(element) > 1;
    }

    /// <summary>
    /// 检查FormItem是否有跨行设置
    /// </summary>
    public static bool HasRowSpan(Control element)
    {
        return GetRowSpan(element) > 1;
    }

    /// <summary>
    /// 重置FormItem的网格属性为默认值
    /// </summary>
    public static void ResetGridProperties(Control element)
    {
        SetColumnSpan(element, 1);
        SetRowSpan(element, 1);
        SetColumn(element, 0);
        SetRow(element, 0);
    }

    /// <summary>
    /// 复制网格属性从一个控件到另一个控件
    /// </summary>
    public static void CopyGridProperties(Control source, Control target)
    {
        SetColumnSpan(target, GetColumnSpan(source));
        SetRowSpan(target, GetRowSpan(source));
        SetColumn(target, GetColumn(source));
        SetRow(target, GetRow(source));
    }

    #endregion
}