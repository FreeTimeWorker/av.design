using System;

namespace Av.Animation.Runtime.Runner;

/// <summary>时间源：给动画运行器提供"当前时间"与"帧心跳"。抽象它是为了让测试能以手动推进的假时间驱动动画，而不是等真实时钟。</summary>
/// <remarks>实现须保证 <see cref="Now"/> 单调不减（运行器用它算进度，回退会导致进度倒退）；<see cref="Tick"/> 的触发线程即动画写值线程，
/// 默认实现为 UI 线程——换实现时请自行保证回调内的属性写入是安全的。</remarks>
public interface ITimeSource
{
    /// <summary>当前时间戳，单位毫秒（以 <c>TimeSpan</c> 承载）。只要求相对大小有意义（运行器只做减法），不要求是墙上时钟。</summary>
    TimeSpan Now { get; }
    /// <summary>帧心跳（约每帧一次）。运行器在构造时订阅它推进所有在播动画；订阅者不得在回调里抛异常——异常会冒泡到触发线程。</summary>
    event Action? Tick; // raised ~per frame
    /// <summary>停止计时并释放资源；调用后不应再触发 <see cref="Tick"/>。由运行器 / 引导入口在退出时调用，重复调用应安全。</summary>
    void Shutdown();
}
