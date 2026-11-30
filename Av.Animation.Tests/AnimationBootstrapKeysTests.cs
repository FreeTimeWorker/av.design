using Av.Animation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Xunit;

namespace Av.Animation.Tests;

/// <summary>
/// AnimationBootstrap.InitializeFromKeys / InitializeFromResources 契约测试。
/// 规格来源：Document/Av.Animation.md §8 初始化方式二（从 keys.toml 文件初始化）。
/// 注意：本类自行管理全局状态（Shutdown → 初始化 → 恢复共享状态），须与其它测试串行（同 Collection）。
/// </summary>
[Collection("Avalonia")]
public class AnimationBootstrapKeysTests
{
    /// <summary>仓库真实的 keys.toml 绝对路径（含 38 个 #include 组件片段）。</summary>
    private const string KeysTomlPath = @"D:\Avalonia_Project\Design\Design\Themes\keys.toml";

    [AvaloniaFact]
    public void InitializeFromKeys_RealFile_Initializes_System()
    {
        try
        {
            AnimationBootstrap.Shutdown();
            AnimationBootstrap.InitializeFromKeys(KeysTomlPath, new ResourceDictionary());

            Assert.True(AnimationBootstrap.IsInitialized);
            Assert.NotNull(AnimationBootstrap.Service);
            Assert.NotNull(AnimationBootstrap.Registry);
            Assert.NotNull(AnimationBootstrap.Parser);

            // keys.toml（含 include 片段）中的过渡应被注册
            Assert.True(AnimationBootstrap.Registry!.TryGet("Button.Press", out _));
            Assert.True(AnimationBootstrap.Registry.TryGet("Button.Ripple", out _));
            Assert.True(AnimationBootstrap.Registry.TryGet("Button.Wave", out _));
            Assert.True(AnimationBootstrap.Registry.TryGet("FadeIn", out _));
            Assert.True(AnimationBootstrap.Registry.TryGet("TextBox.Focus", out _));
        }
        finally
        {
            SharedAnimationInit.RestoreSharedState();
        }
    }

    [AvaloniaFact]
    public void InitializeFromKeys_RealFile_Records_Issues_For_Unsupported_DSL()
    {
        try
        {
            AnimationBootstrap.Shutdown();
            AnimationBootstrap.InitializeFromKeys(KeysTomlPath, new ResourceDictionary());

            var issues = AnimationBootstrap.Issues;
            // ElevationChange=ShadowDepth:SM:Emphasized —— TransitionKind 无 ShadowDepth
            Assert.Contains(issues, i => i.Message.Contains("Unknown kind 'ShadowDepth'", StringComparison.Ordinal));
            // Page.Enter=FadeIn+TranslateY / Page.Exit —— 名称组合语法无法解析
            Assert.Contains(issues, i => i.Message.Contains("Expect Kind:Duration:Easing", StringComparison.Ordinal));
        }
        finally
        {
            SharedAnimationInit.RestoreSharedState();
        }
    }

    [AvaloniaFact]
    public void InitializeFromKeys_RealFile_Parallel_Dsl_Misparsed()
    {
        // 规格意图：keys.toml 中 Button.HoverLeave=Scale:SM:Decelerate+Elevation:SM:Decelerate
        // 表示两个并行步骤（Scale + Elevation）。文档 Av.Animation.md §12 规定并行语法为 [A,B]。
        // 实际：TransitionParser 不识别 '+' 分隔符，静默解析为单个 Scale 步骤（easing 被污染为
        // "Decelerate+Elevation"），且不产生任何 ParseIssue。
        try
        {
            AnimationBootstrap.Shutdown();
            AnimationBootstrap.InitializeFromKeys(KeysTomlPath, new ResourceDictionary());

            Assert.True(AnimationBootstrap.Registry!.TryGet("Button.HoverLeave", out var descriptor));
            Assert.Equal(2, descriptor!.Groups[0].Steps.Count); // 期望并行 2 步
        }
        finally
        {
            SharedAnimationInit.RestoreSharedState();
        }
    }

    [AvaloniaFact]
    public void InitializeFromResources_Reads_AvTransition_Keys()
    {
        try
        {
            AnimationBootstrap.Shutdown();

            var resources = new ResourceDictionary
            {
                ["Av.Transition.Test.FadeIn"] = "Opacity:Button.Press:Linear"
            };
            AnimationBootstrap.InitializeFromResources(resources);

            Assert.True(AnimationBootstrap.IsInitialized);
            Assert.True(AnimationBootstrap.Registry!.TryGet("Test.FadeIn", out var descriptor));
            Assert.NotNull(descriptor);
            // InitializeFromResources 会将 DurationProvider 切换为资源型实现
            Assert.IsType<Av.Animation.Runtime.ValueDurations.ResourceDurationProvider>(AnimationBootstrap.DurationProvider);
        }
        finally
        {
            SharedAnimationInit.RestoreSharedState();
        }
    }

    [AvaloniaFact]
    public void InitializeFromKeys_Nonexistent_File_Throws_FileNotFound()
    {
        try
        {
            AnimationBootstrap.Shutdown();
            Assert.Throws<FileNotFoundException>(() =>
                AnimationBootstrap.InitializeFromKeys(@"D:\Avalonia_Project\Design\Design\Themes\does-not-exist.toml",
                    new ResourceDictionary()));
        }
        finally
        {
            SharedAnimationInit.RestoreSharedState();
        }
    }
}
