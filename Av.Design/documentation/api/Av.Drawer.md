# Av.Drawer

## `Av.Drawer.Controls.AvDrawer`

> 类 · 继承自 `Avalonia.Controls.ContentControl`

AvDrawer：抽屉面板控件，继承自 Avalonia.Controls.ContentControl。 

从屏幕边缘滑入，承载自定义内容（表单/详情/筛选等）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Title` | `string` | get; set | 抽屉标题。 |
| `Placement` | `DrawerPlacement` | get; set | 弹出方位，默认右侧。 |
| `Size` | `double` | get; set | 抽屉宽度（左右方位）或高度（上下方位），默认 `378`。 |
| `IsOpen` | `bool` | get; set | 是否打开。 |
| `ShowCloseButton` | `bool` | get; set | 是否显示关闭按钮，默认 `true`。 |
| `CloseOnMask` | `bool` | get; set | 点击遮罩是否关闭，默认 `true`。 |
| `CloseOnEscape` | `bool` | get; set | 按 ESC 是否关闭，默认 `true`。 |
| `HasMask` | `bool` | get; set | 是否显示遮罩，默认 `true`。 |
| `IsPush` | `bool` | get; set | 是否推挤主内容，默认 `false`。 |
| `DrawerId` | `string` | get; set | 抽屉唯一标识。 |
| `HasTitle` | `bool` | get | 是否有标题（只读）。 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `Opened` | `EventHandler<RoutedEventArgs>` | 抽屉打开后触发的冒泡路由事件。 |
| `Closed` | `EventHandler<DrawerClosedEventArgs>` | 抽屉关闭后触发的冒泡路由事件。 |
| `Closing` | `EventHandler<DrawerClosingEventArgs>` | 抽屉即将关闭时触发的冒泡路由事件（可通过事件参数取消关闭）。 |

**依赖属性字段**（11 个，均与同名属性一一对应）：`TitleProperty`、`PlacementProperty`、`SizeProperty`、`IsOpenProperty`、`ShowCloseButtonProperty`、`CloseOnMaskProperty`、`CloseOnEscapeProperty`、`HasMaskProperty`、`IsPushProperty`、`DrawerIdProperty`、`HasTitleProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `OpenedEvent` | `RoutedEvent<RoutedEventArgs>` | 抽屉打开后触发。 |
| `ClosedEvent` | `RoutedEvent<DrawerClosedEventArgs>` | 抽屉关闭后触发。 |
| `ClosingEvent` | `RoutedEvent<DrawerClosingEventArgs>` | 抽屉即将关闭时触发（可取消）。 |


## `Av.Drawer.Controls.DrawerOverlay`

> 类 · 继承自 `Avalonia.Controls.Panel`

DrawerOverlay：抽屉遮罩层控件，继承自 Avalonia.Controls.Panel。 

挂载到 Window 的 Overlay 层，负责遮罩、焦点陷阱、ESC 关闭调度。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `MaskBrush` | `IBrush` | get; set | 遮罩画刷。 |
| `MaskClosable` | `bool` | get; set | 点击遮罩是否关闭抽屉，默认 `true`。 |
| `CurrentDrawer` | `AvDrawer` | get; set | 当前显示的抽屉。 |

**依赖属性字段**（3 个，均与同名属性一一对应）：`MaskBrushProperty`、`MaskClosableProperty`、`CurrentDrawerProperty`


## `Av.Drawer.Enums.DrawerCloseReason`

> 枚举

Drawer 关闭原因。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `CloseButton` | 0 | 用户点击关闭按钮 |
| `Mask` | 1 | 用户点击遮罩 |
| `Escape` | 2 | 用户按 ESC |
| `Manual` | 3 | 通过 DrawerRef.Close() 手动关闭 |
| `Clear` | 4 | DrawerService.Clear() 清空 |


## `Av.Drawer.Enums.DrawerPlacement`

> 枚举

Drawer 方向。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Left` | 0 | 从左侧滑入 |
| `Right` | 1 | 从右侧滑入 |
| `Top` | 2 | 从顶部滑入 |
| `Bottom` | 3 | 从底部滑入 |


## `Av.Drawer.Events.DrawerClosedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

Drawer 关闭事件数据。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `DrawerId` | `string` | get | 关闭的 Drawer 唯一标识。 |
| `CloseReason` | `DrawerCloseReason` | get | 关闭原因。 |


## `Av.Drawer.Events.DrawerClosingEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

Drawer 即将关闭事件数据（可取消）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Cancel` | `bool` | get; set | 是否取消关闭。 |


## `Av.Drawer.Models.DrawerOptions`

> 类

Drawer 配置选项。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Content` | `object` | get; set | 抽屉内容。 |
| `Title` | `string` | get; set | 抽屉标题。 |
| `Placement` | `DrawerPlacement?` | get; set | 方向；null 使用全局默认。 |
| `Size` | `double?` | get; set | 宽度/高度；null 使用全局默认。 |
| `CloseOnMask` | `bool?` | get; set | 点击遮罩是否关闭；null 使用全局默认。 |
| `CloseOnEscape` | `bool?` | get; set | 按 ESC 是否关闭；null 使用全局默认。 |
| `HasMask` | `bool?` | get; set | 是否显示遮罩；null 使用全局默认。 |
| `IsPush` | `bool?` | get; set | 是否推挤主内容；null 使用全局默认。 |
| `ShowCloseButton` | `bool?` | get; set | 是否显示关闭按钮；null 使用全局默认。 |


## `Av.Drawer.Services.DrawerRef`

> 类

DrawerRef：抽屉引用，用于手动关闭。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `DrawerId` | `string` | get | 抽屉唯一标识。 |
| `Task` | `Task` | get | 等待抽屉关闭。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Close()` | `void` | 手动关闭抽屉。 |


## `Av.Drawer.Services.DrawerService`

> 类 · 静态类

DrawerService：静态服务类，提供 `ShowAsync` / `CloseAsync` 等异步方法。 

使用前必须调用 

DrawerService.Initialize(Avalonia.Controls.TopLevel)

 初始化。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `DefaultPlacement` | `DrawerPlacement` | get; set | 全局默认方向。默认 DrawerPlacement.Right。 |
| `DefaultSize` | `double` | get; set | 全局默认宽度/高度。默认 378。 |
| `DefaultCloseOnMask` | `bool` | get; set | 全局默认点击遮罩关闭。默认 `true`。 |
| `DefaultCloseOnEscape` | `bool` | get; set | 全局默认 ESC 关闭。默认 `true`。 |
| `DefaultHasMask` | `bool` | get; set | 全局默认显示遮罩。默认 `true`。 |
| `DefaultShowCloseButton` | `bool` | get; set | 全局默认显示关闭按钮。默认 `true`。 |
| `IsInitialized` | `bool` | get | 服务是否已初始化。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Initialize(TopLevel topLevel)` | `void` | 初始化 DrawerService，为指定 Avalonia.Controls.TopLevel 创建遮罩层。 |
| `ShowAsync(object content, string title, DrawerPlacement? placement, double? size, bool? closeOnMask, bool? closeOnEscape)` | `Task` | 显示抽屉。 |
| `ShowAsync(DrawerOptions options)` | `Task` | 使用完整配置显示抽屉。 |
| `Close()` | `void` | 关闭当前抽屉。 |
| `Clear()` | `void` | 关闭所有抽屉。 |
| `Destroy()` | `void` | 销毁服务（释放遮罩层）。 |


