using System;
using Avalonia.Threading;

namespace Av.Animation.Runtime.Runner;

/// <summary>默认时间源：用一个 16ms、<c>DispatcherPriority.Render</c> 的 <c>DispatcherTimer</c> 驱动帧心跳，因此动画运行在 UI 线程上（可直接写控件属性）。</summary>
public sealed class CompositionTimeSource : ITimeSource
{
    /// <summary>帧心跳：由内部定时器每 16ms 在 UI 线程触发一次。<b>构造时定时器即已启动</b>，与是否有人订阅无关。</summary>
    public event Action? Tick;
    /// <summary>当前时间戳，取自 <c>Environment.TickCount64</c>（进程启动起算的毫秒数，<b>不是墙上时钟</b>）。单调递增且不受系统时间调整影响。</summary>
    public TimeSpan Now => TimeSpan.FromMilliseconds(Environment.TickCount64);

    private readonly DispatcherTimer _timer;

    /// <summary>
    /// 初始化 <see cref="CompositionTimeSource"/> 实例，并立即启动每 16ms 触发一次的 UI 线程帧定时器。
    /// </summary>
    public CompositionTimeSource()
    {
        _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, (_, _) => Tick?.Invoke());
        _timer.Start();
    }

    /// <summary>停止帧定时器。停止后 <see cref="Now"/> 仍然可用（只是不再推进动画），且<b>不会</b>清空 <see cref="Tick"/> 的订阅者；重复调用是幂等的。</summary>
    public void Shutdown()
    {
        _timer.Stop();
    }
}
