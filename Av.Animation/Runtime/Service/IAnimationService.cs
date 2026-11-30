using System.Collections.Generic;
using Av.Animation.Core.Model;
using Av.Animation.Runtime.Runner;

namespace Av.Animation.Runtime.Service;

/// <summary>
/// 动画播放服务：按过渡名或描述在目标对象上播放/取消动画。
/// 通常不自行实例化——应用引导后取 <see cref="AnimationBootstrap.Service"/> 使用。
/// </summary>
public interface IAnimationService
{
    /// <summary>按过渡名播放。返回 <c>false</c> 表示未找到该过渡（描述符缺失时不抛异常，静默返回 <c>false</c>）。</summary>
    /// <param name="target">动画作用的目标对象（通常是控件，或 <c>TransitionBehavior.TargetElement</c> 解析出的 PART）。</param>
    /// <param name="transitionName">过渡名（如 <c>Button.Press</c>）。</param>
    /// <param name="policy">与同目标上已在播放的动画冲突时的处理策略。</param>
    bool Play(object target, string transitionName, AnimationConflictPolicy policy = AnimationConflictPolicy.ReplaceSameKind);

    /// <summary>直接按描述播放（跳过按名查找，用于程序化构造的一次性动画）。</summary>
    void Play(object target, TransitionDescriptor descriptor, AnimationConflictPolicy policy = AnimationConflictPolicy.ReplaceSameKind);

    /// <summary>取消目标上的动画。<paramref name="kind"/> 为 <c>null</c> 时取消该目标上全部动画。</summary>
    void Cancel(object target, TransitionKind? kind = null);

    /// <summary>当前正在播放的动画快照（调试/诊断用）。</summary>
    IReadOnlyList<ActiveAnimationInfo> GetActive();

    /// <summary>停止服务并释放资源（应用退出时调用）。</summary>
    void Shutdown();
}
