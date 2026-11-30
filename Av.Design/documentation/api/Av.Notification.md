# Av.Notification

## `Av.Notification.Controls.AvNotification`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvNotification：单条通知卡片（标题 + 正文 + 可选关闭按钮）。 通常由 NotificationService 创建与管理；也可在 XAML 中直接声明并自行放入容器。

**备注**

供自定义样式使用的伪类：`:type-info|success|warning|error`。 AvNotification.Close 只触发 AvNotification.Closed 事件，不会把自身从父容器移除——移除由 NotificationService 挂的 AvNotification.Closed 处理器完成； 手动放置的实例需自行在 AvNotification.Closed 中移除自己。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Title` | `string` | get; set | 标题。 |
| `Message` | `string` | get; set | 正文文本。 |
| `Type` | `NotificationType` | get; set | 类型（语义色）。默认 NotificationType.Info。 |
| `ShowClose` | `bool` | get; set | 是否显示关闭按钮。默认 `true`。 |
| `Duration` | `int` | get; set | 自动关闭延时（毫秒）。默认 4500。仅作记录/绑定用途，实际关闭排定由 NotificationService 负责。 |
| `NotificationId` | `string` | get; set | 通知标识（由服务生成，形如 `notif_000001`）。 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `Closed` | `EventHandler<RoutedEventArgs>` | 关闭时触发（冒泡路由事件）。先由 AvNotification.Close 或模板里的关闭按钮触发。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Close()` | `void` | 关闭这条通知：触发 AvNotification.Closed（幂等，重复调用只生效一次）。 注意不会把自身移出父容器，见类型备注。 |

**依赖属性字段**（6 个，均与同名属性一一对应）：`TitleProperty`、`MessageProperty`、`TypeProperty`、`ShowCloseProperty`、`DurationProperty`、`NotificationIdProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `ClosedEvent` | `RoutedEvent<RoutedEventArgs>` | 关闭时触发（冒泡路由事件）。先由 AvNotification.Close 或模板里的关闭按钮触发。 |


## `Av.Notification.Enums.NotificationPlacement`

> 枚举

通知在宿主窗口中的出现位置（六方位）。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `TopRight` | 0 | 右上角（默认）。 |
| `TopLeft` | 1 | 左上角。 |
| `BottomRight` | 2 | 右下角。 |
| `BottomLeft` | 3 | 左下角。 |
| `Top` | 4 | 顶部居中。 |
| `Bottom` | 5 | 底部居中。 |


## `Av.Notification.Enums.NotificationType`

> 枚举

通知类型，决定语义色。对应伪类 `:type-*`。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Info` | 0 | 信息（默认）。 |
| `Success` | 1 | 成功。 |
| `Warning` | 2 | 警告。 |
| `Error` | 3 | 错误。 |


## `Av.Notification.Models.NotificationOptions`

> 类

`NotificationService.Show(NotificationOptions)` 的参数对象。

**备注**

当前版本未接入 Show 链路的成员：NotificationOptions.Content、NotificationOptions.Closable、 NotificationOptions.OnClose、NotificationOptions.OnClick——设置后不产生任何效果（AvNotification 也没有对应的属性或事件）。需要自定义内容或点击行为时，请直接实例化 AvNotification 自行放置与处理。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Content` | `object` | get; set | 【当前未生效】自定义内容。 |
| `Title` | `string` | get; set | 标题。 |
| `Message` | `string` | get; set | 正文文本。 |
| `Type` | `NotificationType` | get; set | 类型（语义色）。默认 NotificationType.Info。 |
| `Placement` | `NotificationPlacement` | get; set | 出现位置。默认 NotificationPlacement.TopRight。 |
| `Duration` | `int` | get; set | 自动关闭延时（毫秒）。默认 4500；`≤ 0` 表示不自动关闭，需用户点关闭按钮。 |
| `ShowClose` | `bool` | get; set | 是否显示关闭按钮。默认 `true`。 |
| `Closable` | `bool` | get; set | 【当前未生效】是否可关闭。 |
| `OnClose` | `Action` | get; set | 【当前未生效】关闭回调。 |
| `OnClick` | `Action` | get; set | 【当前未生效】点击回调。 |


## `Av.Notification.Services.NotificationService`

> 类 · 静态类

通知服务：应用级静态入口，把通知卡片按方位堆叠到宿主窗口的 OverlayLayer 上。

**备注**

未初始化就调用 NotificationService.Show(Av.Notification.Models.NotificationOptions) 会抛 System.InvalidOperationException。 容器挂在 OverlayLayer 上，因此窗口尚未就绪（取不到 OverlayLayer）时会延迟到 `TopLevel.Opened` 再建。

**示例**

```
             // 1. 初始化一次（传入主窗口或任意 TopLevel）
             NotificationService.Initialize(desktop.MainWindow!);
            
             // 2. 之后任意位置调用（可从后台线程调用，内部走 UI 线程）
             NotificationService.Success("保存成功");
             NotificationService.Error("保存失败", "网络不可用，请稍后重试");
             NotificationService.Show(new NotificationOptions
             {
                 Title = "提示", Message = "内容",
                 Type = NotificationType.Warning,
                 Placement = NotificationPlacement.BottomRight,
                 Duration = 0,              // 不自动关闭
             });
             
```

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `DefaultPlacement` | `NotificationPlacement` | get; set | 【当前未生效】默认出现位置——各 Show 重载的 placement 默认参数是 NotificationPlacement.TopRight 字面量，不读这个字段。 |
| `DefaultDuration` | `int` | get; set | 默认自动关闭延时（毫秒）。NotificationService.Show(System.String,System.String,Av.Notification.Enums.NotificationType,Av.Notification.Enums.NotificationPlacement,System.Nullable{System.Int32}) 未显式指定 duration 时使用。默认 4500。 |
| `DefaultShowClose` | `bool` | get; set | 【当前未生效】默认是否显示关闭按钮——NotificationOptions.ShowClose 自带默认值 `true`，不读这个字段。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Initialize(TopLevel topLevel)` | `void` | 绑定宿主并创建各方位容器。重复传入同一个 topLevel 立即返回； 换宿主会先 NotificationService.Destroy 再重建。窗口尚未就绪时会延迟到 Opened 后补建。 |
| `Show(string title, string message, NotificationType type, NotificationPlacement placement, int? duration)` | `void` | 弹出一条通知（标题 + 正文的快捷形式）。duration 为 `null` 时取 NotificationService.DefaultDuration。 |
| `Show(NotificationOptions options)` | `void` | 按参数对象弹出一条通知。需先 NotificationService.Initialize(Avalonia.Controls.TopLevel)；内部切到 UI 线程执行，可从后台线程调用。 |
| `Info(string title, string message)` | `void` | 信息通知。等价 `Show(title, message, NotificationType.Info)`。 |
| `Success(string title, string message)` | `void` | 成功通知。 |
| `Warning(string title, string message)` | `void` | 警告通知。 |
| `Error(string title, string message)` | `void` | 错误通知。 |
| `Clear()` | `void` | 立即清空所有正在显示的通知（不做关闭动画）。 |
| `Destroy()` | `void` | 解绑宿主并移除容器（换宿主或应用退出时调用）。 |


