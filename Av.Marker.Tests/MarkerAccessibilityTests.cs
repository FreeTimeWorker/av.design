using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Av.Marker.Controls;
using Xunit;

namespace Av.Marker.Tests;

/// <summary>AvTag/AvAvatar/AvBadge 名称、角色与关闭按钮命名测试（M16）。</summary>
[Collection("Avalonia")]
public class MarkerAccessibilityTests
{
    [AvaloniaFact]
    public void Tag_Avatar_And_Badge_Expose_Readable_Names()
    {
        var tag = new AvTag { Content = "已发布" };
        Assert.Equal("已发布", AutomationProperties.GetName(tag));
        tag.Content = "草稿";
        Assert.Equal("草稿", AutomationProperties.GetName(tag));
        AutomationProperties.SetName(tag, "自定义标签");
        tag.Content = "已归档";
        Assert.Equal("自定义标签", AutomationProperties.GetName(tag));

        var avatar = new AvAvatar { Text = "张三" };
        Assert.Equal("张三", AutomationProperties.GetName(avatar));
        Assert.Equal(AutomationControlType.Image, AutomationProperties.GetControlTypeOverride(avatar));
        var emptyAvatar = new AvAvatar();
        Assert.Equal("头像", AutomationProperties.GetName(emptyAvatar));

        var badge = new AvBadge { Value = 12 };
        Assert.Equal("12", AutomationProperties.GetName(badge));
        badge.Dot = true;
        Assert.Equal("通知", AutomationProperties.GetName(badge));
        AutomationProperties.SetName(badge, "未读消息");
        badge.Value = 13;
        Assert.Equal("未读消息", AutomationProperties.GetName(badge));
    }

    [AvaloniaFact]
    public void Tag_Close_Button_Is_Named_From_Content()
    {
        var tag = new AvTag { Content = "已发布", IsClosable = true };
        Button? closeButton = null;
        tag.Template = new FuncControlTemplate<AvTag>((_, scope) =>
        {
            closeButton = new Button { Name = "PART_CloseButton" };
            scope.Register("PART_CloseButton", closeButton);
            return new Border { Child = closeButton };
        });

        var window = new Window { Width = 200, Height = 80, Content = tag };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            Assert.NotNull(closeButton);
            Assert.Equal("移除标签 已发布", AutomationProperties.GetName(closeButton!));
            Assert.Equal("移除当前标签", AutomationProperties.GetHelpText(closeButton!));
            Assert.True(closeButton!.Focusable);
        }
        finally { window.Close(); }
    }
}
