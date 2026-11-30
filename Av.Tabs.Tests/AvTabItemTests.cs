using Av.Tabs.Controls;
using Xunit;

namespace Av.Tabs.Tests;

/// <summary>
/// AvTabItem 属性默认值与独立状态测试（Av.Tabs.md §2.3 / §7.2）。
/// <para>不依赖宿主 AvTabs 的项级逻辑：默认值、:disabled 伪类（IsDisabled / IsEnabled）。</para>
/// </summary>
public class AvTabItemTests
{
    [Fact]
    public void Defaults_Are_As_Specified()
    {
        var item = new AvTabItem();

        Assert.Null(item.Header);
        Assert.Null(item.Icon);
        Assert.Null(item.Content);
        Assert.True(item.IsClosable);
        Assert.False(item.IsDisabled);
        Assert.False(item.IsSelected); // 只读 Direct，默认 false
        Assert.True(item.Focusable); // Av.Tabs.md §9：项为键盘焦点单元
    }

    [Fact]
    public void IsDisabled_Updates_Disabled_PseudoClass()
    {
        var item = new AvTabItem();
        Assert.DoesNotContain(":disabled", item.Classes);

        item.IsDisabled = true;
        Assert.Contains(":disabled", item.Classes);

        item.IsDisabled = false;
        Assert.DoesNotContain(":disabled", item.Classes);
    }

    [Fact]
    public void IsEnabled_False_Also_Sets_Disabled_PseudoClass()
    {
        // Av.Tabs.md §7.2：:disabled = IsDisabled || !IsEnabled
        var item = new AvTabItem { IsEnabled = false };
        Assert.Contains(":disabled", item.Classes);
    }
}
