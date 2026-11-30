using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Av.NavMenu.Enums;
using Av.NavMenu.Models;
using Av.TopMenu.Controls;
using Av.TopMenu.Enums;
using Xunit;
using Path = Avalonia.Controls.Shapes.Path;

namespace Av.TopMenu.Tests;

/// <summary>
/// 测试用简单 INotifyPropertyChanged 视图模型（TwoWay 绑定验证用）。
/// </summary>
internal sealed class TopMenuVm : INotifyPropertyChanged
{
    private string? _selectedKey;
    private IEnumerable<string>? _openKeys;

    public string? SelectedKey
    {
        get => _selectedKey;
        set
        {
            if (_selectedKey == value) return;
            _selectedKey = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedKey)));
        }
    }

    public IEnumerable<string>? OpenKeys
    {
        get => _openKeys;
        set
        {
            if (ReferenceEquals(_openKeys, value)) return;
            _openKeys = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(OpenKeys)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>
/// 共享测试数据构建器（TopMenu 复用 NavMenu 模型）。
/// </summary>
internal static class TestTopMenuData
{
    /// <summary>
    /// 三层水平菜单：home(叶子) / products(含 item-a 叶子 + item-b 含 item-b1 叶子) / about(叶子)。
    /// </summary>
    public static List<IHierarchicalMenuItem> BuildThreeLevel() => new()
    {
        new NavMenuItem("home", "首页"),
        new NavMenuItem("products", "产品", new[]
        {
            new NavMenuItem("item-a", "产品A"),
            new NavMenuItem("item-b", "产品B", new[]
            {
                new NavMenuItem("item-b1", "产品B1"),
            }),
        }),
        new NavMenuItem("about", "关于"),
    };

    /// <summary>两个叶子根项（单一链 Coerce 测试用，避免触发弹出链）。</summary>
    public static List<IHierarchicalMenuItem> BuildLeafRoots() => new()
    {
        new NavMenuItem("root1", "根1"),
        new NavMenuItem("root2", "根2"),
        new NavMenuItem("root3", "根3"),
    };
}

/// <summary>
/// 带最小模板的 AvTopMenu 测试夹具：挂载程序化模板（TopMenuParts.Root / ItemsHost），
/// 使一级项控件得以创建，从而可测单一链 Coerce 与用户点击路径。
/// </summary>
internal sealed class TopMenuFixture
{
    private static readonly IPointer SharedPointer = new Pointer(1, PointerType.Mouse, isPrimary: true);
    private static readonly PointerPointProperties PressProps =
        new(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);

    public AvTopMenu Menu { get; }
    public Border Root { get; }
    public StackPanel ItemsHost { get; }

    public TopMenuFixture(List<IHierarchicalMenuItem> items, TopMenuTrigger trigger = TopMenuTrigger.Hover)
    {
        Menu = new AvTopMenu { ItemsSource = items, Trigger = trigger };
        StackPanel? host = null;

        Menu.Template = new FuncControlTemplate<AvTopMenu>((_, scope) =>
        {
            host = new StackPanel();
            scope.Register(TopMenuParts.ItemsHost, host);

            var rootBorder = new Border { Child = host };
            scope.Register(TopMenuParts.Root, rootBorder);
            return rootBorder;
        });

        Root = new Border { Child = Menu, Width = 800, Height = 40 };
        Root.Measure(new Size(800, 40));
        Root.Arrange(new Rect(0, 0, 800, 40));

        ItemsHost = host!;
    }

    /// <summary>按 Key 取一级项控件。</summary>
    public AvTopMenuItem Item(string key) =>
        ItemsHost.Children.OfType<AvTopMenuItem>().First(c => c.Item!.Key == key);

    /// <summary>合成左键按下事件（直接 Raise 到项控件）。</summary>
    public void Click(AvTopMenuItem item)
    {
        var args = new PointerPressedEventArgs(
            source: item,
            pointer: SharedPointer,
            rootVisual: Root,
            rootVisualPosition: new Point(5, 5),
            timestamp: 0,
            properties: PressProps,
            modifiers: KeyModifiers.None,
            clickCount: 1);
        item.RaiseEvent(args);
        Dispatcher.UIThread.RunJobs();
    }
}
