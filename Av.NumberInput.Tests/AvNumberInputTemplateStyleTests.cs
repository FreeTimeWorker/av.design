using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.NumberInput.Controls;
using Av.TextBox.Controls;
using Av.TextBox.Enums;
using Xunit;

namespace Av.NumberInput.Tests;

/// <summary>
/// AvNumberInput 模板内部 AvTextBox 的样式装配测试：尺寸档位与透明外框不被 AvTextBox 自身样式覆盖。
/// </summary>
[Collection("Avalonia")]
public class AvNumberInputTemplateStyleTests
{
    private static void EnsureStylesLoaded()
    {
        // 与 AvDesignHost.ComponentStyles 相同顺序：AvTextBox 先注册、AvNumberInput 后注册（后者覆盖前者）。
        Application.Current!.Styles.Add((IStyle)AvaloniaXamlLoader.Load(new Uri("avares://Av.TextBox/Themes/Generic.axaml")));
        Application.Current!.Styles.Add((IStyle)AvaloniaXamlLoader.Load(new Uri("avares://Av.NumberInput/Themes/Generic.axaml")));
    }

    [AvaloniaTheory]
    [InlineData(TextBoxSize.XS, 24, 12)]
    [InlineData(TextBoxSize.SM, 28, 13)]
    [InlineData(TextBoxSize.MD, 32, 14)]
    [InlineData(TextBoxSize.LG, 40, 16)]
    public void InnerTextBox_MatchesOuterSize_AndDrawsNoOwnChrome(TextBoxSize size, double expectedHeight, double expectedFontSize)
    {
        EnsureStylesLoaded();
        var input = new AvNumberInput { Size = size, Width = 200 };
        var window = new Window { Width = 400, Height = 200, Content = input };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var inner = input.GetVisualDescendants().OfType<AvTextBox>().First(tb => tb.Name == "PART_TextBox");

        Assert.Equal(expectedHeight, input.Bounds.Height);
        Assert.Equal(expectedHeight, inner.Bounds.Height);
        Assert.Equal(expectedFontSize, inner.FontSize);
        Assert.Equal(size, inner.Size);
        Assert.Equal(0, inner.BorderThickness.Left);
        Assert.Equal(0, inner.BorderThickness.Top);
        var background = Assert.IsAssignableFrom<ISolidColorBrush>(inner.Background);
        Assert.Equal(0, background.Color.A);

        window.Close();
    }
}
