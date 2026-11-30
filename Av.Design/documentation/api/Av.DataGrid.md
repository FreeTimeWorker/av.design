# Av.DataGrid

## `Av.DataGrid.AllItemCheckStatusChangedEventArgs`

> 类 · 继承自 `System.EventArgs`

全选/取消全选事件参数

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `IsChecked` | `bool` | get | 本次全选操作后的整体状态：`true` = 已全选、`false` = 已全部取消。 该事件只表达"全选/取消全选"这一次操作，不携带具体行数据。 |


## `Av.DataGrid.DataGrid`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `LastClickedRowIndex` | `int` | get; set | 上一次点击的行索引 |
| `CurrentClickedRowIndex` | `int` | get; set | 当前点击的行索引 |
| `CornerRadius` | `CornerRadius` | get; set | 圆角属性 |
| `ItemsSource` | `IEnumerable` | get; set | 数据源 |
| `Columns` | `ObservableCollection<BaseColumn>` | get; set | 列集合 |
| `Editable` | `bool` | get; set | 是否可编辑，默认 `true`。为 `false` 时不再进入行编辑态：全部单元格按只读呈现 （与列自身的 `IsReadOnly` 叠加生效）。 |
| `IsTextSelectable` | `bool` | get; set | 只读单元格文本是否可选中复制（默认 true）。开启时默认只读单元格改用 `SelectableTextBlock`： 可拖选、可 Ctrl+C 复制；带 `ReadOnlyTemplate` 的列，模板里的纯文本 `TextBlock` 也会被 自动升级为 `SelectableTextBlock`（见 `UpgradeReadOnlyTextSelection`）。 关闭后只读文本一律退回普通 `TextBlock`（无可选能力）。 |
| `RowClickCommand` | `ICommand` | get; set | 行点击命令 |
| `HeaderFontSize` | `double` | get; set | 表头文字字号。默认 `null`（未显式设置），此时依次回退控件自身的 `FontSize`、再回退 14。 注意 getter 返回的是"生效值"而非 `SetValue` 写入的原始值。 |
| `HeaderFontFamily` | `FontFamily` | get; set | 表头文字字体。默认 `null`（未显式设置），此时回退控件自身的 `FontFamily` （非 `FontFamily.Default` 时），再回退 `FontFamily.Default`。 |
| `HeaderFontWeight` | `FontWeight` | get; set | 表头文字字重。默认 `null`（未显式设置），此时回退控件自身的 `FontWeight` （非 `Normal` 时），再回退 `SemiBold`——表头默认比表体更粗。 |
| `HeaderFontStyle` | `FontStyle` | get; set | 表头文字字形（正常/斜体）。默认 `null`（未显式设置），此时回退控件自身的 `FontStyle`（非 `Normal` 时），再回退 `Normal`。 |
| `HeaderForeground` | `IBrush` | get; set | 表头文字画刷。默认 `null`（未显式设置），此时回退控件自身的 `Foreground` （非 null 且非 `Transparent` 时）；仍为 null 则交由主题样式决定最终配色。 |
| `HeaderBackground` | `IBrush` | get; set | 表头背景画刷。默认 `null`（未显式设置），不做任何回退，直接由主题样式（亮/暗主题键） 决定实际底色；显式赋非 null 值即覆盖主题。 |
| `HeaderBorderBrush` | `IBrush` | get; set | 表头边框颜色 |
| `HeaderHorizontalAlignment` | `HorizontalAlignment` | get; set | 表头单元格内容的水平对齐方式。默认 `Center`（表头文字居中，区别于表体）。 |
| `HeaderVerticalAlignment` | `VerticalAlignment` | get; set | 表头单元格内容的垂直对齐方式。默认 `Center`。 |
| `HeaderRowHeight` | `GridLength` | get; set | 表头行高。默认 `40` 像素（`GridLength` 语义，可传 `Auto`/星号）。运行时改值 直接改写表头行的 `RowDefinition.Height` 并实时生效，不重建表头。 |
| `BodyFontSize` | `double` | get; set | 表体区字体大小 |
| `BodyFontFamily` | `FontFamily` | get; set | 表体区字体 |
| `BodyFontWeight` | `FontWeight` | get; set | 表体区字体粗细 |
| `BodyFontStyle` | `FontStyle` | get; set | 表体区字体样式 |
| `BodyForeground` | `IBrush` | get; set | 表体区字体颜色 |
| `BodyBackground` | `IBrush` | get; set | 表体区背景色 |
| `CellBorderBrush` | `IBrush` | get; set | 表体单元格边框画刷。默认 `null`（未显式设置），此时回退控件自身的 `BorderBrush` （非 null 且非 `Transparent` 时）；仍为 null 则交由主题样式决定。 |
| `BodyRowHeight` | `GridLength` | get; set | 表体区行高 |
| `SelectedRowBackground` | `IBrush` | get; set | 选中行的背景颜色 |
| `CurrentEditingRow` | `int` | get; set | 不管单选还是多选，当前编辑的行只会有一个。 当前编辑的行索引 |
| `IsMultiple` | `bool` | get; set | 是否多选，默认单选 |
| `SelectedItems` | `ObservableCollection<object>` | get; set | 选中的行集合，单选时只有一条，多选时多条 |
| `ItemCheckStatusChangedCommand` | `ICommand` | get; set | 行选中状态变化命令 |
| `SelectionColumnWidth` | `GridLength` | get; set | 多选列宽，默认40像素 |
| `AllItemCheckStatusChangedCommand` | `ICommand` | get; set | 全选/取消全选命令 |
| `SortIconBrush` | `IBrush` | get; set | 排序图标颜色（未激活状态） |
| `ActiveSortIconBrush` | `IBrush` | get; set | 激活状态排序图标颜色，为null时使用HeaderForeground |
| `SortIconSize` | `double` | get; set | 排序图标大小 |
| `CanUserReorderColumns` | `bool` | get; set | 是否允许用户拖拽重排列顺序，默认False |

| 事件 | 类型 | 说明 |
|---|---|---|
| `ItemCheckStatusChanged` | `EventHandler<ItemCheckStatusChangedEventArgs>` | 单行勾选状态变化事件（普通 CLR 事件，非路由事件）。触发时机：用户点击多选列勾选框、 单选模式下点击任意单元格选中行（此时只以 `true` 触发）。程序化批量刷新勾选框 （全选/取消全选、脏行镜像同步）期间被抑制，不会逐行回弹；Av.DataGrid.DataGrid.SelectedItems 与数据项 `IsSelected` 属性已同步完成后再触发。MVVM 中可用 Av.DataGrid.DataGrid.ItemCheckStatusChangedCommand 代替。 |
| `AllItemCheckStatusChanged` | `EventHandler<AllItemCheckStatusChangedEventArgs>` | 全选/取消全选事件（普通 CLR 事件）。触发时机：表头全选勾选框切换、或程序化调用 `SetAllChecked(bool)`；`IsChecked` 为 `true` 表示已全选、`false` 表示已全部取消。 MVVM 中可用 Av.DataGrid.DataGrid.AllItemCheckStatusChangedCommand 代替。 |
| `ScrollChanged` | `EventHandler<DataGridScrollChangedEventArgs>` | 滚动中继（内部 ScrollViewer 滚动转发，供 SelectTable 服务端滚动触底加载等外部消费）。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `SetAllChecked(bool isChecked)` | `void` | 批量设置全部数据项的勾选状态（全选/取消全选）。 单次遍历完成 SelectedItems 镜像 + 数据写回 + 行勾选刷新 + 表头同步， 全程抑制逐项 PropertyChanged 反应，只触发一次 AllItemCheckStatusChanged。 表头全选 CheckBox 与外部（工具栏按钮/ViewModel）统一走此入口，避免 n 次重建风暴。 |
| `RefreshHeader()` | `void` | 重新渲染表头。列 Header 等在运行时被外部修改后调用（如 DataContext 就绪后按数据模型补表头）。 |

**依赖属性字段**（35 个，均与同名属性一一对应）：`CornerRadiusProperty`、`ItemsSourceProperty`、`ColumnsProperty`、`EditableProperty`、`IsTextSelectableProperty`、`RowClickCommandProperty`、`HeaderFontSizeProperty`、`HeaderFontFamilyProperty`、`HeaderFontWeightProperty`、`HeaderFontStyleProperty`、`HeaderForegroundProperty`、`HeaderBackgroundProperty`、`HeaderBorderBrushProperty`、`HeaderHorizontalAlignmentProperty`、`HeaderVerticalAlignmentProperty`、`HeaderRowHeightProperty`、`BodyFontSizeProperty`、`BodyFontFamilyProperty`、`BodyFontWeightProperty`、`BodyFontStyleProperty`、`BodyForegroundProperty`、`BodyBackgroundProperty`、`CellBorderBrushProperty`、`BodyRowHeightProperty`、`SelectedRowBackgroundProperty`、`CurrentEditingRowProperty`、`IsMultipleProperty`、`SelectedItemsProperty`、`ItemCheckStatusChangedCommandProperty`、`SelectionColumnWidthProperty`、`AllItemCheckStatusChangedCommandProperty`、`SortIconBrushProperty`、`ActiveSortIconBrushProperty`、`SortIconSizeProperty`、`CanUserReorderColumnsProperty`


## `Av.DataGrid.DataGrid.DataGridScrollChangedEventArgs`

> 类 · 继承自 `System.EventArgs`

滚动中继事件参数（绝对量：OffsetY/ViewportHeight/ExtentHeight）。 Avalonia ScrollChangedEventArgs 只携带增量，触底检测需要绝对量，故由 DataGrid 从内部 ScrollViewer 现取。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OffsetY` | `double` | get | 内部 ScrollViewer 当前的垂直滚动偏移（像素）。 |
| `ViewportHeight` | `double` | get | 内部 ScrollViewer 的可视区高度（像素）。与 Av.DataGrid.DataGrid.DataGridScrollChangedEventArgs.OffsetY、Av.DataGrid.DataGrid.DataGridScrollChangedEventArgs.ExtentHeight 配合即可判断触底：`OffsetY + ViewportHeight >= ExtentHeight`。布局尚未完成时可能为 0。 |
| `ExtentHeight` | `double` | get | 内部 ScrollViewer 的内容总高度（像素，含全部行）。 |


## `Av.DataGrid.ItemCheckStatusChangedEventArgs`

> 类 · 继承自 `System.EventArgs`

行选中状态变化事件参数

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `RowData` | `object` | get | 触发勾选变化的那一行对应的原始数据对象（`ItemsSource` 中的元素本身， 不是行控件或包装类型）。 |
| `IsChecked` | `bool` | get | 该行在本次变化后的勾选状态：`true` = 已选中（已加入 `SelectedItems`）、 `false` = 已取消选中。 |


