namespace Av.SelectTable;

/// <summary>查询操作符（L2 筛选表单常用集，契约 §10 v0.2）。G1.3 只下发模型，服务端负责求值；面板内求值客户端模式不使用。</summary>
public enum AvSelectTableFilterOperator
{
    /// <summary>字符串包含：Value = 待匹配子串（对左值 <c>ToString()</c> 后比较），大小写不敏感（<c>OrdinalIgnoreCase</c>）；
    /// 左值非字符串时不匹配。与面板 <c>CaseSensitive</c> 属性无关（后者只作用于 L0 本地跨列过滤）。</summary>
    Contains,      // 字符串包含（默认大小写不敏感）
    /// <summary>字符串前缀：Value = 前缀文本（对左值 <c>ToString()</c> 后比较），大小写不敏感（<c>OrdinalIgnoreCase</c>）；
    /// 左值非字符串时不匹配。</summary>
    StartsWith,
    /// <summary>精确等值：左值为字符串时按序数比较（大小写敏感，与 <see cref="AvSelectTableFilterOperator.Contains"/> 不一致）；
    /// 其他类型按 <c>Equals</c> 判等。Value = 目标单值。</summary>
    Equals,        // 精确等值
    /// <summary>不等于：<see cref="AvSelectTableFilterOperator.Equals"/> 的取反（字符串仍为大小写敏感）。</summary>
    NotEquals,
    /// <summary>大于（数值/日期）：Value = 比较边界值；左值需实现 <c>IComparable</c>，否则不匹配。</summary>
    GreaterThan,   // 数值/日期
    /// <summary>大于等于（数值/日期）：Value = 比较边界值；左值需实现 <c>IComparable</c>。</summary>
    GreaterOrEqual,
    /// <summary>小于（数值/日期）：Value = 比较边界值；左值需实现 <c>IComparable</c>。</summary>
    LessThan,
    /// <summary>小于等于（数值/日期）：Value = 比较边界值；左值需实现 <c>IComparable</c>。</summary>
    LessOrEqual,
    /// <summary>闭区间：Value <b>必须</b>是 <see cref="AvSelectTableRangeValue"/>；两端均含（下界 ≤ 左值 ≤ 上界），
    /// 任一端为 <c>null</c> 表示该侧开区间（<c>Lower=null</c> 即"≤ Upper"）。左值需实现 <c>IComparable</c>。</summary>
    Between,       // 区间（值 = 二元组，日期/数值）
    /// <summary>集合命中：Value <b>必须</b>是集合（<c>IEnumerable</c>，如数组或 <c>IReadOnlyList&lt;object&gt;</c>）；
    /// 命中判定 = 集合元素与左值 <c>Equals</c> 相等，或元素与左值的 <c>ToString()</c> 相等。</summary>
    In,            // 多选枚举/集合（值 = 集合）
    /// <summary>为空：左值为 <c>null</c> 时命中；Value 被忽略，可为 <c>null</c> 且不会因此被下发的空值清理丢弃。</summary>
    IsNull,
    /// <summary>不为空：左值非 <c>null</c> 时命中；Value 被忽略，可为 <c>null</c> 且不会因此被下发的空值清理丢弃。</summary>
    IsNotNull,
}

/// <summary>Between 操作符的区间值（G1.5 定稿：取代契约 v0.2 草案"二元组"字面描述）。Lower/Upper 各自可为
/// 数值/日期/可比较类型；null 端 = 开区间（如 Lower=null 表示 ≤ Upper）。</summary>
/// <param name="Lower">区间下界（含）；<c>null</c> = 无下界（等价"左值 ≤ Upper"）。需与左值可比较。</param>
/// <param name="Upper">区间上界（含）；<c>null</c> = 无上界（等价"左值 ≥ Lower"）。需与左值可比较。</param>
public sealed record AvSelectTableRangeValue(object? Lower, object? Upper);

/// <summary>单条条件：字段路径 + 操作符 + 值（G1.5 筛选表单产出；G1.3 随 Query 下发为空组）。</summary>
public sealed class AvSelectTableCondition
{
    /// <summary>条件字段路径，对齐列 <c>Binding</c>（支持一层成员访问，如 <c>"Org.Name"</c>）。必填：空/空白
    /// 在下发前被 <c>EffectiveConditions()</c> 丢弃。</summary>
    public required string Member { get; init; }      // 数据对象属性路径（对齐列 Binding）

    /// <summary>比较操作符，决定 <see cref="Value"/> 的形态（见 <see cref="AvSelectTableFilterOperator"/> 各成员）。</summary>
    public required AvSelectTableFilterOperator Operator { get; init; }

    /// <summary>操作符配套值：<see cref="AvSelectTableFilterOperator.Between"/> = <see cref="AvSelectTableRangeValue"/>；
    /// <see cref="AvSelectTableFilterOperator.In"/> = 集合（<c>IReadOnlyList&lt;object&gt;</c> 等）；
    /// 比较类操作符 = 边界/目标单值；<see cref="AvSelectTableFilterOperator.IsNull"/> /
    /// <see cref="AvSelectTableFilterOperator.IsNotNull"/> 忽略本值（可为 <c>null</c>）。非空值忽略型操作符下本值为
    /// <c>null</c> 或空白字符串时，该条件在下发前被丢弃。</summary>
    public object? Value { get; init; }               // In = IReadOnlyList<object> 集合；Between = AvSelectTableRangeValue
}

/// <summary>单次查询请求（L1 FilterText 与 L2 Conditions 为 AND 语义，§18#10）。</summary>
public sealed class AvSelectTableQuery
{
    /// <summary>L1 关键字（跨列，服务端解析）；null/空 = 无关键字。</summary>
    public string? FilterText { get; init; }

    /// <summary>L2 条件组（AND 语义）。</summary>
    public IReadOnlyList<AvSelectTableCondition> Conditions { get; init; } = [];

    /// <summary>0 基页码。</summary>
    public int PageIndex { get; init; }

    /// <summary>每页行数（默认 50）。</summary>
    public int PageSize { get; init; } = 50;

    /// <summary>可选排序成员（对齐列头排序）。</summary>
    public string? SortMember { get; init; }

    /// <summary>排序方向（<c>true</c> = 升序，<c>false</c> = 降序）。默认 <c>false</c>；仅在
    /// <see cref="SortMember"/> 非空时有意义。面板自身不填本字段（列头排序尚未接入下发），保留给使用方调用
    /// <c>ItemsLoader</c> / 后续接入。</summary>
    public bool SortAscending { get; init; }
}

/// <summary>单次查询结果。</summary>
public sealed class AvSelectTableResult
{
    /// <summary>本页数据项集合。服务端模式下顺序即显示顺序；面板页 0 会先清空已加载集再写入，翻页（append）则追加到尾部。</summary>
    public required IReadOnlyList<object> Items { get; init; }

    /// <summary>服务端总数（"共 N 条"展示 + 判断是否还有下一页）。</summary>
    public int TotalCount { get; init; }
}

/// <summary>LoadFailed 事件参数。</summary>
public sealed class SelectTableLoadFailedEventArgs : EventArgs
{
    /// <summary>
    /// 初始化 <see cref="SelectTableLoadFailedEventArgs"/> 实例。
    /// </summary>
    /// <param name="message">失败原因文本。</param>
    /// <param name="exception">引发失败的异常。</param>
    public SelectTableLoadFailedEventArgs(string message, Exception? exception = null)
    {
        Message = message;
        Exception = exception;
    }

    /// <summary>失败原因文本。面板触发本事件时传入的是原始异常 <see cref="System.Exception.Message"/>（不含前缀），
    /// 同时把 <c>"加载失败：{Message}"</c> 写入 <c>LoadError</c> 显示在错误覆盖层。</summary>
    public string Message { get; }

    /// <summary>引发失败的异常。面板触发本事件时必定非 <c>null</c>（构造参数默认值仅在使用方自行构造参数对象时生效）。</summary>
    public Exception? Exception { get; }
}

/// <summary>LoadCompleted 事件参数（服务端首屏/翻页成功）。</summary>
public sealed class SelectTableLoadCompletedEventArgs : EventArgs
{
    /// <summary>
    /// 初始化 <see cref="SelectTableLoadCompletedEventArgs"/> 实例。
    /// </summary>
    /// <param name="totalCount">服务端总数。</param>
    /// <param name="isAppend">是否为滚动触底追加页。</param>
    public SelectTableLoadCompletedEventArgs(int totalCount, bool isAppend)
    {
        TotalCount = totalCount;
        IsAppend = isAppend;
    }

    /// <summary>服务端总数：用于信息条"共 N 条"与判断是否还有下一页（已加载数 &lt; 本值则滚动触底继续加载）。
    /// 取值来自 <see cref="AvSelectTableResult.TotalCount"/>（面板另有一个同义只读属性 <c>AvSelectTable.TotalCount</c>，
    /// 未成功加载过时为 -1）。</summary>
    public int TotalCount { get; }

    /// <summary>本次加载是否为滚动触底追加页：<c>true</c> = 追加到已加载集尾部；<c>false</c> = 首屏/关键字重查/条件重查，
    /// 已加载集先被清空替换。面板仅在翻页且页码 &gt; 0 时置 <c>true</c>。</summary>
    public bool IsAppend { get; }
}
