using System;
using System.Collections.Generic;
using Av.Animation.Core.Model;
using Av.Animation.Core.Registry;
using Av.Animation.Runtime.Runner;

namespace Av.Animation.Runtime.Service;

/// <summary><see cref="IAnimationService"/> 的默认实现：把注册表查找与运行器播放拼在一起，实例由 <c>AnimationBootstrap</c> 创建并暴露为 <c>AnimationBootstrap.Service</c>。</summary>
public sealed class AnimationService : IAnimationService
{
    private readonly ITransitionRegistry _registry;
    private readonly AnimationRunner _runner;
    private readonly IServiceProvider _services;

    /// <summary>
    /// 初始化 <see cref="AnimationService"/> 实例。
    /// </summary>
    /// <param name="registry">过渡描述符注册表。</param>
    /// <param name="runner">底层动画运行器。</param>
    /// <param name="services">供适配器解析依赖的服务提供者。</param>
    public AnimationService(ITransitionRegistry registry, AnimationRunner runner, IServiceProvider services)
    {
        _registry = registry;
        _runner = runner;
        _services = services;
    }

    /// <summary>按过渡名播放：先在注册表里按名查找，<b>找不到直接返回 <c>false</c></b>（不抛异常、不记问题、不写任何属性）；找到则交给运行器播放并返回 <c>true</c>。</summary>
    /// <remarks>本方法返回 <c>true</c> 只代表"过渡存在且播放请求被受理"，<b>不代表动画真的开始了</b>——冲突策略为忽略/排队时运行器会静默不启动。</remarks>
    public bool Play(object target, string transitionName, AnimationConflictPolicy policy = AnimationConflictPolicy.ReplaceSameKind)
    {
        if (!_registry.TryGet(transitionName, out var descriptor)) return false;
        _runner.Play(target, descriptor, _services, policy);
        return true;
    }

    /// <summary>按描述直接播放（跳过按名查找，用于程序化构造的一次性动画，如 <c>TransitionBehavior</c> 抬起时的临时回弹）。</summary>
    /// <remarks>无返回值、无存在性检查：<paramref name="descriptor"/> 为 <c>null</c> 会在运行器里抛 <c>NullReferenceException</c>。</remarks>
    public void Play(object target, TransitionDescriptor descriptor, AnimationConflictPolicy policy = AnimationConflictPolicy.ReplaceSameKind)
    {
        _runner.Play(target, descriptor, _services, policy);
    }

    /// <summary>取消目标上的动画：<paramref name="kind"/> 为 <c>null</c>（默认）时移除该目标的全部动画，否则只取消该种类的步骤。仅停止推进，不回滚属性值。</summary>
    public void Cancel(object target, TransitionKind? kind = null) => _runner.Cancel(target, kind);

    /// <summary>当前在播动画快照（转发运行器）；每次调用新建列表，可安全持有。排队等待启动的动画不在其中。</summary>
    public IReadOnlyList<ActiveAnimationInfo> GetActive() => _runner.GetActive();

    /// <summary>停止服务：转发到运行器的 <c>Shutdown</c>（清空序列并停掉帧时间源）。调用后本实例不再推进任何动画，应由应用退出流程调用一次。</summary>
    public void Shutdown() => _runner.Shutdown();
}
