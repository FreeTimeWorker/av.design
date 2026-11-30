using Av.Drawer.Enums;
using Av.Drawer.Models;
using Xunit;

namespace Av.Drawer.Tests;

/// <summary>
/// Av.Drawer 纯数据模型测试（无 Avalonia UI 依赖，使用 [Fact]）。
/// </summary>
public class DrawerModelTests
{
    [Fact]
    public void DrawerOptions_Defaults_Are_All_Null()
    {
        var options = new DrawerOptions();
        Assert.Null(options.Content);
        Assert.Null(options.Title);
        Assert.Null(options.Placement);
        Assert.Null(options.Size);
        Assert.Null(options.CloseOnMask);
        Assert.Null(options.CloseOnEscape);
        Assert.Null(options.HasMask);
        Assert.Null(options.IsPush);
        Assert.Null(options.ShowCloseButton);
    }

    [Fact]
    public void DrawerOptions_Setters_Roundtrip()
    {
        var options = new DrawerOptions
        {
            Content = "内容",
            Title = "标题",
            Placement = DrawerPlacement.Top,
            Size = 200,
            CloseOnMask = false,
            CloseOnEscape = false,
            HasMask = false,
            IsPush = true,
            ShowCloseButton = false,
        };

        Assert.Equal("内容", options.Content);
        Assert.Equal("标题", options.Title);
        Assert.Equal(DrawerPlacement.Top, options.Placement);
        Assert.Equal(200, options.Size);
        Assert.False(options.CloseOnMask);
        Assert.False(options.CloseOnEscape);
        Assert.False(options.HasMask);
        Assert.True(options.IsPush);
        Assert.False(options.ShowCloseButton);
    }

    [Fact]
    public void DrawerPlacement_Has_Four_Directions()
    {
        Assert.Equal(4, System.Enum.GetValues<DrawerPlacement>().Length);
        Assert.Equal(0, (int)DrawerPlacement.Left);
        Assert.Equal(1, (int)DrawerPlacement.Right);
        Assert.Equal(2, (int)DrawerPlacement.Top);
        Assert.Equal(3, (int)DrawerPlacement.Bottom);
    }

    [Fact]
    public void DrawerCloseReason_Has_Five_Members()
    {
        Assert.Equal(5, System.Enum.GetValues<DrawerCloseReason>().Length);
        Assert.Contains(DrawerCloseReason.CloseButton, System.Enum.GetValues<DrawerCloseReason>());
        Assert.Contains(DrawerCloseReason.Mask, System.Enum.GetValues<DrawerCloseReason>());
        Assert.Contains(DrawerCloseReason.Escape, System.Enum.GetValues<DrawerCloseReason>());
        Assert.Contains(DrawerCloseReason.Manual, System.Enum.GetValues<DrawerCloseReason>());
        Assert.Contains(DrawerCloseReason.Clear, System.Enum.GetValues<DrawerCloseReason>());
    }
}
