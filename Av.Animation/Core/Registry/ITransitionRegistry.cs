using System.Collections.Generic;
using Av.Animation.Core.Model;

namespace Av.Animation.Core.Registry;

/// <summary>过渡描述符注册表：按名（或名前缀）查找可播放的过渡。
/// <c>IAnimationService.Play(target, transitionName, policy)</c> 只通过本接口按名取描述符，
/// 因此替换实现即可改变"过渡从哪里来"（如从数据库/远程配置加载）。</summary>
public interface ITransitionRegistry
{
    /// <summary>按名查找过渡描述。未命中返回 <c>false</c>（此时 <paramref name="descriptor"/> 为 <c>null</c>）——调用方（如 <c>AnimationService.Play</c>）据此静默放弃播放，不抛异常。</summary>
    bool TryGet(string name, out TransitionDescriptor descriptor);

    /// <summary>取名字以指定前缀开头的全部过渡（<c>StartsWith</c> 比较，区分大小写）。用于按控件系列（如 <c>"Button."</c>）批量取用或诊断枚举。无匹配时返回空列表。</summary>
    IReadOnlyList<TransitionDescriptor> GetByScope(string scopePrefix);

    /// <summary>全部已注册的过渡（实现定义的顺序；内置实现为注册/加载顺序）。</summary>
    IReadOnlyList<TransitionDescriptor> All { get; }
}
