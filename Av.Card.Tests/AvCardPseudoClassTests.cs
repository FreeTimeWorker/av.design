using Av.Card.Controls;
using Av.Card.Enums;
using Xunit;

namespace Av.Card.Tests;

/// <summary>
/// AvCard 伪类映射测试（Av.Card.md §7）。
/// <para>UpdatePseudoClasses 在构造与相关属性变化时刷新，纯逻辑断言。</para>
/// </summary>
public class AvCardPseudoClassTests
{
    [Fact]
    public void Size_Changes_Update_Pseudo_Classes_Uniquely()
    {
        var card = new AvCard();

        card.Size = CardSize.XS;
        Assert.Contains(":size-xs", card.Classes);
        Assert.DoesNotContain(":size-md", card.Classes);

        card.Size = CardSize.SM;
        Assert.Contains(":size-sm", card.Classes);

        card.Size = CardSize.LG;
        Assert.Contains(":size-lg", card.Classes);
        Assert.DoesNotContain(":size-sm", card.Classes);

        card.Size = CardSize.MD;
        Assert.Contains(":size-md", card.Classes);
        Assert.DoesNotContain(":size-lg", card.Classes);
    }

    [Fact]
    public void IsBordered_Toggles_Bordered_And_Borderless()
    {
        var card = new AvCard();
        Assert.Contains(":bordered", card.Classes);
        Assert.DoesNotContain(":borderless", card.Classes);

        card.IsBordered = false;
        Assert.Contains(":borderless", card.Classes);
        Assert.DoesNotContain(":bordered", card.Classes);

        card.IsBordered = true;
        Assert.Contains(":bordered", card.Classes);
        Assert.DoesNotContain(":borderless", card.Classes);
    }

    [Fact]
    public void Hoverable_Updates_PseudoClass()
    {
        var card = new AvCard();
        Assert.DoesNotContain(":hoverable", card.Classes);

        card.Hoverable = true;
        Assert.Contains(":hoverable", card.Classes);

        card.Hoverable = false;
        Assert.DoesNotContain(":hoverable", card.Classes);
    }

    [Fact]
    public void IsCollapsible_Updates_Collapsible_And_HasChrome()
    {
        var card = new AvCard();
        card.IsCollapsible = true;
        Assert.Contains(":collapsible", card.Classes);
        Assert.Contains(":has-chrome", card.Classes); // §7.1：仅 IsCollapsible 也构成 chrome

        card.IsCollapsible = false;
        Assert.DoesNotContain(":collapsible", card.Classes);
        Assert.DoesNotContain(":has-chrome", card.Classes);
    }

    [Fact]
    public void Collapsed_PseudoClass_Requires_Collapsible_And_IsCollapsed()
    {
        // Av.Card.md §7.1：:collapsed 要求 IsCollapsible && IsCollapsed 同时成立
        var card = new AvCard { IsCollapsible = false, IsCollapsed = true };
        Assert.DoesNotContain(":collapsed", card.Classes);

        card.IsCollapsible = true;
        Assert.Contains(":collapsed", card.Classes);

        card.IsCollapsed = false;
        Assert.DoesNotContain(":collapsed", card.Classes);
    }

    [Fact]
    public void Header_Extra_Footer_Update_Has_Pseudo_Classes()
    {
        var card = new AvCard();
        Assert.DoesNotContain(":has-header", card.Classes);
        Assert.DoesNotContain(":has-extra", card.Classes);
        Assert.DoesNotContain(":has-footer", card.Classes);
        Assert.DoesNotContain(":has-chrome", card.Classes);

        card.Header = "标题";
        Assert.Contains(":has-header", card.Classes);
        Assert.Contains(":has-chrome", card.Classes);

        card.Extra = "操作";
        Assert.Contains(":has-extra", card.Classes);

        card.Footer = "底部";
        Assert.Contains(":has-footer", card.Classes);

        card.Header = null;
        card.Extra = null;
        card.Footer = null;
        Assert.DoesNotContain(":has-header", card.Classes);
        Assert.DoesNotContain(":has-extra", card.Classes);
        Assert.DoesNotContain(":has-footer", card.Classes);
        Assert.DoesNotContain(":has-chrome", card.Classes);
    }

    [Fact]
    public void HasChrome_True_With_Only_Extra()
    {
        // Av.Card.md §17 Q4：无 Header 但有 Extra → 头部行仍显示
        var card = new AvCard { Extra = "编辑" };
        Assert.Contains(":has-extra", card.Classes);
        Assert.Contains(":has-chrome", card.Classes);
        Assert.DoesNotContain(":has-header", card.Classes);
    }
}
