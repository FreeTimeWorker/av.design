using System;
using System.Collections.Generic;

namespace Av.Animation.Runtime.Easing;

/// <summary>缓动函数：输入归一化进度（0 = 起点，1 = 终点），返回归一化后的进度。
/// 允许返回超出 [0,1] 的值（如 <c>Overshoot</c> 回弹曲线），调用方不应假设返回值落在区间内。</summary>
public delegate double EasingFunc(double t);

/// <summary>缓动曲线查找表：把曲线键（如 <c>AccelerateDecelerate</c>）映射到缓动函数。
/// 运行器建步骤时调用一次（<c>step.CurveKey ?? step.EasingKey</c>）；未注册的键会退化为线性 <c>t =&gt; t</c>，不报错。</summary>
public interface IEasingProvider
{
    /// <summary>按曲线键取缓动函数。返回 <c>false</c> 表示该键未注册（此时 <paramref name="func"/> 为 <c>null</c>），调用方须容忍而不应抛异常。
    /// 键的比较方式由实现决定（默认实现不区分大小写）。</summary>
    bool TryGet(string key, out EasingFunc func);
}

/// <summary>可写的缓动注册表：扩展者用它注册自定义曲线（弹簧、回弹等）。<c>AnimationBootstrap.EasingRegistry</c> 即本接口，
/// 可在初始化回调 <c>configureEasings</c> 里注册，也可在运行期追加。</summary>
public interface IEasingRegistry : IEasingProvider
{
    /// <summary>注册或覆盖一条曲线：同名键静默覆盖，不报错、不判重。运行中的步骤不会改用新曲线——曲线在建步骤时就已绑定。</summary>
    void AddOrReplace(string key, EasingFunc func);
}

/// <summary>默认缓动提供者：内置 6 条曲线——<c>Linear</c>、<c>Accelerate</c>（t²）、<c>Decelerate</c>、<c>AccelerateDecelerate</c>、<c>Emphasized</c>、<c>Overshoot</c>（回弹，会返回大于 1 的值）。
/// 字典不区分大小写；实现非线程安全，请在初始化 / UI 线程上注册自定义曲线。</summary>
public sealed class DefaultEasingProvider : IEasingRegistry
{
    private readonly Dictionary<string, EasingFunc> _map;

    /// <summary>
    /// 初始化 <see cref="DefaultEasingProvider"/> 实例并注册内置的 6 条缓动曲线。
    /// </summary>
    public DefaultEasingProvider()
    {
        _map = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Linear"] = t => t,
            ["Accelerate"] = t => t * t,
            ["Decelerate"] = t => 1 - (1 - t) * (1 - t),
            ["AccelerateDecelerate"] = t => 0.5 - Math.Cos(t * Math.PI) / 2,
            ["Emphasized"] = t => { t -= 1; return t * t * t + 1; },
            ["Overshoot"] = t =>
            {
                const double s = 1.70158;
                t -= 1;
                return t * t * ((s + 1) * t + s) + 1;
            }
        };
    }

    /// <summary>字典查找（<b>不区分大小写</b>）：内置 6 条曲线 + 所有经 <see cref="AddOrReplace"/> 注册的键。未命中返回 <c>false</c> 且 <paramref name="func"/> 为 <c>null</c>。</summary>
    public bool TryGet(string key, out EasingFunc func) => _map.TryGetValue(key, out func!);

    /// <summary>写入或覆盖指定键的曲线函数（覆盖是静默的）；键同样不区分大小写。<c>func</c> 为 <c>null</c> 时不做检查——运行到该曲线会抛 <c>NullReferenceException</c>，请传有效委托。</summary>
    public void AddOrReplace(string key, EasingFunc func) => _map[key] = func;
}
