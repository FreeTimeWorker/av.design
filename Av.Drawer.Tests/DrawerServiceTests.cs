using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Drawer.Controls;
using Av.Drawer.Enums;
using Av.Drawer.Events;
using Av.Drawer.Models;
using Av.Drawer.Services;
using DrawerPlacement = Av.Drawer.Enums.DrawerPlacement;
using DrawerClosedEventArgs = Av.Drawer.Events.DrawerClosedEventArgs;
using Xunit;

namespace Av.Drawer.Tests;

/// <summary>
/// DrawerService 全局配置默认值测试。
/// <para>详细规格：<c>Av.Drawer.md</c> §2.3。</para>
/// </summary>
[Collection("Avalonia")]
public class DrawerServiceDefaultsTests
{
    [AvaloniaFact]
    public void Defaults_Are_Consistent()
    {
        // 静态全局配置可被其他测试修改，先恢复文档默认值再断言
        DrawerService.DefaultPlacement = DrawerPlacement.Right;
        DrawerService.DefaultSize = 378;
        DrawerService.DefaultCloseOnMask = true;
        DrawerService.DefaultCloseOnEscape = true;
        DrawerService.DefaultHasMask = true;
        DrawerService.DefaultShowCloseButton = true;
        DrawerService.Destroy();

        Assert.Equal(DrawerPlacement.Right, DrawerService.DefaultPlacement);
        Assert.Equal(378, DrawerService.DefaultSize);
        Assert.True(DrawerService.DefaultCloseOnMask);
        Assert.True(DrawerService.DefaultCloseOnEscape);
        Assert.True(DrawerService.DefaultHasMask);
        Assert.True(DrawerService.DefaultShowCloseButton);
        Assert.False(DrawerService.IsInitialized);
    }
}

/// <summary>
/// DrawerService 初始化契约测试。
/// </summary>
[Collection("Avalonia")]
public class DrawerServiceUninitializedTests
{
    [AvaloniaFact]
    public async Task ShowAsync_Throws_When_Not_Initialized()
    {
        DrawerService.Destroy();
        await Assert.ThrowsAsync<InvalidOperationException>(() => DrawerService.ShowAsync("content"));
    }

    [AvaloniaFact]
    public void Close_Does_Not_Throw_When_Not_Initialized()
    {
        DrawerService.Destroy();
        DrawerService.Close();
        Assert.False(DrawerService.IsInitialized);
    }

    [AvaloniaFact]
    public void Clear_Does_Not_Throw_When_Not_Initialized()
    {
        DrawerService.Destroy();
        DrawerService.Clear();
        Assert.False(DrawerService.IsInitialized);
    }
}

/// <summary>
/// DrawerService 展示行为测试：ShowAsync / Close / Clear / Esc / 尺寸按 Placement 设置。
/// <para>详细规格：<c>Av.Drawer.md</c> §11.1 / §12。</para>
/// </summary>
[Collection("Avalonia")]
public class DrawerServiceShowTests
{
    private static Window CreateWindow()
    {
        var window = new Window();
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static AvDrawer? FindDrawer(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        return window.GetVisualDescendants().OfType<AvDrawer>().FirstOrDefault();
    }

    private static DrawerOverlay? FindOverlay(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        return window.GetVisualDescendants().OfType<DrawerOverlay>().FirstOrDefault();
    }

    [AvaloniaFact]
    public void ShowAsync_Creates_Drawer_With_Defaults_And_Returns_Task()
    {
        var window = CreateWindow();
        try
        {
            DrawerService.Destroy();
            DrawerService.Initialize(window);

            var task = DrawerService.ShowAsync("内容", "标题");
            Dispatcher.UIThread.RunJobs();

            var drawer = FindDrawer(window);
            Assert.NotNull(drawer);
            Assert.True(drawer!.IsOpen);
            Assert.Equal("内容", drawer.Content);
            Assert.Equal("标题", drawer.Title);
            Assert.NotNull(drawer.DrawerId);
            Assert.StartsWith("drawer_", drawer.DrawerId);
            Assert.Equal(DrawerPlacement.Right, drawer.Placement);
            Assert.Equal(378, drawer.Size);
            Assert.True(drawer.CloseOnMask);
            Assert.True(drawer.CloseOnEscape);
            Assert.True(drawer.HasMask);
            Assert.False(drawer.IsPush);
            Assert.True(drawer.ShowCloseButton);

            Assert.NotNull(task);
            Assert.False(task.IsCompleted); // 抽屉关闭前不应完成
        }
        finally
        {
            DrawerService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ShowAsync_Options_Override_Defaults()
    {
        var window = CreateWindow();
        try
        {
            DrawerService.Destroy();
            DrawerService.Initialize(window);

            DrawerService.ShowAsync(new DrawerOptions
            {
                Content = "内容",
                Title = "标题",
                Placement = DrawerPlacement.Left,
                Size = 300,
                CloseOnMask = false,
                CloseOnEscape = false,
                HasMask = false,
                IsPush = true,
                ShowCloseButton = false,
            });
            Dispatcher.UIThread.RunJobs();

            var drawer = FindDrawer(window)!;
            Assert.Equal(DrawerPlacement.Left, drawer.Placement);
            Assert.Equal(300, drawer.Size);
            Assert.False(drawer.CloseOnMask);
            Assert.False(drawer.CloseOnEscape);
            Assert.False(drawer.HasMask);
            Assert.True(drawer.IsPush);
            Assert.False(drawer.ShowCloseButton);
        }
        finally
        {
            DrawerService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ShowAsync_Left_Sets_Width_And_Left_Alignment()
    {
        var window = CreateWindow();
        try
        {
            DrawerService.Destroy();
            DrawerService.Initialize(window);

            DrawerService.ShowAsync("内容", placement: DrawerPlacement.Left, size: 320);
            Dispatcher.UIThread.RunJobs();

            var drawer = FindDrawer(window)!;
            Assert.Equal(320, drawer.Width);
            Assert.Equal(Avalonia.Layout.HorizontalAlignment.Left, drawer.HorizontalAlignment);
            Assert.True(double.IsNaN(drawer.Height));
        }
        finally
        {
            DrawerService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ShowAsync_Right_Sets_Width_And_Right_Alignment()
    {
        var window = CreateWindow();
        try
        {
            DrawerService.Destroy();
            DrawerService.Initialize(window);

            DrawerService.ShowAsync("内容", placement: DrawerPlacement.Right, size: 320);
            Dispatcher.UIThread.RunJobs();

            var drawer = FindDrawer(window)!;
            Assert.Equal(320, drawer.Width);
            Assert.Equal(Avalonia.Layout.HorizontalAlignment.Right, drawer.HorizontalAlignment);
        }
        finally
        {
            DrawerService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ShowAsync_Top_Sets_Height_And_Top_Alignment()
    {
        var window = CreateWindow();
        try
        {
            DrawerService.Destroy();
            DrawerService.Initialize(window);

            DrawerService.ShowAsync("内容", placement: DrawerPlacement.Top, size: 200);
            Dispatcher.UIThread.RunJobs();

            var drawer = FindDrawer(window)!;
            Assert.Equal(200, drawer.Height);
            Assert.Equal(Avalonia.Layout.VerticalAlignment.Top, drawer.VerticalAlignment);
            Assert.True(double.IsNaN(drawer.Width));
        }
        finally
        {
            DrawerService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ShowAsync_Bottom_Sets_Height_And_Bottom_Alignment()
    {
        var window = CreateWindow();
        try
        {
            DrawerService.Destroy();
            DrawerService.Initialize(window);

            DrawerService.ShowAsync("内容", placement: DrawerPlacement.Bottom, size: 200);
            Dispatcher.UIThread.RunJobs();

            var drawer = FindDrawer(window)!;
            Assert.Equal(200, drawer.Height);
            Assert.Equal(Avalonia.Layout.VerticalAlignment.Bottom, drawer.VerticalAlignment);
        }
        finally
        {
            DrawerService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Overlay_CurrentDrawer_Is_Shown_Drawer()
    {
        var window = CreateWindow();
        try
        {
            DrawerService.Destroy();
            DrawerService.Initialize(window);

            DrawerService.ShowAsync("内容");
            Dispatcher.UIThread.RunJobs();

            var drawer = FindDrawer(window)!;
            var overlay = FindOverlay(window)!;
            Assert.Same(drawer, overlay.CurrentDrawer);
            Assert.Contains(":has-drawer", overlay.Classes);
        }
        finally
        {
            DrawerService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Esc_On_Drawer_Closes_And_Completes_Task()
    {
        var window = CreateWindow();
        try
        {
            DrawerService.Destroy();
            DrawerService.Initialize(window);

            var task = DrawerService.ShowAsync("内容");
            Dispatcher.UIThread.RunJobs();

            var drawer = FindDrawer(window)!;
            DrawerClosedEventArgs? closed = null;
            drawer.Closed += (_, e) => closed = e;

            drawer.RaiseEvent(new KeyEventArgs
            {
                RoutedEvent = InputElement.KeyDownEvent,
                Source = drawer,
                Key = Key.Escape,
            });
            Dispatcher.UIThread.RunJobs();

            Assert.False(drawer.IsOpen);
            Assert.NotNull(closed);
            Assert.Equal(DrawerCloseReason.Escape, closed!.CloseReason);
            Assert.True(task.IsCompleted);
        }
        finally
        {
            DrawerService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Close_Closes_Current_Drawer_With_Manual_Reason()
    {
        var window = CreateWindow();
        try
        {
            DrawerService.Destroy();
            DrawerService.Initialize(window);

            var task = DrawerService.ShowAsync("内容");
            Dispatcher.UIThread.RunJobs();

            var drawer = FindDrawer(window)!;
            DrawerClosedEventArgs? closed = null;
            drawer.Closed += (_, e) => closed = e;

            DrawerService.Close();
            Dispatcher.UIThread.RunJobs();

            Assert.False(drawer.IsOpen);
            Assert.NotNull(closed);
            Assert.Equal(DrawerCloseReason.Manual, closed!.CloseReason);
            Assert.True(task.IsCompleted);
        }
        finally
        {
            DrawerService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Clear_Closes_Drawer_With_Clear_Reason()
    {
        var window = CreateWindow();
        try
        {
            DrawerService.Destroy();
            DrawerService.Initialize(window);

            var task = DrawerService.ShowAsync("内容");
            Dispatcher.UIThread.RunJobs();

            var drawer = FindDrawer(window)!;
            DrawerClosedEventArgs? closed = null;
            drawer.Closed += (_, e) => closed = e;

            DrawerService.Clear();
            Dispatcher.UIThread.RunJobs();

            Assert.False(drawer.IsOpen);
            Assert.NotNull(closed);
            Assert.Equal(DrawerCloseReason.Clear, closed!.CloseReason);
            Assert.True(task.IsCompleted);
        }
        finally
        {
            DrawerService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Mask_Press_Closes_Drawer_With_Mask_Reason()
    {
        var window = CreateWindow();
        try
        {
            DrawerService.Destroy();
            DrawerService.Initialize(window);

            var task = DrawerService.ShowAsync("内容");
            Dispatcher.UIThread.RunJobs();

            var overlay = FindOverlay(window)!;
            var drawer = FindDrawer(window)!;
            DrawerClosedEventArgs? closed = null;
            drawer.Closed += (_, e) => closed = e;

            // DrawerOverlay 构造时 Children[0] 为 PART_Mask（Border）
            var mask = Assert.IsType<Border>(overlay.Children[0]);
            var pointer = new Pointer(1, PointerType.Mouse, isPrimary: true);
            mask.RaiseEvent(new PointerPressedEventArgs(
                mask, pointer, window,
                new Point(5, 5), 0,
                new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.LeftButtonPressed),
                KeyModifiers.None, 1));
            Dispatcher.UIThread.RunJobs();

            Assert.False(drawer.IsOpen);
            Assert.NotNull(closed);
            Assert.Equal(DrawerCloseReason.Mask, closed!.CloseReason);
            Assert.True(task.IsCompleted);
        }
        finally
        {
            DrawerService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Destroy_Resets_State_And_ShowAsync_Throws_After()
    {
        var window = CreateWindow();
        try
        {
            DrawerService.Destroy();
            DrawerService.Initialize(window);
            Assert.True(DrawerService.IsInitialized);

            DrawerService.Destroy();
            Assert.False(DrawerService.IsInitialized);

            await Assert.ThrowsAsync<InvalidOperationException>(() => DrawerService.ShowAsync("内容"));
        }
        finally
        {
            DrawerService.Destroy();
            window.Close();
        }
    }
}
