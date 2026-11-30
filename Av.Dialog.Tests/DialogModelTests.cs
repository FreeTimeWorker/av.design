using Av.Dialog.Enums;
using Av.Dialog.Models;
using Xunit;

namespace Av.Dialog.Tests;

/// <summary>
/// Av.Dialog 纯数据模型测试（无 Avalonia UI 依赖，使用 [Fact]）。
/// </summary>
public class DialogModelTests
{
    [Fact]
    public void DialogButton_Ctor_Sets_Text_Result_IsPrimary()
    {
        var btn = new DialogButton("确定", DialogResult.OK, isPrimary: true);
        Assert.Equal("确定", btn.Text);
        Assert.Equal(DialogResult.OK, btn.Result);
        Assert.True(btn.IsPrimary);
    }

    [Fact]
    public void DialogButton_Ctor_Defaults_IsPrimary_False()
    {
        var btn = new DialogButton("取消", DialogResult.Cancel);
        Assert.False(btn.IsPrimary);
    }

    [Fact]
    public void DialogButton_Default_Ctor_Has_Empty_Text_And_No_Command()
    {
        var btn = new DialogButton();
        Assert.Equal(string.Empty, btn.Text);
        Assert.Null(btn.Command);
        Assert.Null(btn.CommandParameter);
    }

    [Fact]
    public void DialogOptions_Defaults_Are_All_Null()
    {
        var options = new DialogOptions();
        Assert.Null(options.Content);
        Assert.Null(options.Title);
        Assert.Null(options.Size);
        Assert.Null(options.CloseOnMask);
        Assert.Null(options.CloseOnEscape);
        Assert.Null(options.Buttons);
        Assert.Null(options.DefaultButton);
        Assert.Null(options.CancelButton);
        Assert.Null(options.ShowCloseButton);
    }

    [Fact]
    public void DialogOptions_Setters_Roundtrip()
    {
        var options = new DialogOptions
        {
            Content = "内容",
            Title = "标题",
            Size = DialogSize.LG,
            CloseOnMask = false,
            CloseOnEscape = false,
            Buttons = new System.Collections.Generic.List<DialogButton> { new("确定", DialogResult.OK) },
            DefaultButton = DialogResult.OK,
            CancelButton = DialogResult.Cancel,
            ShowCloseButton = false,
        };

        Assert.Equal("内容", options.Content);
        Assert.Equal("标题", options.Title);
        Assert.Equal(DialogSize.LG, options.Size);
        Assert.False(options.CloseOnMask);
        Assert.False(options.CloseOnEscape);
        Assert.Single(options.Buttons!);
        Assert.Equal(DialogResult.OK, options.DefaultButton);
        Assert.Equal(DialogResult.Cancel, options.CancelButton);
        Assert.False(options.ShowCloseButton);
    }

    [Fact]
    public void MessageBoxOptions_Defaults_Are_Consistent()
    {
        var options = new MessageBoxOptions();
        Assert.Equal(string.Empty, options.Message);
        Assert.Equal(MessageBoxType.Info, options.Type);
        Assert.Equal(MessageBoxButtons.OK, options.Buttons);
        Assert.Null(options.Title);
        Assert.Null(options.Icon);
        Assert.Null(options.ShowIcon);
        Assert.Null(options.Size);
        Assert.Null(options.CloseOnMask);
        Assert.Null(options.CloseOnEscape);
    }

    [Fact]
    public void DialogResult_Is_Flags_Enum()
    {
        var combined = DialogResult.OK | DialogResult.Cancel;
        Assert.True(combined.HasFlag(DialogResult.OK));
        Assert.True(combined.HasFlag(DialogResult.Cancel));
        Assert.False(combined.HasFlag(DialogResult.Yes));

        Assert.Equal(0, (int)DialogResult.None);
        Assert.Equal(1, (int)DialogResult.OK);
        Assert.Equal(2, (int)DialogResult.Cancel);
        Assert.Equal(4, (int)DialogResult.Yes);
        Assert.Equal(8, (int)DialogResult.No);
        Assert.Equal(16, (int)DialogResult.Close);
    }

    [Fact]
    public void DialogCloseReason_And_Size_Enum_Members()
    {
        Assert.Equal(6, System.Enum.GetValues<DialogCloseReason>().Length);
        Assert.Equal(4, System.Enum.GetValues<DialogSize>().Length);
        Assert.Equal(4, System.Enum.GetValues<MessageBoxType>().Length);
        Assert.Equal(4, System.Enum.GetValues<MessageBoxButtons>().Length);
    }
}
