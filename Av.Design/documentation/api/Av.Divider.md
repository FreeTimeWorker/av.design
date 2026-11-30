# Av.Divider

## `Av.Divider.Controls.AvDivider`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvDivider：分割线组件，继承自 Avalonia.Controls.Primitives.TemplatedControl，命名空间 Av.Divider.Controls。 

管理 

AvDivider.Orientation

（水平/垂直）、

AvDivider.Content

（object?，中间内容）、 

AvDivider.ContentPosition

（Left/Center/Right，Vertical 时映射 Top/Center/Bottom）、 

AvDivider.Variant

（Solid/Dashed/Dotted）。模板采用 Grid + 两条 

`Shapes.Line`

， 行列分布与线段坐标由代码维护（文档 §6.2 / §6.3）。参考 Ant Design Divider 与 Element Plus Divider。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Orientation` | `DividerOrientation` | get; set | 分割线方向：Horizontal（横向，默认）/ Vertical（纵向）。影响模板行列定义、线段走向与 ContentPosition 的语义映射（Vertical 时 Left↔Top、Right↔Bottom）。 |
| `Content` | `object` | get; set | 中间内容（文字或任意自定义内容）。null → 无内容模式，渲染单条贯穿线；非 null（含空串 ""）→ 有内容模式。 |
| `ContentPosition` | `DividerContentPosition` | get; set | 内容在分割线中的位置：Left / Center / Right。Horizontal 时决定短线段在左/两侧均衡/在右；Vertical 时 Left 映射为 Top、Right 映射为 Bottom。 |
| `Variant` | `DividerVariant` | get; set | 线型：Solid（实线）/ Dashed（虚线）/ Dotted（点线）。仅影响线段的 StrokeDashArray 呈现，不影响布局。 |

**依赖属性字段**（4 个，均与同名属性一一对应）：`OrientationProperty`、`ContentProperty`、`ContentPositionProperty`、`VariantProperty`


## `Av.Divider.Controls.DividerParts`

> 类 · 静态类

AvDivider 模板部件常量（文档 §6.4）。

| 字段 | 类型 | 说明 |
|---|---|---|
| `Root` | `string` | 模板根（Grid，行列定义由代码维护）。 |
| `LineStart` | `string` | 短侧线段（Shapes.Line，Horizontal 左侧 / Vertical 上侧）。 |
| `Content` | `string` | 内容承载（ContentPresenter）。 |
| `LineEnd` | `string` | 长侧线段（Shapes.Line，Horizontal 右侧 / Vertical 下侧）。 |


## `Av.Divider.Enums.DividerContentPosition`

> 枚举

内容在分割线中的位置。Vertical 方向下语义映射为 Top / Center / Bottom。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Left` | 0 | 靠左（Vertical 时 = 靠上，短线段在内容之前） |
| `Center` | 1 | 居中（两侧线段均衡） |
| `Right` | 2 | 靠右（Vertical 时 = 靠下，短线段在内容之后） |


## `Av.Divider.Enums.DividerOrientation`

> 枚举

分割线方向。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Horizontal` | 0 | 水平：从左到右的分割线，内容在中间 |
| `Vertical` | 1 | 垂直：从上到下的分割线，内容在中间 |


## `Av.Divider.Enums.DividerVariant`

> 枚举

分割线线型。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Solid` | 0 | 实线（默认，无虚线数组） |
| `Dashed` | 1 | 虚线（StrokeDashArray = 2,2） |
| `Dotted` | 2 | 点线（StrokeDashArray = 0.1,2 + Square 线帽） |


## `Av.Space.Controls.AvSpace`

> 类 · 继承自 `Avalonia.Controls.ItemsControl`

AvSpace：间距布局组件，继承自 Avalonia.Controls.ItemsControl，命名空间 Av.Space.Controls。 

为多个子元素提供统一间距（

AvSpace.Size

 四档）、可选换行（

AvSpace.Wrap

） 与元素间分隔符（

AvSpace.Split

）。继承 ItemsControl 的 

`ItemsSource`

 / 

`ItemTemplate`

 双数据入口（文档 §2.3），条目由自定义容器 

SpaceItemContainer

 承载（§6.2）， 面板为 

AvSpacePanel

（§6.3）。参考 Ant Design Space 与 Element Plus Space。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Size` | `SpaceSize` | get; set | 子元素间距档位：XS / SM / MD / LG，映射间距 4 / 8 / 16 / 24。驱动 :size-* 伪类；面板 Spacing 由 States.axaml 按伪类绑定对应令牌。 |
| `Direction` | `SpaceDirection` | get; set | 排列方向：Horizontal（水平，默认）/ Vertical（垂直）。驱动 :direction-* 伪类，同时由代码注入面板与各容器方向。 |
| `Wrap` | `bool` | get; set | 是否换行。true → 面板 Wrap = true，容器宽度不足时子元素自动换行；false → 单行/单列排列。驱动 :wrap 伪类。 |
| `Split` | `object` | get; set | 元素之间的分隔符内容（如 "\|"、图标、任意对象）。null → 不用分隔符；非 null 时每个非最后容器的 PART_Split 可见。 |

**依赖属性字段**（4 个，均与同名属性一一对应）：`SizeProperty`、`DirectionProperty`、`WrapProperty`、`SplitProperty`


## `Av.Space.Controls.AvSpacePanel`

> 类 · 继承自 `Avalonia.Controls.Panel`

AvSpacePanel：AvSpace 的条目面板（文档 §6.3），继承 Avalonia.Controls.Panel。 

支持 

AvSpacePanel.Direction

（排列方向）、

AvSpacePanel.Spacing

（元素间距，由 :size-* 样式 Setter 绑定令牌驱动）、 

AvSpacePanel.Wrap

（是否换行）。Wrap = false 时等价于带 Spacing 的 StackPanel； Wrap = true 时仿 WrapPanel 换行，行间距 = 行内间距 = Spacing。交叉轴对齐取子元素自身默认对齐 （Horizontal → VerticalAlignment=Center；Vertical → HorizontalAlignment=Left）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Direction` | `SpaceDirection` | get; set | 排列方向（Horizontal/Vertical），变化时重排。 |
| `Spacing` | `double` | get; set | 元素间距（行内），由 AvSpace 的 :size-* 选择器 Setter 绑定令牌（文档 §6.3，不经代码注入）。 |
| `Wrap` | `bool` | get; set | 是否换行：true → 主轴超宽/超高自动换行，行间距与行内间距同值。 |

**依赖属性字段**（3 个，均与同名属性一一对应）：`DirectionProperty`、`SpacingProperty`、`WrapProperty`


## `Av.Space.Controls.SpaceItemContainer`

> 类 · 继承自 `Avalonia.Controls.StackPanel`

SpaceItemContainer：AvSpace 的条目容器（文档 §6.2），继承 Avalonia.Controls.StackPanel。 

两个子元素：PART_Content（ContentPresenter，承载业务内容）+ PART_Split（Border > ContentPresenter， 承载分隔符）。容器自身 Spacing = Av.Double.Space.Split.Gap（内容 ↔ 分隔符间距）。 分隔符可见性规则 

`Split != null 且非最后一项`

 为逐容器代码逻辑（IsLastItem 是每个容器独立的实例状态）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `IsLastItem` | `bool` | get; set | 是否为最后一项（由 AvSpace 按容器索引维护，文档 §6.2）。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `SetContent(object item, IDataTemplate itemTemplate)` | `void` | 注入业务内容与数据模板（由 AvSpace 在 PrepareContainerForItemOverride 时调用）。 |
| `SetContentTemplate(IDataTemplate itemTemplate)` | `void` | 仅更新内容模板（ItemTemplate 变化时由 AvSpace 调用）。 |
| `SetSplit(object split)` | `void` | 注入分隔符内容（Split 变化 / 容器准备时由 AvSpace 调用）。 |
| `UpdateSplitVisibility(bool visible)` | `void` | 更新分隔符可见性（Split != null 且非最后一项时可见，文档 §6.2）。 |


## `Av.Space.Controls.SpaceItemContainerParts`

> 类 · 静态类

SpaceItemContainer 部件常量（文档 §6.4）。

| 字段 | 类型 | 说明 |
|---|---|---|
| `Content` | `string` | 业务内容承载（ContentPresenter，StackPanel 子项 0）。 |
| `Split` | `string` | 分隔符承载（Border，StackPanel 子项 1）。 |


## `Av.Space.Controls.SpaceParts`

> 类 · 静态类

AvSpace 模板部件常量（文档 §6.4）。 

控件本体即条目宿主（§6.1），无需 PART_ItemsHost 常量； 面板位于 ItemsPanelTemplate 内（x:Name = PART_Panel），经 

`ItemsPanelRoot`

 获取实例。

| 字段 | 类型 | 说明 |
|---|---|---|
| `Panel` | `string` | 条目面板（AvSpacePanel，ItemsPanelTemplate 内命名）。 |


## `Av.Space.Enums.SpaceDirection`

> 枚举

元素排列方向。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Horizontal` | 0 | 水平：元素从左到右，Split 在元素右侧 |
| `Vertical` | 1 | 垂直：元素从上到下，Split 在元素下方 |


## `Av.Space.Enums.SpaceSize`

> 枚举

子元素间距档位。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `XS` | 0 | 紧凑：间距 4 |
| `SM` | 1 | 小：间距 8（对应 antd small） |
| `MD` | 2 | 中（默认）：间距 16（对应 antd middle） |
| `LG` | 3 | 大：间距 24（对应 antd large） |


