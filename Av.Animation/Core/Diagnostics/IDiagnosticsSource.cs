using System.Collections.Generic;
using Av.Animation.Core.Parser;

namespace Av.Animation.Core.Diagnostics;

/// <summary>诊断问题来源：任何能提供一份问题清单的组件（解析器、运行器等）都可实现它，
/// 使诊断窗口 / 测试能统一拉取问题而不必知道具体实现类型。</summary>
/// <remarks><b>当前仓库内既没有实现者也没有消费者</b>——<c>TransitionParser</c> 虽有同名 <c>Issues</c> 属性但并未声明实现本接口，
/// 诊断窗口直接读 <c>AnimationBootstrap.Issues</c> 与 <c>IAnimationService.GetActive</c>。本接口属预留扩展点。</remarks>
public interface IDiagnosticsSource
{
    /// <summary>当前累计的问题清单（解析期 + 运行期，追加顺序）。只读视图，随新问题追加而变化；实现不得返回 <c>null</c>，无问题时返回空列表。</summary>
    IReadOnlyList<ParseIssue> Issues { get; }
}
