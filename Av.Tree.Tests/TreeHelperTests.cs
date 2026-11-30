using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Xunit;

namespace Av.Tree.Tests;

/// <summary>
/// TreeHelper 静态工具方法契约测试。
/// 规格：Document/Av.Tree.md §9 —— 预设样式 / 主题配置 / 选择模式配置。
/// </summary>
[Collection("Avalonia")]
public class TreeHelperTests
{
    // ---------- 选择模式配置 ----------

    [AvaloniaFact]
    public void ConfigureIndependentSelection_Sets_Mode_And_IsMultiple()
    {
        var tree = new Tree();
        TreeHelper.ConfigureIndependentSelection(tree);
        Assert.Equal(TreeSelectionMode.Independent, tree.SelectionMode);
        Assert.True(tree.IsMultiple);
    }

    [AvaloniaFact]
    public void ConfigureIndependentSelection_Respects_IsMultiple_Parameter()
    {
        var tree = new Tree();
        TreeHelper.ConfigureIndependentSelection(tree, isMultiple: false);
        Assert.Equal(TreeSelectionMode.Independent, tree.SelectionMode);
        Assert.False(tree.IsMultiple);
    }

    [AvaloniaFact]
    public void ConfigureCascadingSelection_Sets_Mode_And_IsMultiple()
    {
        var tree = new Tree();
        TreeHelper.ConfigureCascadingSelection(tree);
        Assert.Equal(TreeSelectionMode.Cascading, tree.SelectionMode);
        Assert.True(tree.IsMultiple);

        TreeHelper.ConfigureCascadingSelection(tree, isMultiple: false);
        Assert.False(tree.IsMultiple);
    }

    [AvaloniaFact]
    public void ConfigureMaxCountConstraint_Sets_Constrained_Config()
    {
        var tree = new Tree();
        TreeHelper.ConfigureMaxCountConstraint(tree, maxCount: 5);
        Assert.Equal(TreeSelectionMode.Constrained, tree.SelectionMode);
        Assert.Equal(ConstrainedSelectionType.MaxCount, tree.ConstrainedSelectionType);
        Assert.Equal(5, tree.MaxSelectionCount);
        Assert.True(tree.IsMultiple);
    }

    [AvaloniaFact]
    public void ConfigureLeafNodesOnlyConstraint_Sets_Config()
    {
        var tree = new Tree();
        TreeHelper.ConfigureLeafNodesOnlyConstraint(tree);
        Assert.Equal(TreeSelectionMode.Constrained, tree.SelectionMode);
        Assert.Equal(ConstrainedSelectionType.LeafNodesOnly, tree.ConstrainedSelectionType);
        Assert.True(tree.IsMultiple);
    }

    [AvaloniaFact]
    public void ConfigureSpecificLevelConstraint_Sets_Config()
    {
        var tree = new Tree();
        TreeHelper.ConfigureSpecificLevelConstraint(tree, level: 2);
        Assert.Equal(TreeSelectionMode.Constrained, tree.SelectionMode);
        Assert.Equal(ConstrainedSelectionType.SpecificLevel, tree.ConstrainedSelectionType);
        Assert.Equal(2, tree.SelectableSpecificLevel);
        Assert.True(tree.IsMultiple);
    }

    [AvaloniaFact]
    public void ConfigureSingleSelection_Sets_Constrained_MaxCount_1()
    {
        var tree = new Tree();
        TreeHelper.ConfigureSingleSelection(tree);
        Assert.False(tree.IsMultiple);
        Assert.Equal(TreeSelectionMode.Constrained, tree.SelectionMode);
        Assert.Equal(ConstrainedSelectionType.MaxCount, tree.ConstrainedSelectionType);
        Assert.Equal(1, tree.MaxSelectionCount);
    }

    // ---------- 预设样式 ----------

    [AvaloniaFact]
    public void ApplyCompactStyle_Sets_Compact_Values()
    {
        var tree = new Tree();
        TreeHelper.ApplyCompactStyle(tree);

        Assert.Equal(new GridLength(32, GridUnitType.Pixel), tree.HeaderRowHeight);
        Assert.Equal(new GridLength(28, GridUnitType.Pixel), tree.BodyRowHeight);
        Assert.Equal(12.0, tree.HeaderFontSize);
        Assert.Equal(12.0, tree.BodyFontSize);
        Assert.Equal(16.0, tree.IndentWidth);
        Assert.Equal(12.0, tree.TreeIconSize);
    }

    [AvaloniaFact]
    public void ApplySpacedStyle_Sets_Spaced_Values()
    {
        var tree = new Tree();
        TreeHelper.ApplySpacedStyle(tree);

        Assert.Equal(new GridLength(48, GridUnitType.Pixel), tree.HeaderRowHeight);
        Assert.Equal(new GridLength(44, GridUnitType.Pixel), tree.BodyRowHeight);
        Assert.Equal(16.0, tree.HeaderFontSize);
        Assert.Equal(16.0, tree.BodyFontSize);
        Assert.Equal(24.0, tree.IndentWidth);
        Assert.Equal(20.0, tree.TreeIconSize);
    }

    [AvaloniaFact]
    public void ApplyLargeStyle_Sets_Large_Values()
    {
        var tree = new Tree();
        TreeHelper.ApplyLargeStyle(tree);

        Assert.Equal(new GridLength(56, GridUnitType.Pixel), tree.HeaderRowHeight);
        Assert.Equal(new GridLength(52, GridUnitType.Pixel), tree.BodyRowHeight);
        Assert.Equal(18.0, tree.HeaderFontSize);
        Assert.Equal(18.0, tree.BodyFontSize);
        Assert.Equal(FontWeight.Bold, tree.HeaderFontWeight);
        Assert.Equal(FontWeight.Medium, tree.BodyFontWeight);
        Assert.Equal(28.0, tree.IndentWidth);
        Assert.Equal(24.0, tree.TreeIconSize);
    }

    [AvaloniaFact]
    public void ApplyDefaultStyle_Clears_Overridden_Style_Values()
    {
        var tree = new Tree();
        TreeHelper.ApplyCompactStyle(tree);
        TreeHelper.ApplyDefaultStyle(tree);

        Assert.Equal(new GridLength(40, GridUnitType.Pixel), tree.HeaderRowHeight);
        Assert.Equal(new GridLength(36, GridUnitType.Pixel), tree.BodyRowHeight);
        Assert.Equal(12.0, tree.HeaderFontSize); // 清除后回退到控件 FontSize 默认 12
        Assert.Equal(12.0, tree.BodyFontSize);
    }

    [AvaloniaFact]
    public void ResetToDefaultStyle_Restores_All_Defaults()
    {
        var tree = new Tree();
        TreeHelper.ApplyLargeStyle(tree);
        TreeHelper.ApplyCustomColorTheme(tree, Brushes.Red, Brushes.Green, Brushes.Blue, Brushes.White);

        TreeHelper.ResetToDefaultStyle(tree);

        Assert.Equal(new GridLength(40, GridUnitType.Pixel), tree.HeaderRowHeight);
        Assert.Equal(new GridLength(36, GridUnitType.Pixel), tree.BodyRowHeight);
        Assert.Equal(10.0, tree.IndentWidth);
        Assert.Equal(16.0, tree.TreeIconSize);
        Assert.Equal(12.0, tree.HeaderFontSize);
        Assert.Null(tree.SelectedRowBackground);
        Assert.Null(tree.HeaderBackground);
        Assert.Null(tree.BodyBackground);
    }

    // ---------- 主题配置 ----------

    [AvaloniaFact]
    public void ApplyCustomColorTheme_Sets_Non_Null_Brushes()
    {
        var tree = new Tree();
        TreeHelper.ApplyCustomColorTheme(tree, Brushes.Red, Brushes.Green, Brushes.Blue, Brushes.White);

        Assert.Same(Brushes.Red, tree.HeaderBackground);
        Assert.Same(Brushes.Green, tree.BodyBackground);
        Assert.Same(Brushes.Blue, tree.SelectedRowBackground);
        Assert.Same(Brushes.White, tree.HeaderForeground);
        Assert.Same(Brushes.White, tree.BodyForeground);
    }

    [AvaloniaFact]
    public void ApplyCustomColorTheme_Skips_Null_Brushes()
    {
        var tree = new Tree();
        TreeHelper.ApplyCustomColorTheme(tree, null, null, null, null);

        Assert.Null(tree.HeaderBackground);
        Assert.Null(tree.BodyBackground);
        Assert.Null(tree.SelectedRowBackground);
    }

    [AvaloniaFact]
    public void ApplyDarkTheme_Sets_Dark_Colors()
    {
        var tree = new Tree();
        TreeHelper.ApplyDarkTheme(tree);

        Assert.Equal(Color.FromRgb(37, 37, 38), ((SolidColorBrush)tree.HeaderBackground!).Color);
        Assert.Equal(Color.FromRgb(45, 45, 48), ((SolidColorBrush)tree.BodyBackground!).Color);
        Assert.Equal(Color.FromRgb(0, 122, 204), ((SolidColorBrush)tree.SelectedRowBackground!).Color);
        Assert.Equal(Color.FromRgb(240, 240, 240), ((SolidColorBrush)tree.HeaderForeground!).Color);
        Assert.Equal(Color.FromRgb(240, 240, 240), ((SolidColorBrush)tree.BodyForeground!).Color);
    }

    [AvaloniaFact]
    public void ApplyLightTheme_Sets_Light_Colors()
    {
        var tree = new Tree();
        TreeHelper.ApplyLightTheme(tree);

        Assert.Equal(Color.FromRgb(248, 248, 248), ((SolidColorBrush)tree.HeaderBackground!).Color);
        Assert.Equal(Color.FromRgb(255, 255, 255), ((SolidColorBrush)tree.BodyBackground!).Color);
        Assert.Equal(Color.FromRgb(173, 214, 255), ((SolidColorBrush)tree.SelectedRowBackground!).Color);
        Assert.Equal(Color.FromRgb(0, 0, 0), ((SolidColorBrush)tree.HeaderForeground!).Color);
        Assert.Equal(Color.FromRgb(0, 0, 0), ((SolidColorBrush)tree.BodyForeground!).Color);
    }
}
