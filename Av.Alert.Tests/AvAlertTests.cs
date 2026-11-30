using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Av.Alert.Controls;
using Av.Alert.Enums;
using Xunit;
using Path = Avalonia.Controls.Shapes.Path;

namespace Av.Alert.Tests;

/// <summary>
/// AvAlert 属性默认值契约测试。
/// <para>规格：Av.Alert.md §2.1 —— Type=Info / Title=null / Description=null / Closable=false / ShowIcon=true / Action=null。</para>
/// </summary>
[Collection("Avalonia")]
public class AvAlertPropertyDefaultsTests
{
    [AvaloniaFact]
    public void Type_Defaults_To_Info()
    {
        var alert = new AvAlert();
        Assert.Equal(AlertType.Info, alert.Type);
    }

    [AvaloniaFact]
    public void Title_Defaults_To_Null()
    {
        var alert = new AvAlert();
        Assert.Null(alert.Title);
    }

    [AvaloniaFact]
    public void Description_Defaults_To_Null()
    {
        var alert = new AvAlert();
        Assert.Null(alert.Description);
    }

    [AvaloniaFact]
    public void Closable_Defaults_To_False()
    {
        var alert = new AvAlert();
        Assert.False(alert.Closable);
    }

    [AvaloniaFact]
    public void ShowIcon_Defaults_To_True()
    {
        var alert = new AvAlert();
        Assert.True(alert.ShowIcon);
    }

    [AvaloniaFact]
    public void Action_Defaults_To_Null()
    {
        var alert = new AvAlert();
        Assert.Null(alert.Action);
    }

    [AvaloniaFact]
    public void IsVisible_Defaults_To_True()
    {
        var alert = new AvAlert();
        Assert.True(alert.IsVisible);
    }
}

/// <summary>
/// AvAlert 伪类测试（§7.1，8 个；类型伪类互斥）。
/// </summary>
[Collection("Avalonia")]
public class AvAlertPseudoClassTests
{
    [AvaloniaFact]
    public void Default_Type_Info_Sets_Only_TypeInfo()
    {
        var alert = new AvAlert();
        Assert.Contains(":type-info", alert.Classes);
        Assert.DoesNotContain(":type-success", alert.Classes);
        Assert.DoesNotContain(":type-warning", alert.Classes);
        Assert.DoesNotContain(":type-error", alert.Classes);
    }

    [AvaloniaFact]
    public void Type_Changes_Update_MutuallyExclusive_PseudoClasses()
    {
        var alert = new AvAlert();

        alert.Type = AlertType.Success;
        Assert.Contains(":type-success", alert.Classes);
        Assert.DoesNotContain(":type-info", alert.Classes);

        alert.Type = AlertType.Warning;
        Assert.Contains(":type-warning", alert.Classes);
        Assert.DoesNotContain(":type-success", alert.Classes);

        alert.Type = AlertType.Error;
        Assert.Contains(":type-error", alert.Classes);
        Assert.DoesNotContain(":type-warning", alert.Classes);
    }

    [AvaloniaFact]
    public void Closable_Toggles_Closable_PseudoClass()
    {
        var alert = new AvAlert();
        Assert.DoesNotContain(":closable", alert.Classes);

        alert.Closable = true;
        Assert.Contains(":closable", alert.Classes);

        alert.Closable = false;
        Assert.DoesNotContain(":closable", alert.Classes);
    }

    [AvaloniaFact]
    public void Title_Changes_Update_HasTitle_PseudoClass()
    {
        var alert = new AvAlert();
        Assert.DoesNotContain(":has-title", alert.Classes);

        alert.Title = "标题";
        Assert.Contains(":has-title", alert.Classes);

        alert.Title = null;
        Assert.DoesNotContain(":has-title", alert.Classes);
    }

    [AvaloniaFact]
    public void Description_Changes_Update_HasDescription_PseudoClass()
    {
        var alert = new AvAlert();
        Assert.DoesNotContain(":has-description", alert.Classes);

        alert.Description = "正文";
        Assert.Contains(":has-description", alert.Classes);

        alert.Description = null;
        Assert.DoesNotContain(":has-description", alert.Classes);
    }

    [AvaloniaFact]
    public void Action_Changes_Update_HasAction_PseudoClass()
    {
        var alert = new AvAlert();
        Assert.DoesNotContain(":has-action", alert.Classes);

        alert.Action = "查看详情";
        Assert.Contains(":has-action", alert.Classes);

        alert.Action = null;
        Assert.DoesNotContain(":has-action", alert.Classes);
    }
}

/// <summary>
/// AvAlert 关闭契约测试（§4）：Close() 隐藏自身 + 触发 Closed（Bubble），幂等，重显复位，外部隐藏不触发。
/// </summary>
[Collection("Avalonia")]
public class AvAlertCloseContractTests
{
    [AvaloniaFact]
    public void Close_Sets_IsVisible_False_And_Raises_Closed_Once()
    {
        var alert = new AvAlert();
        var count = 0;
        alert.Closed += (_, _) => count++;

        alert.Close();

        Assert.False(alert.IsVisible);
        Assert.Equal(1, count);
    }

    [AvaloniaFact]
    public void Close_Is_Idempotent_Second_Call_Does_Not_Raise_Again()
    {
        var alert = new AvAlert();
        var count = 0;
        alert.Closed += (_, _) => count++;

        alert.Close();
        alert.Close();
        alert.Close();

        Assert.Equal(1, count);
    }

    [AvaloniaFact]
    public void Close_Does_Nothing_When_Already_Hidden_Externally()
    {
        var alert = new AvAlert();
        var count = 0;
        alert.Closed += (_, _) => count++;

        alert.IsVisible = false; // 外部隐藏：不触发 Closed
        alert.Close();           // IsVisible==false → 直接返回

        Assert.Equal(0, count);
        Assert.False(alert.IsVisible);
    }

    [AvaloniaFact]
    public void External_IsVisible_False_Does_Not_Raise_Closed()
    {
        var alert = new AvAlert();
        var count = 0;
        alert.Closed += (_, _) => count++;

        alert.IsVisible = false;

        Assert.Equal(0, count);
    }

    [AvaloniaFact]
    public void ReShow_Then_Close_Raises_Closed_Again()
    {
        var alert = new AvAlert();
        var count = 0;
        alert.Closed += (_, _) => count++;

        alert.Close();
        Assert.Equal(1, count);

        alert.IsVisible = true; // 重新显示：复位防重入标志
        alert.Close();

        Assert.Equal(2, count);
        Assert.False(alert.IsVisible);
    }

    [AvaloniaFact]
    public void Closed_Event_Is_Bubble_Routed()
    {
        var alert = new AvAlert();
        var raised = false;
        alert.AddHandler(AvAlert.ClosedEvent, (_, _) => raised = true, RoutingStrategies.Bubble);

        alert.Close();

        Assert.True(raised);
    }
}

/// <summary>
/// AvAlert 模板装配测试（依赖主题加载，§6）：关闭按钮点击、PART_Icon.Data 随 Type 切换、ShowIcon/Closable 显隐直绑。
/// </summary>
[Collection("Avalonia")]
public class AvAlertTemplateTests
{
    [AvaloniaFact]
    public async Task Clicking_CloseButton_Closes_And_Raises_Closed()
    {
        AlertTestHelper.EnsureThemeLoaded();
        var alert = new AvAlert { Closable = true, Title = "提示" };
        var count = 0;
        alert.Closed += (_, _) => count++;

        var window = AlertTestHelper.Mount(alert);
        var closeButton = AlertTestHelper.Descendants<Button>(alert).First(b => b.Name == AlertParts.CloseButton);

        Assert.NotNull(closeButton);
        Assert.True(closeButton.IsVisible); // Closable=true → 可见

        closeButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        // 关闭路径含淡出（Av.Duration.Alert.Closed=150ms），等待动画完成
        await Task.Delay(250);
        Dispatcher.UIThread.RunJobs();

        Assert.False(alert.IsVisible);
        Assert.Equal(1, count);
        Assert.IsType<Window>(window);
    }

    [AvaloniaFact]
    public void CloseButton_Is_Hidden_When_Closable_False()
    {
        AlertTestHelper.EnsureThemeLoaded();
        var alert = new AvAlert { Closable = false };

        AlertTestHelper.Mount(alert);
        var closeButton = AlertTestHelper.Descendants<Button>(alert).FirstOrDefault(b => b.Name == AlertParts.CloseButton);

        Assert.NotNull(closeButton);
        Assert.False(closeButton.IsVisible);
    }

    [AvaloniaFact]
    public void PartIcon_Data_Follows_Type()
    {
        AlertTestHelper.EnsureThemeLoaded();
        var alert = new AvAlert();

        AlertTestHelper.Mount(alert);
        var icon = AlertTestHelper.Descendants<Path>(alert).First(p => p.Name == AlertParts.Icon);

        Assert.Same(AvAlertIcons.Info, icon.Data);

        alert.Type = AlertType.Success;
        Assert.Same(AvAlertIcons.Success, icon.Data);

        alert.Type = AlertType.Error;
        Assert.Same(AvAlertIcons.Error, icon.Data);
    }

    [AvaloniaFact]
    public void ShowIcon_False_Hides_Icon()
    {
        AlertTestHelper.EnsureThemeLoaded();
        var alert = new AvAlert { ShowIcon = true };

        AlertTestHelper.Mount(alert);
        var icon = AlertTestHelper.Descendants<Path>(alert).First(p => p.Name == AlertParts.Icon);

        Assert.True(icon.IsVisible);

        alert.ShowIcon = false;
        Assert.False(icon.IsVisible);

        alert.ShowIcon = true;
        Assert.True(icon.IsVisible);
    }

    [AvaloniaFact]
    public void Empty_Alert_Renders_Without_Exception()
    {
        AlertTestHelper.EnsureThemeLoaded();
        var alert = new AvAlert(); // 全部属性为默认值

        AlertTestHelper.Mount(alert);

        Assert.NotNull(alert.Template);
        Assert.Equal(AlertType.Info, alert.Type);
    }
}
