using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Av.SelectTable;

/// <summary>
/// AvSelectTable 的选择提交出口（v0.8，2026-09-19，契约 §18#13）。
///
/// <para><b>两种模式各自的提交时机</b>：</para>
/// <list type="bullet">
/// <item><b>单选</b>：<b>单击行即选中</b>——写回外壳（<c>SelectSingleItem</c>）并收起弹层，与 Select 外壳
/// "单击即选"语义一致；提交出口同时带上整行数据（含未显示列），使用方不必再从表格里反查。</item>
/// <item><b>多选</b>：勾选即时写回外壳（Tag/SelectedValues 实时反映），由 <see cref="CommitSelection"/>
/// （建议挂在顶部插槽 <c>FilterFormContent</c> 里的「确定」按钮上）提交并收起弹层——这样"带搜索条件的
/// 下拉表格"可以边筛边选，不会被第一次勾选打断。</item>
/// </list>
///
/// <para><b>提交出口</b>：提交时面板抛 <see cref="SelectionSubmitted"/> 并执行 <c>SelectionSubmittedCommand</c>，
/// 参数 <see cref="SelectTableSelectionSubmittedEventArgs"/> 携带<b>行对象本身</b>（含未显示列的全部字段）、
/// 按 <c>ValueMember</c> 提取的值、以及外壳同口径的显示文本——使用方据此回写表单值（FormItem 的
/// <c>BindingPath</c>/<c>SelectedValue</c> 通道仍然生效）、显示值，或给其它表单项赋值。</para>
/// </summary>
public partial class AvSelectTable
{
    private readonly List<object> _submittedRows = new();

    /// <summary>最近一次提交的行对象快照（单选 0/1 项，多选 N 项）。元素即数据源中的原始对象实例，
    /// 因此未在表格里显示的列（隐藏列）同样可读。</summary>
    public IReadOnlyList<object> SelectedRows => _submittedRows;

    /// <summary>单选便捷读：最近一次提交的行对象；多选提交或从未提交过时为 <c>null</c>。</summary>
    public object? SelectedRow => _submittedRows.Count == 1 ? _submittedRows[0] : null;

    /// <summary>提交选择后触发（参数携带行数据/值/显示文本，见 <see cref="SelectTableSelectionSubmittedEventArgs"/>）。
    /// MVVM 中可用 <see cref="SelectionSubmittedCommand"/> 代替。</summary>
    public event EventHandler<SelectTableSelectionSubmittedEventArgs>? SelectionSubmitted;

    /// <summary>主动触发查询（给顶部插槽里的「查询」按钮用）：
    /// <c>FilterMode=Server</c> → 立即按当前关键字 + <see cref="Conditions"/> 重查页 0（取消在途/待发加载，
    /// 不受 <see cref="DebounceMilliseconds"/> 影响）；<c>FilterMode=Client</c> → 按当前关键字重新本地过滤。</summary>
    public void Query()
    {
        if (!IsServerMode)
        {
            RebuildDisplay();
            return;
        }
        if (ItemsLoader == null)
        {
            SetServerError("FilterMode=Server 需要配置 ItemsLoader（契约 §10，G1.3）。");
            return;
        }
        CancelPendingLoad();
        _ = LoadPageAsync(0, append: false);
    }

    /// <summary>提交当前选择——主要给多选用（挂在顶部插槽的「确定」按钮上）。
    /// <para><b>多选</b> = 已勾选行（允许空集，语义 = 清空选择，由使用方按 <c>Rows.Count</c> 判定），
    /// 提交后收起弹层。<b>单选</b> = 当前高亮行（打开面板时会定位到外壳当前值，所以"没换行直接确定"
    /// 等价于保持原值并收起）；单击行本身已经提交，这里只是"确定"按钮这一出口。</para>
    /// <para>返回 <c>false</c> 表示无可提交内容（单选且没有任何高亮行 = 既没点过行、外壳也没有当前值），
    /// 此时不收起弹层，便于使用方在按钮上给出提示。</para></summary>
    public bool CommitSelection()
    {
        var host = Host;
        bool isMulti = host?.IsMultiSelect ?? IsMultiple;

        List<object> rows;
        if (isMulti)
        {
            // 多选允许空集提交（语义 = 清空选择），由使用方按 Rows.Count 判定
            rows = ResolveCheckedRows();
        }
        else
        {
            var row = ResolveCurrentCandidateRow(host);
            if (row == null) return false;
            rows = new List<object> { row };
        }

        SubmitRows(rows, isMulti);

        if (host != null)
        {
            if (!isMulti)
            {
                // 单选：写回外壳选中值（SelectSingleItem 自身会收起弹层）
                host.SelectSingleItem(rows[0]);
            }
            else if (host.IsDropDownOpen)
            {
                host.IsDropDownOpen = false;
            }
        }
        return true;
    }

    /// <summary>已选行快照对齐外壳当前值（打开面板 / 服务端首屏高亮就位后调用）：
    /// 单选 = 当前值行，多选 = 已勾选行。让 <see cref="SelectedRows"/> 任何时候都可信。</summary>
    private void SyncSelectedRowsFromHost()
    {
        _submittedRows.Clear();
        var host = Host;
        if (host == null) return;
        if (host.IsMultiSelect)
        {
            _submittedRows.AddRange(ResolveCheckedRows());
        }
        else
        {
            var row = ResolveCurrentCandidateRow(host);
            if (row != null) _submittedRows.Add(row);
        }
    }

    // ---------- 内部 ----------

    /// <summary>单选候选行：优先取当前高亮行（打开面板时定位到的外壳当前值），回退到外壳当前选中值。</summary>
    private object? ResolveCurrentCandidateRow(Av.Select.Select? host)
    {
        var index = _dataGrid?.CurrentEditingRow ?? -1;
        if (index >= 0 && _displayItems != null && index < _displayItems.Count)
        {
            return _displayItems[index];
        }
        return host?.SelectedItem;
    }

    /// <summary>多选已勾选行：有外壳时以外壳 <c>SelectedItems</c> 为准（真值，覆盖已被过滤/翻页移出显示集的行）；
    /// 裸面板（无外壳）时回退到数据真相（勾选列绑定属性）。</summary>
    private List<object> ResolveCheckedRows()
    {
        var host = Host;
        if (host?.SelectedItems is { Count: > 0 } selected)
        {
            return selected.Cast<object>().ToList();
        }

        var rows = new List<object>();
        foreach (var item in KnownItems())
        {
            if (item != null && IsItemCheckedByData(item)) rows.Add(item);
        }
        return rows;
    }

    /// <summary>面板已知的全量数据项（Server = 已加载结果集；Client = 原始数据源）。</summary>
    private IEnumerable<object> KnownItems()
        => IsServerMode ? _loadedItems : (_rawItems ?? new List<object>());

    /// <summary>按勾选列绑定属性（<see cref="SelectionBindingPath"/>）读取数据真相的勾选态。</summary>
    private bool IsItemCheckedByData(object item)
    {
        var prop = item.GetType().GetProperty(SelectionBindingPath, BindingFlags.Public | BindingFlags.Instance);
        return prop is { CanRead: true } && prop.PropertyType == typeof(bool) && (bool)(prop.GetValue(item) ?? false);
    }

    /// <summary>提交统一出口：快照行对象 → 组装参数（值/显示文本）→ 抛事件 + 执行命令。</summary>
    private void SubmitRows(List<object> rows, bool isMultiSelect)
    {
        _submittedRows.Clear();
        _submittedRows.AddRange(rows);

        var host = Host;
        var values = new List<object?>(rows.Count);
        var texts = new List<string>(rows.Count);
        foreach (var row in rows)
        {
            values.Add(ResolveValue(host, row));
            var text = host?.GetItemDisplayText(row);
            texts.Add(text ?? "");
        }

        string? displayText = isMultiSelect
            ? (texts.Count == 0 ? null : string.Join("、", texts.Where(t => t.Length > 0)))
            : (texts.Count > 0 ? texts[0] : null);

        var args = new SelectTableSelectionSubmittedEventArgs(rows, isMultiSelect, values, displayText);
        SelectionSubmitted?.Invoke(this, args);
        if (SelectionSubmittedCommand?.CanExecute(args) == true)
        {
            SelectionSubmittedCommand.Execute(args);
        }
    }

    /// <summary>按外壳 <c>ValueMember</c> 提取提交值；未配置时提交行对象本身（对齐外壳 SelectedValue 语义）。</summary>
    private static object? ResolveValue(Av.Select.Select? host, object row)
    {
        var member = host?.ValueMember;
        if (string.IsNullOrEmpty(member)) return row;
        return GetPropertyValue(row, member!) ?? row;
    }
}

/// <summary>选择提交事件参数（<see cref="AvSelectTable.SelectionSubmitted"/> / <c>SelectionSubmittedCommand</c>）。</summary>
public sealed class SelectTableSelectionSubmittedEventArgs : EventArgs
{
    /// <summary>
    /// 初始化 <see cref="SelectTableSelectionSubmittedEventArgs"/> 实例。
    /// </summary>
    /// <param name="rows">本次提交的行对象集合。</param>
    /// <param name="isMultiSelect">是否为多选提交。</param>
    /// <param name="values">按外壳 ValueMember 提取的值集合。</param>
    /// <param name="displayText">用于输入框回显的文本。</param>
    public SelectTableSelectionSubmittedEventArgs(
        IReadOnlyList<object> rows, bool isMultiSelect, IReadOnlyList<object?> values, string? displayText)
    {
        Rows = rows;
        IsMultiSelect = isMultiSelect;
        Values = values;
        DisplayText = displayText;
    }

    /// <summary>本次提交的行对象集合（单选 1 项、多选 N 项、多选清空为 0 项）。元素是数据源中的原始对象，
    /// 未显示的列（隐藏列）同样可读。</summary>
    public IReadOnlyList<object> Rows { get; }

    /// <summary>单选便捷读：<see cref="Rows"/> 恰好一项时返回该行对象，否则 <c>null</c>。</summary>
    public object? Row => Rows.Count == 1 ? Rows[0] : null;

    /// <summary>是否为多选提交。</summary>
    public bool IsMultiSelect { get; }

    /// <summary>按外壳 <c>ValueMember</c> 提取的值集合（未配置 <c>ValueMember</c> 时为行对象本身）。</summary>
    public IReadOnlyList<object?> Values { get; }

    /// <summary>单选便捷读：<see cref="Values"/> 恰好一项时返回该值，否则 <c>null</c>。</summary>
    public object? Value => Values.Count == 1 ? Values[0] : null;

    /// <summary>显示文本（外壳同口径：DisplayFormatter → DisplayMember → ToString()）。单选 = 该行文本；
    /// 多选 = 各行文本以「、」连接（无文本行为空）；无行时 <c>null</c>。便于直接写进"显示值"表单项。</summary>
    public string? DisplayText { get; }
}
