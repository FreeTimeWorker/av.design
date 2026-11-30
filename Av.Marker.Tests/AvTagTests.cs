using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Marker.Controls;
using Av.Marker.Enums;
using Xunit;

namespace Av.Marker.Tests;

/// <summary>
/// AvTag 契约测试：默认值、伪类、Closed 路由事件与关闭自动移除流程。
/// <para>详细规格：<c>Av.Marker.md</c> §2.1 / §4.1 / §8.1。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTagTests
{
    #region 默认值

    [AvaloniaFact]
    public void Content_Default_Is_Null()
    {
        var tag = new AvTag();
        Assert.Null(tag.Content);
    }

    [AvaloniaFact]
    public void Color_Default_Is_Null()
    {
        var tag = new AvTag();
        Assert.Null(tag.Color);
    }

    [AvaloniaFact]
    public void IsClosable_Default_Is_False()
    {
        var tag = new AvTag();
        Assert.False(tag.IsClosable);
    }

    [AvaloniaFact]
    public void Variant_Default_Is_Solid()
    {
        var tag = new AvTag();
        Assert.Equal(TagVariant.Solid, tag.Variant);
    }

    [AvaloniaFact]
    public void Size_Default_Is_MD()
    {
        var tag = new AvTag();
        Assert.Equal(TagSize.MD, tag.Size);
    }

    [AvaloniaFact]
    public void Focusable_Default_Is_False()
    {
        var tag = new AvTag();
        Assert.False(tag.Focusable);
    }

    [AvaloniaFact]
    public void Content_Set_Persists()
    {
        var tag = new AvTag { Content = "进行中" };
        Assert.Equal("进行中", tag.Content);
    }

    #endregion

    #region 伪类

    [AvaloniaFact]
    public void Default_PseudoClasses()
    {
        var tag = new AvTag();
        Assert.Contains(":size-md", tag.Classes);
        Assert.Contains(":variant-solid", tag.Classes);
        Assert.DoesNotContain(":closable", tag.Classes);
        Assert.DoesNotContain(":has-color", tag.Classes);
        Assert.DoesNotContain(":size-xs", tag.Classes);
        Assert.DoesNotContain(":variant-outline", tag.Classes);
    }

    [AvaloniaFact]
    public void Size_Switch_Updates_PseudoClasses()
    {
        var tag = new AvTag { Size = TagSize.XS };
        Assert.Contains(":size-xs", tag.Classes);
        Assert.DoesNotContain(":size-md", tag.Classes);

        tag.Size = TagSize.SM;
        Assert.Contains(":size-sm", tag.Classes);
        Assert.DoesNotContain(":size-xs", tag.Classes);

        tag.Size = TagSize.LG;
        Assert.Contains(":size-lg", tag.Classes);
        Assert.DoesNotContain(":size-sm", tag.Classes);
    }

    [AvaloniaFact]
    public void Variant_Switch_Updates_PseudoClasses()
    {
        var tag = new AvTag { Variant = TagVariant.Outline };
        Assert.Contains(":variant-outline", tag.Classes);
        Assert.DoesNotContain(":variant-solid", tag.Classes);

        tag.Variant = TagVariant.Soft;
        Assert.Contains(":variant-soft", tag.Classes);
        Assert.DoesNotContain(":variant-outline", tag.Classes);

        tag.Variant = TagVariant.Solid;
        Assert.Contains(":variant-solid", tag.Classes);
        Assert.DoesNotContain(":variant-soft", tag.Classes);
    }

    [AvaloniaFact]
    public void IsClosable_Toggles_Closable_PseudoClass()
    {
        var tag = new AvTag { IsClosable = true };
        Assert.Contains(":closable", tag.Classes);

        tag.IsClosable = false;
        Assert.DoesNotContain(":closable", tag.Classes);
    }

    [AvaloniaFact]
    public void Color_Updates_HasColor_PseudoClass()
    {
        var tag = new AvTag { Color = Avalonia.Media.Brushes.Red };
        Assert.Contains(":has-color", tag.Classes);

        tag.Color = null;
        Assert.DoesNotContain(":has-color", tag.Classes);
    }

    #endregion

    #region Closed 路由事件元数据

    [AvaloniaFact]
    public void ClosedEvent_Is_Bubble_RoutedEvent_Of_AvTag()
    {
        Assert.Equal("Closed", AvTag.ClosedEvent.Name);
        Assert.Equal(RoutingStrategies.Bubble, AvTag.ClosedEvent.RoutingStrategies);
        Assert.Equal(typeof(AvTag), AvTag.ClosedEvent.OwnerType);
        Assert.Equal(typeof(RoutedEventArgs), AvTag.ClosedEvent.EventArgsType);
    }

    #endregion

    #region 关闭流程（模板应用后模拟点击关闭按钮）

    /// <summary>
    /// 创建带最小模板（PART_Root / PART_Content / PART_CloseButton）的 AvTag。
    /// 注意：模板构建器在控件挂载（window.Show）时才执行，故关闭按钮须在挂载后经可视树查找。
    /// </summary>
    private static AvTag CreateTagWithTemplate()
    {
        return new AvTag
        {
            IsClosable = true,
            Template = new FuncControlTemplate<AvTag>((t, scope) =>
            {
                var content = new ContentPresenter();
                scope.Register(TagParts.Content, content);
                var closeButton = new Button();
                scope.Register(TagParts.CloseButton, closeButton);
                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
                grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
                grid.Children.Add(content);
                grid.Children.Add(closeButton);
                var root = new Border { Child = grid };
                scope.Register(TagParts.Root, root);
                return root;
            }),
        };
    }

    /// <summary>挂载后从可视树查找唯一 Button（即 PART_CloseButton）。</summary>
    private static Button FindCloseButton(AvTag tag)
        => tag.GetVisualDescendants().OfType<Button>().Single();

    private static void Click(Button button)
    {
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void CloseButton_Click_Raises_Closed_Event_With_Tag_Source()
    {
        var tag = CreateTagWithTemplate();
        var window = new Window { Content = tag };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var closeButton = FindCloseButton(tag);

        RoutedEventArgs? captured = null;
        tag.Closed += (_, e) => captured = e;

        Click(closeButton);

        Assert.NotNull(captured);
        Assert.Same(tag, captured!.Source);
        Assert.Same(AvTag.ClosedEvent, captured.RoutedEvent);
    }

    [AvaloniaFact]
    public void Close_Unhandled_Removes_Tag_From_Panel()
    {
        var tag = CreateTagWithTemplate();
        var panel = new StackPanel();
        panel.Children.Add(tag);
        var window = new Window { Content = panel };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var closeButton = FindCloseButton(tag);
        Assert.Contains(tag, panel.Children);

        Click(closeButton);

        Assert.DoesNotContain(tag, panel.Children);
        Assert.True(tag.IsVisible); // 移除成功，不触发隐藏兜底
    }

    [AvaloniaFact]
    public void Close_Handled_Does_Not_Remove_Tag()
    {
        var tag = CreateTagWithTemplate();
        var panel = new StackPanel();
        panel.Children.Add(tag);
        var window = new Window { Content = panel };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var closeButton = FindCloseButton(tag);

        // 业务方接管：设置 e.Handled = true → 组件不做自动移除
        tag.Closed += (_, e) => e.Handled = true;

        Click(closeButton);

        Assert.Contains(tag, panel.Children);
    }

    [AvaloniaFact]
    public void Close_Removes_From_ContentControl_Content()
    {
        var tag = CreateTagWithTemplate();
        var window = new Window { Content = tag };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var closeButton = FindCloseButton(tag);
        Assert.Same(tag, window.Content);

        Click(closeButton);

        // Window 是 ContentControl，Content == tag → 移除内容
        Assert.Null(window.Content);
    }

    [AvaloniaFact]
    public void Close_Falls_Back_To_IsVisible_False_When_No_Removable_Parent()
    {
        var tag = CreateTagWithTemplate();
        // Border(Decorator) 既不是 Panel 也不是 ContentControl/ContentPresenter → 兜底隐藏
        var decorator = new Border { Child = tag };
        var window = new Window { Content = decorator };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var closeButton = FindCloseButton(tag);
        Assert.True(tag.IsVisible);

        Click(closeButton);

        Assert.False(tag.IsVisible);
    }

    #endregion
}
