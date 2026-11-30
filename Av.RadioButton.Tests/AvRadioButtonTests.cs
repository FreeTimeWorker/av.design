using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Av.RadioButton.Controls;
using Av.RadioButton.Enums;
using Xunit;

namespace Av.RadioButton.Tests;

/// <summary>
/// AvRadioButton 属性默认值与派生属性（HasFocus）测试。
/// <para>详细规格：<c>Av.RadioButton.md</c> §2 / §4。</para>
/// </summary>
[Collection("Avalonia")]
public class AvRadioButtonDefaultsTests
{
    [AvaloniaFact]
    public void Defaults_Are_Consistent()
    {
        var rb = new AvRadioButton();
        Assert.Equal(RadioButtonSize.MD, rb.Size);
        Assert.Equal(RadioButtonLabelPlacement.Right, rb.LabelPlacement);
        Assert.Equal(false, rb.IsChecked);
        Assert.Null(rb.GroupName);
        Assert.Null(rb.Label);
        Assert.Null(rb.Value);
        Assert.Null(rb.ErrorMessage);
        Assert.False(rb.HasError);
        Assert.Equal(-1d, rb.LabelSpacing);
        Assert.False(rb.HasFocus);
    }

    [AvaloniaFact]
    public void Label_And_Value_Setters_Persist()
    {
        var rb = new AvRadioButton { Label = "男", Value = "male" };
        Assert.Equal("男", rb.Label);
        Assert.Equal("male", rb.Value);
    }

    [AvaloniaFact]
    public void IsChecked_Toggles_Are_Reflected()
    {
        var rb = new AvRadioButton();
        Assert.False(rb.IsChecked);

        rb.IsChecked = true;
        Assert.True(rb.IsChecked);

        rb.IsChecked = false;
        Assert.False(rb.IsChecked);
    }
}

/// <summary>
/// AvRadioButton 伪类测试。
/// <para>详细规格：<c>Av.RadioButton.md</c> §13 —— <c>:size-*</c> / <c>:label-*</c> / <c>:error</c>。</para>
/// </summary>
[Collection("Avalonia")]
public class AvRadioButtonPseudoClassTests
{
    [AvaloniaFact]
    public void Size_Changes_Update_PseudoClasses()
    {
        var rb = new AvRadioButton();
        Assert.Contains(":size-md", rb.Classes);

        rb.Size = RadioButtonSize.SM;
        Assert.Contains(":size-sm", rb.Classes);
        Assert.DoesNotContain(":size-md", rb.Classes);

        rb.Size = RadioButtonSize.LG;
        Assert.Contains(":size-lg", rb.Classes);
        Assert.DoesNotContain(":size-sm", rb.Classes);
    }

    [AvaloniaFact]
    public void LabelPlacement_Changes_Update_PseudoClasses()
    {
        var rb = new AvRadioButton();
        Assert.Contains(":label-right", rb.Classes);

        rb.LabelPlacement = RadioButtonLabelPlacement.Left;
        Assert.Contains(":label-left", rb.Classes);
        Assert.DoesNotContain(":label-right", rb.Classes);
    }

    [AvaloniaFact]
    public void HasError_Updates_Error_PseudoClass()
    {
        var rb = new AvRadioButton();
        Assert.DoesNotContain(":error", rb.Classes);

        rb.HasError = true;
        Assert.Contains(":error", rb.Classes);

        rb.HasError = false;
        Assert.DoesNotContain(":error", rb.Classes);
    }
}

/// <summary>
/// AvRadioButton HasFocus 派生属性测试。
/// <para>详细规格：<c>Av.RadioButton.md</c> §2。</para>
/// </summary>
[Collection("Avalonia")]
public class AvRadioButtonHasFocusTests
{
    [AvaloniaFact]
    public void HasFocus_True_After_Focus_And_False_After_Losing()
    {
        var rb = new AvRadioButton();
        var other = new AvRadioButton();
        var panel = new Avalonia.Controls.StackPanel { Children = { rb, other } };
        var window = new Window { Width = 200, Height = 120, Content = panel };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        rb.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.True(rb.HasFocus);

        other.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.False(rb.HasFocus);
        Assert.True(other.HasFocus);

        window.Close();
    }
}

/// <summary>
/// AvRadioButton 同 GroupName 互斥联动测试（挂载到窗口，基类 RadioButton 的互斥逻辑生效）。
/// <para>详细规格：<c>Av.RadioButton.md</c> §8 —— 同一 GroupName 内同时只能有一个选中。</para>
/// </summary>
[Collection("Avalonia")]
public class AvRadioButtonMutualExclusionTests
{
    [AvaloniaFact]
    public void Checking_Second_Button_Unchecks_First_In_Same_Group()
    {
        var rb1 = new AvRadioButton { GroupName = "g", Label = "A" };
        var rb2 = new AvRadioButton { GroupName = "g", Label = "B" };
        var panel = new Avalonia.Controls.StackPanel { Children = { rb1, rb2 } };
        var window = new Window { Width = 200, Height = 120, Content = panel };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        rb1.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.True(rb1.IsChecked);
        Assert.False(rb2.IsChecked);

        rb2.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.False(rb1.IsChecked);
        Assert.True(rb2.IsChecked);

        window.Close();
    }

    [AvaloniaFact]
    public void Different_GroupNames_Do_Not_Interfere()
    {
        var rb1 = new AvRadioButton { GroupName = "g1", Label = "A" };
        var rb2 = new AvRadioButton { GroupName = "g2", Label = "B" };
        var panel = new Avalonia.Controls.StackPanel { Children = { rb1, rb2 } };
        var window = new Window { Width = 200, Height = 120, Content = panel };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        rb1.IsChecked = true;
        rb2.IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        Assert.True(rb1.IsChecked);
        Assert.True(rb2.IsChecked);

        window.Close();
    }
}
