using Av.Animation;
using Av.Animation.Core.Model;
using Av.Animation.Core.Parser;
using Av.Animation.Core.Registry;
using Av.Animation.Runtime.Service;
using Av.Animation.Runtime.ValueDurations;
using Av.Theme.Runtime;
using Avalonia.Headless.XUnit;
using Xunit;

namespace Av.Animation.Tests;

/// <summary>
/// AnimationBootstrap 静态引导类契约测试。
/// 规格来源：Document/Av.Animation.md §8（初始化/幂等/Shutdown）与 API 盘点报告 §2。
/// </summary>
[Collection("Avalonia")]
public class AnimationBootstrapTests
{
    static AnimationBootstrapTests()
    {
        SharedAnimationInit.EnsureInitialized();
    }

    [AvaloniaFact]
    public void IsInitialized_True_After_Initialize()
    {
        Assert.True(AnimationBootstrap.IsInitialized);
    }

    [AvaloniaFact]
    public void Service_Registry_Parser_NonNull_After_Initialize()
    {
        Assert.NotNull(AnimationBootstrap.Service);
        Assert.NotNull(AnimationBootstrap.Registry);
        Assert.NotNull(AnimationBootstrap.Parser);
        Assert.IsAssignableFrom<IAnimationService>(AnimationBootstrap.Service);
        Assert.IsAssignableFrom<ITransitionRegistry>(AnimationBootstrap.Registry);
        Assert.IsAssignableFrom<TransitionParser>(AnimationBootstrap.Parser);
    }

    [AvaloniaFact]
    public void Initialize_Is_Idempotent_Second_Call_Does_Not_Reset()
    {
        // 第二次 Initialize（不同行集合）应被忽略 —— 已初始化状态下不重置注册表
        AnimationBootstrap.Initialize(new[] { "Second.Set.Only=Opacity:XS:Linear" });

        Assert.True(AnimationBootstrap.IsInitialized);
        Assert.True(AnimationBootstrap.Registry!.TryGet("Button.Press", out _));
        Assert.False(AnimationBootstrap.Registry.TryGet("Second.Set.Only", out _));
    }

    [AvaloniaFact]
    public void Issues_Record_Invalid_Lines_Instead_Of_Throwing()
    {
        var issues = AnimationBootstrap.Issues;

        Assert.NotEmpty(issues);
        Assert.Contains(issues, i => i.Message.Contains("Missing '=' separator", StringComparison.Ordinal));
        Assert.Contains(issues, i => i.Message.Contains("Unknown kind", StringComparison.Ordinal));
        Assert.Contains(issues, i => i.Message.Contains("Expect Kind:Duration:Easing", StringComparison.Ordinal));
        Assert.All(issues, i => Assert.Equal(IssueSeverity.Error, i.Severity));
        Assert.All(issues, i => Assert.Equal(IssueCategory.Parse, i.Category));
    }

    [AvaloniaFact]
    public void Registry_Contains_Parsed_And_Injected_Transitions()
    {
        // 来自共享行集合的解析描述符
        Assert.True(AnimationBootstrap.Registry!.TryGet("Button.Press", out _));
        Assert.True(AnimationBootstrap.Registry.TryGet("Button.Hover", out _));
        Assert.True(AnimationBootstrap.Registry.TryGet("Button.Ripple", out _));
        Assert.True(AnimationBootstrap.Registry.TryGet("Button.Wave", out _));
        Assert.True(AnimationBootstrap.Registry.TryGet("Test.Complex", out _));
        // AddIfMissing 注入的扩展按钮过渡（不在共享行集合中）
        Assert.True(AnimationBootstrap.Registry.TryGet("Button.PressScaleX", out _));
        Assert.True(AnimationBootstrap.Registry.TryGet("Button.HoverMargin", out _));
        Assert.True(AnimationBootstrap.Registry.TryGet("Button.AttentionRipple", out _));
        Assert.False(AnimationBootstrap.Registry.TryGet("Does.Not.Exist", out _));
    }

    [AvaloniaFact]
    public void Shutdown_Resets_Global_State()
    {
        try
        {
            AnimationBootstrap.Shutdown();

            Assert.False(AnimationBootstrap.IsInitialized);
            Assert.Null(AnimationBootstrap.Service);
            Assert.Null(AnimationBootstrap.Registry);
            Assert.Null(AnimationBootstrap.Parser);
        }
        finally
        {
            SharedAnimationInit.RestoreSharedState();
        }
    }

    [AvaloniaFact]
    public void Can_Reinitialize_After_Shutdown()
    {
        try
        {
            AnimationBootstrap.Shutdown();
            AnimationBootstrap.Initialize(new[] { "Post.Shutdown=Scale:Button.Press:Accelerate" });

            Assert.True(AnimationBootstrap.IsInitialized);
            Assert.NotNull(AnimationBootstrap.Service);
            Assert.True(AnimationBootstrap.Registry!.TryGet("Post.Shutdown", out _));
        }
        finally
        {
            SharedAnimationInit.RestoreSharedState();
        }
    }

    [AvaloniaFact]
    public void SetMotionScale_Syncs_ThemeManager()
    {
        try
        {
            AnimationBootstrap.SetMotionScale(0);
            Assert.Equal(0, ThemeManager.Instance.MotionScale);
        }
        finally
        {
            AnimationBootstrap.SetMotionScale(1);
        }
    }

    [AvaloniaFact]
    public void Default_DurationProvider_Instance_Before_Resource_Initialization()
    {
        // 共享初始化走 Initialize（非 FromResources），DurationProvider 应保持默认实现
        Assert.IsType<DefaultDurationProvider>(AnimationBootstrap.DurationProvider);
    }
}

/// <summary>
/// DefaultDurationProvider 默认时长映射契约（纯逻辑）。
/// 规格来源：代码意图 —— Scale: Press=80ms / Release=110ms / Hover=120ms；
/// 其它 Kind: Press=90ms / Release=120ms / 默认=130ms。
/// </summary>
public class DefaultDurationProviderTests
{
    private readonly DefaultDurationProvider _provider = new();

    [Fact]
    public void Scale_Kind_Press_80ms()
    {
        Assert.Equal(TimeSpan.FromMilliseconds(80), _provider.Get("Button.Press", TransitionKind.Scale));
    }

    [Fact]
    public void Scale_Kind_Release_110ms()
    {
        Assert.Equal(TimeSpan.FromMilliseconds(110), _provider.Get("Button.Release", TransitionKind.Scale));
    }

    [Fact]
    public void Scale_Kind_Hover_120ms()
    {
        Assert.Equal(TimeSpan.FromMilliseconds(120), _provider.Get("Button.Hover", TransitionKind.Scale));
    }

    [Fact]
    public void NonScale_Kind_Press_90ms()
    {
        Assert.Equal(TimeSpan.FromMilliseconds(90), _provider.Get("Button.Press", TransitionKind.Opacity));
    }

    [Fact]
    public void NonScale_Kind_Release_120ms()
    {
        Assert.Equal(TimeSpan.FromMilliseconds(120), _provider.Get("Button.Release", TransitionKind.Opacity));
    }

    [Fact]
    public void Unknown_State_Defaults_To_120ms_For_Scale()
    {
        Assert.Equal(TimeSpan.FromMilliseconds(120), _provider.Get("Button.Idle", TransitionKind.Scale));
    }

    [Fact]
    public void Unknown_State_Defaults_To_130ms_For_Other_Kinds()
    {
        Assert.Equal(TimeSpan.FromMilliseconds(130), _provider.Get("Button.Idle", TransitionKind.Rotate));
    }

    [Fact]
    public void State_Inferred_From_Key_Suffix_When_Kind_Null()
    {
        // kind 为 null 时按 key 后缀推断状态：Press → 90ms（非 Scale）
        Assert.Equal(TimeSpan.FromMilliseconds(90), _provider.Get("Button.Press"));
    }
}

/// <summary>
/// ResourceDurationProvider 的 MotionScale 缩放契约（纯逻辑）。
/// 规格来源：代码意图 —— scale<1 时按比例缩短，scale 钳制到 [0,2]。
/// </summary>
public class ResourceDurationProviderTests
{
    [Fact]
    public void MotionScale_Half_Scales_Fallback_Duration()
    {
        var provider = new ResourceDurationProvider();
        provider.SetMotionScale(0.5);
        Assert.Equal(TimeSpan.FromMilliseconds(40), provider.Get("Button.Press", TransitionKind.Scale));
    }

    [Fact]
    public void MotionScale_Zero_Scales_To_Zero()
    {
        var provider = new ResourceDurationProvider();
        provider.SetMotionScale(0);
        Assert.Equal(TimeSpan.Zero, provider.Get("Button.Press", TransitionKind.Scale));
    }

    [Fact]
    public void MotionScale_Above_One_Does_Not_Scale()
    {
        var provider = new ResourceDurationProvider();
        provider.SetMotionScale(2); // 钳制上限
        Assert.Equal(TimeSpan.FromMilliseconds(80), provider.Get("Button.Press", TransitionKind.Scale));
    }

    [Fact]
    public void MotionScale_Negative_Clamps_To_Zero()
    {
        var provider = new ResourceDurationProvider();
        provider.SetMotionScale(-5);
        Assert.Equal(TimeSpan.Zero, provider.Get("Button.Press", TransitionKind.Scale));
    }
}
