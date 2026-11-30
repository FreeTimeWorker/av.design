using Av.Animation.Core.Model;

namespace Av.Animation.Runtime.Adapters;

/// <summary>程序集内部扩展点：需要知道"本帧的值来自哪个步骤"的单通道适配器实现本接口。
/// 典型场景是按步骤种类区分轴向的 <see cref="TransitionKind.ScaleX"/>/<see cref="TransitionKind.ScaleY"/>
/// 与 <see cref="TransitionKind.TranslateX"/>/<see cref="TransitionKind.TranslateY"/>——有了步骤上下文，
/// 适配器不必再把"当前轴"这类信息记在控件资源上（那会在同一控件上并发两个轴时互相覆盖）。</summary>
/// <remarks>运行器在调 <see cref="IAnimationAdapter.Apply"/> 之前优先走 <see cref="ApplyWithStep"/>；
/// 未实现本接口的适配器（含外部扩展）行为不变。本接口不属于公开扩展契约，仅在本程序集内使用。</remarks>
internal interface IStepAwareAnimationAdapter
{
    /// <summary>把当前帧插值结果 <paramref name="value"/> 写入目标上 <paramref name="step"/> 所代表的属性（单通道语义，每帧调用一次）。
    /// 与 <see cref="IAnimationAdapter.Apply"/> 同契约：必须幂等、目标类型不符时静默忽略、不得抛异常。</summary>
    void ApplyWithStep(object target, double value, TransitionStep step);
}
