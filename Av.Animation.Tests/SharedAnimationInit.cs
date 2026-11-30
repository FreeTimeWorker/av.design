using Av.Animation;

namespace Av.Animation.Tests;

/// <summary>
/// 共享的 AnimationBootstrap 初始化辅助：所有需要全局动画状态的测试类共用同一行集合，
/// 利用 AnimationBootstrap.Initialize 的幂等语义（已初始化则直接返回）保证状态一致。
/// </summary>
internal static class SharedAnimationInit
{
    /// <summary>
    /// 测试共用的过渡 DSL 行集合。包含合法（简单/并行/关键帧/曲线后缀/延迟重复）与
    /// 非法（缺 '=' / 未知 Kind / 分段不足）两类输入，用于同时验证解析与 Issues 记录。
    /// </summary>
    public static readonly string[] Lines =
    {
        "Button.Press=Scale:Button.Press:Accelerate",
        "Button.Release=Scale:Button.Release:Decelerate",
        "Button.Hover=[Scale:Button.Hover:AccelerateDecelerate,Opacity:Button.Hover:Linear]",
        "Button.HoverLeave=Scale:Button.HoverLeave:Decelerate",
        "Button.Ripple=Ripple:Button.Press:Linear",
        "Button.Wave=TranslateY:Button.Hover:Linear{0=0,0.25=-6,0.5=0,0.75=6,1=0}#SpringMedium",
        "Button.AttentionPulsate=Pulsate:Button.Press:AccelerateDecelerate:0:-1",
        "Test.Complex=Scale:Button.Press:Accelerate:100:3@Av.Value.Scale#BezierCustom{0=1,0.5=0.92,1=1}",
        "Broken.NoEquals",
        "Bad.Kind=NotAKind:XS:Linear",
        "Bad.Parts=Opacity"
    };

    /// <summary>幂等地确保全局动画系统已初始化；已初始化则复用现有状态。</summary>
    public static void EnsureInitialized()
    {
        if (!AnimationBootstrap.IsInitialized)
        {
            AnimationBootstrap.Initialize(Lines);
        }
    }

    /// <summary>恢复到共享初始化状态（供改动了全局状态的测试在 finally 中调用）。</summary>
    public static void RestoreSharedState()
    {
        AnimationBootstrap.Shutdown();
        AnimationBootstrap.Initialize(Lines);
    }
}
