using System;
using System.Globalization;
using System.Linq;
using Avalonia.Controls;
using Av.Animation.Core.Model;

namespace Av.Animation.Runtime.ValueDurations;

/// <summary>兜底策略：当取值资源缺失、无法表达"这个属性恢复到什么值"时，用来给出一个安全的默认目标值。
/// 只在适配器支持兜底的种类上生效（Scale / Opacity / Elevation；平移、旋转、颜色等适配器自己写死默认值）。</summary>
public interface IFallbackPolicy
{
    /// <summary>返回该动画种类的兜底目标值（属性语义单位：透明度与缩放为倍率、高程为层级）。<paramref name="state"/> 是状态提示（如 <c>"Press"</c>/<c>"Hover"</c>，可为 <c>null</c>）；实现不得抛异常。</summary>
    double GetDefault(TransitionKind kind, string? state);
}

/// <summary>默认兜底策略：<see cref="TransitionKind.Scale"/> 与 <see cref="TransitionKind.Opacity"/> 返回 <c>1</c>（回到"无效果"），
/// <see cref="TransitionKind.Elevation"/> 与其他种类一律返回 <c>0</c>。<c>state</c> 参数被完全忽略（保留给自定义策略）。</summary>
public sealed class DefaultFallbackPolicy : IFallbackPolicy
{
    /// <summary>按种类返回兜底值：Scale → <c>1</c>、Opacity → <c>1</c>、Elevation → <c>0</c>、其余（含未实现种类）→ <c>0</c>。</summary>
    public double GetDefault(TransitionKind kind, string? state)
    {
        return kind switch
        {
            TransitionKind.Scale => 1d,
            TransitionKind.Opacity => 1d,
            TransitionKind.Elevation => 0d,
            _ => 0d
        };
    }
}

/// <summary>取值表达式求值器：处理取值令牌里 <c>expr(...)</c> 形式的表达式（如 <c>expr(self.width * 0.5)</c>），
/// 让终点值能依赖运行时的布局尺寸。替换 <c>AnimationBootstrap.ExpressionResolver</c> 即可支持更完整的表达式语法。</summary>
public interface IExpressionValueResolver
{
    /// <summary>求值表达式串（调用方已剥掉 <c>expr(</c> 与 <c>)</c> 外壳）。返回 <c>false</c> 表示无法求值（此时 <paramref name="value"/> 为 <c>0</c>），
    /// 调用方会退回到"按资源键解析"的路径并记一条 Expression 警告；实现不得抛异常（语法错误应表现为返回 <c>false</c>）。</summary>
    bool TryEvaluate(Control control, string expression, out double value);
}

// Very small expression evaluator supporting:
//  - numeric literals (e.g. 0.95, 100)
//  - variables: self.width, self.height, parent.width, parent.height (case-insensitive)
//  - binary + - * / with left-to-right precedence (*,/ before +,-)
//  - whitespace ignored
//  - no parentheses (future extension)
/// <summary>默认表达式求值器：一个极简四则运算解析器，只支持数字字面量、<c>self.width</c>/<c>self.height</c>/<c>parent.width</c>/<c>parent.height</c>
/// 四个变量（大小写不敏感）、以及 <c>+ - * /</c> 二元运算（<c>*</c>、<c>/</c> 优先于 <c>+</c>、<c>-</c>，同级从左到右）；<b>不支持括号与函数</b>。</summary>
public sealed class DefaultExpressionValueResolver : IExpressionValueResolver
{
    /// <summary>求值上述子集表达式。以下情况一律返回 <c>false</c>（<paramref name="value"/> 为 <c>0</c>）：表达式为空白、包含未知变量或未知记号、
    /// 运算符位置非法、<paramref name="control"/> 的 <c>Bounds</c> 宽或高 ≤ 0（布局尚未完成时取不到尺寸）。除数为 0 时按结果 <c>0</c> 处理而不报错。</summary>
    /// <remarks>本方法自身吞掉所有异常（<c>catch</c> 后返回 <c>false</c>）。求值不会触发布局，因此在布局前调用可能因尺寸为 0 而失败。</remarks>
    public bool TryEvaluate(Control control, string expression, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(expression)) return false;
        try
        {
            var tokens = Tokenize(expression);
            if (tokens.Length == 0) return false;
            // Shunting-yard like two-pass: first handle * /
            var values = new System.Collections.Generic.List<object>(); // double or string operator
            int i = 0;
            while (i < tokens.Length)
            {
                var tk = tokens[i];
                if (IsOperator(tk))
                {
                    values.Add(tk);
                }
                else
                {
                    if (!TryResolveOperand(control, tk, out var num)) return false;
                    values.Add(num);
                }
                i++;
            }
            // Handle * /
            for (int idx = 0; idx < values.Count; idx++)
            {
                if (values[idx] is string op && (op == "*" || op == "/"))
                {
                    if (idx == 0 || idx == values.Count - 1) return false;
                    if (values[idx - 1] is not double l || values[idx + 1] is not double r) return false;
                    double res = op == "*" ? l * r : (r == 0 ? 0 : l / r);
                    values[idx - 1] = res;
                    values.RemoveAt(idx); // remove op
                    values.RemoveAt(idx); // remove right operand (now at idx)
                    idx -= 1;
                }
            }
            // Now evaluate + -
            if (values.Count == 0) return false;
            double acc = values[0] is double d0 ? d0 : 0;
            int p = 1;
            while (p < values.Count)
            {
                if (values[p] is string sop && p + 1 < values.Count && values[p + 1] is double rd)
                {
                    acc = sop switch
                    {
                        "+" => acc + rd,
                        "-" => acc - rd,
                        _ => acc
                    };
                    p += 2;
                }
                else return false;
            }
            value = acc;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string[] Tokenize(string expr)
    {
        var list = new System.Collections.Generic.List<string>();
        int i = 0;
        while (i < expr.Length)
        {
            char c = expr[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            if (IsOperatorChar(c)) { list.Add(c.ToString()); i++; continue; }
            int start = i;
            if (char.IsLetter(c))
            {
                while (i < expr.Length && (char.IsLetter(expr[i]) || expr[i] == '.' )) i++;
            }
            else
            {
                while (i < expr.Length && (char.IsDigit(expr[i]) || expr[i] == '.' )) i++;
            }
            list.Add(expr[start..i]);
        }
        return list.ToArray();
    }

    private static bool IsOperator(string tk) => tk is "+" or "-" or "*" or "/";
    private static bool IsOperatorChar(char c) => c == '+' || c == '-' || c == '*' || c == '/';

    private static bool TryResolveOperand(Control control, string token, out double value)
    {
        value = 0;
        if (double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out value)) return true;
        var lower = token.ToLowerInvariant();
        Control? target = null;
        if (lower.StartsWith("parent")) target = control.Parent as Control;
        else if (lower.StartsWith("self")) target = control;
        if (target == null) return false;
        if (lower.EndsWith(".width"))
        {
            if (target.Bounds.Width <= 0) return false;
            value = target.Bounds.Width;
            return true;
        }
        if (lower.EndsWith(".height"))
        {
            if (target.Bounds.Height <= 0) return false;
            value = target.Bounds.Height;
            return true;
        }
        return false;
    }
}
