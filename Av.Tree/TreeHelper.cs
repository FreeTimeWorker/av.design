using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Av.Tree;

/// <summary>
/// Tree 控件的样式辅助类
/// </summary>
public static class TreeHelper
{
    /// <summary>
    /// 应用默认样式
    /// </summary>
    /// <param name="tree">Tree控件实例</param>
    public static void ApplyDefaultStyle(Tree tree)
    {
        // 重置样式到默认值，让控件使用主题样式
        tree.ClearValue(Tree.HeaderFontSizeProperty);
        tree.ClearValue(Tree.HeaderFontWeightProperty);
        tree.ClearValue(Tree.HeaderBackgroundProperty);
        tree.ClearValue(Tree.HeaderForegroundProperty);
        tree.ClearValue(Tree.BodyFontSizeProperty);
        tree.ClearValue(Tree.BodyBackgroundProperty);
        tree.ClearValue(Tree.BodyForegroundProperty);
        tree.ClearValue(Tree.BodyRowHeightProperty);
        tree.ClearValue(Tree.HeaderRowHeightProperty);
    }

    /// <summary>
    /// 应用紧凑样式
    /// </summary>
    /// <param name="tree">Tree控件实例</param>
    public static void ApplyCompactStyle(Tree tree)
    {
        tree.HeaderRowHeight = new GridLength(32, GridUnitType.Pixel);
        tree.BodyRowHeight = new GridLength(28, GridUnitType.Pixel);
        tree.HeaderFontSize = 12.0;
        tree.BodyFontSize = 12.0;
        tree.IndentWidth = 16.0;
        tree.TreeIconSize = 12.0;
    }

    /// <summary>
    /// 应用宽松样式
    /// </summary>
    /// <param name="tree">Tree控件实例</param>
    public static void ApplySpacedStyle(Tree tree)
    {
        tree.HeaderRowHeight = new GridLength(48, GridUnitType.Pixel);
        tree.BodyRowHeight = new GridLength(44, GridUnitType.Pixel);
        tree.HeaderFontSize = 16.0;
        tree.BodyFontSize = 16.0;
        tree.IndentWidth = 24.0;
        tree.TreeIconSize = 20.0;
    }

    /// <summary>
    /// 应用大字体样式
    /// </summary>
    /// <param name="tree">Tree控件实例</param>
    public static void ApplyLargeStyle(Tree tree)
    {
        tree.HeaderRowHeight = new GridLength(56, GridUnitType.Pixel);
        tree.BodyRowHeight = new GridLength(52, GridUnitType.Pixel);
        tree.HeaderFontSize = 18.0;
        tree.BodyFontSize = 18.0;
        tree.HeaderFontWeight = FontWeight.Bold;
        tree.BodyFontWeight = FontWeight.Medium;
        tree.IndentWidth = 28.0;
        tree.TreeIconSize = 24.0;
    }

    /// <summary>
    /// 应用自定义颜色主题
    /// </summary>
    /// <param name="tree">Tree控件实例</param>
    /// <param name="headerBackground">表头背景色</param>
    /// <param name="bodyBackground">表体背景色</param>
    /// <param name="selectedRowBackground">选中行背景色</param>
    /// <param name="foreground">前景色</param>
    public static void ApplyCustomColorTheme(Tree tree, 
        IBrush? headerBackground = null, 
        IBrush? bodyBackground = null, 
        IBrush? selectedRowBackground = null,
        IBrush? foreground = null)
    {
        if (headerBackground != null)
        {
            tree.HeaderBackground = headerBackground;
        }

        if (bodyBackground != null)
        {
            tree.BodyBackground = bodyBackground;
        }

        if (selectedRowBackground != null)
        {
            tree.SelectedRowBackground = selectedRowBackground;
        }

        if (foreground != null)
        {
            tree.HeaderForeground = foreground;
            tree.BodyForeground = foreground;
        }
    }

    /// <summary>
    /// 配置树形选择模式 - 独立选择
    /// </summary>
    /// <param name="tree">Tree控件实例</param>
    /// <param name="isMultiple">是否多选</param>
    public static void ConfigureIndependentSelection(Tree tree, bool isMultiple = true)
    {
        tree.SelectionMode = TreeSelectionMode.Independent;
        tree.IsMultiple = isMultiple;
    }

    /// <summary>
    /// 配置树形选择模式 - 级联选择
    /// </summary>
    /// <param name="tree">Tree控件实例</param>
    /// <param name="isMultiple">是否多选</param>
    public static void ConfigureCascadingSelection(Tree tree, bool isMultiple = true)
    {
        tree.SelectionMode = TreeSelectionMode.Cascading;
        tree.IsMultiple = isMultiple;
    }

    /// <summary>
    /// 配置树形选择模式 - 限制选择（最大数量）
    /// </summary>
    /// <param name="tree">Tree控件实例</param>
    /// <param name="maxCount">最大选择数量</param>
    public static void ConfigureMaxCountConstraint(Tree tree, int maxCount = 3)
    {
        tree.SelectionMode = TreeSelectionMode.Constrained;
        tree.ConstrainedSelectionType = ConstrainedSelectionType.MaxCount;
        tree.MaxSelectionCount = maxCount;
        tree.IsMultiple = true;
    }

    /// <summary>
    /// 配置树形选择模式 - 仅叶子节点
    /// </summary>
    /// <param name="tree">Tree控件实例</param>
    public static void ConfigureLeafNodesOnlyConstraint(Tree tree)
    {
        tree.SelectionMode = TreeSelectionMode.Constrained;
        tree.ConstrainedSelectionType = ConstrainedSelectionType.LeafNodesOnly;
        tree.IsMultiple = true;
    }

    /// <summary>
    /// 配置树形选择模式 - 特定层级
    /// </summary>
    /// <param name="tree">Tree控件实例</param>
    /// <param name="level">指定层级</param>
    public static void ConfigureSpecificLevelConstraint(Tree tree, int level = 1)
    {
        tree.SelectionMode = TreeSelectionMode.Constrained;
        tree.ConstrainedSelectionType = ConstrainedSelectionType.SpecificLevel;
        tree.SelectableSpecificLevel = level;
        tree.IsMultiple = true;
    }

    /// <summary>
    /// 配置单选模式
    /// </summary>
    /// <param name="tree">Tree控件实例</param>
    public static void ConfigureSingleSelection(Tree tree)
    {
        tree.IsMultiple = false;
        tree.SelectionMode = TreeSelectionMode.Constrained;
        tree.ConstrainedSelectionType = ConstrainedSelectionType.MaxCount;
        tree.MaxSelectionCount = 1;
    }

    /// <summary>
    /// 应用深色主题样式
    /// </summary>
    /// <param name="tree">Tree控件实例</param>
    public static void ApplyDarkTheme(Tree tree)
    {
        // 注意：这里提供的是后备颜色，实际应该使用DynamicResource
        // 主要用于演示，真正的主题切换应该通过应用级别的主题系统
        var darkBackground = new SolidColorBrush(Color.FromRgb(45, 45, 48));
        var darkForeground = new SolidColorBrush(Color.FromRgb(240, 240, 240));
        var darkHeaderBackground = new SolidColorBrush(Color.FromRgb(37, 37, 38));
        var darkSelectedBackground = new SolidColorBrush(Color.FromRgb(0, 122, 204));

        ApplyCustomColorTheme(tree, darkHeaderBackground, darkBackground, darkSelectedBackground, darkForeground);
    }

    /// <summary>
    /// 应用浅色主题样式
    /// </summary>
    /// <param name="tree">Tree控件实例</param>
    public static void ApplyLightTheme(Tree tree)
    {
        // 注意：这里提供的是后备颜色，实际应该使用DynamicResource
        // 主要用于演示，真正的主题切换应该通过应用级别的主题系统
        var lightBackground = new SolidColorBrush(Color.FromRgb(255, 255, 255));
        var lightForeground = new SolidColorBrush(Color.FromRgb(0, 0, 0));
        var lightHeaderBackground = new SolidColorBrush(Color.FromRgb(248, 248, 248));
        var lightSelectedBackground = new SolidColorBrush(Color.FromRgb(173, 214, 255));

        ApplyCustomColorTheme(tree, lightHeaderBackground, lightBackground, lightSelectedBackground, lightForeground);
    }

    /// <summary>
    /// 重置样式到默认值
    /// </summary>
    /// <param name="tree">Tree控件实例</param>
    public static void ResetToDefaultStyle(Tree tree)
    {
        // 清除所有自定义样式设置，让控件使用主题样式
        tree.ClearValue(Tree.HeaderRowHeightProperty);
        tree.ClearValue(Tree.BodyRowHeightProperty);
        tree.ClearValue(Tree.HeaderFontSizeProperty);
        tree.ClearValue(Tree.HeaderFontWeightProperty);
        tree.ClearValue(Tree.HeaderBackgroundProperty);
        tree.ClearValue(Tree.HeaderForegroundProperty);
        tree.ClearValue(Tree.BodyFontSizeProperty);
        tree.ClearValue(Tree.BodyFontWeightProperty);
        tree.ClearValue(Tree.BodyBackgroundProperty);
        tree.ClearValue(Tree.BodyForegroundProperty);
        tree.ClearValue(Tree.SelectedRowBackgroundProperty);
        tree.ClearValue(Tree.CellBorderBrushProperty);
        tree.ClearValue(Tree.TreeIconBrushProperty);
        tree.ClearValue(Tree.TreeIconHoverBrushProperty); // 新增：清除树形图标悬停颜色
        tree.ClearValue(Tree.SortIconBrushProperty);
        tree.ClearValue(Tree.ActiveSortIconBrushProperty);
        tree.ClearValue(Tree.IndentWidthProperty);
        tree.ClearValue(Tree.TreeIconSizeProperty);
    }
}