# Av.Dialog

## `Av.Dialog.Controls.AvDialog`

> 类 · 继承自 `Avalonia.Controls.ContentControl`

AvDialog：自定义内容对话框控件，继承自 Avalonia.Controls.ContentControl。 

承载用户自定义内容（表单/确认/详情等），由 

DialogService

 自动创建和管理。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Title` | `string` | get; set | 对话框标题。 |
| `ShowCloseButton` | `bool` | get; set | 是否显示关闭按钮，默认 `true`。 |
| `CloseOnMask` | `bool` | get; set | 点击遮罩是否关闭，默认 `true`。 |
| `CloseOnEscape` | `bool` | get; set | 按 ESC 是否关闭，默认 `true`。 |
| `Size` | `DialogSize` | get; set | 尺寸变体，默认 DialogSize.MD。 |
| `Buttons` | `IList<DialogButton>` | get; set | 底部按钮集合。 |
| `DefaultButton` | `DialogResult?` | get; set | 默认聚焦按钮（回车触发）。 |
| `CancelButton` | `DialogResult?` | get; set | ESC 触发的按钮，默认 DialogResult.Cancel。 |
| `IsOpen` | `bool` | get; set | 是否打开。 |
| `DialogId` | `string` | get; set | 对话框唯一标识。 |
| `HasTitle` | `bool` | get | 是否有标题（只读）。 |
| `HasButtons` | `bool` | get | 是否有底部按钮（只读）。 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `Opened` | `EventHandler<RoutedEventArgs>` | 对话框打开后触发的冒泡路由事件。 |
| `Closed` | `EventHandler<DialogClosedEventArgs>` | 对话框关闭后触发的冒泡路由事件。 |
| `Closing` | `EventHandler<DialogClosingEventArgs>` | 对话框即将关闭时触发的冒泡路由事件（可通过事件参数取消关闭）。 |

**依赖属性字段**（12 个，均与同名属性一一对应）：`TitleProperty`、`ShowCloseButtonProperty`、`CloseOnMaskProperty`、`CloseOnEscapeProperty`、`SizeProperty`、`ButtonsProperty`、`DefaultButtonProperty`、`CancelButtonProperty`、`IsOpenProperty`、`DialogIdProperty`、`HasTitleProperty`、`HasButtonsProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `OpenedEvent` | `RoutedEvent<RoutedEventArgs>` | 对话框打开后触发。 |
| `ClosedEvent` | `RoutedEvent<DialogClosedEventArgs>` | 对话框关闭后触发。 |
| `ClosingEvent` | `RoutedEvent<DialogClosingEventArgs>` | 对话框即将关闭时触发（可取消）。 |


## `Av.Dialog.Controls.AvMessageBox`

> 类 · 继承自 `Av.Dialog.Controls.AvDialog`

AvMessageBox：消息对话框控件，继承自 AvDialog。 

提供预设模板（Info/Warning/Error/Question）+ 按钮组（OK/Cancel/Yes/No），简化常见确认/提示场景。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Message` | `string` | get; set |  |
| `Type` | `MessageBoxType` | get; set |  |
| `Icon` | `object` | get; set |  |
| `ShowIcon` | `bool` | get; set |  |
| `MessageBoxButtons` | `MessageBoxButtons` | get; set |  |
| `EffectiveIcon` | `object` | get |  |
| `EffectiveTitle` | `string` | get |  |
| `EffectiveButtons` | `IList<DialogButton>` | get |  |

**依赖属性字段**（8 个，均与同名属性一一对应）：`MessageProperty`、`TypeProperty`、`IconProperty`、`ShowIconProperty`、`MessageBoxButtonsProperty`、`EffectiveIconProperty`、`EffectiveTitleProperty`、`EffectiveButtonsProperty`


## `Av.Dialog.Controls.DialogOverlay`

> 类 · 继承自 `Avalonia.Controls.Panel`

DialogOverlay：对话框遮罩层控件，继承自 Avalonia.Controls.Panel。 

挂载到 Window 的 Overlay 层，负责遮罩、焦点陷阱、ESC 关闭调度。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `MaskBrush` | `IBrush` | get; set |  |
| `MaskClosable` | `bool` | get; set |  |
| `CurrentDialog` | `AvDialog` | get; set |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `MaskClick` | `EventHandler<RoutedEventArgs>` | 遮罩被点击时触发的冒泡路由事件。 |

**依赖属性字段**（3 个，均与同名属性一一对应）：`MaskBrushProperty`、`MaskClosableProperty`、`CurrentDialogProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `MaskClickEvent` | `RoutedEvent<RoutedEventArgs>` | 遮罩点击事件。 |


## `Av.Dialog.Enums.DialogCloseReason`

> 枚举

Dialog 关闭原因。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Button` | 0 | 用户点击按钮 |
| `CloseButton` | 1 | 用户点击关闭按钮 |
| `Mask` | 2 | 用户点击遮罩 |
| `Escape` | 3 | 用户按 ESC |
| `Manual` | 4 | 通过 DialogRef.Close() 手动关闭 |
| `Clear` | 5 | DialogService.Clear() 清空 |


## `Av.Dialog.Enums.DialogResult`

> 枚举

Dialog 关闭结果。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `None` | 0 | 无结果（未响应） |
| `OK` | 1 | 确定 |
| `Cancel` | 2 | 取消 |
| `Yes` | 4 | 是 |
| `No` | 8 | 否 |
| `Close` | 16 | 关闭（点击 X / ESC / 遮罩） |


## `Av.Dialog.Enums.DialogSize`

> 枚举

Dialog 尺寸变体。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `SM` | 0 | 小尺寸：宽度 320px |
| `MD` | 1 | 中尺寸：宽度 480px（默认） |
| `LG` | 2 | 大尺寸：宽度 640px |
| `FullWidth` | 3 | 全宽：宽度 90% 最大 800px |


## `Av.Dialog.Enums.MessageBoxButtons`

> 枚举

MessageBox 按钮组配置。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `OK` | 0 | 仅确定按钮 |
| `OKCancel` | 1 | 确定 + 取消 |
| `YesNo` | 2 | 是 + 否 |
| `YesNoCancel` | 3 | 是 + 否 + 取消 |


## `Av.Dialog.Enums.MessageBoxType`

> 枚举

MessageBox 消息类型，决定图标与颜色方案。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Info` | 0 | 信息提示（蓝色图标） |
| `Warning` | 1 | 警告提示（橙色图标） |
| `Error` | 2 | 错误提示（红色图标） |
| `Question` | 3 | 询问确认（蓝色问号图标） |


## `Av.Dialog.Events.DialogClosedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

Dialog 关闭事件数据。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `DialogId` | `string` | get | 关闭的 Dialog 唯一标识。 |
| `Result` | `DialogResult` | get | 用户响应结果。 |
| `CloseReason` | `DialogCloseReason` | get | 关闭原因。 |


## `Av.Dialog.Events.DialogClosingEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

Dialog 即将关闭事件数据（可取消）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Result` | `DialogResult` | get; set | 拟定的响应结果。 |
| `Cancel` | `bool` | get; set | 是否取消关闭。 |


## `Av.Dialog.Models.DialogButton`

> 类

Dialog 按钮配置。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Text` | `string` | get; set | 按钮文本。 |
| `Result` | `DialogResult` | get; set | 点击后返回的结果。 |
| `IsPrimary` | `bool` | get; set | 是否为主按钮（高亮显示）。 |
| `Command` | `ICommand` | get; set | 点击时执行的命令（可选）。 |
| `CommandParameter` | `object` | get; set | 命令参数。 |


## `Av.Dialog.Models.DialogOptions`

> 类

自定义内容对话框配置。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Content` | `object` | get; set | 对话框内容（自定义控件/文字等）。 |
| `Title` | `string` | get; set | 对话框标题。 |
| `Size` | `DialogSize?` | get; set | 尺寸变体；null 使用全局默认。 |
| `CloseOnMask` | `bool?` | get; set | 点击遮罩是否关闭；null 使用全局默认。 |
| `CloseOnEscape` | `bool?` | get; set | 按 ESC 是否关闭；null 使用全局默认。 |
| `Buttons` | `IList<DialogButton>` | get; set | 按钮集合。 |
| `DefaultButton` | `DialogResult?` | get; set | 默认聚焦按钮（回车触发）。 |
| `CancelButton` | `DialogResult?` | get; set | ESC 触发的按钮。 |
| `ShowCloseButton` | `bool?` | get; set | 是否显示关闭按钮；null 使用全局默认。 |


## `Av.Dialog.Models.MessageBoxOptions`

> 类

消息对话框配置。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Message` | `string` | get; set | 消息文字。 |
| `Type` | `MessageBoxType` | get; set | 消息类型。默认 MessageBoxType.Info。 |
| `Buttons` | `MessageBoxButtons` | get; set | 按钮组配置。默认 MessageBoxButtons.OK。 |
| `Title` | `string` | get; set | 对话框标题；null 使用类型默认标题。 |
| `Icon` | `object` | get; set | 自定义图标，覆盖默认类型图标。 |
| `ShowIcon` | `bool?` | get; set | 是否显示图标；null 使用全局默认。 |
| `Size` | `DialogSize?` | get; set | 尺寸变体；null 使用全局默认。 |
| `CloseOnMask` | `bool?` | get; set | 点击遮罩是否关闭；null 使用全局默认。 |
| `CloseOnEscape` | `bool?` | get; set | 按 ESC 是否关闭；null 使用全局默认。 |


## `Av.Dialog.Services.DialogRef`

> 类

DialogRef：对话框引用，用于手动关闭或等待结果。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `DialogId` | `string` | get | 对话框唯一标识。 |
| `Task` | `Task<DialogResult>` | get | 等待用户响应，返回 DialogResult。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Close(DialogResult result)` | `void` | 手动关闭对话框并返回指定结果。 |


## `Av.Dialog.Services.DialogService`

> 类 · 静态类

DialogService：静态服务类，提供 `ShowAsync` / `ShowMessageAsync` / `ConfirmAsync` / `AlertAsync` 等异步方法。 

使用前必须调用 

DialogService.Initialize(Avalonia.Controls.TopLevel)

 初始化。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `DefaultSize` | `DialogSize` | get; set | 全局默认尺寸。默认 DialogSize.MD。 |
| `DefaultCloseOnMask` | `bool` | get; set | 全局默认点击遮罩关闭。默认 `true`。 |
| `DefaultCloseOnEscape` | `bool` | get; set | 全局默认 ESC 关闭。默认 `true`。 |
| `DefaultShowCloseButton` | `bool` | get; set | 全局默认显示关闭按钮。默认 `true`。 |
| `IsInitialized` | `bool` | get | 服务是否已初始化。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Initialize(TopLevel topLevel)` | `void` | 初始化 DialogService，为指定 Avalonia.Controls.TopLevel 创建遮罩层。   在 App.axaml.cs 或 MainWindow 构造时调用一次。 |
| `ShowAsync(object content, string title, DialogSize? size, bool? closeOnMask, bool? closeOnEscape)` | `Task<DialogResult>` | 显示自定义内容对话框。 |
| `ShowAsync(DialogOptions options)` | `Task<DialogResult>` | 使用完整配置显示自定义内容对话框。 |
| `ShowMessageAsync(string message, MessageBoxType type, MessageBoxButtons buttons, string title)` | `Task<DialogResult>` | 显示消息对话框。 |
| `ShowMessageAsync(MessageBoxOptions options)` | `Task<DialogResult>` | 使用完整配置显示消息对话框。 |
| `AlertAsync(string message, string title)` | `Task<DialogResult>` | 显示提示对话框（仅确定按钮）。 |
| `ConfirmAsync(string message, string title)` | `Task<bool>` | 显示确认对话框（是/否按钮），返回是否确认。 |
| `WarnAsync(string message, string title)` | `Task<DialogResult>` | 显示警告对话框。 |
| `ErrorAsync(string message, string title)` | `Task<DialogResult>` | 显示错误对话框。 |
| `Clear()` | `void` | 关闭所有对话框。 |
| `Destroy()` | `void` | 销毁服务（释放遮罩层）。 |


