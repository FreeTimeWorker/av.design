# Av.Toast 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-07-27
> **状态**: 已完成（Task D2.1 ~ D2.3）
> **相关任务**: `组件开发后续计划.md` § Phase D · 组件 D2 · Task D2.1 ~ D2.3
> **参考蓝本**: [Av.Tooltip.md](./Av.Tooltip.md) / [Av.Switch.md](./Av.Switch.md) / [Av.CheckBox.md](./Av.CheckBox.md)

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
11. [Size / Type / Position](#11-size--type--position)
12. [ToastService API 设计](#12-toastservice-api-设计)
13. [ToastHost 容器与堆叠规则](#13-toasthost-容器与堆叠规则)
14. [入出场动画](#14-入出场动画)
15. [与 Avalonia 内置通知机制对比](#15-与-avalonia-内置通知机制对比)
16. [无障碍（Accessibility）](#16-无障碍accessibility)
17. [与 FormItem 集成契约](#17-与-formitem-集成契约)
18. [单元测试矩阵](#18-单元测试矩阵)
19. [Demo 11 区规划](#19-demo-11-区规划)
20. [迁移指南](#20-迁移指南)
21. [常见问题](#21-常见问题)
22. [版本历史](#22-版本历史)

---

## 1. 概述

`Av.Toast` 程序集提供**服务驱动**的轻量消息提示系统，包含 3 个核心类型：

- **`ToastService`**：静态服务类，命名空间 `Av.Toast.Services`。提供 `Show` / `Success` / `Warning` / `Error` / `Info` 等便捷方法，返回 `ToastRef` 用于后续控制（手动关闭 / 等待完成）。这是**最常用**的使用方式。
- **`AvToastItem`**：单条 Toast 消息控件，继承自 `ContentControl`，命名空间 `Av.Toast.Controls`。承载图标 + 标题 + 内容 + 关闭按钮的渲染，由 `ToastService` 自动创建和管理。
- **`AvToastHost`**：Toast 容器控件，继承自 `Canvas`，命名空间 `Av.Toast.Controls`。挂载到 Window 的 Overlay 层，负责定位、堆叠、入出场动画调度。通常由 `ToastService` 自动注入，也可手动放置在 XAML 中。

组件提供 4 种消息类型（Info / Success / Warning / Error）、6 种弹出位置（TopLeft / Top / TopRight / BottomLeft / Bottom / BottomRight）、可配置自动关闭时长、堆叠间距与最大数量、入出场动画（TranslateY/TranslateX + Opacity）、点击关闭、进度条倒计时。所有样式均通过 `DynamicResource` 引用，支持主题动态切换。

> **与 Notification（D7）的关键差异**（详见 §15）：
> 1. **轻量**：Toast 无标题、无操作按钮，仅图标 + 消息文字 + 关闭按钮；Notification 带标题、操作按钮、可长时间停留
> 2. **自动消失**：Toast 默认 3 秒后自动关闭；Notification 需手动关闭或设置更长停留时间
> 3. **服务驱动**：Toast 通过 `ToastService.Show()` 调用，无需在 XAML 中声明；Notification 同样服务驱动但 API 更丰富
> 4. **堆叠**：Toast 同位置多条消息垂直堆叠；Notification 同理但间距更大
> 5. **交互**：Toast 仅支持点击关闭；Notification 支持操作按钮回调

### 核心能力

- **服务驱动**：`ToastService.Show("操作成功", ToastType.Success)` 一行代码调用
- **4 种类型**：Info / Success / Warning / Error，各有专属图标与颜色
- **6 种位置**：TopLeft / Top / TopRight / BottomLeft / Bottom / BottomRight
- **自动关闭**：可配置 `Duration`（默认 3000ms），0 表示不自动关闭
- **进度条**：可选显示倒计时进度条，直观展示剩余时间
- **堆叠规则**：同位置多条消息垂直堆叠，新消息从外侧滑入，超出 `MaxCount` 时最早消息自动退出
- **手动关闭**：点击关闭按钮 / `ToastRef.Close()` / `ESC` 键
- **悬停暂停**：鼠标悬停时暂停自动关闭倒计时，移开后继续
- **入出场动画**：`TranslateY/TranslateX + Opacity`，时长/缓动走令牌
- **ReducedMotion**：`ThemeManager.MotionScale == 0` 时禁用动画
- **主题动态切换**：所有画刷/尺寸/动画通过 `DynamicResource` 引用

### 视觉概览

```
  ┌─────────────────────────────────────────────────────────────┐
  │                                              ┌───────────┐  │
  │                                              │ ✓ 操作成功 │× │  │  ← AvToastItem（Success 类型）
  │                                              └───────────┘  │
  │                                              ┌───────────┐  │
  │                                              │ ℹ 提示信息 │× │  │  ← AvToastItem（Info 类型）
  │                                              └───────────┘  │
  │                                              ┌───────────┐  │
  │                                              │ ⚠ 警告     │× │  │  ← AvToastItem（Warning 类型）
  │                                              └───────────┘  │
  └─────────────────────────────────────────────────────────────┘
                                                              ↑ AvToastHost（TopRight 位置堆叠）

  单条 Toast 结构：
  ┌──────────────────────────────────────┐
  │  [Icon]  消息文字内容            [×]  │  ← PART_Root
  │  ████████████░░░░░░░░░░░░░░░░░░░░░  │  ← PART_ProgressBar（可选）
  └──────────────────────────────────────┘
```

---

## 2. 属性列表

### 2.1 AvToastItem 控件属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Message` | `string?` | `null` | 消息文字内容 |
| `Type` | `ToastType` | `Info` | 消息类型：Info / Success / Warning / Error |
| `Icon` | `object?` | `null` | 自定义图标，覆盖默认类型图标；可为 `string`（路径数据）/ `Control` / `IBrush` |
| `ShowIcon` | `bool` | `true` | 是否显示图标 |
| `Closable` | `bool` | `true` | 是否显示关闭按钮 |
| `Duration` | `int` | `3000` | 自动关闭毫秒数；`0` 表示不自动关闭；`-1` 使用全局默认 |
| `ShowProgress` | `bool` | `false` | 是否显示倒计时进度条 |
| `Position` | `ToastPosition` | `Top` | 弹出位置（由 ToastService 设置，控制入场动画方向） |
| `Size` | `ToastSize` | `MD` | 尺寸变体：SM / MD / LG |
| `IsPaused` | `bool` | `false` | 是否暂停倒计时（鼠标悬停时由 ToastHost 设置） |
| `ToastId` | `string?` | `null` | 唯一标识，由 ToastService 自动生成，用于 ToastRef 关联 |
| `Background` | `IBrush?` (继承) | `Av.Brush.Toast.Background` | Toast 背景色 |
| `Foreground` | `IBrush?` (继承) | `Av.Brush.Toast.Foreground` | Toast 文字颜色 |
| `BorderBrush` | `IBrush?` (继承) | `Av.Brush.Toast.Border` | Toast 边框色 |
| `CornerRadius` | `CornerRadius` (继承) | `Av.Corner.Toast` | Toast 圆角 |
| `BorderThickness` | `Thickness` (继承) | `Av.Thickness.Toast.Border` | Toast 边框厚度 |

### 只读派生属性（DirectProperty）

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `EffectiveIcon` | `object?` | 实际显示图标：`Icon` 不为 null 时使用 `Icon`；否则根据 `Type` 返回默认图标 |
| `IsCountingDown` | `bool` | 是否正在倒计时（`Duration > 0 && !IsPaused`） |
| `RemainingTime` | `double` | 剩余自动关闭时间（毫秒），供进度条绑定 |
| `Progress` | `double` | 倒计时进度 0~1（0=刚出现，1=即将关闭），供进度条绑定 |

### 2.2 AvToastHost 容器属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Position` | `ToastPosition` | `Top` | 容器位置，决定 Toast 堆叠方向与入场动画方向 |
| `MaxCount` | `int` | `5` | 同位置最大堆叠数量；超出时最早消息自动退出 |
| `Spacing` | `double` | `-1` | Toast 之间的间距；`-1` 使用令牌默认值 |
| `OffsetX` | `double` | `24` | 容器距窗口边缘的水平偏移 |
| `OffsetY` | `double` | `24` | 容器距窗口边缘的垂直偏移 |
| `Items` | `IList<AvToastItem>` | `new AvaloniaList<AvToastItem>()` | 当前显示的 Toast 列表（只读） |

### 2.3 ToastService 配置属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `DefaultDuration` | `int` | `3000` | 全局默认自动关闭毫秒数 |
| `DefaultPosition` | `ToastPosition` | `Top` | 全局默认弹出位置 |
| `DefaultClosable` | `bool` | `true` | 全局默认是否可关闭 |
| `DefaultShowIcon` | `bool` | `true` | 全局默认是否显示图标 |
| `DefaultShowProgress` | `bool` | `false` | 全局默认是否显示进度条 |
| `DefaultSize` | `ToastSize` | `MD` | 全局默认尺寸 |
| `MaxCount` | `int` | `5` | 全局最大堆叠数量 |
| `IsInitialized` | `bool` | `false` | 服务是否已初始化（调用 `Initialize` 后为 true） |

---

## 3. 枚举类型

### 3.1 ToastType

```csharp
/// <summary>
/// Toast 消息类型，决定图标与颜色方案。
/// </summary>
public enum ToastType
{
    /// <summary>信息提示（蓝色系）</summary>
    Info,
    /// <summary>成功提示（绿色系）</summary>
    Success,
    /// <summary>警告提示（橙色系）</summary>
    Warning,
    /// <summary>错误提示（红色系）</summary>
    Error
}
```

### 3.2 ToastPosition

```csharp
/// <summary>
/// Toast 弹出位置，6 种选择。
/// 命名规则：垂直位置 + 水平对齐（Top = 顶部居中，TopLeft = 顶部左对齐，TopRight = 顶部右对齐）。
/// </summary>
public enum ToastPosition
{
    /// <summary>顶部居中</summary>
    Top,
    /// <summary>顶部左对齐</summary>
    TopLeft,
    /// <summary>顶部右对齐</summary>
    TopRight,
    /// <summary>底部居中</summary>
    Bottom,
    /// <summary>底部左对齐</summary>
    BottomLeft,
    /// <summary>底部右对齐</summary>
    BottomRight
}
```

### 3.3 ToastSize

```csharp
/// <summary>
/// Toast 尺寸变体。
/// </summary>
public enum ToastSize
{
    /// <summary>小尺寸：Padding 8×12，FontSize 12，图标 14</summary>
    SM,
    /// <summary>中尺寸：Padding 10×16，FontSize 13，图标 16（默认）</summary>
    MD,
    /// <summary>大尺寸：Padding 12×20，FontSize 14，图标 18</summary>
    LG
}
```

---

## 4. 路由事件

### AvToastItem 路由事件

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `Closed` | Bubble | `ToastClosedEventArgs` | Toast 关闭后触发（无论自动关闭还是手动关闭） |
| `Paused` | Bubble | `RoutedEventArgs` | 倒计时暂停时触发（鼠标悬停） |
| `Resumed` | Bubble | `RoutedEventArgs` | 倒计时恢复时触发（鼠标离开） |

### ToastClosedEventArgs 数据

| 字段 | 类型 | 说明 |
|------|------|------|
| `ToastId` | `string?` | 关闭的 Toast 唯一标识 |
| `Type` | `ToastType` | 消息类型 |
| `ClosedBy` | `ToastCloseReason` | 关闭原因 |

### ToastCloseReason 枚举

```csharp
/// <summary>
/// Toast 关闭原因。
/// </summary>
public enum ToastCloseReason
{
    /// <summary>自动关闭（倒计时结束）</summary>
    Timeout,
    /// <summary>用户点击关闭按钮</summary>
    Click,
    /// <summary>通过 ToastRef.Close() 手动关闭</summary>
    Manual,
    /// <summary>超出 MaxCount 被挤出</summary>
    Overflow,
    /// <summary>ToastService.Clear() 清空</summary>
    Clear
}
```

---

## 5. 主题资源令牌

### 5.1 画刷令牌（Av.Brush.Toast.*）

| 令牌键 | 类型 | Light 默认 | Dark 默认 | 说明 |
|--------|------|-----------|----------|------|
| `Av.Brush.Toast.Background` | SolidColorBrush | `palette:Neutral:0` | `palette:Neutral:800` | Toast 背景色 |
| `Av.Brush.Toast.Foreground` | SolidColorBrush | `palette:Neutral:900` | `palette:Neutral:50` | Toast 文字颜色 |
| `Av.Brush.Toast.Border` | SolidColorBrush | `palette:Neutral:200` | `palette:Neutral:600` | Toast 边框色 |
| `Av.Brush.Toast.Shadow` | SolidColorBrush | `#1A000000` | `#1A000000` | 阴影色 |
| `Av.Brush.Toast.Icon.Info` | SolidColorBrush | `palette:Primary:500` | `palette:Primary:400` | Info 图标颜色 |
| `Av.Brush.Toast.Icon.Success` | SolidColorBrush | `palette:Success:500` | `palette:Success:400` | Success 图标颜色 |
| `Av.Brush.Toast.Icon.Warning` | SolidColorBrush | `palette:Warning:500` | `palette:Warning:400` | Warning 图标颜色 |
| `Av.Brush.Toast.Icon.Error` | SolidColorBrush | `palette:Error:500` | `palette:Error:400` | Error 图标颜色 |
| `Av.Brush.Toast.CloseButton.Foreground` | SolidColorBrush | `palette:Neutral:400` | `palette:Neutral:500` | 关闭按钮颜色 |
| `Av.Brush.Toast.CloseButton.Foreground.Hover` | SolidColorBrush | `palette:Neutral:600` | `palette:Neutral:300` | 关闭按钮悬停颜色 |
| `Av.Brush.Toast.ProgressBar.Background` | SolidColorBrush | `palette:Neutral:100` | `palette:Neutral:700` | 进度条背景色 |
| `Av.Brush.Toast.ProgressBar.Fill.Info` | SolidColorBrush | `palette:Primary:500` | `palette:Primary:400` | Info 进度条填充色 |
| `Av.Brush.Toast.ProgressBar.Fill.Success` | SolidColorBrush | `palette:Success:500` | `palette:Success:400` | Success 进度条填充色 |
| `Av.Brush.Toast.ProgressBar.Fill.Warning` | SolidColorBrush | `palette:Warning:500` | `palette:Warning:400` | Warning 进度条填充色 |
| `Av.Brush.Toast.ProgressBar.Fill.Error` | SolidColorBrush | `palette:Error:500` | `palette:Error:400` | Error 进度条填充色 |
| `Av.Brush.Toast.Type.Info.Background` | SolidColorBrush | `palette:Primary:50` | `palette:Primary:900` | Info 类型背景色（可选，带色背景模式） |
| `Av.Brush.Toast.Type.Success.Background` | SolidColorBrush | `palette:Success:50` | `palette:Success:900` | Success 类型背景色 |
| `Av.Brush.Toast.Type.Warning.Background` | SolidColorBrush | `palette:Warning:50` | `palette:Warning:900` | Warning 类型背景色 |
| `Av.Brush.Toast.Type.Error.Background` | SolidColorBrush | `palette:Error:50` | `palette:Error:900` | Error 类型背景色 |
| `Av.Brush.Toast.Type.Info.Border` | SolidColorBrush | `palette:Primary:200` | `palette:Primary:700` | Info 类型边框色（可选，带色边框模式） |
| `Av.Brush.Toast.Type.Success.Border` | SolidColorBrush | `palette:Success:200` | `palette:Success:700` | Success 类型边框色 |
| `Av.Brush.Toast.Type.Warning.Border` | SolidColorBrush | `palette:Warning:200` | `palette:Warning:700` | Warning 类型边框色 |
| `Av.Brush.Toast.Type.Error.Border` | SolidColorBrush | `palette:Error:200` | `palette:Error:700` | Error 类型边框色 |

### 5.2 尺寸令牌（Av.Double.Toast.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Double.Toast.FontSize.SM` | double | 12 | SM 尺寸字号 |
| `Av.Double.Toast.FontSize.MD` | double | 13 | MD 尺寸字号 |
| `Av.Double.Toast.FontSize.LG` | double | 14 | LG 尺寸字号 |
| `Av.Double.Toast.IconSize.SM` | double | 14 | SM 图标尺寸 |
| `Av.Double.Toast.IconSize.MD` | double | 16 | MD 图标尺寸 |
| `Av.Double.Toast.IconSize.LG` | double | 18 | LG 图标尺寸 |
| `Av.Double.Toast.CloseButtonSize` | double | 20 | 关闭按钮尺寸 |
| `Av.Double.Toast.MaxWidth` | double | 400 | Toast 最大宽度 |
| `Av.Double.Toast.MinHeight` | double | 40 | Toast 最小高度 |
| `Av.Double.Toast.ProgressBarHeight` | double | 3 | 进度条高度 |
| `Av.Double.Toast.Spacing` | double | 12 | Toast 之间的堆叠间距 |
| `Av.Double.Toast.Offset` | double | 24 | 容器距窗口边缘的偏移 |

### 5.3 厚度令牌（Av.Thickness.Toast.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Thickness.Toast.Padding.SM` | Thickness | 8,8,8,8 | SM 内边距 |
| `Av.Thickness.Toast.Padding.MD` | Thickness | 10,10,10,10 | MD 内边距 |
| `Av.Thickness.Toast.Padding.LG` | Thickness | 12,12,12,12 | LG 内边距 |
| `Av.Thickness.Toast.Border` | Thickness | 1,1,1,1 | 边框厚度 |
| `Av.Thickness.Toast.Shadow` | Thickness | 0,4,12,0 | 阴影偏移（水平,垂直,模糊,扩展） |
| `Av.Thickness.Toast.IconMargin` | Thickness | 0,0,8,0 | 图标右侧间距 |
| `Av.Thickness.Toast.CloseButtonMargin` | Thickness | 8,0,0,0 | 关闭按钮左侧间距 |

### 5.4 圆角令牌（Av.Corner.Toast.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Corner.Toast` | CornerRadius | 8 | Toast 圆角 |

### 5.5 动画令牌（Av.Duration.Toast.* / Av.Easing.Toast.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Duration.Toast.Show` | Duration | 0:0:0.30 | 入场动画时长 |
| `Av.Duration.Toast.Hide` | Duration | 0:0:0.25 | 出场动画时长 |
| `Av.Easing.Toast.Show` | Easing | CubicEaseOut | 入场缓动 |
| `Av.Easing.Toast.Hide` | Easing | CubicEaseIn | 出场缓动 |

### 5.6 过渡动画令牌（Av.Transition.Toast.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Transition.Toast.Show` | Transitions | `Opacity 150ms CubicEaseOut, TranslateY 300ms CubicEaseOut` | 入场过渡（顶部位置） |
| `Av.Transition.Toast.Hide` | Transitions | `Opacity 250ms CubicEaseIn, TranslateY 250ms CubicEaseIn` | 出场过渡（顶部位置） |

> **入场方向**：根据 `Position` 自动切换 `TranslateY`（Top/Bottom）或 `TranslateX`（Left/Right）：
> - Top / TopLeft / TopRight：`TranslateY = -20 → 0`
> - Bottom / BottomLeft / BottomRight：`TranslateY = 20 → 0`
> - TopLeft / BottomLeft：`TranslateX = -20 → 0`（可选，默认仅 Y）
> - TopRight / BottomRight：`TranslateX = 20 → 0`（可选，默认仅 Y）

---

## 6. 模板结构

### 6.1 AvToastItem 模板

```
AvToastItem (ContentControl)
└── PART_Root (Border)                          ← 背景/边框/圆角/阴影
    └── DockPanel
        ├── PART_Icon (Viewbox / Path)          ← DockPanel.Dock=Left；类型图标或自定义图标
        ├── PART_CloseButton (Button)           ← DockPanel.Dock=Right；× 关闭按钮
        └── PART_Message (TextBlock / ContentPresenter)  ← 消息文字
    └── PART_ProgressBar (Border)               ← 绑定到 PART_Root 底部；倒计时进度条
```

### 6.2 AvToastHost 模板

```
AvToastHost (Canvas)
└── PART_Container (StackPanel)                 ← 垂直堆叠 Toast 项
    └── AvToastItem (×N)                        ← 动态添加/移除
```

> **定位方式**：`AvToastHost` 继承 `Canvas`，通过 `Canvas.Left` / `Canvas.Top` / `Canvas.Right` / `Canvas.Bottom` 附加属性定位 `PART_Container`。根据 `Position` 枚举值自动计算位置。

### 6.3 PART 常量定义

```csharp
// AvToastItem
public static class ToastItemParts
{
    public const string Root = "PART_Root";
    public const string Icon = "PART_Icon";
    public const string CloseButton = "PART_CloseButton";
    public const string Message = "PART_Message";
    public const string ProgressBar = "PART_ProgressBar";
}

// AvToastHost
public static class ToastHostParts
{
    public const string Container = "PART_Container";
}
```

---

## 7. 伪类映射

### 7.1 AvToastItem 伪类

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:info` | `Type == Info` | Info 图标色 + 可选背景色 |
| `:success` | `Type == Success` | Success 图标色 + 可选背景色 |
| `:warning` | `Type == Warning` | Warning 图标色 + 可选背景色 |
| `:error` | `Type == Error` | Error 图标色 + 可选背景色 |
| `:entering` | 入场动画进行中 | Opacity 0→1 + TranslateY/X 偏移→0 |
| `:leaving` | 出场动画进行中 | Opacity 1→0 + TranslateY/X 0→偏移 |
| `:paused` | `IsPaused == true` | 进度条暂停动画 |
| `:closable` | `Closable == true` | 显示关闭按钮 |
| `:has-icon` | `ShowIcon == true && EffectiveIcon != null` | 显示图标区域 |
| `:has-progress` | `ShowProgress == true` | 显示进度条 |
| `:size-sm` | `Size == SM` | SM 尺寸样式 |
| `:size-md` | `Size == MD` | MD 尺寸样式（默认） |
| `:size-lg` | `Size == LG` | LG 尺寸样式 |

### 7.2 AvToastHost 伪类

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:position-top` | `Position == Top` | 顶部居中定位 |
| `:position-topleft` | `Position == TopLeft` | 顶部左对齐定位 |
| `:position-topright` | `Position == TopRight` | 顶部右对齐定位 |
| `:position-bottom` | `Position == Bottom` | 底部居中定位 |
| `:position-bottomleft` | `Position == BottomLeft` | 底部左对齐定位 |
| `:position-bottomright` | `Position == BottomRight` | 底部右对齐定位 |
| `:empty` | `Items.Count == 0` | 容器不可见 |

---

## 8. 键盘交互

| 按键 | 行为 |
|------|------|
| `Esc` | 关闭当前聚焦的 Toast（若 `Closable == true`） |
| `Tab` | 在 Toast 项之间导航（仅 `Closable` 的 Toast 可聚焦，焦点落在关闭按钮上） |

> **焦点策略**：Toast 默认不抢焦点（`Focusable=false`），不干扰用户当前操作。仅当用户主动 Tab 到 Toast 时，关闭按钮可获得焦点。

---

## 9. 焦点链

Toast 组件**不参与主焦点链**。设计原则：

1. `AvToastItem` 默认 `Focusable=false`，不响应 Tab 导航
2. `AvToastHost` 默认 `Focusable=false`
3. 关闭按钮 `Focusable=true`，但仅当用户主动 Tab 到 Toast 区域时可达
4. Toast 出现/消失不触发 `GotFocus` / `LostFocus` 事件
5. ESC 关闭仅当 Toast 获得焦点时生效

---

## 10. 主题 token

### toast.toml 完整结构

```toml
# Themes/tokens/toast.toml

# ── 画刷令牌 ──

[[tokens]]
name = "Toast.Background"
kind = "brush"
values = ["Light=palette:Neutral:0", "Dark=palette:Neutral:800"]

[[tokens]]
name = "Toast.Foreground"
kind = "brush"
values = ["Light=palette:Neutral:900", "Dark=palette:Neutral:50"]

[[tokens]]
name = "Toast.Border"
kind = "brush"
values = ["Light=palette:Neutral:200", "Dark=palette:Neutral:600"]

[[tokens]]
name = "Toast.Shadow"
kind = "brush"
values = ["Light=#1A000000", "Dark=#1A000000"]

[[tokens]]
name = "Toast.Icon.Info"
kind = "brush"
values = ["Light=palette:Primary:500", "Dark=palette:Primary:400"]

[[tokens]]
name = "Toast.Icon.Success"
kind = "brush"
values = ["Light=palette:Success:500", "Dark=palette:Success:400"]

[[tokens]]
name = "Toast.Icon.Warning"
kind = "brush"
values = ["Light=palette:Warning:500", "Dark=palette:Warning:400"]

[[tokens]]
name = "Toast.Icon.Error"
kind = "brush"
values = ["Light=palette:Error:500", "Dark=palette:Error:400"]

[[tokens]]
name = "Toast.CloseButton.Foreground"
kind = "brush"
values = ["Light=palette:Neutral:400", "Dark=palette:Neutral:500"]

[[tokens]]
name = "Toast.CloseButton.Foreground.Hover"
kind = "brush"
values = ["Light=palette:Neutral:600", "Dark=palette:Neutral:300"]

[[tokens]]
name = "Toast.ProgressBar.Background"
kind = "brush"
values = ["Light=palette:Neutral:100", "Dark=palette:Neutral:700"]

[[tokens]]
name = "Toast.ProgressBar.Fill.Info"
kind = "brush"
values = ["Light=palette:Primary:500", "Dark=palette:Primary:400"]

[[tokens]]
name = "Toast.ProgressBar.Fill.Success"
kind = "brush"
values = ["Light=palette:Success:500", "Dark=palette:Success:400"]

[[tokens]]
name = "Toast.ProgressBar.Fill.Warning"
kind = "brush"
values = ["Light=palette:Warning:500", "Dark=palette:Warning:400"]

[[tokens]]
name = "Toast.ProgressBar.Fill.Error"
kind = "brush"
values = ["Light=palette:Error:500", "Dark=palette:Error:400"]

[[tokens]]
name = "Toast.Type.Info.Background"
kind = "brush"
values = ["Light=palette:Primary:50", "Dark=palette:Primary:900"]

[[tokens]]
name = "Toast.Type.Success.Background"
kind = "brush"
values = ["Light=palette:Success:50", "Dark=palette:Success:900"]

[[tokens]]
name = "Toast.Type.Warning.Background"
kind = "brush"
values = ["Light=palette:Warning:50", "Dark=palette:Warning:900"]

[[tokens]]
name = "Toast.Type.Error.Background"
kind = "brush"
values = ["Light=palette:Error:50", "Dark=palette:Error:900"]

[[tokens]]
name = "Toast.Type.Info.Border"
kind = "brush"
values = ["Light=palette:Primary:200", "Dark=palette:Primary:700"]

[[tokens]]
name = "Toast.Type.Success.Border"
kind = "brush"
values = ["Light=palette:Success:200", "Dark=palette:Success:700"]

[[tokens]]
name = "Toast.Type.Warning.Border"
kind = "brush"
values = ["Light=palette:Warning:200", "Dark=palette:Warning:700"]

[[tokens]]
name = "Toast.Type.Error.Border"
kind = "brush"
values = ["Light=palette:Error:200", "Dark=palette:Error:700"]

# ── 尺寸令牌 ──

[[tokens]]
name = "Toast.FontSize"
kind = "double"
values = ["SM=12", "MD=13", "LG=14"]

[[tokens]]
name = "Toast.IconSize"
kind = "double"
values = ["SM=14", "MD=16", "LG=18"]

[[tokens]]
name = "Toast.CloseButtonSize"
kind = "double"
values = ["20"]

[[tokens]]
name = "Toast.MaxWidth"
kind = "double"
values = ["400"]

[[tokens]]
name = "Toast.MinHeight"
kind = "double"
values = ["40"]

[[tokens]]
name = "Toast.ProgressBarHeight"
kind = "double"
values = ["3"]

[[tokens]]
name = "Toast.Spacing"
kind = "double"
values = ["12"]

[[tokens]]
name = "Toast.Offset"
kind = "double"
values = ["24"]

# ── 厚度令牌 ──

[[tokens]]
name = "Toast.Padding"
kind = "thickness"
values = ["SM=8,8,8,8", "MD=10,10,10,10", "LG=12,12,12,12"]

[[tokens]]
name = "Toast.Border"
kind = "thickness"
values = ["1,1,1,1"]

[[tokens]]
name = "Toast.Shadow"
kind = "thickness"
values = ["0,4,12,0"]

[[tokens]]
name = "Toast.IconMargin"
kind = "thickness"
values = ["0,0,8,0"]

[[tokens]]
name = "Toast.CloseButtonMargin"
kind = "thickness"
values = ["8,0,0,0"]

# ── 圆角令牌 ──

[[tokens]]
name = "Toast"
kind = "corner"
values = ["8"]

# ── 动画时长令牌 ──

[[tokens]]
name = "Toast.Duration.Show"
kind = "duration"
values = ["0:0:0.30"]

[[tokens]]
name = "Toast.Duration.Hide"
kind = "duration"
values = ["0:0:0.25"]

# ── 动画缓动令牌 ──

[[tokens]]
name = "Toast.Easing.Show"
kind = "easing"
values = ["CubicEaseOut"]

[[tokens]]
name = "Toast.Easing.Hide"
kind = "easing"
values = ["CubicEaseIn"]
```

---

## 11. Size / Type / Position

### 11.1 Size 规格

| Size | Padding | FontSize | IconSize | MinHeight | 圆角 |
|------|---------|----------|----------|-----------|------|
| SM | 8,8,8,8 | 12 | 14 | 32 | 6 |
| MD | 10,10,10,10 | 13 | 16 | 40 | 8 |
| LG | 12,12,12,12 | 14 | 18 | 48 | 8 |

### 11.2 Type 视觉方案

| Type | 图标 | 图标色 | 可选背景色 | 可选边框色 |
|------|------|--------|-----------|-----------|
| Info | ℹ (info circle) | Primary | Primary:50 / Primary:900 | Primary:200 / Primary:700 |
| Success | ✓ (check circle) | Success | Success:50 / Success:900 | Success:200 / Success:700 |
| Warning | ⚠ (exclamation triangle) | Warning | Warning:50 / Warning:900 | Warning:200 / Warning:700 |
| Error | ✕ (close circle) | Error | Error:50 / Error:900 | Error:200 / Error:700 |

> **默认模式**：中性背景 + 类型图标色（最常用）。**带色背景模式**：通过伪类 `:info` / `:success` / `:warning` / `:error` 切换到类型专属背景色 + 边框色，视觉更醒目。

### 11.3 Position 布局

| Position | 水平对齐 | 垂直位置 | 入场方向 | 堆叠方向 |
|----------|----------|----------|----------|----------|
| Top | 居中 | 顶部 | ↓ (TranslateY -20→0) | 向下 |
| TopLeft | 左对齐 | 顶部 | ↓ (TranslateY -20→0) | 向下 |
| TopRight | 右对齐 | 顶部 | ↓ (TranslateY -20→0) | 向下 |
| Bottom | 居中 | 底部 | ↑ (TranslateY 20→0) | 向上 |
| BottomLeft | 左对齐 | 底部 | ↑ (TranslateY 20→0) | 向上 |
| BottomRight | 右对齐 | 底部 | ↑ (TranslateY 20→0) | 向上 |

---

## 12. ToastService API 设计

### 12.1 初始化

```csharp
// 在 App.axaml.cs 或 MainWindow 构造时调用一次
ToastService.Initialize(topLevel);
```

> `Initialize` 做以下事情：
> 1. 获取 `TopLevel`（Window / Application）
> 2. 为每个 `ToastPosition` 创建 `AvToastHost` 并添加到 Overlay 层
> 3. 设置 `IsInitialized = true`
> 4. 后续 `Show` 调用自动路由到对应 `AvToastHost`

### 12.2 Show 方法族

```csharp
// 基础方法
ToastRef Show(string message, ToastType type = ToastType.Info, int? duration = null, ToastPosition? position = null, ToastSize? size = null);

// 便捷方法
ToastRef Info(string message, int? duration = null, ToastPosition? position = null, ToastSize? size = null);
ToastRef Success(string message, int? duration = null, ToastPosition? position = null, ToastSize? size = null);
ToastRef Warning(string message, int? duration = null, ToastPosition? position = null, ToastSize? size = null);
ToastRef Error(string message, int? duration = null, ToastPosition? position = null, ToastSize? size = null);

// 配置式方法（支持所有选项）
ToastRef Show(ToastOptions options);
```

### 12.3 ToastOptions 配置类

```csharp
/// <summary>
/// Toast 显示配置。
/// </summary>
public class ToastOptions
{
    /// <summary>消息文字</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>消息类型</summary>
    public ToastType Type { get; set; } = ToastType.Info;

    /// <summary>自动关闭毫秒数；null 使用全局默认</summary>
    public int? Duration { get; set; }

    /// <summary>弹出位置；null 使用全局默认</summary>
    public ToastPosition? Position { get; set; }

    /// <summary>尺寸；null 使用全局默认</summary>
    public ToastSize? Size { get; set; }

    /// <summary>自定义图标；null 使用类型默认图标</summary>
    public object? Icon { get; set; }

    /// <summary>是否显示图标；null 使用全局默认</summary>
    public bool? ShowIcon { get; set; }

    /// <summary>是否可关闭；null 使用全局默认</summary>
    public bool? Closable { get; set; }

    /// <summary>是否显示进度条；null 使用全局默认</summary>
    public bool? ShowProgress { get; set; }

    /// <summary>关闭回调</summary>
    public Action<ToastCloseReason>? OnClose { get; set; }
}
```

### 12.4 ToastRef 引用类

```csharp
/// <summary>
/// Toast 实例引用，用于后续控制。
/// </summary>
public class ToastRef
{
    /// <summary>唯一标识</summary>
    public string Id { get; }

    /// <summary>消息类型</summary>
    public ToastType Type { get; }

    /// <summary>手动关闭</summary>
    public void Close(ToastCloseReason reason = ToastCloseReason.Manual);

    /// <summary>等待 Toast 关闭（自动/手动均可）</summary>
    public Task<ToastCloseReason> OnClose { get; }

    /// <summary>是否已关闭</summary>
    public bool IsClosed { get; }
}
```

### 12.5 全局操作

```csharp
// 清空所有 Toast
ToastService.Clear();

// 清空指定位置的 Toast
ToastService.Clear(ToastPosition position);

// 销毁服务（释放所有 Host）
ToastService.Destroy();
```

---

## 13. ToastHost 容器与堆叠规则

### 13.1 容器生命周期

1. `ToastService.Initialize(topLevel)` 时，为 6 个 `ToastPosition` 各创建一个 `AvToastHost`
2. `AvToastHost` 挂载到 `TopLevel` 的 Overlay 层（通过 `AdornerLayer` 或 `OverlayLayer`）
3. `ToastService.Destroy()` 时移除所有 `AvToastHost`

### 13.2 堆叠规则

1. **新消息追加**：新 Toast 添加到 `AvToastHost.Items` 末尾
2. **方向**：
   - Top / TopLeft / TopRight：新消息出现在最下方（向下堆叠）
   - Bottom / BottomLeft / BottomRight：新消息出现在最上方（向上堆叠）
3. **最大数量**：当 `Items.Count > MaxCount` 时，移除最早的 Toast（`ClosedReason = Overflow`）
4. **间距**：Toast 之间使用 `Av.Double.Toast.Spacing` 令牌间距
5. **偏移**：容器距窗口边缘使用 `Av.Double.Toast.Offset` 令牌偏移

### 13.3 悬停暂停

1. 鼠标进入 `AvToastItem` 区域 → `IsPaused = true` → 倒计时暂停
2. 鼠标离开 `AvToastItem` 区域 → `IsPaused = false` → 倒计时恢复
3. 暂停时进度条停止动画，恢复后继续

---

## 14. 入出场动画

### 14.1 入场动画

| Position | 动画 | 起始值 | 结束值 |
|----------|------|--------|--------|
| Top / TopLeft / TopRight | Opacity + TranslateY | 0, -20 | 1, 0 |
| Bottom / BottomLeft / BottomRight | Opacity + TranslateY | 0, 20 | 1, 0 |

- 时长：`Av.Duration.Toast.Show`（默认 300ms）
- 缓动：`Av.Easing.Toast.Show`（默认 CubicEaseOut）

### 14.2 出场动画

| Position | 动画 | 起始值 | 结束值 |
|----------|------|--------|--------|
| Top / TopLeft / TopRight | Opacity + TranslateY | 1, 0 | 0, -20 |
| Bottom / BottomLeft / BottomRight | Opacity + TranslateY | 1, 0 | 0, 20 |

- 时长：`Av.Duration.Toast.Hide`（默认 250ms）
- 缓动：`Av.Easing.Toast.Hide`（默认 CubicEaseIn）

### 14.3 ReducedMotion 适配

当 `ThemeManager.MotionScale == 0` 时：
- 入场：仅 `Opacity 0→1`，无位移
- 出场：仅 `Opacity 1→0`，无位移
- 时长缩短为 100ms

---

## 15. 与 Avalonia 内置通知机制对比

| 特性 | Av.Toast | Avalonia 内置 Window.Notification |
|------|----------|----------------------------------|
| 使用方式 | 服务驱动 `ToastService.Show()` | `Window.NotificationManager.Show()` |
| 消息类型 | 4 种（Info/Success/Warning/Error） | 自定义 |
| 弹出位置 | 6 种 | 4 种（TopLeft/TopRight/BottomLeft/BottomRight） |
| 自动关闭 | 可配置时长 + 进度条 | 可配置时长 |
| 悬停暂停 | ✅ | ❌ |
| 堆叠 | ✅（MaxCount 限制） | ✅ |
| 主题化 | ✅（DynamicResource） | ❌ |
| 手动关闭 | ✅（ToastRef.Close()） | ❌ |
| 等待完成 | ✅（ToastRef.OnClose） | ❌ |
| 入出场动画 | ✅（TranslateY + Opacity） | ✅（基本动画） |
| ReducedMotion | ✅ | ❌ |
| 跨 Window | ✅（每个 TopLevel 独立 Host） | ❌（绑定到单个 Window） |

---

## 16. 无障碍（Accessibility）

1. **ARIA 角色**：Toast 容器设置 `AutomationProperties.AutomationId = "ToastContainer"`；每条 Toast 设置 `AutomationProperties.Name = "{Type}: {Message}"`
2. **屏幕阅读器**：Toast 出现时触发 `AutomationPeer.RaiseAutomationEvent`，播报消息内容
3. **不抢焦点**：Toast 默认 `Focusable=false`，不干扰用户当前操作
4. **ESC 关闭**：仅当 Toast 获得焦点时，ESC 可关闭
5. **高对比度**：前景/背景对比度符合 WCAG AA（4.5:1），由 `Av.Theme.Contrast.DefaultContrastAdjuster` 保证
6. **状态区分**：4 种类型不仅靠颜色区分，还通过不同图标（ℹ / ✓ / ⚠ / ✕）区分

---

## 17. 与 FormItem 集成契约

Toast 组件**不直接与 FormItem 集成**。Toast 是全局反馈组件，用于操作结果提示（如"保存成功"/"网络错误"），而非表单字段级校验反馈。

表单校验反馈由 `AvFormItem` + `HasError` / `ErrorMessage` 处理。

典型协作模式：
```csharp
// 表单提交后，用 Toast 反馈全局结果
try
{
    await _service.SaveAsync(form);
    ToastService.Success("保存成功");
}
catch (Exception ex)
{
    ToastService.Error($"保存失败：{ex.Message}", duration: 5000);
}
```

---

## 18. 单元测试矩阵

### 18.1 ToastService 测试

| # | 用例 | 预期 |
|---|------|------|
| 1 | `Show("test")` 返回非 null ToastRef | ToastRef.Id 非空 |
| 2 | `Info("msg")` 等价于 `Show("msg", ToastType.Info)` | Type == Info |
| 3 | `Success("msg")` 等价于 `Show("msg", ToastType.Success)` | Type == Success |
| 4 | `Warning("msg")` 等价于 `Show("msg", ToastType.Warning)` | Type == Warning |
| 5 | `Error("msg")` 等价于 `Show("msg", ToastType.Error)` | Type == Error |
| 6 | `Show` 未初始化时抛 `InvalidOperationException` | 异常消息含 "Initialize" |
| 7 | `Show` 指定 duration 覆盖全局默认 | ToastItem.Duration == 指定值 |
| 8 | `Show` 指定 position 路由到对应 Host | Host.Position == 指定值 |
| 9 | `Clear()` 关闭所有 Toast | 所有 ToastRef.IsClosed == true |
| 10 | `Clear(position)` 仅关闭指定位置 | 仅该位置 Toast 关闭 |
| 11 | `Destroy()` 移除所有 Host | IsInitialized == false |

### 18.2 ToastRef 测试

| # | 用例 | 预期 |
|---|------|------|
| 12 | `Close()` 手动关闭 | IsClosed == true, OnClose 完成 |
| 13 | `OnClose` 等待自动关闭 | 返回 ToastCloseReason.Timeout |
| 14 | `OnClose` 等待手动关闭 | 返回 ToastCloseReason.Manual |
| 15 | 重复 `Close()` 不报错 | 幂等 |

### 18.3 AvToastItem 测试

| # | 用例 | 预期 |
|---|------|------|
| 16 | 默认属性值 | Message=null, Type=Info, Closable=true, Duration=3000 |
| 17 | `EffectiveIcon` Type=Info 返回默认图标 | 非空 Path Data |
| 18 | `EffectiveIcon` Icon 被覆盖时使用自定义 | 等于设置的 Icon |
| 19 | `IsCountingDown` Duration>0 && !IsPaused | true |
| 20 | `IsCountingDown` Duration==0 | false |
| 21 | `Progress` 从 0 递增到 1 | 倒计时期间 0≤Progress≤1 |
| 22 | `IsPaused=true` 暂停倒计时 | Progress 不再递增 |
| 23 | 伪类 `:info` / `:success` / `:warning` / `:error` | 按 Type 正确设置 |
| 24 | 伪类 `:closable` | Closable=true 时存在 |
| 25 | 伪类 `:has-progress` | ShowProgress=true 时存在 |

### 18.4 AvToastHost 测试

| # | 用例 | 预期 |
|---|------|------|
| 26 | MaxCount 超出时最早 Toast 被移除 | Items[0] ClosedReason=Overflow |
| 27 | Position=Top 时容器在顶部 | Canvas.Top == Offset |
| 28 | Position=Bottom 时容器在底部 | Canvas.Bottom == Offset |
| 29 | Spacing 令牌生效 | Toast 间距 == 12 |
| 30 | 鼠标悬停暂停 | AvToastItem.IsPaused == true |

---

## 19. Demo 11 区规划

| 区 | 标题 | 覆盖内容 |
|----|------|----------|
| 1 | 基础用法 | 4 种类型按钮（Info / Success / Warning / Error），点击弹出对应 Toast |
| 2 | 自定义时长 | Duration 输入框 + 按钮（1s / 3s / 5s / 不关闭） |
| 3 | 弹出位置 | 6 个位置按钮，点击弹出 TopLeft / Top / TopRight / BottomLeft / Bottom / BottomRight |
| 4 | 尺寸 | SM / MD / LG 三档切换 |
| 5 | 进度条 | ShowProgress 开关 + 带进度条的 Toast |
| 6 | 悬停暂停 | 弹出带进度条的 Toast，鼠标悬停观察暂停效果 |
| 7 | 自定义图标 | 替换默认图标为自定义 Path / Control |
| 8 | 不可关闭 | Closable=false 的 Toast |
| 9 | ToastRef 控制 | Show 返回 ToastRef，按钮手动 Close + 等待 OnClose 结果 |
| 10 | 全局配置 | 修改 DefaultDuration / DefaultPosition / MaxCount，观察后续 Toast 行为 |
| 11 | 批量与清空 | 快速连续弹出 10 条 Toast（测试 MaxCount 溢出）+ Clear 按钮 |

---

## 20. 迁移指南

### 从 Avalonia 内置 NotificationManager 迁移

```csharp
// ❌ 旧代码
var manager = new WindowNotificationManager(topLevel)
{
    Position = NotificationPosition.TopRight,
    MaxItems = 5
};
manager.Show(new Notification("标题", "消息", NotificationType.Information));

// ✅ 新代码
ToastService.Initialize(topLevel);
ToastService.Info("消息");  // Toast 无标题，仅消息文字
```

| 旧 API | 新 API | 说明 |
|--------|--------|------|
| `WindowNotificationManager` | `ToastService` | 服务替代管理器 |
| `NotificationPosition.TopRight` | `ToastPosition.TopRight` | 枚举名变更 |
| `NotificationType.Information` | `ToastType.Info` | 枚举名变更 |
| `Notification.Title` | — | Toast 无标题（需标题用 Notification D7） |
| `Notification.Message` | `ToastOptions.Message` | 属性名一致 |
| `MaxItems` | `ToastService.MaxCount` | 属性名变更 |
| `Show(Notification)` | `Show(ToastOptions)` / `Info()` / `Success()` | 便捷方法 |

---

## 21. 常见问题

### Q1：Toast 不显示？

检查是否调用了 `ToastService.Initialize(topLevel)`。未初始化时 `Show` 会抛 `InvalidOperationException`。

### Q2：Toast 位置不对？

确认 `TopLevel` 的 `Bounds` 正确。`AvToastHost` 根据 `TopLevel.Bounds` 计算位置，窗口大小变化时自动更新。

### Q3：多个 Window 场景？

每个 `TopLevel` 需要独立调用 `ToastService.Initialize`。内部使用 `ConditionalWeakTable<TopLevel, ToastHostCollection>` 管理，不会跨 Window 泄漏。

### Q4：Duration=0 的 Toast 如何关闭？

只能通过 `ToastRef.Close()` 或 `ToastService.Clear()` 手动关闭。建议同时设置 `Closable=true`。

### Q5：动画卡顿？

检查 `ThemeManager.MotionScale` 是否为 0（ReducedMotion 模式）。若非 0，可能是渲染负载过高，尝试减少 `MaxCount`。

### Q6：如何在 ViewModel 中使用？

```csharp
// ViewModel 中直接调用静态服务
ToastService.Success("操作成功");

// 或通过 ICommand
[RelayCommand]
private void Save() => ToastService.Success("保存成功");
```

### Q7：Toast 与 Notification 如何选择？

- **Toast**：轻量、自动消失、无标题、无操作按钮 → 操作结果反馈
- **Notification**：带标题、可长时间停留、有操作按钮 → 需要用户关注/操作的通知

---

## 22. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.0 | 2026-07-27 | 初始文档：4 类型 / 6 位置 / 服务驱动 / 堆叠 / 进度条 / 悬停暂停 / ToastRef / ReducedMotion |
