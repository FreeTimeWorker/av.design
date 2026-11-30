using System;
using System.Collections.Generic;
using System.Linq;

namespace Av.Form.Models;

/// <summary>
/// 表单验证结果模型
/// </summary>
public class ValidationResult
{
    /// <summary>
    /// 验证是否通过
    /// </summary>
    public bool IsValid { get; set; } = true;

    /// <summary>
    /// 验证错误列表
    /// </summary>
    public List<ValidationError> Errors { get; set; } = new();

    /// <summary>
    /// 验证开始时间
    /// </summary>
    public DateTime ValidationTime { get; set; } = DateTime.Now;

    /// <summary>
    /// 验证耗时(毫秒)
    /// </summary>
    public double ElapsedMilliseconds { get; set; }

    /// <summary>
    /// 参与验证的FormItem数量
    /// </summary>
    public int ValidatedItemsCount { get; set; }

    /// <summary>
    /// 获取第一个错误消息
    /// </summary>
    public string? FirstErrorMessage => Errors.Count > 0 ? Errors[0].ErrorMessage : null;

    /// <summary>
    /// 获取指定字段的错误消息
    /// </summary>
    public string? GetErrorMessage(string fieldName)
    {
        return Errors.FirstOrDefault(e => e.FieldName == fieldName)?.ErrorMessage;
    }

    /// <summary>
    /// 检查指定字段是否有错误
    /// </summary>
    public bool HasError(string fieldName)
    {
        return Errors.Any(e => e.FieldName == fieldName);
    }
}

/// <summary>
/// 验证错误模型
/// </summary>
public class ValidationError
{
    /// <summary>
    /// 字段名称
    /// </summary>
    public string FieldName { get; set; } = string.Empty;

    /// <summary>
    /// 错误消息
    /// </summary>
    public string? ErrorMessage { get; set; } = string.Empty;

    /// <summary>
    /// 字段值
    /// </summary>
    public object? FieldValue { get; set; }

    /// <summary>
    /// 错误码（可选）
    /// </summary>
    public string? ErrorCode { get; set; }

    /// <summary>
    /// 错误发生时间
    /// </summary>
    public DateTime ErrorTime { get; set; } = DateTime.Now;

    /// <inheritdoc/>
    public override string ToString()
    {
        return $"{FieldName}: {ErrorMessage}";
    }
}

/// <summary>
/// 响应式配置模型
/// </summary>
public class ResponsiveConfig
{
    /// <summary>
    /// 响应式断点配置字典
    /// Key: 断点名称 (XS, SM, MD, LG, XL)
    /// Value: 列数
    /// </summary>
    public Dictionary<string, int> BreakpointColumns { get; set; } = new();

    /// <summary>
    /// 默认列数（当没有匹配的断点时使用）
    /// </summary>
    public int DefaultColumns { get; set; } = 1;

    /// <summary>
    /// 根据断点获取列数
    /// 使用更灵活的断点降级策略
    /// </summary>
    public int GetColumnsForBreakpoint(string breakpoint)
    {
        // 首先检查是否有该断点的直接配置
        if (BreakpointColumns.TryGetValue(breakpoint, out var columns))
        {
            return columns;
        }

        // 如果没有直接配置，使用降级策略：选择最接近且小于等于当前断点的配置
        var breakpointOrder = new[] { "XL", "LG", "MD", "SM", "XS" };
        var currentIndex = Array.IndexOf(breakpointOrder, breakpoint);
        
        if (currentIndex >= 0)
        {
            // 从当前断点开始，向下查找有配置的断点
            for (int i = currentIndex; i < breakpointOrder.Length; i++)
            {
                if (BreakpointColumns.TryGetValue(breakpointOrder[i], out var fallbackColumns))
                {
                    return fallbackColumns;
                }
            }
        }

        // 如果都没有找到，返回默认列数
        return DefaultColumns;
    }

    /// <summary>
    /// 解析响应式配置字符串
    /// 格式: "XS=1,SM=2,MD=3,LG=4,XL=6"
    /// </summary>
    public static ResponsiveConfig Parse(string configString)
    {
        var config = new ResponsiveConfig();
        
        if (string.IsNullOrWhiteSpace(configString))
            return config;

        var parts = configString.Split(',', StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts)
        {
            var keyValue = part.Split('=', StringSplitOptions.RemoveEmptyEntries);
            if (keyValue.Length == 2 && 
                !string.IsNullOrWhiteSpace(keyValue[0]) && 
                int.TryParse(keyValue[1].Trim(), out var columns))
            {
                config.BreakpointColumns[keyValue[0].Trim().ToUpperInvariant()] = Math.Max(1, columns);
            }
        }

        return config;
    }
}