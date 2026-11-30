# Av.Alert

## `Av.Alert.Controls.AlertParts`

> 类 · 静态类

AvAlert 模板部件常量（文档 §6.4）。

| 字段 | 类型 | 说明 |
|---|---|---|
| `Root` | `string` | 容器（Border，背景/边框/圆角/内边距，:type-* 覆盖）。 |
| `Accent` | `string` | 左强调条（Border，颜色 = 类型 Icon 色，:type-* 覆盖）。 |
| `Icon` | `string` | 类型图标（Path，Data 由代码按 Type 维护，ShowIcon 直绑显隐）。 |
| `Title` | `string` | 标题（ContentPresenter，:has-title 控制显隐）。 |
| `Description` | `string` | 正文（ContentPresenter，:has-description 控制显隐）。 |
| `Action` | `string` | 右侧操作区（ContentPresenter，:has-action 控制显隐）。 |
| `CloseButton` | `string` | 关闭按钮（Button，Closable 直绑显隐，点击 → Close()）。 |


## `Av.Alert.Controls.AvAlert`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvAlert：页面内联提示条（Inline Alert），命名空间 Av.Alert.Controls。 

用于在页面内容流中就地展示某类信息（表单校验错误汇总、页面顶部全局提示、保存成功提示等）。 可关闭（

AvAlert.Closable

）、可带类型图标（

AvAlert.ShowIcon

）、可带右侧操作区（

AvAlert.Action

）。 参考 Ant Design Alert / Element Plus Alert；关闭语义为「隐藏自身 + 触发 Closed 路由事件」（文档 §4）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Type` | `AlertType` | get; set | 提示类型：Info / Success / Warning / Error。决定成套配色（背景/边框/图标/左强调条）与默认图标几何。 变化时更新 `:type-*` 互斥伪类并刷新 PART_Icon.Data。默认 AlertType.Info。 |
| `Title` | `object` | get; set | 提示标题（object?，经 ContentPresenter 呈现：字符串 → 自动 TextBlock，也可传任意控件）。 `null` 时不渲染标题行（联动 `:has-title` 伪类）。 |
| `Description` | `object` | get; set | 提示正文（object?，可选），位于标题下方，自动换行。 `null` 时不渲染正文行（联动 `:has-description` 伪类）。与 AvAlert.Title 均 null 时仅显示图标 + 操作区/关闭按钮。 |
| `Closable` | `bool` | get; set | 是否显示关闭按钮。true 时渲染 PART_CloseButton（可聚焦），点击 → `Close()` → 触发 `Closed` 路由事件。 联动 `:closable` 伪类。默认 false（与 Ant Design / Element Plus 一致）。 |
| `ShowIcon` | `bool` | get; set | 是否显示类型图标（PART_Icon）。false 时隐藏图标、内容整体左移。 由模板 TemplateBinding 直绑控制，无伪类。默认 true。 |
| `Action` | `object` | get; set | 右侧操作区内容（object?，如「查看详情」按钮、链接文本），位于标题行右侧、关闭按钮左侧。 `null` 时不渲染操作区（联动 `:has-action` 伪类）。 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `Closed` | `EventHandler<RoutedEventArgs>` | 关闭后触发（点击关闭按钮 / 调用 `Close()` 均触发，Bubble 路由）。 父级可订阅以感知关闭（如隐藏宿主区块、恢复可再次提示的状态）。   注意：外部直接设置   `IsVisible = false`   不触发本事件（显隐由宿主控制，事件只表达「用户关闭意图」）。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Close()` | `void` | 关闭提示条：将 IsVisible 置为 false（内联空间塌陷，布局自然回收）并触发 `Closed`（Bubble）。   幂等：同一关闭周期内重复调用不重复触发   `Closed`  ；IsVisible == false 时直接返回。  重新显示：外部将 IsVisible 置回 true 即恢复，防重入标志自动复位，之后再次调用可再次触发   `Closed`  。 |

**依赖属性字段**（6 个，均与同名属性一一对应）：`TypeProperty`、`TitleProperty`、`DescriptionProperty`、`ClosableProperty`、`ShowIconProperty`、`ActionProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `ClosedEvent` | `RoutedEvent<RoutedEventArgs>` | 关闭后触发（点击关闭按钮 / 调用 `Close()` 均触发，Bubble 路由）。 父级可订阅以感知关闭（如隐藏宿主区块、恢复可再次提示的状态）。   注意：外部直接设置   `IsVisible = false`   不触发本事件（显隐由宿主控制，事件只表达「用户关闭意图」）。 |


## `Av.Alert.Controls.AvAlertIcons`

> 类 · 静态类

AvAlert 类型图标几何常量（文档 §6.3，描边型 24×24 视口，渲染时 Stretch=Uniform 缩放）。 

语义约定：Info=圆圈+i、Success=圆圈+对勾、Warning=三角+!、Error=圆圈+✕。

| 字段 | 类型 | 说明 |
|---|---|---|
| `Info` | `Geometry` | Info：圆圈 + i。 |
| `Success` | `Geometry` | Success：圆圈 + 对勾。 |
| `Warning` | `Geometry` | Warning：三角 + !。 |
| `Error` | `Geometry` | Error：圆圈 + ✕。 |
| `Close` | `Geometry` | 关闭按钮 × 图标（12 视口，Stroke=CloseIcon 色，StrokeThickness=1.5）。 |


## `Av.Alert.Controls.AvResult`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvResult：操作结果页（Result Page），命名空间 Av.Alert.Controls。 

用于整页/整块区域的操作结果呈现（支付成功页、404 页面、500 错误页、数据提交完成页）。 居中排版大图标 + 标题 + 描述 + 操作区（

AvResult.Extra

）。纯展示控件，无路由事件（文档 §4）。 参考 Ant Design Result / Element Plus Result。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Status` | `ResultStatus` | get; set | 结果状态：Success / Info / Warning / Error / 404 / 500。 决定默认大图标几何（AvResult.EffectiveIcon）与配色（`:status-*` 互斥伪类，6 个）。 AvResult.Icon == null 时按状态取默认几何。默认 ResultStatus.Success（与 Ant Design Result 一致）。 |
| `Title` | `object` | get; set | 结果标题（object?，如「支付成功」「页面不存在」），SemiBold 24px 居中。 `null` 时不渲染标题行（联动 `:has-title` 伪类）。 |
| `Description` | `object` | get; set | 结果描述（object?，可选），标题下方 14px 次级色，自动换行（最大宽度 `Av.Double.Result.MaxWidth`）。 `null` 时不渲染描述行（联动 `:has-description` 伪类）。 |
| `Icon` | `Geometry` | get; set | 自定义大图标几何（Geometry?）。非空时覆盖 Status 默认图标 （`EffectiveIcon = Icon ?? StatusDefaultGeometry(Status)`），颜色仍取当前 Status 的图标色。 联动 `:has-custom-icon` 伪类。 |
| `Extra` | `object` | get; set | 操作区内容（object?，按钮组等），位于描述下方居中。 `null` 时不渲染（联动 `:has-extra` 伪类）。 |
| `EffectiveIcon` | `Geometry` | get | 有效图标几何：`Icon ?? StatusDefaultGeometry(Status)`。 自定义图标（AvResult.Icon）非空时覆盖 Status 默认几何；颜色仍跟随 Status。 |

**依赖属性字段**（5 个，均与同名属性一一对应）：`StatusProperty`、`TitleProperty`、`DescriptionProperty`、`IconProperty`、`ExtraProperty`


## `Av.Alert.Controls.AvResultIcons`

> 类 · 静态类

AvResult 状态大图标几何常量（文档 §6.3）。 

前 4 套复用 

AvAlertIcons

（同一实例，保证引用相等可断言）；404/500 为本类独有。

| 字段 | 类型 | 说明 |
|---|---|---|
| `Success` | `Geometry` | Success：圆圈 + 对勾（复用 AvAlertIcons.Success）。 |
| `Info` | `Geometry` | Info：圆圈 + i（复用 AvAlertIcons.Info）。 |
| `Warning` | `Geometry` | Warning：三角 + !（复用 AvAlertIcons.Warning）。 |
| `Error` | `Geometry` | Error：圆圈 + ✕（复用 AvAlertIcons.Error）。 |
| `NotFound404` | `Geometry` | NotFound404：放大镜（圆圈 + 手柄）。 |
| `ServerError500` | `Geometry` | ServerError500：圆圈 + !。 |


## `Av.Alert.Controls.ResultParts`

> 类 · 静态类

AvResult 模板部件常量（文档 §6.4）。

| 字段 | 类型 | 说明 |
|---|---|---|
| `Root` | `string` | 内容容器（StackPanel，居中排版，Spacing/MaxWidth 令牌）。 |
| `Icon` | `string` | 大图标（Path，Data 由代码按 EffectiveIcon 维护，:status-* 覆盖描边色）。 |
| `Title` | `string` | 标题（ContentPresenter，:has-title 控制显隐）。 |
| `Description` | `string` | 描述（ContentPresenter，:has-description 控制显隐）。 |
| `Extra` | `string` | 操作区（ContentPresenter，:has-extra 控制显隐）。 |


## `Av.Alert.Enums.AlertType`

> 枚举

提示条类型，决定成套配色（背景/边框/图标/左强调条）与默认图标几何。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Info` | 0 | 信息（蓝色系，主色 Primary） |
| `Success` | 1 | 成功（绿色系 Success） |
| `Warning` | 2 | 警告（橙色系 Warning） |
| `Error` | 3 | 错误（红色系 Error） |


## `Av.Alert.Enums.ResultStatus`

> 枚举

结果页状态，决定默认大图标几何与配色。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Success` | 0 | 成功（绿色系 Success） |
| `Info` | 1 | 信息（蓝色系 Primary） |
| `Warning` | 2 | 警告（橙色系 Warning） |
| `Error` | 3 | 错误（红色系 Error） |
| `NotFound404` | 4 | 404 页面不存在（蓝色系 Primary + 放大镜图标） |
| `ServerError500` | 5 | 500 服务器错误（红色系 Error + 惊叹号圆圈图标） |


