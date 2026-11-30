# Av.Tooltip

## `Av.Tooltip.Controls.AvTooltip`

> 类 · 静态类

AvTooltip 附加属性服务：为任意 Avalonia.Controls.Control 添加悬浮提示。 

通过 

`avt:AvTooltip.Content="提示文字"`

 即可生效，无需修改宿主控件模板。

内部自动创建 

AvTooltipPopup

 并管理其生命周期、定位、显示/隐藏时序。

| 方法 | 返回 | 说明 |
|---|---|---|
| `GetContent(Control obj)` | `object` | 读取目标控件上的提示内容附加属性值（AvTooltip.ContentProperty）。默认 `null`；提示实际显示的 内容为"内容 ?? AvTooltip.TipProperty"，即 AvTooltip.ContentProperty 为 `null` 时回退到 Tip。 |
| `SetContent(Control obj, object value)` | `void` | 写入目标控件的提示内容（AvTooltip.ContentProperty）。`null` = 隐藏并解绑该控件的提示 （停止监听宿主事件、取消延迟计时器）；非 `null` = 附加并刷新内容，正在显示时文字即时更新。 `string` 按文本渲染，其他对象由内容呈现器（ContentPresenter）渲染。 |
| `GetPlacement(Control obj)` | `TooltipPlacement` | 读取目标控件上的弹出方位附加属性值（AvTooltip.PlacementProperty）。未显式设置时为注册默认值 TooltipPlacement.Top；可选 12 种（方向 + 对齐）。 |
| `SetPlacement(Control obj, TooltipPlacement value)` | `void` | 写入目标控件的弹出方位（TooltipPlacement）：`Top`/`Bottom`/`Left`/`Right` 为居中，其余取值为对应边的左/右或顶/底对齐。提示正在显示时立即按新方位重新定位；未显示时仅记录，下次显示生效。 |
| `GetShowDelay(Control obj)` | `int` | 读取目标控件上的显示延迟附加属性值（毫秒，AvTooltip.ShowDelayProperty）。默认 300； `0` 表示悬停进入即显示，不等待。 |
| `SetShowDelay(Control obj, int value)` | `void` | 写入目标控件的显示延迟（毫秒）。`0` 或负值一律按"立即显示"处理（内部以 <= 0 判定，不做夹取）； 延迟等待期间鼠标离开会取消待发显示。若此刻正有一个"待发显示"计时器在等，改值会立即按新延迟重排 （改为 `0`/负值则立即显示）。仅作用于 TooltipTrigger.Hover 悬停路径——`Focus` 模式 获得焦点是立即显示的。 |
| `GetHideDelay(Control obj)` | `int` | 读取目标控件上的隐藏延迟附加属性值（毫秒，AvTooltip.HideDelayProperty）。默认 100； `0` 表示鼠标离开即隐藏，不等待。 |
| `SetHideDelay(Control obj, int value)` | `void` | 写入目标控件的隐藏延迟（毫秒）。`0` 或负值一律按"立即隐藏"处理；延迟等待期间鼠标重新进入会 取消待发隐藏（已显示的提示保持显示）。若此刻正有一个"待发隐藏"计时器在等，改值会立即按新延迟重排 （改为 `0`/负值则立即隐藏）。仅作用于 TooltipTrigger.Hover 悬停路径——`Focus` 模式 失去焦点是立即隐藏的。 |
| `GetTrigger(Control obj)` | `TooltipTrigger` | 读取目标控件上的触发模式附加属性值（AvTooltip.TriggerProperty）。未显式设置时为注册默认值 TooltipTrigger.Hover。 |
| `SetTrigger(Control obj, TooltipTrigger value)` | `void` | 写入目标控件的触发模式（TooltipTrigger）：`Hover` = 鼠标进入/离开（受显示/隐藏延迟 约束）；`Focus` = 键盘/点击聚焦获得与失去焦点（立即显示/隐藏）；`Manual` = 不监听宿主事件，仅由 AvTooltip.IsOpenProperty 驱动。切换时立即重订阅宿主事件，但不会主动隐藏当时已显示的提示。 |
| `GetIsOpen(Control obj)` | `bool` | 读取目标控件上的提示打开状态附加属性值（AvTooltip.IsOpenProperty）。默认 `false`；显示/隐藏时 由内部管理器同步写入，因此在 `Hover`/`Focus` 模式下可当作只读状态读取。 |
| `SetIsOpen(Control obj, bool value)` | `void` | 写入目标控件的提示打开状态。`true` 仅在 TooltipTrigger.Manual 模式下触发显示 （`Hover`/`Focus` 模式下被忽略，显示与否由宿主事件决定）；`false` 在任何模式下都立即隐藏并取消 待发计时器。内容为空（AvTooltip.ContentProperty 与 AvTooltip.TipProperty 均为 `null`）时置 `true` 也不会显示。 |
| `GetShowArrow(Control obj)` | `bool` | 读取目标控件上的箭头显示附加属性值（AvTooltip.ShowArrowProperty）。默认 `true`。 |
| `SetShowArrow(Control obj, bool value)` | `void` | 写入目标控件是否显示气泡箭头。置 `false` 时气泡不绘制箭头，且显示时不再为箭头额外留出 2px 间距 （气泡更贴近目标）；提示正在显示时即时切换。 |
| `GetHorizontalOffset(Control obj)` | `double` | 读取目标控件上的水平偏移附加属性值（像素，AvTooltip.HorizontalOffsetProperty）。默认 0，正值向右。 |
| `SetHorizontalOffset(Control obj, double value)` | `void` | 写入目标控件的水平偏移（像素，正值向右）。同时作用于弹出层定位与气泡内箭头的水平位置； 显示中修改会覆盖"显示瞬间为箭头叠加的 2px 间距"（下次显示恢复），AvTooltip.ShowArrowProperty 为 `false` 时本就不叠加该间距。 |
| `GetVerticalOffset(Control obj)` | `double` | 读取目标控件上的垂直偏移附加属性值（像素，AvTooltip.VerticalOffsetProperty）。默认 0，正值向下。 |
| `SetVerticalOffset(Control obj, double value)` | `void` | 写入目标控件的垂直偏移（像素，正值向下）。同时作用于弹出层定位与气泡内箭头的垂直位置； 显示中修改会覆盖"显示瞬间为箭头叠加的 2px 间距"（下次显示恢复），AvTooltip.ShowArrowProperty 为 `false` 时本就不叠加该间距。 |
| `GetSize(Control obj)` | `TooltipSize` | 读取目标控件上的尺寸变体附加属性值（AvTooltip.SizeProperty）。未显式设置时为注册默认值 TooltipSize.MD（内边距 6px / 字号 13；`SM` = 4px / 12、`LG` = 8px / 14，由主题按 `:size-sm`/`:size-md`/`:size-lg` 伪类套用）。 |
| `SetSize(Control obj, TooltipSize value)` | `void` | 写入目标控件的尺寸变体（TooltipSize）。提示正在显示时即时切换内边距与字号。 |
| `GetMaxWidth(Control obj)` | `double` | 读取目标控件上的最大宽度附加属性值（像素，AvTooltip.MaxWidthProperty）。默认 300（与主题令牌 `Av.Double.Tooltip.MaxWidth` 同值）；`NaN` = 不限制宽度（值原样透传给弹出层，不做兜底换算）。 |
| `SetMaxWidth(Control obj, double value)` | `void` | 写入目标控件的最大宽度（像素），超出后提示文本换行。提示正在显示时即时生效； `NaN` = 不限制宽度。 |
| `GetTip(Control obj)` | `object` | 读取目标控件上的 Tip 附加属性值（AvTooltip.TipProperty，与 Avalonia 内置 `ToolTip.Tip` 语义一致的 迁移别名）。默认 `null`。 |
| `SetTip(Control obj, object value)` | `void` | 写入目标控件的 Tip 内容。仅在 为 null 时作为提示内容回退生效 （Content 非 `null` 时本属性被忽略）；置 `null` 且 Content 亦为 `null` 时隐藏并解绑提示。 |

**依赖属性字段**（12 个，均与同名属性一一对应）：`ContentProperty`、`PlacementProperty`、`ShowDelayProperty`、`HideDelayProperty`、`TriggerProperty`、`IsOpenProperty`、`ShowArrowProperty`、`HorizontalOffsetProperty`、`VerticalOffsetProperty`、`SizeProperty`、`MaxWidthProperty`、`TipProperty`


## `Av.Tooltip.Controls.AvTooltipPopup`

> 类 · 继承自 `Avalonia.Controls.ContentControl`

AvTooltipPopup：Tooltip 弹出层控件，继承自 Avalonia.Controls.ContentControl。 

承载实际渲染（背景 + 箭头 + 内容），由 

AvTooltip

 附加属性服务自动创建和管理。

也可独立使用（设置 

AvTooltipPopup.Target

 + 

AvTooltipPopup.IsOpen

）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Placement` | `TooltipPlacement` | get; set |  |
| `ShowArrow` | `bool` | get; set |  |
| `HorizontalOffset` | `double` | get; set |  |
| `VerticalOffset` | `double` | get; set |  |
| `Size` | `TooltipSize` | get; set |  |
| `MaxWidth` | `double` | get; set |  |
| `IsOpen` | `bool` | get; set |  |
| `Target` | `Control` | get; set |  |
| `ActualPlacement` | `TooltipPlacement` | get |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `Opened` | `EventHandler<RoutedEventArgs>` |  |
| `Closed` | `EventHandler<RoutedEventArgs>` |  |
| `PlacementChanged` | `EventHandler<TooltipPlacementChangedEventArgs>` |  |

**依赖属性字段**（9 个，均与同名属性一一对应）：`PlacementProperty`、`ShowArrowProperty`、`HorizontalOffsetProperty`、`VerticalOffsetProperty`、`SizeProperty`、`MaxWidthProperty`、`IsOpenProperty`、`TargetProperty`、`ActualPlacementProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `OpenedEvent` | `RoutedEvent<RoutedEventArgs>` | Tooltip 弹出显示后触发。 |
| `ClosedEvent` | `RoutedEvent<RoutedEventArgs>` | Tooltip 隐藏后触发。 |
| `PlacementChangedEvent` | `RoutedEvent<TooltipPlacementChangedEventArgs>` | 实际弹出方位变化时触发（自动翻转场景）。 |


## `Av.Tooltip.Enums.TooltipPlacement`

> 枚举

Tooltip 弹出方位，12 种选择。 命名规则：方向 + 对齐（Top = 垂直居中对齐，TopLeft = 左对齐，TopRight = 右对齐）。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Top` | 0 | 上方居中 |
| `TopLeft` | 1 | 上方左对齐 |
| `TopRight` | 2 | 上方右对齐 |
| `Bottom` | 3 | 下方居中 |
| `BottomLeft` | 4 | 下方左对齐 |
| `BottomRight` | 5 | 下方右对齐 |
| `Right` | 6 | 右侧居中 |
| `RightTop` | 7 | 右侧顶部对齐 |
| `RightBottom` | 8 | 右侧底部对齐 |
| `Left` | 9 | 左侧居中 |
| `LeftTop` | 10 | 左侧顶部对齐 |
| `LeftBottom` | 11 | 左侧底部对齐 |


## `Av.Tooltip.Enums.TooltipSize`

> 枚举

Tooltip 尺寸变体。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `SM` | 0 | 小尺寸：Padding 4×4，FontSize 12 |
| `MD` | 1 | 中尺寸：Padding 6×6，FontSize 13（默认） |
| `LG` | 2 | 大尺寸：Padding 8×8，FontSize 14 |


## `Av.Tooltip.Enums.TooltipTrigger`

> 枚举

Tooltip 触发模式。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Hover` | 0 | 鼠标悬停触发（默认） |
| `Focus` | 1 | 键盘聚焦触发（Tab / 点击聚焦后显示） |
| `Manual` | 2 | 手动控制（通过 IsOpen 附加属性代码触发） |


## `Av.Tooltip.Events.TooltipPlacementChangedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

AvTooltipPopup.PlacementChanged 路由事件数据， 携带旧/新实际弹出方位。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldPlacement` | `TooltipPlacement` | get | 之前的实际方位。 |
| `NewPlacement` | `TooltipPlacement` | get | 当前的实际方位。 |


