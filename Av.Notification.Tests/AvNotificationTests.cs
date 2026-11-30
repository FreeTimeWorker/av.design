using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Notification.Controls;
using Av.Notification.Enums;
using Xunit;

namespace Av.Notification.Tests;

/// <summary>
/// AvNotification 控件属性默认值测试（Av.Notification.md §2.1）。
/// </summary>
[Collection("Avalonia")]
public class AvNotificationPropertyDefaultsTests
{
    [AvaloniaFact]
    public void Title_Defaults_To_Null()
    {
        var n = new AvNotification();
        Assert.Null(n.Title);
    }

    [AvaloniaFact]
    public void Message_Defaults_To_Null()
    {
        var n = new AvNotification();
        Assert.Null(n.Message);
    }

    [AvaloniaFact]
    public void Type_Defaults_To_Info()
    {
        var n = new AvNotification();
        Assert.Equal(NotificationType.Info, n.Type);
    }

    [AvaloniaFact]
    public void ShowClose_Defaults_To_True()
    {
        var n = new AvNotification();
        Assert.True(n.ShowClose);
    }

    [AvaloniaFact]
    public void Duration_Defaults_To_4500()
    {
        var n = new AvNotification();
        Assert.Equal(4500, n.Duration);
    }

    [AvaloniaFact]
    public void NotificationId_Defaults_To_Null()
    {
        var n = new AvNotification();
        Assert.Null(n.NotificationId);
    }
}

/// <summary>
/// AvNotification 伪类测试（§7，:type-* 互斥）。
/// </summary>
[Collection("Avalonia")]
public class AvNotificationPseudoClassTests
{
    [AvaloniaFact]
    public void Default_Type_Info_Sets_Only_TypeInfo()
    {
        var n = new AvNotification();
        Assert.Contains(":type-info", n.Classes);
        Assert.DoesNotContain(":type-success", n.Classes);
        Assert.DoesNotContain(":type-warning", n.Classes);
        Assert.DoesNotContain(":type-error", n.Classes);
    }

    [AvaloniaFact]
    public void Type_Changes_Are_MutuallyExclusive()
    {
        var n = new AvNotification();

        n.Type = NotificationType.Success;
        Assert.Contains(":type-success", n.Classes);
        Assert.DoesNotContain(":type-info", n.Classes);

        n.Type = NotificationType.Warning;
        Assert.Contains(":type-warning", n.Classes);
        Assert.DoesNotContain(":type-success", n.Classes);

        n.Type = NotificationType.Error;
        Assert.Contains(":type-error", n.Classes);
        Assert.DoesNotContain(":type-warning", n.Classes);

        n.Type = NotificationType.Info;
        Assert.Contains(":type-info", n.Classes);
        Assert.DoesNotContain(":type-error", n.Classes);
    }
}

/// <summary>
/// AvNotification.Close() 契约测试（§4）：触发 Closed（Bubble），幂等。
/// </summary>
[Collection("Avalonia")]
public class AvNotificationCloseContractTests
{
    [AvaloniaFact]
    public void Close_Raises_Closed_Event_Once()
    {
        var n = new AvNotification();
        var count = 0;
        n.Closed += (_, _) => count++;

        n.Close();

        Assert.Equal(1, count);
    }

    [AvaloniaFact]
    public void Close_Is_Idempotent()
    {
        var n = new AvNotification();
        var count = 0;
        n.Closed += (_, _) => count++;

        n.Close();
        n.Close();
        n.Close();

        Assert.Equal(1, count);
    }

    [AvaloniaFact]
    public void Closed_Event_Is_Bubble_Routed()
    {
        var n = new AvNotification();
        var raised = false;
        n.AddHandler(AvNotification.ClosedEvent, (_, _) => raised = true, RoutingStrategies.Bubble);

        n.Close();

        Assert.True(raised);
    }
}

/// <summary>
/// AvNotification 模板装配测试（依赖主题加载，§6）：ShowClose 直绑显隐、关闭按钮点击触发 Closed。
/// </summary>
[Collection("Avalonia")]
public class AvNotificationTemplateTests
{
    private static void EnsureThemeLoaded()
    {
        var styles = (Avalonia.Styling.Styles)Avalonia.Markup.Xaml.AvaloniaXamlLoader.Load(
            new Uri("avares://Av.Notification/Themes/Generic.axaml"));
        Avalonia.Application.Current!.Styles.Add(styles);
    }

    [AvaloniaFact]
    public void CloseButton_Hidden_When_ShowClose_False()
    {
        EnsureThemeLoaded();
        var n = new AvNotification { ShowClose = false };
        var window = new Window { Width = 400, Height = 200, Content = n };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var button = n.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "PART_CloseButton");

        Assert.NotNull(button);
        Assert.False(button.IsVisible);
    }

    [AvaloniaFact]
    public void CloseButton_Visible_When_ShowClose_True()
    {
        EnsureThemeLoaded();
        var n = new AvNotification { ShowClose = true };
        var window = new Window { Width = 400, Height = 200, Content = n };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var button = n.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "PART_CloseButton");

        Assert.NotNull(button);
        Assert.True(button.IsVisible);
    }

    [AvaloniaFact]
    public void Clicking_CloseButton_Raises_Closed()
    {
        EnsureThemeLoaded();
        var n = new AvNotification();
        var count = 0;
        n.Closed += (_, _) => count++;

        var window = new Window { Width = 400, Height = 200, Content = n };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var button = n.GetVisualDescendants().OfType<Button>().First(b => b.Name == "PART_CloseButton");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        Assert.Equal(1, count);
    }
}
