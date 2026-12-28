# Av.Tree

## `Av.Tree.AllItemCheckStatusChangedEventArgs`

> 类 · 继承自 `System.EventArgs`

全选/取消全选事件参数

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `IsChecked` | `bool` | get | 本次全选操作后的整体状态：`true` = 已全选、`false` = 已清空全部选择。 该事件只表达"全选/取消全选"这一次操作，不携带具体节点数据。 |


## `Av.Tree.ConstrainedSelectionType`

> 枚举

限制选择类型（仅在Constrained模式下生效）

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `MaxCount` | 0 | 限制最大选择数量 |
| `LeafNodesOnly` | 1 | 只能选择叶子节点 |
| `SpecificLevel` | 2 | 只能选择特定层级的节点 |


## `Av.Tree.ItemCheckStatusChangedEventArgs`

> 类 · 继承自 `System.EventArgs`

行选中状态变化事件参数

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `RowData` | `object` | get | 触发勾选变化的那一节点对应的原始数据对象（`ItemsSource` 中的元素本身， 不是 Av.Tree.TreeNode 包装对象）。 |
| `IsChecked` | `bool` | get | 该节点在本次变化后的勾选状态：`true` = 已选中、`false` = 已取消选中。 级联模式下该值为用户操作的目标状态（父/子节点会被同步联动，联动本身不再逐个发事件）。 |


## `Av.Tree.Tree`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

Tree组件的选择逻辑处理部分

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `LastClickedRowIndex` | `int` | get; set | 上一次点击的行索引 |
| `CurrentClickedRowIndex` | `int` | get; set | 当前点击的行索引 |
| `ItemsSource` | `IEnumerable` | get; set | 树形数据源，元素通常为带主键/父键字段的扁平数据对象。 |
| `Columns` | `ObservableCollection<BaseColumn>` | get; set | 列集合，定义树形表格的列及其绑定、宽度等配置。 |
| `Editable` | `bool` | get; set | 是否可编辑，默认 `true`。为 `false` 时不再进入行编辑态：全部单元格按只读呈现 （与列自身的 `IsReadOnly` 叠加生效）。 |
| `RowClickCommand` | `ICommand` | get; set | 行点击命令，参数为被点击行对应的原始数据对象。 |
| `IdField` | `string` | get; set | 主键字段名，默认 `Id`。 |
| `ParentIdField` | `string` | get; set | 父节点 ID 字段名，默认 `ParentId`。 |
| `ExpandAll` | `bool` | get; set | 是否默认展开全部节点，默认 `true`。 |
| `IndentWidth` | `double` | get; set | 每一层级的缩进像素宽度，默认 `10`。 |
| `TreeCellBinding` | `string` | get; set | 显示树形结构的列绑定字段名；为空时自动选择第一个非选择列。 |
| `TreeIconSize` | `double` | get; set | 树形展开/折叠图标大小，默认 `16`。 |
| `TreeIconSpacingLeft` | `double` | get; set | 展开/折叠图标左间距，默认 `4`。 |
| `TreeIconSpacingRight` | `double` | get; set | 展开/折叠图标右间距，默认 `8`。 |
| `TreeIconBrush` | `IBrush` | get; set | 树形展开/折叠图标颜色。 |
| `TreeIconHoverBrush` | `IBrush` | get; set | 树形展开/折叠图标悬停颜色。 |
| `RenderHeader` | `bool` | get; set | 是否渲染表头，默认 `true`。 |
| `HeaderFontSize` | `double` | get; set | 表头文字字号。默认 `null`（未显式设置），此时依次回退控件自身的 `FontSize`、再回退 14。 注意 getter 返回的是"生效值"而非 `SetValue` 写入的原始值。 |
| `HeaderFontFamily` | `FontFamily` | get; set | 表头文字字体。默认 `null`（未显式设置），此时回退控件自身的 `FontFamily` （非 `FontFamily.Default` 时），再回退 `FontFamily.Default`。 |
| `HeaderFontWeight` | `FontWeight` | get; set | 表头文字字重。默认 `null`（未显式设置），此时回退控件自身的 `FontWeight` （非 `Normal` 时），再回退 `SemiBold`——表头默认比表体更粗。 |
| `HeaderFontStyle` | `FontStyle` | get; set | 表头文字字形（正常/斜体）。默认 `null`（未显式设置），此时回退控件自身的 `FontStyle`（非 `Normal` 时），再回退 `Normal`。 |
| `HeaderForeground` | `IBrush` | get; set | 表头文字画刷。默认 `null`（未显式设置），此时回退控件自身的 `Foreground` （非 null 且非 `Transparent` 时）；仍为 null 则交由主题样式决定最终配色。 |
| `HeaderBackground` | `IBrush` | get; set | 表头背景画刷。默认 `null`（未显式设置），不做任何回退，直接由主题样式（亮/暗主题键） 决定实际底色；显式赋非 null 值即覆盖主题。 |
| `HeaderBorderBrush` | `IBrush` | get; set | 表头边框颜色 |
| `HeaderHorizontalAlignment` | `HorizontalAlignment` | get; set | 表头单元格内容的水平对齐方式。默认 `Center`（表头文字居中，区别于树体）。 |
| `HeaderVerticalAlignment` | `VerticalAlignment` | get; set | 表头单元格内容的垂直对齐方式。默认 `Center`。 |
| `HeaderRowHeight` | `GridLength` | get; set | 表头行高。默认 `40` 像素（`GridLength` 语义，可传 `Auto`/星号）。运行时改值 直接改写表头行的 `RowDefinition.Height` 并实时生效，不重建表头。 |
| `BodyFontSize` | `double` | get; set | 表体区字体大小 |
| `BodyFontFamily` | `FontFamily` | get; set | 表体区字体 |
| `BodyFontWeight` | `FontWeight` | get; set | 表体区字体粗细 |
| `BodyFontStyle` | `FontStyle` | get; set | 表体区字体样式 |
| `BodyForeground` | `IBrush` | get; set | 表体区字体颜色 |
| `NodeDisabledForeground` | `IBrush` | get; set | 禁用节点的行文字画刷（默认 null = 回退 BodyForeground）。见 Av.Tree.Tree.NodeDisabledForegroundProperty。 |
| `BodyBackground` | `IBrush` | get; set | 表体区背景色 |
| `CellBorderBrush` | `IBrush` | get; set | 树体单元格边框画刷。默认 `null`（未显式设置），此时回退控件自身的 `BorderBrush` （非 null 且非 `Transparent` 时）；仍为 null 则交由主题样式决定。 |
| `BodyRowHeight` | `GridLength` | get; set | 表体区行高 |
| `SelectionMode` | `TreeSelectionMode` | get; set | 树形选择模式 |
| `ConstrainedSelectionType` | `ConstrainedSelectionType` | get; set | 限制选择类型（仅在Constrained模式下生效） |
| `MaxSelectionCount` | `int` | get; set | 最大选择数量（仅在Constrained模式下的MaxCount类型生效） |
| `SelectableSpecificLevel` | `int` | get; set | 指定层级（仅在Constrained模式下的SpecificLevel类型生效） |
| `IsSelectableMember` | `string` | get; set | 节点可选性的数据成员名（数据对象上的布尔属性；`false` = 节点禁用）。见 Av.Tree.Tree.IsSelectableMemberProperty。 |
| `SelectablePredicate` | `Func<object, bool>` | get; set | 节点可选性谓词（返回 `false` = 节点禁用）。见 Av.Tree.Tree.SelectablePredicateProperty。 |
| `SelectedRowBackground` | `IBrush` | get; set | 选中行的背景颜色 |
| `CurrentEditingRow` | `int` | get; set | 不管单选还是多选，当前编辑的行只会有一个。 当前编辑的行索引 |
| `IsMultiple` | `bool` | get; set | 是否多选，默认单选 |
| `SelectedItems` | `ObservableCollection<object>` | get; set | 选中的行集合，单选时只有一条，多选时多条 |
| `ItemCheckStatusChangedCommand` | `ICommand` | get; set | 行选中状态变化命令 |
| `SelectionColumnWidth` | `GridLength` | get; set | 多选列宽，默认32像素 |
| `AllItemCheckStatusChangedCommand` | `ICommand` | get; set | 全选/取消全选命令 |
| `SortIconBrush` | `IBrush` | get; set | 排序图标颜色（未激活状态） |
| `ActiveSortIconBrush` | `IBrush` | get; set | 激活状态排序图标颜色，为null时使用HeaderForeground |
| `SortIconSize` | `double` | get; set | 排序图标大小 |
| `CanUserReorderColumns` | `bool` | get; set | 是否允许用户拖拽重排列顺序，默认 `false`。 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `ItemCheckStatusChanged` | `EventHandler<ItemCheckStatusChangedEventArgs>` | 单个节点勾选状态变化事件（普通 CLR 事件，非路由事件）。触发时机：用户点击多选列勾选框、 单选模式下点击行（此时只以 `true` 触发）、以及程序化调用 `SelectNode`/`SelectDataItem`。 被选择约束（Av.Tree.Tree.SelectionMode / Av.Tree.Tree.ConstrainedSelectionType）拦截的勾选不会触发本事件 （勾选框路径会把勾选状态回滚为原值，不产生级联）。MVVM 中可用 Av.Tree.Tree.ItemCheckStatusChangedCommand 代替。 |
| `AllItemCheckStatusChanged` | `EventHandler<AllItemCheckStatusChangedEventArgs>` | 全选/取消全选事件（普通 CLR 事件）。仅在表头全选勾选框切换时触发：`IsChecked` 为 `true` 表示已全选（`InternalSelectAll`），`false` 表示已清空全部选择 （`ClearAllSelection`）；程序化改选择集合不会触发本事件。 MVVM 中可用 Av.Tree.Tree.AllItemCheckStatusChangedCommand 代替。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `HandleNodeSelectionChanged(TreeNode node, bool isSelected)` | `void` | 处理节点选择状态变化 |
| `CanSelectNode(TreeNode node)` | `bool` | 检查节点是否可以选择 |
| `IsNodeSelectable(TreeNode node)` | `bool` | 节点是否可选（**结构级 + 数据级**判定，不含随选择数量变化的状态约束）： 数据级 = Av.Tree.Tree.IsSelectableMember 字段为 false 或 Av.Tree.Tree.SelectablePredicate 返回 false； 结构级 = Constrained 模式下 Av.Tree.ConstrainedSelectionType.LeafNodesOnly（非叶不可选）与 Av.Tree.ConstrainedSelectionType.SpecificLevel（非目标层级不可选）。 Av.Tree.ConstrainedSelectionType.MaxCount 属状态约束（随已选数量变化），不在此判定。   用途：勾选框可用性、禁用行文字置灰、点击拦截、全选/级联的参与域判定。 与   Av.Tree.Tree.CanSelectNode(Av.Tree.TreeNode)   的区别：本方法不含"已选中可取消"与 MaxCount 计数放行。 |
| `SelectNode(TreeNode node, bool isSelected)` | `void` | 程序化选择节点 |
| `SelectDataItem(object dataItem, bool isSelected)` | `void` | 程序化选择数据项 |
| `ClearAllSelection()` | `void` | 清空所有选择 |
| `ToggleNodeExpansion(TreeNode node)` | `void` | 切换节点展开/折叠状态 |

**依赖属性字段**（51 个，均与同名属性一一对应）：`ItemsSourceProperty`、`ColumnsProperty`、`EditableProperty`、`RowClickCommandProperty`、`IdFieldProperty`、`ParentIdFieldProperty`、`ExpandAllProperty`、`IndentWidthProperty`、`TreeCellBindingProperty`、`TreeIconSizeProperty`、`TreeIconSpacingLeftProperty`、`TreeIconSpacingRightProperty`、`TreeIconBrushProperty`、`TreeIconHoverBrushProperty`、`RenderHeaderProperty`、`HeaderFontSizeProperty`、`HeaderFontFamilyProperty`、`HeaderFontWeightProperty`、`HeaderFontStyleProperty`、`HeaderForegroundProperty`、`HeaderBackgroundProperty`、`HeaderBorderBrushProperty`、`HeaderHorizontalAlignmentProperty`、`HeaderVerticalAlignmentProperty`、`HeaderRowHeightProperty`、`BodyFontSizeProperty`、`BodyFontFamilyProperty`、`BodyFontWeightProperty`、`BodyFontStyleProperty`、`BodyForegroundProperty`、`NodeDisabledForegroundProperty`、`BodyBackgroundProperty`、`CellBorderBrushProperty`、`BodyRowHeightProperty`、`SelectionModeProperty`、`ConstrainedSelectionTypeProperty`、`MaxSelectionCountProperty`、`SelectableSpecificLevelProperty`、`IsSelectableMemberProperty`、`SelectablePredicateProperty`、`SelectedRowBackgroundProperty`、`CurrentEditingRowProperty`、`IsMultipleProperty`、`SelectedItemsProperty`、`ItemCheckStatusChangedCommandProperty`、`SelectionColumnWidthProperty`、`AllItemCheckStatusChangedCommandProperty`、`SortIconBrushProperty`、`ActiveSortIconBrushProperty`、`SortIconSizeProperty`、`CanUserReorderColumnsProperty`


## `Av.Tree.TreeHelper`

> 类 · 静态类

Tree 控件的样式辅助类

| 方法 | 返回 | 说明 |
|---|---|---|
| `ApplyDefaultStyle(Tree tree)` | `void` | 应用默认样式 |
| `ApplyCompactStyle(Tree tree)` | `void` | 应用紧凑样式 |
| `ApplySpacedStyle(Tree tree)` | `void` | 应用宽松样式 |
| `ApplyLargeStyle(Tree tree)` | `void` | 应用大字体样式 |
| `ApplyCustomColorTheme(Tree tree, IBrush headerBackground, IBrush bodyBackground, IBrush selectedRowBackground, IBrush foreground)` | `void` | 应用自定义颜色主题 |
| `ConfigureIndependentSelection(Tree tree, bool isMultiple)` | `void` | 配置树形选择模式 - 独立选择 |
| `ConfigureCascadingSelection(Tree tree, bool isMultiple)` | `void` | 配置树形选择模式 - 级联选择 |
| `ConfigureMaxCountConstraint(Tree tree, int maxCount)` | `void` | 配置树形选择模式 - 限制选择（最大数量） |
| `ConfigureLeafNodesOnlyConstraint(Tree tree)` | `void` | 配置树形选择模式 - 仅叶子节点 |
| `ConfigureSpecificLevelConstraint(Tree tree, int level)` | `void` | 配置树形选择模式 - 特定层级 |
| `ConfigureSingleSelection(Tree tree)` | `void` | 配置单选模式 |
| `ApplyDarkTheme(Tree tree)` | `void` | 应用深色主题样式 |
| `ApplyLightTheme(Tree tree)` | `void` | 应用浅色主题样式 |
| `ResetToDefaultStyle(Tree tree)` | `void` | 重置样式到默认值 |


## `Av.Tree.TreeNode`

> 类

树节点包装类，用于包装原始数据并添加树形结构相关属性

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Data` | `object` | get; set | 原始数据对象 |
| `Id` | `object` | get; set | 节点ID |
| `ParentId` | `object` | get; set | 父节点ID |
| `Parent` | `TreeNode` | get; set | 父节点引用 |
| `Children` | `ObservableCollection<TreeNode>` | get | 子节点集合 |
| `Level` | `int` | get; set | 节点层级（从0开始） |
| `IsExpanded` | `bool` | get; set | 是否展开 |
| `IsVisible` | `bool` | get; set | 是否可见（受父节点展开状态影响） |
| `IsSelected` | `bool` | get; set | 是否被选中 |
| `HasChildren` | `bool` | get | 是否有子节点 |
| `IsLeaf` | `bool` | get | 是否为叶子节点（没有子节点） |
| `IsRoot` | `bool` | get | 是否为根节点 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `PropertyChanged` | `PropertyChangedEventHandler` | 节点属性变化通知（System.ComponentModel.INotifyPropertyChanged 实现）。只在 Av.Tree.TreeNode.IsExpanded、Av.Tree.TreeNode.IsVisible、Av.Tree.TreeNode.IsSelected 三个属性真正变化时触发， 属性名即对应的属性名；Av.Tree.TreeNode.Children 集合内容变化、以及 Av.Tree.TreeNode.Data、Av.Tree.TreeNode.Id、 Av.Tree.TreeNode.ParentId、Av.Tree.TreeNode.Parent、Av.Tree.TreeNode.Level 等普通自动属性赋值均不触发。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `ToggleExpanded()` | `void` | 切换展开/折叠状态 |
| `ExpandAll()` | `void` | 展开所有子节点 |
| `CollapseAll()` | `void` | 折叠所有子节点 |
| `GetVisibleDescendants()` | `List<TreeNode>` | 获取所有可见的后代节点（平铺列表） |
| `GetPath()` | `List<TreeNode>` | 获取节点路径（从根节点到当前节点的路径） |


## `Av.Tree.TreeSelectionMode`

> 枚举

树形选择模式

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Independent` | 0 | 独立选择模式 - 每个节点的选择状态完全独立 |
| `Cascading` | 1 | 级联选择模式 - 父子节点选择状态相互关联 |
| `Constrained` | 2 | 限制选择模式 - 对选择数量或范围有限制 |


