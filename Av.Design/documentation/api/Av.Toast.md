# Av.Toast

## `Av.Toast.Controls.AvToastHost`

> 类 · 继承自 `Avalonia.Controls.Panel`

AvToastHost：Toast 容器控件，继承自 Avalonia.Controls.Panel。 

挂载到 Window 的 Overlay 层，负责定位、堆叠、入出场动画调度。

通常由 

ToastService

 自动注入，也可手动放置在 XAML 中。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Position` | `ToastPosition` | get; set |  |
| `MaxCount` | `int` | get; set |  |
| `Spacing` | `double` | get; set |  |
| `OffsetX` | `double` | get; set |  |
| `OffsetY` | `double` | get; set |  |
| `Items` | `AvaloniaList<AvToastItem>` | get |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `ItemsChanged` | `EventHandler` | 当 Toast 列表变化时触发（添加或移除）。 |

**依赖属性字段**（6 个，均与同名属性一一对应）：`PositionProperty`、`MaxCountProperty`、`SpacingProperty`、`OffsetXProperty`、`OffsetYProperty`、`ItemsProperty`


## `Av.Toast.Controls.AvToastItem`

> 类 · 继承自 `Avalonia.Controls.ContentControl`

AvToastItem：单条 Toast 消息控件，继承自 Avalonia.Controls.ContentControl。 

承载图标 + 消息文字 + 关闭按钮 + 进度条的渲染，由 

ToastService

 自动创建和管理。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Message` | `string` | get; set |  |
| `Type` | `ToastType` | get; set |  |
| `Icon` | `object` | get; set |  |
| `ShowIcon` | `bool` | get; set |  |
| `Closable` | `bool` | get; set |  |
| `Duration` | `int` | get; set |  |
| `ShowProgress` | `bool` | get; set |  |
| `Position` | `ToastPosition` | get; set |  |
| `Size` | `ToastSize` | get; set |  |
| `IsPaused` | `bool` | get; set |  |
| `ToastId` | `string` | get; set |  |
| `EffectiveIcon` | `object` | get |  |
| `IsCountingDown` | `bool` | get |  |
| `RemainingTime` | `double` | get |  |
| `Progress` | `double` | get |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `Closed` | `EventHandler<ToastClosedEventArgs>` |  |
| `Paused` | `EventHandler<RoutedEventArgs>` |  |
| `Resumed` | `EventHandler<RoutedEventArgs>` |  |

**依赖属性字段**（15 个，均与同名属性一一对应）：`MessageProperty`、`TypeProperty`、`IconProperty`、`ShowIconProperty`、`ClosableProperty`、`DurationProperty`、`ShowProgressProperty`、`PositionProperty`、`SizeProperty`、`IsPausedProperty`、`ToastIdProperty`、`EffectiveIconProperty`、`IsCountingDownProperty`、`RemainingTimeProperty`、`ProgressProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `ClosedEvent` | `RoutedEvent<ToastClosedEventArgs>` | Toast 关闭后触发（无论自动关闭还是手动关闭）。 |
| `PausedEvent` | `RoutedEvent<RoutedEventArgs>` | 倒计时暂停时触发（鼠标悬停）。 |
| `ResumedEvent` | `RoutedEvent<RoutedEventArgs>` | 倒计时恢复时触发（鼠标离开）。 |


## `Av.Toast.Enums.ToastCloseReason`

> 枚举

Toast 关闭原因。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Timeout` | 0 | 自动关闭（倒计时结束） |
| `Click` | 1 | 用户点击关闭按钮 |
| `Manual` | 2 | 通过 ToastRef.Close() 手动关闭 |
| `Overflow` | 3 | 超出 MaxCount 被挤出 |
| `Clear` | 4 | ToastService.Clear() 清空 |


## `Av.Toast.Enums.ToastPosition`

> 枚举

Toast 弹出位置，6 种选择。 命名规则：垂直位置 + 水平对齐（Top = 顶部居中，TopLeft = 顶部左对齐，TopRight = 顶部右对齐）。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Top` | 0 | 顶部居中 |
| `TopLeft` | 1 | 顶部左对齐 |
| `TopRight` | 2 | 顶部右对齐 |
| `Bottom` | 3 | 底部居中 |
| `BottomLeft` | 4 | 底部左对齐 |
| `BottomRight` | 5 | 底部右对齐 |


## `Av.Toast.Enums.ToastSize`

> 枚举

Toast 尺寸变体。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `SM` | 0 | 小尺寸：Padding 8×12，FontSize 12，图标 14 |
| `MD` | 1 | 中尺寸：Padding 10×16，FontSize 13，图标 16（默认） |
| `LG` | 2 | 大尺寸：Padding 12×20，FontSize 14，图标 18 |


## `Av.Toast.Enums.ToastType`

> 枚举

Toast 消息类型，决定图标与颜色方案。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Info` | 0 | 信息提示（蓝色系） |
| `Success` | 1 | 成功提示（绿色系） |
| `Warning` | 2 | 警告提示（橙色系） |
| `Error` | 3 | 错误提示（红色系） |


## `Av.Toast.Events.ToastClosedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

Toast 关闭事件数据。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `ToastId` | `string` | get | 关闭的 Toast 唯一标识。 |
| `Type` | `ToastType` | get | 消息类型。 |
| `ClosedBy` | `ToastCloseReason` | get | 关闭原因。 |


## `Av.Toast.Services.ToastOptions`

> 类

Toast 显示配置。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Message` | `string` | get; set | 消息文字。 |
| `Type` | `ToastType` | get; set | 消息类型。默认 ToastType.Info。 |
| `Duration` | `int?` | get; set | 自动关闭毫秒数；null 使用全局默认。 |
| `Position` | `ToastPosition?` | get; set | 弹出位置；null 使用全局默认。 |
| `Size` | `ToastSize?` | get; set | 尺寸；null 使用全局默认。 |
| `Icon` | `object` | get; set | 自定义图标；null 使用类型默认图标。 |
| `ShowIcon` | `bool?` | get; set | 是否显示图标；null 使用全局默认。 |
| `Closable` | `bool?` | get; set | 是否可关闭；null 使用全局默认。 |
| `ShowProgress` | `bool?` | get; set | 是否显示进度条；null 使用全局默认。 |
| `OnClose` | `Action<ToastCloseReason>` | get; set | 关闭回调。 |


## `Av.Toast.Services.ToastRef`

> 类

ToastRef：Toast 实例引用，用于后续控制。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Id` | `string` | get | 唯一标识。 |
| `Type` | `ToastType` | get | 消息类型。 |
| `IsClosed` | `bool` | get; set | 是否已关闭。 |
| `OnClose` | `Task<ToastCloseReason>` | get | 等待 Toast 关闭（自动/手动均可）。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Close(ToastCloseReason reason)` | `void` | 手动关闭。 |


## `Av.Toast.Services.ToastService`

> 类 · 静态类

ToastService：静态服务类，提供 `Show` / `Success` / `Warning` / `Error` / `Info` 等便捷方法。 

使用前必须调用 

ToastService.Initialize(Avalonia.Controls.TopLevel)

 初始化。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `DefaultDuration` | `int` | get; set | 全局默认自动关闭毫秒数。默认 3000。 |
| `DefaultPosition` | `ToastPosition` | get; set | 全局默认弹出位置。默认 ToastPosition.Top。 |
| `DefaultClosable` | `bool` | get; set | 全局默认是否可关闭。默认 `true`。 |
| `DefaultShowIcon` | `bool` | get; set | 全局默认是否显示图标。默认 `true`。 |
| `DefaultShowProgress` | `bool` | get; set | 全局默认是否显示进度条。默认 `false`。 |
| `DefaultSize` | `ToastSize` | get; set | 全局默认尺寸。默认 ToastSize.MD。 |
| `MaxCount` | `int` | get; set | 全局最大堆叠数量。默认 5。 |
| `IsInitialized` | `bool` | get | 服务是否已初始化。 |
| `HasActiveToasts` | `bool` | get | 当前是否有 Toast 正在显示。 |
| `ActiveToastCount` | `int` | get | 当前所有位置的 Toast 总数。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Initialize(TopLevel topLevel)` | `void` | 初始化 ToastService，为指定 Avalonia.Controls.TopLevel 创建 Toast 容器。   在 App.axaml.cs 或 MainWindow 构造时调用一次。 |
| `Show(string message, ToastType type, int? duration, ToastPosition? position, ToastSize? size)` | `ToastRef` | 显示一条 Toast 消息。 |
| `Info(string message, int? duration, ToastPosition? position, ToastSize? size)` | `ToastRef` | 显示 Info 类型 Toast。 |
| `Success(string message, int? duration, ToastPosition? position, ToastSize? size)` | `ToastRef` | 显示 Success 类型 Toast。 |
| `Warning(string message, int? duration, ToastPosition? position, ToastSize? size)` | `ToastRef` | 显示 Warning 类型 Toast。 |
| `Error(string message, int? duration, ToastPosition? position, ToastSize? size)` | `ToastRef` | 显示 Error 类型 Toast。 |
| `Show(ToastOptions options)` | `ToastRef` | 使用完整配置显示一条 Toast。 |
| `Clear()` | `void` | 清空所有 Toast。 |
| `Clear(ToastPosition position)` | `void` | 清空指定位置的 Toast。 |
| `Destroy()` | `void` | 销毁服务（释放所有 Host）。 |


