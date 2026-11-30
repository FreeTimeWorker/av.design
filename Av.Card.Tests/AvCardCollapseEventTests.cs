using Avalonia.Interactivity;
using Av.Card.Controls;
using Xunit;

namespace Av.Card.Tests;

/// <summary>
/// AvCard 折叠状态与事件测试（Av.Card.md §4 / §8.2 / §14 用例 8、11、13、15）。
/// <para>事件随 IsCollapsed 属性值变化同步触发、来源无关；无模板亦可断言（OnApplyTemplate 未命中 PART 时静默降级）。</para>
/// </summary>
public class AvCardCollapseEventTests
{
    [Fact]
    public void Collapsed_Raised_When_Collapsible_And_Toggled()
    {
        var card = new AvCard { IsCollapsible = true, IsCollapsed = false };
        RoutedEventArgs? captured = null;
        card.Collapsed += (_, e) => captured = e;

        card.IsCollapsed = true;

        Assert.NotNull(captured);
        Assert.Same(card, captured!.Source);
        Assert.True(card.IsCollapsed);
    }

    [Fact]
    public void Expanded_Raised_When_Toggled_Back()
    {
        var card = new AvCard { IsCollapsible = true, IsCollapsed = true };
        RoutedEventArgs? captured = null;
        card.Expanded += (_, e) => captured = e;

        card.IsCollapsed = false;

        Assert.NotNull(captured);
        Assert.Same(card, captured!.Source);
        Assert.False(card.IsCollapsed);
    }

    [Fact]
    public void No_Events_When_Not_Collapsible()
    {
        // Av.Card.md §8.2：IsCollapsible=false 时设置 IsCollapsed 不触发任何事件
        var card = new AvCard { IsCollapsible = false };
        var collapsed = 0;
        var expanded = 0;
        card.Collapsed += (_, _) => collapsed++;
        card.Expanded += (_, _) => expanded++;

        card.IsCollapsed = true;
        card.IsCollapsed = false;

        Assert.Equal(0, collapsed);
        Assert.Equal(0, expanded);
    }

    [Fact]
    public void Value_Retained_When_Not_Collapsible()
    {
        // Av.Card.md §8.2：非可折叠时 IsCollapsed 值保留（受控语义，不做隐式回写）
        var card = new AvCard { IsCollapsible = false };
        card.IsCollapsed = true;
        Assert.True(card.IsCollapsed);
        Assert.DoesNotContain(":collapsed", card.Classes); // 视觉不生效
    }

    [Fact]
    public void Same_Value_Assignment_Does_Not_Raise()
    {
        // Av.Card.md §4 触发语义 3：值未变化不触发
        var card = new AvCard { IsCollapsible = true, IsCollapsed = true };
        var collapsed = 0;
        var expanded = 0;
        card.Collapsed += (_, _) => collapsed++;
        card.Expanded += (_, _) => expanded++;

        card.IsCollapsed = true; // 重复赋相同值

        Assert.Equal(0, collapsed);
        Assert.Equal(0, expanded);
    }

    [Fact]
    public void Collapsible_Turned_Off_While_Collapsed_Clears_PseudoClass_Keeps_Value()
    {
        // Av.Card.md §8.2：IsCollapsible true→false（已折叠）→ :collapsed 取消，IsCollapsed 值保留
        var card = new AvCard { IsCollapsible = true, IsCollapsed = true };
        Assert.Contains(":collapsed", card.Classes);

        card.IsCollapsible = false;

        Assert.True(card.IsCollapsed);
        Assert.DoesNotContain(":collapsed", card.Classes);
    }

    [Fact]
    public void Events_Are_Source_Agnostic()
    {
        // Av.Card.md §4 触发语义 2：任何来源导致 IsCollapsed 变化均触发（此处为代码赋值）
        var card = new AvCard { IsCollapsible = true };
        RoutedEventArgs? collapsed = null;
        card.Collapsed += (_, e) => collapsed = e;

        card.SetValue(AvCard.IsCollapsedProperty, true);

        Assert.NotNull(collapsed);
        Assert.True(card.IsCollapsed);
    }

    [Fact]
    public void Event_And_State_Toggle_Round_Trip()
    {
        var card = new AvCard { IsCollapsible = true };
        var collapsed = 0;
        var expanded = 0;
        card.Collapsed += (_, _) => collapsed++;
        card.Expanded += (_, _) => expanded++;

        card.IsCollapsed = true;
        card.IsCollapsed = false;
        card.IsCollapsed = true;

        Assert.Equal(2, collapsed);
        Assert.Equal(1, expanded);
    }
}
