# Av.Notification 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-08-12
> **状态**: 已完成（Task D7.1）
> **相关任务**: `组件开发后续计划.md` § Phase D · 组件 D7 · Task D7.1 ~ D7.2
> **参考蓝本**: [Av.Toast.md](./Av.Toast.md) / [Av.Drawer.md](./Av.Drawer.md)

---

## 目录

1. [概述](#1-概述)
2. [属性列表](#2-属性列表)
3. [枚举类型](#3-枚举类型)
4. [路由事件](#4-路由事件)
5. [主题资源令牌](#5-主题资源令牌)
6. [模板结构](#6-模板结构)
7. [伪类映射](#7-伪类映射)
8. [键盘交互](#8-键盘交互)
9. [焦点链](#9-焦点链)
10. [主题 token](#10-主题-token)
11. [Placement / Duration / Type](#11-placement--duration--type)
12. [NotificationService API 设计](#12-notificationservice-api-设计)
13. [容器结构与堆叠规则](#13-容器结构与堆叠规则)
14. [生命周期与自动关闭](#14-生命周期与自动关闭)
15. [与 Toast 的差异](#15-与-toast-的差异)
16. [无障碍（Accessibility）](#16-无障碍accessibility)
17. [与 FormItem 集成契约](#17-与-formitem-集成契约)
18. [单元测试矩阵](#18-单元测试矩阵)
19. [Demo 区规划](#19-demo-区规划)
20. [常见问题](#20-常见问题)
21. [版本历史](#21-版本历史)

---

## 1. 概述

`Av.Notification` 程序集提供**服务驱动**的通知（Notification）组件，包含 2 个核心类型：

- **`NotificationService`**：静态服务类，命名空间 `Av.Notification.Services`。提供 `Initialize` / `Show` / `Info` / `Success` / `Warning` / `Error` / `Clear` / `Destroy` 等方法，负责在 `TopLevel` 的 Overlay 层创建容器并按位置投递通知。
- **`AvNotification`**：单条通知控件，继承自 `TemplatedControl`，命名空间 `Av.Notification.Controls`。承载图标 + 标题 + 正文 + 关闭按钮的渲染，由 `NotificationService` 自动创建和管理。

组件提供 4 种通知类型（Info / Success / Warning / Error）、6 种弹出位置（TopRight / TopLeft / BottomRight / BottomLeft / Top / Bottom）、可配置自动关闭时长（默认 4500ms，`0` 表示不自动关闭）、可配置关闭按钮显隐。所有样式均通过 `DynamicResource` 引用主题令牌，支持 Light/Dark 主题动态切换。

> **技术栈**：程序集 `Av.Notification.csproj` 目标框架 `net10.0`，引用 `Avalonia 12.0.5`（版本由解决方案根目录 `Directory.Packages.props` 的中央包版本管理统一为 `12.0.5`）。`Themes/**` 以 `AvaloniaResource` 方式内嵌（`avares://Av.Notification/Themes/...`）。

> **与 Toast 的关键差异**（详见 [§15](#15-与-toast-的差异)）：
> 1. **信息密度**：Notification 带标题 + 正文 + 类型图标；Toast 仅图标 + 单行消息
> 2. **停留时长**：Notification 默认 4500ms 且支持长时间停留（`Duration=0`）；Toast 默认 3000ms、轻量易逝
> 3. **API 面**：Notification 的快捷方法为 `Info(title, message)`（必传标题），全部返回 `void`；Toast 返回 `ToastRef` 可后续控制/等待
> 4. **意图**：Notification 用于需要用户关注/阅读的通知（标题 + 详情）；Toast 用于操作结果的即时轻反馈

### 核心能力

- **服务驱动**：`NotificationService.Success("保存成功", "文件已保存到本地")` 一行代码调用
- **4 种类型**：Info / Success / Warning / Error，各有专属图标与类型背景/边框
- **6 种位置**：TopRight / TopLeft / BottomRight / BottomLeft / Top / Bottom
- **自动关闭**：`Duration` 默认 4500ms；`0` 表示不自动关闭，需手动关闭
- **关闭按钮**：`ShowClose` 控制显示/隐藏（默认显示）
- **类型变体**：4 种类型通过伪类切换类型专属背景色 + 边框色 + 图标
- **自动清理**：通知关闭后自动从容器移除，无需手动处理
- **主题动态切换**：所有画刷/阴影通过 `DynamicResource` 引用令牌，Light/Dark 自动映射
- **零 XAML 声明**：使用方无需在 XAML 中放置任何宿主控件

### 视觉概览

```
┌──────────────────────────────────────────────────────────────┐
│                                              ┌────────────┐  │
│                                              │ 成功通知   ×│  │  ← AvNotification（Success，右上角）
│                                              │ 操作已成功 │  │
│                                              └────────────┘  │
│                                              ┌────────────┐  │
│                                              │ 信息通知   ×│  │  ← AvNotification（Info，右上角）
│                                              │ 这是一条…  │  │
│                                              └────────────┘  │
└──────────────────────────────────────────────────────────────┘
                                                            ↑ Panel(ZIndex=1200) 内 TopRight StackPanel

单条通知结构：
┌────────────────────────────────────────┐
│ [Icon] 标题（SemiBold 15px）        [×] │  ← PART_Root（Border，圆角 8 + 阴影）
│        正文（Wrap，次级色）             │
└────────────────────────────────────────┘
```

---

## 2. 属性列表

### 2.1 AvNotification 控件属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Title` | `string?` | `null` | 通知标题，显示于图标右侧（SemiBold 15px） |
| `Message` | `string?` | `null` | 通知正文，自动换行，显示于标题下方 |
| `Type` | `NotificationType` | `Info` | 通知类型：Info / Success / Warning / Error，决定图标、类型背景与边框 |
| `ShowClose` | `bool` | `true` | 是否显示关闭按钮（绑定模板 `PART_CloseButton` 的 `IsVisible`） |
| `Duration` | `int` | `4500` | 自动关闭毫秒数；`0` 表示不自动关闭，需手动关闭 |
| `NotificationId` | `string?` | `null` | 唯一标识，由 `NotificationService` 自动生成（格式 `notif_XXXXXX`） |

### 2.2 样式默认值（来自 Notification.Template.axaml 的 Style Setter，非 StyledProperty 默认值）

| 属性 | 值 | 说明 |
|------|-----|------|
| `Background` | `{DynamicResource Av.Brush.Notification.Bg}` | 通知背景色 |
| `BorderBrush` | `{DynamicResource Av.Brush.Notification.Border}` | 通知边框色 |
| `BorderThickness` | `1` | 边框厚度 |
| `CornerRadius` | `8` | 圆角 |
| `Padding` | `16` | 内边距 |
| `MinWidth` | `300` | 最小宽度 |
| `MaxWidth` | `400` | 最大宽度 |
| `FontSize` | `14` | 正文基准字号（标题 15px 在模板内单独设置） |
| `BoxShadow` | `{DynamicResource Av.BoxShadows.Notification}` | 阴影（模板内 `PART_Root` 上设置） |

### 2.3 NotificationOptions 配置类属性（`Av.Notification.Models`）

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Content` | `object?` | `null` | 自定义内容。**预留字段**：当前服务/控件实现未消费（D7.2 后续版本接入） |
| `Title` | `string?` | `null` | 通知标题（已接入） |
| `Message` | `string?` | `null` | 通知正文（已接入） |
| `Type` | `NotificationType` | `Info` | 通知类型（已接入） |
| `Placement` | `NotificationPlacement` | `TopRight` | 弹出位置（已接入） |
| `Duration` | `int` | `4500` | 自动关闭毫秒数（已接入） |
| `ShowClose` | `bool` | `true` | 是否显示关闭按钮（已接入） |
| `Closable` | `bool` | `true` | 是否可关闭。**预留字段**：当前未消费，关闭能力由 `ShowClose` 控制 |
| `OnClose` | `Action?` | `null` | 关闭回调。**预留字段**：当前未消费 |
| `OnClick` | `Action?` | `null` | 点击回调（规划用于操作按钮组）。**预留字段**：当前未消费 |

### 2.4 NotificationService 配置属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `DefaultPlacement` | `NotificationPlacement` | `TopRight` | 全局默认弹出位置 |
| `DefaultDuration` | `int` | `4500` | 全局默认自动关闭毫秒数 |
| `DefaultShowClose` | `bool` | `true` | 全局默认是否显示关闭按钮 |

> **注意**：与 Toast 的 `ToastService` 不同，NotificationService 未提供 `IsInitialized` 公开属性；初始化状态通过 `_topLevel` 内部字段跟踪，`Show` 未初始化时会抛异常（见 §12）。

---

## 3. 枚举类型

### 3.1 NotificationType

```csharp
/// <summary>
/// 通知类型，决定图标与颜色方案。
/// </summary>
public enum NotificationType
{
    /// <summary>信息通知（蓝色系）</summary>
    Info,
    /// <summary>成功通知（绿色系）</summary>
    Success,
    /// <summary>警告通知（橙色系）</summary>
    Warning,
    /// <summary>错误通知（红色系）</summary>
    Error
}
```

### 3.2 NotificationPlacement

```csharp
/// <summary>
/// 通知弹出位置，6 种选择。
/// </summary>
public enum NotificationPlacement
{
    /// <summary>右上角（默认）</summary>
    TopRight,
    /// <summary>左上角</summary>
    TopLeft,
    /// <summary>右下角</summary>
    BottomRight,
    /// <summary>左下角</summary>
    BottomLeft,
    /// <summary>顶部居中</summary>
    Top,
    /// <summary>底部居中</summary>
    Bottom
}
```

> **与 Toast 的位置枚举差异**：Toast 的 `ToastPosition` 顺序为 Top / TopLeft / TopRight / Bottom / BottomLeft / BottomRight（顶部优先）；Notification 的 `NotificationPlacement` 顺序为 TopRight / TopLeft / BottomRight / BottomLeft / Top / Bottom（右上角优先），且默认值即 `TopRight`。

---

## 4. 路由事件

### AvNotification 路由事件

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `Closed` | Bubble | `RoutedEventArgs` | 通知关闭后触发（自动关闭 / 点击关闭按钮 / 调用 `Close()` / `Clear()` 均触发） |

> **与 Toast 的差异**：`Closed` 事件直接使用 `RoutedEventArgs`，未携带关闭原因（Toast 的 `ToastClosedEventArgs` 含 `ToastId` / `Type` / `ClosedBy`）。`NotificationService` 内部订阅该事件以从容器移除通知。

### 关闭途径汇总

| 关闭途径 | 触发机制 |
|----------|----------|
| 点击关闭按钮 | `PART_CloseButton` 的 `Click` → `Close()` |
| 自动关闭 | `AutoCloseAsync`：`Task.Delay(Duration)` 后 `Close()` |
| 手动调用 | `AvNotification.Close()`（幂等，`_isClosed` 防重入） |
| 批量清空 | `NotificationService.Clear()`（直接清空容器，不逐个触发 `Closed`） |

---

## 5. 主题资源令牌

### 5.1 画刷令牌（Av.Brush.Notification.*，由 NotificationRule 自动映射）

| 令牌键 | Light 默认 | Dark 默认 | 说明 |
|--------|-----------|----------|------|
| `Av.Brush.Notification.Bg` | `#FFFFFF` | `palette:Neutral:800` | 通知背景色 |
| `Av.Brush.Notification.Border` | `palette:Neutral:200` | `palette:Neutral:700` | 通知边框色 |
| `Av.Brush.Notification.Title` | `palette:Neutral:900` | `palette:Neutral:50` | 标题文字颜色 |
| `Av.Brush.Notification.Message` | `palette:Neutral:600` | `palette:Neutral:300` | 正文文字颜色（次级） |
| `Av.Brush.Notification.CloseIcon` | `palette:Neutral:400` | `palette:Neutral:400` | 关闭按钮图标颜色 |
| `Av.Brush.Notification.IconInfo` | `palette:Primary:500` | `palette:Primary:400` | Info 类型图标颜色 |
| `Av.Brush.Notification.IconSuccess` | `palette:Success:500` | `palette:Success:400` | Success 类型图标颜色 |
| `Av.Brush.Notification.IconWarning` | `palette:Warning:500` | `palette:Warning:400` | Warning 类型图标颜色 |
| `Av.Brush.Notification.IconError` | `palette:Error:500` | `palette:Error:400` | Error 类型图标颜色 |
| `Av.Brush.Notification.Type.Info.Background` | `palette:Primary:50` | `palette:Primary:900` | Info 类型背景色 |
| `Av.Brush.Notification.Type.Info.Border` | `palette:Primary:200` | `palette:Primary:700` | Info 类型边框色 |
| `Av.Brush.Notification.Type.Success.Background` | `palette:Success:50` | `palette:Success:900` | Success 类型背景色 |
| `Av.Brush.Notification.Type.Success.Border` | `palette:Success:200` | `palette:Success:700` | Success 类型边框色 |
| `Av.Brush.Notification.Type.Warning.Background` | `palette:Warning:50` | `palette:Warning:900` | Warning 类型背景色 |
| `Av.Brush.Notification.Type.Warning.Border` | `palette:Warning:200` | `palette:Warning:700` | Warning 类型边框色 |
| `Av.Brush.Notification.Type.Error.Background` | `palette:Error:50` | `palette:Error:900` | Error 类型背景色 |
| `Av.Brush.Notification.Type.Error.Border` | `palette:Error:200` | `palette:Error:700` | Error 类型边框色 |

### 5.2 阴影令牌（Av.BoxShadows.Notification）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.BoxShadows.Notification` | BoxShadow | `0 4 12 0 #1A000000` | 通知卡片阴影（水平偏移 0 / 垂直偏移 4 / 模糊 12 / 扩展 0 / 色 #1A000000） |

> **令牌来源**：以上键值来自 `Themes/tokens/notification.toml`（scoped 状态清单）与 `Av.Theme/Semantic/Rules/NotificationRule.cs` 的 Light/Dark 分支映射，运行时由语义规则自动生成，禁止在模板中硬编码颜色。模板仅通过 `DynamicResource` 引用。

---

## 6. 模板结构

### 6.1 AvNotification 模板（Notification.Template.axaml）

```
AvNotification (TemplatedControl)
└── PART_Root (Border)                              ← 背景/边框/圆角/内边距/阴影（BoxShadow=Av.BoxShadows.Notification）
    └── Grid ColumnDefinitions="Auto,*,Auto"
        ├── PART_Icon (PathIcon)                    ← Col 0；20×20，Margin 0,0,12,0，Top 对齐；
        │                                             Foreground=Av.Brush.Notification.IconInfo；
        │                                             默认 Data 为 info circle，类型样式按伪类覆盖 Data+Foreground
        ├── Grid.Column=1 → StackPanel Spacing="4"
        │   ├── PART_Title (TextBlock)              ← 标题；Text={TemplateBinding Title}；SemiBold 15px；Av.Brush.Notification.Title
        │   └── PART_Message (TextBlock)            ← 正文；Text={TemplateBinding Message}；TextWrapping=Wrap；Av.Brush.Notification.Message
        └── Grid.Column=2 → PART_CloseButton (Button) ← 20×20，Padding=0，Background=Transparent，BorderThickness=0，
                                                         IsVisible={TemplateBinding ShowClose}，Top 对齐，Margin 8,0,0,0；
                                                         内含 Viewbox 12×12 + Path（× 图标，Fill=Av.Brush.Notification.CloseIcon）
```

### 6.2 类型变体样式（基于伪类选择器）

| 选择器 | 作用 |
|--------|------|
| `local\|AvNotification:type-info` | 背景 → `Av.Brush.Notification.Type.Info.Background`；边框 → `Type.Info.Border`；图标 Foreground → `IconInfo`（保留默认 Data） |
| `local\|AvNotification:type-success` | 背景/边框 → Success 类型令牌；图标 Foreground → `IconSuccess`，Data 覆盖为 check circle |
| `local\|AvNotification:type-warning` | 背景/边框 → Warning 类型令牌；图标 Foreground → `IconWarning`，Data 覆盖为 warning triangle |
| `local\|AvNotification:type-error` | 背景/边框 → Error 类型令牌；图标 Foreground → `IconError`，Data 覆盖为 error circle |

### 6.3 Generic.axaml

```xml
<Styles ...>
  <StyleInclude Source="avares://Av.Notification/Themes/Notification.Template.axaml"/>
</Styles>
```

> **PART 常量说明**：与 Drawer/Toast 不同，当前代码**未定义** PART 常量类，`OnApplyTemplate` 中直接以字符串 `"PART_CloseButton"` 查找（`e.NameScope.Find<Button>("PART_CloseButton")`）。PART 名称：`PART_Root` / `PART_Icon` / `PART_Title` / `PART_Message` / `PART_CloseButton`。代码仅对 `PART_CloseButton` 有逻辑依赖（订阅 `Click`），其余 PART 由模板自身承载样式，控件逻辑不引用。

---

## 7. 伪类映射

### AvNotification 伪类

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:type-info` | `Type == NotificationType.Info` | Info 类型背景/边框 + info circle 图标（默认） |
| `:type-success` | `Type == NotificationType.Success` | Success 类型背景/边框 + check circle 图标 |
| `:type-warning` | `Type == NotificationType.Warning` | Warning 类型背景/边框 + warning triangle 图标 |
| `:type-error` | `Type == NotificationType.Error` | Error 类型背景/边框 + error circle 图标 |

> 伪类更新逻辑：`TypeProperty.Changed` 静态类处理器 + 构造函数中调用 `UpdatePseudoClasses()`，通过 `PseudoClasses.Set(":type-info", Type == ...)` 等四条语句同步。类型伪类**互斥**（同一时刻仅一个为 true）。

> **注意**：当前实现**没有** `:entering` / `:leaving` 动画伪类（Notification 暂未实现入出场动画，与 Toast 不同），也没有 `:has-title` / `:closable` 等派生伪类（标题与关闭按钮的显隐分别由模板绑定与 `IsVisible` 直接控制）。

---

## 8. 键盘交互

| 按键 | 行为 |
|------|------|
| `Space` / `Enter` | 关闭按钮 `PART_CloseButton` 为标准 `Button`，获得焦点后按 Space/Enter 触发 `Click` → `Close()` |

> **当前实现限制**：未实现 ESC 全局关闭、Tab 焦点陷阱、方向键导航等键盘交互（与 Toast 相同，通知默认不抢焦点）。`AvNotification` 未重写 `OnKeyDown`，焦点管理完全依赖控件默认行为。

---

## 9. 焦点链

通知组件**不参与主焦点链**。设计原则：

1. `AvNotification` 默认不自动获得焦点（`TemplatedControl` 默认 `Focusable=false`），出现/消失不打断用户当前操作
2. `PART_CloseButton` 为标准按钮，仅当用户主动 Tab 到通知区域时才可获得焦点
3. 通知自动关闭不触发 `GotFocus` / `LostFocus` 事件
4. 无焦点陷阱：Tab 可正常离开通知区域

> 规划项：当接入操作按钮组（`NotificationOptions.OnClick` / 按钮组）后，需评估按钮组的焦点可达性与 `AutomationProperties` 标注（见 §16）。

---

## 10. 主题 token

### notification.toml 完整结构（`Themes/tokens/notification.toml`）

```toml
# Notification scoped visual states

[[tokens]]
name = "Notification"
scoped = true
states = [
  "Bg", "Border", "Title", "Message", "CloseIcon",
  "IconInfo", "IconSuccess", "IconWarning", "IconError",
  "Type.Info.Background", "Type.Info.Border",
  "Type.Success.Background", "Type.Success.Border",
  "Type.Warning.Background", "Type.Warning.Border",
  "Type.Error.Background", "Type.Error.Border"
]

[[tokens]]
name = "BoxShadows"
kind = "boxshadow"
values = ["Notification=0 4 12 0 #1A000000"]
```

> **scoped 状态清单说明**：`Notification` 为 scoped 令牌，`states` 中的每一项在运行时由语义规则推导为完整资源键 `Av.Brush.Notification.<State>`（例如 `Bg` → `Av.Brush.Notification.Bg`），Light/Dark 值由 `NotificationRule` 提供（见 §5.1）。`BoxShadows` 为非 scoped 令牌，推导为 `Av.BoxShadows.Notification`。

---

## 11. Placement / Duration / Type

### 11.1 Placement 布局

| Placement | 水平对齐 | 垂直位置 | 容器内面板定位 |
|-----------|----------|----------|----------------|
| TopRight | Right | Top | 右上角（默认） |
| TopLeft | Left | Top | 左上角 |
| BottomRight | Right | Bottom | 右下角 |
| BottomLeft | Left | Bottom | 左下角 |
| Top | Center | Top | 顶部居中 |
| Bottom | Center | Bottom | 底部居中 |

> 定位实现：`NotificationService.EnsureContainer()` 为每个 Placement 创建一个 `StackPanel`（`Spacing=12`，`Margin=16,50,16,16`），按上表设置 `HorizontalAlignment` / `VerticalAlignment` 后加入一个覆盖全窗口的 `Panel`（`ZIndex=1200`），该 `Panel` 挂载到 `TopLevel` 的 Overlay 层。所有对齐由布局系统完成，无手动坐标计算。

### 11.2 Duration 规格

| Duration | 行为 |
|----------|------|
| `> 0` | 显示 `Duration` 毫秒后自动关闭（`Task.Delay` + UI 线程 `Close()`） |
| `0` | 不自动关闭，只能点击关闭按钮或调用 `Clear()` 关闭 |
| 未指定（`Show` 的 `duration` 参数为 `null`） | 使用 `NotificationService.DefaultDuration`（默认 4500） |

> **与 Toast 差异**：Toast 支持 `-1` 表示"使用全局默认"、`ShowProgress` 进度条、悬停暂停倒计时；Notification 均无这些机制，`duration=null` 时直接取全局默认值。

### 11.3 Type 视觉方案

| Type | 图标形状 | 图标色（Light/Dark） | 类型背景（Light/Dark） | 类型边框（Light/Dark） |
|------|----------|----------------------|------------------------|------------------------|
| Info | info circle（圆圈 + i） | Primary:500 / Primary:400 | Primary:50 / Primary:900 | Primary:200 / Primary:700 |
| Success | check circle（圆圈 + ✓） | Success:500 / Success:400 | Success:50 / Success:900 | Success:200 / Success:700 |
| Warning | warning triangle（三角 + !） | Warning:500 / Warning:400 | Warning:50 / Warning:900 | Warning:200 / Warning:700 |
| Error | error circle（圆圈 + ✕） | Error:500 / Error:400 | Error:50 / Error:900 | Error:200 / Error:700 |

> **实现方式**：4 种类型通过 `:type-*` 伪类切换模板样式。Info 为默认态（模板内置图标 Data），Success / Warning / Error 由模板中对应的类型样式覆盖 `PathIcon` 的 `Data` 与 `Foreground`。类型专属背景/边框始终生效（区别于 Toast 的可选"带色背景模式"）。

---

## 12. NotificationService API 设计

`NotificationService` 为静态类（`Av.Notification.Services`），所有方法返回 `void`（无 ToastRef 等价物）。

### 12.1 初始化

```csharp
// 在 MainWindow 的 Opened 事件中调用一次（与 Toast/Dialog/Drawer 服务并列）
public partial class MainWindow : Window
{
    private void OnOpened(object? sender, EventArgs e)
    {
        NotificationService.Initialize(this);
    }
}
```

**签名与语义**：

```csharp
public static void Initialize(TopLevel topLevel)
```

- 同一 `TopLevel` 重复调用直接返回（幂等）
- 传入**不同** `TopLevel` 时先执行 `Destroy()` 再重新初始化（同一时刻仅支持一个宿主，区别于 Toast 的多 Window 独立 Host）
- 订阅 `TopLevel.Opened` 事件，在窗口打开后创建容器（`EnsureContainer`）
- 容器：`Panel { HorizontalAlignment=Stretch, VerticalAlignment=Stretch, ZIndex=1200 }`，内含 6 个按 Placement 对齐的 `StackPanel`（`Spacing=12`，`Margin=16,50,16,16`），挂载到 `OverlayLayer.GetOverlayLayer(topLevel)`

### 12.2 Show 方法族

```csharp
// 基础方法（参数化）
public static void Show(string? title, string? message, NotificationType type = NotificationType.Info,
    NotificationPlacement placement = NotificationPlacement.TopRight, int? duration = null)

// 配置式方法（NotificationOptions）
public static void Show(NotificationOptions options)
```

**行为说明**：

1. 未初始化（`_topLevel == null`）时 `Show` 抛出 `InvalidOperationException`，消息为 `"NotificationService 未初始化。请先调用 NotificationService.Initialize(topLevel)。"`
2. 通过 `Dispatcher.UIThread.Post` 投递到 UI 线程执行
3. 创建 `AvNotification`，`NotificationId = $"notif_{++_idCounter:D6}"`（如 `notif_000001`），并按 `options` 设置 `Title` / `Message` / `Type` / `ShowClose` / `Duration`
4. 订阅 `Closed` 事件 → `RemoveNotification`（从对应 Placement 面板移除）
5. 添加到 `options.Placement` 对应的 `StackPanel`
6. 若 `Duration > 0`，调用 `AutoCloseAsync`（`Task.Delay(Duration)` 后 UI 线程 `Close()`）

> **当前消费范围**：`Show(NotificationOptions)` 仅应用 `Title` / `Message` / `Type` / `ShowClose` / `Duration` / `Placement` 六个字段；`Content` / `Closable` / `OnClose` / `OnClick` 为预留字段，当前实现未消费（见 §2.3）。

### 12.3 快捷方法

```csharp
public static void Info(string title, string? message = null)
public static void Success(string title, string? message = null)
public static void Warning(string title, string? message = null)
public static void Error(string title, string? message = null)
```

- 均等价于 `Show(title, message, NotificationType.Xxx)`，使用全局默认 `Placement` / `Duration` / `ShowClose`
- **注意**：`title` 为必填参数（与 Toast 的 `Info(string message, ...)` 消息必填不同），无 `duration` / `placement` 参数——需要自定义时长/位置时请改用 `Show` 或 `NotificationOptions`

### 12.4 全局操作

```csharp
// 清空所有位置的通知（直接清空各 StackPanel 的 Children，不逐个触发 Closed 事件）
public static void Clear()

// 销毁服务：从 Overlay 层移除容器，清空面板字典与内部状态
public static void Destroy()
```

### 12.5 调用示例

```csharp
// ① 参数化：默认右上角、默认 4500ms
NotificationService.Info("信息通知", "这是一条普通的消息通知");

// ② 快捷方法（示例来自 Demo ViewModel）
NotificationService.Success("成功通知", "操作已成功完成");
NotificationService.Warning("警告通知", "请注意，这是一条警告信息");
NotificationService.Error("错误通知", "发生了一个错误");

// ③ 自定义位置 + 时长
NotificationService.Show("系统维护", "服务将于今晚 22:00 升级", NotificationType.Warning,
    NotificationPlacement.BottomRight, duration: 10000);

// ④ 长时间停留（不自动关闭）
NotificationService.Show(new NotificationOptions
{
    Title = "版本更新",
    Message = "新版本 v2.0 已发布，请前往下载中心查看更新日志。",
    Type = NotificationType.Info,
    Placement = NotificationPlacement.TopRight,
    Duration = 0,   // 0 = 不自动关闭，需用户点击关闭按钮
});

// ⑤ 清空
NotificationService.Clear();
```

### 12.6 与 ToastService 的 API 差异速查

| 能力 | NotificationService | ToastService |
|------|---------------------|--------------|
| 返回引用（ToastRef） | ❌（全部 `void`） | ✅ `ToastRef`（Close / OnClose / IsClosed） |
| 便捷方法签名 | `Info(title, message?)` 标题必填 | `Info(message, duration?, position?, size?)` 消息必填 |
| 自定义时长/位置参数 | 仅 `Show` 重载支持 | 便捷方法直接支持 |
| `IsInitialized` 公开属性 | ❌ | ✅ |
| 多 Window 支持 | ❌（单 TopLevel，重初始化先 Destroy） | ✅（`ConditionalWeakTable` 每 TopLevel 独立） |
| 悬停暂停 / 进度条 | ❌ | ✅ |
| MaxCount 堆叠上限 | ❌ | ✅（默认 5） |
| `Clear(placement)` 按位置清空 | ❌（仅全局 `Clear()`） | ✅ |

---

## 13. 容器结构与堆叠规则

### 13.1 容器结构（由 NotificationService 内部创建，无公开宿主控件类型）

```
TopLevel (Window)
└── OverlayLayer
    └── _container (Panel, ZIndex=1200, Stretch/Stretch)
        ├── StackPanel (TopRight)   ← HorizontalAlignment=Right, VerticalAlignment=Top
        ├── StackPanel (TopLeft)    ← Left / Top
        ├── StackPanel (BottomRight)← Right / Bottom
        ├── StackPanel (BottomLeft) ← Left / Bottom
        ├── StackPanel (Top)        ← Center / Top
        └── StackPanel (Bottom)     ← Center / Bottom
            └── AvNotification (×N) ← Spacing=12 垂直堆叠
```

> 与 Toast 的 `AvToastHost` 公开控件不同，Notification 的容器为服务内部字段 `_container` / `_placementPanels`（`Dictionary<NotificationPlacement, StackPanel>`），不对外暴露，也不支持手动放置在 XAML 中。

### 13.2 堆叠规则

1. **同位置追加**：新通知添加到对应 `StackPanel.Children` 末尾（垂直堆叠，间距 12）
2. **方向**：Top 系面板从上往下堆叠，Bottom 系面板从下往上堆叠（由 `VerticalAlignment` 决定生长方向）
3. **无上限**：当前实现无 MaxCount 限制，不挤出不满足的旧通知
4. **自动清理**：通知 `Closed` 后由 `RemoveNotification` 从面板移除
5. **偏移**：容器整体 `Margin=16,50,16,16`（顶部额外 50px 偏移，避免遮挡标题栏/菜单）

### 13.3 生命周期时序

```
Show() → Dispatcher.Post → 创建 AvNotification → 加入面板 → 渲染
        └── Duration>0 ? AutoCloseAsync（Task.Delay） ──┐
                                                         ↓
        ┌─────────────────────────────── 用户点击关闭按钮 ┘
        ↓
Close()（幂等）→ RaiseEvent(Closed) → RemoveNotification（从面板移除）→ GC
```

---

## 14. 生命周期与自动关闭

1. **创建**：`Show` 在 UI 线程创建 `AvNotification` 并加入对应面板
2. **展示**：立即渲染（**当前无入出场动画**，与 Toast 的 Translate+Opacity 动画不同；`Av.Notification.csproj` 未引用 `Av.Animation` 项目）
3. **自动关闭**：`Duration > 0` 时，`AutoCloseAsync` 先 `Task.Delay(Duration)`（不阻塞 UI），到期后 `Dispatcher.UIThread.Post(() => notification.Close())`
4. **手动关闭**：点击 `PART_CloseButton` → `Click` → `Close()`；`Close()` 以 `_isClosed` 字段保证幂等，重复调用不重复触发 `Closed`
5. **移除**：`Closed` 事件由服务订阅，`RemoveNotification` 将通知从面板移除
6. **无悬停暂停**：鼠标悬停不会暂停倒计时（区别于 Toast）
7. **Clear**：`Clear()` 直接清空所有面板的 `Children`，不会逐个触发 `Closed` 事件（与 Toast 相同）

---

## 15. 与 Toast 的差异

| 维度 | Av.Notification | Av.Toast |
|------|-----------------|----------|
| **定位** | 需要用户关注的通知：带标题 + 正文 + 类型图标 | 即时轻反馈：仅图标 + 单行消息 |
| **控件类型** | `AvNotification`（TemplatedControl） | `AvToastItem`（ContentControl） |
| **信息结构** | 图标 + 标题（SemiBold 15px）+ 正文（Wrap）+ 关闭按钮 | 图标 + 消息文字 + 关闭按钮 + 可选进度条 |
| **默认停留** | 4500ms | 3000ms |
| **长时间停留** | ✅ `Duration=0` 不自动关闭 | 仅 `Duration=0` 不自动关闭（且无标题可读性低） |
| **API 返回** | `void`（无引用控制） | `ToastRef`（Close / OnClose / IsClosed） |
| **快捷方法签名** | `Info(title, message?)` 标题必填 | `Info(message, duration?, position?, size?)` 消息必填 |
| **自定义时长/位置** | 仅 `Show` 重载支持 | 便捷方法直接支持 |
| **进度条** | ❌ | ✅ `ShowProgress` |
| **悬停暂停倒计时** | ❌ | ✅ |
| **MaxCount 上限** | ❌（无堆叠上限） | ✅（默认 5，超出挤旧） |
| **入出场动画** | ❌（当前无动画） | ✅ TranslateX/Y + Opacity |
| **ReducedMotion** | ❌ | ✅（`ThemeManager.MotionScale==0` 时禁用） |
| **类型视觉** | 类型背景 + 边框 + 图标（始终生效） | 中性背景 + 类型图标色（默认），带色模式可选 |
| **位置枚举** | `NotificationPlacement`（默认 TopRight，6 位） | `ToastPosition`（默认 Top，6 位，含 Left/Right 向） |
| **宿主容器** | 服务内部 Panel + 6 StackPanel（无公开类型） | 公开 `AvToastHost` 控件 |
| **多 Window** | ❌ 单 TopLevel（重初始化先 Destroy） | ✅ 每 TopLevel 独立 Host |
| **操作按钮组** | 规划中（`OnClick` 预留，模板暂无按钮组） | ❌ 无 |
| **自定义内容** | 规划中（`Content` 预留，当前未消费） | ❌ 无 |
| **典型场景** | 版本更新公告、系统维护提醒、审批结果通知 | 保存成功、删除失败、网络错误即时提示 |

### 选择建议

- **用 Notification**：信息量大（标题 + 详情）、需要用户阅读/关注、可能长时间停留、需要区分重要等级
- **用 Toast**：一句话轻反馈、自动消失不打扰、连续操作的即时结果

---

## 16. 无障碍（Accessibility）

当前实现的无障碍状态（与 Toast 文档的规划目标不同，此处为**已实现事实**）：

1. **自动化标识**：当前**未**设置显式 `AutomationProperties.AutomationId` / `Name`（Toast 规划了 `AutomationId="ToastContainer"` 等）
2. **屏幕阅读器**：`PART_Icon`（PathIcon）与 `PART_Title` / `PART_Message`（TextBlock）为可被自动化树识别的元素，标题/正文文字可直接朗读；通知出现不主动触发自动化播报事件
3. **不抢焦点**：`AvNotification` 默认不获得焦点，不打断用户当前操作
4. **关闭按钮**：`PART_CloseButton` 为标准 `Button`，可被键盘与屏幕阅读器访问
5. **状态区分**：4 种类型通过"图标形状 + 颜色"双通道区分（info circle / check circle / warning triangle / error circle），不依赖单一颜色
6. **高对比度**：正文使用 `Neutral:600`（Light）等次级色，对比度由 `Av.Theme` 调色板保证

> 规划项：接入 `NotificationOptions.Content` / 操作按钮组时，需补充 `AutomationProperties.Name`（如 `"{Type}: {Title}"`）与关闭按钮的辅助文本。

---

## 17. 与 FormItem 集成契约

与 Toast 相同，Notification **不直接与 FormItem 集成**，属于全局反馈组件，用于表单提交后的**整体结果通知**（如"审批已提交"），而非字段级校验反馈（后者由 `AvFormItem` + `HasError` / `ErrorMessage` 处理）。

典型协作模式：

```csharp
// 表单提交后，用 Notification 反馈带标题的整体结果
try
{
    await _service.SubmitAsync(form);
    NotificationService.Success("提交成功", $"订单 {form.OrderNo} 已进入审批流程");
}
catch (Exception ex)
{
    NotificationService.Error("提交失败", ex.Message);
}
```

---

## 18. 单元测试矩阵

> **现状说明**：当前解决方案**尚无 `Av.Notification.Tests` 测试项目**（与 `Av.Button.Tests` 等已存在项目不同）。以下为规划测试用例清单，待测试项目建立后实施（建议参考 `Av.Toast` 的测试组织方式，按 Service / Options / 控件分层）。

### 18.1 NotificationService 测试

| # | 用例 | 预期 |
|---|------|------|
| 1 | 未初始化时 `Show` 抛异常 | `InvalidOperationException`，消息含 "Initialize" |
| 2 | `Initialize(topLevel)` 后 `Show` 正常执行 | 通知挂载到对应 Placement 面板 |
| 3 | 同一 TopLevel 重复 `Initialize` | 幂等，容器不重复创建 |
| 4 | 不同 TopLevel 重新 `Initialize` | 旧容器移除，新容器创建（内部先 `Destroy`） |
| 5 | `Show(title, message, type, placement)` 参数透传 | `AvNotification.Title/Message/Type` 与入参一致 |
| 6 | `Show` 指定 `duration` 覆盖全局默认 | 通知 `Duration == 指定值` |
| 7 | `Show` 未指定 `duration` 使用全局默认 | 通知 `Duration == DefaultDuration(4500)` |
| 8 | `Duration=0` 不自动关闭 | 等待超时后通知仍在面板中 |
| 9 | `Duration>0` 到期自动关闭 | 等待后通知触发 `Closed` 并从面板移除 |
| 10 | 快捷方法等价性 | `Info(t,m)` / `Success` / `Warning` / `Error` 分别等价于 `Show(t, m, 对应 Type)` |
| 11 | 位置路由 | 指定 6 种 Placement 时，通知分别进入对应面板 |
| 12 | `NotificationId` 自增唯一 | 连续两次 Show 的 Id 形如 `notif_000001` / `notif_000002` 且不同 |
| 13 | `Clear()` 清空所有 | 6 个面板 `Children.Count == 0` |
| 14 | `Destroy()` 清理状态 | 容器从 Overlay 移除，随后 `Show` 抛未初始化异常 |
| 15 | 点击关闭按钮触发移除 | `Closed` 触发，通知从面板移除 |
| 16 | `Show(NotificationOptions)` 预留字段不生效 | 设置 `Content` / `OnClose` / `OnClick` 不影响当前渲染/关闭行为（现状契约） |

### 18.2 AvNotification 控件测试

| # | 用例 | 预期 |
|---|------|------|
| 17 | 默认属性值 | `Title=null` / `Message=null` / `Type=Info` / `ShowClose=true` / `Duration=4500` |
| 18 | 伪类 `:type-info` 默认存在 | `Type=Info` 时仅 `:type-info` 为 true |
| 19 | 伪类切换 | 设置 `Type` 后对应 `:type-*` 互斥切换 |
| 20 | `Close()` 触发 `Closed`（Bubble） | 事件触发一次，`RoutedEventArgs` 可用 |
| 21 | `Close()` 幂等 | 重复调用仅触发一次 `Closed` |
| 22 | `ShowClose=false` 隐藏关闭按钮 | 模板应用后 `PART_CloseButton.IsVisible == false` |

---

## 19. Demo 区规划

### 19.1 当前 Demo 场景（Gallery/Views/NotificationDemo，已实现）

Demo 视图：`NotificationDemoView` + `NotificationDemoViewModel`（CommunityToolkit.Mvvm），路由键 `NotificationDemo`（`RouteRegistry`），侧栏入口"Notification 通知"（`AppShellView`），服务在 `MainWindow.Opened` 中初始化。

| 区 | 标题 | 控件 | ViewModel 行为 |
|----|------|------|----------------|
| 1 | 基础用法 | 4 个按钮：Info / Success / Warning / Error | `Info("信息通知", "这是一条普通的消息通知")` 等 4 条，默认右上角弹出 |
| 2 | 清空 | 按钮"清空所有" | `NotificationService.Clear()` 清空全部位置 |

### 19.2 规划扩展区（待 D7.2 后续迭代）

| 区 | 标题 | 覆盖内容 |
|----|------|----------|
| 3 | 弹出位置 | 6 个位置按钮，点击弹出 TopRight / TopLeft / BottomRight / BottomLeft / Top / Bottom |
| 4 | 自定义时长 | Duration 输入框（1s / 5s / 10s / 不关闭），覆盖全局默认 |
| 5 | 关闭按钮开关 | `ShowClose=false` 的不可关闭通知 |
| 6 | 自定义内容 | `NotificationOptions.Content` 接入后的富内容通知（规划中） |
| 7 | 操作按钮组 | `OnClick` 回调 + 按钮组（如"查看详情"/"知道了"）（规划中） |
| 8 | 批量与清空 | 快速连续弹出多条通知 + `Clear()` |

---

## 20. 常见问题

### Q1：Notification 不显示？

检查是否调用了 `NotificationService.Initialize(topLevel)`。未初始化时 `Show` 抛 `InvalidOperationException`（消息含 "Initialize"）。注意 `Initialize` 应放在 `Window.Opened` 事件中（容器依赖 Overlay 层已就绪），Demo 的 `MainWindow` 即如此。

### Q2：如何让通知长时间停留？

设置 `Duration = 0`：`NotificationService.Show("公告", "...", duration: 0)`。此时只能点击关闭按钮或调用 `Clear()` 关闭。

### Q3：多个 Window 场景？

当前 `NotificationService` 同一时刻仅支持一个 `TopLevel`：对另一个窗口调用 `Initialize` 会先 `Destroy()` 旧的再初始化。与 Toast（每 Window 独立 Host）不同。若需多窗口并存通知，属后续增强项。

### Q4：如何感知通知关闭？

订阅 `AvNotification.Closed` 事件（Bubble）。但 `Show` 系列方法返回 `void`，无法直接拿到控件实例——当前实现下建议通过 `NotificationOptions` 预留的 `OnClose` 回调（待接入）或直接使用 `Clear()` 管理。

### Q5：能像 Toast 那样拿到引用手动关闭吗？

不能。`NotificationService` 所有方法返回 `void`，没有 `ToastRef` 等价物；手动关闭仅能通过用户点击关闭按钮或 `Clear()`。

### Q6：为何与 Toast 长得像但 API 不同？

两者定位不同（见 §15）：Toast 是"即发即收"的轻反馈（返回引用便于等待/关闭）；Notification 是"需要阅读"的通知（标题 + 详情 + 可长时间停留）。API 面按使用场景差异化设计。

### Q7：如何在 ViewModel 中使用？

```csharp
// ViewModel 中直接调用静态服务
NotificationService.Success("保存成功", "文件已保存到本地");

// 或通过 ICommand（Demo 即此写法）
[RelayCommand]
private void ShowSuccess() => NotificationService.Success("成功通知", "操作已成功完成");
```

### Q8：Notification 与 Toast 如何选择？

- **Toast**：一句话结果反馈、自动消失、不打断 → 保存成功 / 网络错误
- **Notification**：标题 + 详情、需关注、可长留 → 版本公告 / 审批结果 / 系统维护

---

## 21. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.0 | 2026-08-12 | 初始文档：4 类型 / 6 位置 / 服务驱动 / 自动关闭 / 类型变体样式 / 与 Toast 差异 / 测试矩阵 / Demo 规划 |
