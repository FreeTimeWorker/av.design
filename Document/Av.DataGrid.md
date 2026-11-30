# Av.DataGrid 组件文档

## 1. 概述

`DataGrid` 是一个功能丰富的数据表格组件，继承自 `TemplatedControl`，位于 `Av.DataGrid` 命名空间，包含于 `Av.DataGrid` 程序集中。该组件提供动态行渲染、可拖拽列宽调整、列排序、单选/多选、行内编辑以及丰富的自定义能力。

### 核心特性

- **动态行渲染**：基于数据源动态生成行和单元格，不依赖 ItemsPanel
- **固定表头**：表头在垂直滚动时保持固定，水平滚动与表体同步
- **SharedSizeScope 列对齐**：表头与表体列宽精确对齐
- **列拖拽缩放**：每列右侧 6px 拖拽手柄，支持调整列宽
- **行内编辑**：通过 `CurrentEditingRow` 控制当前编辑行
- **单选/多选**：通过 `IsMultiple` 切换选择模式
- **列排序**：在列头显示升降序按钮，排序逻辑由外部命令处理
- **列头扩展**：支持在列头的 8 个位置叠加自定义控件
- **主题支持**：所有样式通过 `DynamicResource` 实现，支持主题切换

---

## 2. 属性列表

### 2.1 数据绑定

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `ItemsSource` | `IEnumerable?` | `null` | 数据源，支持任何实现了 `IEnumerable` 的集合 |
| `Columns` | `ObservableCollection<BaseColumn>?` | `null`（自动初始化） | 列定义集合，未设置时自动创建空集合 |

### 2.2 表头样式

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `HeaderFontSize` | `double?` | 继承控件 `FontSize`，否则 14 | 表头文字大小，优先级：显式设置 > 控件 FontSize > 14 |
| `HeaderFontFamily` | `FontFamily?` | 继承控件 `FontFamily`，否则默认字体 | 表头字体族 |
| `HeaderFontWeight` | `FontWeight?` | `SemiBold` | 表头字体粗细，优先级：显式设置 > 控件 FontWeight > SemiBold |
| `HeaderFontStyle` | `FontStyle?` | `Normal` | 表头字体样式（正常/斜体） |
| `HeaderForeground` | `IBrush?` | 继承控件 `Foreground` | 表头文字颜色 |
| `HeaderBackground` | `IBrush?` | 主题资源 | 表头背景色 |
| `HeaderBorderBrush` | `IBrush?` | 继承控件 `BorderBrush` | 表头边框颜色 |
| `HeaderHorizontalAlignment` | `HorizontalAlignment` | `Center` | 表头文字水平对齐方式 |
| `HeaderVerticalAlignment` | `VerticalAlignment` | `Center` | 表头文字垂直对齐方式 |
| `HeaderRowHeight` | `GridLength` | 40px | 表头行高 |

### 2.3 表体样式

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `BodyFontSize` | `double?` | 继承控件 `FontSize`，否则 14 | 表体文字大小 |
| `BodyFontFamily` | `FontFamily?` | 继承控件 `FontFamily` | 表体字体族 |
| `BodyFontWeight` | `FontWeight?` | `Normal` | 表体字体粗细 |
| `BodyFontStyle` | `FontStyle?` | `Normal` | 表体字体样式 |
| `BodyForeground` | `IBrush?` | 继承控件 `Foreground` | 表体文字颜色 |
| `BodyBackground` | `IBrush?` | 主题资源 | 表体背景色 |
| `CellBorderBrush` | `IBrush?` | 继承控件 `BorderBrush` | 单元格边框颜色 |
| `BodyRowHeight` | `GridLength` | 36px | 表体行高 |

### 2.4 外观

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `CornerRadius` | `CornerRadius` | 4,4,4,4 | 外边框圆角半径 |
| `Editable` | `bool` | `true` | 是否允许行内编辑 |
| `IsTextSelectable` | `bool` | `true` | 只读单元格文本是否可选中复制（`SelectableTextBlock`：拖选 + `Ctrl+C`）。**默认对所有只读列生效**：无模板列用默认只读控件，模板列里"纯文本 `TextBlock`"会被自动升级为 `SelectableTextBlock`（见 §7「默认模板」）。`false` 时全部退回普通 `TextBlock`（无可选能力） |
| `SelectedRowBackground` | `IBrush?` | `null` | 编辑行/选中行的背景色 |

### 2.5 选择

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `IsMultiple` | `bool` | `false` | 是否开启多选模式，`false` 为单选 |
| `SelectedItems` | `ObservableCollection<object>?` | `null`（双向绑定） | 已选中的行数据集合 |
| `SelectionColumnWidth` | `GridLength` | 40px | 多选列宽度 |
| `CurrentEditingRow` | `int` | -1 | 当前编辑行的索引，-1 表示无编辑行 |

### 2.6 命令

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `RowClickCommand` | `ICommand?` | `null` | 行点击命令，参数为匿名类型 `{ RowData, Column }` |
| `ItemCheckStatusChangedCommand` | `ICommand?` | `null` | 单行选中状态变化命令，参数为行数据对象 |
| `AllItemCheckStatusChangedCommand` | `ICommand?` | `null` | 全选/取消全选命令，参数为 `bool` |

### 2.7 排序图标

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `SortIconBrush` | `IBrush?` | `null` | 未激活状态排序图标颜色 |
| `ActiveSortIconBrush` | `IBrush?` | `null` | 激活状态排序图标颜色，为 `null` 时使用 `HeaderForeground` |
| `SortIconSize` | `double` | 12 | 排序图标尺寸 |

---

## 3. 列类型

### 3.1 BaseColumn（抽象基类）

所有列类型的基类，定义列的通用属性。

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `Header` | `string?` | `null` | 列头显示文字 |
| `IsReadOnly` | `bool` | `false` | 该列是否只读 |
| `ReadOnlyTemplate` | `IDataTemplate?` | `null` | 只读模式下的单元格模板；未设置时默认使用 `SelectableTextBlock`（`IsTextSelectable=true`）。设置了模板时，模板里的**纯文本 `TextBlock`** 会被自动升级为 `SelectableTextBlock`（见 §7「默认模板」） |
| `EditTemplate` | `IDataTemplate?` | `null` | 编辑模式下的单元格模板，未设置时默认使用 `TextBox` |
| `Width` | `GridLength?` | `1*` (Star) | 列宽，支持 `Star`、`Auto`、`Pixel` |
| `MinWidth` | `double?` | `null` | 最小列宽，用于拖拽限制 |
| `HorizontalAlignment` | `HorizontalAlignment` | `Left` | 单元格内容水平对齐方式 |
| `VerticalAlignment` | `VerticalAlignment` | `Center` | 单元格内容垂直对齐方式 |
| `IsSortable` | `bool` | `false` | 是否支持排序 |
| `SortDirection` | `SortDirection?` | `null` | 当前排序方向，枚举值：`Ascending` / `Descending` |
| `SortCommand` | `ICommand?` | `null` | 排序命令，参数类型为 `SortCommandParameter` |
| `Extends` | `ObservableCollection<ColumnHeaderExtend>` | 空集合 | 列头扩展内容 |
| `ActualWidth` | `double?` | `null` | 拖拽后的实际宽度，优先级高于 `Width` |

### 3.2 Column（数据列）

继承自 `BaseColumn`，用于绑定数据属性。

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `Binding` | `string?` | `null` | 数据属性绑定路径，如 `"Name"` |

**默认行为**：
- 只读模式：读取 `Binding` 对应属性值，显示为 `TextBlock`
- 编辑模式：创建 `TextBox`，通����� `TwoWay` 绑定到 `Binding` 对应属性

### 3.3 SelectionColumn（选择列）

继承自 `BaseColumn`，用于多选模式的勾选列。

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `BindingPath` | `string?` | `"IsSelected"` | 绑定到数据对象的选中状态属性 |
| `HorizontalAlignment` | `HorizontalAlignment` | `Center` | 覆盖基类，强制居中显示 |

> **注意**：当 `DataGrid.IsMultiple` 为 `true` 且 `Columns` 中未包含 `SelectionColumn` 时，组件会自动在首列插入一个 `SelectionColumn`。

---

## 4. 列头扩展

`ColumnHeaderExtend` 允许在列头的任意位置叠加自定义控件。

### ColumnHeaderExtend 属性

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `Content` | `Control?` | `null` | 扩展内容控件，固定尺寸为 24×24 |
| `Position` | `ColumnHeaderExtendPosition` | `Right` | 扩展内容在列头中的位置 |

### ColumnHeaderExtendPosition 枚举

| 值 | 位置 | 对齐方式 |
|----|------|----------|
| `Left` | 左侧居中 | 左对齐，垂直居中 |
| `Right` | 右侧居中（默认） | 右对齐，垂直居中 |
| `Top` | 顶部居中 | 水平居中，顶部对齐 |
| `Bottom` | 底部居中 | 水平居中，底部对齐 |
| `LeftTop` | 左上角 | 左对齐，顶部对齐 |
| `RightTop` | 右上角 | 右对齐，顶部对齐 |
| `LeftBottom` | 左下角 | 左对齐，底部对齐 |
| `RightBottom` | 右下角 | 右对齐，底部对齐 |

---

## 5. 选择模式

### 5.1 单选模式（默认）

`IsMultiple` 为 `false` 时启用。

- 点击任意行，`SelectedItems` 清空后只保留该行数据
- 触发 `ItemCheckStatusChangedCommand` 和 `ItemCheckStatusChanged` 事件
- 不渲染选择列

### 5.2 多选模式

设置 `IsMultiple="True"` 启用。

- 自动在首列插入 `SelectionColumn`（若未手动添加）
- 点击选择列的复选框切换该行选中状态
- 点击列头复选框触发全选/取消全选
- 选中项通过 `SelectedItems` 属性维护
- 触发 `AllItemCheckStatusChangedCommand` 和 `AllItemCheckStatusChanged` 事件

### 事件参数

**ItemCheckStatusChangedEventArgs**
- `RowData` (object) — 行数据对象
- `IsChecked` (bool) — 选中状态

**AllItemCheckStatusChangedEventArgs**
- `IsChecked` (bool) — 全选/取消全选状态

---

## 6. 排序功能

### 列头排序

将 `Column.IsSortable` 设为 `true` 后，列头会自动显示升降序按钮。

### SortCommandParameter

排序命令��参数类型，包含以下属性：

| 属性 | 类型 | 说明 |
|------|------|------|
| `Column` | `BaseColumn` | 触发排序的列 |
| `Direction` | `SortDirection` | 排序方向：`Ascending`（升序）或 `Descending`（降序） |

### 使用方式

在列定义中绑定 `SortCommand`，组件负责 UI 交互，排序逻辑由外部命令处理：

```xml
<dg:Column Header="名称" Binding="Name" IsSortable="True" SortCommand="{Binding SortByNameCommand}"/>
```

### 排序图标样式

- 未激活状态图标颜色由 `SortIconBrush` 控制
- 激活状态图标颜色由 `ActiveSortIconBrush` 控制（为 `null` 时回退到 `HeaderForeground`）
- 图标尺寸由 `SortIconSize` 控制（默认 12）
- 排序按钮使用 `.SortButton` CSS 类，支持 `:pointerover` 和 `:pressed` 状态样式

---

## 7. 行编辑

### 控制编辑行

通过 `CurrentEditingRow` 属性控制当前编辑行的索引：
- 值为 `-1`（默认）：无编辑行，所有单元格处于只读模式
- 值为 `0`、`1` 等：对应行索引的单元格渲染为编辑模板

### 编辑渲染逻辑

1. **`Editable=false`**：所有单元格始终渲染只读模板
2. **`Editable=true` 且行是编辑行**：渲染编辑模板
3. **列的 `IsReadOnly=true`**：即使表格可编辑，该列仍渲染只读模板
4. **优先级**：`Editable=false` > `Column.IsReadOnly=true` > 正常编辑

### 默认模板

| 模式 | 列类型 | 默认控件 |
|------|--------|----------|
| 只读 | `Column` | `SelectableTextBlock`（`IsTextSelectable=true`，默认）：显示 `Binding` 属性值，**文本可拖选 + `Ctrl+C` 复制**；`IsTextSelectable=false` 时退回普通 `TextBlock`（无可选能力） |
| 只读 | 任意列（带 `ReadOnlyTemplate`） | 模板内容原样渲染；`IsTextSelectable=true` 时模板里的**纯文本 `TextBlock`** 自动升级为 `SelectableTextBlock`，其余控件（`Button`/`AvTag`/自定义控件及其内部模板）不碰 |
| 编辑 | `Column` | `TextBox`，双向绑定到 `Binding` 属性 |

> **只读复制交互契约**（2026-09-12 修复）：
> 1. 宿主对 `MainGrid.PointerPressed` 使用 `AddHandler(..., handledEventsToo: true)`——`SelectableTextBlock`
>    会把按下标记为已处理以启动文本选择，若不接收已处理事件，只读表的行点击/选中/`RowClickCommand` 会静默失效。
> 2. `Editable=false` 时点击单元格**不重建该行**（只就地刷新选中行底色 `RefreshRowSelectionVisuals()`）——
>    重建会换掉 `SelectableTextBlock` 实例，用户刚拖出的选择立即丢失（表现为"只读表文字选不中/复制不了"）。
>    编辑控件（`TextBox`）内的按下仍按原语义提前返回，避免打断正在输入的光标/选区。
> 3. 回归测试：`Av.DataGrid.Tests/DataGridTextCopyTests.cs`（6 用例：默认控件类型 / 关掉开关 / 真实拖选得到
>    `SelectedText` 且 `CanCopy` / 点击后实例与选择都保留 / 行选中与底色仍生效 / `RowClickCommand` 仍触发）。

> **模板列同样默认可复制**（2026-09-13 修复）：
> 1. **问题**：只有"无模板的默认只读列"能拖选复制；一旦列配了 `ReadOnlyTemplate`（枚举文本、格式化文本等），
>    模板里写的是普通 `TextBlock` → **从第一列之后就复制不了**（用户："第一列可以复制，第二列开始无法选中无法复制"）。
> 2. **规则**：`IsTextSelectable=true`（默认）时，只读格子的模板内容会被遍历一次，把**纯文本 `TextBlock`**
>    换成 `SelectableTextBlock`，并把 `Text` 绑定、模板本地设置过的外观属性、`Classes` 一并带过去
>    （本地对齐/颜色/字号不会丢）；带 `Inline` 的富文本跳过，避免丢格式。
> 3. **范围**：只在"点下去也不会变成编辑框"的格子里升级（`Editable=false` 或列 `IsReadOnly=true`）——
>    可编辑列点击即进编辑态且会整行重建，升级无意义也会先抢一次按下。`IsTextSelectable=false` 时完全不升级。
> 4. **实现注意**（改这里必看）：旧的 `TextBlock` 只留作"文本来源"（新控件 `Bind` 到它的 `Text` observable，
>    所以模板里的 `{Binding}` 升级后仍跟随数据项更新）；它随后脱离可视树，**继承来的 `DataContext` 会被清掉**，
>    绑定重算成 `null` 并推给新控件——所以升级前先把当前有效 `DataContext` 钉成本地值。
> 5. 回归测试：`Av.DataGrid.Tests/DataGridTemplateTextCopyTests.cs`（10 用例：普通列逐列拖选 / 模板列默认可拖选 /
>    绑定仍随数据项更新且本地对齐与 `Classes` 保留 / 多个 `TextBlock` 全升级 / 模板根文本仍按列对齐 /
>    转换型绑定（数字→文本）/ 非文本内容与自带 `SelectableTextBlock` 不动 / 模板列点击仍选中行且触发 `RowClickCommand` /
>    关开关保持原样 / 可编辑格子仍进编辑态）。

### 自定义模板

通过 `ReadOnlyTemplate` 和 `EditTemplate` 自定义单元格内容：

```xml
<dg:Column.Binding>Age</dg:Column.Binding>
<dg:Column.EditTemplate>
    <Templates:DataTemplate>
        <.NumericUpDown Value="{Binding Age}"/>
    </Templates:DataTemplate>
</dg:Column.EditTemplate>
```

### 焦点管理

当点击编辑行中的某个单元格时，编辑控件会自动获得焦点。若为 `TextBox`，光标会定位到文本末尾。

---

## 8. 模板结构

`DataGrid` 使用控制模板定义视觉结构，以下命名元素必须存在：

```
Border (外层边框，绑定 Background / BorderBrush / BorderThickness / CornerRadius)
└── Grid (RowDefinitions="Auto, *", IsSharedSizeScope="True")
    ├── Grid#HeaderGrid (Grid.Row=0) — 表头区域
    └── ScrollViewer#PART_ScrollViewer (Grid.Row=1) — 滚动容器
        └── Grid#MainGrid — 表体区域
```

### 关键元素

| 元素 | 名称 | 作用 |
|------|------|------|
| 外层 `Border` | 无 | 应用 `Background`、`BorderBrush`、`BorderThickness`、`CornerRadius` |
| `Grid` | 无 | 两行布局，启用 `IsSharedSizeScope` 保证表头与表体列宽一致 |
| 表头 `Grid` | `HeaderGrid` | 动态渲染表头单元格，通过 `Margin` 跟随水平滚动 |
| `ScrollViewer` | `PART_ScrollViewer` | 包裹表体，提供滚动能力 |
| 表体 `Grid` | `MainGrid` | 动态渲染数据行和单元格 |

### 表头滚动同步

表头不放在 `ScrollViewer` 内部，而是通过监听 `ScrollChanged` 事件，将 `ScrollViewer.Offset.X` 取反后设置为 `HeaderGrid` 的 `Margin`，实现水平滚动同步效果。

---

## 9. 视觉状态

组件支持以下伪类和 CSS 类选择器，可通过样式系统进行定制：

### 组件级状态

| 选择器 | 说明 |
|--------|------|
| `:pointerover` | 鼠标悬停在表格上时 |
| `:focus` | 表格获得焦点时 |
| `:disabled` | 表格禁用时 |
| `[Editable=false]` | 不可编辑状态 |
| `[IsMultiple=true]` | 多选模式 |

### 行级状态（应用于单元格 Border）

| 选择器 | 说明 |
|--------|------|
| `.DataGridRowBorder:pointerover` | 行悬������的���景色 |
| `.DataGridRowBorder.Selected` | 选中行/编辑行的背景色 |
| `.DataGridRowBorder.Editing` | 编辑行样式 |

### 列拖拽手柄

| 选择器 | 说明 |
|--------|------|
| `.ColumnResizeHandle:pointerover` | 鼠标悬停在列拖拽手柄上时 |

### 排序按钮

| 选择器 | 说明 |
|--------|------|
| `.SortButton:pointerover` | 排序按钮悬停状态 |
| `.SortButton:pressed` | 排序按钮按下状态 |

---

## 10. 使用示例

### 10.1 基础用法

```xml
<dg:DataGrid ItemsSource="{Binding Users}">
    <dg:DataGrid.Columns>
        <dg:Column Header="姓名" Binding="Name"/>
        <dg:Column Header="年龄" Binding="Age"/>
        <dg:Column Header="邮箱" Binding="Email"/>
    </dg:DataGrid.Columns>
</dg:DataGrid>
```

### 10.2 自定义列模板

```xml
<dg:DataGrid ItemsSource="{Binding Products}" Editable="True">
    <dg:DataGrid.Columns>

        <dg:Column Header="产品名称" Binding="Name"/>

        <dg:Column Header="价格" Binding="Price">
            <dg:Column.ReadOnlyTemplate>
                <templates:DataTemplate>
                    <TextBlock Text="{Binding Price, StringFormat='￥{0:N2}'}"/>
                </templates:DataTemplate>
            </dg:Column.ReadOnlyTemplate>
            <dg:Column.EditTemplate>
                <templates:DataTemplate>
                    <NumericUpDown Value="{Binding Price, Mode=TwoWay}"
                                   Minimum="0"/>
                </templates:DataTemplate>
            </dg:Column.EditTemplate>
        </dg:Column>

        <dg:Column Header="状态" Binding="Status" IsReadOnly="True">
            <dg:Column.ReadOnlyTemplate>
                <templates:DataTemplate>
                    <StackPanel Orientation="Horizontal">
                        <Border Width="8" Height="8"
                                Background="{Binding Status, Converter={StaticObject StatusColorConverter}}"
                                CornerRadius="4"/>
                        <TextBlock Text="{Binding Status}" Margin="6,0,0,0"/>
                    </StackPanel>
                </templates:DataTemplate>
            </dg:Column.ReadOnlyTemplate>
        </dg:Column>

    </dg:DataGrid.Columns>
</dg:DataGrid>
```

> 模板里写普通 `TextBlock` 即可——`IsTextSelectable`（默认 `true`）会把它升级为 `SelectableTextBlock`，
> 只读表里同样能拖选复制（见 §7「默认模板」）。若某段文本不希望被选中，把整个 `DataGrid` 的
> `IsTextSelectable` 设为 `false`（该开关是表格级，不做单列开关）。

### 10.3 多选模式

```xml
<dg:DataGrid ItemsSource="{Binding Orders}"
             IsMultiple="True"
             SelectedItems="{Binding SelectedOrders}"
             ItemCheckStatusChangedCommand="{Binding OnOrderSelectedCommand}"
             AllItemCheckStatusChangedCommand="{Binding OnAllSelectedCommand}"/>
```

> 多选模式下，组件自动在首列插入 `SelectionColumn`，无需手动定义。

### 10.4 排序功能

```xml
<dg:DataGrid ItemsSource="{Binding Employees}">
    <dg:DataGrid.Columns>
        <dg:Column Header="姓名" Binding="Name"
                   IsSortable="True"
                   SortCommand="{Binding SortByNameCommand}"/>
        <dg:Column Header="部门" Binding="Department"
                   IsSortable="True"
                   SortCommand="{Binding SortByDepartmentCommand}"/>
        <dg:Column Header="入职日期" Binding="HireDate"
                   IsSortable="True"
                   SortCommand="{Binding SortByDateCommand}"/>
    </dg:DataGrid.Columns>
</dg:DataGrid>
```

ViewModel 中处理排序：

```csharp
public void ExecuteSort(SortCommandParameter param)
{
    var direction = param.Direction == SortDirection.Ascending;
    var column = (Column)param.Column;

    switch (column.Binding)
    {
        case "Name":
            Employees = Employees.OrderBy(x => x.Name, direction).ToList();
            break;
        case "Department":
            Employees = Employees.OrderBy(x => x.Department, direction).ToList();
            break;
    }

    // 更新列的排序方向，刷新 UI 图标状态
    column.SortDirection = param.Direction;
}
```

### 10.5 列头扩展

```xml
<dg:DataGrid ItemsSource="{Binding Items}">
    <dg:DataGrid.Columns>
        <dg:Column Header="状态" Binding="Status">
            <!-- 右上角放置筛选图标 -->
            <dg:Column.Extends>
                <dg:ColumnHeaderExtend Position="RightTop">
                    <dg:ColumnHeaderExtend.Content>
                        <Path Data="M 0,0 L 8,0 L 4,4 Z" Fill="Gray"/>
                    </dg:ColumnHeaderExtend.Content>
                </dg:ColumnHeaderExtend>
            </dg:Column.Extends>
        </dg:Column>

        <dg:Column Header="金额" Binding="Amount">
            <!-- 右侧居中放置工具提示图标 -->
            <dg:Column.Extends>
                <dg:ColumnHeaderExtend Position="Right">
                    <dg:ColumnHeaderExtend.Content>
                        <TextBlock Text="?" FontSize="10" Foreground="Blue"/>
                    </dg:ColumnHeaderExtend.Content>
                </dg:ColumnHeaderExtend>
            </dg:Column.Extends>
        </dg:Column>
    </dg:DataGrid.Columns>
</dg:DataGrid>
```

### 10.6 行编辑控制

```xml
<dg:DataGrid ItemsSource="{Binding Tasks}"
             Editable="True"
             CurrentEditingRow="{Binding EditingRowIndex}"
             SelectedRowBackground="{DynamicResource Av.Brush.DataGrid.Row.Selected}"
             RowClickCommand="{Binding OnRowClickCommand}">
    <dg:DataGrid.Columns>
        <dg:Column Header="任务名" Binding="Title"/>
        <dg:Column Header="优先级" Binding="Priority">
            <dg:Column.EditTemplate>
                <templates:DataTemplate>
                    <ComboBox ItemsSource="{Binding Source={StaticObject PriorityOptions}}"
                              SelectedItem="{Binding Priority, Mode=TwoWay}"/>
                </templates:DataTemplate>
            </dg:Column.EditTemplate>
        </dg:Column>
        <dg:Column Header="备注" Binding="Remark"/>
    </dg:DataGrid.Columns>
</dg:DataGrid>
```

点击行时通过 `RowClickCommand` 切换编辑行：

```csharp
public void OnRowClick(dynamic param)
{
    var rowData = param.RowData;
    var index = Tasks.IndexOf(rowData);
    // 如果点击已编辑行，取消编辑；否则切换到该行编辑
    EditingRowIndex = EditingRowIndex == index ? -1 : index;
}
```

---

## 11. 资源令牌

以下 `DynamicResource` 键用于主题系统中的样式定制：

### 整体外观

| 资源键 | 说明 |
|--------|------|
| `Av.Brush.DataGrid.Background` | 表格整体背景色 |
| `Av.Brush.DataGrid.Border` | 表格外边框颜色 |
| `Av.Brush.DataGrid.Foreground` | 表格默认文字颜色 |

### 表头

| 资源键 | 说明 |
|--------|------|
| `Av.Brush.DataGrid.Header.Background` | 表头背景色 |
| `Av.Brush.DataGrid.Header.Border` | 表头边框颜色 |
| `Av.Brush.DataGrid.Header.Foreground` | 表头文字颜色 |

### 表体

| 资源键 | 说明 |
|--------|------|
| `Av.Brush.DataGrid.Body.Background` | 表体背景色 |
| `Av.Brush.DataGrid.Body.Foreground` | 表体文字颜色 |
| `Av.Brush.DataGrid.Cell.Border` | 单元格边框颜色 |

### 行状态

| 资源键 | 说明 |
|--------|------|
| `Av.Brush.DataGrid.Row.Hover` | 行悬停背景色 |
| `Av.Brush.DataGrid.Row.Selected` | 选中行/编辑行背景色 |

### 排序

| 资源键 | 说明 |
|--------|------|
| `Av.Brush.DataGrid.Sort.Icon` | 未激活排序图标颜色 |
| `Av.Brush.DataGrid.Sort.Icon.Active` | 激活排序图标颜色 |

### 禁用状态

| 资源键 | 说明 |
|--------|------|
| `Av.Brush.DataGrid.Disabled.Background` | 禁用状态背景色 |
| `Av.Brush.DataGrid.Disabled.Border` | 禁用状态边框颜色 |
| `Av.Brush.DataGrid.Disabled.Foreground` | 禁用状态文字颜色 |

---

## 12. 修改记录

| 日期 | 变更 |
|------|------|
| 2026-09-04 | 单元格填充契约：宿主把整个 cell 高交给编辑控件；`AvTextBox` / `Av.Select` / `AvNumberInput` 三类外壳弹性修复（详见 `DataGridCellFillProbeTests`） |
| 2026-09-12 | ① **只读单元格文本可复制**：默认只读控件 `TextBlock` → `SelectableTextBlock`（新增 `IsTextSelectable`，默认 `true`）；`MainGrid.PointerPressed` 改 `handledEventsToo: true` 订阅（否则只读表行点击被 SelectableTextBlock 的已处理标记吞掉）；`Editable=false` 时点击不再重建行、只就地刷新选中底色（保住文本选择）；`TextBox` 内按下仍提前返回以保持编辑语义。② **后台线程属性变更崩溃**：`OnItemPropertyChanged` 原在**调用线程**（可能是后台线程）读 `ItemsSource`（StyledProperty 线程亲和校验）→ 抛 `The calling thread cannot access this object…`；守卫移入 `Dispatcher.Post` 的 lambda 内（回归：`DataGridBackgroundThreadTests`）。测试 98/98 绿（+6 只读复制用例） |
| 2026-09-13 | **模板列同样默认可复制**：`ReadOnlyTemplate` 列不会走默认只读控件，模板里的普通 `TextBlock` 没有选择能力 → 表现为"只有无模板的那一列能复制，其余列选不中"。现 `IsTextSelectable=true`（默认）时，把只读格子模板里的**纯文本 `TextBlock` 升级为 `SelectableTextBlock`**（`Text` 绑定用 observable 转发，模板本地外观属性与 `Classes` 一并带过去；带 `Inline` 的富文本跳过）；升级只在"点下去也不会变成编辑框"的格子进行（`Editable=false` 或列 `IsReadOnly=true`），`IsTextSelectable=false` 完全不升级。实现要点：旧 `TextBlock` 脱离可视树会丢继承的 `DataContext`（转发会推 `null`），升级前须把有效 `DataContext` 钉成本地值。测试 108/108 绿（+10 模板列复制用例，`DataGridTemplateTextCopyTests`） |
| 2026-09-19 | **三处缺陷修复（用户反馈：多选首行被连带切换、选中行文字带白底）**：① **勾选列命中解析误判**——`MainGrid_PointerPressed` 原取"命中元素最近的 `Border` 祖先"反推行/列号，而 `CheckBox` 自身模板里的 `Border` 不带行列号（默认 `(0,0)`）→ 被解析成"首行勾选列"，表现为**勾选任意一行都会连带切换首行**；改为只认直挂 `MainGrid` 的单元格 `Border`（`FindCellBorder`）。② **勾选框双重切换**——命中勾选框时，勾选列按下路径与 `CheckBox` 自身的切换（释放时）各切一次，同一次点击相互抵消（"勾选框点不动"）；按下路径改为命中 `CheckBox` 内部时直接让位（`IsInsideCheckBox`），单元格空白处按下仍由按下路径切换。③ **只读文本背景盖住行高亮**——默认只读控件曾把 `Background` 设成 `BodyBackground`（纸白），在选中/高亮行上铺出一块不透明底（"文字带白底、与行背景冲突"）；改为 `Transparent`，底色一律由单元格 `Border` 承载（`ReadOnlyTemplate` 分支本就是 `Transparent`，口径现已统一）。三处缺陷均已用真实鼠标管线用例先复现失败、修复后转绿（`DataGridRowHitResolutionTests` 3 例 + `MultiSelectCheckboxCrossRowTests`）。测试 111/111 绿 |
