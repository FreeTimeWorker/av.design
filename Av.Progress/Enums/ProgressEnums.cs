namespace Av.Progress.Enums;

/// <summary>进度条形态。对应伪类 <c>:type-*</c>。</summary>
public enum ProgressType
{
    /// <summary>线性（横向进度条）。</summary>
    Line,

    /// <summary>环形（圆环进度，常用于卡片/仪表场景）。</summary>
    Circle,
}

/// <summary>进度条尺寸。对应伪类 <c>:size-*</c>。</summary>
public enum ProgressSize
{
    /// <summary>小。</summary>
    SM,

    /// <summary>默认。</summary>
    MD,

    /// <summary>大。</summary>
    LG,
}

/// <summary>进度状态，决定语义色（主题令牌驱动）。对应伪类 <c>:status-*</c>。</summary>
public enum ProgressStatus
{
    /// <summary>进行中（默认）。</summary>
    Active,

    /// <summary>成功。</summary>
    Success,

    /// <summary>警告。</summary>
    Warning,

    /// <summary>错误（失败）。</summary>
    Error,
}
