using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// 禁用态的单一取值口径（所有组件共用）。
/// <para>设计前提：禁用态只由"实色画刷"表达，模板层<b>不得</b>再叠加整体 <c>Opacity</c>。
/// 曾经的写法是"浅色阶 + alpha 0.6/0.5，再乘控件 Opacity 0.45~0.5"，三层相乘后禁用文字与禁用底色
/// 的对比度只剩 1.2:1 左右，肉眼无法分辨内容。</para>
/// <para>取值目标：禁用文字 / 图标对其禁用底色的对比度 ≈ 3.5~4:1——明显弱于正常文字（≈10:1），
/// 但仍可读；填充与边框仍深于各自的底色一档，保证"看得出是什么控件、但明显不可编辑"。</para>
/// </summary>
internal static class DisabledTone
{
    /// <summary>禁用文字 / 图标 / 序号（对 <see cref="Fill"/> 或页面底色 ≈3.5~4:1）。</summary>
    public static SemanticResource Foreground(string key, bool dark)
        => new(key, dark ? "palette:Neutral:200" : "palette:Neutral:600");

    /// <summary>禁用填充（输入框底、按钮底、禁用项底、进度/步骤圈底）。</summary>
    public static SemanticResource Fill(string key, bool dark)
        => new(key, dark ? "palette:Neutral:700" : "palette:Neutral:100");

    /// <summary>禁用边框（比 <see cref="Fill"/> 深一档，保证控件轮廓仍可见）。</summary>
    public static SemanticResource Border(string key, bool dark)
        => new(key, dark ? "palette:Neutral:400" : "palette:Neutral:300");

    /// <summary>禁用轨道（开关/滑轨的"已填充"部分，比 <see cref="Fill"/> 再深一档）。</summary>
    public static SemanticResource Track(string key, bool dark)
        => new(key, dark ? "palette:Neutral:700" : "palette:Neutral:200");

    /// <summary>禁用"选中"填充（勾选框 / 单选框选中且禁用）：用中性灰替代主色，明示不可用。</summary>
    public static SemanticResource CheckedFill(string key, bool dark)
        => new(key, dark ? "palette:Neutral:600" : "palette:Neutral:300");

    /// <summary>
    /// 落在 <see cref="CheckedFill"/> 上的勾 / 圆点：用深色中性而非白色，
    /// 白勾压在浅灰底上只有 1.7:1，会"看不见是否勾上"。
    /// </summary>
    public static SemanticResource OnCheckedFill(string key, bool dark)
        => new(key, dark ? "palette:Neutral:200" : "palette:Neutral:700");

    /// <summary>禁用滑块 / 开关圆钮（需要从 <see cref="Track"/> 上分辨出来）。</summary>
    public static SemanticResource Thumb(string key, bool dark)
        => new(key, dark ? "palette:Neutral:400" : "palette:Neutral:50");

    /// <summary>禁用日期格里"不可选日期"的底色（比面板底略深一档，暗色下抬高一档）。</summary>
    public static SemanticResource PanelCell(string key, bool dark)
        => new(key, dark ? "palette:Neutral:800" : "palette:Neutral:100");
}
