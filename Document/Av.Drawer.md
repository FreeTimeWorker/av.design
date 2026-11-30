# Av.Drawer 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-07-27
> **状态**: 已完成（Task D4.1）
> **相关任务**: `组件开发后续计划.md` § Phase D · 组件 D4 · Task D4.1 ~ D4.2
> **参考蓝本**: [Av.Dialog.md](./Av.Dialog.md) / [Av.Toast.md](./Av.Toast.md) / [Av.Tooltip.md](./Av.Tooltip.md)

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
11. [Size / Placement / Push](#11-size--placement--push)
12. [DrawerService API 设计](#12-drawerservice-api-设计)
13. [遮罩层与推挤模式](#13-遮罩层与推挤模式)
14. [与 Dialog 的差异](#14-与-dialog-的差异)
15. [无障碍（Accessibility）](#15-无障碍accessibility)
16. [与 FormItem 集成契约](#16-与-formitem-集成契约)
17. [单元测试矩阵](#17-单元测试矩阵)
18. [Demo 11 区规划](#18-demo-11-区规划)
19. [迁移指南](#19-迁移指南)
20. [常见问题](#20-常见问题)
21. [版本历史](#21-版本历史)

---

## 1. 概述

`Av.Drawer` 程序集提供**抽屉面板**组件，包含 3 个核心类型：

- **`AvDrawer`**：抽屉面板控件，继承自 `ContentControl`，命名空间 `Av.Drawer.Controls`。从屏幕边缘滑入，承载自定义内容（表单/详情/筛选等）。
- **`DrawerService`**：静态服务类，命名空间 `Av.Drawer.Services`。提供 `ShowAsync` / `CloseAsync` 等异步方法，返回 `Task<DialogResult>`。
- **`DrawerOverlay`**：抽屉遮罩层控件，继承自 `Canvas`，命名空间 `Av.Drawer.Controls`。挂载到 Window 的 Overlay 层，负责遮罩、焦点陷阱、ESC 关闭调度。

组件提供 4 个方向（Left/Right/Top/Bottom）、可配置宽度/高度、遮罩层、焦点陷阱、ESC 关闭、推挤主内容、动画（Translate + Opacity）。所有样式均通过 `DynamicResource` 引用，支持主题动态切换。

> **与 Dialog 的关键差异**：
> 1. **位置**：Drawer 从屏幕边缘滑入；Dialog 居中弹出
> 2. **尺寸**：Drawer 宽/高可配置，通常较大；Dialog 固定宽度
> 3. **推挤**：Drawer 支持 Push 模式，推挤主内容；Dialog 覆盖
> 4. **内容**：Drawer 适合复杂表单/详情/筛选；Dialog 适合确认/提示

### 核心能力

- **4 个方向**：Left / Right / Top / Bottom
- **自定义尺寸**：Width / Height 可配置
- **遮罩层**：半透明黑色遮罩，点击可关闭（`MaskClosable`）
- **推挤模式**：`IsPush` 推挤主内容而非覆盖
- **焦点陷阱**：Tab 循环在 Drawer 内，不跳出遮罩层
- **ESC 关闭**：按 ESC 等同于 Cancel
- **动画**：Translate + Opacity 入场，时长/缓动走令牌
- **ReducedMotion**：`ThemeManager.MotionScale == 0` 时禁用动画
- **主题动态切换**：所有画刷/尺寸/动画通过 `DynamicResource` 引用

### 视觉概览

```
┌─────────────────────────────────────────────────────────────┐
│                       DrawerOverlay                          │
│  ┌───────────────────────────────────────────────────────┐  │
│  │                       Mask                             │  │ ← 半透明黑色遮罩（点击可关闭）
│  │   ┌──────────┐                                        │  │
│  │   │  Drawer  │                                        │  │ ← 从左侧滑入
│  │   │          │                                        │  │
│  │   │  Title   │                                        │  │
│  │   │  [×]     │                                        │  │
│  │   │──────────│                                        │  │
│  │   │  Content │                                        │  │
│  │   │          │                                        │  │
│  │   │──────────│                                        │  │
│  │   │ [确定]   │                                        │  │
│  │   └──────────┘                                        │  │
│  └───────────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────────┘
```

---

## 2. 属性列表

### 2.1 AvDrawer 控件属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Title` | `string?` | `null` | 抽屉标题 |
| `Content` | `object?` (继承) | `null` | 抽屉内容（自定义控件/文字等） |
| `Placement` | `DrawerPlacement` | `Right` | 抽屉方向：Left / Right / Top / Bottom |
| `Size` | `double` | `378` | 抽屉宽度（Left/Right）或高度（Top/Bottom） |
| `IsOpen` | `bool` | `false` | 是否打开 |
| `ShowCloseButton` | `bool` | `true` | 是否显示关闭按钮 |
| `CloseOnMask` | `bool` | `true` | 点击遮罩是否关闭 |
| `CloseOnEscape` | `bool` | `true` | 按 ESC 是否关闭 |
| `HasMask` | `bool` | `true` | 是否显示遮罩 |
| `MaskClosable` | `bool` | `true` | 点击遮罩是否关闭（与 CloseOnMask 等价） |
| `IsPush` | `bool` | `false` | 是否推挤主内容 |
| `DrawerId` | `string?` | `null` | 唯一标识，由 DrawerService 自动生成 |
| `Background` | `IBrush?` (继承) | `Av.Brush.Drawer.Background` | 抽屉背景色 |
| `Foreground` | `IBrush?` (继承) | `Av.Brush.Drawer.Foreground` | 抽屉文字颜色 |
| `BorderBrush` | `IBrush?` (继承) | `Av.Brush.Drawer.Border` | 抽屉边框色 |
| `CornerRadius` | `CornerRadius` (继承) | `Av.Corner.Drawer` | 抽屉圆角 |
| `BorderThickness` | `Thickness` (继承) | `Av.Thickness.Drawer.Border` | 抽屉边框厚度 |

### 只读派生属性（DirectProperty）

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `HasTitle` | `bool` | `Title` 不为空 |

### 2.2 DrawerOverlay 容器属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `MaskBrush` | `IBrush?` | `Av.Brush.Drawer.Mask` | 遮罩画刷 |
| `MaskClosable` | `bool` | `true` | 点击遮罩是否关闭抽屉 |
| `CurrentDrawer` | `AvDrawer?` | `null` | 当前显示的抽屉（只读） |

### 2.3 DrawerService 配置属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `DefaultPlacement` | `DrawerPlacement` | `Right` | 全局默认方向 |
| `DefaultSize` | `double` | `378` | 全局默认宽度/高度 |
| `DefaultCloseOnMask` | `bool` | `true` | 全局默认点击遮罩关闭 |
| `DefaultCloseOnEscape` | `bool` | `true` | 全局默认 ESC 关闭 |
| `IsInitialized` | `bool` | `false` | 服务是否已初始化 |

---

## 3. 枚举类型

### 3.1 DrawerPlacement

```csharp
/// <summary>
/// Drawer 方向。
/// </summary>
public enum DrawerPlacement
{
    /// <summary>从左侧滑入</summary>
    Left,
    /// <summary>从右侧滑入</summary>
    Right,
    /// <summary>从顶部滑入</summary>
    Top,
    /// <summary>从底部滑入</summary>
    Bottom
}
```

---

## 4. 路由事件

### AvDrawer 路由事件

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `Opened` | Bubble | `RoutedEventArgs` | 抽屉打开后触发 |
| `Closed` | Bubble | `DrawerClosedEventArgs` | 抽屉关闭后触发 |
| `Closing` | Bubble | `DrawerClosingEventArgs` | 抽屉即将关闭时触发（可取消） |

### DrawerClosedEventArgs 数据

| 字段 | 类型 | 说明 |
|------|------|------|
| `DrawerId` | `string?` | 关闭的 Drawer 唯一标识 |
| `Result` | `DialogResult` | 用户响应结果 |
| `CloseReason` | `DrawerCloseReason` | 关闭原因 |

### DrawerCloseReason 枚举

```csharp
/// <summary>
/// Drawer 关闭原因。
/// </summary>
public enum DrawerCloseReason
{
    /// <summary>用户点击关闭按钮</summary>
    CloseButton,
    /// <summary>用户点击遮罩</summary>
    Mask,
    /// <summary>用户按 ESC</summary>
    Escape,
    /// <summary>通过 DrawerRef.Close() 手动关闭</summary>
    Manual,
    /// <summary>DrawerService.Clear() 清空</summary>
    Clear
}
```

---

## 5. 主题资源令牌

### 5.1 画刷令牌（Av.Brush.Drawer.*）

| 令牌键 | 类型 | Light 默认 | Dark 默认 | 说明 |
|--------|------|-----------|----------|------|
| `Av.Brush.Drawer.Background` | SolidColorBrush | `palette:Neutral:0` | `palette:Neutral:800` | 抽屉背景色 |
| `Av.Brush.Drawer.Foreground` | SolidColorBrush | `palette:Neutral:900` | `palette:Neutral:50` | 抽屉文字颜色 |
| `Av.Brush.Drawer.Border` | SolidColorBrush | `palette:Neutral:200` | `palette:Neutral:600` | 抽屉边框色 |
| `Av.Brush.Drawer.Mask` | SolidColorBrush | `#80000000` | `#80000000` | 遮罩层颜色 |
| `Av.Brush.Drawer.Shadow` | SolidColorBrush | `#1A000000` | `#1A000000` | 阴影色 |
| `Av.Brush.Drawer.Title.Foreground` | SolidColorBrush | `palette:Neutral:900` | `palette:Neutral:50` | 标题文字颜色 |
| `Av.Brush.Drawer.CloseButton.Foreground` | SolidColorBrush | `palette:Neutral:400` | `palette:Neutral:500` | 关闭按钮颜色 |
| `Av.Brush.Drawer.CloseButton.Foreground.Hover` | SolidColorBrush | `palette:Neutral:600` | `palette:Neutral:300` | 关闭按钮悬停颜色 |

### 5.2 尺寸令牌（Av.Double.Drawer.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Double.Drawer.DefaultSize` | double | 378 | 默认宽度/高度 |
| `Av.Double.Drawer.MinSize` | double | 200 | 最小宽度/高度 |
| `Av.Double.Drawer.MaxSize` | double | 600 | 最大宽度/高度 |
| `Av.Double.Drawer.Title.FontSize` | double | 16 | 标题字号 |
| `Av.Double.Drawer.CloseButtonSize` | double | 24 | 关闭按钮尺寸 |

### 5.3 厚度令牌（Av.Thickness.Drawer.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Thickness.Drawer.Padding` | Thickness | 24,16,24,24 | 抽屉内边距 |
| `Av.Thickness.Drawer.Border` | Thickness | 0,0,0,0 | 边框厚度（默认无边框） |
| `Av.Thickness.Drawer.Shadow` | Thickness | 0,0,16,0 | 阴影偏移 |
| `Av.Thickness.Drawer.Title.Margin` | Thickness | 0,0,0,16 | 标题下边距 |

### 5.4 圆角令牌（Av.Corner.Drawer.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Corner.Drawer` | CornerRadius | 0 | 抽屉圆角（默认直角） |

### 5.5 动画令牌（Av.Duration.Drawer.* / Av.Easing.Drawer.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Duration.Drawer.Show` | Duration | 0:0:0.250 | 入场动画时长 |
| `Av.Duration.Drawer.Hide` | Duration | 0:0:0.200 | 出场动画时长 |
| `Av.Easing.Drawer.Show` | Easing | CubicEaseOut | 入场缓动 |
| `Av.Easing.Drawer.Hide` | Easing | CubicEaseIn | 出场缓动 |

---

## 6. 模板结构

### 6.1 AvDrawer 模板

```
AvDrawer (ContentControl)
└── PART_Root (Border)                          ← 背景/边框/圆角/阴影
    └── Grid RowDefinitions="Auto,*,Auto"
        ├── PART_TitleRow (Grid)                ← Row 0；标题 + 关闭按钮
        │   ├── PART_Title (TextBlock)
        │   └── PART_CloseButton (Button)        ← ShowCloseButton=true 时可见
        ├── PART_ContentPresenter (ContentPresenter)  ← Row 1
        └── PART_Footer (ContentPresenter)       ← Row 2；底部区域（可选）
```

### 6.2 DrawerOverlay 模板

```
DrawerOverlay (Canvas)
└── PART_Mask (Border)                          ← 遮罩层，全屏覆盖
    └── PART_DrawerContainer (Panel)            ← 抽屉定位容器
        └── AvDrawer                             ← 当前抽屉
```

### 6.3 PART 常量定义

```csharp
// AvDrawer
public static class DrawerParts
{
    public const string Root = "PART_Root";
    public const string TitleRow = "PART_TitleRow";
    public const string Title = "PART_Title";
    public const string CloseButton = "PART_CloseButton";
    public const string ContentPresenter = "PART_ContentPresenter";
    public const string Footer = "PART_Footer";
}

// DrawerOverlay
public static class DrawerOverlayParts
{
    public const string Mask = "PART_Mask";
    public const string DrawerContainer = "PART_DrawerContainer";
}
```

---

## 7. 伪类映射

### 7.1 AvDrawer 伪类

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:placement-left` | `Placement == Left` | 从左侧滑入 |
| `:placement-right` | `Placement == Right` | 从右侧滑入 |
| `:placement-top` | `Placement == Top` | 从顶部滑入 |
| `:placement-bottom` | `Placement == Bottom` | 从底部滑入 |
| `:has-title` | `Title` 不为空 | 显示标题行 |
| `:no-title` | `Title` 为空 | 隐藏标题行 |
| `:closable` | `ShowCloseButton == true` | 显示关闭按钮 |
| `:has-mask` | `HasMask == true` | 显示遮罩 |
| `:push` | `IsPush == true` | 推挤主内容 |
| `:entering` | 入场动画进行中 | Translate + Opacity |
| `:leaving` | 出场动画进行中 | Translate + Opacity |

---

## 8. 键盘交互

| 按键 | 行为 |
|------|------|
| `Tab` | 在抽屉内容之间循环导航（焦点陷阱） |
| `Shift+Tab` | 反向循环导航 |
| `Esc` | 关闭抽屉（`CloseOnEscape=true` 时） |

---

## 9. 焦点链

抽屉打开时：

1. 焦点自动移动到抽屉内第一个可聚焦控件
2. `Tab` 循环在抽屉内，不跳出遮罩层（焦点陷阱）
3. 关闭后焦点恢复到打开前的元素

---

## 10. 主题 token

### drawer.toml 完整结构

```toml
# Themes/tokens/drawer.toml

# ── 画刷令牌 ──

[[tokens]]
name = "Drawer.Background"
kind = "brush"
values = ["Light=palette:Neutral:0", "Dark=palette:Neutral:800"]

[[tokens]]
name = "Drawer.Foreground"
kind = "brush"
values = ["Light=palette:Neutral:900", "Dark=palette:Neutral:50"]

[[tokens]]
name = "Drawer.Border"
kind = "brush"
values = ["Light=palette:Neutral:200", "Dark=palette:Neutral:600"]

[[tokens]]
name = "Drawer.Mask"
kind = "brush"
values = ["Light=#80000000", "Dark=#80000000"]

[[tokens]]
name = "Drawer.Shadow"
kind = "brush"
values = ["Light=#1A000000", "Dark=#1A000000"]

[[tokens]]
name = "Drawer.Title.Foreground"
kind = "brush"
values = ["Light=palette:Neutral:900", "Dark=palette:Neutral:50"]

[[tokens]]
name = "Drawer.CloseButton.Foreground"
kind = "brush"
values = ["Light=palette:Neutral:400", "Dark=palette:Neutral:500"]

[[tokens]]
name = "Drawer.CloseButton.Foreground.Hover"
kind = "brush"
values = ["Light=palette:Neutral:600", "Dark=palette:Neutral:300"]

# ── 尺寸令牌 ──

[[tokens]]
name = "Drawer.DefaultSize"
kind = "double"
values = ["378"]

[[tokens]]
name = "Drawer.MinSize"
kind = "double"
values = ["200"]

[[tokens]]
name = "Drawer.MaxSize"
kind = "double"
values = ["600"]

[[tokens]]
name = "Drawer.Title.FontSize"
kind = "double"
values = ["16"]

[[tokens]]
name = "Drawer.CloseButtonSize"
kind = "double"
values = ["24"]

# ── 厚度令牌 ──

[[tokens]]
name = "Drawer.Padding"
kind = "thickness"
values = ["24,16,24,24"]

[[tokens]]
name = "Drawer.Border"
kind = "thickness"
values = ["0,0,0,0"]

[[tokens]]
name = "Drawer.Shadow"
kind = "thickness"
values = ["0,0,16,0"]

[[tokens]]
name = "Drawer.Title.Margin"
kind = "thickness"
values = ["0,0,0,16"]

# ── 圆角令牌 ──

[[tokens]]
name = "Drawer"
kind = "corner"
values = ["0"]

# ── 动画时长令牌 ──

[[tokens]]
name = "Drawer.Duration.Show"
kind = "duration"
values = ["0:0:0.250"]

[[tokens]]
name = "Drawer.Duration.Hide"
kind = "duration"
values = ["0:0:0.200"]

# ── 动画缓动令牌 ──

[[tokens]]
name = "Drawer.Easing.Show"
kind = "easing"
values = ["CubicEaseOut"]

[[tokens]]
name = "Drawer.Easing.Hide"
kind = "easing"
values = ["CubicEaseIn"]
```

---

## 11. Size / Placement / Push

### 11.1 Placement 规格

| Placement | 宽度 | 高度 | 滑入方向 |
|-----------|------|------|----------|
| Left | `Size` | 100% | 从左向右 |
| Right | `Size` | 100% | 从右向左 |
| Top | 100% | `Size` | 从上向下 |
| Bottom | 100% | `Size` | 从下向上 |

### 11.2 Push 模式

`IsPush=true` 时，抽屉推挤主内容而非覆盖：

- Left：主内容向右偏移 `Size` 像素
- Right：主内容向左偏移 `Size` 像素
- Top：主内容向下偏移 `Size` 像素
- Bottom：主内容向上偏移 `Size` 像素

---

## 12. DrawerService API 设计

### 12.1 初始化

```csharp
// 在 App.axaml.cs 或 MainWindow 构造时调用一次
DrawerService.Initialize(topLevel);
```

### 12.2 Show 方法族

```csharp
// 基础方法
Task ShowAsync(object content, string? title = null, DrawerPlacement? placement = null, double? size = null, bool? closeOnMask = null, bool? closeOnEscape = null);

// 配置式方法
Task ShowAsync(DrawerOptions options);

// 关闭
Task CloseAsync();
void Close();
```

### 12.3 DrawerOptions 配置类

```csharp
public class DrawerOptions
{
    public object? Content { get; set; }
    public string? Title { get; set; }
    public DrawerPlacement? Placement { get; set; }
    public double? Size { get; set; }
    public bool? CloseOnMask { get; set; }
    public bool? CloseOnEscape { get; set; }
    public bool? HasMask { get; set; }
    public bool? IsPush { get; set; }
    public bool? ShowCloseButton { get; set; }
}
```

---

## 13. 遮罩层与推挤模式

`DrawerOverlay` 挂载到 `OverlayLayer`，负责：

1. 渲染半透明遮罩（`MaskBrush`）
2. 点击遮罩关闭抽屉（`MaskClosable`）
3. 管理焦点陷阱（Tab 循环在抽屉内）
4. ESC 关闭
5. 抽屉定位（根据 Placement）
6. Push 模式下推挤主内容

---

## 14. 与 Dialog 的差异

| 特性 | AvDrawer | AvDialog |
|------|----------|----------|
| 位置 | 屏幕边缘 | 居中 |
| 尺寸 | 宽/高可配置 | 固定宽度 |
| 推挤 | 支持 Push 模式 | 不支持 |
| 内容 | 复杂表单/详情/筛选 | 确认/提示 |
| 按钮 | 无预设按钮 | 预设按钮组 |
| 动画 | Translate 滑入 | Scale 缩放 |

---

## 15. 无障碍（Accessibility）

1. **ARIA 角色**：抽屉设置 `AutomationProperties.AutomationId = "Drawer"`；`Role = "dialog"`
2. **屏幕阅读器**：抽屉打开时播报标题 + 内容
3. **焦点管理**：打开时焦点自动移入，关闭时恢复
4. **键盘可达**：Tab / Shift+Tab 循环，Esc 可关闭
5. **高对比度**：前景/背景对比度符合 WCAG AA

---

## 16. 与 FormItem 集成契约

抽屉常用于筛选面板/详情编辑等场景：

```csharp
private async void OnFilterClick()
{
    var filterVm = new FilterViewModel();
    await DrawerService.ShowAsync(new FilterView { DataContext = filterVm }, "筛选条件", DrawerPlacement.Right);
    // 抽屉关闭后读取 filterVm 属性
    ApplyFilter(filterVm.GetFilter());
}
```

---

## 17. 单元测试矩阵

| # | 用例 | 预期 |
|---|------|------|
| 1 | `ShowAsync(content)` 打开抽屉 | 抽屉可见 |
| 2 | ESC 关闭 | `CloseOnEscape=true` 时关闭 |
| 3 | 点击遮罩关闭 | `CloseOnMask=true` 时关闭 |
| 4 | 点击遮罩不关闭 | `CloseOnMask=false` 时不关闭 |
| 5 | 焦点陷阱 | Tab 不跳出抽屉 |
| 6 | 焦点恢复 | 关闭后焦点恢复到打开前元素 |
| 7 | Placement Left/Right/Top/Bottom | 方向正确 |
| 8 | Size 配置 | 宽度/高度正确 |
| 9 | Push 模式 | 主内容偏移 |
| 10 | 无遮罩 | `HasMask=false` 时无遮罩 |
| 11 | 无标题 | `Title=null` 时标题行隐藏 |

---

## 18. Demo 11 区规划

| 区 | 标题 | 覆盖内容 |
|----|------|----------|
| 1 | 基础用法 | 右侧抽屉 |
| 2 | 方向 | Left / Right / Top / Bottom |
| 3 | 尺寸 | 自定义宽度/高度 |
| 4 | 自定义内容 | 表单抽屉 |
| 5 | 遮罩关闭 | `CloseOnMask` 开关 |
| 6 | ESC 关闭 | `CloseOnEscape` 开关 |
| 7 | 无遮罩 | `HasMask=false` |
| 8 | 推挤模式 | `IsPush=true` |
| 9 | 无标题 | `Title=null` |
| 10 | 无关闭按钮 | `ShowCloseButton=false` |
| 11 | 多层嵌套 | 抽屉内打开新抽屉 |

---

## 19. 迁移指南

### 从 Flyout 迁移

```csharp
// ❌ 旧代码
var flyout = new Flyout { Content = new MyPanel() };
flyout.ShowAt(anchor);

// ✅ 新代码
await DrawerService.ShowAsync(new MyPanel(), "面板标题", DrawerPlacement.Right);
```

---

## 20. 常见问题

### Q1：如何获取用户输入？

通过自定义 Content 传递 ViewModel，抽屉关闭后读取 ViewModel 属性：

```csharp
var vm = new FormViewModel();
await DrawerService.ShowAsync(new FormView { DataContext = vm }, "表单");
var data = vm.GetData();
```

### Q2：如何阻止关闭？

订阅 `Closing` 事件，设置 `e.Cancel = true`。

### Q3：多个抽屉嵌套？

支持。每次 `ShowAsync` 创建新的 `DrawerOverlay` 层。

---

## 21. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.0 | 2026-07-27 | 初始文档 |
