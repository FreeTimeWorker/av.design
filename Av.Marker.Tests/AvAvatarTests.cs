using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Av.Marker.Controls;
using Av.Marker.Enums;
using Xunit;

namespace Av.Marker.Tests;

/// <summary>
/// AvAvatar 契约测试：默认值、内容模式伪类（:has-source / :has-icon / :has-text）与尺寸/形状伪类。
/// <para>详细规格：<c>Av.Marker.md</c> §2.4 / §8.3 —— 内容优先级 Source &gt; Icon &gt; Text。</para>
/// </summary>
[Collection("Avalonia")]
public class AvAvatarTests
{
    private static IImage MakeImage()
        => new DrawingImage { Drawing = new GeometryDrawing { Geometry = new RectangleGeometry(new Rect(0, 0, 10, 10)), Brush = Brushes.Red } };

    private static Geometry MakeGeometry()
        => new RectangleGeometry(new Rect(0, 0, 10, 10));

    #region 默认值

    [AvaloniaFact]
    public void Source_Default_Is_Null()
    {
        var avatar = new AvAvatar();
        Assert.Null(avatar.Source);
    }

    [AvaloniaFact]
    public void Icon_Default_Is_Null()
    {
        var avatar = new AvAvatar();
        Assert.Null(avatar.Icon);
    }

    [AvaloniaFact]
    public void Text_Default_Is_Null()
    {
        var avatar = new AvAvatar();
        Assert.Null(avatar.Text);
    }

    [AvaloniaFact]
    public void Size_Default_Is_MD()
    {
        var avatar = new AvAvatar();
        Assert.Equal(AvatarSize.MD, avatar.Size);
    }

    [AvaloniaFact]
    public void Shape_Default_Is_Circle()
    {
        var avatar = new AvAvatar();
        Assert.Equal(AvatarShape.Circle, avatar.Shape);
    }

    [AvaloniaFact]
    public void Color_Default_Is_Null()
    {
        var avatar = new AvAvatar();
        Assert.Null(avatar.Color);
    }

    [AvaloniaFact]
    public void Focusable_Default_Is_False()
    {
        var avatar = new AvAvatar();
        Assert.False(avatar.Focusable);
    }

    #endregion

    #region 内容模式伪类（§8.3）

    [AvaloniaFact]
    public void Empty_Avatar_Has_No_Content_PseudoClass()
    {
        var avatar = new AvAvatar();
        Assert.DoesNotContain(":has-source", avatar.Classes);
        Assert.DoesNotContain(":has-icon", avatar.Classes);
        Assert.DoesNotContain(":has-text", avatar.Classes);
    }

    [AvaloniaFact]
    public void Text_Mode_Sets_HasText()
    {
        var avatar = new AvAvatar { Text = "张三" };
        Assert.Contains(":has-text", avatar.Classes);
        Assert.DoesNotContain(":has-source", avatar.Classes);
        Assert.DoesNotContain(":has-icon", avatar.Classes);
    }

    [AvaloniaFact]
    public void Icon_Mode_Sets_HasIcon()
    {
        var avatar = new AvAvatar { Icon = MakeGeometry() };
        Assert.Contains(":has-icon", avatar.Classes);
        Assert.DoesNotContain(":has-text", avatar.Classes);
        Assert.DoesNotContain(":has-source", avatar.Classes);
    }

    [AvaloniaFact]
    public void Source_Mode_Sets_HasSource()
    {
        var avatar = new AvAvatar { Source = MakeImage() };
        Assert.Contains(":has-source", avatar.Classes);
        Assert.DoesNotContain(":has-icon", avatar.Classes);
        Assert.DoesNotContain(":has-text", avatar.Classes);
    }

    [AvaloniaFact]
    public void Source_Takes_Priority_Over_Icon()
    {
        var avatar = new AvAvatar { Icon = MakeGeometry(), Source = MakeImage() };
        Assert.Contains(":has-source", avatar.Classes);
        Assert.DoesNotContain(":has-icon", avatar.Classes);
        Assert.DoesNotContain(":has-text", avatar.Classes);
    }

    [AvaloniaFact]
    public void Icon_Takes_Priority_Over_Text()
    {
        var avatar = new AvAvatar { Icon = MakeGeometry(), Text = "张三" };
        Assert.Contains(":has-icon", avatar.Classes);
        Assert.DoesNotContain(":has-text", avatar.Classes);
        Assert.DoesNotContain(":has-source", avatar.Classes);
    }

    [AvaloniaFact]
    public void Source_Takes_Priority_Over_Text()
    {
        var avatar = new AvAvatar { Source = MakeImage(), Text = "张三" };
        Assert.Contains(":has-source", avatar.Classes);
        Assert.DoesNotContain(":has-text", avatar.Classes);
        Assert.DoesNotContain(":has-icon", avatar.Classes);
    }

    [AvaloniaFact]
    public void Text_Mode_Removed_When_Text_Cleared()
    {
        var avatar = new AvAvatar { Text = "张三" };
        Assert.Contains(":has-text", avatar.Classes);

        avatar.Text = null;
        Assert.DoesNotContain(":has-text", avatar.Classes);
    }

    [AvaloniaFact]
    public void Empty_String_Text_Is_Not_Text_Mode()
    {
        var avatar = new AvAvatar { Text = string.Empty };
        Assert.DoesNotContain(":has-text", avatar.Classes);
    }

    #endregion

    #region 尺寸 / 形状伪类

    [AvaloniaFact]
    public void Default_PseudoClasses_Are_MD_Circle()
    {
        var avatar = new AvAvatar();
        Assert.Contains(":size-md", avatar.Classes);
        Assert.Contains(":shape-circle", avatar.Classes);
        Assert.DoesNotContain(":shape-square", avatar.Classes);
    }

    [AvaloniaFact]
    public void Size_Switch_Updates_PseudoClasses()
    {
        var avatar = new AvAvatar { Size = AvatarSize.XS };
        Assert.Contains(":size-xs", avatar.Classes);
        Assert.DoesNotContain(":size-md", avatar.Classes);

        avatar.Size = AvatarSize.SM;
        Assert.Contains(":size-sm", avatar.Classes);

        avatar.Size = AvatarSize.LG;
        Assert.Contains(":size-lg", avatar.Classes);
        Assert.DoesNotContain(":size-sm", avatar.Classes);
    }

    [AvaloniaFact]
    public void Shape_Square_Updates_PseudoClasses()
    {
        var avatar = new AvAvatar { Shape = AvatarShape.Square };
        Assert.Contains(":shape-square", avatar.Classes);
        Assert.DoesNotContain(":shape-circle", avatar.Classes);
    }

    [AvaloniaFact]
    public void Color_Sets_HasColor_PseudoClass()
    {
        var avatar = new AvAvatar { Color = Brushes.Red };
        Assert.Contains(":has-color", avatar.Classes);

        avatar.Color = null;
        Assert.DoesNotContain(":has-color", avatar.Classes);
    }

    #endregion

    #region 首字符提取（模板应用后 PART_Text）

    /// <summary>
    /// Text 模式取 <c>Text.ToString()</c> 的首字符（"张三" → "张"，§2.4）。
    /// 模板构建器在挂载时执行，故在 Show 之后经闭包读取 PART_Text。
    /// </summary>
    [AvaloniaFact]
    public void Text_Mode_Shows_First_Character_In_PartText()
    {
        TextBlock? partText = null;
        var avatar = new AvAvatar
        {
            Text = "张三",
            Template = new FuncControlTemplate<AvAvatar>((a, scope) =>
            {
                partText = new TextBlock();
                scope.Register(AvatarParts.Text, partText);
                var root = new Border { Child = partText };
                scope.Register(AvatarParts.Root, root);
                return root;
            }),
        };
        var window = new Window { Content = avatar };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.NotNull(partText);
        Assert.Equal("张", partText!.Text);
    }

    [AvaloniaFact]
    public void Text_Change_Updates_PartText_First_Character()
    {
        TextBlock? partText = null;
        var avatar = new AvAvatar
        {
            Template = new FuncControlTemplate<AvAvatar>((a, scope) =>
            {
                partText = new TextBlock();
                scope.Register(AvatarParts.Text, partText);
                var root = new Border { Child = partText };
                scope.Register(AvatarParts.Root, root);
                return root;
            }),
        };
        var window = new Window { Content = avatar };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        avatar.Text = "李四";
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("李", partText!.Text);
    }

    #endregion
}
