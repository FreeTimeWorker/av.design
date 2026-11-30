using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Av.Dialog.Controls;
using Av.Dialog.Enums;
using Av.Dialog.Models;
using Xunit;

namespace Av.Dialog.Tests;

/// <summary>
/// AvMessageBox 属性默认值测试。
/// <para>详细规格：<c>Av.Dialog.md</c> §2.2 / §11.2（默认中文标题）。</para>
/// </summary>
[Collection("Avalonia")]
public class AvMessageBoxDefaultsTests
{
    [AvaloniaFact]
    public void Defaults_Are_Consistent()
    {
        var box = new AvMessageBox();

        Assert.Null(box.Message);
        Assert.Equal(MessageBoxType.Info, box.Type);
        Assert.Null(box.Icon);
        Assert.True(box.ShowIcon);
        Assert.Equal(MessageBoxButtons.OK, box.MessageBoxButtons);
    }

    [AvaloniaFact]
    public void EffectiveTitle_Defaults_To_Info_Chinese_Title()
    {
        var box = new AvMessageBox();
        Assert.Equal("提示", box.EffectiveTitle);
    }

    [AvaloniaFact]
    public void EffectiveIcon_Defaults_To_NonEmpty_Geometry_Data()
    {
        var box = new AvMessageBox();
        Assert.NotNull(box.EffectiveIcon);
        Assert.IsType<string>(box.EffectiveIcon);
        Assert.NotEmpty((string)box.EffectiveIcon!);
    }

    [AvaloniaFact]
    public void EffectiveButtons_Defaults_To_Single_Ok_Button()
    {
        var box = new AvMessageBox();
        Assert.NotNull(box.EffectiveButtons);
        var buttons = Assert.Single(box.EffectiveButtons!);
        Assert.Equal("确定", buttons.Text);
        Assert.Equal(DialogResult.OK, buttons.Result);
        Assert.True(buttons.IsPrimary);
    }
}

/// <summary>
/// AvMessageBox.EffectiveTitle 派生测试。
/// <para>详细规格：<c>Av.Dialog.md</c> §11.2 —— 类型默认标题"提示/警告/错误/确认"。</para>
/// </summary>
[Collection("Avalonia")]
public class AvMessageBoxEffectiveTitleTests
{
    [Theory]
    [InlineData(MessageBoxType.Info, "提示")]
    [InlineData(MessageBoxType.Warning, "警告")]
    [InlineData(MessageBoxType.Error, "错误")]
    [InlineData(MessageBoxType.Question, "确认")]
    public void Type_Produces_Chinese_Default_Title(MessageBoxType type, string expected)
    {
        var box = new AvMessageBox { Type = type };
        Assert.Equal(expected, box.EffectiveTitle);
    }

    [AvaloniaFact]
    public void Custom_Title_Overrides_Type_Default()
    {
        var box = new AvMessageBox { Title = "自定义标题" };
        Assert.Equal("自定义标题", box.EffectiveTitle);
    }

    [AvaloniaFact]
    public void Title_Cleared_Restores_Type_Default()
    {
        var box = new AvMessageBox { Title = "自定义标题" };
        Assert.Equal("自定义标题", box.EffectiveTitle);

        box.Title = null;
        Assert.Equal("提示", box.EffectiveTitle);
    }

    [AvaloniaFact]
    public void Type_Change_Updates_EffectiveTitle()
    {
        var box = new AvMessageBox();
        Assert.Equal("提示", box.EffectiveTitle);

        box.Type = MessageBoxType.Warning;
        Assert.Equal("警告", box.EffectiveTitle);
    }
}

/// <summary>
/// AvMessageBox.EffectiveIcon 派生测试（Icon 优先，否则按 Type 默认 Path Data）。
/// </summary>
[Collection("Avalonia")]
public class AvMessageBoxEffectiveIconTests
{
    [AvaloniaFact]
    public void Custom_Icon_Overrides_Type_Default()
    {
        var box = new AvMessageBox { Icon = "custom-icon" };
        Assert.Equal("custom-icon", box.EffectiveIcon);
    }

    [AvaloniaFact]
    public void Icon_Cleared_Restores_Type_Default()
    {
        var box = new AvMessageBox { Icon = "custom-icon" };
        Assert.Equal("custom-icon", box.EffectiveIcon);

        box.Icon = null;
        Assert.NotNull(box.EffectiveIcon);
        Assert.IsType<string>(box.EffectiveIcon);
    }

    [Theory]
    [InlineData(MessageBoxType.Info)]
    [InlineData(MessageBoxType.Warning)]
    [InlineData(MessageBoxType.Error)]
    [InlineData(MessageBoxType.Question)]
    public void Type_Produces_NonEmpty_Default_Icon(MessageBoxType type)
    {
        var box = new AvMessageBox { Type = type };
        Assert.NotNull(box.EffectiveIcon);
        Assert.IsType<string>(box.EffectiveIcon);
        Assert.NotEmpty((string)box.EffectiveIcon!);
    }
}

/// <summary>
/// AvMessageBox.EffectiveButtons 派生测试（按 Type/Buttons 派生并写回基类）。
/// <para>详细规格：<c>Av.Dialog.md</c> §2.2 / §11.2。</para>
/// </summary>
[Collection("Avalonia")]
public class AvMessageBoxEffectiveButtonsTests
{
    [AvaloniaFact]
    public void OK_Produces_Single_Ok_Primary_Button()
    {
        var box = new AvMessageBox();
        var buttons = Assert.Single(box.EffectiveButtons!);
        Assert.Equal("确定", buttons.Text);
        Assert.Equal(DialogResult.OK, buttons.Result);
        Assert.True(buttons.IsPrimary);
    }

    [AvaloniaFact]
    public void OKCancel_Produces_Cancel_Then_Ok()
    {
        var box = new AvMessageBox { MessageBoxButtons = MessageBoxButtons.OKCancel };
        var buttons = box.EffectiveButtons!;
        Assert.Equal(2, buttons.Count);

        Assert.Equal("取消", buttons[0].Text);
        Assert.Equal(DialogResult.Cancel, buttons[0].Result);
        Assert.False(buttons[0].IsPrimary);

        Assert.Equal("确定", buttons[1].Text);
        Assert.Equal(DialogResult.OK, buttons[1].Result);
        Assert.True(buttons[1].IsPrimary);
    }

    [AvaloniaFact]
    public void YesNo_Produces_No_Then_Yes()
    {
        var box = new AvMessageBox { MessageBoxButtons = MessageBoxButtons.YesNo };
        var buttons = box.EffectiveButtons!;
        Assert.Equal(2, buttons.Count);

        Assert.Equal("否", buttons[0].Text);
        Assert.Equal(DialogResult.No, buttons[0].Result);

        Assert.Equal("是", buttons[1].Text);
        Assert.Equal(DialogResult.Yes, buttons[1].Result);
        Assert.True(buttons[1].IsPrimary);
    }

    [AvaloniaFact]
    public void YesNoCancel_Produces_Cancel_No_Yes()
    {
        var box = new AvMessageBox { MessageBoxButtons = MessageBoxButtons.YesNoCancel };
        var buttons = box.EffectiveButtons!;
        Assert.Equal(3, buttons.Count);

        Assert.Equal("取消", buttons[0].Text);
        Assert.Equal(DialogResult.Cancel, buttons[0].Result);

        Assert.Equal("否", buttons[1].Text);
        Assert.Equal(DialogResult.No, buttons[1].Result);

        Assert.Equal("是", buttons[2].Text);
        Assert.Equal(DialogResult.Yes, buttons[2].Result);
        Assert.True(buttons[2].IsPrimary);
    }

    [AvaloniaFact]
    public void EffectiveButtons_Written_Back_To_Base_Buttons()
    {
        var box = new AvMessageBox { MessageBoxButtons = MessageBoxButtons.OKCancel };
        Assert.NotNull(box.Buttons);
        Assert.Same(box.EffectiveButtons, box.Buttons);
        Assert.Equal(2, box.Buttons!.Count);
    }

    [AvaloniaFact]
    public void DefaultButton_And_CancelButton_Written_Back()
    {
        var box = new AvMessageBox();
        Assert.Equal(DialogResult.OK, box.DefaultButton);
        Assert.Equal(DialogResult.Cancel, box.CancelButton);

        box.MessageBoxButtons = MessageBoxButtons.YesNo;
        Assert.Equal(DialogResult.Yes, box.DefaultButton);
        Assert.Equal(DialogResult.Cancel, box.CancelButton);

        box.MessageBoxButtons = MessageBoxButtons.YesNoCancel;
        Assert.Equal(DialogResult.Yes, box.DefaultButton);
        Assert.Equal(DialogResult.Cancel, box.CancelButton);
    }

    [AvaloniaFact]
    public void Buttons_Change_Updates_EffectiveButtons()
    {
        var box = new AvMessageBox();
        Assert.Single(box.EffectiveButtons!);

        box.MessageBoxButtons = MessageBoxButtons.YesNo;
        Assert.Equal(2, box.EffectiveButtons!.Count);
    }
}

/// <summary>
/// AvMessageBox 伪类测试（含继承自 AvDialog 的伪类）。
/// <para>详细规格：<c>Av.Dialog.md</c> §7.2。</para>
/// </summary>
[Collection("Avalonia")]
public class AvMessageBoxPseudoClassTests
{
    [Theory]
    [InlineData(MessageBoxType.Info, ":info")]
    [InlineData(MessageBoxType.Warning, ":warning")]
    [InlineData(MessageBoxType.Error, ":error")]
    [InlineData(MessageBoxType.Question, ":question")]
    public void Type_Updates_Type_PseudoClasses(MessageBoxType type, string pseudoClass)
    {
        var box = new AvMessageBox { Type = type };
        Assert.Contains(pseudoClass, box.Classes);
    }

    [AvaloniaFact]
    public void Type_Change_Removes_Previous_Type_PseudoClass()
    {
        var box = new AvMessageBox();
        Assert.Contains(":info", box.Classes);

        box.Type = MessageBoxType.Warning;
        Assert.Contains(":warning", box.Classes);
        Assert.DoesNotContain(":info", box.Classes);
        Assert.DoesNotContain(":error", box.Classes);
        Assert.DoesNotContain(":question", box.Classes);
    }

    [Theory]
    [InlineData(MessageBoxButtons.OK, ":buttons-ok")]
    [InlineData(MessageBoxButtons.OKCancel, ":buttons-okcancel")]
    [InlineData(MessageBoxButtons.YesNo, ":buttons-yesno")]
    [InlineData(MessageBoxButtons.YesNoCancel, ":buttons-yesnocancel")]
    public void Buttons_Update_Buttons_PseudoClasses(MessageBoxButtons buttons, string pseudoClass)
    {
        var box = new AvMessageBox { MessageBoxButtons = buttons };
        Assert.Contains(pseudoClass, box.Classes);
    }

    [AvaloniaFact]
    public void ShowIcon_True_Sets_HasIcon()
    {
        var box = new AvMessageBox();
        Assert.Contains(":has-icon", box.Classes);
        Assert.DoesNotContain(":not-has-icon", box.Classes);
    }

    [AvaloniaFact]
    public void ShowIcon_False_Sets_NotHasIcon()
    {
        var box = new AvMessageBox { ShowIcon = false };
        Assert.Contains(":not-has-icon", box.Classes);
        Assert.DoesNotContain(":has-icon", box.Classes);
    }

    [AvaloniaFact]
    public void Inherits_AvDialog_Size_PseudoClasses()
    {
        var box = new AvMessageBox();
        Assert.Contains(":size-md", box.Classes);

        box.Size = DialogSize.LG;
        Assert.Contains(":size-lg", box.Classes);
        Assert.DoesNotContain(":size-md", box.Classes);
    }
}
