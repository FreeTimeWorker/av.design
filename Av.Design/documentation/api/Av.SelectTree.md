# Av.SelectTree

## `Av.SelectTree.AvSelectTree`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvSelectTree = Select(外壳 DropDownContent 让位) + Av.Tree(虚拟化) 的下拉树选择面板（G2.2 骨架 + G2.3 检索）。 规格：Document/Av.SelectTree.md——与 AvSelectTable 同契约：面板只做"展示 + 上报 + 检索保树"， 选中状态机/值映射/回显/弹层开关归 Select 外壳（Select.Host 附加属性注入，调 SelectSingleItem/ToggleItemSelection）。 v0.1 能力：数据/列/视觉直通 Av.Tree（扁平 Id/ParentId 建树）；L0 单列直筛（外壳输入 → ApplyFilter）—— 默认检索规则 = 原文/全拼/简拼/附带列（TinyPinyin，可注入 IAvSelectTreeSearchProvider 覆盖，§3.3）； 命中保树（HITS ∪ 祖先闭包 = VISIBLE 整树重建，§4/§18#2）；清空关键字还原全量 + 按 ExpandAll 还原（§18#4）； 选择桥接：单选点行收起回显；多选勾选列与行点击同效 toggle（§18#3）；开面板多选按外壳 SelectedItems 复勾。 诚实边界（v0.1）：Tree 无半选态表达 → 级联"半选父上报外壳 Tag"（§18#7）未实现（§15#6 记录）； 单选打开不定位高亮当前值行（Tree 平铺序/展开态外部不可见，需镜像展开态，后续评估）； 面板键盘导航/滚动定位未做（Tree 无内建，§11 待评估）；懒加载树检索非目标（§15#1）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Host` | `Select` | get | 宿主 Select 外壳（Select.Host 附加属性，随 DropDownContent 挂载注入）。裸面板（无外壳）时为空。 |
| `ItemsSource` | `IEnumerable` | get; set | 扁平树数据源（按 Av.SelectTree.AvSelectTree.IdField 与 Av.SelectTree.AvSelectTree.ParentIdField 建树）。 |
| `IdField` | `string` | get; set | 节点主键字段名，默认 `Id`。 |
| `ParentIdField` | `string` | get; set | 父节点键字段名，默认 `ParentId`。 |
| `Columns` | `ObservableCollection<BaseColumn>` | get; set | 列集合；多选时需为每个面板提供独立实例，避免勾选列互相污染。 |
| `TreeCellBinding` | `string` | get; set | 树形缩进列的列绑定名；为 `null` 时使用首个非勾选列。 |
| `ExpandAll` | `bool` | get; set | 初始/清空检索后是否全展开，默认 `true`。 |
| `IsMultiple` | `bool` | get; set | 是否多选；存在宿主外壳时以外壳的 IsMultiSelect 为准。 |
| `SelectionMode` | `TreeSelectionMode` | get; set | 树选择模式：独立、级联或受限。 |
| `ConstrainedSelectionType` | `ConstrainedSelectionType` | get; set | 受限模式下的限制类型：最大数量、仅叶节点或指定层级。 |
| `MaxSelectionCount` | `int` | get; set | 最大选择数量，默认 System.Int32.MaxValue（不限）。 |
| `SelectableSpecificLevel` | `int` | get; set | 指定可选层级（0 为根层），仅在受限模式的指定层级类型下生效。 |
| `IsSelectableMember` | `string` | get; set | 节点可选性的数据成员名；取值为 `false` 时该节点禁用。 |
| `SelectablePredicate` | `Func<object, bool>` | get; set | 节点可选性谓词；返回 `false` 时该节点禁用。 |
| `SelectionBindingPath` | `string` | get; set | 勾选写回数据属性名（契约占位，默认 `IsSelected`）。 |
| `SearchColumns` | `ObservableCollection<string>` | get; set | 参与检索的列白名单；为空时使用默认检索列集合。 |
| `AttachedSearchMembers` | `ObservableCollection<string>` | get; set | 附带检索数据列（参与匹配但不显示）。 |
| `SearchProvider` | `IAvSelectTreeSearchProvider` | get; set | 个性化检索服务；为 `null` 时使用默认检索实现。 |
| `AutoExpandOnFilter` | `bool` | get; set | 筛选时是否自动展开命中路径，默认 `true`。 |
| `HeaderRowHeight` | `GridLength` | get; set | 表头行高，默认 `40` 像素。 |
| `BodyRowHeight` | `GridLength` | get; set | 表体行高，默认 `36` 像素。 |
| `ShowHeader` | `bool?` | get; set | 是否显示树表头；为 `null` 时按可见列数自动判定，显式布尔值覆盖自动判定。 |
| `EmptyText` | `string` | get; set | 空态文案（无数据或检索无命中时显示）。 |
| `RowClickCommand` | `ICommand` | get; set | 行点击命令，参数与底层树的点击参数一致。 |
| `ItemCheckStatusChangedCommand` | `ICommand` | get; set | 行选中状态变化命令，参数为行数据对象。 |
| `AllItemCheckStatusChangedCommand` | `ICommand` | get; set | 全选/取消全选命令，参数为布尔值。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `ApplyFilter(string filterText)` | `void` | 外壳过滤输入变化（外壳 IsFilterEnabled 时）：null/空白 = 清除过滤还原全量（§18#4）。 |
| `OnDropDownOpening()` | `void` | 外壳即将打开：重推数据（打开即还原全量，对齐 SelectTable 契约）+ 复勾外壳已选（多选）。 |
| `OnDropDownClosed()` | `void` | 外壳关闭后：清除关键字恢复全量（下次打开为全量 + 展开语义）。 |

**依赖属性字段**（25 个，均与同名属性一一对应）：`ItemsSourceProperty`、`IdFieldProperty`、`ParentIdFieldProperty`、`ColumnsProperty`、`TreeCellBindingProperty`、`ExpandAllProperty`、`IsMultipleProperty`、`SelectionModeProperty`、`ConstrainedSelectionTypeProperty`、`MaxSelectionCountProperty`、`SelectableSpecificLevelProperty`、`IsSelectableMemberProperty`、`SelectablePredicateProperty`、`SelectionBindingPathProperty`、`SearchColumnsProperty`、`AttachedSearchMembersProperty`、`SearchProviderProperty`、`AutoExpandOnFilterProperty`、`HeaderRowHeightProperty`、`BodyRowHeightProperty`、`ShowHeaderProperty`、`EmptyTextProperty`、`RowClickCommandProperty`、`ItemCheckStatusChangedCommandProperty`、`AllItemCheckStatusChangedCommandProperty`


## `Av.SelectTree.Search.AvDefaultSelectTreeSearchProvider`

> 类

SelectTree 默认检索服务（契约 §3.2/§3.3 默认规则，G2.3）： 按参与成员路径（默认 = 树内容列 + 附带列）对每个数据对象派生 原文 / 全拼串 / 简拼串， 命中 = 任一检索串 Contains(关键字)（OrdinalIgnoreCase）。 全拼/简拼派生逐字走 TinyPinyin（默认读音、无多音字消歧，§15#2 诚实边界）；非中文文本不派生拼音。 派生结果按数据对象缓存——实例生命周期 = 一次数据快照（面板在 ItemsSource/参与列变化时重建实例）。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Derive(object data)` | `IReadOnlyList<string>` |  |
| `IsMatch(object data, string keyword)` | `bool` |  |


## `Av.SelectTree.Search.IAvSelectTreeSearchProvider`

> 接口

可替换的树检索服务（契约 Document/Av.SelectTree.md §3.3，§18#5 定稿 = 派生+匹配双接口）。 派生与匹配由面板默认实现（AvDefaultSelectTreeSearchProvider：原文/全拼/简拼 + 附带数据列， 子串 Contains 不区分大小写）；使用方注入本接口即可覆盖默认规则， 例如"附带列精确 + 名称列拼音包含"、"仅某些列参与"等个性化筛选。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Derive(object data)` | `IReadOnlyList<string>` | 派生单数据对象的检索串集合（默认：参与列原文 / 全拼串 / 简拼串，见 §3.2）。 |
| `IsMatch(object data, string keyword)` | `bool` | 判断命中（默认：检索串任一包含关键字，IgnoreCase）。 |


