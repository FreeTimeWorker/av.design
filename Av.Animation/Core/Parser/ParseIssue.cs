namespace Av.Animation.Core.Parser;

/// <summary>问题严重级别：决定解析/运行期对问题的处置——<see cref="Error"/> 会丢弃出问题的行或步骤，其余只记录、不影响播放。</summary>
public enum IssueSeverity
{
    /// <summary>提示：不影响可用性，仅说明"发生了某事"（如某动画种类找不到适配器而跳过该步骤、水波纹宿主不可用）。</summary>
    Info,

    /// <summary>警告：仍继续执行，但结果可能与预期不符（如取值资源键缺失而改用兜底值、<c>expr(...)</c> 表达式求值失败）。</summary>
    Warning,

    /// <summary>错误：出问题的行/步骤不可用——解析失败的行不会生成描述符；运行期出现本级别问题时由调用方决定是否中断。</summary>
    Error
}

/// <summary>问题归类：便于诊断窗口按来源过滤，快速判断"该去改哪里"。</summary>
public enum IssueCategory
{
    /// <summary>DSL 语法解析失败（缺 <c>'='</c> 分隔符、链式组未加括号、关键帧格式非法、未知动画种类等）。</summary>
    Parse,

    /// <summary>运行时异常：解析某一行时抛出异常被捕获后记录（<see cref="ParseIssue.Raw"/> 为整行原文）。</summary>
    Runtime,

    /// <summary>取值（或时长）资源键在控件资源链中找不到，已改用兜底值继续播放。</summary>
    MissingResource,

    /// <summary>找不到能处理该动画种类的适配器，该步骤被跳过（同一过渡中的其他步骤照常播放）。</summary>
    Adapter,

    /// <summary>取值令牌里的 <c>expr(...)</c> 表达式求值失败。</summary>
    Expression
}

/// <summary>一条诊断问题（解析期或运行期），经 <see cref="TransitionParser.AddIssue"/> 汇总后由诊断窗口展示。</summary>
/// <param name="SourceFile">来源标识。初始化/热重载路径为 <c>"inline"</c> / <c>"reinit"</c>，运行期上报为 <c>"runtime"</c> / <c>"runner"</c> / <c>"ripple"</c> 等；<b>不是真实文件路径</b>，不要据此读文件。</param>
/// <param name="Line">源行号（从 <c>1</c> 开始）；运行期上报的问题为 <c>null</c>。</param>
/// <param name="Raw">原始文本片段：解析错误时是整行原文，资源/表达式类问题上是被引用的资源键或表达式原文。</param>
/// <param name="Message">面向人的说明文字（英文，如 <c>"Missing '=' separator"</c>），诊断窗口直接展示。</param>
/// <param name="Severity">严重级别，决定丢弃出问题的内容还是继续执行。</param>
/// <param name="Category">归类标签；省略时按解析类问题（<see cref="IssueCategory.Parse"/>）处理。</param>
public sealed record ParseIssue(string SourceFile, int? Line, string Raw, string Message, IssueSeverity Severity, IssueCategory Category = IssueCategory.Parse);
