using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Av.Form.Extensions;
using Xunit;

namespace Av.Form.Tests;

/// <summary>
/// FormItemGridExtensions 附加属性测试：ColumnSpan / RowSpan / Column / Row 的 Get/Set/Reset/Copy 与取值校验。
/// <para>校验规则（FormItemGridExtensions.cs）：span ∈ [1,24]；position ≥ 0；非法值被拒绝并保留原值。</para>
/// </summary>
[Collection("Avalonia")]
public class FormItemGridExtensionsTests
{
    [AvaloniaFact]
    public void Defaults_Are_One_One_Zero_Zero()
    {
        var control = new Avalonia.Controls.Button();

        Assert.Equal(1, FormItemGridExtensions.GetColumnSpan(control));
        Assert.Equal(1, FormItemGridExtensions.GetRowSpan(control));
        Assert.Equal(0, FormItemGridExtensions.GetColumn(control));
        Assert.Equal(0, FormItemGridExtensions.GetRow(control));
    }

    [AvaloniaFact]
    public void GetSet_Roundtrip_For_All_Four_Properties()
    {
        var control = new Avalonia.Controls.Button();

        FormItemGridExtensions.SetColumnSpan(control, 3);
        FormItemGridExtensions.SetRowSpan(control, 2);
        FormItemGridExtensions.SetColumn(control, 4);
        FormItemGridExtensions.SetRow(control, 5);

        Assert.Equal(3, FormItemGridExtensions.GetColumnSpan(control));
        Assert.Equal(2, FormItemGridExtensions.GetRowSpan(control));
        Assert.Equal(4, FormItemGridExtensions.GetColumn(control));
        Assert.Equal(5, FormItemGridExtensions.GetRow(control));
    }

    [AvaloniaFact]
    public void ColumnSpan_Rejects_Values_Below_One()
    {
        var control = new Avalonia.Controls.Button();

        // Avalonia 12：validate 回调失败时抛出 ArgumentException，属性保留旧值
        Assert.Throws<ArgumentException>(() => FormItemGridExtensions.SetColumnSpan(control, 0));
        Assert.Equal(1, FormItemGridExtensions.GetColumnSpan(control));

        Assert.Throws<ArgumentException>(() => FormItemGridExtensions.SetColumnSpan(control, -3));
        Assert.Equal(1, FormItemGridExtensions.GetColumnSpan(control));
    }

    [AvaloniaFact]
    public void ColumnSpan_Rejects_Values_Above_24()
    {
        var control = new Avalonia.Controls.Button();

        Assert.Throws<ArgumentException>(() => FormItemGridExtensions.SetColumnSpan(control, 25));
        Assert.Equal(1, FormItemGridExtensions.GetColumnSpan(control));
    }

    [AvaloniaFact]
    public void ColumnSpan_Accepts_24_As_Upper_Bound()
    {
        var control = new Avalonia.Controls.Button();

        FormItemGridExtensions.SetColumnSpan(control, 24);
        Assert.Equal(24, FormItemGridExtensions.GetColumnSpan(control));

        // 超界抛异常且保留上一次合法值
        Assert.Throws<ArgumentException>(() => FormItemGridExtensions.SetColumnSpan(control, 30));
        Assert.Equal(24, FormItemGridExtensions.GetColumnSpan(control));
    }

    [AvaloniaFact]
    public void RowSpan_Rejects_Values_Below_One()
    {
        var control = new Avalonia.Controls.Button();

        Assert.Throws<ArgumentException>(() => FormItemGridExtensions.SetRowSpan(control, 0));
        Assert.Equal(1, FormItemGridExtensions.GetRowSpan(control));
    }

    [AvaloniaFact]
    public void Column_Rejects_Negative_Values()
    {
        var control = new Avalonia.Controls.Button();

        Assert.Throws<ArgumentException>(() => FormItemGridExtensions.SetColumn(control, -1));
        Assert.Equal(0, FormItemGridExtensions.GetColumn(control));

        FormItemGridExtensions.SetColumn(control, 5);
        Assert.Throws<ArgumentException>(() => FormItemGridExtensions.SetColumn(control, -2));
        Assert.Equal(5, FormItemGridExtensions.GetColumn(control));
    }

    [AvaloniaFact]
    public void Column_Accepts_Large_Positive_Values()
    {
        var control = new Avalonia.Controls.Button();

        FormItemGridExtensions.SetColumn(control, 100);
        Assert.Equal(100, FormItemGridExtensions.GetColumn(control));
    }

    [AvaloniaFact]
    public void Row_Rejects_Negative_Values()
    {
        var control = new Avalonia.Controls.Button();

        Assert.Throws<ArgumentException>(() => FormItemGridExtensions.SetRow(control, -1));
        Assert.Equal(0, FormItemGridExtensions.GetRow(control));
    }

    [AvaloniaFact]
    public void HasColumnSpan_And_HasRowSpan_Detect_Values_Greater_Than_One()
    {
        var control = new Avalonia.Controls.Button();

        Assert.False(FormItemGridExtensions.HasColumnSpan(control));
        Assert.False(FormItemGridExtensions.HasRowSpan(control));

        FormItemGridExtensions.SetColumnSpan(control, 2);
        FormItemGridExtensions.SetRowSpan(control, 3);

        Assert.True(FormItemGridExtensions.HasColumnSpan(control));
        Assert.True(FormItemGridExtensions.HasRowSpan(control));
    }

    [AvaloniaFact]
    public void ResetGridProperties_Restores_Defaults()
    {
        var control = new Avalonia.Controls.Button();
        FormItemGridExtensions.SetColumnSpan(control, 3);
        FormItemGridExtensions.SetRowSpan(control, 2);
        FormItemGridExtensions.SetColumn(control, 4);
        FormItemGridExtensions.SetRow(control, 5);

        FormItemGridExtensions.ResetGridProperties(control);

        Assert.Equal(1, FormItemGridExtensions.GetColumnSpan(control));
        Assert.Equal(1, FormItemGridExtensions.GetRowSpan(control));
        Assert.Equal(0, FormItemGridExtensions.GetColumn(control));
        Assert.Equal(0, FormItemGridExtensions.GetRow(control));
    }

    [AvaloniaFact]
    public void CopyGridProperties_Copies_All_Four_Values()
    {
        var source = new Avalonia.Controls.Button();
        var target = new Avalonia.Controls.Button();
        FormItemGridExtensions.SetColumnSpan(source, 3);
        FormItemGridExtensions.SetRowSpan(source, 2);
        FormItemGridExtensions.SetColumn(source, 1);
        FormItemGridExtensions.SetRow(source, 4);

        FormItemGridExtensions.CopyGridProperties(source, target);

        Assert.Equal(3, FormItemGridExtensions.GetColumnSpan(target));
        Assert.Equal(2, FormItemGridExtensions.GetRowSpan(target));
        Assert.Equal(1, FormItemGridExtensions.GetColumn(target));
        Assert.Equal(4, FormItemGridExtensions.GetRow(target));
    }
}
