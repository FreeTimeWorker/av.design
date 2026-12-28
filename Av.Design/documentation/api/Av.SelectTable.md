# Av.SelectTable

## `Av.SelectTable.AvSelectTable`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvSelectTable 的选择提交出口（v0.8，2026-09-19，契约 §18#13）。 

两种模式各自的提交时机

：

单选 ： 单击行即选中 ——写回外壳（ `SelectSingleItem` ）并收起弹层，与 Select 外壳 "单击即选"语义一致；提交出口同时带上整行数据（含未显示列），使用方不必再从表格里反查。

多选 ：勾选即时写回外壳（Tag/SelectedValues 实时反映），由 Av.SelectTable.AvSelectTable.CommitSelection （建议挂在顶部插槽 `FilterFormContent` 里的「确定」按钮上）提交并收起弹层——这样"带搜索条件的 下拉表格"可以边筛边选，不会被第一次勾选打断。

提交出口

：提交时面板抛 

Av.SelectTable.AvSelectTable.SelectionSubmitted

 并执行 

`SelectionSubmittedCommand`

， 参数 

Av.SelectTable.SelectTableSelectionSubmittedEventArgs

 携带

行对象本身

（含未显示列的全部字段）、 按 

`ValueMember`

 提取的值、以及外壳同口径的显示文本——使用方据此回写表单值（FormItem 的 

`BindingPath`

/

`SelectedValue`

 通道仍然生效）、显示值，或给其它表单项赋值。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `SelectedRows` | `IReadOnlyList<object>` | get | 最近一次提交的行对象快照（单选 0/1 项，多选 N 项）。元素即数据源中的原始对象实例， 因此未在表格里显示的列（隐藏列）同样可读。 |
| `SelectedRow` | `object` | get | 单选便捷读：最近一次提交的行对象；多选提交或从未提交过时为 `null`。 |
| `Host` | `Select` | get | 宿主 Select 外壳（Select.Host 附加属性，随 DropDownContent 挂载注入）。裸面板（无外壳）时为空。 |
| `ItemsSource` | `IEnumerable` | get; set | 表格数据源。 |
| `Columns` | `ObservableCollection<BaseColumn>` | get; set | 列集合。 |
| `AutoGenerateColumns` | `bool` | get; set | 是否在未显式提供列时按数据项公共属性自动生成列。 |
| `IsMultiple` | `bool` | get; set | 面板声明多选；存在宿主外壳时以外壳设置为准。 |
| `SelectionBindingPath` | `string` | get; set | 勾选写回数据对象的属性名，默认 `IsSelected`。 |
| `SelectedRowVisual` | `bool` | get; set | 打开面板时是否定位并高亮当前值所在行（单选）。 |
| `FilterColumns` | `ObservableCollection<string>` | get; set | 客户端过滤参与列白名单；为空时所有非选择列参与过滤。 |
| `FilterMode` | `SelectTableFilterMode` | get; set | 过滤执行方：客户端本地过滤或服务端加载器过滤，默认客户端。 |
| `CaseSensitive` | `bool` | get; set | 客户端过滤是否大小写敏感，默认 `false`。 |
| `DebounceMilliseconds` | `int` | get; set | 服务端模式过滤防抖毫秒数，默认 `250`。 |
| `ItemsLoader` | `Func<AvSelectTableQuery, CancellationToken, Task<AvSelectTableResult>>` | get; set | 服务端查询委托；服务端模式下为空时查询会进入错误态。 |
| `FilterFormContent` | `object` | get; set | 顶部条件筛选表单内容；为 `null` 时不显示表单区。 |
| `Conditions` | `IReadOnlyList<AvSelectTableCondition>` | get; set | 当前生效的条件组（AND 语义）；引用替换时按过滤模式触发重新查询。 |
| `HeaderRowHeight` | `GridLength` | get; set | 透传给内部表格的表头行高，默认 `40` 像素。 |
| `BodyRowHeight` | `GridLength` | get; set | 透传给内部表格的表体行高，默认 `36` 像素。 |
| `EmptyText` | `string` | get; set | 空态文本（无数据或过滤无结果时共用）。 |
| `RowClickCommand` | `ICommand` | get; set | 透传给内部表格的行点击命令。 |
| `ItemCheckStatusChangedCommand` | `ICommand` | get; set | 透传给内部表格的行勾选状态变化命令。 |
| `SelectionSubmittedCommand` | `ICommand` | get; set | 提交选择命令，参数为 Av.SelectTable.SelectTableSelectionSubmittedEventArgs。 |
| `IsLoading` | `bool` | get; set | 加载中（服务端查询在途）。 |
| `LoadError` | `string` | get; set | 最近一次加载错误（null = 无错误）。 |
| `TotalCount` | `int` | get; set | 服务端总数（"共 N 条"）；-1 = 尚未成功加载过。 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `SelectionSubmitted` | `EventHandler<SelectTableSelectionSubmittedEventArgs>` | 提交选择后触发（参数携带行数据/值/显示文本，见 Av.SelectTable.SelectTableSelectionSubmittedEventArgs）。 MVVM 中可用 Av.SelectTable.AvSelectTable.SelectionSubmittedCommand 代替。 |
| `FilterFormSubmitted` | `EventHandler` | 面板内按下回车、且存在顶部插槽筛选表单时触发（`EventArgs` 无参）。 处理器里做与「查询」按钮相同的事：组装条件 → 赋 Av.SelectTable.AvSelectTable.Conditions 或调 Av.SelectTable.AvSelectTable.Query。 无订阅者时面板默认调 Av.SelectTable.AvSelectTable.Query。 |
| `LoadFailed` | `EventHandler<SelectTableLoadFailedEventArgs>` | 加载失败事件（Loader 抛错/返回异常）。 |
| `LoadCompleted` | `EventHandler<SelectTableLoadCompletedEventArgs>` | 加载成功事件（首屏/翻页；IsAppend = 滚动追加页）。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Query()` | `void` | 主动触发查询（给顶部插槽里的「查询」按钮用）： `FilterMode=Server` → 立即按当前关键字 + Av.SelectTable.AvSelectTable.Conditions 重查页 0（取消在途/待发加载， 不受 Av.SelectTable.AvSelectTable.DebounceMilliseconds 影响）；`FilterMode=Client` → 按当前关键字重新本地过滤。 |
| `CommitSelection()` | `bool` | 提交当前选择——主要给多选用（挂在顶部插槽的「确定」按钮上）。   多选   = 已勾选行（允许空集，语义 = 清空选择，由使用方按   `Rows.Count`   判定）， 提交后收起弹层。  单选   = 当前高亮行（打开面板时会定位到外壳当前值，所以"没换行直接确定" 等价于保持原值并收起）；单击行本身已经提交，这里只是"确定"按钮这一出口。  返回   `false`   表示无可提交内容（单选且没有任何高亮行 = 既没点过行、外壳也没有当前值）， 此时不收起弹层，便于使用方在按钮上给出提示。 |
| `ApplyFilter(string filterText)` | `void` | 外壳过滤输入变化：Client = L0 本地跨列过滤（§9.1）；Server = 关键字防抖下发 Loader（L1，§10）。 |
| `OnDropDownOpening()` | `void` | 外壳即将打开：同步多选状态、外壳高度封顶联动、定位并高亮当前值行（SelectedRowVisual）。 |
| `OnDropDownClosed()` | `void` | 外壳关闭后：清除关键字恢复全量、取消服务端在途/待发加载、清除行高亮（下次打开重新定位）。 |

**依赖属性字段**（19 个，均与同名属性一一对应）：`ItemsSourceProperty`、`ColumnsProperty`、`AutoGenerateColumnsProperty`、`IsMultipleProperty`、`SelectionBindingPathProperty`、`SelectedRowVisualProperty`、`FilterColumnsProperty`、`FilterModeProperty`、`CaseSensitiveProperty`、`DebounceMillisecondsProperty`、`ItemsLoaderProperty`、`FilterFormContentProperty`、`ConditionsProperty`、`HeaderRowHeightProperty`、`BodyRowHeightProperty`、`EmptyTextProperty`、`RowClickCommandProperty`、`ItemCheckStatusChangedCommandProperty`、`SelectionSubmittedCommandProperty`


## `Av.SelectTable.AvSelectTableCondition`

> 类

单条条件：字段路径 + 操作符 + 值（G1.5 筛选表单产出；G1.3 随 Query 下发为空组）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Member` | `string` | get; set | 条件字段路径，对齐列 `Binding`（支持一层成员访问，如 `"Org.Name"`）。必填：空/空白 在下发前被 `EffectiveConditions()` 丢弃。 |
| `Operator` | `AvSelectTableFilterOperator` | get; set | 比较操作符，决定 Av.SelectTable.AvSelectTableCondition.Value 的形态（见 Av.SelectTable.AvSelectTableFilterOperator 各成员）。 |
| `Value` | `object` | get; set | 操作符配套值：Av.SelectTable.AvSelectTableFilterOperator.Between = Av.SelectTable.AvSelectTableRangeValue； Av.SelectTable.AvSelectTableFilterOperator.In = 集合（`IReadOnlyList<object>` 等）； 比较类操作符 = 边界/目标单值；Av.SelectTable.AvSelectTableFilterOperator.IsNull / Av.SelectTable.AvSelectTableFilterOperator.IsNotNull 忽略本值（可为 `null`）。非空值忽略型操作符下本值为 `null` 或空白字符串时，该条件在下发前被丢弃。 |


## `Av.SelectTable.AvSelectTableFilterOperator`

> 枚举

查询操作符（L2 筛选表单常用集，契约 §10 v0.2）。G1.3 只下发模型，服务端负责求值；面板内求值客户端模式不使用。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Contains` | 0 | 字符串包含：Value = 待匹配子串（对左值 `ToString()` 后比较），大小写不敏感（`OrdinalIgnoreCase`）； 左值非字符串时不匹配。与面板 `CaseSensitive` 属性无关（后者只作用于 L0 本地跨列过滤）。 |
| `StartsWith` | 1 | 字符串前缀：Value = 前缀文本（对左值 `ToString()` 后比较），大小写不敏感（`OrdinalIgnoreCase`）； 左值非字符串时不匹配。 |
| `Equals` | 2 | 精确等值：左值为字符串时按序数比较（大小写敏感，与 Av.SelectTable.AvSelectTableFilterOperator.Contains 不一致）； 其他类型按 `Equals` 判等。Value = 目标单值。 |
| `NotEquals` | 3 | 不等于：Av.SelectTable.AvSelectTableFilterOperator.Equals 的取反（字符串仍为大小写敏感）。 |
| `GreaterThan` | 4 | 大于（数值/日期）：Value = 比较边界值；左值需实现 `IComparable`，否则不匹配。 |
| `GreaterOrEqual` | 5 | 大于等于（数值/日期）：Value = 比较边界值；左值需实现 `IComparable`。 |
| `LessThan` | 6 | 小于（数值/日期）：Value = 比较边界值；左值需实现 `IComparable`。 |
| `LessOrEqual` | 7 | 小于等于（数值/日期）：Value = 比较边界值；左值需实现 `IComparable`。 |
| `Between` | 8 | 闭区间：Value 必须是 Av.SelectTable.AvSelectTableRangeValue；两端均含（下界 ≤ 左值 ≤ 上界）， 任一端为 `null` 表示该侧开区间（`Lower=null` 即"≤ Upper"）。左值需实现 `IComparable`。 |
| `In` | 9 | 集合命中：Value 必须是集合（`IEnumerable`，如数组或 `IReadOnlyList<object>`）； 命中判定 = 集合元素与左值 `Equals` 相等，或元素与左值的 `ToString()` 相等。 |
| `IsNull` | 10 | 为空：左值为 `null` 时命中；Value 被忽略，可为 `null` 且不会因此被下发的空值清理丢弃。 |
| `IsNotNull` | 11 | 不为空：左值非 `null` 时命中；Value 被忽略，可为 `null` 且不会因此被下发的空值清理丢弃。 |


## `Av.SelectTable.AvSelectTableQuery`

> 类

单次查询请求（L1 FilterText 与 L2 Conditions 为 AND 语义，§18#10）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `FilterText` | `string` | get; set | L1 关键字（跨列，服务端解析）；null/空 = 无关键字。 |
| `Conditions` | `IReadOnlyList<AvSelectTableCondition>` | get; set | L2 条件组（AND 语义）。 |
| `PageIndex` | `int` | get; set | 0 基页码。 |
| `PageSize` | `int` | get; set | 每页行数（默认 50）。 |
| `SortMember` | `string` | get; set | 可选排序成员（对齐列头排序）。 |
| `SortAscending` | `bool` | get; set | 排序方向（`true` = 升序，`false` = 降序）。默认 `false`；仅在 Av.SelectTable.AvSelectTableQuery.SortMember 非空时有意义。面板自身不填本字段（列头排序尚未接入下发），保留给使用方调用 `ItemsLoader` / 后续接入。 |


## `Av.SelectTable.AvSelectTableRangeValue`

> 记录（record）

Between 操作符的区间值（G1.5 定稿：取代契约 v0.2 草案"二元组"字面描述）。Lower/Upper 各自可为 数值/日期/可比较类型；null 端 = 开区间（如 Lower=null 表示 ≤ Upper）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Lower` | `object` | get; set | 区间下界（含）；`null` = 无下界（等价"左值 ≤ Upper"）。需与左值可比较。 |
| `Upper` | `object` | get; set | 区间上界（含）；`null` = 无上界（等价"左值 ≥ Lower"）。需与左值可比较。 |


## `Av.SelectTable.AvSelectTableResult`

> 类

单次查询结果。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Items` | `IReadOnlyList<object>` | get; set | 本页数据项集合。服务端模式下顺序即显示顺序；面板页 0 会先清空已加载集再写入，翻页（append）则追加到尾部。 |
| `TotalCount` | `int` | get; set | 服务端总数（"共 N 条"展示 + 判断是否还有下一页）。 |


## `Av.SelectTable.SelectTableFilterMode`

> 枚举

表格筛选执行方（§9.0 L0/L1/L2 分级落地用）。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Client` | 0 | 客户端本地跨列 Contains（骨架已实现，§9.1）。 |
| `Server` | 1 | 服务端 Loader 执行（G1.3 落地；骨架期选择 Server 仅提示未实现）。 |


## `Av.SelectTable.SelectTableLoadCompletedEventArgs`

> 类 · 继承自 `System.EventArgs`

LoadCompleted 事件参数（服务端首屏/翻页成功）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `TotalCount` | `int` | get | 服务端总数：用于信息条"共 N 条"与判断是否还有下一页（已加载数 < 本值则滚动触底继续加载）。 取值来自 Av.SelectTable.AvSelectTableResult.TotalCount（面板另有一个同义只读属性 `AvSelectTable.TotalCount`， 未成功加载过时为 -1）。 |
| `IsAppend` | `bool` | get | 本次加载是否为滚动触底追加页：`true` = 追加到已加载集尾部；`false` = 首屏/关键字重查/条件重查， 已加载集先被清空替换。面板仅在翻页且页码 > 0 时置 `true`。 |


## `Av.SelectTable.SelectTableLoadFailedEventArgs`

> 类 · 继承自 `System.EventArgs`

LoadFailed 事件参数。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Message` | `string` | get | 失败原因文本。面板触发本事件时传入的是原始异常 System.Exception.Message（不含前缀）， 同时把 `"加载失败：{Message}"` 写入 `LoadError` 显示在错误覆盖层。 |
| `Exception` | `Exception` | get | 引发失败的异常。面板触发本事件时必定非 `null`（构造参数默认值仅在使用方自行构造参数对象时生效）。 |


## `Av.SelectTable.SelectTableSelectionSubmittedEventArgs`

> 类 · 继承自 `System.EventArgs`

选择提交事件参数（Av.SelectTable.AvSelectTable.SelectionSubmitted / `SelectionSubmittedCommand`）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Rows` | `IReadOnlyList<object>` | get | 本次提交的行对象集合（单选 1 项、多选 N 项、多选清空为 0 项）。元素是数据源中的原始对象， 未显示的列（隐藏列）同样可读。 |
| `Row` | `object` | get | 单选便捷读：Av.SelectTable.SelectTableSelectionSubmittedEventArgs.Rows 恰好一项时返回该行对象，否则 `null`。 |
| `IsMultiSelect` | `bool` | get | 是否为多选提交。 |
| `Values` | `IReadOnlyList<object>` | get | 按外壳 `ValueMember` 提取的值集合（未配置 `ValueMember` 时为行对象本身）。 |
| `Value` | `object` | get | 单选便捷读：Av.SelectTable.SelectTableSelectionSubmittedEventArgs.Values 恰好一项时返回该值，否则 `null`。 |
| `DisplayText` | `string` | get | 显示文本（外壳同口径：DisplayFormatter → DisplayMember → ToString()）。单选 = 该行文本； 多选 = 各行文本以「、」连接（无文本行为空）；无行时 `null`。便于直接写进"显示值"表单项。 |


