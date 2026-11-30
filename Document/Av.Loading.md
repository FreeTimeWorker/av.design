# Av.Loading 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-08-12
> **状态**: 已完成（Task D6.1）
> **相关任务**: `组件开发后续计划.md` § Phase D · 组件 D6 · Task D6.1 ~ D6.2；§ Phase G · G3 · Task G3.1
> **参考蓝本**: [Av.Drawer.md](./Av.Drawer.md)（章节结构/表格格式） / [Av.Switch.md](./Av.Switch.md)（Demo 规划写法） / `Av.Progress/Themes/` 与 `Av.Skeleton/Themes/Generic.axaml`（主题结构参考）

> **文档即需求**：本文档遵循"先文档后代码"流程。控件当前为**部分功能已实现、部分功能未实现**的状态；未实现部分按目标设计如实描述，并以「⏳ 待实现」标注，后续开发按本文档补齐。已实现部分与 `Av.Loading/Controls/AvLoading.cs` 实际代码逐项核对。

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
11. [Size 规格](#11-size-规格)
12. [附加属性服务（G3 规划）](#12-附加属性服务g3-规划)
13. [遮罩 Overlay 规划](#13-遮罩-overlay-规划)
14. [与 Skeleton / Progress 的差异](#14-与-skeleton--progress-的差异)
15. [无障碍（Accessibility）](#15-无障碍accessibility)
16. [与宿主集成契约](#16-与宿主集成契约)
17. [单元测试矩阵](#17-单元测试矩阵)
18. [Demo 区规划](#18-demo-区规划)
19. [迁移指南](#19-迁移指南)
20. [常见问题](#20-常见问题)
21. [版本历史](#21-版本历史)

---

## 1. 概述

`Av.Loading` 程序集提供**加载指示器**组件，目前包含 1 个核心类型：

- **`AvLoading`**：加载指示器控件，命名空间 `Av.Loading.Controls`。显示旋转圆环动画（背景圆环 + 1/4 前景弧），用于异步操作等待场景。

### 1.1 实现现状与差距总览

| 能力 | 现状 | 目标 |
|------|------|------|
| 旋转动画 | ✅ 已实现（DispatcherTimer 驱动重绘） | 模板内动画（时钟/动画系统驱动） |
| 尺寸控制 | ✅ 已实现（`Size` 自绘） | 尺寸令牌 + `:size-*` 伪类 |
| 颜色来源 | ⚠️ 硬编码 `Color.FromArgb(200, 14, 165, 233)`，**不读取主题资源** | `Av.Brush.Loading.Stroke` / `StrokeBg` 令牌 |
| 主题资源消费 | ⏳ 待实现（token 已声明，控件未消费） | 模板 DynamicResource 引用 |
| Themes/ 目录（Generic.axaml） | ⏳ 待实现（当前无） | Base / States 分层模板 |
| 模板化 | ⏳ 待实现（当前自绘 Render） | TemplatedControl + PART_Spinner |
| 独立 Demo | ⏳ 待实现（仅 SkeletonDemo 区 5 有 3 个实例） | 独立 LoadingDemo（5 区） |
| 附加属性服务 `IsLoading` / `Tip` | ⏳ 待实现（G3.1 规划） | 任意 Control 可挂载 Overlay |

### 1.2 核心能力

- **旋转指示**：背景圆环 + 约 1/4 圆前景弧，`PenLineCap.Round` 圆头描边，顺时针旋转
- **可配置尺寸**：`Size`（直径）+ `StrokeWidth`（描边宽度）
- **动画开关**：`IsSpinning` 控制旋转启停
- **前景色可注入**：`StrokeBrush` 自定义前景弧颜色
- **主题动态切换**（目标）：改造后所有画刷/尺寸/动画走 `DynamicResource` 令牌

### 1.3 视觉概览

```
   ┌────────────┐
   │  ╭──────╮  │
   │ ╱  ╭──╮  ╲ │  ← 背景圆环（StrokeBg，浅色）
   │ │  ╰──╯  │ │
   │ ╲   ◜   ╱ │  ← 前景弧约 1/4 圆（Stroke，主色），顺时针旋转
   │  ╰──────╯  │
   └────────────┘
        Size
```

---

## 2. 属性列表

### 2.1 AvLoading 控件属性

| 属性名 | 类型 | 默认值 | 说明 | 实现状态 |
|--------|------|--------|------|---------|
| `Size` | `double` | `32` | 控件直径（自绘区域为 `Size × Size` 正方形）；变化触发 `InvalidateMeasure` | ✅ 已实现 |
| `StrokeWidth` | `double` | `3` | 圆环描边宽度（前景弧与背景圆环共用）；变化触发 `InvalidateVisual` | ✅ 已实现 |
| `StrokeBrush` | `IBrush?` | `null` | 前景弧画刷；`null` 时回退硬编码颜色 `Color.FromArgb(200, 14, 165, 233)`（**待改造项**：应回退到主题令牌） | ✅ 已实现（默认色来源 ⏳ 待改造） |
| `IsSpinning` | `bool` | `true` | 是否旋转；`true` 启动动画，`false` 停止并静止显示当前角度 | ✅ 已实现 |

> ⚠️ **待改造说明（主题化改造）**：`StrokeBrush == null` 时 `Render` 中硬编码前景色 `Color.FromArgb(200, 14, 165, 233)`（天蓝 #0EA5E9，alpha 200）与背景圆环色 `Color.FromArgb(50, 14, 165, 233)`（alpha 50），**不读取任何主题资源**，违反"所有资源键一律 DynamicResource 引用、禁止硬编码颜色"的组件库约定。目标设计：默认值由模板 `{DynamicResource Av.Brush.Loading.Stroke}` / `{DynamicResource Av.Brush.Loading.StrokeBg}` 提供，删除 Render 内硬编码回退（见 §5、§6）。

### 2.2 实现细节备注（与代码核对）

| 行为 | 现状 |
|------|------|
| 测量 | `MeasureOverride` 直接返回 `(Size, Size)`，忽略 availableSize |
| 绘制 | `DrawEllipse` 背景圆环（`StrokeWidth` 描边）+ `DrawGeometry` 前景 90° 弧（`PenLineCap.Round`） |
| 旋转推进 | `DispatcherTimer` 间隔 16ms，每次 `_angle = (_angle + 6) % 360` 并 `InvalidateVisual()`；一周约 960ms（60 tick × 16ms） |
| 调度优先级 | `DispatcherPriority.Background`，`Dispatcher.UIThread.Post` 延迟创建 timer |
| 生命周期 | 构造函数中 `IsSpinning == true` 时启动动画；`IsSpinning` 变化时启停 |
| 边界保护 | `radius = Size/2 - StrokeWidth/2 <= 0` 时直接 return，不绘制 |

---

## 3. 枚举类型

当前**无枚举类型**。目标设计中不引入枚举（Size 变体走 `:size-*` 伪类 + 尺寸令牌，与 Skeleton / Progress 约定一致）。

---

## 4. 路由事件

当前**无路由事件**。控件不产生交互事件（非交互型指示器）。

---

## 5. 主题资源令牌

### 5.1 画刷令牌（Av.Brush.Loading.*）—— ⏳ 待实现（控件尚未消费）

| 令牌键 | 类型 | Light 默认 | Dark 默认 | 推导依据 | 实现状态 |
|--------|------|-----------|----------|---------|---------|
| `Av.Brush.Loading.Stroke` | SolidColorBrush | `palette:Primary:500` | `palette:Primary:400` | GenericComponentBrushRule：含 `Stroke` 且不含 `Bg` → Primary | ⏳ 待实现（token 已声明，控件未消费） |
| `Av.Brush.Loading.StrokeBg` | SolidColorBrush | `palette:Neutral:200` | `palette:Neutral:700` | GenericComponentBrushRule：含 `Bg` → Neutral 轨道/基底 | ⏳ 待实现（token 已声明，控件未消费） |

> **GenericComponentBrushRule 预期映射说明**（见 `Document/主题系统-通用组件规则.md` §3.2 ③）：
> - `Stroke`：路径含 `Stroke` 且不含 `Bg` → Primary 亮 `500` / 暗 `400`（前景弧，即加载主色）
> - `StrokeBg`：路径含 `Bg` → Neutral 轨道/基底 亮 `200` / 暗 `700`（背景圆环）
> - 该推导与已删除的 `LoadingRule.cs` 旧映射**完全一致**（试点结果表：`Loading.Stroke` 亮500/暗400、`Loading.StrokeBg` 亮200/暗700），`GenericComponentBrushRule` 已接管，**无需**再写具体 Rule。

### 5.2 尺寸令牌（Av.Double.Loading.*）—— ⏳ 待实现（目标设计）

| 令牌键 | 类型 | 默认值 | 说明 | 实现状态 |
|--------|------|--------|------|---------|
| `Av.Double.Loading.SizeSM` | double | 24 | 小尺寸直径 | ⏳ 待实现 |
| `Av.Double.Loading.SizeMD` | double | 32 | 中尺寸直径（与默认 `Size=32` 一致） | ⏳ 待实现 |
| `Av.Double.Loading.SizeLG` | double | 48 | 大尺寸直径 | ⏳ 待实现 |
| `Av.Double.Loading.StrokeWidthSM` | double | 2 | 小尺寸描边宽度 | ⏳ 待实现 |
| `Av.Double.Loading.StrokeWidthMD` | double | 3 | 中尺寸描边宽度（与默认 `StrokeWidth=3` 一致） | ⏳ 待实现 |
| `Av.Double.Loading.StrokeWidthLG` | double | 4 | 大尺寸描边宽度 | ⏳ 待实现 |

> 尺寸档位取值与 SkeletonDemo 区 5 现有实例（24/2、32/3、48/4）保持一致。

### 5.3 动画令牌（Av.Duration.Loading.* / Av.Easing.Loading.*）—— ⏳ 待实现（目标设计）

| 令牌键 | 类型 | 默认值 | 说明 | 实现状态 |
|--------|------|--------|------|---------|
| `Av.Duration.Loading.Spin` | Duration | `0:0:1.000` | 旋转一圈时长（现状约 960ms/圈，规划取整 1s） | ⏳ 待实现 |
| `Av.Easing.Loading.Spin` | Easing | `LinearEasing` | 旋转缓动（匀速旋转） | ⏳ 待实现 |

### 5.4 消费契约（改造后）

- 模板中 `PART_Arc`（前景弧）描边 = `{DynamicResource Av.Brush.Loading.Stroke}`
- 模板中 `PART_Track`（背景圆环）描边 = `{DynamicResource Av.Brush.Loading.StrokeBg}`
- 旋转动画时长/缓动 = `Av.Duration.Loading.Spin` / `Av.Easing.Loading.Spin`
- `:size-*` 伪类选择器引用对应尺寸令牌（参考 `Av.Progress/Themes/Progress.States.axaml` 写法）

---

## 6. 模板结构

### 6.1 现状（⏳ 待实现：无模板）

`AvLoading` 继承自 `Avalonia.Controls.Control`，**无 Themes/ 目录、无 Generic.axaml、无模板**。全部视觉在 `Render` override 中直接绘制（背景圆环 + 前景弧），无 PART_* 命名元素。

### 6.2 目标模板结构（⏳ 待实现）

规划改造为 `TemplatedControl` + `Themes/` 模板（参考 `Av.Progress/Themes/` 的 Base/States 分层）：

```
AvLoading (TemplatedControl)
└── PART_Spinner (Grid)                          ← 尺寸锚点：Width/Height = {DynamicResource Av.Double.Loading.SizeMD}
    ├── PART_Track (Arc)                         ← 背景圆环，Stroke = {DynamicResource Av.Brush.Loading.StrokeBg}
    └── PART_Arc (Arc)                           ← 前景弧约 1/4 圆，Stroke = {DynamicResource Av.Brush.Loading.Stroke}
                                                    PenLineCap = Round，RenderTransform 旋转（RotateTransform，由动画驱动）
```

- 旋转动画由模板内动画驱动（时钟驱动 `RotateTransform.Angle`），替换现状的 DispatcherTimer + 重绘方案
- 尺寸/描边通过模板绑定与令牌下发，`Size` / `StrokeWidth` 属性保留为快捷通道（`TemplateBinding`）

### 6.3 PART 常量定义（目标，⏳ 待实现）

```csharp
public static class LoadingParts
{
    public const string Spinner = "PART_Spinner";
    public const string Track = "PART_Track";
    public const string Arc = "PART_Arc";
}
```

---

## 7. 伪类映射

### 7.1 规划伪类（⏳ 待实现，当前无任何伪类）

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:size-sm` | `Size` 对应 SM 档（24） | 引用 `Av.Double.Loading.SizeSM` / `StrokeWidthSM` |
| `:size-md` | `Size` 对应 MD 档（32） | 引用 `Av.Double.Loading.SizeMD` / `StrokeWidthMD` |
| `:size-lg` | `Size` 对应 LG 档（48） | 引用 `Av.Double.Loading.SizeLG` / `StrokeWidthLG` |
| `:active` | `IsSpinning == true` | 旋转动画运行 |
| `:not(:active)` | `IsSpinning == false` | 静止（前景弧停在当前角度） |

> **约定**：PseudoClasses 必须使用冒号前缀（`:size-*`、`:active`），与 XAML 选择器语法一致；写法参考 `Av.Progress/Themes/Progress.States.axaml`（`:size-sm /template/ PART_*` 组合选择器）。

---

## 8. 键盘交互

无。`AvLoading` 是非交互型指示器控件，不接收焦点、无按键行为（现状与目标一致）。若后续作为 `IsLoading` 遮罩 Overlay 的内容（G3.1），遮罩层自身的 ESC/点击关闭语义由宿主场景决定，本控件不承担。

---

## 9. 焦点链

不参与焦点导航。`AvLoading` 自身无需焦点；作为 Overlay 内容时（G3.1 规划），焦点行为由 Overlay 容器管理（目标：加载中应屏蔽宿主交互，参考 `Av.Switch` 的 `IsLoading` 交互锁定语义）。

---

## 10. 主题 token

### 10.1 loading.toml 现状（✅ 已声明，控件未消费）

```toml
# Themes/tokens/loading.toml
# Loading scoped visual states

[[tokens]]
name = "Loading"
scoped = true
states = [
  "Stroke",
  "StrokeBg"
]
```

已 `#include` 于 `Themes/keys.toml`（第 27 行）。scoped 声明将生成 `Av.Brush.Loading.Stroke` / `Av.Brush.Loading.StrokeBg` 两个键，由 `GenericComponentBrushRule` 按命名约定自动推导映射（见 §5.1），**无需**写 `LoadingRule.cs`。

### 10.2 目标完整结构（⏳ 待实现）

```toml
# Themes/tokens/loading.toml（目标）

# ── 画刷令牌（scoped states）──

[[tokens]]
name = "Loading"
scoped = true
states = [
  "Stroke",
  "StrokeBg"
]

# ── 尺寸令牌 ──

[[tokens]]
name = "Double"
kind = "double"
values = [
  "Loading.SizeSM=24",
  "Loading.SizeMD=32",
  "Loading.SizeLG=48",
  "Loading.StrokeWidthSM=2",
  "Loading.StrokeWidthMD=3",
  "Loading.StrokeWidthLG=4"
]

# ── 动画时长令牌 ──

[[tokens]]
name = "Duration"
kind = "duration"
values = ["Loading.Spin=0:0:1.000"]

# ── 动画缓动令牌 ──

[[tokens]]
name = "Easing"
kind = "easing"
values = ["Loading.Spin=LinearEasing"]
```

> **闭环要求**：改造后保持"模板引用 = toml 声明"，新增键需通过 `ThemeKeyAuditor` 启动审计（Debug 构建自动运行），避免缺失键静默失败。

---

## 11. Size 规格

### 11.1 现状行为

- `Size` 直接决定自绘区域：`MeasureOverride` 返回 `(Size, Size)`，`Render` 以 `Size/2` 为圆心、`Size/2 - StrokeWidth/2` 为半径
- `StrokeWidth` 与 `Size` 无自动联动：`StrokeWidth >= Size` 时 `radius <= 0`，直接返回不绘制（安全保护）

### 11.2 目标尺寸档位（⏳ 待实现）

| 档位 | Size | StrokeWidth | 场景 |
|------|------|-------------|------|
| SM | 24 | 2 | 行内/按钮内嵌入（小面积） |
| MD | 32 | 3 | 默认档（与现有默认值一致） |
| LG | 48 | 4 | 独立区域/遮罩中心 |

> 与 SkeletonDemo 区 5 现有 3 个实例（24/2、32/3、48/4）完全一致。

---

## 12. 附加属性服务（G3 规划）

> 来源：`组件开发后续计划.md` § Phase G · G3 · Task G3.1「通用 Loading Overlay 附加属性」。**⏳ 全部未实现**，以下为目标设计。

### 12.1 目标 API

```csharp
// 目标（规划，未实现）
public static readonly AttachedProperty<bool> IsLoadingProperty =
    AvaloniaProperty.RegisterAttached<AvLoading, Control, bool>("IsLoading");
public static readonly AttachedProperty<string?> TipProperty =
    AvaloniaProperty.RegisterAttached<AvLoading, Control, string?>("Tip");
```

- `AvLoading.IsLoading`：挂载到任意 `Control`，`true` 时在该控件上方叠加 Loading Overlay（遮罩 + spinner）
- `AvLoading.Tip`：Overlay 上显示的提示文本（如"正在加载数据…"）

### 12.2 使用示例（目标）

```xml
<DataGrid avloading:AvLoading.IsLoading="{Binding IsLoading}"
          avloading:AvLoading.Tip="正在加载数据…"/>
```

```csharp
treeView.SetValue(AvLoading.IsLoadingProperty, true);
treeView.SetValue(AvLoading.TipProperty, "正在加载树节点…");
```

### 12.3 前置依赖

Task G3.1 前置为 D6.2（3 控件 + 主题 + Demo）。加载态需屏蔽宿主交互（参考 `Av.Switch` `IsLoading` 交互锁定语义），Overlay 尺寸/画刷复用 §5 令牌。

---

## 13. 遮罩 Overlay 规划

> D6.2 目标描述：`AvLoading`（全局遮罩 + spinner）。**⏳ 未实现**。

| 能力 | 目标设计 |
|------|---------|
| 全局遮罩 | 静态服务（如 `LoadingService`）在 Window Overlay 层挂载全屏半透明遮罩 + 居中 spinner |
| 遮罩色 | `#80000000`（复用 Drawer.Mask 同款半透明黑，走 `Mask` 固定键映射） |
| 局部遮罩 | G3.1 附加属性覆盖任意宿主局部区域（见 §12） |
| Tip 文本 | 遮罩中心 spinner 下方显示提示文字 |
| 互斥/计数 | 多次请求叠加时引用计数，全部结束后关闭（规划） |
| ReducedMotion | `ThemeManager.MotionScale == 0` 时静止显示弧（不旋转），避免眩晕（规划） |

---

## 14. 与 Skeleton / Progress 的差异

| 特性 | AvLoading | AvSkeleton | AvProgress |
|------|-----------|------------|------------|
| 语义 | 异步等待指示（旋转） | 内容占位（矩形/圆 shimmer） | 任务进度（确定/不确定） |
| 视觉 | 圆环旋转弧 | 形状 + 闪烁/流光 | 轨道填充 / 圆环百分比 |
| 动画 | 持续旋转 | 静态或闪烁 | 按百分比 / Indeterminate |
| 进度语义 | 无 | 无 | 有（Percent） |
| 常用场景 | 提交中/刷新中 | 首次加载占位 | 上传/下载/步骤 |

**协同场景**：首次加载用 `AvSkeleton` 占位 → 数据到达后隐藏；局部刷新/提交用 `AvLoading` 旋转指示（Demo 区 5 演示）。

---

## 15. 无障碍（Accessibility）

### 15.1 现状（⏳ 待实现）

- 无 `AutomationProperties` 设置，无屏幕阅读器语义

### 15.2 目标（⏳ 待实现）

1. **自动化标识**：`AutomationProperties.Name` 默认"加载中"（或 `Tip` 文本，若提供）
2. **角色**：`AutomationProperties.Role = ProgressBar`（不定进度语义）或 `Status`
3. **实时播报**：作为 Overlay 出现时向屏幕阅读器播报状态
4. **ReducedMotion**：`ThemeManager.MotionScale == 0` 时静止显示，不旋转
5. **高对比度**：`Stroke`（Primary 500/400）与 `StrokeBg`（Neutral 200/700）对比清晰

---

## 16. 与宿主集成契约

### 16.1 现状

- 无独立集成；仅 SkeletonDemo 区 5 直接内嵌 3 个静态实例（Size 24/32/48）
- 无 Button/Form 等宿主联动

### 16.2 目标契约

| 宿主场景 | 接入方式 | 状态 |
|---------|---------|------|
| 任意控件局部加载 | `AvLoading.IsLoading` 附加属性 + `Tip`（G3.1） | ⏳ 待实现 |
| 全局提交中遮罩 | `LoadingService` 全局 Overlay（D6.2） | ⏳ 待实现 |
| 按钮加载态 | 复用 `Av.Switch.IsLoading` 交互锁定语义（参考） | ⏳ 待实现 |
| 表单提交 | FormItem 校验通过后显示提交中 spinner | ⏳ 待实现 |

---

## 17. 单元测试矩阵

| # | 用例 | 预期 | 状态 |
|---|------|------|------|
| 1 | `Size` 默认值 | `32`；`MeasureOverride` 返回 `(32, 32)` | ✅ 可测（现状） |
| 2 | `StrokeWidth` 默认值 | `3` | ✅ 可测（现状） |
| 3 | `StrokeBrush` 默认值 | `null` | ✅ 可测（现状） |
| 4 | `IsSpinning` 默认值 | `true`；构造后开始旋转（`_isAnimating == true`） | ✅ 可测（现状） |
| 5 | `Size` 变化 | 触发 `InvalidateMeasure`，新尺寸生效 | ✅ 可测（现状） |
| 6 | `StrokeWidth` 变化 | 触发 `InvalidateVisual` | ✅ 可测（现状） |
| 7 | `IsSpinning=false` 切换 | 停止动画（`_isAnimating == false`，timer 停止） | ✅ 可测（现状） |
| 8 | `IsSpinning=true` 重新切换 | 重启动画 | ✅ 可测（现状） |
| 9 | `StrokeWidth >= Size` 边界 | `radius <= 0` 直接返回，不绘制、不抛异常 | ✅ 可测（现状） |
| 10 | 默认颜色来源 | 改造后默认 Stroke 取 `Av.Brush.Loading.Stroke`（主题资源），**非硬编码** | ⏳ 主题化改造后 |
| 11 | 深色主题切换 | Dark 下 `Stroke` → Primary 400 / `StrokeBg` → Neutral 700 自动生效 | ⏳ 主题化改造后 |
| 12 | `:size-sm/md/lg` 伪类 | 尺寸档位切换正确引用对应令牌 | ⏳ 伪类实现后 |
| 13 | `:active` 伪类 | `IsSpinning` 变化时伪类同步 | ⏳ 伪类实现后 |
| 14 | G3.1 附加属性 | `IsLoading=true` 宿主显示 Overlay；`Tip` 文本显示 | ⏳ G3.1 实现后 |

---

## 18. Demo 区规划

### 18.1 现状

无独立 LoadingDemo。仅 SkeletonDemo 区 5「Loading 加载指示器」内嵌 3 个实例：`Size=24/32/48`（`StrokeWidth=2/3/4`）。

### 18.2 独立 LoadingDemo 规划（⏳ 待实现，5 区）

| 区 | 标题 | 覆盖内容 |
|----|------|----------|
| 1 | 基础尺寸 | SM / MD / LG 三档并排展示（24/32/48），`IsSpinning` 开关切换旋转/静止 |
| 2 | 颜色主题 | 自定义 `StrokeBrush`（主色/成功/警告/错误），深色主题切换验证 `Stroke` / `StrokeBg` 自动映射 |
| 3 | 嵌入内容 | 按钮内 / 表格单元格 / 卡片头部等小尺寸行内加载 |
| 4 | 遮罩 Overlay（G3 规划） | 任意宿主挂载 `AvLoading.IsLoading` + `Tip`，展示局部遮罩与全局遮罩（待 G3.1 实现） |
| 5 | 配合 Skeleton 场景 | 首次加载 Skeleton 占位 → 刷新时切换 Loading 旋转的完整流程 |

---

## 19. 迁移指南

### 从自绘/临时方案迁移

```csharp
// ❌ 旧方案：手写 DispatcherTimer + 重绘
// ✅ 新方案（目标）：模板化 AvLoading + 令牌
var loading = new AvLoading { Size = 32, StrokeWidth = 3 };
panel.Children.Add(loading);
```

```xml
<!-- ✅ XAML 用法（目标） -->
<loading:AvLoading Size="LG"/>
<loading:AvLoading IsSpinning="False"/>
```

---

## 20. 常见问题

### Q1：为什么控件尺寸只能通过 `Size` 控制？

当前为自绘控件，`MeasureOverride` 固定返回 `(Size, Size)`。主题化改造后尺寸由 `:size-*` 伪类 + 尺寸令牌驱动，外部仍可用 `Size` 快捷覆盖。

### Q2：颜色为什么目前不随主题变化？

现状 `StrokeBrush` 为 null 时回退到 `Render` 内的硬编码颜色，未消费主题令牌。改造后将由模板 `{DynamicResource Av.Brush.Loading.Stroke}` 接管，主题切换自动生效（见 §5、§6）。

### Q3：如何显示文字提示？

现状不支持。规划两条路径：G3.1 附加属性 `Tip`（局部 Overlay 提示）与全局 `LoadingService`（遮罩中心提示），均 ⏳ 待实现。

### Q4：旋转速度可以调整吗？

现状固定 16ms/tick × 6°（约 960ms/圈）。目标提供 `Av.Duration.Loading.Spin` 令牌（规划 1s/圈）与 `Av.Easing.Loading.Spin` 缓动令牌。

### Q5：旋转动画与主题动画时长体系的关系？

旋转属于**持续性动画**（非交互过渡），与 `Av.Duration.Drawer.Show` 类一次性动画不同；`Av.Duration.Loading.Spin` 单列，不并入组件过渡时长体系。

---

## 21. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.0 | 2026-08-12 | 初始文档（Task D6.1）。记录现状（自绘控件 + 硬编码颜色 + 无模板）与目标设计（主题化改造 / 模板化 / 伪类 / 附加属性服务 / Demo 规划） |
