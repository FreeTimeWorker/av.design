using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Automation;
using Avalonia.Layout;
using Av.Steps.Enums;
using Av.Steps.Models;

namespace Av.Steps.Controls;

/// <summary>
/// AvSteps 状态推导与条目生成（文档 §6 / §8.3）。
/// </summary>
public partial class AvSteps
{
    #region Direct Properties（§2.2）

    private IReadOnlyList<StepItem> _effectiveSteps = Array.Empty<StepItem>();

    /// <summary>
    /// 状态推导后的最终步骤列表（每项含 EffectiveStatus / Index / IsLast / Data）。
    /// Steps / ItemsSource / Current / Status / TitlePath / DescriptionPath 任一变化即重算。
    /// </summary>
    public static readonly DirectProperty<AvSteps, IReadOnlyList<StepItem>> EffectiveStepsProperty =
        AvaloniaProperty.RegisterDirect<AvSteps, IReadOnlyList<StepItem>>(nameof(EffectiveSteps), o => o._effectiveSteps);

    private int _effectiveCurrent = -1;

    /// <summary>钳制后的当前索引：Count == 0 ? -1 : Clamp(Current, 0, Count - 1)。</summary>
    public static readonly DirectProperty<AvSteps, int> EffectiveCurrentProperty =
        AvaloniaProperty.RegisterDirect<AvSteps, int>(nameof(EffectiveCurrent), o => o._effectiveCurrent);

    /// <summary>状态推导后的最终步骤列表（只读）。</summary>
    public IReadOnlyList<StepItem> EffectiveSteps => _effectiveSteps;

    /// <summary>钳制后的当前索引。</summary>
    public int EffectiveCurrent => _effectiveCurrent;

    #endregion

    #region 状态推导（§6.2 伪代码落地）

    /// <summary>
    /// 按文档 §6 重算 EffectiveSteps / EffectiveCurrent：
    /// ① StepItem.Status（单步覆盖，最高优先级，忽略位置）→ ② 位置推导（i 与 EffectiveCurrent 的关系）→ ③ 全局 Status 仅作用当前步。
    /// </summary>
    private void RecomputeEffectiveSteps()
    {
        // 数据入口优先级（§4）：ItemsSource != null → ItemsSource 映射；否则 Steps；两者皆空 → 不生成任何步骤
        List<StepItem> source;
        if (ItemsSource is not null)
        {
            source = MapItemsSource();
        }
        else
        {
            source = new List<StepItem>();
            var steps = Steps;
            if (steps is not null)
            {
                foreach (var step in steps)
                {
                    if (step is not null) source.Add(step);
                }
            }
        }

        int count = source.Count;
        // Current 钳制：Count == 0 → -1；否则 Clamp(Current, 0, Count-1)
        int effectiveCurrent = count == 0 ? -1 : Math.Clamp(Current, 0, count - 1);

        for (int i = 0; i < count; i++)
        {
            var item = source[i];

            // ① 单步覆盖最高优先级：有值即生效，忽略位置
            if (item.Status.HasValue)
            {
                item.EffectiveStatus = item.Status.Value;
            }
            // ② 位置推导：当前步之前 → 自动 Finish
            else if (i < effectiveCurrent)
            {
                item.EffectiveStatus = StepsStatus.Finish;
            }
            // ③ 全局 Status 只作用于当前步（默认 Process）
            else if (i == effectiveCurrent)
            {
                item.EffectiveStatus = Status;
            }
            // 之后 → Wait
            else
            {
                item.EffectiveStatus = StepsStatus.Wait;
            }

            item.Index = i;
            item.IsLast = i == count - 1;
        }

        // 回写 DirectProperty
        RaisePropertyChanged(EffectiveCurrentProperty, _effectiveCurrent, effectiveCurrent);
        RaisePropertyChanged(EffectiveStepsProperty, _effectiveSteps, source);

        _effectiveCurrent = effectiveCurrent;
        _effectiveSteps = source;
    }

    #endregion

    #region ItemsSource 映射（§4.2）

    /// <summary>为每个原始业务对象生成 StepItem：Title/Description 经 TitlePath/DescriptionPath 反射映射，Data = 原始对象。</summary>
    private List<StepItem> MapItemsSource()
    {
        var result = new List<StepItem>();
        foreach (var obj in ItemsSource ?? Array.Empty<object>())
        {
            if (obj is null) continue;

            result.Add(new StepItem
            {
                Title = TitlePath is not null ? GetProp(obj, TitlePath) ?? string.Empty : null,
                Description = DescriptionPath is not null ? GetProp(obj, DescriptionPath) ?? string.Empty : null,
                Data = obj,
                // v1 限制（§16）：对象映射不支持逐项 Status / Icon / IsDisabled 覆盖
                Status = null,
                IsDisabled = false,
                Icon = null,
            });
        }
        return result;
    }

    /// <summary>反射取值；属性不存在或值为 null → 空字符串，静默不抛异常（§4.2）。</summary>
    private static string? GetProp(object obj, string path)
    {
        try
        {
            var value = obj.GetType().GetProperty(path)?.GetValue(obj);
            return value?.ToString() ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    #endregion

    #region 条目生成（§8.3）

    /// <summary>当前生成的条目控件（Current/Status 变化时复用，仅更新属性与伪类，§6.4）。</summary>
    private readonly List<AvStepItem> _itemControls = new();

    /// <summary>结构变化 → 整体重建 PART_ItemsHost.Items，为每个 EffectiveSteps[i] 注入全部条目属性。</summary>
    private void RebuildItems()
    {
        _itemControls.Clear();
        if (_partItemsHost is null) return;

        _partItemsHost.Items.Clear();
        foreach (var step in _effectiveSteps)
        {
            var control = CreateItemControl(step);
            _partItemsHost.Items.Add(control);
            _itemControls.Add(control);
        }
    }

    /// <summary>创建并注入单个条目控件（Index/Title/Description/Icon/Status/IsDisabled/IsLast/IsClickable/Direction/LabelPlacement/Variant/Size）。</summary>
    private AvStepItem CreateItemControl(StepItem step)
    {
        var control = new AvStepItem
        {
            Index = step.Index,
            Title = step.Title,
            Description = step.Description,
            Icon = step.Icon,
            Status = step.EffectiveStatus,
            IsDisabled = step.IsDisabled,
            IsLast = step.IsLast,
            IsClickable = IsClickable,
            Direction = Direction,
            LabelPlacement = LabelPlacement,
            Variant = Variant,
            Size = Size,
        };

        // §12 无障碍：条目名 = 标题（AvStepItem 内部也会随 Title 变化维护）
        AutomationProperties.SetName(control, step.Title ?? string.Empty);

        return control;
    }

    /// <summary>状态变化 → 复用既有条目控件，仅更新推导结果（§6.4）。</summary>
    private void RefreshItemControls()
    {
        int count = Math.Min(_itemControls.Count, _effectiveSteps.Count);
        for (int i = 0; i < count; i++)
        {
            var step = _effectiveSteps[i];
            var control = _itemControls[i];
            control.Index = step.Index;
            control.IsLast = step.IsLast;
            control.Status = step.EffectiveStatus;
        }
    }

    /// <summary>注入属性变化 → 把 Direction/Variant/Size/LabelPlacement/IsClickable 传播到全部条目控件。</summary>
    private void PropagateToItems()
    {
        foreach (var control in _itemControls)
        {
            control.Direction = Direction;
            control.Variant = Variant;
            control.Size = Size;
            control.LabelPlacement = LabelPlacement;
            control.IsClickable = IsClickable;
        }
    }

    #endregion

    #region 条目面板（§8.1）

    /// <summary>
    /// 维护 PART_ItemsHost 面板：Direction == Horizontal → StackPanel 水平；Vertical → 垂直。
    /// 条目间距由连线元素（宽/高 = Av.Double.Steps.Item.Spacing）承载，面板 Spacing 恒为 0，
    /// 保证「圈 → 连线(24px) → 圈」的节奏与 Ant Design 一致（文档 §8.1 的 Spacing 绑定在此由连线接管）。
    /// Avalonia 12：ItemsPanel 为 ITemplate&lt;Panel&gt;，用 FuncTemplate&lt;Panel&gt; 构造。
    /// </summary>
    private void UpdateItemsPanel()
    {
        if (_partItemsHost is null) return;

        _partItemsHost.ItemsPanel = new FuncTemplate<Panel?>(() => new StackPanel
        {
            Orientation = Direction == StepsDirection.Horizontal ? Orientation.Horizontal : Orientation.Vertical,
            Spacing = 0,
        });
    }

    #endregion
}
