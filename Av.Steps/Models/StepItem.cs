using Av.Steps.Enums;

namespace Av.Steps.Models;

/// <summary>
/// 步骤数据模型（纯数据类，非控件），命名空间 Av.Steps.Models。
/// <para>供声明式用法（<c>AvSteps.Steps</c>）与 ItemsSource 映射（<c>AvSteps.ItemsSource</c>）使用；
/// <c>AvSteps</c> 推导后回写只读字段（<see cref="EffectiveStatus"/> / <see cref="Index"/> / <see cref="IsLast"/>）。</para>
/// </summary>
public class StepItem
{
    /// <summary>步骤标题。</summary>
    public string? Title { get; set; }

    /// <summary>步骤描述。</summary>
    public string? Description { get; set; }

    /// <summary>
    /// 自定义图标（任意内容，如 Path 几何 / 文本 / 控件）。
    /// 非空时替代该步默认序号/对勾/错误图标（Dot 变体除外，见文档 §6.3）。
    /// </summary>
    public object? Icon { get; set; }

    /// <summary>
    /// 单步状态覆盖。有值 → 该步最终状态 = 该值（优先于一切全局推导，忽略位置）；
    /// <c>null</c> → 跟随全局推导（§6）。
    /// </summary>
    public StepsStatus? Status { get; set; }

    /// <summary>禁用该步：不可点击、不聚焦、视觉弱化。</summary>
    public bool IsDisabled { get; set; }

    /// <summary>ItemsSource 模式下的原始业务对象（控件注入，供命令/事件取回上下文）；声明式用法恒为 null。</summary>
    public object? Data { get; set; }

    // ------------------------------------------------------------------
    // 以下字段由 AvSteps 状态推导后回写（外部只读，内部写入）
    // ------------------------------------------------------------------

    /// <summary>最终生效状态（推导结果，非原始覆盖值），驱动 <c>:status-*</c> 伪类。</summary>
    public StepsStatus EffectiveStatus { get; internal set; } = StepsStatus.Wait;

    /// <summary>步骤序号（0 基），显示为 Index + 1。</summary>
    public int Index { get; internal set; }

    /// <summary>是否为最后一步（隐藏尾部连线）。</summary>
    public bool IsLast { get; internal set; }
}
