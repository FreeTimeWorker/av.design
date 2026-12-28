using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace Av.SelectTable;

/// <summary>
/// 面板键盘交互（v0.8，契约 §18#14）：<b>回车 = 提交顶部插槽的筛选表单</b>（= 执行查询）。
///
/// <para>表单所有权仍归使用方——面板只把"用户按了回车"抛出去，条件怎么组装、走 <see cref="Conditions"/>
/// 赋值还是 <see cref="Query"/>，由使用方决定（通常直接复用「查询」按钮的同一个处理器，避免两条路径逻辑分叉）。
/// <b>未订阅 <see cref="FilterFormSubmitted"/> 时</b>，面板退化为按<b>当前</b>关键字 + 条件调用
/// <see cref="Query"/>（等价"刷新一次"），保证回车开箱即用。</para>
///
/// <para>不触发的情形：顶部插槽为空（没有查询表单 → 回车无面板级语义）；面板里某个下拉正展开
/// （那时回车是"选中该项"，让位给下拉自己处理）。</para>
/// </summary>
public partial class AvSelectTable
{
    /// <summary>面板内按下回车、且存在顶部插槽筛选表单时触发（<c>EventArgs</c> 无参）。
    /// 处理器里做与「查询」按钮相同的事：组装条件 → 赋 <see cref="Conditions"/> 或调 <see cref="Query"/>。
    /// 无订阅者时面板默认调 <see cref="Query"/>。</summary>
    public event EventHandler? FilterFormSubmitted;

    private void OnPanelKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Tab)
        {
            if (TryMoveFocusWithinPanel((e.KeyModifiers & KeyModifiers.Shift) != 0))
            {
                e.Handled = true;
            }
            return;
        }

        if (e.Key == Key.Escape)
        {
            if (IsNestedPopupOpen()) return;
            if (Host is { IsDropDownOpen: true } host)
            {
                host.IsDropDownOpen = false;
                host.Focus();
                e.Handled = true;
            }
            return;
        }

        if (e.Key != Key.Enter && e.Key != Key.Return) return;
        if (FilterFormContent == null) return; // 没有查询表单：回车不做面板级处理
        if (IsNestedPopupOpen()) return;       // 面板里下拉已展开：回车是"选中该项"，让位给下拉

        e.Handled = true;
        if (FilterFormSubmitted is { } handler)
        {
            handler(this, EventArgs.Empty);
            return;
        }
        Query(); // 未订阅：按当前关键字 + 条件重查一次（回车开箱可用）
    }

    /// <summary>面板内是否有已展开的嵌套弹层（顶部插槽里的下拉/下拉表格等）。</summary>
    private bool IsNestedPopupOpen()
    {
        foreach (var popup in this.GetVisualDescendants().OfType<Popup>())
        {
            if (popup.IsOpen) return true;
        }
        return false;
    }

    /// <summary>Tab/Shift+Tab 在面板内循环移动焦点，避免弹层内焦点逃逸到外层页面。</summary>
    private bool TryMoveFocusWithinPanel(bool shift)
    {
        var focusable = this.GetVisualDescendants().OfType<Control>()
            .Where(c => !ReferenceEquals(c, this) && c.Focusable && c.IsEffectivelyEnabled &&
                        c.IsEffectivelyVisible && c.IsAttachedToVisualTree())
            .ToList();
        if (focusable.Count == 0)
        {
            Focus();
            return true;
        }

        var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Control;
        var index = focused is null ? -1 : focusable.IndexOf(focused);
        if (index < 0)
        {
            focusable[shift ? ^1 : 0].Focus();
            return true;
        }

        var next = (index + (shift ? -1 : 1) + focusable.Count) % focusable.Count;
        focusable[next].Focus();
        return true;
    }
}
