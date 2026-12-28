using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Av.Theme.Tokens;
using Av.Animation.Runtime.Easing;

namespace Av.Animation;

/// <summary>
/// 动画资源构建器：将 <see cref="TokenGraph"/> 中的动画类字面量令牌（Duration/Easing/Transition 等）发射到指定的资源字典。
/// </summary>
public static class AnimationResourceBuilder
{
    private static readonly string[] AnimationCategories = new[]
    {
        "Duration","Easing","Transition","Delay","Repeat","Keyframe","Curve","Stagger","Group"
    };

    /// <summary>
    /// Emit into a provided ResourceDictionary.
    /// </summary>
    public static void Emit(TokenGraph graph, ResourceDictionary dict)
    {
        if (graph == null) throw new ArgumentNullException(nameof(graph));
        if (dict == null) throw new ArgumentNullException(nameof(dict));
        foreach (var kv in graph.LiteralValues.OrderBy(k=>k.Key, StringComparer.OrdinalIgnoreCase))
        {
            var parts = kv.Key.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length <3) continue;
            if (!string.Equals(parts[0], "Av", StringComparison.OrdinalIgnoreCase)) continue;
            if (!AnimationCategories.Contains(parts[1], StringComparer.OrdinalIgnoreCase)) continue;

            object valueObj = kv.Value;
            switch (parts[1].ToLowerInvariant())
            {
                case "duration":
                case "delay":
                    if (int.TryParse(kv.Value, out var ms))
                        valueObj = TimeSpan.FromMilliseconds(ms);
                    else if (TimeSpan.TryParse(kv.Value, out var ts))
                        valueObj = ts;
                    break;
                case "repeat":
                    if (int.TryParse(kv.Value, out var count))
                        valueObj = count;
                    else
                        valueObj = kv.Value; // "Infinite" etc
                    break;
                case "stagger":
                    if (int.TryParse(kv.Value, out var staggerMs))
                        valueObj = staggerMs; // int delay stride in ms
                    break;
                case "curve":
                    var easing = ParseCurve(kv.Value);
                    if (easing != null)
                    {
                        valueObj = easing;
                        // Also register into easing registry so DSL #CurveKey overrides work
                        if (AnimationBootstrap.EasingRegistry != null)
                            AnimationBootstrap.EasingRegistry.AddOrReplace(parts[^1], easing);
                    }
                    break;
                case "easing":
                    // 物化为 Avalonia Easing 对象（与 ThemeManager 共用 MotionTokens，
                    // 保证两处产出的 Av.Easing.* 值类型一致，避免 XAML 强类型绑定拿到字符串）。
                    valueObj = Av.Theme.Tokens.MotionTokens.MaterializeEasing(kv.Value);
                    break;
            }
            dict[kv.Key] = valueObj;
        }
    }

    private static EasingFunc? ParseCurve(string spec)
    {
        if (string.IsNullOrWhiteSpace(spec)) return null;
        spec = spec.Trim();
        try
        {
            if (spec.StartsWith("Bezier", StringComparison.OrdinalIgnoreCase))
            {
                // Bezier(p1x,p1y,p2x,p2y)
                var inner = ExtractParenArgs(spec);
                var nums = inner.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(s => double.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                if (nums.Length >=4)
                {
                    double p1x = nums[0], p1y = nums[1], p2x = nums[2], p2y = nums[3];
                    return CubicBezier(p1x, p1y, p2x, p2y);
                }
            }
            if (spec.StartsWith("Spring", StringComparison.OrdinalIgnoreCase))
            {
                // Spring(mass=1,damp=0.5,stiff=180)
                var inner = ExtractParenArgs(spec);
                double mass =1, damp =0.5, stiff =180;
                foreach (var part in inner.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    var kv = part.Split('=', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    if (kv.Length ==2 && double.TryParse(kv[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v))
                    {
                        switch (kv[0].ToLowerInvariant())
                        {
                            case "mass": mass = v; break;
                            case "damp":
                            case "damping": damp = v; break;
                            case "stiff":
                            case "stiffness": stiff = v; break;
                        }
                    }
                }
                return Spring(mass, damp, stiff);
            }
        }
        catch { }
        return null;
    }

    private static string ExtractParenArgs(string spec)
    {
        int start = spec.IndexOf('(');
        int end = spec.LastIndexOf(')');
        if (start >=0 && end > start)
            return spec.Substring(start +1, end - start -1);
        return string.Empty;
    }

    // Cubic Bezier easing (solving via Newton-Raphson on x(t) to find t for given progress, then y(t))
    private static EasingFunc CubicBezier(double p1x, double p1y, double p2x, double p2y)
    {
        const int NEWTON_ITER =5;
        const double NEWTON_EPS =1e-6;
        double SampleX(double t) => ((1 -3*p2x +3*p1x)*t + (3*p2x -6*p1x))*t*t + (3*p1x)*t +0;
        double SampleY(double t) => ((1 -3*p2y +3*p1y)*t + (3*p2y -6*p1y))*t*t + (3*p1y)*t +0;
        double SampleXDeriv(double t) => (3*(1 -3*p2x +3*p1x)*t +2*(3*p2x -6*p1x))*t + (3*p1x);
        return x =>
        {
            double t = x;
            for (int i =0; i < NEWTON_ITER; i++)
            {
                double xEstimate = SampleX(t) - x;
                double d = SampleXDeriv(t);
                if (Math.Abs(xEstimate) < NEWTON_EPS) break;
                if (Math.Abs(d) <1e-6) break;
                t -= xEstimate / d;
                t = Math.Clamp(t,0,1);
            }
            return Math.Clamp(SampleY(t),0,1);
        };
    }

    // Simple critically damped-ish spring approximation
    private static EasingFunc Spring(double mass, double damping, double stiffness)
    {
        // Normalize parameters
        mass = Math.Max(0.0001, mass);
        damping = Math.Max(0.0001, damping);
        stiffness = Math.Max(0.0001, stiffness);
        double w0 = Math.Sqrt(stiffness / mass); // natural frequency
        double zeta = damping; // treat damping as zeta directly for simplicity
        return t =>
        {
            t = Math.Clamp(t,0,1);
            if (zeta >=1)
            {
                // over-damped simple exponential decay to 1
                double A =1;
                double B = -1;
                return 1 - (A * Math.Exp(-w0 * t) + B * Math.Exp(-w0 * t));
            }
            else
            {
                double wd = w0 * Math.Sqrt(1 - zeta * zeta);
                double envelope = Math.Exp(-zeta * w0 * t);
                double osc = Math.Cos(wd * t);
                double val =1 - envelope * osc;
                return Math.Clamp(val,0,1);
            }
        };
    }
}
