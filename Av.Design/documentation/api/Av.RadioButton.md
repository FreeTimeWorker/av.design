# Av.RadioButton

## `Av.RadioButton.Controls.AvRadioButton`

> 类 · 继承自 `Avalonia.Controls.RadioButton`

AvRadioButton：Av UI 设计系统的单选按钮控件。 

骨架实现（Task B3.2）：继承 

`Avalonia.Controls.RadioButton`

 复用其 

`IsChecked`

（基类 

`bool?`

，本控件仅呈现两态 — 圆点 Scale 0/1 不使用三态视觉）/ 

`GroupName`

 / 

`Checked`

 / 

`Unchecked`

 / 

`IsCheckedChanged`

 / 

`Click`

； 追加 

`Label`

 / 

`Size`

 / 

`LabelPlacement`

 / 

`LabelSpacing`

 / 

`Value`

 / 

`HasError`

 / 

`ErrorMessage`

 等设计系统属性； 提供 

AvRadioButton.HasFocus

 派生只读属性； 通过伪类 

`:size-*`

 / 

`:label-*`

 / 

`:error`

 驱动主题样式； 模板视觉稍后（B3.3）补齐。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Label` | `string` | get; set |  |
| `Size` | `RadioButtonSize` | get; set |  |
| `HasError` | `bool` | get; set |  |
| `ErrorMessage` | `string` | get; set |  |
| `Value` | `object` | get; set |  |
| `LabelPlacement` | `RadioButtonLabelPlacement` | get; set |  |
| `LabelSpacing` | `double` | get; set |  |
| `HasFocus` | `bool` | get |  |

**依赖属性字段**（8 个，均与同名属性一一对应）：`LabelProperty`、`SizeProperty`、`HasErrorProperty`、`ErrorMessageProperty`、`ValueProperty`、`LabelPlacementProperty`、`LabelSpacingProperty`、`HasFocusProperty`


## `Av.RadioButton.Controls.AvRadioGroup`

> 类 · 继承自 `Avalonia.Controls.ItemsControl`

AvRadioGroup：Av UI 设计系统的单选按钮组容器。 

骨架实现（Task B3.2）：继承 

`Avalonia.Controls.ItemsControl`

，通过 

`ItemsSource`

 生成 

AvRadioButton

 子项，并把"组内唯一被选中"状态汇总为强类型值 

AvRadioGroup.SelectedValue

。 支持字符串/对象数据源 + 

`LabelPath`

/

`ValuePath`

/

`DisabledPath`

 路径映射； 

`GroupName`

 透传机制确保容器外互斥隔离； 

`SelectedValue`

 ↔ 子项 

`IsChecked`

 双向同步（含 

`_isSyncing`

 递归保护）； 

`SelectedItem`

 从 

`ItemsSource`

 反查；

`IsAnySelected`

 派生自 

`SelectedValue != null`

； 

`SelectionChanging`

 拦截事件（Tunnel 路由）支持取消切换； 通过伪类 

`:variant-*`

 / 

`:orientation-*`

 / 

`:grid`

 / 

`:error`

 驱动主题样式； 模板视觉（Button 变体外框 / WrapPanel/UniformGrid 切换 / 子项 ContainerStyle）稍后（B3.3）补齐。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `SelectedValue` | `object` | get; set |  |
| `GroupName` | `string` | get; set |  |
| `Orientation` | `Orientation` | get; set |  |
| `Columns` | `int` | get; set |  |
| `ItemSpacing` | `double` | get; set |  |
| `RowSpacing` | `double` | get; set |  |
| `Size` | `RadioButtonSize` | get; set |  |
| `Variant` | `RadioGroupVariant` | get; set |  |
| `HasError` | `bool` | get; set |  |
| `ErrorMessage` | `string` | get; set |  |
| `LabelPath` | `string` | get; set |  |
| `ValuePath` | `string` | get; set |  |
| `DisabledPath` | `string` | get; set |  |
| `SelectedItem` | `object` | get |  |
| `IsAnySelected` | `bool` | get |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `SelectionChanged` | `EventHandler<RadioGroupSelectionChangedEventArgs>` | 选中值变更事件。 |
| `SelectionChanging` | `EventHandler<RadioGroupSelectionChangingEventArgs>` | 选中变更前拦截事件（可取消）。 |

**依赖属性字段**（15 个，均与同名属性一一对应）：`SelectedValueProperty`、`GroupNameProperty`、`OrientationProperty`、`ColumnsProperty`、`ItemSpacingProperty`、`RowSpacingProperty`、`SizeProperty`、`VariantProperty`、`HasErrorProperty`、`ErrorMessageProperty`、`LabelPathProperty`、`ValuePathProperty`、`DisabledPathProperty`、`SelectedItemProperty`、`IsAnySelectedProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `SelectionChangedEvent` | `RoutedEvent<RadioGroupSelectionChangedEventArgs>` | `SelectedValue` 变更后触发，附带旧/新值与对应原始数据项（Bubble 路由）。 |
| `SelectionChangingEvent` | `RoutedEvent<RadioGroupSelectionChangingEventArgs>` | 选中即将变更（Tunnel 路由，可取消）。   仅在用户交互触发的切换时触发；外部   `SelectedValue`   赋值不触发，避免绑定循环。 |


## `Av.RadioButton.Enums.RadioButtonLabelPlacement`

> 枚举

AvRadioButton 标签相对圆环的位置。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Right` | 0 | 标签在圆环右侧（默认）。 |
| `Left` | 1 | 标签在圆环左侧（右对齐表单、数据表格勾选列）。 |


## `Av.RadioButton.Enums.RadioButtonSize`

> 枚举

AvRadioButton / AvRadioGroup 尺寸变体。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `SM` | 0 | 小（14 × 14 圆环，圆点 6，字号 12）。 |
| `MD` | 1 | 中（16 × 16 圆环，圆点 8，字号 14，默认）。 |
| `LG` | 2 | 大（20 × 20 圆环，圆点 10，字号 15）。 |


## `Av.RadioButton.Enums.RadioGroupVariant`

> 枚举

AvRadioGroup 视觉变体。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Line` | 0 | 经典单选样式：圆环 + 文字标签（默认）。 |
| `Button` | 1 | 分段选择器（Segmented Control）：按钮形态紧密排列，适合 2~5 个互斥选项的紧凑切换场景。 |


## `Av.RadioButton.Events.RadioGroupSelectionChangedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

AvRadioGroup `SelectionChanged` 事件参数：附带旧/新值与对应原始数据项。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldValue` | `object` | get | 旧选中值（`SelectedValue` 变更前）。 |
| `NewValue` | `object` | get | 新选中值（`SelectedValue` 变更后）。 |
| `OldItem` | `object` | get | 旧选中项原始对象（解析自 `ItemsSource`）。 |
| `NewItem` | `object` | get | 新选中项原始对象（解析自 `ItemsSource`）。 |


## `Av.RadioButton.Events.RadioGroupSelectionChangingEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

AvRadioGroup `SelectionChanging` 事件参数：附带旧/新值，事件可取消。 

仅在用户交互触发的切换时触发；外部 

`SelectedValue`

 赋值不触发，避免绑定循环。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldValue` | `object` | get | 旧选中值。 |
| `NewValue` | `object` | get | 新选中值（候选）。 |
| `Cancel` | `bool` | get; set | 设为 `true` 可阻止本次切换。 |


## `Av.RadioButton.Models.RadioOption`

> 类

AvRadioGroup 内置数据模型。 

用户也可用自定义类型 + 

`LabelPath`

/

`ValuePath`

/

`DisabledPath`

 替代。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Value` | `object` | get; set | 选项值键；匹配 `SelectedValue`。 |
| `Label` | `string` | get; set | 选项显示文本。 |
| `IsDisabled` | `bool` | get; set | 是否禁用该选项。 |


