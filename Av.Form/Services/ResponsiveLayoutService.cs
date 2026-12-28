using System;
using System.Collections.Generic;
using System.Linq;
using Av.Form.Enums;
using Av.Form.Models;

namespace Av.Form.Services;

/// <summary>
/// 响应式布局服务
/// 负责断点检测和布局计算
/// </summary>
public class ResponsiveLayoutService
{
    #region 静态断点配置

    /// <summary>
    /// 默认断点配置
    /// 基于常见的Web响应式设计标准
    /// </summary>
    public static readonly Dictionary<ResponsiveBreakpoint, double> DefaultBreakpoints = new()
    {
        { ResponsiveBreakpoint.XS, 0 },     // 0px+    - 手机竖屏
        { ResponsiveBreakpoint.SM, 576 },   // 576px+  - 手机横屏/小平板
        { ResponsiveBreakpoint.MD, 768 },   // 768px+  - 平板
        { ResponsiveBreakpoint.LG, 992 },   // 992px+  - 小屏桌面
        { ResponsiveBreakpoint.XL, 1200 }   // 1200px+ - 大屏桌面
    };

    /// <summary>
    /// 断点名称映射
    /// </summary>
    public static readonly Dictionary<string, ResponsiveBreakpoint> BreakpointNameMapping = new()
    {
        { "XS", ResponsiveBreakpoint.XS },
        { "SM", ResponsiveBreakpoint.SM },
        { "MD", ResponsiveBreakpoint.MD },
        { "LG", ResponsiveBreakpoint.LG },
        { "XL", ResponsiveBreakpoint.XL }
    };

    #endregion

    #region 字段

    private readonly Dictionary<ResponsiveBreakpoint, double> _customBreakpoints;
    private ResponsiveBreakpoint _currentBreakpoint = ResponsiveBreakpoint.MD;
    private double _lastWidth = 0;

    #endregion

    #region 构造函数

    /// <summary>
    /// 使用默认断点配置创建实例
    /// </summary>
    public ResponsiveLayoutService() : this(DefaultBreakpoints)
    {
    }

    /// <summary>
    /// 使用自定义断点配置创建实例
    /// </summary>
    public ResponsiveLayoutService(Dictionary<ResponsiveBreakpoint, double> customBreakpoints)
    {
        _customBreakpoints = customBreakpoints ?? DefaultBreakpoints;
    }

    #endregion

    #region 属性

    /// <summary>
    /// 当前断点
    /// </summary>
    public ResponsiveBreakpoint CurrentBreakpoint => _currentBreakpoint;

    /// <summary>
    /// 上次计算的宽度
    /// </summary>
    public double LastWidth => _lastWidth;

    #endregion

    #region 公共方法

    /// <summary>
    /// 根据宽度确定当前断点
    /// </summary>
    public ResponsiveBreakpoint DetermineBreakpoint(double width)
    {
        _lastWidth = width;

        // 从大到小检查断点
        var sortedBreakpoints = _customBreakpoints
            .OrderByDescending(bp => bp.Value)
            .ToList();

        foreach (var breakpoint in sortedBreakpoints)
        {
            if (width >= breakpoint.Value)
            {
                _currentBreakpoint = breakpoint.Key;
                return breakpoint.Key;
            }
        }

        // 如果都不匹配，返回最小的断点
        _currentBreakpoint = ResponsiveBreakpoint.XS;
        return ResponsiveBreakpoint.XS;
    }

    /// <summary>
    /// 检查断点是否发生变化
    /// </summary>
    public bool HasBreakpointChanged(double width)
    {
        // 先记录旧断点：DetermineBreakpoint 内部会更新 _currentBreakpoint，先比较则恒为 false
        var previous = _currentBreakpoint;
        var newBreakpoint = DetermineBreakpoint(width);
        return newBreakpoint != previous;
    }

    /// <summary>
    /// 解析响应式列数配置字符串
    /// 格式: "XS=1,SM=2,MD=3,LG=4,XL=6"
    /// </summary>
    public ResponsiveConfig ParseResponsiveColumns(string? configString)
    {
        return ResponsiveConfig.Parse(configString ?? string.Empty);
    }

    /// <summary>
    /// 根据断点和响应式配置计算列数
    /// </summary>
    public int CalculateColumns(ResponsiveBreakpoint breakpoint, ResponsiveConfig config)
    {
        var breakpointName = breakpoint.ToString();
        return config.GetColumnsForBreakpoint(breakpointName);
    }

    /// <summary>
    /// 根据宽度和响应式配置计算列数
    /// </summary>
    public int CalculateColumns(double width, ResponsiveConfig config)
    {
        var breakpoint = DetermineBreakpoint(width);
        return CalculateColumns(breakpoint, config);
    }

    /// <summary>
    /// 获取断点的显示名称
    /// </summary>
    public string GetBreakpointDisplayName(ResponsiveBreakpoint breakpoint)
    {
        return breakpoint switch
        {
            ResponsiveBreakpoint.XS => "超小屏",
            ResponsiveBreakpoint.SM => "小屏",
            ResponsiveBreakpoint.MD => "中屏",
            ResponsiveBreakpoint.LG => "大屏",
            ResponsiveBreakpoint.XL => "超大屏",
            _ => breakpoint.ToString()
        };
    }

    /// <summary>
    /// 获取断点的宽度范围描述
    /// </summary>
    public string GetBreakpointRange(ResponsiveBreakpoint breakpoint)
    {
        if (!_customBreakpoints.TryGetValue(breakpoint, out var minWidth))
            return "未知";

        // 查找下一个断点作为最大宽度
        var nextBreakpoint = GetNextBreakpoint(breakpoint);
        if (nextBreakpoint != null && _customBreakpoints.TryGetValue(nextBreakpoint.Value, out var maxWidth))
        {
            return $"{minWidth}px - {maxWidth - 1}px";
        }

        return $"{minWidth}px+";
    }

    #endregion

    #region 私有方法

    /// <summary>
    /// 获取下一个断点
    /// </summary>
    private ResponsiveBreakpoint? GetNextBreakpoint(ResponsiveBreakpoint currentBreakpoint)
    {
        var currentValue = _customBreakpoints[currentBreakpoint];
        var nextBreakpoint = _customBreakpoints
            .Where(bp => bp.Value > currentValue)
            .OrderBy(bp => bp.Value)
            .FirstOrDefault();

        return nextBreakpoint.Key == default ? null : nextBreakpoint.Key;
    }

    #endregion

    #region 静态工具方法

    /// <summary>
    /// 创建默认的响应式配置
    /// </summary>
    public static ResponsiveConfig CreateDefaultResponsiveConfig()
    {
        return ResponsiveConfig.Parse("XS=1,SM=2,MD=3,LG=4,XL=6");
    }

    /// <summary>
    /// 从断点名称解析断点枚举
    /// </summary>
    public static ResponsiveBreakpoint? ParseBreakpointName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return null;

        return BreakpointNameMapping.TryGetValue(name.ToUpperInvariant(), out var breakpoint)
            ? breakpoint
            : null;
    }

    /// <summary>
    /// 检查断点是否为移动设备断点
    /// </summary>
    public static bool IsMobileBreakpoint(ResponsiveBreakpoint breakpoint)
    {
        return breakpoint is ResponsiveBreakpoint.XS or ResponsiveBreakpoint.SM;
    }

    /// <summary>
    /// 检查断点是否为桌面设备断点
    /// </summary>
    public static bool IsDesktopBreakpoint(ResponsiveBreakpoint breakpoint)
    {
        return breakpoint is ResponsiveBreakpoint.LG or ResponsiveBreakpoint.XL;
    }

    #endregion
}