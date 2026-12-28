using System;
using System.Linq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Av.Button.Controls;
using Xunit;
using ShapesPath = Avalonia.Controls.Shapes.Path;

namespace Av.Button.Tests;

/// <summary>AvButton 视觉变体、尺寸、禁用、加载与指针/模板行为测试（M19）。</summary>
[Collection("Avalonia")]
public class ButtonBehaviorTests
{
    private sealed class CountingCommand : ICommand
    {
        public int ExecuteCount { get; private set; }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => ExecuteCount++;
        public event EventHandler? CanExecuteChanged { add { } remove { } }
    }

    private static readonly IPointer SharedPointer = new Pointer(1, PointerType.Mouse, isPrimary: true);
    private static readonly PointerPointProperties PressProps =
        new(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);
    private static readonly PointerPointProperties ReleaseProps =
        new(RawInputModifiers.None, PointerUpdateKind.LeftButtonReleased);

    private static (AvButton Button, Window Root) CreateButton(ICommand? command = null)
    {
        var button = new AvButton
        {
            Width = 80,
            Height = 32,
            Content = "提交",
            Command = command,
        };
        var canvas = new Canvas { Width = 200, Height = 100 };
        canvas.Children.Add(button);
        Canvas.SetLeft(button, 0);
        Canvas.SetTop(button, 0);
        var root = new Window { Width = 200, Height = 100, Content = canvas };
        root.Show();
        Dispatcher.UIThread.RunJobs();
        return (button, root);
    }

    private static PointerPressedEventArgs RaisePress(AvButton button, Window root)
    {
        var args = new PointerPressedEventArgs(
            source: button,
            pointer: SharedPointer,
            rootVisual: root,
            rootVisualPosition: new Point(5, 5),
            timestamp: 0,
            properties: PressProps,
            modifiers: KeyModifiers.None,
            clickCount: 1);
        button.RaiseEvent(args);
        Dispatcher.UIThread.RunJobs();
        return args;
    }

    private static PointerReleasedEventArgs RaiseRelease(AvButton button, Window root, Point position)
    {
        var args = new PointerReleasedEventArgs(
            source: button,
            pointer: SharedPointer,
            rootVisual: root,
            rootVisualPosition: position,
            timestamp: 0,
            properties: ReleaseProps,
            modifiers: KeyModifiers.None,
            initialPressMouseButton: MouseButton.Left);
        button.RaiseEvent(args);
        Dispatcher.UIThread.RunJobs();
        return args;
    }

    private static (AvButton Button, Window Window, ShapesPath Geometry, Image Image,
        TextBlock Glyph, TextBlock Content, Control Loader) CreateWithTemplate()
    {
        ShapesPath? geometry = null;
        Image? image = null;
        TextBlock? glyph = null;
        TextBlock? content = null;
        Control? loader = null;

        var button = new AvButton { Content = "提交" };
        button.Template = new FuncControlTemplate<AvButton>((_, scope) =>
        {
            geometry = new ShapesPath { Name = "PART_GeometryIcon" };
            image = new Image { Name = "PART_ImageIcon" };
            glyph = new TextBlock { Name = "PART_Glyph" };
            content = new TextBlock { Name = "PART_Content" };
            loader = new Border { Name = "PART_LoaderOverlay" };
            scope.Register("PART_GeometryIcon", geometry);
            scope.Register("PART_ImageIcon", image);
            scope.Register("PART_Glyph", glyph);
            scope.Register("PART_Content", content);
            scope.Register("PART_LoaderOverlay", loader);
            var stack = new StackPanel
            {
                Children = { geometry, image, glyph, content },
            };
            return new Grid { Children = { stack, loader } };
        });

        var window = new Window { Width = 200, Height = 100, Content = button };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (button, window, geometry!, image!, glyph!, content!, loader!);
    }

    [AvaloniaFact]
    public void Variant_Default_And_Switch_Update_Pseudo_Classes()
    {
        var button = new AvButton();
        Assert.Equal(ButtonVariant.Primary, button.Variant);
        Assert.Contains(":variant-primary", button.Classes);

        foreach (var variant in Enum.GetValues<ButtonVariant>())
        {
            button.Variant = variant;
            var expected = $":variant-{variant.ToString().ToLowerInvariant()}";
            Assert.Contains(expected, button.Classes);
            Assert.Single(button.Classes, c => c.StartsWith(":variant-", StringComparison.Ordinal));
        }
    }

    [AvaloniaFact]
    public void Size_Default_And_Switch_Update_Pseudo_Classes()
    {
        var button = new AvButton();
        Assert.Equal(ButtonSize.MD, button.Size);
        Assert.Contains(":size-md", button.Classes);

        foreach (var size in Enum.GetValues<ButtonSize>())
        {
            button.Size = size;
            var expected = $":size-{size.ToString().ToLowerInvariant()}";
            Assert.Contains(expected, button.Classes);
            Assert.Single(button.Classes, c => c.StartsWith(":size-", StringComparison.Ordinal));
        }
    }

    [AvaloniaFact]
    public void Pointer_Release_Inside_Raises_Click_And_Command_Outside_Does_Not()
    {
        var command = new CountingCommand();
        var (button, root) = CreateButton(command);
        int clicks = 0;
        button.Click += (_, _) => clicks++;

        RaisePress(button, root);
        RaiseRelease(button, root, new Point(5, 5));

        Assert.Equal(1, clicks);
        Assert.Equal(1, command.ExecuteCount);

        RaiseRelease(button, root, new Point(150, 80));

        Assert.Equal(1, clicks);
        Assert.Equal(1, command.ExecuteCount);
        root.Close();
    }

    [AvaloniaFact]
    public void Loading_State_Blocks_Pointer_Activation_And_Restores_After_Stop()
    {
        var command = new CountingCommand();
        var (button, root) = CreateButton(command);
        int clicks = 0;
        button.Click += (_, _) => clicks++;
        button.IsLoading = true;

        Assert.Contains(":loading", button.Classes);
        var press = RaisePress(button, root);
        var release = RaiseRelease(button, root, new Point(5, 5));
        Assert.True(press.Handled);
        Assert.True(release.Handled);
        Assert.Equal(0, clicks);
        Assert.Equal(0, command.ExecuteCount);

        button.IsLoading = false;
        Assert.DoesNotContain(":loading", button.Classes);
        RaiseRelease(button, root, new Point(5, 5));
        Assert.Equal(1, clicks);
        Assert.Equal(1, command.ExecuteCount);
        root.Close();
    }

    [AvaloniaFact]
    public void Disabled_Button_Does_Not_Execute_Command()
    {
        var command = new CountingCommand();
        var (button, root) = CreateButton(command);
        button.IsEnabled = false;
        int clicks = 0;
        button.Click += (_, _) => clicks++;

        RaisePress(button, root);
        RaiseRelease(button, root, new Point(5, 5));
        button.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = Key.Enter,
            Source = button,
        });
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0, clicks);
        Assert.Equal(0, command.ExecuteCount);
        root.Close();
    }

    [AvaloniaFact]
    public void Template_Icon_Channels_Respect_Auto_Priority_And_Placement()
    {
        var (button, window, geometry, image, glyph, content, _) = CreateWithTemplate();
        try
        {
            button.GeometryIcon = Geometry.Parse("M0,0 L10,10");
            button.Glyph = "★";
            Dispatcher.UIThread.RunJobs();

            Assert.True(geometry.IsVisible);
            Assert.False(image.IsVisible);
            Assert.False(glyph.IsVisible);
            Assert.True(content.IsVisible);

            button.IconType = IconType.Glyph;
            Dispatcher.UIThread.RunJobs();
            Assert.False(geometry.IsVisible);
            Assert.True(glyph.IsVisible);

            button.ImageIcon = new DrawingImage
            {
                Drawing = new GeometryDrawing
                {
                    Brush = Brushes.Black,
                    Geometry = new RectangleGeometry(new Rect(0, 0, 4, 4)),
                },
            };
            button.IconType = IconType.Bitmap;
            Dispatcher.UIThread.RunJobs();
            Assert.False(geometry.IsVisible);
            Assert.False(glyph.IsVisible);
            Assert.True(image.IsVisible);

            button.IconPlacement = IconPlacement.Only;
            Dispatcher.UIThread.RunJobs();
            Assert.False(content.IsVisible);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Template_Loader_Overlay_HitTest_And_Visuals_Follow_IsLoading()
    {
        var (button, window, _, _, _, _, loader) = CreateWithTemplate();
        try
        {
            Assert.False(loader.IsHitTestVisible);
            button.IsLoading = true;
            Dispatcher.UIThread.RunJobs();
            Assert.True(loader.IsHitTestVisible);
            Assert.Contains(":loading", button.Classes);

            button.IsLoading = false;
            Dispatcher.UIThread.RunJobs();
            Assert.False(loader.IsHitTestVisible);
            Assert.DoesNotContain(":loading", button.Classes);
        }
        finally
        {
            window.Close();
        }
    }
}
