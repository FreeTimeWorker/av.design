# Av.Tooltip 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-07-27
> **状态**: 规划中（Task D1.1 - 文档先行）
> **相关任务**: `组件开发后续计划.md` § Phase D · 组件 D1 · Task D1.1 ~ D1.3
> **参考蓝本**: [Av.Switch.md](./Av.Switch.md) / [Av.CheckBox.md](./Av.CheckBox.md) / [Av.TextBox.md](./Av.TextBox.md)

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
11. [Size / Variant](#11-size--variant)
12. [触发模式与延迟](#12-触发模式与延迟)
13. [箭头定位与偏移](#13-箭头定位与偏移)
14. [与 Avalonia 内置 ToolTip 的差异](#14-与-avalonia-内置-tooltip-的差异)
15. [无障碍（Accessibility）](#15-无障碍accessibility)
16. [与 FormItem 集成契约](#16-与-formitem-集成契约)
17. [单元测试矩阵](#17-单元测试矩阵)
18. [Demo 11 区规划](#18-demo-11-区规划)
19. [迁移指南](#19-迁移指南)
20. [常见问题](#20-常见问题)
21. [版本历史](#21-版本历史)

---

## 1. 概述

`Av.Tooltip` 程序集提供**附加属性服务** + **独立控件**两种使用模式：

- **`AvTooltip`**：附加属性服务，命名空间 `Av.Tooltip.Controls`。通过 `AvTooltip.Content` / `AvTooltip.Placement` / `AvTooltip.ShowDelay` 等附加属性，为任意 `Control` 添加悬浮提示，无需修改宿主控件模板。这是**最常用**的使用方式。
- **`AvTooltipPopup`**：独立弹出层控件，继承自 `ContentControl`，命名空间 `Av.Tooltip.Controls`。承载实际渲染（背景 + 箭头 + 内容），由 `AvTooltip` 附加属性服务自动创建和管理，也可独立使用（如手动控制显示/隐藏）。

组件提供 12 方位弹出、3 种触发模式（Hover / Focus / Manual）、可配置显示/隐藏延迟、箭头指示器、淡入淡出动画、3 种尺寸、深色/浅色主题自动适配。所有样式均通过 `DynamicResource` 引用，支持主题动态切换。

> **与 Avalonia 内置 `ToolTip` 的关键差异**（详见 §14）：
> 1. **12 方位定位**（内置仅 8 方位），支持 `TopLeft` / `Top` / `TopRight` / `RightTop` / `Right` / `RightBottom` / `BottomRight` / `Bottom` / `BottomLeft` / `LeftBottom` / `Left` / `LeftTop`
> 2. **箭头指示器**（内置无箭头），通过 `PART_Arrow` 渲染，方向随 Placement 自动旋转
> 3. **3 种触发模式**（内置仅 Hover），支持 `Hover` / `Focus` / `Manual`
> 4. **可配置延迟**（内置固定延迟），`ShowDelay` / `HideDelay` 独立控制
> 5. **主题化**（内置样式不可控），所有画刷/尺寸/动画走 `DynamicResource`
> 6. **手动控制**（内置无 API），`IsOpen` 附加属性支持代码触发/关闭

### 核心能力

- **附加属性模式**：在任意控件上设置 `avt:AvTooltip.Content="提示文字"` 即可生效
- **12 方位弹出**：`Placement` 枚举覆盖 4 边 × 3 对齐 = 12 种位置
- **3 种触发模式**：`Hover`（鼠标悬停）/ `Focus`（键盘聚焦）/ `Manual`（代码控制）
- **延迟控制**：`ShowDelay`（默认 300ms）/ `HideDelay`（默认 100ms）独立配置
- **箭头指示器**：`ShowArrow`（默认 true），方向随 Placement 自动旋转
- **偏移微调**：`HorizontalOffset` / `VerticalOffset` 精确调整弹出位置
- **富内容**：`Content` 支持 `string` 或任意 `object`（控件/布局/图标等）
- **3 种尺寸**：`Size` 枚举 SM / MD / LG，控制内边距/字号/圆角
- **动画**：淡入淡出 + 轻微位移（`Opacity + TranslateY/TranslateX`），时长/缓动走令牌
- **ReducedMotion**：`ThemeManager.MotionScale == 0` 时禁用动画
- **主题动态切换**：所有画刷/尺寸/动画通过 `DynamicResource` 引用

### 视觉概览

```
                    ┌─────────────────────┐
                    │   提示文字内容       │  ← AvTooltipPopup（PART_Root）
                    └─────────┬───────────┘
                              ▲              ← PART_Arrow（箭头，方向随 Placement 旋转）
                    ──────────┼──────────────
                    │  宿主控件  │              ← 附加了 avt:AvTooltip.Content 的控件
                    └──────────┘

Placement 枚举 12 方位：
        TopLeft    Top    TopRight
           ┌───────┼───────┐
   LeftTop │       │       │ RightTop
   Left    │  宿主  │       │ Right
 LeftBottom│       │       │ RightBottom
           └───────┼───────┘
      BottomLeft  Bottom  BottomRight
```

---

## 2. 属性列表

### 2.1 AvTooltip 附加属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Content` | `object?` | `null` | 提示内容：`string` 直接显示文字；`object` 渲染为 ContentPresenter 内容。为 `null` 时不显示 Tooltip |
| `Placement` | `TooltipPlacement` | `Top` | 弹出方位，12 种选择（详见 §3.1） |
| `ShowDelay` | `int` | `300` | 鼠标进入后延迟显示的毫秒数；`0` 表示立即显示 |
| `HideDelay` | `int` | `100` | 鼠标离开后延迟隐藏的毫秒数；`0` 表示立即隐藏 |
| `Trigger` | `TooltipTrigger` | `Hover` | 触发模式：`Hover` / `Focus` / `Manual`（详见 §3.2） |
| `IsOpen` | `bool` | `false` | 当前是否显示；`Manual` 模式下由外部控制，`Hover`/`Focus` 模式下为只读反映 |
| `ShowArrow` | `bool` | `true` | 是否显示箭头指示器 |
| `HorizontalOffset` | `double` | `0` | 水平偏移量（像素），正值向右偏移 |
| `VerticalOffset` | `double` | `0` | 垂直偏移量（像素），正值向下偏移 |
| `Size` | `TooltipSize` | `MD` | 尺寸变体：SM / MD / LG |
| `MaxWidth` | `double` | `300` | 提示框最大宽度；超出时文字换行 |
| `Tip` | `object?` | `null` | `Content` 的别名，与 Avalonia 内置 `ToolTip.Tip` 语义一致，方便迁移 |

### 2.2 AvTooltipPopup 控件属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Content` | `object?` | `null` | 提示内容（继承自 `ContentControl`） |
| `Placement` | `TooltipPlacement` | `Top` | 弹出方位 |
| `ShowArrow` | `bool` | `true` | 是否显示箭头 |
| `HorizontalOffset` | `double` | `0` | 水平偏移 |
| `VerticalOffset` | `double` | `0` | 垂直偏移 |
| `Size` | `TooltipSize` | `MD` | 尺寸变体 |
| `MaxWidth` | `double` | `300` | 最大宽度 |
| `IsOpen` | `bool` | `false` | 是否可见 |
| `Target` | `Control?` | `null` | 定位参考的宿主控件；独立使用时必须设置 |
| `Background` | `IBrush?` (继承) | `Av.Brush.Tooltip.Background` | 提示框背景色 |
| `Foreground` | `IBrush?` (继承) | `Av.Brush.Tooltip.Foreground` | 提示框文字颜色 |
| `BorderBrush` | `IBrush?` (继承) | `Av.Brush.Tooltip.Border` | 提示框边框色 |
| `CornerRadius` | `CornerRadius` (继承) | `Av.Corner.Tooltip` | 提示框圆角 |
| `BorderThickness` | `Thickness` (继承) | `Av.Thickness.Tooltip.Border` | 提示框边框厚度 |

### 只读派生属性（DirectProperty）

| 属性名 | 类型 | 所属 | 说明 |
|--------|------|------|------|
| `ActualPlacement` | `TooltipPlacement` | AvTooltipPopup | 实际弹出方位（当首选方位空间不足时自动翻转到对侧） |
| `IsVisible` | `bool` | AvTooltipPopup | 当前是否可见（与 `IsOpen` 同步，供模板绑定） |

---

## 3. 枚举类型

### 3.1 TooltipPlacement

```csharp
/// <summary>
/// Tooltip 弹出方位，12 种选择。
/// 命名规则：方向 + 对齐（Top = 垂直居中对齐，TopLeft = 左对齐，TopRight = 右对齐）。
/// </summary>
public enum TooltipPlacement
{
    /// <summary>上方居中</summary>
    Top,
    /// <summary>上方左对齐</summary>
    TopLeft,
    /// <summary>上方右对齐</summary>
    TopRight,
    /// <summary>下方居中</summary>
    Bottom,
    /// <summary>下方左对齐</summary>
    BottomLeft,
    /// <summary>下方右对齐</summary>
    BottomRight,
    /// <summary>右侧居中</summary>
    Right,
    /// <summary>右侧顶部对齐</summary>
    RightTop,
    /// <summary>右侧底部对齐</summary>
    RightBottom,
    /// <summary>左侧居中</summary>
    Left,
    /// <summary>左侧顶部对齐</summary>
    LeftTop,
    /// <summary>左侧底部对齐</summary>
    LeftBottom
}
```

### 3.2 TooltipTrigger

```csharp
/// <summary>
/// Tooltip 触发模式。
/// </summary>
public enum TooltipTrigger
{
    /// <summary>鼠标悬停触发（默认）</summary>
    Hover,
    /// <summary>键盘聚焦触发（Tab / 点击聚焦后显示）</summary>
    Focus,
    /// <summary>手动控制（通过 IsOpen 附加属性代码触发）</summary>
    Manual
}
```

### 3.3 TooltipSize

```csharp
/// <summary>
/// Tooltip 尺寸变体。
/// </summary>
public enum TooltipSize
{
    /// <summary>小尺寸：Padding 4×8，FontSize 12</summary>
    SM,
    /// <summary>中尺寸：Padding 6×12，FontSize 13（默认）</summary>
    MD,
    /// <summary>大尺寸：Padding 8×16，FontSize 14</summary>
    LG
}
```

---

## 4. 路由事件

### AvTooltipPopup 路由事件

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `Opened` | Bubble | `RoutedEventArgs` | Tooltip 弹出显示后触发 |
| `Closed` | Bubble | `RoutedEventArgs` | Tooltip 隐藏后触发 |
| `PlacementChanged` | Bubble | `TooltipPlacementChangedEventArgs` | 实际弹出方位变化时触发（自动翻转场景） |

### TooltipPlacementChangedEventArgs 数据

| 字段 | 类型 | 说明 |
|------|------|------|
| `OldPlacement` | `TooltipPlacement` | 之前的实际方位 |
| `NewPlacement` | `TooltipPlacement` | 当前的实际方位 |

---

## 5. 主题资源令牌

### 5.1 画刷令牌（Av.Brush.Tooltip.*）

| 令牌键 | 类型 | Light 默认 | Dark 默认 | 说明 |
|--------|------|-----------|----------|------|
| `Av.Brush.Tooltip.Background` | SolidColorBrush | `palette:Neutral:800` | `palette:Neutral:700` | 提示框背景色（深色背景 + 浅色文字，与常见 Tooltip 设计一致） |
| `Av.Brush.Tooltip.Foreground` | SolidColorBrush | `palette:Neutral:50` | `palette:Neutral:50` | 提示框文字颜色 |
| `Av.Brush.Tooltip.Border` | SolidColorBrush | `palette:Neutral:700` | `palette:Neutral:600` | 提示框边框色（可选，默认与背景同色系略浅） |
| `Av.Brush.Tooltip.Arrow` | SolidColorBrush | `palette:Neutral:800` | `palette:Neutral:700` | 箭头填充色（与 Background 一致） |
| `Av.Brush.Tooltip.Shadow` | SolidColorBrush | `#1A000000` | `#1A000000` | 阴影色（低透明度黑色） |

### 5.2 尺寸令牌（Av.Double.Tooltip.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Double.Tooltip.FontSize.SM` | double | 12 | SM 尺寸字号 |
| `Av.Double.Tooltip.FontSize.MD` | double | 13 | MD 尺寸字号 |
| `Av.Double.Tooltip.FontSize.LG` | double | 14 | LG 尺寸字号 |
| `Av.Double.Tooltip.ArrowSize` | double | 6 | 箭头尺寸（宽=高=此值） |
| `Av.Double.Tooltip.MaxWidth` | double | 300 | 默认最大宽度 |
| `Av.Double.Tooltip.Offset` | double | 8 | Tooltip 与宿主控件的间距（含箭头） |
| `Av.Double.Tooltip.LineHeight` | double | 1.5 | 行高倍率 |

### 5.3 厚度令牌（Av.Thickness.Tooltip.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Thickness.Tooltip.Padding.SM` | Thickness | 4,4,4,4 | SM 内边距 |
| `Av.Thickness.Tooltip.Padding.MD` | Thickness | 6,6,6,6 | MD 内边距 |
| `Av.Thickness.Tooltip.Padding.LG` | Thickness | 8,8,8,8 | LG 内边距 |
| `Av.Thickness.Tooltip.Border` | Thickness | 1,1,1,1 | 边框厚度 |
| `Av.Thickness.Tooltip.Shadow` | Thickness | 0,2,8,0 | 阴影偏移（水平,垂直,模糊,扩展） |

### 5.4 圆角令牌（Av.Corner.Tooltip.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Corner.Tooltip` | CornerRadius | 6 | 提示框圆角 |

### 5.5 动画令牌（Av.Duration.Tooltip.* / Av.Easing.Tooltip.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Duration.Tooltip.Show` | Duration | 0:0:0.15 | 淡入时长 |
| `Av.Duration.Tooltip.Hide` | Duration | 0:0:0.10 | 淡出时长 |
| `Av.Easing.Tooltip.Show` | Easing | CubicEaseOut | 淡入缓动 |
| `Av.Easing.Tooltip.Hide` | Easing | CubicEaseIn | 淡出缓动 |

### 5.6 过渡动画令牌（Av.Transition.Tooltip.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Transition.Tooltip.Opacity` | Transition | Opacity 150ms CubicEaseOut | 透明度过渡 |
| `Av.Transition.Tooltip.Translate` | Transition | TranslateY -4→0 150ms CubicEaseOut | 位移过渡（Top 方向；其他方向自动调整轴） |

---

## 6. 模板结构

### 6.1 AvTooltipPopup 模板

```
AvTooltipPopup
└── Border#PART_Root                    ← 根容器，承载背景/边框/圆角/阴影
    ├── Border#PART_Arrow               ← 箭头指示器（ShowArrow=true 时可见）
    │   └── (旋转/位移由 Placement 驱动)
    └── ContentPresenter#PART_Content   ← 内容呈现器
```

### 6.2 PART 常量定义

```csharp
public static class AvTooltipPopupParts
{
    public const string Root = "PART_Root";
    public const string Arrow = "PART_Arrow";
    public const string Content = "PART_Content";
}
```

### 6.3 模板 XAML 骨架

```xml
<ControlTemplate>
  <Border x:Name="PART_Root"
          Background="{DynamicResource Av.Brush.Tooltip.Background}"
          BorderBrush="{DynamicResource Av.Brush.Tooltip.Border}"
          BorderThickness="{DynamicResource Av.Thickness.Tooltip.Border}"
          CornerRadius="{DynamicResource Av.Corner.Tooltip}"
          BoxShadow="0 2 8 0 {DynamicResource Av.Brush.Tooltip.Shadow}">
    <Grid>
      <!-- 箭头：通过 Rotation + Translate 定位 -->
      <Border x:Name="PART_Arrow"
              Width="{DynamicResource Av.Double.Tooltip.ArrowSize}"
              Height="{DynamicResource Av.Double.Tooltip.ArrowSize}"
              Background="{DynamicResource Av.Brush.Tooltip.Arrow}"
              RenderTransformOrigin="0.5,0.5">
        <Border.RenderTransform>
          <TransformGroup>
            <RotateTransform Angle="45"/>
            <TranslateTransform X="0" Y="0"/>
          </TransformGroup>
        </Border.RenderTransform>
      </Border>
      <!-- 内容 -->
      <ContentPresenter x:Name="PART_Content"
                        Content="{TemplateBinding Content}"
                        ContentTemplate="{TemplateBinding ContentTemplate}"
                        MaxWidth="{TemplateBinding MaxWidth}"
                        TextBlock.Foreground="{DynamicResource Av.Brush.Tooltip.Foreground}"
                        TextBlock.FontSize="{DynamicResource Av.Double.Tooltip.FontSize.MD}"
                        TextBlock.LineHeight="{DynamicResource Av.Double.Tooltip.LineHeight}"/>
    </Grid>
  </Border>
</ControlTemplate>
```

---

## 7. 伪类映射

### 7.1 AvTooltipPopup 伪类

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:size-sm` | `Size == SM` | SM 内边距 + 字号 |
| `:size-md` | `Size == MD` | MD 内边距 + 字号（默认） |
| `:size-lg` | `Size == LG` | LG 内边距 + 字号 |
| `:placement-top` | `Placement == Top / TopLeft / TopRight` | 箭头朝下 |
| `:placement-bottom` | `Placement == Bottom / BottomLeft / BottomRight` | 箭头朝上 |
| `:placement-left` | `Placement == Left / LeftTop / LeftBottom` | 箭头朝右 |
| `:placement-right` | `Placement == Right / RightTop / RightBottom` | 箭头朝左 |
| `:no-arrow` | `ShowArrow == false` | 隐藏箭头 |
| `:visible` | `IsOpen == true` | 显示状态（动画目标） |
| `:hidden` | `IsOpen == false` | 隐藏状态（Opacity=0） |

### 7.2 伪类分组

```csharp
// 尺寸伪类
private static readonly string[] SizeClasses = { ":size-sm", ":size-md", ":size-lg" };

// 方位伪类
private static readonly string[] PlacementClasses =
{
    ":placement-top", ":placement-bottom", ":placement-left", ":placement-right"
};
```

---

## 8. 键盘交互

Tooltip 本身**不接收键盘焦点**（`Focusable = false`），它是宿主控件的附属视觉层。键盘交互通过宿主控件间接触发：

| 按键 | 宿主行为 | Tooltip 行为 |
|------|----------|-------------|
| `Tab` | 焦点移入宿主 | `Trigger=Focus` 时显示 |
| `Shift+Tab` | 焦点移出宿主 | `Trigger=Focus` 时隐藏 |
| `Esc` | — | `Trigger=Manual` 时关闭（`IsOpen=false`） |
| `Enter` / `Space` | 宿主激活 | 不影响 Tooltip |

> **Esc 关闭规则**：仅在 `Trigger=Manual` 模式下，按下 Esc 会将 `IsOpen` 置为 `false`。`Hover` / `Focus` 模式下 Esc 不干预（由鼠标/焦点自然控制）。

---

## 9. 焦点链

Tooltip 不参与 Tab 焦点链。弹出层使用 `Popup`（`IsLightDismissEnabled=True`），不拦截焦点。

- **Hover 模式**：鼠标进入宿主 → 延迟显示；鼠标离开宿主（含进入 Tooltip 区域）→ 延迟隐藏
- **Focus 模式**：宿主获得焦点 → 显示；宿主失去焦点 → 隐藏
- **Manual 模式**：完全由外部代码控制 `IsOpen`

---

## 10. 主题 token

### 10.1 tooltip.toml 结构

```toml
[[tokens]]
name = "Tooltip"
scoped = true
states = [
  "Background",
  "Foreground",
  "Border",
  "Arrow",
  "Shadow"
]

[[tokens]]
name = "Tooltip.FontSize"
kind = "double"
values = ["SM=12", "MD=13", "LG=14"]

[[tokens]]
name = "Tooltip.ArrowSize"
kind = "double"
values = ["Default=6"]

[[tokens]]
name = "Tooltip.MaxWidth"
kind = "double"
values = ["Default=300"]

[[tokens]]
name = "Tooltip.Offset"
kind = "double"
values = ["Default=8"]

[[tokens]]
name = "Tooltip.LineHeight"
kind = "double"
values = ["Default=1.5"]

[[tokens]]
name = "Tooltip.Padding"
kind = "thickness"
values = ["SM=4,4,4,4", "MD=6,6,6,6", "LG=8,8,8,8"]

[[tokens]]
name = "Tooltip.Border"
kind = "thickness"
values = ["Default=1,1,1,1"]

[[tokens]]
name = "Tooltip.Corner"
kind = "radius"
values = ["Default=6"]

[[tokens]]
name = "Tooltip.Duration"
kind = "duration"
values = ["Show=0:0:0.15", "Hide=0:0:0.10"]

[[tokens]]
name = "Tooltip.Easing"
kind = "easing"
values = ["Show=CubicEaseOut", "Hide=CubicEaseIn"]
```

---

## 11. Size / Variant

### 11.1 尺寸规格

| 尺寸 | Padding | FontSize | MaxWidth | 用途 |
|------|---------|----------|----------|------|
| SM | 4×4 | 12 | 200 | 简短标签（图标提示、状态文字） |
| MD | 6×6 | 13 | 300 | 通用提示（默认） |
| LG | 8×8 | 14 | 400 | 较长说明文字、多行内容 |

### 11.2 无 Variant

Tooltip 无 Variant 变体。视觉统一为深色背景 + 浅色文字 + 圆角 + 可选箭头，这是业界 Tooltip 的标准设计（与 Button/TextBox 的 Outline/Filled/Underline 变体不同，Tooltip 不需要多种视觉风格）。

---

## 12. 触发模式与延迟

### 12.1 Hover 模式（默认）

```
鼠标进入宿主 → 启动 ShowDelay 计时器 → 到期 → IsOpen=true → 淡入动画
鼠标离开宿主 → 启动 HideDelay 计时器 → 到期 → IsOpen=false → 淡出动画
鼠标从宿主进入 Tooltip 区域 → 取消 HideDelay 计时器 → 保持显示
鼠标从 Tooltip 离开 → 启动 HideDelay 计时器 → 到期 → 隐藏
```

> **鼠标进入 Tooltip 区域不隐藏**：这是与 Avalonia 内置 ToolTip 的关键差异。内置 ToolTip 在鼠标离开宿主后立即隐藏，无法让用户将鼠标移到 Tooltip 上（如复制提示文字）。AvTooltip 支持鼠标在宿主与 Tooltip 之间移动时保持显示。

### 12.2 Focus 模式

```
宿主获得键盘焦点 → IsOpen=true → 淡入
宿主失去键盘焦点 → IsOpen=false → 淡出
```

`ShowDelay` / `HideDelay` 在 Focus 模式下**不生效**（焦点切换是即时事件，延迟无意义）。

### 12.3 Manual 模式

```
外部代码设置 IsOpen=true → 显示
外部代码设置 IsOpen=false → 隐藏
Esc 键 → IsOpen=false
```

`ShowDelay` / `HideDelay` 在 Manual 模式下**不生效**（由外部完全控制时序）。

### 12.4 延迟边界

| 场景 | 行为 |
|------|------|
| `ShowDelay=0` | 鼠标进入立即显示（无淡入动画，直接 Opacity=1） |
| `HideDelay=0` | 鼠标离开立即隐藏 |
| `ShowDelay < 0` | 视为 `0` |
| `HideDelay < 0` | 视为 `0` |
| 鼠标快速进出 | 取消前一个计时器，以最后一次操作为准 |
| 等待期间修改 `ShowDelay` | 待发显示计时器立即按新延迟重排；改为 `0`/负值 → 立即显示 |
| 等待期间修改 `HideDelay` | 待发隐藏计时器立即按新延迟重排；改为 `0`/负值 → 立即隐藏 |

---

## 13. 箭头定位与偏移

### 13.1 箭头方向

| Placement 组 | 箭头方向 | RotateTransform.Angle | 箭头位置 |
|-------------|----------|----------------------|----------|
| Top / TopLeft / TopRight | 朝下 | 45° | Tooltip 底部中央 |
| Bottom / BottomLeft / BottomRight | 朝上 | 225° | Tooltip 顶部中央 |
| Left / LeftTop / LeftBottom | 朝右 | 135° | Tooltip 右侧中央 |
| Right / RightTop / RightBottom | 朝左 | 315° | Tooltip 左侧中央 |

### 13.2 箭头对齐

| Placement | 箭头水平位置 | 箭头垂直位置 |
|-----------|-------------|-------------|
| Top / Bottom | 居中（HorizontalAlignment=Center） | — |
| TopLeft / BottomLeft | 左偏（距左 12px） | — |
| TopRight / BottomRight | 右偏（距右 12px） | — |
| Left / Right | — | 居中（VerticalAlignment=Center） |
| LeftTop / RightTop | — | 上偏（距顶 12px） |
| LeftBottom / RightBottom | — | 下偏（距底 12px） |

### 13.3 自动翻转

当首选方位空间不足时（Tooltip 超出视口边界），自动翻转到对侧：

| 首选 | 翻转目标 |
|------|----------|
| Top → | Bottom |
| Bottom → | Top |
| Left → | Right |
| Right → | Left |

翻转后 `ActualPlacement` 更新为实际方位，触发 `PlacementChanged` 事件。对齐方式保持不变（如 `TopLeft` 翻转为 `BottomLeft`）。

### 13.4 偏移微调

`HorizontalOffset` / `VerticalOffset` 在 Placement 计算完成后叠加：

- `HorizontalOffset`：正值向右偏移，负值向左
- `VerticalOffset`：正值向下偏移，负值向上

偏移不影响箭头位置（箭头始终对准宿主中心）。

---

## 14. 与 Avalonia 内置 ToolTip 的差异

| 特性 | Avalonia ToolTip | AvTooltip |
|------|-----------------|-----------|
| 使用方式 | `ToolTip.Tip` 附加属性 | `AvTooltip.Content` 附加属性 |
| 方位数 | 8（PlacementMode 枚举） | 12（TooltipPlacement 枚举） |
| 箭头 | 无 | 有（`ShowArrow` 控制） |
| 触发模式 | 仅 Hover | Hover / Focus / Manual |
| 延迟控制 | 全局 `ToolTip.ShowDuration` | 每实例 `ShowDelay` / `HideDelay` |
| 手动控制 | 无 | `IsOpen` 附加属性 |
| 主题化 | 内置样式，不可控 | 完全主题化（DynamicResource） |
| 鼠标进入 Tooltip | 立即隐藏 | 保持显示（可交互） |
| 动画 | 无 | 淡入淡出 + 位移 |
| 尺寸 | 无 | SM / MD / LG |
| MaxWidth | 无 | 可配置（默认 300） |
| 自动翻转 | 有 | 有（+ PlacementChanged 事件） |

### 迁移路径

```xml
<!-- Avalonia 内置 -->
<Button ToolTip.Tip="点击保存" ToolTip.Placement="Top" />

<!-- AvTooltip -->
<Button avt:AvTooltip.Content="点击保存"
        avt:AvTooltip.Placement="Top"
        avt:AvTooltip.ShowArrow="True" />
```

`AvTooltip.Tip` 是 `Content` 的别名，方便从 `ToolTip.Tip` 迁移：

```xml
<Button avt:AvTooltip.Tip="点击保存" />
```

---

## 15. 无障碍（Accessibility）

### 15.1 ARIA 语义

Tooltip 弹出层设置 `AutomationProperties.AutomationId` = `"AvTooltipPopup"`，宿主控件通过 `AutomationProperties.HelpText` 暴露 Tooltip 内容，确保屏幕阅读器可获取提示信息。

### 15.2 对比度

- 深色背景 + 浅色文字默认对比度 > 7:1（WCAG AAA）
- Dark 主题下 `Neutral:700` 背景 + `Neutral:50` 文字，对比度 > 7:1

### 15.3 ReducedMotion

当 `ThemeManager.MotionScale == 0` 时：
- 淡入淡出动画禁用（直接 Opacity=1/0）
- 位移动画禁用

### 15.4 高对比度

`Av.Theme.Contrast.DefaultContrastAdjuster` 自动调整 Tooltip 画刷对比度，确保在高对比度模式下仍可读。

---

## 16. 与 FormItem 集成契约

Tooltip 与 FormItem 的集成方式为**消费端**：FormItem 的 `ErrorMessage` 可通过 `AvTooltip.Content` 展示，而非 FormItem 内嵌错误文字。

```xml
<avfi:AvFormItem Label="用户名" HasError="{Binding HasError}" ErrorMessage="{Binding ErrorMsg}">
  <avt:AvTextBox avt:AvTooltip.Content="{Binding $parent[avfi:AvFormItem].ErrorMessage}"
                 avt:AvTooltip.Trigger="Focus"
                 avt:AvTooltip.Placement="Right" />
</avfi:AvFormItem>
```

> **Why**：部分表单场景（如紧凑表格内联编辑）空间不足以显示 FormItem 内嵌错误文字，此时用 Tooltip 展示错误信息更合适。FormItem 本身不自动绑定 AvTooltip，由业务方按需配置。

---

## 17. 单元测试矩阵

### 17.1 AvTooltip 附加属性测试

| # | 测试用例 | 预期结果 |
|---|----------|----------|
| 1 | 设置 `Content` 为字符串 | 附加属性值正确存储 |
| 2 | 设置 `Content` 为 null | 不创建 Tooltip |
| 3 | 设置 `Placement` 为各枚举值 | 附加属性值正确存储 |
| 4 | 设置 `ShowDelay` / `HideDelay` | 附加属性值正确存储 |
| 5 | 设置 `Trigger` 为各枚举值 | 附加属性值正确存储 |
| 6 | 设置 `IsOpen` 为 true（Manual 模式） | Tooltip 显示 |
| 7 | 设置 `IsOpen` 为 false | Tooltip 隐藏 |
| 8 | 同一宿主设置 `Content` 后再清空 | Tooltip 销毁 |
| 9 | 多个宿主各自独立设置 | 互不干扰 |
| 10 | `Tip` 与 `Content` 同时设置 | `Content` 优先 |

### 17.2 AvTooltipPopup 控件测试

| # | 测试用例 | 预期结果 |
|---|----------|----------|
| 11 | 默认属性值 | Placement=Top, ShowArrow=true, Size=MD, MaxWidth=300 |
| 12 | Size 变更触发伪类 | `:size-sm` / `:size-md` / `:size-lg` 正确切换 |
| 13 | Placement 变更触发伪类 | `:placement-top` / `:placement-bottom` / `:placement-left` / `:placement-right` 正确切换 |
| 14 | ShowArrow=false 触发 `:no-arrow` | 箭头隐藏 |
| 15 | IsOpen 变更触发 `:visible` / `:hidden` | 伪类正确切换 |
| 16 | 自动翻转更新 `ActualPlacement` | 空间不足时翻转到对侧 |
| 17 | `Opened` / `Closed` 事件 | IsOpen 变化时正确触发 |
| 18 | `PlacementChanged` 事件 | 自动翻转时触发 |

---

## 18. Demo 11 区规划

| 区号 | 标题 | 展示内容 |
|------|------|----------|
| 1 | 基础用法 | `avt:AvTooltip.Content="提示文字"` 挂在 Button / TextBlock / Icon 上 |
| 2 | 12 方位 | 3×4 Grid 展示全部 Placement 枚举值，每个按钮带对应方位 Tooltip |
| 3 | 触发模式 | Hover（默认）/ Focus（输入框聚焦显示）/ Manual（按钮控制 IsOpen） |
| 4 | 延迟配置 | ShowDelay=0/300/1000 三档 + HideDelay=0/100/500 三档，对比体验 |
| 5 | 箭头开关 | ShowArrow=true/false 对比 |
| 6 | 尺寸变体 | SM / MD / LG 三档，展示字号/内边距差异 |
| 7 | 富内容 | Content 放置图标+文字 / 多行文字 / 自定义控件（如带链接的提示） |
| 8 | 偏移微调 | HorizontalOffset / VerticalOffset 滑块实时调整 |
| 9 | MaxWidth | 长文字 + MaxWidth=150/300/500 对比换行效果 |
| 10 | FormItem 集成 | 输入框 + Focus 触发 Tooltip 显示校验错误信息 |
| 11 | 主题切换 | Light / Dark 切换，Tooltip 颜色正确跟随 |

---

## 19. 迁移指南

### 19.1 从 Avalonia ToolTip 迁移

| 步骤 | 操作 |
|------|------|
| 1 | 添加命名空间 `xmlns:avt="using:Av.Tooltip.Controls"` |
| 2 | 将 `ToolTip.Tip="xxx"` 替换为 `avt:AvTooltip.Content="xxx"` 或 `avt:AvTooltip.Tip="xxx"` |
| 3 | 将 `ToolTip.Placement="Top"` 替换为 `avt:AvTooltip.Placement="Top"` |
| 4 | 如需箭头，添加 `avt:AvTooltip.ShowArrow="True"` |
| 5 | 如需延迟控制，添加 `avt:AvTooltip.ShowDelay="300"` / `avt:AvTooltip.HideDelay="100"` |
| 6 | 如需手动控制，设置 `avt:AvTooltip.Trigger="Manual"` + `avt:AvTooltip.IsOpen="{Binding ...}"` |

### 19.2 注意事项

- `AvTooltip` 与 Avalonia 内置 `ToolTip` **可共存**，不会冲突
- `AvTooltip.Content` 为 `null` 时不创建弹出层（与 `ToolTip.Tip` 行为一致）
- `AvTooltip.Tip` 是 `Content` 的别名，两者同时设置时 `Content` 优先

---

## 20. 常见问题

### Q1: Tooltip 显示后鼠标移到 Tooltip 上会隐藏吗？

不会。AvTooltip 支持鼠标在宿主与 Tooltip 之间移动时保持显示。只有鼠标同时离开宿主和 Tooltip 区域后，经过 `HideDelay` 延迟才会隐藏。这是与 Avalonia 内置 ToolTip 的关键差异。

### Q2: 如何在代码中手动控制 Tooltip？

```csharp
// 显示
AvTooltip.SetIsOpen(myControl, true);

// 隐藏
AvTooltip.SetIsOpen(myControl, false);
```

前提是 `AvTooltip.SetTrigger(myControl, TooltipTrigger.Manual)`。

### Q3: Tooltip 内容可以是控件吗？

可以。`Content` 类型为 `object?`，支持字符串和任意 Avalonia 控件：

```xml
<Button avt:AvTooltip.Placement="Top">
  <avt:AvTooltip.Content>
    <StackPanel>
      <TextBlock Text="标题" FontWeight="Bold"/>
      <TextBlock Text="详细说明文字" Opacity="0.8"/>
    </StackPanel>
  </avt:AvTooltip.Content>
</Button>
```

### Q4: 为什么 Tooltip 没有显示？

检查清单：
1. `Content` / `Tip` 是否为 `null`（null 时不创建弹出层）
2. `Trigger` 是否为 `Manual` 但 `IsOpen` 未设置为 `true`
3. `ShowDelay` 是否过大（等待时间不够）
4. 宿主控件是否 `IsEnabled=false`（禁用控件不触发 Tooltip）

### Q5: 如何禁用全局 Tooltip？

目前无全局开关。可通过 `ThemeManager.MotionScale == 0` 禁用动画，或业务层在 ViewModel 中控制 `IsOpen`。

### Q6: Tooltip 的 z-order 如何？

Tooltip 使用 `Popup` 弹出层，z-order 高于普通控件，但低于 Dialog / MessageBox 等模态层。

---

## 21. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.0 | 2026-07-27 | 初始文档：附加属性服务 + 独立控件 + 12 方位 + 3 触发模式 + 箭头 + 动画 + 3 尺寸 |
