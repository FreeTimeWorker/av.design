using Av.Animation.Core.Model;
using Av.Animation.Runtime.Adapters;
using Av.Animation.Runtime.Easing;
using Av.Animation.Runtime.Options;
using Av.Animation.Runtime.Runner;
using Av.Animation.Runtime.ValueDurations;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Xunit;

namespace Av.Animation.Tests;

/// <summary>
/// 多通道适配器（外边距 / 圆角 / 颜色）"不带关键帧也能动"的回归测试。
/// <para>规格来源：<c>IAnimationAdapter.ResolveChannelRange</c> 的多通道契约——起止通道值由适配器解析
/// （显式 <c>Channels</c> → <c>ValueKey</c> 资源向量 → 标量 <c>ExplicitTo</c>），而不是修复前那样
/// "把起点复制成终点"（视觉上纹丝不动）。</para>
/// </summary>
[Collection("Avalonia")]
public class AdapterChannelRangeTests
{
    private sealed class EmptyServices : IServiceProvider
    {
        public object? GetService(Type serviceType) => null;
    }

    private static readonly IServiceProvider Services = new EmptyServices();

    [AvaloniaFact]
    public void Margin_Explicit_To_Spreads_Over_All_Channels()
    {
        var target = new Border { Margin = new Thickness(2) };
        var adapter = new MarginAnimationAdapter();
        var step = new TransitionStep(TransitionKind.Margin, "Button.Press", "Linear", null, null, 12);

        var (from, to) = adapter.ResolveChannelRange(target, step, Services);

        Assert.Equal(new[] { 2d, 2d, 2d, 2d }, from);
        Assert.Equal(new[] { 12d, 12d, 12d, 12d }, to);
    }

    [AvaloniaFact]
    public void Margin_Reads_Thickness_Resource_Vector()
    {
        var target = new Border();
        target.Resources["Test.Thickness.Padding"] = new Thickness(1, 2, 3, 4);
        var adapter = new MarginAnimationAdapter();
        var step = new TransitionStep(TransitionKind.Margin, "Button.Press", "Linear", "Test.Thickness.Padding");

        var (from, to) = adapter.ResolveChannelRange(target, step, Services);

        Assert.Equal(new[] { 0d, 0d, 0d, 0d }, from);
        Assert.Equal(new[] { 1d, 2d, 3d, 4d }, to);
    }

    [AvaloniaFact]
    public void Margin_Explicit_Channels_Win_Over_Resources()
    {
        var target = new Border();
        target.Resources["Test.Thickness.Padding"] = new Thickness(1, 2, 3, 4);
        var adapter = new MarginAnimationAdapter();
        var step = new TransitionStep(TransitionKind.Margin, "Button.Press", "Linear", "Test.Thickness.Padding", null, null, null, null, null, null, null, new[] { 9d, 9d, 9d, 9d });

        var (_, to) = adapter.ResolveChannelRange(target, step, Services);

        Assert.Equal(new[] { 9d, 9d, 9d, 9d }, to);
    }

    [AvaloniaFact]
    public void CornerRadius_Reads_CornerRadius_Resource_Vector()
    {
        var target = new Border { CornerRadius = new CornerRadius(2) };
        target.Resources["Test.Corner"] = new CornerRadius(8, 9, 10, 11);
        var adapter = new CornerRadiusAnimationAdapter();
        var step = new TransitionStep(TransitionKind.CornerRadius, "Button.Press", "Linear", "Test.Corner");

        var (from, to) = adapter.ResolveChannelRange(target, step, Services);

        Assert.Equal(new[] { 2d, 2d, 2d, 2d }, from);
        Assert.Equal(new[] { 8d, 9d, 10d, 11d }, to);
    }

    [AvaloniaFact]
    public void CornerRadius_Missing_Resource_Keeps_Start_Value()
    {
        var target = new Border { CornerRadius = new CornerRadius(2) };
        var adapter = new CornerRadiusAnimationAdapter();
        var step = new TransitionStep(TransitionKind.CornerRadius, "Button.Press", "Linear", "Test.Does.Not.Exist");

        var (from, to) = adapter.ResolveChannelRange(target, step, Services);

        Assert.Equal(from, to); // 取不到 → 不动（而不是抛异常 / 乱跳）
    }

    [AvaloniaFact]
    public void Color_Resolves_Target_Color_Into_Channels()
    {
        var target = new Border { Background = new SolidColorBrush(Colors.Black) };
        target.Resources["Test.Color.Hover"] = Color.FromRgb(255, 0, 0);
        var adapter = new ColorAnimationAdapter();
        var step = new TransitionStep(TransitionKind.Color, "Button.Hover", "Linear", "Test.Color.Hover");

        var (from, to) = adapter.ResolveChannelRange(target, step, Services);

        Assert.Equal(0d, from[0], 3);   // 起点 = 当前背景（黑）
        Assert.Equal(1d, from[3], 3);
        Assert.Equal(1d, to[0], 3);     // 终点 = 资源色（红）
        Assert.Equal(0d, to[1], 3);
        Assert.Equal(0d, to[2], 3);
        Assert.Equal(1d, to[3], 3);
    }

    [AvaloniaFact]
    public void Color_Missing_Resource_Keeps_Start_Color()
    {
        var target = new Border { Background = new SolidColorBrush(Colors.Black) };
        var adapter = new ColorAnimationAdapter();
        var step = new TransitionStep(TransitionKind.Color, "Button.Hover", "Linear", "Test.Color.Does.Not.Exist");

        var (from, to) = adapter.ResolveChannelRange(target, step, Services);

        Assert.Equal(from, to);
    }

    [AvaloniaFact]
    public void Pulsate_Uses_Scoped_Low_Opacity_Key()
    {
        var target = new Border();
        target.Resources["Av.Double.Slider.LoadingPulsateOpacityLow"] = 0.2;
        var adapter = new PulsateAnimationAdapter();
        var step = new TransitionStep(TransitionKind.Pulsate, "Slider.Hover", "Linear");

        var (from, to) = adapter.ResolveRange(target, step, Services);

        Assert.Equal(1.0, from);
        Assert.Equal(0.2, to, 3);
    }

    [AvaloniaFact]
    public void Pulsate_Size_Token_Duration_Falls_Back_To_Default()
    {
        var target = new Border();
        var adapter = new PulsateAnimationAdapter();
        // 尺寸类时长键（无作用域）→ 回落 Button 键（此处也不存在）→ 兜底 0.4
        var step = new TransitionStep(TransitionKind.Pulsate, "SM", "Linear");

        var (_, to) = adapter.ResolveRange(target, step, Services);

        Assert.Equal(0.4, to, 3);
    }

    [AvaloniaFact]
    public void ScaleXY_Applies_Only_The_Step_Axis_Without_Resource_Side_Channel()
    {
        var target = new Border();
        var adapter = new ScaleXYAnimationAdapter();
        var stepX = new TransitionStep(TransitionKind.ScaleX, "Button.Press", "Linear");
        var stepY = new TransitionStep(TransitionKind.ScaleY, "Button.Press", "Linear");

        adapter.ResolveRange(target, stepX, Services); // 修复前这里会写入 __last_scale_axis
        adapter.ApplyWithStep(target, 2, stepX);

        var transform = Assert.IsType<ScaleTransform>(target.RenderTransform);
        Assert.Equal(2, transform.ScaleX);
        Assert.Equal(1, transform.ScaleY);

        adapter.ApplyWithStep(target, 3, stepY);

        Assert.Equal(2, transform.ScaleX); // X 不被 Y 的帧串改
        Assert.Equal(3, transform.ScaleY);
        Assert.False(target.Resources.ContainsKey("__last_scale_axis"));
    }

    [AvaloniaFact]
    public void TranslateXY_Applies_Only_The_Step_Axis_Without_Resource_Side_Channel()
    {
        var target = new Border();
        var adapter = new TranslateAnimationAdapter();
        var stepX = new TransitionStep(TransitionKind.TranslateX, "Button.Press", "Linear");
        var stepY = new TransitionStep(TransitionKind.TranslateY, "Button.Press", "Linear");

        adapter.ResolveRange(target, stepY, Services);
        adapter.ApplyWithStep(target, 8, stepX);
        adapter.ApplyWithStep(target, -4, stepY);

        var transform = Assert.IsType<TranslateTransform>(target.RenderTransform);
        Assert.Equal(8, transform.X);
        Assert.Equal(-4, transform.Y);
        Assert.False(target.Resources.ContainsKey("__last_translate_axis"));
    }
}

/// <summary>
/// 多通道步骤经运行器逐帧写入的端到端回归：修复前 <c>toChannels</c> 恒等于起点（不带关键帧就不动），
/// 现在按适配器解析出的目标通道插值，属性应真正到达目标值。
/// </summary>
[Collection("Avalonia")]
public class MultiChannelRunnerTests
{
    private sealed class ManualTimeSource : ITimeSource
    {
        public TimeSpan Now { get; private set; }
        public event Action? Tick;
        public void Advance(TimeSpan amount)
        {
            Now += amount;
            Tick?.Invoke();
        }
        public void Shutdown() { }
    }

    private sealed class EmptyServices : IServiceProvider
    {
        public object? GetService(Type serviceType) => null;
    }

    private static AnimationRunner CreateRunner(ManualTimeSource time, params IAnimationAdapter[] adapters)
        => new(time,
            new DefaultEasingProvider(),
            new DefaultDurationProvider(),
            new DefaultValueResolver(),
            new AnimationOptions(),
            adapters);

    [AvaloniaFact]
    public void Margin_Step_Without_Keyframes_Reaches_Target()
    {
        var time = new ManualTimeSource();
        var runner = CreateRunner(time, new MarginAnimationAdapter());
        var target = new Border { Width = 80, Height = 32, Margin = new Thickness(0) };
        var step = new TransitionStep(TransitionKind.Margin, "Button.Press", "Linear", null, null, 12);

        runner.Play(target, TransitionDescriptorFactory.Single("MarginTo12", step), new EmptyServices());
        time.Advance(TimeSpan.FromMilliseconds(200)); // 超过默认 90ms

        Assert.Equal(12d, target.Margin.Left, 3);
        Assert.Equal(12d, target.Margin.Top, 3);
        Assert.Equal(12d, target.Margin.Right, 3);
        Assert.Equal(12d, target.Margin.Bottom, 3);
    }

    [AvaloniaFact]
    public void Color_Step_Without_Keyframes_Reaches_Target_Color()
    {
        var time = new ManualTimeSource();
        var runner = CreateRunner(time, new ColorAnimationAdapter());
        var target = new Border { Width = 80, Height = 32, Background = new SolidColorBrush(Colors.Black) };
        target.Resources["Test.Color.Hover"] = Colors.White;
        var step = new TransitionStep(TransitionKind.Color, "Button.Hover", "Linear", "Test.Color.Hover");

        runner.Play(target, TransitionDescriptorFactory.Single("ColorToWhite", step), new EmptyServices());
        time.Advance(TimeSpan.FromMilliseconds(200));

        var brush = Assert.IsType<SolidColorBrush>(target.Background);
        Assert.Equal(Colors.White, brush.Color);
    }

    [AvaloniaFact]
    public void CornerRadius_Step_Without_Keyframes_Reaches_Target()
    {
        var time = new ManualTimeSource();
        var runner = CreateRunner(time, new CornerRadiusAnimationAdapter());
        var target = new Border { Width = 80, Height = 32, CornerRadius = new CornerRadius(0) };
        var step = new TransitionStep(TransitionKind.CornerRadius, "Button.Press", "Linear", null, null, 6);

        runner.Play(target, TransitionDescriptorFactory.Single("CornerTo6", step), new EmptyServices());
        time.Advance(TimeSpan.FromMilliseconds(200));

        Assert.Equal(new CornerRadius(6, 6, 6, 6), target.CornerRadius);
    }

    [AvaloniaFact]
    public void ScaleX_And_ScaleY_Steps_In_Same_Group_Keep_Own_Axis()
    {
        var time = new ManualTimeSource();
        var runner = CreateRunner(time, new ScaleXYAnimationAdapter());
        var target = new Border { Width = 80, Height = 32 };
        var stepX = new TransitionStep(TransitionKind.ScaleX, "Button.Press", "Linear", null, 1d, 2d);
        var stepY = new TransitionStep(TransitionKind.ScaleY, "Button.Press", "Linear", null, 1d, 0.5d);
        var descriptor = new TransitionDescriptor("ScaleBoth",
            new[] { new TransitionStepGroup(new[] { stepX, stepY }) });

        runner.Play(target, descriptor, new EmptyServices());
        time.Advance(TimeSpan.FromMilliseconds(200));

        var transform = Assert.IsType<ScaleTransform>(target.RenderTransform);
        Assert.Equal(2d, transform.ScaleX, 3);
        Assert.Equal(0.5d, transform.ScaleY, 3);
    }
}
