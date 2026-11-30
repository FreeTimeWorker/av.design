# Av.CheckBox

## `Av.CheckBox.Controls.AvCheckBox`

> 类 · 继承自 `Avalonia.Controls.Primitives.ToggleButton`

AvCheckBox：Av UI 设计系统的复选框控件。 

骨架实现（Task B2.2）：继承 

Avalonia.Controls.Primitives.ToggleButton

 复用其 

`IsChecked`

 / 

`IsThreeState`

 三态语义， 追加 

`Label`

 / 

`Size`

 / 

`LabelPlacement`

 / 

`HasError`

 等设计系统属性； 提供 

AvCheckBox.CheckState

 / 

AvCheckBox.HasFocus

 派生只读属性； 通过伪类 

`:size-*`

 / 

`:label-*`

 / 

`:error`

 / 

`:three-state`

 驱动主题样式； 模板视觉稍后（B2.3）补齐。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Label` | `string` | get; set |  |
| `Size` | `CheckBoxSize` | get; set |  |
| `IsIndeterminate` | `bool` | get; set |  |
| `HasError` | `bool` | get; set |  |
| `ErrorMessage` | `string` | get; set |  |
| `Value` | `object` | get; set |  |
| `LabelPlacement` | `CheckBoxLabelPlacement` | get; set |  |
| `LabelSpacing` | `double` | get; set |  |
| `CheckState` | `CheckState` | get |  |
| `HasFocus` | `bool` | get |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `CheckStateChanged` | `EventHandler<CheckStateChangedEventArgs>` | 三态变更事件。 |

**依赖属性字段**（10 个，均与同名属性一一对应）：`LabelProperty`、`SizeProperty`、`IsIndeterminateProperty`、`HasErrorProperty`、`ErrorMessageProperty`、`ValueProperty`、`LabelPlacementProperty`、`LabelSpacingProperty`、`CheckStateProperty`、`HasFocusProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `CheckStateChangedEvent` | `RoutedEvent<CheckStateChangedEventArgs>` | 三态变更后触发，附带旧值/新值（Direct 路由）。 |


## `Av.CheckBox.Controls.AvCheckBoxGroup`

> 类 · 继承自 `Avalonia.Controls.ItemsControl`

AvCheckBoxGroup：Av UI 设计系统的复选框组容器。 

骨架实现（Task B2.2）：继承 

Avalonia.Controls.ItemsControl

，通过 

`ItemsSource`

 生成 

AvCheckBox

 子项，并把子项选中态汇总同步到 

AvCheckBoxGroup.SelectedValues

； 支持字符串/对象数据源 + 

`LabelPath`

/

`ValuePath`

/

`DisabledPath`

 路径映射； 

`SelectAll`

 三态反映"是否全选"并支持外部写入批量切换； 通过伪类 

`:orientation-*`

 / 

`:grid`

 / 

`:error`

 驱动主题样式； 模板视觉（面板切换、子项 ContainerStyle）稍后（B2.3）补齐。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `SelectedValues` | `IList` | get; set |  |
| `Orientation` | `Orientation` | get; set |  |
| `Columns` | `int` | get; set |  |
| `ItemSpacing` | `double` | get; set |  |
| `RowSpacing` | `double` | get; set |  |
| `Size` | `CheckBoxSize` | get; set |  |
| `HasError` | `bool` | get; set |  |
| `ErrorMessage` | `string` | get; set |  |
| `LabelPath` | `string` | get; set |  |
| `ValuePath` | `string` | get; set |  |
| `DisabledPath` | `string` | get; set |  |
| `SelectAll` | `bool?` | get; set |  |
| `CheckedCount` | `int` | get |  |
| `TotalCount` | `int` | get |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `SelectionChanged` | `EventHandler<CheckBoxGroupSelectionChangedEventArgs>` | 选中值集合变更事件。 |
| `SelectAllChanged` | `EventHandler<RoutedEventArgs>` | 全选态变更事件。 |

**依赖属性字段**（14 个，均与同名属性一一对应）：`SelectedValuesProperty`、`OrientationProperty`、`ColumnsProperty`、`ItemSpacingProperty`、`RowSpacingProperty`、`SizeProperty`、`HasErrorProperty`、`ErrorMessageProperty`、`LabelPathProperty`、`ValuePathProperty`、`DisabledPathProperty`、`SelectAllProperty`、`CheckedCountProperty`、`TotalCountProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `SelectionChangedEvent` | `RoutedEvent<CheckBoxGroupSelectionChangedEventArgs>` | `SelectedValues` 变更后触发，附加/移除的值集。 |
| `SelectAllChangedEvent` | `RoutedEvent<RoutedEventArgs>` | `SelectAll` 三态发生变化时触发。 |


## `Av.CheckBox.Enums.CheckBoxLabelPlacement`

> 枚举

AvCheckBox 标签相对勾选框的位置。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Right` | 0 | 标签在勾选框右侧（默认）。 |
| `Left` | 1 | 标签在勾选框左侧（右对齐表单、勾选列）。 |


## `Av.CheckBox.Enums.CheckBoxSize`

> 枚举

AvCheckBox / AvCheckBoxGroup 尺寸变体。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `SM` | 0 | 小（14 × 14 图标，字号 12）。 |
| `MD` | 1 | 中（16 × 16 图标，字号 14，默认）。 |
| `LG` | 2 | 大（20 × 20 图标，字号 15）。 |


## `Av.CheckBox.Enums.CheckState`

> 枚举

AvCheckBox 三态枚举形式，与 `IsChecked`（`bool?`）一一映射。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Unchecked` | 0 | 未选中，等价于 `IsChecked=false`。 |
| `Checked` | 1 | 已选中，等价于 `IsChecked=true`。 |
| `Indeterminate` | 2 | 半选，等价于 `IsChecked=null`（仅 `IsThreeState=true` 有效）。 |


## `Av.CheckBox.Events.CheckBoxGroupSelectionChangedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

AvCheckBoxGroup `SelectionChanged` 事件参数：附带增删值与最终选中值集合。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `AddedItems` | `IReadOnlyList<object>` | get | 新增选中的值。 |
| `RemovedItems` | `IReadOnlyList<object>` | get | 取消选中的值。 |
| `CurrentValues` | `IReadOnlyList<object>` | get | 变更后的完整选中值集合。 |


## `Av.CheckBox.Events.CheckStateChangedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

AvCheckBox `IsCheckedChanged` 事件参数：附带旧/新三态值。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldValue` | `bool?` | get | 旧的三态值。 |
| `NewValue` | `bool?` | get | 新的三态值。 |


## `Av.CheckBox.Models.CheckBoxOption`

> 类

AvCheckBoxGroup 内置数据模型。用户也可用自定义类型 + `LabelPath`/`ValuePath`/`DisabledPath` 替代。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Value` | `object` | get; set | 选项值键；匹配 `SelectedValues` 集合元素。 |
| `Label` | `string` | get; set | 选项显示文本。 |
| `IsDisabled` | `bool` | get; set | 是否禁用该选项。 |


