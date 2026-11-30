# Av.Marker

## `Av.Marker.Controls.AvAvatar`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvAvatar 底色/文字合成与圆角裁剪（§2.4 / §12.2 / §13）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Source` | `IImage` | get; set |  |
| `Icon` | `Geometry` | get; set |  |
| `Text` | `object` | get; set |  |
| `Size` | `AvatarSize` | get; set |  |
| `Shape` | `AvatarShape` | get; set |  |
| `Color` | `IBrush` | get; set |  |

**依赖属性字段**（6 个，均与同名属性一一对应）：`SourceProperty`、`IconProperty`、`TextProperty`、`SizeProperty`、`ShapeProperty`、`ColorProperty`


## `Av.Marker.Controls.AvBadge`

> 类 · 继承自 `Avalonia.Controls.ContentControl`

AvBadge 附加属性模式（文档 §11）：把徽标「挂到任意控件右上角」而不侵入宿主视觉树、不改变宿主布局。 

OnHost 为启用开关 + 内容值；HostMax / HostDot / HostColor / HostOffset 为附加模式配置（等价控件同名属性）。 挂载走 

Avalonia.Controls.Primitives.AdornerLayer

：

`AdornerLayer.SetAdorner(host, badge)`

 关联到宿主，装饰层自动跟随宿主 移动/缩放（Avalonia 12 已移除 Add/Remove，改用 SetAdorner / SetAdorner(host, null)）；徽标实例关闭命中测试与 裁剪（半身外溢需要 

Avalonia.Controls.Primitives.AdornerLayer.SetIsClipEnabled(Avalonia.Visual,System.Boolean)

 = false，实测默认裁剪）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Value` | `object` | get; set |  |
| `Max` | `int` | get; set |  |
| `Dot` | `bool` | get; set |  |
| `Color` | `IBrush` | get; set |  |
| `Offset` | `Point` | get; set |  |
| `DisplayText` | `string` | get | 徽标显示文本（只读派生，§5.2）。 |
| `IsEmpty` | `bool` | get | 徽标是否为空态（只读派生）。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `GetOnHost(Control obj)` | `object` | 获取 AvBadge.OnHostProperty。 |
| `SetOnHost(Control obj, object value)` | `void` | 设置 AvBadge.OnHostProperty（null → 卸载徽标）。 |
| `GetHostMax(Control obj)` | `int` | 获取 AvBadge.HostMaxProperty。 |
| `SetHostMax(Control obj, int value)` | `void` | 设置 AvBadge.HostMaxProperty。 |
| `GetHostDot(Control obj)` | `bool` | 获取 AvBadge.HostDotProperty。 |
| `SetHostDot(Control obj, bool value)` | `void` | 设置 AvBadge.HostDotProperty。 |
| `GetHostColor(Control obj)` | `IBrush` | 获取 AvBadge.HostColorProperty。 |
| `SetHostColor(Control obj, IBrush value)` | `void` | 设置 AvBadge.HostColorProperty。 |
| `GetHostOffset(Control obj)` | `Point` | 获取 AvBadge.HostOffsetProperty。 |
| `SetHostOffset(Control obj, Point value)` | `void` | 设置 AvBadge.HostOffsetProperty。 |

**依赖属性字段**（12 个，均与同名属性一一对应）：`OnHostProperty`、`HostMaxProperty`、`HostDotProperty`、`HostColorProperty`、`HostOffsetProperty`、`ValueProperty`、`MaxProperty`、`DotProperty`、`ColorProperty`、`OffsetProperty`、`DisplayTextProperty`、`IsEmptyProperty`


## `Av.Marker.Controls.AvTag`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvTag 彩色外观合成与尺寸度量（文档 §12 / §10.1）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Content` | `object` | get; set |  |
| `Color` | `IBrush` | get; set |  |
| `IsClosable` | `bool` | get; set |  |
| `Variant` | `TagVariant` | get; set |  |
| `Size` | `TagSize` | get; set |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `Closed` | `EventHandler<RoutedEventArgs>` | 关闭事件（Bubble）。 |

**依赖属性字段**（5 个，均与同名属性一一对应）：`ContentProperty`、`ColorProperty`、`IsClosableProperty`、`VariantProperty`、`SizeProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `ClosedEvent` | `RoutedEvent<RoutedEventArgs>` | 关闭路由事件（Bubble，不携带额外数据，Avalonia.Interactivity.RoutedEventArgs）。 触发时机：IsClosable = true 时点击关闭按钮，或键盘聚焦关闭按钮后按 Enter / Space（原生 Button 保证）。 触发后行为（§4.1）：① 触发事件；② 若业务方设 e.Handled = true → 不做自动移除； ③ 否则尝试从逻辑父级自动移除；④ 移除失败 → 兜底 IsVisible = false。 |


## `Av.Marker.Controls.AvatarParts`

> 类 · 静态类

AvAvatar 模板部件常量（文档 §7.4）。

| 字段 | 类型 | 说明 |
|---|---|---|
| `Root` | `string` | 容器（Border）。 |
| `Image` | `string` | 图片（Image，:has-source 显示）。 |
| `Icon` | `string` | 图标（Path，:has-icon 显示）。 |
| `Text` | `string` | 文字（TextBlock，:has-text 显示）。 |


## `Av.Marker.Controls.BadgeParts`

> 类 · 静态类

AvBadge 模板部件常量（文档 §7.4）。

| 字段 | 类型 | 说明 |
|---|---|---|
| `Root` | `string` | 透明根（Grid）：内容 + 右上角徽标。 |
| `Content` | `string` | 被包裹内容（ContentPresenter；OnHost 模式为 null → 隐藏）。 |
| `Badge` | `string` | 徽标本体（Border）。 |
| `Text` | `string` | 徽标文字（TextBlock）。 |


## `Av.Marker.Controls.TagParts`

> 类 · 静态类

AvTag 模板部件常量（文档 §7.4）。

| 字段 | 类型 | 说明 |
|---|---|---|
| `Root` | `string` | 标签容器（Border）。 |
| `Content` | `string` | 内容呈现（ContentPresenter）。 |
| `CloseButton` | `string` | 关闭按钮（Button，:closable 时显示）。 |


## `Av.Marker.Enums.AvatarShape`

> 枚举

头像形状。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Circle` | 0 | 圆形（CornerRadius = 9999） |
| `Square` | 1 | 方形（圆角 = Av.Corner.Avatar.Corner，默认 6） |


## `Av.Marker.Enums.AvatarSize`

> 枚举

头像尺寸档位（联动容器直径/字号/图标尺寸，§10.3）。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `XS` | 0 | 特小：直径 24 |
| `SM` | 1 | 小：直径 32 |
| `MD` | 2 | 中（默认）：直径 40 |
| `LG` | 3 | 大：直径 48 |


## `Av.Marker.Enums.TagSize`

> 枚举

标签尺寸档位（联动高度/字号/关闭图标/内边距，§10.1）。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `XS` | 0 | 特小：高 18，字号 11 |
| `SM` | 1 | 小：高 22，字号 12 |
| `MD` | 2 | 中（默认）：高 26，字号 13 |
| `LG` | 3 | 大：高 32，字号 15 |


## `Av.Marker.Enums.TagVariant`

> 枚举

标签视觉变体。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Solid` | 0 | 实底：背景填满（默认主色实底 + 白字；彩色时背景 = Color） |
| `Outline` | 1 | 描边：透明底 + 边框（彩色时边框/文字 = Color） |
| `Soft` | 2 | 淡底：浅色底 + 细边（彩色时 Color 低透明度合成） |


