using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Xunit;

namespace Av.DataGrid.Tests;

/// <summary>
/// DataGrid GetEffective* 回退链契约测试。
/// 规格：Document/Av.DataGrid.md §2.2/§2.3 —— 优先级：显式设置 > 控件继承值 > 默认值。
/// </summary>
[Collection("Avalonia")]
public class DataGridEffectiveStyleTests
{
    // ---------- 表头字体 ----------

    [AvaloniaFact]
    public void HeaderFontSize_Default_Inherits_Control_FontSize_12()
    {
        // Control.FontSize 默认 12 → 回退链第一步（控件 FontSize）即命中
        var dg = new DataGrid();
        Assert.Equal(12.0, dg.HeaderFontSize);
    }

    [AvaloniaFact]
    public void HeaderFontSize_Explicit_Value_Wins()
    {
        var dg = new DataGrid { HeaderFontSize = 20 };
        Assert.Equal(20.0, dg.HeaderFontSize);
    }

    [AvaloniaFact]
    public void HeaderFontSize_Falls_Back_To_Control_FontSize()
    {
        var dg = new DataGrid { FontSize = 18 };
        Assert.Equal(18.0, dg.HeaderFontSize);
    }

    [AvaloniaFact]
    public void HeaderFontSize_Explicit_Beats_Control_FontSize()
    {
        var dg = new DataGrid { FontSize = 18, HeaderFontSize = 22 };
        Assert.Equal(22.0, dg.HeaderFontSize);
    }

    [AvaloniaFact]
    public void HeaderFontFamily_Default_Is_FontFamily_Default()
    {
        var dg = new DataGrid();
        Assert.Equal(FontFamily.Default, dg.HeaderFontFamily);
    }

    [AvaloniaFact]
    public void HeaderFontFamily_Explicit_And_Control_Fallback()
    {
        var dg = new DataGrid();
        dg.FontFamily = new FontFamily("Arial");
        Assert.Equal(new FontFamily("Arial"), dg.HeaderFontFamily);

        dg.HeaderFontFamily = new FontFamily("Segoe UI");
        Assert.Equal(new FontFamily("Segoe UI"), dg.HeaderFontFamily);
    }

    [AvaloniaFact]
    public void HeaderFontWeight_Default_Is_SemiBold()
    {
        var dg = new DataGrid();
        Assert.Equal(FontWeight.SemiBold, dg.HeaderFontWeight);
    }

    [AvaloniaFact]
    public void HeaderFontWeight_Falls_Back_To_Control_FontWeight()
    {
        var dg = new DataGrid { FontWeight = FontWeight.Bold };
        Assert.Equal(FontWeight.Bold, dg.HeaderFontWeight);
    }

    [AvaloniaFact]
    public void HeaderFontWeight_Explicit_Beats_Control_FontWeight()
    {
        var dg = new DataGrid { FontWeight = FontWeight.Bold, HeaderFontWeight = FontWeight.Light };
        Assert.Equal(FontWeight.Light, dg.HeaderFontWeight);
    }

    [AvaloniaFact]
    public void HeaderFontStyle_Default_Is_Normal()
    {
        var dg = new DataGrid();
        Assert.Equal(FontStyle.Normal, dg.HeaderFontStyle);
    }

    [AvaloniaFact]
    public void HeaderFontStyle_Explicit_Italic_Works()
    {
        var dg = new DataGrid { HeaderFontStyle = FontStyle.Italic };
        Assert.Equal(FontStyle.Italic, dg.HeaderFontStyle);
    }

    // ---------- 表头画刷 ----------

    [AvaloniaFact]
    public void HeaderForeground_Default_Inherits_Control_Foreground_Black()
    {
        // Control.Foreground 默认 Black → 回退链命中控件 Foreground
        var dg = new DataGrid();
        Assert.Same(Brushes.Black, dg.HeaderForeground);
    }

    [AvaloniaFact]
    public void HeaderForeground_Is_Null_When_Control_Foreground_Null()
    {
        var dg = new DataGrid { Foreground = null };
        Assert.Null(dg.HeaderForeground);
    }

    [AvaloniaFact]
    public void HeaderForeground_Falls_Back_To_Control_Foreground()
    {
        var dg = new DataGrid { Foreground = Brushes.Red };
        Assert.Same(Brushes.Red, dg.HeaderForeground);
    }

    [AvaloniaFact]
    public void HeaderForeground_Transparent_Is_Treated_As_Unset()
    {
        var dg = new DataGrid { Foreground = Brushes.Transparent };
        Assert.Null(dg.HeaderForeground);
    }

    [AvaloniaFact]
    public void HeaderForeground_Explicit_Beats_Control_Foreground()
    {
        var dg = new DataGrid { Foreground = Brushes.Red, HeaderForeground = Brushes.Blue };
        Assert.Same(Brushes.Blue, dg.HeaderForeground);
    }

    [AvaloniaFact]
    public void HeaderBackground_Default_Is_Null_And_Explicit_Works()
    {
        var dg = new DataGrid();
        Assert.Null(dg.HeaderBackground);

        dg.HeaderBackground = Brushes.Beige;
        Assert.Same(Brushes.Beige, dg.HeaderBackground);
    }

    [AvaloniaFact]
    public void HeaderBorderBrush_Default_Null_Falls_Back_To_Control_BorderBrush()
    {
        var dg = new DataGrid();
        Assert.Null(dg.HeaderBorderBrush);

        dg.BorderBrush = Brushes.Green;
        Assert.Same(Brushes.Green, dg.HeaderBorderBrush);
    }

    [AvaloniaFact]
    public void HeaderBorderBrush_Explicit_Wins()
    {
        var dg = new DataGrid { BorderBrush = Brushes.Green, HeaderBorderBrush = Brushes.Purple };
        Assert.Same(Brushes.Purple, dg.HeaderBorderBrush);
    }

    // ---------- 表体 ----------

    [AvaloniaFact]
    public void BodyFontSize_Default_Inherits_Control_FontSize_12_And_Fallbacks_Work()
    {
        var dg = new DataGrid();
        Assert.Equal(12.0, dg.BodyFontSize);

        dg.FontSize = 15;
        Assert.Equal(15.0, dg.BodyFontSize);

        dg.BodyFontSize = 16;
        Assert.Equal(16.0, dg.BodyFontSize);

        // 显式值清除后回到控件 FontSize
        dg.ClearValue(DataGrid.BodyFontSizeProperty);
        Assert.Equal(15.0, dg.BodyFontSize);
    }

    [AvaloniaFact]
    public void BodyFontFamily_Default_And_Fallback()
    {
        var dg = new DataGrid();
        Assert.Equal(FontFamily.Default, dg.BodyFontFamily);

        dg.BodyFontFamily = new FontFamily("Arial");
        Assert.Equal(new FontFamily("Arial"), dg.BodyFontFamily);
    }

    [AvaloniaFact]
    public void BodyFontWeight_Default_Is_Normal()
    {
        var dg = new DataGrid();
        Assert.Equal(FontWeight.Normal, dg.BodyFontWeight);

        dg.BodyFontWeight = FontWeight.Medium;
        Assert.Equal(FontWeight.Medium, dg.BodyFontWeight);
    }

    [AvaloniaFact]
    public void BodyFontStyle_Default_Is_Normal()
    {
        var dg = new DataGrid();
        Assert.Equal(FontStyle.Normal, dg.BodyFontStyle);
    }

    [AvaloniaFact]
    public void BodyForeground_Default_Inherits_Control_Foreground_Black_And_Fallback()
    {
        var dg = new DataGrid();
        Assert.Same(Brushes.Black, dg.BodyForeground);

        dg.Foreground = Brushes.DarkRed;
        Assert.Same(Brushes.DarkRed, dg.BodyForeground);

        dg.BodyForeground = Brushes.DarkBlue;
        Assert.Same(Brushes.DarkBlue, dg.BodyForeground);

        // 控件 Foreground 为 null → 显式值也清空时返回 null
        dg.BodyForeground = null;
        dg.Foreground = null;
        Assert.Null(dg.BodyForeground);
    }

    [AvaloniaFact]
    public void BodyBackground_Default_Null_And_Explicit()
    {
        var dg = new DataGrid();
        Assert.Null(dg.BodyBackground);

        dg.BodyBackground = Brushes.White;
        Assert.Same(Brushes.White, dg.BodyBackground);
    }

    [AvaloniaFact]
    public void CellBorderBrush_Default_Null_Falls_Back_To_Control_BorderBrush()
    {
        var dg = new DataGrid();
        Assert.Null(dg.CellBorderBrush);

        dg.BorderBrush = Brushes.Gray;
        Assert.Same(Brushes.Gray, dg.CellBorderBrush);
    }

    [AvaloniaFact]
    public void CellBorderBrush_Explicit_Wins()
    {
        var dg = new DataGrid { BorderBrush = Brushes.Gray, CellBorderBrush = Brushes.Silver };
        Assert.Same(Brushes.Silver, dg.CellBorderBrush);
    }

    // ---------- 排序图标 ----------

    [AvaloniaFact]
    public void SortIconBrushes_Default_Null_And_Settable()
    {
        var dg = new DataGrid();
        Assert.Null(dg.SortIconBrush);
        Assert.Null(dg.ActiveSortIconBrush);

        dg.SortIconBrush = Brushes.Gray;
        dg.ActiveSortIconBrush = Brushes.Black;
        Assert.Same(Brushes.Gray, dg.SortIconBrush);
        Assert.Same(Brushes.Black, dg.ActiveSortIconBrush);
    }
}
