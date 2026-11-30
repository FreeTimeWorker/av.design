using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Av.Card.Controls;
using Av.Theme.Runtime;
using Xunit;

namespace Av.Card.Tests;

/// <summary>
/// AvCard 折叠交互测试（Av.Card.md §8.1 / §9 / §14 用例 7、9、10、12、16）。
/// <para>需模板已应用（CardTestHost）：头部焦点链、点击区、键盘 Enter/Space、瞬时切换读屏隐藏。
/// 折叠动画本身不在 headless 下推进，动画过程不测；瞬时路径用 MotionScale=0 注入。</para>
/// </summary>
[Collection("Avalonia")]
public class AvCardInteractionTests
{
    private static readonly IPointer SharedPointer = new Pointer(1, PointerType.Mouse, isPrimary: true);
    private static readonly PointerPointProperties LeftRelease =
        new(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonReleased);

    [AvaloniaFact]
    public void Header_Focusable_Follows_IsCollapsible()
    {
        // Av.Card.md §9 规则 1：PART_Header.Focusable = IsTabStop = IsCollapsible
        var (card, _, parts) = CardTestHost.Host(c => c.IsCollapsible = true);
        Assert.True(parts.Header.Focusable);
        Assert.True(parts.Header.IsTabStop);

        card.IsCollapsible = false;
        Assert.False(parts.Header.Focusable);
        Assert.False(parts.Header.IsTabStop);
    }

    [AvaloniaFact]
    public void Click_Header_Area_Toggles_Collapse()
    {
        var (card, _, parts) = CardTestHost.Host(c => { c.IsCollapsible = true; c.IsCollapsed = false; });
        var collapsed = 0;
        card.Collapsed += (_, _) => collapsed++;

        parts.HeaderClickArea.RaiseEvent(new PointerReleasedEventArgs(
            source: parts.HeaderClickArea,
            pointer: SharedPointer,
            rootVisual: card,
            rootVisualPosition: new Point(1, 1),
            timestamp: 0,
            properties: LeftRelease,
            modifiers: KeyModifiers.None,
            initialPressMouseButton: MouseButton.Left));
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        Assert.True(card.IsCollapsed);
        Assert.Equal(1, collapsed);
    }

    [AvaloniaFact]
    public void Click_When_Not_Collapsible_Does_Nothing()
    {
        // Av.Card.md §8.2：非可折叠时点击无任何效果
        var (card, _, parts) = CardTestHost.Host(); // IsCollapsible=false
        var collapsed = 0;
        card.Collapsed += (_, _) => collapsed++;

        parts.HeaderClickArea.RaiseEvent(new PointerReleasedEventArgs(
            source: parts.HeaderClickArea,
            pointer: SharedPointer,
            rootVisual: card,
            rootVisualPosition: new Point(1, 1),
            timestamp: 0,
            properties: LeftRelease,
            modifiers: KeyModifiers.None,
            initialPressMouseButton: MouseButton.Left));
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        Assert.False(card.IsCollapsed);
        Assert.Equal(0, collapsed);
    }

    [AvaloniaFact]
    public void Enter_Key_On_Header_Toggles_Collapse()
    {
        // Av.Card.md §9：头部聚焦时 Enter 切换折叠
        var (card, _, parts) = CardTestHost.Host(c => { c.IsCollapsible = true; c.IsCollapsed = false; });
        var collapsed = 0;
        card.Collapsed += (_, _) => collapsed++;

        CardTestHost.RaiseHeaderKey(parts.Header, Key.Enter);

        Assert.True(card.IsCollapsed);
        Assert.Equal(1, collapsed);

        var expanded = 0;
        card.Expanded += (_, _) => expanded++;
        CardTestHost.RaiseHeaderKey(parts.Header, Key.Enter);

        Assert.False(card.IsCollapsed);
        Assert.Equal(1, expanded);
    }

    [AvaloniaFact]
    public void Space_Key_On_Header_Toggles_Collapse()
    {
        var (card, _, parts) = CardTestHost.Host(c => { c.IsCollapsible = true; c.IsCollapsed = false; });

        CardTestHost.RaiseHeaderKey(parts.Header, Key.Space);

        Assert.True(card.IsCollapsed);
    }

    [AvaloniaFact]
    public void Enter_On_Header_Ignored_When_Not_Collapsible()
    {
        var (card, _, parts) = CardTestHost.Host(); // IsCollapsible=false
        var collapsed = 0;
        card.Collapsed += (_, _) => collapsed++;

        CardTestHost.RaiseHeaderKey(parts.Header, Key.Enter);

        Assert.False(card.IsCollapsed);
        Assert.Equal(0, collapsed);
    }

    [AvaloniaFact]
    public void Instant_Path_Collapse_Hides_ContentPresenter()
    {
        // Av.Card.md §8.3：MotionScale=0 瞬时切换，折叠后 PART_ContentPresenter.IsVisible=false（读屏隐藏）
        var original = ThemeManager.Instance.MotionScale;
        try
        {
            ThemeManager.Instance.SetMotionScale(0);
            var (card, _, parts) = CardTestHost.Host(c => { c.IsCollapsible = true; c.IsCollapsed = false; });
            Assert.True(parts.ContentPresenter.IsVisible);

            card.IsCollapsed = true;

            Assert.False(parts.ContentPresenter.IsVisible);
        }
        finally
        {
            ThemeManager.Instance.SetMotionScale(original);
        }
    }

    [AvaloniaFact]
    public void Instant_Path_Expand_Restores_ContentPresenter()
    {
        var original = ThemeManager.Instance.MotionScale;
        try
        {
            ThemeManager.Instance.SetMotionScale(0);
            var (card, _, parts) = CardTestHost.Host(c => { c.IsCollapsible = true; c.IsCollapsed = true; });
            Assert.False(parts.ContentPresenter.IsVisible);

            card.IsCollapsed = false;

            Assert.True(parts.ContentPresenter.IsVisible);
        }
        finally
        {
            ThemeManager.Instance.SetMotionScale(original);
        }
    }

    [AvaloniaFact]
    public void Animated_Path_Keeps_State_And_Events()
    {
        // 默认 MotionScale=1：动画异步推进（headless 不推进），只断言状态与事件（Av.Card.md §8.4）
        var (card, _, parts) = CardTestHost.Host(c => { c.IsCollapsible = true; c.IsCollapsed = false; });
        var collapsed = 0;
        card.Collapsed += (_, _) => collapsed++;

        card.IsCollapsed = true;

        Assert.True(card.IsCollapsed);
        Assert.Contains(":collapsed", card.Classes);
        Assert.Equal(1, collapsed);
    }
}
