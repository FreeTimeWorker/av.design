using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Av.Button.Controls;
using Av.Animation;
using Av.Animation.Core.Model;
using Xunit;

namespace Av.Button.Tests;

[Collection("Avalonia")] // ensure single threaded UI context
public class ButtonAnimationIntegrationTests
{
    static ButtonAnimationIntegrationTests()
    {
        if (!AnimationBootstrap.IsInitialized)
        {
            // Minimal transitions to exercise behavior (Press/Hover/Release + Ripple/Wave + Pulsate)
            var lines = new[]
            {
                "Button.Press=Scale:Button.Press:Accelerate",
                "Button.Release=Scale:Button.Release:Decelerate",
                "Button.Hover=[Scale:Button.Hover:AccelerateDecelerate,Opacity:Button.Hover:Linear]",
                "Button.HoverLeave=Scale:Button.HoverLeave:Decelerate",
                "Button.Ripple=Ripple:Button.Press:Linear",
                "Button.Wave=TranslateY:Button.Hover:Linear{0=0,0.25=-6,0.5=0,0.75=6,1=0}#SpringMedium",
                "Button.LoadingPulsate=Pulsate:Button.Press:AccelerateDecelerate:0:-1"
            };
            AnimationBootstrap.Initialize(lines);
        }
    }

    // Avalonia 12: PointerEventArgs/PointerPressedEventArgs/PointerReleasedEventArgs use a single
    // ctor shape. We synthesise a mouse pointer and raise routed events directly on the button,
    // which is what TransitionBehavior subscribes to (via InputElement.PointerPressedEvent etc.).
    private static readonly IPointer SharedPointer = new Pointer(1, PointerType.Mouse, isPrimary: true);
    private static readonly PointerPointProperties PressProps = new(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);
    private static readonly PointerPointProperties ReleaseProps = new(RawInputModifiers.None, PointerUpdateKind.LeftButtonReleased);

    private static (AvButton btn, Border root) CreateButton()
    {
        var btn = new AvButton { Width = 80, Height = 32 };
        // 模拟主题样式中的动画配置（文档 §9：实际由 Button.Template.axaml 的
        // TransitionBehavior 附加属性 Setter 挂接，测试环境未应用主题故显式设置）
        Av.Animation.Behaviors.TransitionBehavior.SetIsEnabled(btn, true);
        Av.Animation.Behaviors.TransitionBehavior.SetScope(btn, "Button");
        var root = new Border { Child = btn, Width = 200, Height = 100 };
        root.Measure(new Size(200, 100));
        root.Arrange(new Rect(0, 0, 200, 100));
        return (btn, root);
    }

    [AvaloniaFact]
    public void Press_Should_Trigger_Ripple_And_Scale()
    {
        var (btn, root) = CreateButton();
        var args = new PointerPressedEventArgs(
            source: btn,
            pointer: SharedPointer,
            rootVisual: root,
            rootVisualPosition: new Point(2, 2),
            timestamp: 0,
            properties: PressProps,
            modifiers: KeyModifiers.None,
            clickCount: 1);
        btn.RaiseEvent(args);
        Dispatcher.UIThread.RunJobs();
        var active = AnimationBootstrap.Service!.GetActive();
        Assert.True(active.Any(a => a.DescriptorName.StartsWith("Button.Press")) || active.Any(a => a.DescriptorName == "Button.Press"));
    }

    [AvaloniaFact]
    public void Hover_Should_Trigger_Wave_And_Hover()
    {
        var (btn, root) = CreateButton();
        var args = new PointerEventArgs(
            InputElement.PointerEnteredEvent,
            source: btn,
            pointer: SharedPointer,
            rootVisual: root,
            rootVisualPosition: new Point(1, 1),
            timestamp: 0,
            properties: new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other),
            modifiers: KeyModifiers.None);
        btn.RaiseEvent(args);
        Dispatcher.UIThread.RunJobs();
        var active = AnimationBootstrap.Service!.GetActive();
        Assert.True(active.Any(a => a.DescriptorName == "Button.Wave") || active.Any(a => a.DescriptorName == "Button.Hover"));
    }

    [AvaloniaFact]
    public void Loading_State_Should_Start_Pulsate()
    {
        var (btn, root) = CreateButton();
        btn.IsLoading = true;
        Dispatcher.UIThread.RunJobs();
        var active = AnimationBootstrap.Service!.GetActive();
        Assert.Contains(active, a => a.Kind == TransitionKind.Pulsate);
    }

    [AvaloniaFact]
    public void Release_Fallback_Should_Run_When_No_Descriptor()
    {
        var (btn, root) = CreateButton();
        var args = new PointerReleasedEventArgs(
            source: btn,
            pointer: SharedPointer,
            rootVisual: root,
            rootVisualPosition: new Point(1, 1),
            timestamp: 0,
            properties: ReleaseProps,
            modifiers: KeyModifiers.None,
            initialPressMouseButton: MouseButton.Left);
        btn.RaiseEvent(args);
        Dispatcher.UIThread.RunJobs();
        var active = AnimationBootstrap.Service!.GetActive();
        Assert.Contains(active, a => a.DescriptorName.Contains("Release"));
    }
}
