using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Av.Card.Controls;
using Av.Card.Enums;
using Xunit;

namespace Av.Card.Tests;

/// <summary>
/// AvCard 属性默认值测试（Av.Card.md §14 用例 1、2）。
/// <para>纯逻辑断言（无模板）。</para>
/// </summary>
public class AvCardDefaultsTests
{
    [Fact]
    public void Defaults_Are_As_Specified()
    {
        var card = new AvCard();

        Assert.Null(card.Header);
        Assert.Null(card.HeaderTemplate);
        Assert.Null(card.Footer);
        Assert.Null(card.FooterTemplate);
        Assert.Null(card.Extra);
        Assert.Null(card.ExtraTemplate);
        Assert.False(card.IsCollapsible);
        Assert.False(card.IsCollapsed);
        Assert.True(card.IsBordered);
        Assert.False(card.Hoverable);
        Assert.Equal(CardSize.MD, card.Size);
    }

    [Fact]
    public void Content_Inherited_From_ContentControl()
    {
        // Av.Card.md §2.2：Content / ContentTemplate 继承自 ContentControl
        var card = new AvCard();
        Assert.Null(card.Content);
        Assert.Null(card.ContentTemplate);

        var content = new object();
        card.Content = content;
        Assert.Same(content, card.Content);
    }

    [Fact]
    public void IsCollapsed_Is_TwoWay_Bindable()
    {
        // Av.Card.md §2.1：IsCollapsed 默认绑定模式 TwoWay（受控折叠）
        var metadata = AvCard.IsCollapsedProperty.GetMetadata(typeof(AvCard));
        Assert.Equal(BindingMode.TwoWay, metadata.DefaultBindingMode);
    }

    [Fact]
    public void Default_Pseudo_Classes()
    {
        var card = new AvCard();
        Assert.Contains(":size-md", card.Classes);
        Assert.Contains(":bordered", card.Classes);
        Assert.DoesNotContain(":collapsible", card.Classes);
        Assert.DoesNotContain(":collapsed", card.Classes);
        Assert.DoesNotContain(":hoverable", card.Classes);
        Assert.DoesNotContain(":has-header", card.Classes);
        Assert.DoesNotContain(":has-extra", card.Classes);
        Assert.DoesNotContain(":has-footer", card.Classes);
        Assert.DoesNotContain(":has-chrome", card.Classes); // Header/Extra/IsCollapsible 均空
    }
}
