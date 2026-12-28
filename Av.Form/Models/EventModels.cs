using System;
using Av.Form.Enums;

namespace Av.Form.Models;

/// <summary>
/// 布局变化事件参数
/// </summary>
public class LayoutChangedEventArgs : EventArgs
{
    /// <summary>
    /// 旧列数
    /// </summary>
    public int OldColumns { get; }

    /// <summary>
    /// 新列数
    /// </summary>
    public int NewColumns { get; }

    /// <summary>
    /// 旧断点
    /// </summary>
    public ResponsiveBreakpoint OldBreakpoint { get; }

    /// <summary>
    /// 新断点
    /// </summary>
    public ResponsiveBreakpoint NewBreakpoint { get; }

    /// <summary>
    /// 当前窗口宽度
    /// </summary>
    public double WindowWidth { get; }

    /// <summary>
    /// 布局变化时间
    /// </summary>
    public DateTime ChangeTime { get; }

    /// <summary>Initializes a new instance with the specified layout change details.</summary>
    public LayoutChangedEventArgs(int oldColumns, int newColumns, 
        ResponsiveBreakpoint oldBreakpoint, ResponsiveBreakpoint newBreakpoint, 
        double windowWidth)
    {
        OldColumns = oldColumns;
        NewColumns = newColumns;
        OldBreakpoint = oldBreakpoint;
        NewBreakpoint = newBreakpoint;
        WindowWidth = windowWidth;
        ChangeTime = DateTime.Now;
    }

    /// <summary>
    /// 简化构造函数（只有列数变化）
    /// </summary>
    public LayoutChangedEventArgs(int oldColumns, int newColumns)
        : this(oldColumns, newColumns, ResponsiveBreakpoint.MD, ResponsiveBreakpoint.MD, 0)
    {
    }
}

/// <summary>
/// 验证完成事件参数
/// </summary>
public class ValidationCompletedEventArgs : EventArgs
{
    /// <summary>
    /// 验证结果
    /// </summary>
    public ValidationResult Result { get; }

    /// <summary>
    /// 验证完成时间
    /// </summary>
    public DateTime CompletedTime { get; }

    /// <summary>
    /// 是否为异步验证
    /// </summary>
    public bool IsAsyncValidation { get; }

    /// <summary>Initializes a new instance with the specified validation result.</summary>
    public ValidationCompletedEventArgs(ValidationResult result, bool isAsyncValidation = false)
    {
        Result = result;
        IsAsyncValidation = isAsyncValidation;
        CompletedTime = DateTime.Now;
    }
}

/// <summary>
/// 断点配置模型
/// </summary>
public class BreakpointConfig
{
    /// <summary>
    /// 断点名称
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 最小宽度 (px)
    /// </summary>
    public double MinWidth { get; set; }

    /// <summary>
    /// 最大宽度 (px)，null表示无上限
    /// </summary>
    public double? MaxWidth { get; set; }

    /// <summary>
    /// 该断点下的默认列数
    /// </summary>
    public int DefaultColumns { get; set; } = 1;

    /// <summary>
    /// 检查给定宽度是否匹配此断点
    /// </summary>
    public bool Matches(double width)
    {
        return width >= MinWidth && (MaxWidth == null || width < MaxWidth);
    }
}

/// <summary>
/// FormItem位置信息
/// </summary>
public class FormItemPosition
{
    /// <summary>
    /// 网格行索引
    /// </summary>
    public int Row { get; set; }

    /// <summary>
    /// 网格列索引
    /// </summary>
    public int Column { get; set; }

    /// <summary>
    /// 跨越的列数
    /// </summary>
    public int ColumnSpan { get; set; } = 1;

    /// <summary>
    /// 跨越的行数
    /// </summary>
    public int RowSpan { get; set; } = 1;

    /// <summary>
    /// FormItem实例的弱引用
    /// </summary>
    public WeakReference? FormItemRef { get; set; }

    /// <inheritdoc/>
    public override string ToString()
    {
        return $"Row:{Row}, Col:{Column}, ColSpan:{ColumnSpan}, RowSpan:{RowSpan}";
    }
}