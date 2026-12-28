using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Empty.Controls;
using Xunit;

namespace Av.Empty.Tests;

/// <summary>AvEmpty 描述、图标与操作按钮插槽及属性变化测试（M19）。</summary>
[Collection("Avalonia")]
public class EmptyInteractionTests
{
    private static void EnsureThemeLoaded()
    {
        var styles = (Avalonia.Styling.Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.Empty/Themes/Generic.axaml"));
        Application.Current!.Styles.Add(styles);
    }

    private static Window Mount(Control content)
    {
        var window = new Window { Width = 400, Height = 300, Content = content };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    [AvaloniaFact]
    public void Description_Change_Updates_Rendered_Text_And_Pseudo_Classes()
    {
        EnsureThemeLoaded();
        var empty = new AvEmpty { Description = "暂无数据" };
        var window = Mount(empty);
        try
        {
            var text = empty.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == "暂无数据");
            Assert.Contains(":has-description", empty.Classes);

            empty.Description = "没有匹配的记录";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("没有匹配的记录", text.Text);
            Assert.Contains(":has-description", empty.Classes);

            empty.Description = null;
            Dispatcher.UIThread.RunJobs();
            Assert.Null(text.Text);
            Assert.Contains(":no-description", empty.Classes);
            Assert.DoesNotContain(":has-description", empty.Classes);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Icon_Slot_Renders_And_Replaces_On_Change()
    {
        EnsureThemeLoaded();
        var firstIcon = new TextBlock { Text = "📭" };
        var empty = new AvEmpty { Description = "暂无数据", Icon = firstIcon };
        var window = Mount(empty);
        try
        {
            Assert.Contains(firstIcon, empty.GetVisualDescendants());
            Assert.True(firstIcon.IsEffectivelyVisible);

            var secondIcon = new Border { Width = 24, Height = 24 };
            empty.Icon = secondIcon;
            Dispatcher.UIThread.RunJobs();

            Assert.DoesNotContain(firstIcon, empty.GetVisualDescendants());
            Assert.Contains(secondIcon, empty.GetVisualDescendants());
            Assert.True(secondIcon.IsEffectivelyVisible);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Content_Action_Button_Slot_Renders_And_Updates()
    {
        EnsureThemeLoaded();
        var actionButton = new Button { Content = "新建一条" };
        var empty = new AvEmpty { Description = "暂无数据", Content = actionButton };
        var window = Mount(empty);
        try
        {
            Assert.Contains(actionButton, empty.GetVisualDescendants());
            Assert.True(actionButton.IsEffectivelyVisible);
            Assert.True(actionButton.IsEffectivelyEnabled);

            var replacement = new Button { Content = "刷新列表" };
            empty.Content = replacement;
            Dispatcher.UIThread.RunJobs();

            Assert.DoesNotContain(actionButton, empty.GetVisualDescendants());
            Assert.Contains(replacement, empty.GetVisualDescendants());

            empty.Content = null;
            Dispatcher.UIThread.RunJobs();
            Assert.DoesNotContain(replacement, empty.GetVisualDescendants());
        }
        finally
        {
            window.Close();
        }
    }
}
