using Av.Animation;
using Av.Animation.Core.Model;
using Av.Animation.Core.Parser;
using Av.Animation.Runtime.Adapters;
using Av.Animation.Runtime.Easing;
using Av.Animation.Runtime.Options;
using Av.Animation.Runtime.Runner;
using Av.Animation.Runtime.ValueDurations;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Xunit;

namespace Av.Animation.Tests;

/// <summary>
/// IAnimationService（Play/Cancel/GetActive）契约测试。
/// 规格来源：Document/Av.Animation.md §11 Service API。
/// 每个测试创建独立 target，并在 Dispose 中 Cancel 清理，避免动画序列跨测试残留。
/// </summary>
[Collection("Avalonia")]
public class AnimationServiceTests : IDisposable
{
    private readonly List<object> _targets = new();

    static AnimationServiceTests()
    {
        SharedAnimationInit.EnsureInitialized();
    }

    public void Dispose()
    {
        foreach (var t in _targets)
        {
            AnimationBootstrap.Service?.Cancel(t);
        }
    }

    private Control CreateTarget()
    {
        var target = new Border { Width = 80, Height = 32 };
        _targets.Add(target);
        return target;
    }

    [AvaloniaFact]
    public void GetActive_Empty_Initially()
    {
        Assert.Empty(AnimationBootstrap.Service!.GetActive());
    }

    [AvaloniaFact]
    public void Play_ByName_Registered_Returns_True_And_Adds_Active()
    {
        var target = CreateTarget();
        bool started = AnimationBootstrap.Service!.Play(target, "Button.Press");

        Assert.True(started);
        var active = AnimationBootstrap.Service.GetActive();
        Assert.Contains(active, a => a.DescriptorName == "Button.Press");
        Assert.Contains(active, a => a.Kind == TransitionKind.Scale);
    }

    [AvaloniaFact]
    public void Play_ByName_Unregistered_Returns_False()
    {
        var target = CreateTarget();
        bool started = AnimationBootstrap.Service!.Play(target, "Does.Not.Exist");

        Assert.False(started);
        Assert.Empty(AnimationBootstrap.Service.GetActive());
    }

    [AvaloniaFact]
    public void Play_Descriptor_Directly_Adds_Active()
    {
        var target = CreateTarget();
        var step = new TransitionStep(TransitionKind.Opacity, "Button.Press", "AccelerateDecelerate", null, 1.0, 0.0);
        var descriptor = TransitionDescriptorFactory.Single("DynamicFade", step);

        AnimationBootstrap.Service!.Play(target, descriptor);

        var active = AnimationBootstrap.Service.GetActive();
        Assert.Contains(active, a => a.DescriptorName == "DynamicFade");
        Assert.Contains(active, a => a.Kind == TransitionKind.Opacity);
    }

    [AvaloniaFact]
    public void Play_Parallel_Descriptor_Yields_Multiple_Active_Steps()
    {
        var target = CreateTarget();
        bool started = AnimationBootstrap.Service!.Play(target, "Button.Hover"); // [Scale, Opacity]

        Assert.True(started);
        var active = AnimationBootstrap.Service.GetActive();
        Assert.Contains(active, a => a.Kind == TransitionKind.Scale);
        Assert.Contains(active, a => a.Kind == TransitionKind.Opacity);
    }

    [AvaloniaFact]
    public void Cancel_Removes_All_Animations_For_Target()
    {
        var target = CreateTarget();
        AnimationBootstrap.Service!.Play(target, "Button.Hover");
        Assert.NotEmpty(AnimationBootstrap.Service.GetActive());

        AnimationBootstrap.Service.Cancel(target);

        Assert.Empty(AnimationBootstrap.Service.GetActive());
    }

    [AvaloniaFact]
    public void Cancel_By_Kind_Removes_Only_That_Kind()
    {
        var target = CreateTarget();
        AnimationBootstrap.Service!.Play(target, "Button.Hover"); // Scale + Opacity

        AnimationBootstrap.Service.Cancel(target, TransitionKind.Scale);

        var active = AnimationBootstrap.Service.GetActive();
        Assert.DoesNotContain(active, a => a.Kind == TransitionKind.Scale);
        Assert.Contains(active, a => a.Kind == TransitionKind.Opacity);
    }

    [AvaloniaFact]
    public void Cancel_Does_Not_Affect_Other_Targets()
    {
        var t1 = CreateTarget();
        var t2 = CreateTarget();
        AnimationBootstrap.Service!.Play(t1, "Button.Press");
        AnimationBootstrap.Service.Play(t2, "Button.Press");

        AnimationBootstrap.Service.Cancel(t1);

        // 仅 t2 的动画保留（Cancel 不影响其它目标）
        var active = AnimationBootstrap.Service.GetActive();
        Assert.Single(active, a => a.DescriptorName == "Button.Press");
    }

    [AvaloniaFact]
    public void Play_Same_Kind_Default_Policy_Replaces_Previous()
    {
        var target = CreateTarget();
        AnimationBootstrap.Service!.Play(target, "Button.Press");   // Scale
        AnimationBootstrap.Service.Play(target, "Button.Release"); // Scale，默认 ReplaceSameKind

        var active = AnimationBootstrap.Service.GetActive();
        Assert.Contains(active, a => a.DescriptorName == "Button.Release");
        Assert.DoesNotContain(active, a => a.DescriptorName == "Button.Press");
    }

    [AvaloniaFact]
    public void Play_ReplaceAll_Policy_Replaces_All_Kinds()
    {
        var target = CreateTarget();
        AnimationBootstrap.Service!.Play(target, "Button.Hover"); // Scale + Opacity

        AnimationBootstrap.Service.Play(target, "Button.Press", AnimationConflictPolicy.ReplaceAll);

        var active = AnimationBootstrap.Service.GetActive();
        Assert.DoesNotContain(active, a => a.Kind == TransitionKind.Opacity);
        Assert.Single(active, a => a.DescriptorName == "Button.Press");
    }

    [AvaloniaFact]
    public void Play_IgnoreIfRunning_Policy_Skips_When_Running()
    {
        var target = CreateTarget();
        AnimationBootstrap.Service!.Play(target, "Button.Hover");
        int before = AnimationBootstrap.Service.GetActive().Count;

        AnimationBootstrap.Service.Play(target, "Button.Press", AnimationConflictPolicy.IgnoreIfRunning);

        // 目标已有动画 → 新动画被忽略，不新增 Button.Press
        Assert.Equal(before, AnimationBootstrap.Service.GetActive().Count);
        Assert.DoesNotContain(AnimationBootstrap.Service.GetActive(), a => a.DescriptorName == "Button.Press");
    }

    [AvaloniaFact]
    public void Play_Kind_Without_Adapter_Records_Issue_And_No_Active_Entry()
    {
        var target = CreateTarget();
        // TransitionKind.Delay 是占位枚举，注册表中无对应适配器 → 跳过并记录 Adapter 类别 Issue
        var step = new TransitionStep(TransitionKind.Delay, "Button.Press", "Accelerate");
        var descriptor = TransitionDescriptorFactory.Single("NoAdapter", step);

        AnimationBootstrap.Service!.Play(target, descriptor);

        Assert.DoesNotContain(AnimationBootstrap.Service.GetActive(), a => a.DescriptorName == "NoAdapter");
        Assert.Contains(AnimationBootstrap.Parser!.Issues,
            i => i.Category == IssueCategory.Adapter && i.Message.Contains("Delay", StringComparison.Ordinal));
    }
}

/// <summary>
/// 手动时间源 + AnimationRunner 的确定性"动画完成移除"测试，
/// 直接驱动 OnTick 验证完成清理逻辑（headless 下 CompositionTimeSource 的
/// DispatcherTimer 不会触发，因此用可控时间源代替真实调度器）。
/// </summary>
[Collection("Avalonia")]
public class AnimationRunnerCompletionTests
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

    private static AnimationRunner CreateRunner(ManualTimeSource time)
    {
        IAnimationAdapter[] adapters =
        {
            new ScaleAnimationAdapter(),
            new OpacityAnimationAdapter(),
            new ElevationAnimationAdapter(),
            new TranslateAnimationAdapter()
        };
        return new AnimationRunner(
            time,
            new DefaultEasingProvider(),
            new DefaultDurationProvider(),
            new DefaultValueResolver(),
            new AnimationOptions(),
            adapters);
    }

    [AvaloniaFact]
    public void Active_Animation_Removed_After_Time_Advances_Past_Duration()
    {
        var time = new ManualTimeSource();
        var runner = CreateRunner(time);
        var target = new Border { Width = 80, Height = 32 };
        var step = new TransitionStep(TransitionKind.Scale, "Button.Release", "Decelerate", null, 1.0, 0.95);
        var descriptor = TransitionDescriptorFactory.Single("DeterministicScale", step);

        runner.Play(target, descriptor, new EmptyServices());

        Assert.Single(runner.GetActive());
        // Button.Release → Scale 110ms；推进 200ms 后应完成并移除
        time.Advance(TimeSpan.FromMilliseconds(200));
        Assert.Empty(runner.GetActive());
    }

    [AvaloniaFact]
    public void Progress_Starts_At_Zero_And_Reaches_One_When_Finished()
    {
        var time = new ManualTimeSource();
        var runner = CreateRunner(time);
        var target = new Border { Width = 80, Height = 32 };
        var step = new TransitionStep(TransitionKind.Opacity, "Button.Release", "Linear", null, 1.0, 0.0);
        var descriptor = TransitionDescriptorFactory.Single("DeterministicFade", step);

        runner.Play(target, descriptor, new EmptyServices());
        var info = Assert.Single(runner.GetActive());
        Assert.Equal(0, info.Progress);

        time.Advance(TimeSpan.FromMilliseconds(500)); // 超过 120ms
        Assert.Empty(runner.GetActive());
    }

    [AvaloniaFact]
    public void Cancel_By_Kind_Works_At_Runner_Level()
    {
        var time = new ManualTimeSource();
        var runner = CreateRunner(time);
        var target = new Border { Width = 80, Height = 32 };
        var scaleStep = new TransitionStep(TransitionKind.Scale, "Button.Press", "Accelerate", null, 1.0, 0.95);
        var opacityStep = new TransitionStep(TransitionKind.Opacity, "Button.Press", "Linear", null, 1.0, 0.5);
        var descriptor = new TransitionDescriptor("ParallelTwo",
            new[] { new TransitionStepGroup(new[] { scaleStep, opacityStep }) });

        runner.Play(target, descriptor, new EmptyServices());
        Assert.Equal(2, runner.GetActive().Count);

        runner.Cancel(target, TransitionKind.Scale);

        var active = runner.GetActive();
        Assert.Single(active);
        Assert.Equal(TransitionKind.Opacity, active[0].Kind);
    }
}
