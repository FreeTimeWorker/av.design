using System;
using System.Collections.Generic;
using System.Linq;
using Av.Animation.Core.Model;
using Av.Animation.Runtime.Adapters;
using Av.Animation.Runtime.Easing;
using Av.Animation.Runtime.ValueDurations;
using Av.Animation.Runtime.Options;

namespace Av.Animation.Runtime.Runner;

/// <summary>动画冲突策略：当同一目标上已经有动画在播时，新动画如何与旧的共存。由 <c>Play</c> 的 <c>policy</c> 参数决定（默认 <see cref="ReplaceSameKind"/>）。</summary>
public enum AnimationConflictPolicy
{
    /// <summary><b>默认</b>。播放前从同目标的所有序列中移除<b>种类相同</b>的步骤（如新动画含 Scale 就清掉旧的 Scale 步骤）；某个序列被清空则整条移除。不同种类可并存。</summary>
    ReplaceSameKind,

    /// <summary>移除同目标上的<b>全部</b>在播动画（整条序列），新动画独占该目标。</summary>
    ReplaceAll,

    /// <summary>目标上已有任何在播动画时，本次播放<b>被静默忽略</b>——既不排队也不报错、<c>Play</c> 无返回值可查。</summary>
    IgnoreIfRunning,

    /// <summary>目标已有动画时把本次播放记为占位序列<b>排队</b>，等该目标彻底空闲（不再有任何在播序列）后由帧回调启动；排队期间它不出现在 <c>GetActive</c> 列表里，
    /// 只有 <c>Cancel(target, null)</c>（取消全部）能把它移除——按种类取消不会命中空占位序列。</summary>
    QueueAfter,

    /// <summary>按"属性身份"（如 <c>Color.Background</c>、<c>Scale.X</c>、<c>Opacity</c>）精确移除同属性的旧步骤，比 <see cref="ReplaceSameKind"/> 更细粒度——同一种类的不同属性可以并存。</summary>
    ReplaceSameProperty
}

internal sealed class ActiveStep
{
 public object Target = default!;
 public IAnimationAdapter Adapter = default!;
 public TransitionStep Step = default!;
 public EasingFunc Easing = default!;
 public double From; // single channel primary
 public double To; // single channel primary
 public double[]? FromChannels; // multi-channel start
 public double[]? ToChannels; // multi-channel end
 public TimeSpan Start;
 public TimeSpan Duration;
 public double LastValue; // legacy diagnostics single channel
 public double[]? LastChannels; // multi-channel diagnostics
 public bool Completed = false;
 public int RepeatsLeft; // -1 infinite
 public int? DelayMs; // per step delay
 public int? StaggerIndex; // set from descriptor
 public int GroupDelayMs; // aggregated group delay
 public int GroupStaggerStride; // aggregated group stagger stride
 public int GroupRepeat; // -1 infinite
 public string PropertyId = string.Empty; // property-level identity for ReplaceSameProperty
}

internal sealed class ActiveSequence
{
 public object Target = default!;
 public TransitionDescriptor Descriptor = default!;
 public int CurrentGroupIndex;
 public List<ActiveStep> Steps = new();
 public AnimationConflictPolicy Policy;
}

/// <summary>一个在播步骤的只读快照（由 <c>AnimationRunner.GetActive</c> 生成，供诊断窗口与测试观察动画状态）。</summary>
/// <param name="DescriptorName">过渡名（描述符的 <c>Name</c>）；程序化临时播放的过渡是 <c>"__temp.Release"</c> 之类的内部名。</param>
/// <param name="StepInfo">步骤的补充描述。当前实现固定填 <paramref name="Kind"/> 的字符串名（与 <paramref name="Kind"/> 同源），保留给将来更细的步骤描述。</param>
/// <param name="Kind">该步骤的动画种类。</param>
/// <param name="From">单通道起点值。<b>多通道步骤（颜色 / 圆角 / 外边距）这里不是真实通道数据</b>，只是适配器解算出的标量起点（颜色恒为 0）。</param>
/// <param name="To">单通道终点值；多通道步骤同样不代表真实通道数据。</param>
/// <param name="Current">最近一帧实际写入属性的值（多个同种类步骤合并后的结果）。多通道步骤记录的是合并后的标量，不代表各通道真值。</param>
/// <param name="Progress">归一化时间进度 <c>0~1</c>：延迟等待期间恒为 <c>0</c>，超过时长夹到 <c>1</c>。<b>未施加缓动</b>——缓动后的结果看 <paramref name="Current"/>。</param>
/// <param name="RemainingMs">剩余毫秒，按 <c>时长 × (1 − Progress)</c> 估算（延迟期也计入），不是精确倒计时。</param>
/// <param name="DelayRemainingMs">距该步骤真正开始还需等待的毫秒（组延迟 + 错峰序号 × 错峰步进 + 步骤延迟，减去已过去时间）；已经过完延迟期时为 <c>null</c>。</param>
/// <param name="RepeatsLeft">剩余重复次数；<c>-1</c> 表示无限循环。值为 <c>1</c> 表示"当前这轮是最后一轮"（本轮完成时递减到 0 并移除步骤）。</param>
/// <param name="StaggerIndex">错峰序号（来自步骤定义）；未设置时为 <c>null</c>，参与计算"延迟补偿 = 序号 × 编组错峰步进"。</param>
/// <param name="PropertyId">属性身份标识（如 <c>Scale.X</c>、<c>Opacity</c>、<c>Color.Background</c>），<see cref="AnimationConflictPolicy.ReplaceSameProperty"/> 按它匹配冲突；构造时可省略（为 <c>null</c>）。</param>
public sealed record ActiveAnimationInfo(string DescriptorName, string? StepInfo, TransitionKind Kind, double From, double To, double Current, double Progress, double RemainingMs, int? DelayRemainingMs, int RepeatsLeft, int? StaggerIndex, string? PropertyId = null);

/// <summary>动画运行器：持有所有"在播序列"，订阅时间源的帧心跳推进进度，并逐帧把值通过适配器写进目标。
/// 通常由 <c>AnimationBootstrap</c> 创建后被 <c>AnimationService</c> 包着对外提供服务，扩展者一般不必直接实例化（单元测试可直接构造并配合假时间源）。</summary>
public sealed class AnimationRunner
{
 private readonly ITimeSource _time;
 private readonly IEasingProvider _easings;
 private readonly IDurationProvider _durations;
 private readonly IValueResolver _valueResolver;
 private readonly List<IAnimationAdapter> _adapters;
 private readonly AnimationOptions _options;

 private readonly List<ActiveSequence> _sequences = new();

 /// <summary>
 /// 创建动画运行器并订阅时间源的帧心跳。
 /// </summary>
 /// <param name="timeSource">帧时间源。</param>
 /// <param name="easings">缓动曲线提供者。</param>
 /// <param name="durations">时长提供者。</param>
 /// <param name="valueResolver">起止值解析器。</param>
 /// <param name="options">运行选项。</param>
 /// <param name="adapters">动画适配器集合（按注册顺序匹配步骤）。</param>
 public AnimationRunner(ITimeSource timeSource, IEasingProvider easings, IDurationProvider durations, IValueResolver valueResolver, AnimationOptions options, IEnumerable<IAnimationAdapter> adapters)
 {
 _time = timeSource;
 _easings = easings;
 _durations = durations;
 _valueResolver = valueResolver;
 _options = options;
 _adapters = adapters.ToList();
 _time.Tick += OnTick;
 }

 /// <summary>启动一次过渡播放：<b>立即返回，不在本帧写任何属性值</b>——序列从下一帧的心跳开始推进。</summary>
 /// <remarks>
 /// <para><b>冲突处理</b>：若传入的 <paramref name="policy"/> 是 <see cref="AnimationConflictPolicy.ReplaceSameKind"/>（含使用默认参数）
 /// 而 <c>Options.DefaultConflictPolicy</c> 是别的值，则改用 Options 里的默认策略；策略判定为"忽略"（<see cref="AnimationConflictPolicy.IgnoreIfRunning"/>）
 /// 或"排队"（<see cref="AnimationConflictPolicy.QueueAfter"/>）时本方法直接返回，新动画不启动、也不报错。</para>
 /// <para><b>建步骤</b>：从描述符的第 0 个编组开始，为每个步骤按注册顺序挑第一个能处理它的适配器（没有则记一条 Info 级 Adapter 问题并跳过该步骤），
 /// 解析缓动曲线（<c>CurveKey</c> 优先于 <c>EasingKey</c>，未注册则退化为线性），并解算起止值（步骤同时给出 <c>ExplicitFrom</c>/<c>ExplicitTo</c> 时跳过适配器的 <c>ResolveRange</c>）。</para>
 /// <para><paramref name="target"/> 为 <c>null</c> 不会抛异常（没有适配器能处理，步骤被跳过）；<paramref name="descriptor"/> 为 <c>null</c> 会抛 <c>NullReferenceException</c>——本方法不做参数校验。</para>
 /// </remarks>
 public void Play(object target, TransitionDescriptor descriptor, IServiceProvider services, AnimationConflictPolicy policy = AnimationConflictPolicy.ReplaceSameKind)
 {
 if (policy == AnimationConflictPolicy.ReplaceSameKind && _options.DefaultConflictPolicy != AnimationConflictPolicy.ReplaceSameKind)
 policy = _options.DefaultConflictPolicy;
 // 被冲突策略忽略/排队时不再启动新序列
 if (!ResolveConflicts(target, descriptor, policy)) return;
 var seq = new ActiveSequence { Target = target, Descriptor = descriptor, CurrentGroupIndex =0, Policy = policy };
 StartGroup(seq, services);
 _sequences.Add(seq);
 }

 /// <summary>清空所有在播序列，并调用时间源的 <c>Shutdown</c>（默认实现会停掉 16ms 帧定时器）。</summary>
 /// <remarks>调用后 <c>Play</c> 仍可调用、也会往列表里加序列，但帧心跳已停，动画再也不会推进——本实例应视为已废弃；
 /// 需要重新使用请走 <c>AnimationBootstrap</c> 的重新初始化（它会新建运行器）。</remarks>
 public void Shutdown()
 {
 _sequences.Clear();
 _time.Shutdown();
 }

 private static string GetPropertyId(TransitionStep step)
 {
 // Kind-driven default mapping; Color distinguishes property by value key suffix
 switch (step.Kind)
 {
 case TransitionKind.Color:
 if (step.ValueKey != null)
 {
 if (step.ValueKey.EndsWith("Background", StringComparison.OrdinalIgnoreCase)) return "Color.Background";
 if (step.ValueKey.EndsWith("Foreground", StringComparison.OrdinalIgnoreCase)) return "Color.Foreground";
 if (step.ValueKey.EndsWith("BorderBrush", StringComparison.OrdinalIgnoreCase)) return "Color.BorderBrush";
 if (step.ValueKey.EndsWith("Glyph", StringComparison.OrdinalIgnoreCase)) return "Color.Glyph";
 }
 return "Color.Background";
 case TransitionKind.Scale:
 return "Scale.Uniform";
 case TransitionKind.ScaleX:
 return "Scale.X";
 case TransitionKind.ScaleY:
 return "Scale.Y";
 case TransitionKind.Opacity:
 return "Opacity";
 case TransitionKind.Elevation:
 return "Elevation";
 case TransitionKind.TranslateX:
 return "Translate.X";
 case TransitionKind.TranslateY:
 return "Translate.Y";
 case TransitionKind.Rotate:
 return "Rotate.Z";
 case TransitionKind.Margin:
 return "Margin";
 case TransitionKind.CornerRadius:
 return "CornerRadius";
 case TransitionKind.Ripple:
 return "Effect.Ripple";
 case TransitionKind.Pulsate:
 return "Effect.Pulsate";
 default:
 return step.Kind.ToString();
 }
 }

 private bool ResolveConflicts(object target, TransitionDescriptor newDescriptor, AnimationConflictPolicy policy)
 {
 if (policy == AnimationConflictPolicy.ReplaceAll)
 {
 _sequences.RemoveAll(s => ReferenceEquals(s.Target, target));
 return true;
 }
 if (policy == AnimationConflictPolicy.IgnoreIfRunning)
 {
 // 目标已有动画在运行 → 忽略新动画（§11）
 return !_sequences.Any(s => ReferenceEquals(s.Target, target));
 }
 if (policy == AnimationConflictPolicy.QueueAfter)
 {
 if (_sequences.Any(s => ReferenceEquals(s.Target, target)))
 {
 var placeholder = new ActiveSequence { Target = target, Descriptor = newDescriptor, CurrentGroupIndex = -1, Policy = policy };
 _sequences.Add(placeholder);
 // 已排队（OnTick 在目标动画结束后启动），不再直接添加
 return false;
 }
 return true;
 }
 if (policy == AnimationConflictPolicy.ReplaceSameProperty)
 {
 // Build set of property ids for incoming descriptor
 var incomingProps = new HashSet<string>(newDescriptor.Groups.SelectMany(g => g.Steps).Select(GetPropertyId));
 for (int i = _sequences.Count -1; i >=0; i--)
 {
 var seq = _sequences[i];
 if (!ReferenceEquals(seq.Target, target)) continue;
 seq.Steps.RemoveAll(st => incomingProps.Contains(st.PropertyId));
 if (seq.Steps.Count ==0) _sequences.RemoveAt(i);
 }
 return true;
 }
 if (policy == AnimationConflictPolicy.ReplaceSameKind)
 {
 var newKinds = newDescriptor.Groups.SelectMany(g => g.Steps).Select(s => s.Kind).Distinct().ToHashSet();
 for (int i = _sequences.Count -1; i >=0; i--)
 {
 var seq = _sequences[i];
 if (!ReferenceEquals(seq.Target, target)) continue;
 seq.Steps.RemoveAll(st => newKinds.Contains(st.Step.Kind));
 if (seq.Steps.Count ==0) _sequences.RemoveAt(i);
 }
 }
 return true;
 }

 private void StartGroup(ActiveSequence seq, IServiceProvider services)
 {
 seq.Steps.Clear();
 if (seq.CurrentGroupIndex >= seq.Descriptor.Groups.Count) return;
 if (seq.CurrentGroupIndex <0) return;
 var group = seq.Descriptor.Groups[seq.CurrentGroupIndex];
 int groupDelay = group.GroupDelayMs ??0;
 int groupRepeat = group.GroupRepeat ??1; // -1 infinite
 int groupStaggerStride = group.GroupStaggerStride ??0;
 foreach (var step in group.Steps)
 {
 var adapter = _adapters.FirstOrDefault(a => a.CanHandle(step.Kind, seq.Target));
 if (adapter == null)
 {
 if (Av.Animation.AnimationBootstrap.Parser is { } parser)
 parser.AddIssue(new Av.Animation.Core.Parser.ParseIssue("runner", null, step.Kind.ToString(), $"No adapter available for kind '{step.Kind}'", Av.Animation.Core.Parser.IssueSeverity.Info, Av.Animation.Core.Parser.IssueCategory.Adapter));
 continue;
 }
 // CurveKey overrides easing
 if (!_easings.TryGet(step.CurveKey ?? step.EasingKey, out var easing)) easing = t => t;
 double from;
 double to;
 double[]? fromChannels = null;
 double[]? toChannels = null;
 if (step.ExplicitFrom.HasValue && step.ExplicitTo.HasValue)
 {
 from = step.ExplicitFrom.Value;
 to = step.ExplicitTo.Value;
 }
 else
 {
 (from, to) = adapter.ResolveRange(seq.Target, step, services);
 }
 if (adapter.SupportsMultiChannel)
 {
 (fromChannels, toChannels) = adapter.ResolveChannelRange(seq.Target, step, services);
 if (fromChannels.Length ==0 || toChannels.Length != fromChannels.Length)
 {
 // 适配器违例（空数组 / 起止长度不一致）：退回单通道路径，避免逐帧插值下标越界
 fromChannels = null;
 toChannels = null;
 }
 else if (step.Keyframes != null && step.Keyframes.Count >0)
 {
 var last = step.Keyframes[^1];
 if (last.Channels != null && last.Channels.Length == fromChannels.Length)
 toChannels = last.Channels.ToArray();
 }
 }
 string? state = null;
 var dk = step.DurationKey;
 if (dk.EndsWith("Press", StringComparison.OrdinalIgnoreCase)) state = "Press";
 else if (dk.EndsWith("Release", StringComparison.OrdinalIgnoreCase)) state = "Release";
 else if (dk.EndsWith("Hover", StringComparison.OrdinalIgnoreCase)) state = "Hover";
 var duration = _options.OverrideDefaultDuration ?? _durations.Get(step.DurationKey, step.Kind, state);
 var active = new ActiveStep
 {
 Target = seq.Target,
 Adapter = adapter,
 Step = step,
 Easing = easing,
 From = from,
 To = to,
 FromChannels = fromChannels,
 ToChannels = toChannels,
 Start = _time.Now,
 Duration = duration,
 LastValue = from,
 LastChannels = fromChannels,
 RepeatsLeft = step.RepeatCount ??1,
 DelayMs = step.DelayMs ??0,
 StaggerIndex = step.StaggerIndex,
 GroupDelayMs = groupDelay,
 GroupStaggerStride = groupStaggerStride,
 GroupRepeat = groupRepeat,
 PropertyId = GetPropertyId(step)
 };
 seq.Steps.Add(active);
 }
 }

 /// <summary>取消目标上的动画：<paramref name="kind"/> 为 <c>null</c> 时移除该目标的<b>整条序列</b>；否则只从该目标的各序列里移除该种类的步骤。</summary>
 /// <remarks>只按种类移除步骤时<b>不会</b>立即清理变成空的序列——若该序列后面还有编组，下一帧会继续推进到下一组（即取消只作用于当前编组里的这个种类）。
 /// 另外，取消只是让步骤不再被推进，<b>不会把属性恢复到动画前的值</b>。</remarks>
 public void Cancel(object target, TransitionKind? kind)
 {
 if (kind == null)
 _sequences.RemoveAll(s => ReferenceEquals(s.Target, target));
 else
 {
 foreach (var seq in _sequences.Where(s => ReferenceEquals(s.Target, target)))
 seq.Steps.RemoveAll(st => st.Step.Kind == kind);
 }
 }

 /// <summary>取当前在播步骤的快照（调试 / 诊断用）：每次调用都新建列表，可安全长期持有；不会改动任何动画状态。</summary>
 /// <remarks>延迟等待中的步骤也会列出（<c>Progress</c> 为 0、<c>DelayRemainingMs</c> 非 <c>null</c>）；
 /// 以 <see cref="AnimationConflictPolicy.QueueAfter"/> 排队、尚未启动的占位序列<b>不在</b>其中。</remarks>
 public IReadOnlyList<ActiveAnimationInfo> GetActive()
 {
 var now = _time.Now;
 var list = new List<ActiveAnimationInfo>();
 foreach (var seq in _sequences)
 {
 if (seq.CurrentGroupIndex <0) continue;
 foreach (var s in seq.Steps)
 {
 var effectiveStart = s.Start + TimeSpan.FromMilliseconds(s.GroupDelayMs + (s.StaggerIndex ??0) * s.GroupStaggerStride + (s.DelayMs ??0));
 double progressRaw = s.Duration.TotalMilliseconds <=0 ?1 : (now - effectiveStart).TotalMilliseconds / s.Duration.TotalMilliseconds;
 if (progressRaw <0) progressRaw =0; // during delay
 if (progressRaw >1) progressRaw =1;
 double remaining = s.Duration.TotalMilliseconds * (1 - progressRaw);
 int? delayRemaining = null;
 var totalDelayMs = s.GroupDelayMs + (s.StaggerIndex ??0) * s.GroupStaggerStride + (s.DelayMs ??0);
 var elapsedSinceOriginalStart = (now - s.Start).TotalMilliseconds;
 if (elapsedSinceOriginalStart < totalDelayMs)
 delayRemaining = (int)(totalDelayMs - elapsedSinceOriginalStart);
 list.Add(new ActiveAnimationInfo(seq.Descriptor.Name, s.Step.Kind.ToString(), s.Step.Kind, s.From, s.To, s.LastValue, progressRaw, remaining, delayRemaining, s.RepeatsLeft, s.StaggerIndex, s.PropertyId));
 }
 }
 return list;
 }

 private void OnTick()
 {
 var now = _time.Now;
 for (int si =0; si < _sequences.Count; si++)
 {
 var seq = _sequences[si];
 if (seq.CurrentGroupIndex == -1)
 {
 if (!_sequences.Any(s => !ReferenceEquals(s, seq) && ReferenceEquals(s.Target, seq.Target) && s.Steps.Count >0))
 {
 seq.CurrentGroupIndex =0;
 StartGroup(seq, new DummyServices());
 }
 continue;
 }
 var groupedByKind = seq.Steps.GroupBy(s => s.Step.Kind).ToList();
 foreach (var kindGroup in groupedByKind)
 {
 var stepsOfKind = kindGroup.ToList();
 var values = new List<(ActiveStep step, double progress, double eased, double value, double[]? channels, bool finished)>();
 foreach (var s in stepsOfKind)
 {
 var effectiveStart = s.Start + TimeSpan.FromMilliseconds(s.GroupDelayMs + (s.StaggerIndex ??0) * s.GroupStaggerStride + (s.DelayMs ??0));
 double pRaw = s.Duration.TotalMilliseconds <=0 ?1 : (now - effectiveStart).TotalMilliseconds / s.Duration.TotalMilliseconds;
 if (pRaw <0) pRaw =0;
 if (pRaw >1) pRaw =1;
 var eased = s.Easing(pRaw);
 double value;
 double[]? channelValues = null;
 if (s.Step.Keyframes != null && s.Step.Keyframes.Count >0)
 {
 if (s.Adapter.SupportsMultiChannel)
 {
 channelValues = SampleKeyframesChannels(s.Step.Keyframes, s.FromChannels ?? new[] { s.From }, s.ToChannels ?? new[] { s.To }, eased);
 value = channelValues.Length >0 ? channelValues[0] : s.From + (s.To - s.From) * eased;
 }
 else
 {
 value = SampleKeyframesSingle(s.Step.Keyframes, s.From, s.To, eased);
 }
 }
 else if (s.Adapter.SupportsMultiChannel && s.FromChannels != null && s.ToChannels != null)
 {
 channelValues = new double[s.FromChannels.Length];
 for (int ci =0; ci < channelValues.Length; ci++)
 {
 var f = s.FromChannels[ci]; var t = s.ToChannels[ci];
 channelValues[ci] = f + (t - f) * eased;
 }
 value = channelValues[0];
 }
 else
 {
 value = s.From + (s.To - s.From) * eased;
 }
 bool finished = pRaw >=1;
 values.Add((s, pRaw, eased, value, channelValues, finished));
 }
 var ordered = values.OrderBy(v => v.step.Start).ToList();
 double appliedValue;
 double[]? appliedChannels = null;
 if (ordered.Count ==1)
 {
 appliedValue = ordered[0].value;
 appliedChannels = ordered[0].channels;
 }
 else
 {
 var rawValues = ordered.Select(o => o.value).ToList();
 appliedValue = _options.Blender.Blend(kindGroup.Key, rawValues, _options.BlendMode);
 appliedChannels = ordered[^1].channels; // simple selection for now
 }
 if (ordered.Count >0)
 {
 var lastAdapter = ordered[^1].step.Adapter;
 if (lastAdapter.SupportsMultiChannel && appliedChannels != null)
 lastAdapter.ApplyChannels(ordered[^1].step.Target, appliedChannels);
 else if (lastAdapter is IStepAwareAnimationAdapter stepAware)
 stepAware.ApplyWithStep(ordered[^1].step.Target, appliedValue, ordered[^1].step.Step);
 else
 lastAdapter.Apply(ordered[^1].step.Target, appliedValue);
 foreach (var v in ordered)
 {
 v.step.LastValue = appliedValue;
 v.step.LastChannels = appliedChannels;
 }
 }
 for (int i = seq.Steps.Count -1; i >=0; i--)
 {
 var st = seq.Steps[i];
 if (st.Step.Kind != kindGroup.Key) continue;
 var current = values.First(v => ReferenceEquals(v.step, st));
 if (current.finished)
 {
 bool repeatStep = st.RepeatsLeft == -1 || st.RepeatsLeft >1;
 if (repeatStep)
 {
 if (st.RepeatsLeft >0) st.RepeatsLeft--;
 st.Start = now; // restart including delay
 }
 else
 {
 seq.Steps.RemoveAt(i);
 }
 }
 }
 }
 if (seq.Steps.Count ==0 && seq.CurrentGroupIndex < seq.Descriptor.Groups.Count -1)
 {
 seq.CurrentGroupIndex++;
 StartGroup(seq, new DummyServices());
 }
 }
 for (int i = _sequences.Count -1; i >=0; i--)
 {
 var s = _sequences[i];
 if (s.CurrentGroupIndex >=0 && s.CurrentGroupIndex >= s.Descriptor.Groups.Count -1 && s.Steps.Count ==0)
 {
 _sequences.RemoveAt(i);
 }
 }
 }

 private static double SampleKeyframesSingle(IReadOnlyList<TransitionKeyframe> frames, double from, double to, double eased)
 {
 if (frames.Count ==0) return from + (to - from) * eased;
 var adjusted = EnsureBoundaryFrames(frames, from, to);
 TransitionKeyframe? prev = null;
 TransitionKeyframe? next = null;
 for (int i =0; i < adjusted.Count; i++)
 {
 var f = adjusted[i];
 if (f.Progress <= eased) prev = f;
 if (f.Progress >= eased)
 {
 next = f;
 break;
 }
 }
 if (prev == null) return from;
 if (next == null) return to;
 if (ReferenceEquals(prev, next)) return prev.Value;
 var span = next.Progress - prev.Progress;
 if (span <=0) return next.Value;
 var localT = (eased - prev.Progress) / span;
 return prev.Value + (next.Value - prev.Value) * localT;
 }

 private static double[] SampleKeyframesChannels(IReadOnlyList<TransitionKeyframe> frames, double[] from, double[] to, double eased)
 {
 var adjusted = EnsureBoundaryFrames(frames, from[0], to[0]);
 TransitionKeyframe? prev = null; TransitionKeyframe? next = null;
 for (int i =0; i < adjusted.Count; i++)
 {
 var f = adjusted[i];
 if (f.Progress <= eased) prev = f;
 if (f.Progress >= eased)
 {
 next = f; break;
 }
 }
 if (prev == null) return from;
 if (next == null) return to;
 if (ReferenceEquals(prev, next)) return prev.Channels ?? from;
 var span = next.Progress - prev.Progress;
 if (span <=0) return next.Channels ?? to;
 var localT = (eased - prev.Progress) / span;
 var pc = prev.Channels ?? from;
 var nc = next.Channels ?? to;
 int len = Math.Min(pc.Length, nc.Length);
 var result = new double[len];
 for (int i =0; i < len; i++)
 result[i] = pc[i] + (nc[i] - pc[i]) * localT;
 return result;
 }

 private static List<TransitionKeyframe> EnsureBoundaryFrames(IReadOnlyList<TransitionKeyframe> frames, double from, double to)
 {
 var list = frames.ToList();
 if (list.Count ==0) return list;
 if (list[0].Progress >0) list.Insert(0, new TransitionKeyframe(0, from, list[0].Channels));
 if (list[^1].Progress <1) list.Add(new TransitionKeyframe(1, to, list[^1].Channels));
 return list;
 }

 private sealed class DummyServices : IServiceProvider
 {
 public object? GetService(Type serviceType) => null;
 }
}
