# Av.Steps

## `Av.Steps.Controls.AvStepItem`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvStepItem：单步控件，继承自 Avalonia.Controls.Primitives.TemplatedControl，命名空间 Av.Steps.Controls。 

由 

AvSteps

 内部生成（模板 PART 承载），渲染圆圈 + 序号/图标 + 标题/描述 + 连接线； 业务代码一般

不直接声明

，以下属性由 

AvSteps

 在条目生成时注入（§2.3）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Index` | `int` | get; set | 步骤序号（0 基），显示为 Index + 1。默认 0。 |
| `Title` | `string` | get; set | 步骤标题。 |
| `Description` | `string` | get; set | 步骤描述。 |
| `Icon` | `object` | get; set | 自定义图标内容（任意对象）；非空时替代默认序号/对勾/错误图标。 |
| `Status` | `StepsStatus` | get; set | 最终生效状态（推导结果，非原始覆盖值），驱动 :status-* 伪类。默认 StepsStatus.Wait。 |
| `IsDisabled` | `bool` | get; set | 禁用（不可点击、不聚焦、文字/圈弱化）。默认 false。 |
| `IsLast` | `bool` | get; set | 是否为最后一步（隐藏尾部连线）。默认 false。 |
| `IsClickable` | `bool` | get; set | 是否可点击（由 AvSteps.IsClickable 注入）。默认 false。 |
| `Direction` | `StepsDirection` | get; set | 布局方向（由父级注入，决定连线走向）。默认 StepsDirection.Horizontal。 |
| `LabelPlacement` | `StepsLabelPlacement` | get; set | 标签位置（由父级注入）。默认 StepsLabelPlacement.Horizontal。 |
| `Variant` | `StepsVariant` | get; set | 变体（由父级注入）。默认 StepsVariant.Default。 |
| `Size` | `StepsSize` | get; set | 尺寸档位（由父级注入，驱动 :size-* 伪类）。默认 StepsSize.MD。 |

**依赖属性字段**（12 个，均与同名属性一一对应）：`IndexProperty`、`TitleProperty`、`DescriptionProperty`、`IconProperty`、`StatusProperty`、`IsDisabledProperty`、`IsLastProperty`、`IsClickableProperty`、`DirectionProperty`、`LabelPlacementProperty`、`VariantProperty`、`SizeProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `ItemClickedEvent` | `RoutedEvent<StepClickedEventArgs>` | 条目被点击（仅携带 Index；由父级 AvSteps 解析完整数据并派发 `StepClicked`）。 |


## `Av.Steps.Controls.AvSteps`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvSteps：步骤条主控件，继承自 Avalonia.Controls.Primitives.TemplatedControl，命名空间 Av.Steps.Controls。 

管理 

AvSteps.Current

 / 

AvSteps.Status

 / 

AvSteps.Direction

 / 

AvSteps.Variant

 / 

AvSteps.Size

 / 

AvSteps.LabelPlacement

，负责

状态推导

（文档 §6）与步骤条目生成（§8.3）。 参考 Ant Design Steps（默认/Navigation 变体、status 仅作用于当前步）与 Element Plus Steps（Dot 变体、纵向标签）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `ItemsSource` | `IEnumerable<object>` | get; set | 业务对象集合数据源。非空时优先于 AvSteps.Steps，配合 AvSteps.TitlePath / AvSteps.DescriptionPath 映射 Title/Description。 |
| `Steps` | `IList<StepItem>` | get; set | 直接承载 StepItem 的集合，支持 XAML 集合语法；赋 null 视为清空。 |
| `Current` | `int` | get; set | 当前步索引（0 基）。推导时钳制到 [0, Count-1]；无步骤时为 -1。默认 0。 |
| `Direction` | `StepsDirection` | get; set | 布局方向：Horizontal / Vertical。默认 StepsDirection.Horizontal。 |
| `Status` | `StepsStatus` | get; set | 全局状态，只作用于当前步（Ant Design 语义）。默认 StepsStatus.Process。 |
| `Variant` | `StepsVariant` | get; set | 视觉变体：Default / Navigation / Dot。默认 StepsVariant.Default。 |
| `Size` | `StepsSize` | get; set | 尺寸档位：SM / MD / LG，联动圈直径与字号。默认 StepsSize.MD。 |
| `LabelPlacement` | `StepsLabelPlacement` | get; set | 标签位置：Horizontal（圈右侧）/ Vertical（圈下方）。默认 StepsLabelPlacement.Horizontal。 |
| `IsClickable` | `bool` | get; set | 步骤是否可点击跳转。true 时生成可聚焦条目，点击触发 StepClicked + StepCommand + 更新 Current。默认 false。 |
| `StepCommand` | `ICommand` | get; set | 点击命令，参数为被点击步的 StepItem（null 时不调用）。 |
| `TitlePath` | `string` | get; set | ItemsSource 模式下取标题的属性名（反射取值，缺属性/取空 → 空字符串，不抛异常）。 |
| `DescriptionPath` | `string` | get; set | ItemsSource 模式下取描述的属性名（同上）。 |
| `EffectiveSteps` | `IReadOnlyList<StepItem>` | get | 状态推导后的最终步骤列表（只读）。 |
| `EffectiveCurrent` | `int` | get | 钳制后的当前索引。 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `StepClicked` | `EventHandler<StepClickedEventArgs>` | 用户点击某一步（仅 IsClickable = true 且该步未禁用时触发）。 触发后按序执行：更新 Current → 调用 StepCommand。 |
| `CurrentChanged` | `EventHandler<CurrentChangedEventArgs>` | Current 变化后触发（来源：用户点击跳转或代码赋值）。 |

**依赖属性字段**（14 个，均与同名属性一一对应）：`ItemsSourceProperty`、`StepsProperty`、`CurrentProperty`、`DirectionProperty`、`StatusProperty`、`VariantProperty`、`SizeProperty`、`LabelPlacementProperty`、`IsClickableProperty`、`StepCommandProperty`、`TitlePathProperty`、`DescriptionPathProperty`、`EffectiveStepsProperty`、`EffectiveCurrentProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `StepClickedEvent` | `RoutedEvent<StepClickedEventArgs>` | 用户点击某一步（仅 IsClickable = true 且该步未禁用时触发）。 触发后按序执行：更新 Current → 调用 StepCommand。 |
| `CurrentChangedEvent` | `RoutedEvent<CurrentChangedEventArgs>` | Current 变化后触发（来源：用户点击跳转或代码赋值）。 |


## `Av.Steps.Controls.StepItemParts`

> 类 · 静态类

AvStepItem 模板部件常量（§8.4）。 

注：LineArrow / CircleLabel / Segment 为 E6.2 布局实现需要而补充的内部部件 （Navigation 箭头、圈+标签组合容器、Navigation 分段底色），不在文档 PART 清单内。

| 字段 | 类型 | 说明 |
|---|---|---|
| `ItemRoot` | `string` | 布局锚点（Grid，2 行 × 2 列）。 |
| `Circle` | `string` | 圆圈（Border）。 |
| `Number` | `string` | 序号（TextBlock）。 |
| `Check` | `string` | 对勾（Path，Finish）。 |
| `ErrorIcon` | `string` | 错误图标（Path，Error）。 |
| `CustomIcon` | `string` | 自定义图标（ContentPresenter）。 |
| `Label` | `string` | 标签区（StackPanel）。 |
| `Title` | `string` | 标题（TextBlock）。 |
| `Description` | `string` | 描述（TextBlock）。 |
| `Line` | `string` | 连线（Border；Navigation 变体下承载箭头）。 |
| `LineArrow` | `string` | Navigation 箭头（Path，PART_Line 的子元素）。 |
| `CircleLabel` | `string` | 圈 + 标签组合容器（StackPanel，:label-* 切换方向）。 |
| `Segment` | `string` | Navigation 分段底色（Border，仅 Navigation 变体显示）。 |


## `Av.Steps.Controls.StepsParts`

> 类 · 静态类

AvSteps 模板部件常量（§8.4）。

| 字段 | 类型 | 说明 |
|---|---|---|
| `ItemsHost` | `string` | 条目宿主（ItemsControl）。 |


## `Av.Steps.Enums.StepsDirection`

> 枚举

步骤条布局方向。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Horizontal` | 0 | 水平：步骤从左到右，连线向右 |
| `Vertical` | 1 | 垂直：步骤从上到下，连线向下 |


## `Av.Steps.Enums.StepsLabelPlacement`

> 枚举

步骤标签（标题/描述）相对圆圈的位置。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Horizontal` | 0 | 标题在圆圈右侧（Ant Design 默认） |
| `Vertical` | 1 | 标题在圆圈下方（Ant Design labelPlacement="vertical"） |


## `Av.Steps.Enums.StepsSize`

> 枚举

步骤条尺寸档位。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `SM` | 0 | 小：圈直径 24，字号 12 |
| `MD` | 1 | 中（默认）：圈直径 32，字号 14 |
| `LG` | 2 | 大：圈直径 40，字号 16 |


## `Av.Steps.Enums.StepsStatus`

> 枚举

步骤状态。作为全局 `AvSteps.Status` 时仅作用于当前步；作为 `StepItem.Status` 时覆盖单步。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Wait` | 0 | 等待（中性色圈） |
| `Process` | 1 | 进行中（主色圈 + 序号） |
| `Finish` | 2 | 已完成（主色圈 + 对勾，连线变主色） |
| `Error` | 3 | 出错（错误色圈 + 错误图标，标题变红） |


## `Av.Steps.Enums.StepsVariant`

> 枚举

步骤条视觉变体。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Default` | 0 | 默认：圆圈 + 序号/图标 + 直线连线 |
| `Navigation` | 1 | 导航：箭头形分段（参考 Ant Design Steps Navigation），整段可点击 |
| `Dot` | 2 | 圆点：小圆点代替圆圈，不显示序号/图标 |


## `Av.Steps.Events.CurrentChangedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

当前步变化事件数据（`AvSteps.CurrentChanged`，Bubble 路由）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldValue` | `int` | get | 变化前的 Current。 |
| `NewValue` | `int` | get | 变化后的 Current（已钳制）。 |


## `Av.Steps.Events.StepClickedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

步骤点击事件数据（`AvSteps.StepClicked`，Bubble 路由）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Index` | `int` | get | 被点击步的索引（0 基）。 |
| `Item` | `StepItem` | get | 被点击步的推导后数据（EffectiveSteps 中的 StepItem）。 |
| `Data` | `object` | get | ItemsSource 模式下对应的原始业务对象（等价 `Item.Data`）。 |


## `Av.Steps.Models.StepItem`

> 类

步骤数据模型（纯数据类，非控件），命名空间 Av.Steps.Models。 

供声明式用法（

`AvSteps.Steps`

）与 ItemsSource 映射（

`AvSteps.ItemsSource`

）使用； 

`AvSteps`

 推导后回写只读字段（

StepItem.EffectiveStatus

 / 

StepItem.Index

 / 

StepItem.IsLast

）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Title` | `string` | get; set | 步骤标题。 |
| `Description` | `string` | get; set | 步骤描述。 |
| `Icon` | `object` | get; set | 自定义图标（任意内容，如 Path 几何 / 文本 / 控件）。 非空时替代该步默认序号/对勾/错误图标（Dot 变体除外，见文档 §6.3）。 |
| `Status` | `StepsStatus?` | get; set | 单步状态覆盖。有值 → 该步最终状态 = 该值（优先于一切全局推导，忽略位置）； `null` → 跟随全局推导（§6）。 |
| `IsDisabled` | `bool` | get; set | 禁用该步：不可点击、不聚焦、视觉弱化。 |
| `Data` | `object` | get; set | ItemsSource 模式下的原始业务对象（控件注入，供命令/事件取回上下文）；声明式用法恒为 null。 |
| `EffectiveStatus` | `StepsStatus` | get; set | 最终生效状态（推导结果，非原始覆盖值），驱动 `:status-*` 伪类。 |
| `Index` | `int` | get; set | 步骤序号（0 基），显示为 Index + 1。 |
| `IsLast` | `bool` | get; set | 是否为最后一步（隐藏尾部连线）。 |


