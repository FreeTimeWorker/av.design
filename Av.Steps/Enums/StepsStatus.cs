namespace Av.Steps.Enums;

/// <summary>
/// 步骤状态。作为全局 <c>AvSteps.Status</c> 时仅作用于当前步；作为 <c>StepItem.Status</c> 时覆盖单步。
/// </summary>
public enum StepsStatus
{
    /// <summary>等待（中性色圈）</summary>
    Wait,

    /// <summary>进行中（主色圈 + 序号）</summary>
    Process,

    /// <summary>已完成（主色圈 + 对勾，连线变主色）</summary>
    Finish,

    /// <summary>出错（错误色圈 + 错误图标，标题变红）</summary>
    Error
}
