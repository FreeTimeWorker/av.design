# Av.Columns

## `Av.Columns.BaseColumn`

> 类

列系统基类：`Av.DataGrid` 与 `Av.Tree` 的列定义都派生自它。 具体列类型为 Av.Columns.Column（数据列）与 Av.Columns.SelectionColumn（复选框选择列）。

**备注**

排序是"组件只提供 UI"的设计：Av.Columns.BaseColumn.IsSortable / Av.Columns.BaseColumn.SortDirection / Av.Columns.BaseColumn.SortCommand 由列自身承载状态与命令，**实际排序逻辑由使用方在命令里完成**（组件不会自动排序数据源）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Header` | `string` | get; set | 列头文本。 |
| `IsReadOnly` | `bool` | get; set | 该列是否只读（编辑态下仍用 Av.Columns.BaseColumn.ReadOnlyTemplate 呈现）。 |
| `ReadOnlyTemplate` | `IDataTemplate` | get; set | 非编辑态单元格模板。为 `null` 时由宿主按列类型给出默认呈现。 |
| `EditTemplate` | `IDataTemplate` | get; set | 编辑态单元格模板。为 `null` 时由宿主按列类型给出默认编辑器。 |
| `Width` | `GridLength?` | get; set | 列宽。默认 `1*`（等分剩余宽度）；拖动调整后以 Av.Columns.BaseColumn.ActualWidth 为准。 |
| `MinWidth` | `double?` | get; set | 最小宽度，用于拖动限制 |
| `HorizontalAlignment` | `HorizontalAlignment` | get; set | 单元格内容的水平对齐。默认左对齐。 |
| `VerticalAlignment` | `VerticalAlignment` | get; set | 单元格内容的垂直对齐。默认垂直居中。 |
| `IsSortable` | `bool` | get; set | 是否支持排序 |
| `SortDirection` | `SortDirection?` | get; set | 当前排序方向 |
| `SortCommand` | `ICommand` | get; set | 排序命令（可选，外部可绑定） |
| `Extends` | `ObservableCollection<ColumnHeaderExtend>` | get | 列头扩展内容集合（8 个位置各可放内容，见 Av.Columns.ColumnHeaderExtendPosition）。 标了 Avalonia.Metadata.ContentAttribute，故在 XAML 中可直接作为该列的子元素书写。 |
| `ActualWidth` | `double?` | get; set | 拖动后的实际宽度，优先于 Av.Columns.BaseColumn.Width。 |
| `DisplayIndex` | `int` | get; set | 列显示索引，用于排序。默认 -1 表示按 Columns 集合顺序。 |
| `CanUserReorder` | `bool` | get; set | 是否允许用户拖拽重排此列。默认 true，子类可覆盖。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `GetEditTemplate()` | `IDataTemplate` | 取当前生效的编辑态模板（虚方法，子类可覆盖以按数据/状态动态给出模板）。 |
| `GetReadOnlyTemplate()` | `IDataTemplate` | 取当前生效的非编辑态模板（虚方法，子类可覆盖）。 |


## `Av.Columns.Column`

> 类 · 继承自 `Av.Columns.BaseColumn`

数据列：按 Av.Columns.Column.Binding 绑定行对象的某个属性。

**示例**

```
            <av:Column Header="姓名" Binding="Name" Width="160" />
            <av:Column Header="状态" Binding="Status" IsSortable="True" SortCommand="{Binding SortCommand}">
                <av:ColumnHeaderExtend Position="Right"><av:AvButton Content="筛选" Size="XS" /></av:ColumnHeaderExtend>
            </av:Column>
            
```

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Binding` | `string` | get; set | 行对象上的绑定路径（如 `Name`、`Detail.City`）。 |


## `Av.Columns.ColumnHeaderExtend`

> 类

列头扩展内容：在列头的指定槽位放任意控件（筛选入口、菜单按钮、排序自定义图标等）。 通过 Av.Columns.BaseColumn.Extends 集合挂到列上。

**示例**

```
            <av:Column Header="金额" Binding="Amount">
                <av:ColumnHeaderExtend Position="Right">
                    <av:AvButton Content="筛选" Size="XS" Variant="Text" />
                </av:ColumnHeaderExtend>
            </av:Column>
            
```

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Content` | `Control` | get; set | 放置的内容控件（标 Avalonia.Metadata.ContentAttribute，XAML 中可直接作为子元素书写）。 |
| `Position` | `ColumnHeaderExtendPosition` | get; set | 放置槽位。默认 Av.Columns.ColumnHeaderExtendPosition.Right。 |


## `Av.Columns.ColumnHeaderExtendPosition`

> 枚举

列头扩展内容的放置位置（四边 + 四角，共 8 个槽位）。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Left` | 0 | 左侧。 |
| `Right` | 1 | 右侧（默认，常用于筛选/菜单按钮）。 |
| `Top` | 2 | 上方。 |
| `Bottom` | 3 | 下方。 |
| `LeftTop` | 4 | 左上角。 |
| `RightTop` | 5 | 右上角。 |
| `LeftBottom` | 6 | 左下角。 |
| `RightBottom` | 7 | 右下角。 |


## `Av.Columns.SelectionColumn`

> 类 · 继承自 `Av.Columns.BaseColumn`

可选择列：在行首放一个复选框，多选场景使用（通常配合 `AvDataGrid` 的多选）。

**备注**

默认居中呈现，且 Av.Columns.SelectionColumn.CanUserReorder 固定为 `false`（选择列不参与拖拽重排）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `BindingPath` | `string` | get; set | 行对象上表示选中状态的绑定路径。默认 `"IsSelected"`。 |
| `HorizontalAlignment` | `HorizontalAlignment` | get; set | 单元格内容的水平对齐。固定默认居中对齐。 |
| `CanUserReorder` | `bool` | get; set | 是否允许用户拖拽重排此列。选择列固定为 `false`。 |


## `Av.Columns.SortCommandParameter`

> 类

排序命令的参数：点击列头触发 Av.Columns.BaseColumn.SortCommand 时传入， 携带被点击的列与请求的排序方向，由使用方的命令实现真正的排序。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Column` | `BaseColumn` | get; set | 被点击的列。 |
| `Direction` | `SortDirection` | get; set | 本次点击请求的排序方向（组件已按点击次数在升/降序间切换）。 |


## `Av.Columns.SortDirection`

> 枚举

排序方向。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Ascending` | 0 | 升序。 |
| `Descending` | 1 | 降序。 |


