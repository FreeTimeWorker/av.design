# Av.Progress 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-08-12
> **状态**: 已完成（Task D5.1）
> **相关任务**: `组件开发后续计划.md` § Phase D · 组件 D5 · Task D5.1 ~ D5.2
> **参考蓝本**: [Av.Drawer.md](./Av.Drawer.md) / [Av.Slider.md](./Av.Slider.md) / [Av.Switch.md](./Av.Switch.md)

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
11. [尺寸 / 类型 / 百分比规格](#11-尺寸--类型--百分比规格)
12. [内部绘制控件 CircleProgressView](#12-内部绘制控件-circleprogressview)
13. [无障碍（Accessibility）](#13-无障碍accessibility)
14. [与 FormItem 集成契约](#14-与-formitem-集成契约)
15. [单元测试矩阵](#15-单元测试矩阵)
16. [Demo 区规划](#16-demo-区规划)
17. [迁移指南](#17-迁移指南)
18. [常见问题](#18-常见问题)
19. [已知限制与后续增强](#19-已知限制与后续增强)
20. [版本历史](#20-版本历史)

---

## 1. 概述

`Av.Progress` 程序集提供**进度条**组件，包含 2 个类型：

- **`AvProgress`**：进度条主控件，继承自 `TemplatedControl`，命名空间 `Av.Progress.Controls`。支持线形（Line）与圆形（Circle）两种类型、3 档尺寸（SM/MD/LG）、4 种状态（Active/Success/Warning/Error）、百分比文本显示与自定义格式。
- **`CircleProgressView`**：圆形进度绘制控件，继承自 `Control`，命名空间 `Av.Progress.Controls`。模板内部控件，使用 `DrawingContext` 直接绘制背景圆弧与前景圆弧，一般无需在业务代码中直接使用。

组件通过 `DynamicResource` 引用 `Av.Brush.Progress.*` / `Av.Double.Progress.*` / `Av.Corner.Progress.*` 主题令牌，画刷由 `Av.Theme.Semantic.Rules.ProgressRule` 按 Light/Dark 主题注入，支持主题动态切换。

### 核心能力

- **两种类型**：`Type = Line`（线形）/ `Circle`（圆形）
- **三档尺寸**：`Size = SM / MD / LG`，分别映射轨道高度 6/8/12、圆直径 60/80/120
- **四种状态**：`Status = Active / Success / Warning / Error`，联动填充色与文本色
- **百分比文本**：`ShowText` 控制显隐，`Format` 自定义格式，默认 `"{0:F0}%"`
- **百分比钳制**：`Percent = Clamp(Value / Max * 100, 0, 100)`，`Max <= 0` 时按 0 处理
- **圆形描边**：`StrokeWidth` 可配置，默认 6；`PenLineCap.Round` 圆头端点
- **非交互控件**：`Focusable = False`，不参与键盘/焦点导航
- **主题动态切换**：全部画刷通过 `DynamicResource` 引用

### 视觉概览

```
Line 类型：                     Circle 类型：
┌──────────────────────────┐   ┌─────────────┐
│ ████████░░░░░░░░░░  40%  │   │   ╭─────╮   │
│ ──────── 轨道背景 ──────── │   │  ╱  40%  ╲  │  ← 文本居中叠加于圆
└──────────────────────────┘   │ ╱ ╲       ╱ ╲ │
                               │ │  圆弧   │ │
                               │ ╲ ╱       ╲ ╱ │
                               │  ╲─────────╱  │
                               └─────────────┘
```

### 与计划文档的差异

`组件开发后续计划.md` D5.1 目标描述为「`Status(Normal/Success/Error)` / `Indeterminate`」，实际实现枚举为 **Active/Success/Warning/Error**（无 Normal，多 Warning），且 **`Indeterminate` 属性未实现**（Indeterminate 动画为 D5.2 目标）。本文档以实际代码为准。

---

## 2. 属性列表

### 2.1 AvProgress 控件属性（StyledProperty）

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Value` | `double` | `0` | 当前进度值。`Percent = Clamp(Value / Max * 100, 0, 100)` |
| `Max` | `double` | `100` | 进度最大值。`Max <= 0` 时 `Percent` 恒为 0 |
| `Type` | `ProgressType` | `Line` | 进度条类型：Line / Circle |
| `Size` | `ProgressSize` | `MD` | 尺寸档位：SM / MD / LG，联动轨道高度与圆直径 |
| `Status` | `ProgressStatus` | `Active` | 状态：Active / Success / Warning / Error，联动填充色与文本色 |
| `ShowText` | `bool` | `true` | 是否显示百分比文本 |
| `Format` | `string?` | `null` | 百分比文本格式，`null` 时使用默认 `"{0:F0}%"`。当前实现仅传入 `Percent` 一个参数，格式串只支持单个 `{0}` 占位符（详见 [§18 常见问题](#18-常见问题)） |
| `StrokeWidth` | `double` | `6` | 圆形（Circle）模式描边宽度，透传至 `PART_CircleView` |

### 2.2 AvProgress 只读派生属性（DirectProperty）

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `Percent` | `double` | 计算百分比，范围恒为 [0, 100]；`Max > 0` 时 = `Clamp(Value / Max * 100, 0, 100)`，`Max <= 0` 时为 0 |
| `PercentText` | `string` | 格式化后的百分比文本，= `string.Format(Format ?? "{0:F0}%", Percent)` |

### 2.3 AvProgress 主题默认设置（非属性，由主题样式注入）

| 项 | 值 | 说明 |
|----|-----|------|
| `Background` | `Transparent` | 模板根元素背景 |
| `Focusable` | `False` | 非交互控件，不参与 Tab 导航 |

### 2.4 CircleProgressView 控件属性（内部控件，StyledProperty）

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Percent` | `double` | `0` | 圆弧百分比，绘制时再次钳制到 [0, 100] |
| `StrokeWidth` | `double` | `6` | 描边宽度，参与测量：`MeasureOverride` 返回 `StrokeWidth * 2 + 10` |
| `TrackBrush` | `IBrush?` | `null` | 背景圆弧画刷（完整圆环） |
| `FillBrush` | `IBrush?` | `null` | 前景圆弧画刷 |

> 说明：`CircleProgressView` 由 `AvProgress` 模板内部实例化（`PART_CircleView`），模板中通过 `TemplateBinding` 注入 `Percent` / `StrokeWidth`，画刷由模板 `DynamicResource` 注入。业务代码一般无需直接使用。

---

## 3. 枚举类型

### 3.1 ProgressType

```csharp
/// <summary>
/// 进度条类型。
/// </summary>
public enum ProgressType
{
    /// <summary>线形进度条</summary>
    Line,
    /// <summary>圆形进度条</summary>
    Circle
}
```

### 3.2 ProgressSize

```csharp
/// <summary>
/// 进度条尺寸档位。
/// </summary>
public enum ProgressSize
{
    /// <summary>小</summary>
    SM,
    /// <summary>中（默认）</summary>
    MD,
    /// <summary>大</summary>
    LG
}
```

### 3.3 ProgressStatus

```csharp
/// <summary>
/// 进度条状态。
/// </summary>
public enum ProgressStatus
{
    /// <summary>进行中（默认，主色填充）</summary>
    Active,
    /// <summary>成功</summary>
    Success,
    /// <summary>警告</summary>
    Warning,
    /// <summary>错误</summary>
    Error
}
```

---

## 4. 路由事件

`AvProgress` / `CircleProgressView` **均未定义任何路由事件**（无 RoutedEvent）。进度展示为纯状态驱动，不向外通知事件；如需在进度变化时响应，直接绑定 `Value` / `Percent` / `PercentText` 即可。

---

## 5. 主题资源令牌

### 5.1 画刷令牌（Av.Brush.Progress.*，13 个）

| 令牌键 | Light 默认 | Dark 默认 | 用途 |
|--------|-----------|----------|------|
| `Av.Brush.Progress.TrackBg` | `palette:Neutral:200` | `palette:Neutral:600` | Line 轨道背景色 |
| `Av.Brush.Progress.TrackFill` | `palette:Primary:500` | `palette:Primary:400` | Line 填充条颜色（Active 状态） |
| `Av.Brush.Progress.TrackFillSuccess` | `palette:Success:500` | `palette:Success:400` | Line 填充条颜色（Success 状态） |
| `Av.Brush.Progress.TrackFillWarning` | `palette:Warning:500` | `palette:Warning:400` | Line 填充条颜色（Warning 状态） |
| `Av.Brush.Progress.TrackFillError` | `palette:Error:500` | `palette:Error:400` | Line 填充条颜色（Error 状态） |
| `Av.Brush.Progress.CircleTrackBg` | `palette:Neutral:200` | `palette:Neutral:600` | Circle 背景圆弧颜色 |
| `Av.Brush.Progress.CircleTrackFill` | `palette:Primary:500` | `palette:Primary:400` | Circle 前景圆弧颜色（Active 状态） |
| `Av.Brush.Progress.CircleTrackFillSuccess` | `palette:Success:500` | `palette:Success:400` | Circle 前景圆弧颜色（Success 状态） |
| `Av.Brush.Progress.CircleTrackFillWarning` | `palette:Warning:500` | `palette:Warning:400` | Circle 前景圆弧颜色（Warning 状态） |
| `Av.Brush.Progress.CircleTrackFillError` | `palette:Error:500` | `palette:Error:400` | Circle 前景圆弧颜色（Error 状态） |
| `Av.Brush.Progress.TextFg` | `palette:Neutral:600` | `palette:Neutral:300` | 百分比文本颜色 |
| `Av.Brush.Progress.TextFgSuccess` | `palette:Success:500` | `palette:Success:400` | 百分比文本颜色（Success 状态） |
| `Av.Brush.Progress.TextFgError` | `palette:Error:500` | `palette:Error:400` | 百分比文本颜色（Error 状态） |

> 注意：**不存在 `TextFgWarning` 令牌**——Warning 状态仅改变填充色，文本色仍使用 `TextFg`（Progress.States.axaml 中 Warning 仅覆盖填充色，不覆盖文本色）。

### 5.2 尺寸令牌（Av.Double.Progress.*，7 个）

| 令牌键 | 默认值 | 说明 |
|--------|--------|------|
| `Av.Double.Progress.TrackHeightSM` | 6 | Line 轨道高度（SM） |
| `Av.Double.Progress.TrackHeightMD` | 8 | Line 轨道高度（MD，默认） |
| `Av.Double.Progress.TrackHeightLG` | 12 | Line 轨道高度（LG） |
| `Av.Double.Progress.CircleDiameterSM` | 60 | Circle 圆直径（SM） |
| `Av.Double.Progress.CircleDiameterMD` | 80 | Circle 圆直径（MD，默认） |
| `Av.Double.Progress.CircleDiameterLG` | 120 | Circle 圆直径（LG） |
| `Av.Double.Progress.CircleStrokeWidth` | 6 | Circle 描边宽度。**当前模板未引用该令牌**（模板用 `TemplateBinding StrokeWidth`，控件默认值 6 与之一致），预留令牌 |

### 5.3 圆角令牌（Av.Corner.Progress.*，1 个）

| 令牌键 | 默认值 | 说明 |
|--------|--------|------|
| `Av.Corner.Progress.Track` | 9999 | Line 轨道 / 填充条圆角（胶囊形） |

### 5.4 动画令牌

**无**。`progress.toml` 未定义 `Av.Duration.Progress.*` / `Av.Easing.Progress.*` 令牌——当前版本无动画（Indeterminate 动画为 D5.2 目标，届时补充）。

---

## 6. 模板结构

### 6.1 AvProgress 模板

```
AvProgress (TemplatedControl)                    ← Background=Transparent, Focusable=False
└── PART_Root (Grid)                             ← 模板根
    ├── PART_LineContainer (StackPanel)          ← Line 容器；Vertical, Spacing=4；
    │   │                                           IsVisible = Type==Line（ObjectConverters.Equal 转换）
    │   └── Grid (2 列：*, Auto)
    │       ├── PART_Track (Border)              ← 轨道背景；Background=TrackBg,
    │       │   │                                   CornerRadius=Av.Corner.Progress.Track,
    │       │   │                                   Height=TrackHeightMD（States 按 :size-* 覆盖）
    │       │   └── PART_TrackGrid (Grid)        ← 0*/100* 两列；代码按 Percent 重设星号比例
    │       │       └── PART_TrackFill (Border)  ← 填充条；Grid.Column=0,
    │       │                                       Background=TrackFill（States 按 :status-* 覆盖）
    │       └── PART_LineText (TextBlock)        ← 百分比文本；Text=PercentText, FontSize=14,
    │                                               Foreground=TextFg, Margin=8,0,0,0,
    │                                               IsVisible=ShowText
    └── PART_CircleContainer (Grid)              ← Circle 容器；IsVisible = Type==Circle,
        │                                           HorizontalAlignment=Left；两行 Auto,Auto
        ├── PART_CircleView (CircleProgressView) ← Row 0；Width/Height=CircleDiameterMD（States 按
        │   │                                       :size-* 覆盖），Percent=Percent,
        │   │                                       StrokeWidth=StrokeWidth,
        │   │                                       TrackBrush=CircleTrackBg, FillBrush=CircleTrackFill
        └── PART_CircleText (TextBlock)          ← Row 0；与圆重叠居中；Text=PercentText,
                                                    FontSize=16, FontWeight=SemiBold,
                                                    Foreground=TextFg, IsVisible=ShowText
```

> 布局说明：Circle 模式下 `PART_CircleView` 与 `PART_CircleText` 均位于 Row 0，文本水平/垂直居中叠加于圆中心（见 [§11](#11-尺寸--类型--百分比规格) 视觉示意）。

### 6.2 模板 PART 一览

| PART 名 | 类型 | 作用 |
|---------|------|------|
| `PART_Root` | `Grid` | 模板根容器 |
| `PART_LineContainer` | `StackPanel` | Line 类型容器（垂直，Spacing=4） |
| `PART_Track` | `Border` | Line 轨道背景（圆角胶囊） |
| `PART_TrackGrid` | `Grid` | 填充比例容器，双星号列（`0*` / `100*`），由代码按 `Percent` 重设列宽 |
| `PART_TrackFill` | `Border` | Line 填充条，状态色由伪类样式覆盖 |
| `PART_LineText` | `TextBlock` | Line 百分比文本 |
| `PART_CircleContainer` | `Grid` | Circle 类型容器 |
| `PART_CircleView` | `CircleProgressView` | 圆形绘制控件 |
| `PART_CircleText` | `TextBlock` | Circle 中心百分比文本 |

### 6.3 代码引用

`AvProgress.OnApplyTemplate` 仅以编程方式查找 `PART_TrackGrid`（用于按 `Percent` 设置星号列宽）；其余 PART 均通过 `Progress.States.axaml` 的模板选择器（`/template/`）按伪类覆盖属性。模板未定义任何 PART 常量类。

---

## 7. 伪类映射

### 7.1 AvProgress 伪类（9 个，均带冒号前缀）

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:type-line` | `Type == Line` | 显示 `PART_LineContainer` |
| `:type-circle` | `Type == Circle` | 显示 `PART_CircleContainer` |
| `:size-sm` | `Size == SM` | 轨道高度 6 / 圆直径 60 |
| `:size-md` | `Size == MD` | 轨道高度 8 / 圆直径 80 |
| `:size-lg` | `Size == LG` | 轨道高度 12 / 圆直径 120 |
| `:status-active` | `Status == Active` | 默认主色填充（`TrackFill` / `CircleTrackFill`） |
| `:status-success` | `Status == Success` | 填充色/文本色切为 Success 色 |
| `:status-warning` | `Status == Warning` | 填充色切为 Warning 色（文本色不变） |
| `:status-error` | `Status == Error` | 填充色/文本色切为 Error 色 |

> 伪类由 `AvProgress.UpdatePseudoClasses()` 维护，在构造函数及 `Type` / `Size` / `Status` 属性变更时刷新。`Value` / `Max` 变更不触发伪类刷新，仅更新 `Percent` / `PercentText` 与 Line 轨道比例。

---

## 8. 键盘交互

**不适用**。`AvProgress` 为纯展示控件：

- 主题样式设置 `Focusable = False`，不进入 Tab 导航链；
- 未重写 `OnKeyDown` / `OnKeyUp`，无任何按键行为；
- 无增删值、无拖拽调节能力（如需可交互调值，使用 `Av.Slider`）。

---

## 9. 焦点链

**不适用**。组件不聚焦、不参与焦点链，无焦点陷阱/焦点恢复逻辑。

---

## 10. 主题 token

### 10.1 progress.toml 完整结构

```toml
# Progress scoped visual states (Av.Brush.Progress.* / Av.Double.Progress.* / Av.Corner.Progress.*)

# ---- 画刷（12 个 state group） ----
[[tokens]]
name = "Progress"
scoped = true
states = [
  # Line Track (4)
  "TrackBg",
  "TrackFill",
  "TrackFillSuccess",
  "TrackFillWarning",
  "TrackFillError",
  # Circle Track (4)
  "CircleTrackBg",
  "CircleTrackFill",
  "CircleTrackFillSuccess",
  "CircleTrackFillWarning",
  "CircleTrackFillError",
  # Text (3)
  "TextFg",
  "TextFgSuccess",
  "TextFgError"
]

# ---- 尺寸（7 个 double） ----
[[tokens]]
name = "Double"
kind = "double"
values = [
  "Progress.TrackHeightSM=6",
  "Progress.TrackHeightMD=8",
  "Progress.TrackHeightLG=12",
  "Progress.CircleDiameterSM=60",
  "Progress.CircleDiameterMD=80",
  "Progress.CircleDiameterLG=120",
  "Progress.CircleStrokeWidth=6"
]

# ---- 圆角（1 个 radius） ----
[[tokens]]
name = "Corner"
kind = "radius"
values = [
  "Progress.Track=9999"
]
```

> 说明：`states` 分组实际展开为 13 个画刷键（`Av.Brush.Progress.*`），文件头注释的「12 个 state group」为笔误，以实际键清单为准（见 [§5.1](#51-画刷令牌avbrushprogress13-个)）。`progress.toml` 已通过 `Themes/keys.toml` 末尾 `#include "tokens/progress.toml"` 纳入 token 流。

### 10.2 ProgressRule 语义映射

- 实现：`Av.Theme/Semantic/Rules/ProgressRule.cs`（`internal sealed class ProgressRule : ISemanticRule`）
- 注册：`Av.Theme/Semantic/SemanticMapper.cs`（第 44 行）
- 匹配规则：`segments[1] == "Brush" && segments[2] == "Progress"`，按剩余路径（`segments.Skip(3)`）分发
- 映射逻辑：Light 用 `palette:*:500` 档、Dark 用 `palette:*:400` 档；`TrackBg` / `CircleTrackBg` 为 `Neutral:200`(L) / `Neutral:600`(D)；`TextFg` 为 `Neutral:600`(L) / `Neutral:300`(D)；未命中路径回退 `Neutral:300`
- 画刷分组：Line Track 5 + Circle Track 5 + Text 3 = 13 个

---

## 11. 尺寸 / 类型 / 百分比规格

### 11.1 Percent 计算规则

```
Percent = Max > 0 ? Clamp(Value / Max * 100, 0, 100) : 0
PercentText = string.Format(Format ?? "{0:F0}%", Percent)
```

| 输入 | 输出 |
|------|------|
| `Max <= 0` | `Percent = 0`（避免除零） |
| `Value / Max * 100 < 0` | 钳制为 0 |
| `Value / Max * 100 > 100` | 钳制为 100 |
| `Value == Max` | 100 |

### 11.2 Line 类型布局

Line 模式下 `PART_TrackGrid` 为双列星号网格，`UpdateVisualState()` 按 `Percent` 重设列宽：

```
ColumnDefinitions[0].Width = new GridLength(Percent, Star)
ColumnDefinitions[1].Width = new GridLength(Max(0, 100 - Percent), Star)
```

- `PART_TrackFill` 位于第 0 列，即按 `Percent` 百分比占据轨道宽度
- 仅在 `Type == Line` 且 `_partTrackGrid` 非空（模板已应用）且列数 ≥ 2 时生效

### 11.3 Size 尺寸表

| Size | Line 轨道高度（`Av.Double.Progress.TrackHeight*`） | Circle 直径（`Av.Double.Progress.CircleDiameter*`） |
|------|------|------|
| SM | 6 | 60 |
| MD（默认） | 8 | 80 |
| LG | 12 | 120 |

- Line 轨道高度由 `Progress.States.axaml` 中 `:size-*` 选择器同时覆盖 `PART_Track` 与 `PART_TrackFill`
- Circle 直径由 `:size-*` 选择器覆盖 `PART_CircleView` 的 Width/Height；`PART_CircleText` 不随尺寸变化

### 11.4 StrokeWidth（Circle 描边）

- 默认 6，与 `Av.Double.Progress.CircleStrokeWidth` 令牌一致（令牌当前未在模板引用）
- 透传至 `PART_CircleView`，圆弧端点 `PenLineCap.Round`
- `CircleProgressView.MeasureOverride` 返回 `StrokeWidth * 2 + 10` 的最小尺寸

---

## 12. 内部绘制控件 CircleProgressView

### 12.1 绘制规则

| 项 | 值 |
|----|-----|
| 背景圆弧 | `TrackBrush` 非空时绘制完整圆环（`DrawEllipse` + `Pen(TrackBrush, stroke)`） |
| 前景圆弧 | `percent = Clamp(Percent, 0, 100)`；`percent > 0` 且 `FillBrush` 非空时绘制 |
| 起点角度 | 90°（顶部，12 点方向） |
| 扫过方向 | `SweepDirection.Clockwise`，`sweepAngle = -percent / 100 * 360` |
| 端点样式 | `PenLineCap.Round` |
| 大弧标志 | `isLargeArc = |sweepAngle| > 180` |
| 几何 | `StreamGeometry`，`BeginFigure(start, false)` + `ArcTo(end, ...)` |
| 圆心/半径 | `center = min(Width, Height) / 2`，`radius = center - stroke / 2`；`radius <= 0` 时直接返回 |

### 12.2 变更联动

| 属性 | 联动 |
|------|------|
| `Percent` / `TrackBrush` / `FillBrush` | `InvalidateVisual()`（重绘） |
| `StrokeWidth` | `InvalidateMeasure()` + `AffectsMeasure`（重新测量） |

---

## 13. 无障碍（Accessibility）

1. **文本呈现**：进度信息通过 `TextBlock`（`PART_LineText` / `PART_CircleText`）呈现，读屏软件可读取百分比文本（`PercentText`）
2. **非交互**：`Focusable = False`，不参与 Tab 导航，符合"展示控件不抢占焦点"预期
3. **状态语义**：颜色区分状态（Success/Warning/Error），但当前**未设置** `AutomationProperties.Name` / `Role` 等显式语义标记；颜色同时以文本形式承载信息，不依赖颜色单通道传达
4. **高对比度**：前景/背景对比度依赖主题令牌（Light `Neutral:600` on `Neutral:200`），随主题切换

> 后续增强：可考虑为 `AvProgress` 设置 `AutomationProperties.Name = "{PercentText}"` 以提升读屏语义（列入 [§19](#19-已知限制与后续增强)）。

---

## 14. 与 FormItem 集成契约

进度条为**只读展示控件**，与表单的值绑定/校验体系无交互需求：

- **不参与校验**：无 `HasError` / `ErrorMessage` 联动，不接收表单错误态
- **不参与双向绑定**：`Value` 由外部驱动（单向绑定），组件自身不修改值
- **适用场景**：Form 内仅作只读展示（如配额使用率、任务进度），放置于表单项标签旁或占位单元格中，随表单整体走主题令牌

> 若后续出现"进度 + 取消按钮"的组合场景，建议在业务侧组合 `AvProgress` + `Av.Button`，无需扩展组件自身契约。

---

## 15. 单元测试矩阵

**现状**：目前**无 `Av.Progress.Tests` 项目**（`Design.sln` 现有测试项目为 `Av.Button.Tests` / `Av.Switch.Tests` / `Av.Slider.Tests` / `Av.TextBox.Tests` / `Av.NumberInput.Tests`）。以下为规划用例清单（≥10 个），供 Task D5.2 落地时同步建立测试项目。

| # | 用例 | 预期 |
|---|------|------|
| 1 | 属性默认值 | `Value=0` / `Max=100` / `Type=Line` / `Size=MD` / `Status=Active` / `ShowText=true` / `Format=null` / `StrokeWidth=6` |
| 2 | `Percent` 基础计算 | `Value=50, Max=100` → `Percent=50` |
| 3 | `Value` 范围钳制 | `Value=150, Max=100` → `Percent=100`；`Value=-20, Max=100` → `Percent=0` |
| 4 | `Max=0` 除零保护 | `Max=0, Value=50` → `Percent=0`（不抛异常） |
| 5 | `Max` 变更联动 | `Max=200, Value=100` → `Percent=50`；`Value` 不变时 `PercentText` 同步更新 |
| 6 | `PercentText` 默认格式 | `Percent=37.5` → `"38%"`（`"{0:F0}%"` 四舍五入） |
| 7 | `Format` 自定义 | `Format="{0} / 100"` → `PercentText` 按格式输出；`Format="{1}/{2}"` → `"3/10"`（`{0}`=Percent、`{1}`=Value、`{2}`=Max）；非法格式串（如 `"{0:x"`）回退默认 `"{0:F0}%"` |
| 8 | `Type` 切换伪类 | `Type=Circle` → `:type-circle` 生效、`:type-line` 移除；反向同理 |
| 9 | `Size` 切换伪类 | `SM/MD/LG` → 对应 `:size-*` 唯一生效 |
| 10 | `Status` 切换伪类 | 四状态 → 对应 `:status-*` 唯一生效 |
| 11 | Line 轨道比例 | 模板应用后 `PART_TrackGrid` 两列 `GridLength.Value` 分别为 `Percent` 与 `100-Percent`（Star） |
| 12 | `ShowText` | `ShowText=false` → `PART_LineText` / `PART_CircleText` 不可见 |
| 13 | Circle 绘制钳制 | `CircleProgressView.Percent=200` → 绘制百分比钳制为 100；`Percent=-5` → 不绘制前景圆弧 |
| 14 | `StrokeWidth` 测量 | `CircleProgressView.StrokeWidth=6` → `MeasureOverride` 返回 22（`6*2+10`） |

---

## 16. Demo 区规划

Demo 位于 `Gallery/Views/ProgressDemo/`（`ProgressDemoView.axaml` + `ProgressDemoViewModel.cs`），已注册导航：`Routes.ProgressDemo`（`RouteConfig/Routes.cs`）→ `RouteRegistry` 工厂 `new ProgressDemoViewModel(App.NavigationService)` → `AppShellView.axaml` 侧边栏「Progress 进度条」入口；`Gallery/AvGallery.csproj` 已引用 `Av.Progress`，`App.axaml` 已引入 `avares://Av.Progress/Themes/Generic.axaml`。

**共 7 区**，与代码实际场景一一对应：

| 区 | 标题 | 覆盖内容 | 实际场景 |
|----|------|----------|----------|
| 1 | 基础用法 | Line 类型 + Value 双向增减 | `Value` 绑定 `LineValue`（初始 30），Max=100，「-10 / +10」按钮钳制在 [0,100] |
| 2 | 圆形进度条 | `Type=Circle` + 状态组合 | 动态圆（`CircleValue` 初始 75，±10 按钮）；`Status=Success, Value=100` 完成态；`Status=Error, Value=30` 失败态 |
| 3 | 状态 | Active / Success / Warning / Error | 四个按钮切换 `CurrentStatus`；Success 联动 `StatusValue=100`、Warning→60、Error→30 |
| 4 | 动态进度 | 模拟异步任务进度 | 启动后每 100ms `DynamicValue += 2` 至 100，按钮文案「启动/停止」切换 |
| 5 | 尺寸 | SM / MD / LG | `Value=30/50/70`，三档并排展示（Line 轨道高度差异） |
| 6 | 隐藏文本 | `ShowText=false` | `Value=60, ShowText=False`，仅显示轨道 |
| 7 | 自定义格式 | `Format` 属性 | `Value=3, Max=10, Format="{1}/{2}"`（显示 "3/10"） |

> ✅ **已修复（2026-08-12）**：`Format` 现支持多占位符 `{0}`=Percent、`{1}`=Value、`{2}`=Max（`string.Format(CultureInfo.CurrentCulture, format, Percent, Value, Max)`）；非法格式串 try-catch 回退默认 `"{0:F0}%"`；`Format` 属性变更即时刷新文本。Demo 区 7 已同步改为 `Format="{1}/{2}"` 显示 "3/10"。

---

## 17. 迁移指南

### 从 Avalonia 原生 ProgressBar 迁移

```xml
<!-- ❌ 旧代码：Avalonia ProgressBar -->
<ProgressBar Minimum="0" Maximum="100" Value="50" ShowProgressText="True" />

<!-- ✅ 新代码：AvProgress -->
<progress:AvProgress Value="50" Max="100" />
```

| 场景 | ProgressBar | AvProgress |
|------|-------------|------------|
| 值范围 | `Minimum` / `Maximum` | `Max`（最小值固定为 0，`Value` 自动钳制） |
| 类型 | 仅线形 | `Type`：Line / Circle |
| 文本 | `ShowProgressText` / `ProgressTextFormat` | `ShowText` / `Format` |
| 状态色 | 无（需自行套 Style） | `Status`：Active / Success / Warning / Error |
| 尺寸 | 自定义 Height | `Size`：SM / MD / LG |
| 不确定态 | `IsIndeterminate` | 未实现（见 [§19](#19-已知限制与后续增强)） |

---

## 18. 常见问题

### Q1：如何显示"3/10"这样的分子/分母格式？

`Format` 支持三个占位符：`{0}` = 百分比数字（Percent，0-100）、`{1}` = 当前值（Value）、`{2}` = 最大值（Max）。例如：

```xml
<!-- 分子/分母样式 -->
<progress:AvProgress Value="3" Max="10" Format="{1}/{2}" />
<!-- 带百分号 -->
<progress:AvProgress Value="50" Max="100" Format="已完成 {0}%" />
```

非法格式串（如 `"{0:x"`）不会崩溃，回退显示默认 `"{0:F0}%"` 文本。

### Q2：Value 超过 Max 会怎样？

不会溢出。`Percent = Clamp(Value / Max * 100, 0, 100)`，任何超界值都被钳制到 [0, 100]；`Max <= 0` 时 `Percent` 恒为 0（除零保护）。

### Q3：如何实现"不确定进度"（加载中动画）？

`Indeterminate` 属性当前**未实现**（计划 D5.1 目标包含、D5.2 目标含渐变遮罩平移/圆弧旋转动画）。临时方案：绑定 `Value` 到循环递增的定时器值模拟动画，或复用 `Av.Loading` / `Av.Empty` 等占位组件。

### Q4：Warning 状态文本颜色为什么不变化？

设计如此：`Progress.States.axaml` 中 Warning 仅覆盖填充色（`TrackFillWarning` / `CircleTrackFillWarning`），未定义 `TextFgWarning` 令牌，文本保持默认 `TextFg`。

### Q5：圆形文本为什么和圆重叠？

`PART_CircleView` 与 `PART_CircleText` 均位于 `PART_CircleContainer` 的 Row 0，文本水平/垂直居中于圆中心，这是设计意图（百分比显示在圆内）。

### Q6：CircleProgressView 可以直接用在业务代码里吗？

可以但不推荐。它是模板内部绘制控件，`Percent` / `StrokeWidth` / `TrackBrush` / `FillBrush` 由 `AvProgress` 模板注入；业务代码直接用 `AvProgress Type="Circle"` 即可。

---

## 19. 已知限制与后续增强

| # | 项目 | 现状 | 建议 |
|---|------|------|------|
| 1 | `Indeterminate` 不确定态 | 未实现（计划 D5.1 目标包含，D5.2 目标含动画） | D5.2 实现渐变遮罩平移 / 圆弧旋转动画，并补充 `Av.Duration.Progress.*` / `Av.Easing.Progress.*` 令牌 |
| 2 | ~~`Format` 多占位符~~ | ✅ 已修复（2026-08-12）：支持 `{0}`=Percent / `{1}`=Value / `{2}`=Max，非法格式串回退默认文本 | 无需处理 |
| 3 | `Av.Double.Progress.CircleStrokeWidth` 令牌未引用 | 令牌已定义，模板用 `TemplateBinding StrokeWidth` | 模板改引令牌或删除冗余令牌 |
| 4 | 无动画令牌 | `progress.toml` 无 Duration/Easing | 随 Indeterminate 一并补充 |
| 5 | 无障碍语义标记 | 未设置 `AutomationProperties.Name` / `Role` | 可设 `AutomationProperties.Name = "{PercentText}"` |
| 6 | 无测试项目 | 无 `Av.Progress.Tests` | 按 [§15](#15-单元测试矩阵) 用例清单落地 |
| 7 | 无路由事件 | 组件为纯状态驱动 | 如需 `ValueChanged` 事件，绑定 `Percent`/`PercentText` 即可，暂不扩展 |

---

## 20. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.0 | 2026-08-12 | 初始文档（Task D5.1）：控件/枚举/模板/令牌/伪类/Demo 全量核对 |
| v1.0.1 | 2026-08-12 | `Format` 多占位符修复（`{0}`=Percent / `{1}`=Value / `{2}`=Max + 非法格式回退 + 变更联动），Demo 区 7 改用 `{1}/{2}` |
