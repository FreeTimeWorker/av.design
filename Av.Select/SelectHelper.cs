using Avalonia.Media;

namespace Av.Select;

/// <summary>
/// Select 控件的样式辅助类
/// </summary>
public static class SelectHelper
{
    /// <summary>
    /// 应用默认项样式
    /// </summary>
    /// <param name="select">Select控件实例</param>
    public static void ApplyDefaultItemStyle(Select select)
    {
        // 这个方法现在主要用于确保控件使用默认样式
        // 实际的样式由 Generic.axaml 中的 DynamicResource 提供
        
        // 可以在此处重置任何自定义样式到默认值
        select.ItemHeight = 32.0;
        select.ItemFontSize = 14.0;
        select.ItemPadding = new Avalonia.Thickness(12, 6);
        select.ItemMargin = new Avalonia.Thickness(0, 1);
        select.ItemBackground = Brushes.Transparent;
        select.ItemSeparatorThickness = 1.0;
    }

    /// <summary>
    /// 应用紧凑项样式
    /// </summary>
    /// <param name="select">Select控件实例</param>
    public static void ApplyCompactItemStyle(Select select)
    {
        select.ItemHeight = 24.0;
        select.ItemFontSize = 12.0;
        select.ItemPadding = new Avalonia.Thickness(8, 4);
        select.ItemMargin = new Avalonia.Thickness(0, 0);
        select.ItemBackground = Brushes.Transparent;
        select.ItemSeparatorThickness = 0.5;
    }

    /// <summary>
    /// 应用宽松项样式
    /// </summary>
    /// <param name="select">Select控件实例</param>
    public static void ApplySpacedItemStyle(Select select)
    {
        select.ItemHeight = 40.0;
        select.ItemFontSize = 16.0;
        select.ItemPadding = new Avalonia.Thickness(16, 8);
        select.ItemMargin = new Avalonia.Thickness(0, 2);
        select.ItemBackground = Brushes.Transparent;
        select.ItemSeparatorThickness = 1.5;
    }

    /// <summary>
    /// 应用大字体样式
    /// </summary>
    /// <param name="select">Select控件实例</param>
    public static void ApplyLargeItemStyle(Select select)
    {
        select.ItemHeight = 48.0;
        select.ItemFontSize = 18.0;
        select.ItemPadding = new Avalonia.Thickness(20, 10);
        select.ItemMargin = new Avalonia.Thickness(0, 3);
        select.ItemBackground = Brushes.Transparent;
        select.ItemSeparatorThickness = 2.0;
    }

    /// <summary>
    /// 应用自定义颜色主题
    /// </summary>
    /// <param name="select">Select控件实例</param>
    /// <param name="hoverBrush">悬停背景色</param>
    /// <param name="foregroundBrush">前景色</param>
    public static void ApplyCustomColorTheme(Select select, IBrush? hoverBrush = null, IBrush? foregroundBrush = null)
    {
        if (hoverBrush != null)
        {
            select.ItemHoverBackground = hoverBrush;
        }
        
        if (foregroundBrush != null)
        {
            select.ItemForeground = foregroundBrush;
        }
    }

    /// <summary>
    /// 重置样式到默认值
    /// </summary>
    /// <param name="select">Select控件实例</param>
    public static void ResetToDefaultStyle(Select select)
    {
        // 清除所有自定义样式设置，让控件使用主题样式
        select.ClearValue(Select.ItemHeightProperty);
        select.ClearValue(Select.ItemFontSizeProperty);
        select.ClearValue(Select.ItemPaddingProperty);
        select.ClearValue(Select.ItemMarginProperty);
        select.ClearValue(Select.ItemBackgroundProperty);
        select.ClearValue(Select.ItemHoverBackgroundProperty);
        select.ClearValue(Select.ItemForegroundProperty);
        select.ClearValue(Select.ItemSeparatorBrushProperty);
        select.ClearValue(Select.ItemSeparatorThicknessProperty);
    }
}