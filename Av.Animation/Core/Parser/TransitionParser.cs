using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Av.Animation.Core.Model;

namespace Av.Animation.Core.Parser;

/// <summary>
/// Parser supporting:
/// - Simple: Name=Kind:Duration:Easing
/// - Parallel: Name=[K1:Dur:Ease,K2:Dur:Ease]
/// - Chain: Name=(K1:Dur:Ease)->(K2:Dur:Ease)->(...)
/// - Mixed inside chain group (parentheses) multiple steps separated by comma (forward compatible)
/// - ValueKey syntax (Kind:Dur:Easing@Resource.Key)
/// - Keyframe placeholder syntax Kind:Dur:Easing{0=1,0.5=0.92,1=0.94}
/// - Extended syntax: Kind:Duration:Easing:Delay:Repeat@ValueKey{kf}#CurveKey
/// - Group attributes prefix: Name@group(delay=..,stagger=..,repeat=..)= [...]
/// - Multi-channel keyframes:0=1|2|3|4
/// - Color keyframes (#RRGGBB/#AARRGGBB/rgb()) basic pass-through (stored as Channels with RGBA normalized0-1)
/// </summary>
public sealed class TransitionParser
{
    /// <summary>累计的问题清单（解析期 + 运行期）。只读视图，底层是同一个 <c>List</c>，后追加的问题立刻可见。</summary>
    /// <remarks><see cref="ParseLines"/> 会先清空本清单，因此一个实例同时只应有一个活跃的批量解析会话；
    /// 运行期（适配器 / 运行器）通过 <see cref="AddIssue"/> 追加的问题会与解析期问题混在一起。</remarks>
    public IReadOnlyList<ParseIssue> Issues => _issues;
    private readonly List<ParseIssue> _issues = new();

    /// <summary>追加一条诊断问题（供适配器 / 运行器在运行期上报）。直接 Append：不判重、不排序、无条数上限。</summary>
    /// <remarks>底层 <c>List</c> 非线程安全，非 UI 线程上报时须自行同步；上报本身不影响播放流程。</remarks>
    public void AddIssue(ParseIssue issue) => _issues.Add(issue); // allow runtime diagnostics additions

    /// <summary>解析一行 DSL，得到一个过渡描述；空行与以 <c>'#'</c> 开头的注释行返回 <c>null</c> 且不记问题。</summary>
    /// <remarks>
    /// <para>语法错误（缺 <c>'='</c>、链式组未加括号、未知种类等）记一条 <see cref="IssueSeverity.Error"/> 并返回 <c>null</c>；
    /// 本方法不抛异常（内部异常被捕获后同样记成 Error 级问题）。</para>
    /// <para>支持的写法：简单 <c>Kind:Duration:Easing[:Delay][:Repeat]</c>；并行 <c>[A,B]</c> 或顶层 <c>+</c>；
    /// 链式 <c>(A)-&gt;(B)</c> 或顶层 <c>&gt;</c>；取值令牌后缀 <c>@Resource.Key</c>（可为 <c>expr(...)</c>）；
    /// 关键帧 <c>{0=1,0.5=0.92}</c>（多通道用 <c>|</c> 分隔，颜色可用 <c>#RRGGBB</c>/<c>rgb()</c>）；
    /// 曲线键前缀 <c>#CurveKey</c>；名称后缀 <c>@group(delay=,stagger=,repeat=)</c>。</para>
    /// </remarks>
    public TransitionDescriptor? ParseLine(string line, string sourceFile, int lineNumber)
    {
        var raw = line.Trim();
        if (string.IsNullOrWhiteSpace(raw) || raw.StartsWith('#')) return null;
        // 名称部分可能含 @group(...) 内部 '='，须取顶层 '='（不在任何括号/花括号/方括号内）
        int eq = IndexOfTopLevelEquals(raw);
        if (eq <=0)
        {
            _issues.Add(new(sourceFile, lineNumber, raw, "Missing '=' separator", IssueSeverity.Error, IssueCategory.Parse));
            return null;
        }
        var namePart = raw[..eq].Trim();
        var rhs = raw[(eq +1)..].Trim();

        // Detect group prefix attributes
        int groupDelay =0; int? groupRepeat = null; int? groupStaggerStride = null;
        var groupAttrMatch = Regex.Match(namePart, @"^(?<base>[^@]+)@group\((?<attrs>[^)]*)\)$", RegexOptions.IgnoreCase);
        if (groupAttrMatch.Success)
        {
            var baseName = groupAttrMatch.Groups["base"].Value.Trim();
            namePart = baseName;
            var attrs = groupAttrMatch.Groups["attrs"].Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var a in attrs)
            {
                var kv = a.Split('=', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (kv.Length ==2)
                {
                    var key = kv[0].ToLowerInvariant();
                    var value = kv[1];
                    if (key == "delay" && int.TryParse(value, out var d)) groupDelay = d;
                    else if (key == "repeat")
                    {
                        if (value.Equals("infinite", StringComparison.OrdinalIgnoreCase)) groupRepeat = -1;
                        else if (int.TryParse(value, out var r)) groupRepeat = r;
                    }
                    else if (key == "stagger" && int.TryParse(value, out var s)) groupStaggerStride = s;
                }
            }
        }

        var name = namePart;

        try
        {
            if (rhs.StartsWith('[') && rhs.EndsWith(']'))
            {
                var inner = rhs[1..^1];
                var stepSpecs = SplitTopLevel(inner, ',');
                var steps = new List<TransitionStep>();
                int index =0;
                foreach (var spec in stepSpecs)
                {
                    var step = ParseStep(spec, sourceFile, lineNumber, index);
                    if (step != null) steps.Add(step);
                    index++;
                }
                if (steps.Count ==0) return null;
                return new TransitionDescriptor(name, new[] { new TransitionStepGroup(steps, groupDelay ==0 ? null : groupDelay, groupRepeat, groupStaggerStride) });
            }

            if (rhs.Contains("->", StringComparison.Ordinal))
            {
                var groupParts = rhs.Split("->", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var groups = new List<TransitionStepGroup>();
                foreach (var gp in groupParts)
                {
                    var trimmed = gp.Trim();
                    if (!trimmed.StartsWith('(') || !trimmed.EndsWith(')'))
                    {
                        _issues.Add(new(sourceFile, lineNumber, raw, $"Chain group '{trimmed}' must be enclosed in parentheses", IssueSeverity.Error, IssueCategory.Parse));
                        return null;
                    }
                    var inside = trimmed[1..^1];
                    var stepSpecs = SplitTopLevel(inside, ',');
                    var steps = new List<TransitionStep>();
                    int index =0;
                    foreach (var spec in stepSpecs)
                    {
                        var step = ParseStep(spec, sourceFile, lineNumber, index);
                        if (step != null) steps.Add(step);
                        index++;
                    }
                    if (steps.Count ==0)
                    {
                        _issues.Add(new(sourceFile, lineNumber, raw, "Empty group in chain", IssueSeverity.Error, IssueCategory.Parse));
                        return null;
                    }
                    groups.Add(new TransitionStepGroup(steps));
                }
                if (groups.Count ==0) return null;
                return new TransitionDescriptor(name, groups);
            }

            // keys.toml DSL：顶层 '+' 并行（等同 [A,B] 语法）
            if (ContainsTopLevelChar(rhs, '+'))
            {
                var stepSpecs = SplitTopLevelChar(rhs, '+');
                var steps = new List<TransitionStep>();
                int index =0;
                foreach (var spec in stepSpecs)
                {
                    var step = ParseStep(spec, sourceFile, lineNumber, index);
                    if (step != null) steps.Add(step);
                    index++;
                }
                if (steps.Count ==0) return null;
                return new TransitionDescriptor(name, new[] { new TransitionStepGroup(steps, groupDelay ==0 ? null : groupDelay, groupRepeat, groupStaggerStride) });
            }

            // keys.toml DSL：顶层 '>' 链式（等同 (A)->(B)，组无需括号）
            if (ContainsTopLevelChar(rhs, '>'))
            {
                var groupParts = SplitTopLevelChar(rhs, '>');
                var groups = new List<TransitionStepGroup>();
                foreach (var gp in groupParts)
                {
                    var step = ParseStep(gp, sourceFile, lineNumber, 0);
                    if (step != null) groups.Add(new TransitionStepGroup(new[] { step }));
                }
                if (groups.Count ==0) return null;
                return new TransitionDescriptor(name, groups);
            }

            var simpleStep = ParseStep(rhs, sourceFile, lineNumber,0);
            if (simpleStep == null) return null;
            return TransitionDescriptorFactory.Single(name, simpleStep);
        }
        catch (Exception ex)
        {
            _issues.Add(new(sourceFile, lineNumber, raw, "Exception: " + ex.Message, IssueSeverity.Error, IssueCategory.Parse));
            return null;
        }
    }

    private TransitionStep? ParseStep(string spec, string sourceFile, int lineNumber, int staggerIndex)
    {
        // 1) 先提取关键帧块 {...}：块内可能含 '#' 颜色值（如 0=#FF0000），
        //    必须先于曲线键提取，否则会被误认为曲线键前缀而吞掉整个关键帧块
        IReadOnlyList<TransitionKeyframe>? keyframes = null;
        string specNoFrames = spec;
        int braceStart = spec.IndexOf('{');
        if (braceStart >=0)
        {
            int braceEnd = spec.IndexOf('}', braceStart);
            if (braceEnd > braceStart)
            {
                var framesContent = spec[(braceStart +1)..braceEnd];
                specNoFrames = spec.Remove(braceStart, braceEnd - braceStart +1);
                keyframes = ParseKeyframes(framesContent, sourceFile, lineNumber);
            }
        }

        // 2) 再提取曲线键（#CurveKey 后缀，可位于关键帧块之后或之前）
        string? curveKey = null;
        int hashIdx = specNoFrames.IndexOf('#');
        if (hashIdx >=0)
        {
            curveKey = specNoFrames[(hashIdx +1)..].Trim();
            specNoFrames = specNoFrames[..hashIdx];
        }

        // 3) 提取 ValueKey 后缀（@ 之后）
        string? valueKey = null;
        var atIndex = specNoFrames.IndexOf('@');
        if (atIndex >=0)
        {
            valueKey = specNoFrames[(atIndex +1)..].Trim();
            specNoFrames = specNoFrames[..atIndex];
        }

        var parts = specNoFrames.Split(':', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length <3)
        {
            _issues.Add(new(sourceFile, lineNumber, spec, "Expect Kind:Duration:Easing[:Delay][:Repeat]", IssueSeverity.Error, IssueCategory.Parse));
            return null;
        }
        // Support optional Delay, Repeat (parts length3..5)
        string? delayToken = null; string? repeatToken = null;
        if (parts.Length >=4) delayToken = parts[3];
        if (parts.Length >=5) repeatToken = parts[4];

        var kindToken = parts[0];
        var durationKey = parts[1];
        var easingKey = parts[2];
        if (!Enum.TryParse<TransitionKind>(kindToken, true, out var kind))
        {
            _issues.Add(new(sourceFile, lineNumber, spec, $"Unknown kind '{kindToken}'", IssueSeverity.Error, IssueCategory.Parse));
            return null;
        }

        int? delayMs = null;
        if (!string.IsNullOrWhiteSpace(delayToken) && int.TryParse(delayToken, out var d)) delayMs = d;

        int? repeatCount = null;
        if (!string.IsNullOrWhiteSpace(repeatToken))
        {
            if (repeatToken.Equals("infinite", StringComparison.OrdinalIgnoreCase)) repeatCount = -1;
            else if (int.TryParse(repeatToken, out var rc)) repeatCount = rc;
        }

        return new TransitionStep(kind, durationKey, easingKey, valueKey, null, null, keyframes, delayMs, repeatCount, staggerIndex, curveKey, null);
    }

    private IReadOnlyList<TransitionKeyframe>? ParseKeyframes(string content, string sourceFile, int lineNumber)
    {
        var list = new List<TransitionKeyframe>();
        var entries = content.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var e in entries)
        {
            var kv = e.Split('=', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (kv.Length !=2)
            {
                _issues.Add(new(sourceFile, lineNumber, content, $"Invalid keyframe '{e}'", IssueSeverity.Error, IssueCategory.Parse));
                continue;
            }
            if (!double.TryParse(kv[0], out var prog))
            {
                _issues.Add(new(sourceFile, lineNumber, content, $"Invalid progress '{kv[0]}'", IssueSeverity.Error, IssueCategory.Parse));
                continue;
            }
            var valueSegment = kv[1];
            double value =0;
            double[]? channels = null;
            if (valueSegment.Contains('|'))
            {
                var channelTokens = valueSegment.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                channels = new double[channelTokens.Length];
                bool allNumeric = true;
                for (int i =0; i < channelTokens.Length; i++)
                {
                    if (!double.TryParse(channelTokens[i], out var cVal)) { allNumeric = false; break; }
                    channels[i] = cVal;
                }
                if (!allNumeric)
                {
                    _issues.Add(new(sourceFile, lineNumber, content, $"Non-numeric channel in '{e}'", IssueSeverity.Error, IssueCategory.Parse));
                    continue;
                }
                value = channels.Length >0 ? channels[0] :0; // primary value for backward compatibility
            }
            else if (IsColor(valueSegment))
            {
                channels = ParseColorChannels(valueSegment);
                value = channels[0];
            }
            else if (!double.TryParse(valueSegment, out value))
            {
                _issues.Add(new(sourceFile, lineNumber, content, $"Invalid numeric value '{valueSegment}'", IssueSeverity.Error, IssueCategory.Parse));
                continue;
            }
            list.Add(new TransitionKeyframe(prog, value, channels));
        }
        if (list.Count ==0) return null;
        list.Sort((a,b) => a.Progress.CompareTo(b.Progress));
        return list;
    }

    private static bool IsColor(string token)
    {
        token = token.ToLowerInvariant();
        return token.StartsWith("#") || token.StartsWith("rgb(");
    }

    private static double[] ParseColorChannels(string token)
    {
        // Very basic parser; convert to RGBA0..1
        if (token.StartsWith('#'))
        {
            var hex = token.TrimStart('#');
            if (hex.Length ==3)
            {
                var r = ParseHex(hex[0].ToString()+hex[0]);
                var g = ParseHex(hex[1].ToString()+hex[1]);
                var b = ParseHex(hex[2].ToString()+hex[2]);
                return new[]{r/255d,g/255d,b/255d,1};
            }
            if (hex.Length ==6)
            {
                var r = ParseHex(hex.Substring(0,2));
                var g = ParseHex(hex.Substring(2,2));
                var b = ParseHex(hex.Substring(4,2));
                return new[]{r/255d,g/255d,b/255d,1};
            }
            if (hex.Length ==8)
            {
                var a = ParseHex(hex.Substring(0,2));
                var r = ParseHex(hex.Substring(2,2));
                var g = ParseHex(hex.Substring(4,2));
                var b = ParseHex(hex.Substring(6,2));
                return new[]{r/255d,g/255d,b/255d,a/255d};
            }
        }
        if (token.StartsWith("rgb(", StringComparison.OrdinalIgnoreCase))
        {
            var inside = token[4..^1];
            var comps = inside.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var channels = new double[4]{0,0,0,1};
            for(int i=0;i<Math.Min(3, comps.Length);i++)
            {
                if (double.TryParse(comps[i], out var v)) channels[i] = v/255d;
            }
            if (comps.Length==4 && double.TryParse(comps[3], out var a)) channels[3] = a; // alpha already0..1
            return channels;
        }
        return new double[]{0,0,0,1};
    }

    private static int ParseHex(string hex)
        => int.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out var v) ? v :0;

    private static IEnumerable<string> SplitTopLevel(string text, char sep)
        => text.Split(sep, StringSplitOptions.RemoveEmptyEntries)
               .Select(s => s.Trim())
               .Where(s => s.Length >0);

    /// <summary>查找第一个不在括号/方括号/花括号内的顶层 '='（名称部分可能含 @group(...) 内部 '='）。</summary>
    private static int IndexOfTopLevelEquals(string s)
    {
        int depth = 0;
        for (var i = 0; i < s.Length; i++)
        {
            var c = s[i];
            if (c is '(' or '[' or '{') depth++;
            else if (c is ')' or ']' or '}') depth = Math.Max(0, depth - 1);
            else if (c == '=' && depth == 0) return i;
        }
        return -1;
    }

    /// <summary>判断指定字符是否出现在顶层（不在任何括号/方括号/花括号内）。</summary>
    private static bool ContainsTopLevelChar(string s, char target)
    {
        int depth = 0;
        foreach (var c in s)
        {
            if (c is '(' or '[' or '{') depth++;
            else if (c is ')' or ']' or '}') depth = Math.Max(0, depth - 1);
            else if (c == target && depth == 0) return true;
        }
        return false;
    }

    /// <summary>按顶层分隔符切分（括号/方括号/花括号内的分隔符不生效）。</summary>
    private static IEnumerable<string> SplitTopLevelChar(string s, char sep)
    {
        var result = new List<string>();
        int depth = 0, start = 0;
        for (var i = 0; i < s.Length; i++)
        {
            var c = s[i];
            if (c is '(' or '[' or '{') depth++;
            else if (c is ')' or ']' or '}') depth = Math.Max(0, depth - 1);
            else if (c == sep && depth == 0)
            {
                var part = s[start..i].Trim();
                if (part.Length > 0) result.Add(part);
                start = i + 1;
            }
        }
        var tail = s[start..].Trim();
        if (tail.Length > 0) result.Add(tail);
        return result;
    }

    /// <summary>批量解析多行 DSL（初始化与热重载的入口），返回成功解析出的描述符列表——失败的行被跳过而不中断整批。</summary>
    /// <remarks>开头会 <b>清空</b> <see cref="Issues"/>，行号从 <c>1</c> 起逐行递增传给 <see cref="ParseLine"/>；
    /// <paramref name="sourceFile"/> 只是来源标识（如 <c>"inline"</c> / <c>"reinit"</c>），不参与解析。</remarks>
    public IReadOnlyList<TransitionDescriptor> ParseLines(IEnumerable<string> lines, string sourceFile)
    {
        _issues.Clear();
        var result = new List<TransitionDescriptor>();
        int lineNumber =1;
        foreach (var l in lines)
        {
            var d = ParseLine(l, sourceFile, lineNumber);
            if (d != null) result.Add(d);
            lineNumber++;
        }
        return result;
    }
}
