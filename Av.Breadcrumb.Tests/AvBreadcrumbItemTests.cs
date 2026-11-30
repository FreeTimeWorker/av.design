using Avalonia.Headless.XUnit;
using Av.Breadcrumb.Controls;
using Av.Breadcrumb.Events;
using Xunit;

namespace Av.Breadcrumb.Tests;

/// <summary>
/// AvBreadcrumbItem 属性/状态测试（Av.Breadcrumb.md §2.3 / §5.4 / §9.2 / §11.2）。
/// <para>CanBeClicked() 为 internal，通过公开可观察面（Focusable / :link 伪类 / IsEnabled）断言。</para>
/// </summary>
[Collection("Avalonia")]
public class AvBreadcrumbItemTests
{
    [AvaloniaFact]
    public void Defaults_Are_As_Documented()
    {
        var item = new AvBreadcrumbItem();
        Assert.Null(item.Text);
        Assert.Null(item.Icon);
        Assert.Null(item.Command);
        Assert.Null(item.CommandParameter);
        Assert.False(item.IsCurrent);
        Assert.False(item.IsDisabled);
        Assert.False(item.IsLast);
        Assert.False(item.IsEllipsis);
        Assert.Null(item.Separator);
        Assert.Null(item.SeparatorTemplate);
    }

    [AvaloniaFact]
    public void Standalone_Clickable_Item_Is_Focusable_And_Link()
    {
        // 独立容器：ParentIsClickable 默认 true、ParentLastItemIsLink 默认 false
        var item = new AvBreadcrumbItem { Text = "首页" };
        Assert.True(item.Focusable);
        Assert.Contains(":link", item.Classes);
        Assert.DoesNotContain(":current", item.Classes);
    }

    [AvaloniaFact]
    public void IsCurrent_Item_Is_Not_Clickable()
    {
        var item = new AvBreadcrumbItem { Text = "当前", IsCurrent = true };
        Assert.Contains(":current", item.Classes);
        Assert.DoesNotContain(":link", item.Classes);
        Assert.False(item.Focusable);
    }

    [AvaloniaFact]
    public void IsDisabled_Item_Is_Disabled_And_Not_Focusable()
    {
        var item = new AvBreadcrumbItem { Text = "禁用", IsDisabled = true };
        Assert.False(item.IsEnabled);
        Assert.False(item.Focusable);
    }

    [AvaloniaFact]
    public void IsLast_Item_Is_Not_Clickable_By_Default()
    {
        // ParentLastItemIsLink=false（默认）→ 最后一项视为当前页，不可点击
        var item = new AvBreadcrumbItem { Text = "详情", IsLast = true };
        Assert.Contains(":last", item.Classes);
        Assert.DoesNotContain(":link", item.Classes);
        Assert.False(item.Focusable);
    }

    [AvaloniaFact]
    public void IsEllipsis_Item_Is_Focusable_But_Not_Link()
    {
        var item = new AvBreadcrumbItem { Text = "…", IsEllipsis = true };
        Assert.Contains(":ellipsis", item.Classes);
        Assert.DoesNotContain(":link", item.Classes);
        Assert.True(item.Focusable); // §11.2：省略号项可聚焦
    }

    [AvaloniaFact]
    public void Text_Icon_Command_Are_Settable()
    {
        var cmd = new RecordingCommand();
        var item = new AvBreadcrumbItem
        {
            Text = "产品",
            Icon = "folder",
            Command = cmd,
            CommandParameter = "p",
        };
        Assert.Equal("产品", item.Text);
        Assert.Equal("folder", item.Icon);
        Assert.Same(cmd, item.Command);
        Assert.Equal("p", item.CommandParameter);
    }

    [AvaloniaFact]
    public void ItemClickedEventArgs_Carries_Item_And_Index()
    {
        var e = new BreadcrumbItemClickedEventArgs(
            AvBreadcrumbItem.ItemClickedEvent, new object(), "数据项", 3);
        Assert.Equal("数据项", e.Item);
        Assert.Equal(3, e.Index);
    }
}

/// <summary>
/// 命令记录实现（ICommand）。
/// </summary>
public sealed class RecordingCommand : System.Windows.Input.ICommand
{
    public int ExecuteCount { get; private set; }
    public object? LastParameter { get; private set; }

    public bool CanExecute(object? parameter) => true;

    public void Execute(object? parameter)
    {
        ExecuteCount++;
        LastParameter = parameter;
    }

    public event EventHandler? CanExecuteChanged;
}

/// <summary>TextPath 反射映射测试数据。</summary>
public sealed class BreadcrumbNode
{
    public string? Name { get; set; }
    public bool IsDisabled { get; set; }
}
