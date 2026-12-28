# Av.Skeleton 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-08-12
> **状态**: 已完成（Task D6.1）
> **相关任务**: `组件开发后续计划.md` § Phase D · 组件 D6 · Task D6.1 ~ D6.2
> **参考蓝本**: [Av.Drawer.md](./Av.Drawer.md) / [Av.Switch.md](./Av.Switch.md) / [主题系统-通用组件规则.md](./主题系统-通用组件规则.md)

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
11. [Loading / Circle / Animated 行为规格](#11-loading--circle--animated-行为规格)
12. [动画机制与 shimmer 规划](#12-动画机制与-shimmer-规划)
13. [无障碍（Accessibility）](#13-无障碍accessibility)
14. [与 FormItem 集成契约](#14-与-formitem-集成契约)
15. [单元测试矩阵](#15-单元测试矩阵)
16. [Demo 区规划](#16-demo-区规划)
17. [迁移指南](#17-迁移指南)
18. [常见问题](#18-常见问题)
19. [版本历史](#19-版本历史)

---

## 1. 概述

`Av.Skeleton` 程序集提供**骨架屏**控件，用于在内容加载完成前展示占位图形（矩形 / 圆形色块），缓解用户等待焦虑。程序集目标框架 `net10.0`，依赖 `Avalonia 12.0.5`（与组件库 B 套件一致）。

- **`AvSkeleton`**：骨架屏控件，继承自 `TemplatedControl`，命名空间 `Av.Skeleton.Controls`。纯展示型控件，不参与交互与焦点。

组件提供加载态显隐切换（`IsLoading`）、圆形形态（`IsCircle`）、闪烁动画开关（`IsAnimated`）与多行预留属性（`Rows`）。所有画刷 / 圆角均通过 `DynamicResource` 引用主题令牌，支持主题动态切换。

> **主题机制说明（2026-08-12 改造后）**：`Av.Skeleton` 是"命名约定自动推导"的试点组件之一。`SkeletonRule.cs` 已删除，主题色由 `Av.Theme/Semantic/Rules/GenericComponentBrushRule.cs` 通用组件规则按命名约定自动推导（`Bg` → Neutral 基底、`Animated` → Neutral 亮阶），**无需手写 Rule**。详细推导规则见 [主题系统-通用组件规则.md](./主题系统-通用组件规则.md) §3 / §6。

### 核心能力

- **加载态显隐**：`IsLoading=true` 显示骨架；`false` 时 `Opacity=0` + `IsVisible=false` 整体隐藏（便于加载完成后原地切换真实内容）
- **圆形形态**：`IsCircle=true` 时 `PART_Root` 圆角拉满（9999），配合等宽高呈现正圆头像占位
- **动画开关**：`IsAnimated=true` 时背景切换为 `BgAnimated`（闪烁色阶），`false` 时保持静态 `Bg`
- **主题动态切换**：画刷 / 圆角通过 `DynamicResource` 引用，跟随主题实时刷新
- **零配置接入**：无需 Rule / 注册，模板引用的键由 `ThemeKeyAuditor` 在 Debug 启动时自动审计闭环

### 视觉概览

```
┌─────────────────────────────────────────────┐
│  AvSkeleton（TemplatedControl，默认透明底）   │
│  ┌───────────────────────────────────────┐  │
│  │  PART_Root (Border)                  │  │ ← 圆角 Av.Corner.Skeleton=4
│  │  ┌───────────────────────────────┐   │  │    Circle 模式 → 9999
│  │  │   Background:                  │   │  │
│  │  │   Av.Brush.Skeleton.Bg         │   │  │ ← Animated → BgAnimated
│  │  └───────────────────────────────┘   │  │
│  └───────────────────────────────────────┘  │
└─────────────────────────────────────────────┘
```

---

## 2. 属性列表

### 2.1 AvSkeleton 控件属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `IsLoading` | `bool` | `true` | 是否处于加载中状态。`true` 显示骨架（`Opacity=1`）；`false` 隐藏（`Opacity=0` + `IsVisible=false`）。联动 `:loading` 伪类 |
| `IsCircle` | `bool` | `false` | 是否圆形骨架。`true` 时 `PART_Root` 的 `CornerRadius` 拉满为 9999（需配合等宽高呈现正圆）。联动 `:circle` 伪类 |
| `IsAnimated` | `bool` | `true` | 是否启用闪烁动画。`true` 时背景使用 `Av.Brush.Skeleton.BgAnimated`；`false` 时使用静态 `Av.Brush.Skeleton.Bg`。联动 `:animated` 伪类 |
| `Rows` | `int` | `1` | 骨架行数（多行布局预留属性）。**当前版本模板尚未消费该属性**，改动仅影响属性值本身，不产生视觉变化；多行生成规划见 §12 |
| `Width` | `double` (继承) | `NaN` | 骨架宽度。模板内 `PART_Root` 以 `TemplateBinding Width` 跟随 |
| `Height` | `double` (继承) | `NaN` | 骨架高度。模板内 `PART_Root` 以 `TemplateBinding Height` 跟随 |
| `Background` | `IBrush?` (继承) | `Transparent`（Style 默认） | 控件自身背景，默认透明；**骨架色块由模板内 `PART_Root` 的 `Av.Brush.Skeleton.Bg` 决定，不直接使用该属性** |
| `Focusable` | `bool` (继承) | `false`（Style 默认） | 不可聚焦。骨架为纯展示控件，不进入 Tab 链 |

> 说明：`IsLoading` / `IsCircle` / `IsAnimated` 三个布尔属性在静态构造中挂载 `Changed` 处理器，变更时统一调用 `UpdatePseudoClasses()` 刷新伪类；控件实例构造时也会调用一次，保证初始伪类正确。

---

## 3. 枚举类型

`Av.Skeleton` **无自定义枚举类型**。

---

## 4. 路由事件

`Av.Skeleton` **无自定义路由事件**。纯展示控件，状态变化通过属性 + 伪类表达，不对外冒泡事件。

---

## 5. 主题资源令牌

### 5.1 画刷令牌（Av.Brush.Skeleton.*）

| 令牌键 | 类型 | 推导映射（通用组件规则） | Light | Dark | 说明 |
|--------|------|--------------------------|-------|------|------|
| `Av.Brush.Skeleton.Bg` | SolidColorBrush | 含 `Bg` → Neutral 轨道/基底（亮 `200` / 暗 `700`） | Neutral:200 | Neutral:700 | 骨架基础色块（静态） |
| `Av.Brush.Skeleton.BgAnimated` | SolidColorBrush | 含 `Animated` → Neutral 亮阶（亮 `100` / 暗 `700`） | Neutral:100 | Neutral:700 | 骨架闪烁色块（`IsAnimated=true` 时使用） |

### 5.2 圆角令牌（Av.Corner.Skeleton.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Corner.Skeleton` | CornerRadius | 4 | 骨架基础圆角；`IsCircle=true` 时被模板样式覆盖为 9999 |

### 5.3 动画令牌（Av.Duration.Skeleton.* / Av.Easing.Skeleton.*）

> ⚠️ **现状**：`skeleton.toml` **尚未声明**任何 `Av.Duration.Skeleton.*` / `Av.Easing.Skeleton.*` 令牌，`Generic.axaml` 模板也未引用动画时长 / 缓动资源。当前"动画"仅表现为 `:animated` 伪类切换背景画刷（静态变色，无位移 / 渐变 / 时间轴）。shimmer 动画令牌规划见 §12。

---

## 6. 模板结构

### 6.1 AvSkeleton 模板

```
AvSkeleton (TemplatedControl, Style 默认 Background=Transparent / Focusable=False)
└── PART_Root (Border)                          ← 唯一模板元素；骨架色块
    ├── Background   = {DynamicResource Av.Brush.Skeleton.Bg}
    ├── CornerRadius = {DynamicResource Av.Corner.Skeleton}   （:circle 时覆盖为 9999）
    ├── Width/Height = {TemplateBinding Width/Height}
    └── MinWidth=20 / MinHeight=8                ← 模板内置最小尺寸约束
```

### 6.2 PART 常量定义

| 常量 | 值 | 元素类型 | 作用 |
|------|-----|----------|------|
| `PART_Root` | `"PART_Root"` | `Border` | 骨架色块根元素；承载背景画刷、圆角、尺寸 |

> 注：`PART_Root` 在 `Generic.axaml` 模板中以字面量 `x:Name="PART_Root"` 声明，控件代码内未定义独立的 Parts 常量类（模板仅一个 PART，无代码内查找逻辑）。

### 6.3 样式规则清单

| 选择器 | 设置 | 说明 |
|--------|------|------|
| `local\|AvSkeleton` | `Background=Transparent`、`Focusable=False` | 基础样式 |
| `local\|AvSkeleton:loading` | `Opacity=1` | 加载中显示骨架 |
| `local\|AvSkeleton:not(:loading)` | `Opacity=0`、`IsVisible=False` | 非加载态整体隐藏 |
| `local\|AvSkeleton:circle /template/ Border#PART_Root` | `CornerRadius=9999` | 圆形模式圆角拉满 |
| `local\|AvSkeleton:animated /template/ Border#PART_Root` | `Background={DynamicResource Av.Brush.Skeleton.BgAnimated}` | 动画模式切换闪烁色阶 |

---

## 7. 伪类映射

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:loading` | `IsLoading == true` | 骨架可见（`Opacity=1`）；`:not(:loading)` 时隐藏 |
| `:circle` | `IsCircle == true` | `PART_Root` 圆角 9999（正圆） |
| `:animated` | `IsAnimated == true` | `PART_Root` 背景切换为 `Av.Brush.Skeleton.BgAnimated` |

伪类通过 `UpdatePseudoClasses()` 维护：属性变更处理器 + 构造时各调用一次，始终与属性保持同步。

---

## 8. 键盘交互

`AvSkeleton` **无可聚焦元素，无键盘交互**。

- 样式默认 `Focusable=False`，控件不进入 Tab 链；
- 模板内无按钮 / 输入类元素，不响应任何按键。

---

## 9. 焦点链

`AvSkeleton` **不参与焦点链**（`Focusable=False`）。加载完成后建议由宿主在骨架原位放置真实内容并将焦点移交给真实内容区，骨架本身不管理焦点。

---

## 10. 主题 token

### skeleton.toml 完整结构

```toml
# Themes/tokens/skeleton.toml

# Skeleton scoped visual states

[[tokens]]
name = "Skeleton"
scoped = true
states = [
  "Bg",
  "BgAnimated"
]

[[tokens]]
name = "Corner"
kind = "radius"
values = [
  "Skeleton=4"
]
```

> 注册位置：`Themes/keys.toml` 已包含 `#include "tokens/skeleton.toml"`（第 25 行）。

### 令牌 → 资源键展开规则

- `name = "Skeleton"`（scoped + states）→ 画刷键 `Av.Brush.Skeleton.Bg` / `Av.Brush.Skeleton.BgAnimated`（与其它组件 scoped 令牌格式一致，如 `Empty.Icon` / `Loading.Stroke`）
- `name = "Corner"`（kind=radius，值为 `Skeleton=4`）→ 圆角键 `Av.Corner.Skeleton` = 4（与各组件共用 `Corner` 令牌模式一致，如 `Drawer=0`）

### 推导来源（GenericComponentBrushRule）

| 资源键 | 推导路径 | 结果 |
|--------|----------|------|
| `Av.Brush.Skeleton.Bg` | 含 `Bg` → Neutral 轨道/基底 | 亮 `200` / 暗 `700` |
| `Av.Brush.Skeleton.BgAnimated` | 含 `Animated` → Neutral 亮阶 | 亮 `100` / 暗 `700` |

试点对比（通用规则接管后）：`Bg` 由旧 Rule 的 亮 `200`/暗 `800` 微调为 亮 `200`/暗 `700`；`BgAnimated` 亮 `100`/暗 `700` 与旧 Rule 完全一致。

---

## 11. Loading / Circle / Animated 行为规格

### 11.1 Loading 状态机

| IsLoading | :loading | Opacity | IsVisible | 呈现 |
|-----------|----------|---------|-----------|------|
| `true` | 设置 | `1` | `true`（继承默认） | 显示骨架色块 |
| `false` | 移除 | `0` | `false` | 整体隐藏，占位释放 |

隐藏通过 `IsVisible=false` 实现，控件不占用布局空间，便于在真实内容加载后原地替换。

### 11.2 Circle 圆形规格

- `IsCircle=true` 时，样式选择器 `:circle /template/ Border#PART_Root` 将 `CornerRadius` 覆盖为 `9999`（Avalonia 中足够大的圆角值渲染为正圆）。
- **使用前提**：`Width == Height`。仅设 `IsCircle` 而不等宽高时，呈现为圆角胶囊而非正圆。
- 圆形场景典型用法：头像 / 用户占位（如 `Width=48 Height=48`）。

### 11.3 Animated 动画规格

| IsAnimated | :animated | PART_Root Background | 呈现 |
|------------|-----------|----------------------|------|
| `true` | 设置 | `Av.Brush.Skeleton.BgAnimated`（亮 `100`/暗 `700`） | 闪烁色阶（静态变色；时间轴动画规划见 §12） |
| `false` | 移除 | `Av.Brush.Skeleton.Bg`（亮 `200`/暗 `700`） | 静态基础色 |

### 11.4 Rows 预留属性

`Rows`（默认 `1`）已声明但**当前模板未消费**——模板为单 `PART_Root` 结构，不依据 `Rows` 生成多行。该属性为 D6.2 多行骨架（文章段落占位）预留，见 §12 规划。

---

## 12. 动画机制与 shimmer 规划

### 12.1 现状（v1.0.0）

- 无时间轴动画：模板内无 `Animation` / `Transition`，`skeleton.toml` 未声明 `Av.Duration.Skeleton.*` / `Av.Easing.Skeleton.*`。
- "动画"仅指 `:animated` 伪类下的背景画刷切换（`Bg` ↔ `BgAnimated`），为静态变色，非平滑渐变。
- 与 `Av.Drawer` 等组件的 `Av.Duration.*` / `Av.Easing.*` 令牌体系暂未打通。

### 12.2 规划（Task D6.2）

D6.2 目标为"`AvSkeleton`（Rectangle + shimmer 动画）"。规划令牌（**尚未实现，勿在代码中引用**）：

| 规划令牌键 | 类型 | 规划值 | 用途 |
|------------|------|--------|------|
| `Av.Duration.Skeleton.Shine` | Duration | `0:0:1.200`（示例） | shimmer 高光扫过一周时长 |
| `Av.Easing.Skeleton.Shine` | Easing | `CubicEaseOut`（示例） | shimmer 缓动曲线 |

> 令牌值仅为规划示例，落地时以 D6.2 实现为准；届时需同步在 `skeleton.toml` 声明（`kind = "duration"` / `kind = "easing"`）并保持"模板引用 = toml 声明"闭环，`ThemeKeyAuditor` 会在 Debug 启动时校验。

---

## 13. 无障碍（Accessibility）

1. **装饰性内容**：骨架屏为纯装饰占位图形，不承载语义信息，不应被屏幕阅读器朗读。
2. **现状**：控件未设置 `AutomationProperties`；`IsLoading=false` 时 `IsVisible=false` 自动将其移出可访问树。
3. **规划建议**：
   - 为控件设置 `AutomationProperties.AutomationId = "Skeleton"` 便于 UI 自动化定位；
   - 建议宿主在骨架显示期间同步设置区域 `AutomationProperties.LiveSetting` / 加载提示文本（如"加载中"），避免无意义占位干扰阅读顺序；
   - 若实现 shimmer 动画，需遵循 `ThemeManager.MotionScale`（ReducedMotion 降级为静态 `Bg`），避免对前庭敏感用户造成干扰。

---

## 14. 与 FormItem 集成契约

`AvSkeleton` **不参与 FormItem 集成**：其为纯展示型占位控件，无值 / 校验 / 错误态语义。

**协作模式**：表单 / 列表加载场景中，`AvSkeleton` 作为字段区域的临时占位（行级骨架），加载完成后由真实 `AvFormItem` 字段原地替换；两者不共存于同一元素树位置。

---

## 15. 单元测试矩阵

> **现状**：仓库内暂无 `Av.Skeleton.Tests` 项目（`Av.Button.Tests` 为现有测试项目范式）。以下为 Task D6.2 规划测试用例清单，实现控件后按此矩阵补齐。

| # | 用例 | 预期 |
|---|------|------|
| 1 | 默认属性值 | `IsLoading=true`、`IsCircle=false`、`IsAnimated=true`、`Rows=1` |
| 2 | `IsLoading=true` 显示骨架 | `:loading` 伪类存在，`Opacity=1`，`IsVisible=true` |
| 3 | `IsLoading=false` 隐藏骨架 | `:loading` 伪类移除，`Opacity=0` 且 `IsVisible=false` |
| 4 | `IsLoading` 动态切换 | `true→false` 时伪类与可见性同步更新（`UpdatePseudoClasses` 生效） |
| 5 | `IsCircle=true` 圆角 | `PART_Root.CornerRadius == 9999` |
| 6 | `IsCircle=false` 圆角回退 | `PART_Root.CornerRadius == Av.Corner.Skeleton`（4） |
| 7 | `IsAnimated=true` 画刷 | `PART_Root.Background` 解析为 `Av.Brush.Skeleton.BgAnimated` |
| 8 | `IsAnimated=false` 画刷 | `PART_Root.Background` 解析为 `Av.Brush.Skeleton.Bg` |
| 9 | `Rows` 赋值往返 | 默认 `1`；赋 `3` 后 `GetValue == 3`（当前模板不消费，仅验证属性通道） |
| 10 | 模板尺寸约束 | `PART_Root.MinWidth==20`、`MinHeight==8`；`Width/Height` 经 `TemplateBinding` 透传 |
| 11 | 不可聚焦 | 默认 `Focusable=false`，`IsTabStop=false`，不进入 Tab 链 |

---

## 16. Demo 区规划

> 参考 `Gallery/Views/SkeletonDemo/SkeletonDemoView.axaml`（页面标题 "Skeleton / Empty / Loading"，三个组件同页演示）。以下仅列 Skeleton 相关区；Empty / Loading 区属各自组件文档。

| 区 | 标题 | 覆盖内容 |
|----|------|----------|
| 1 | Skeleton 骨架屏 | 基础用法：三个不同宽度矩形骨架（`200×20` / `160×16` / `120×16`），展示文章段落占位形态 |
| 2 | 圆形骨架 | `IsCircle=true` + `Width=48 Height=48`，头像占位形态 |
| 3 | 动画控制 | `IsAnimated="{Binding IsAnimated}"` 绑定两行骨架 + `ToggleButton "动画开关"` 双向切换，演示动画开关实时生效 |

ViewModel 契约（`SkeletonDemoViewModel`）：

| 属性 | 类型 | 默认值 | 绑定用途 |
|------|------|--------|----------|
| `IsLoading` | `bool` | `true` | 预留：整体加载态开关（当前 Demo 区 1~3 未绑定，展示默认加载态） |
| `IsAnimated` | `bool` | `true` | 区 3 动画开关绑定（`ToggleButton.IsChecked` 双向） |

规划补充（后续 Demo 迭代）：

| 区 | 标题 | 覆盖内容 |
|----|------|----------|
| 4 | 行数 | `Rows=3` 多行骨架（依赖 D6.2 模板消费 Rows 后实现） |
| 5 | 加载态切换 | `IsLoading` 绑定按钮切换，演示加载完成后原位替换真实内容 |

---

## 17. 迁移指南

### 从自绘 Border 灰块迁移

```xml
<!-- ❌ 旧代码：手工灰块，无主题联动 -->
<Border Background="#E5E5E5" CornerRadius="4" Width="200" Height="20"/>

<!-- ✅ 新代码：主题驱动，支持加载态/圆形/动画 -->
<skeleton:AvSkeleton Width="200" Height="20"/>
<skeleton:AvSkeleton IsCircle="True" Width="48" Height="48"/>
```

### 从 ProgressBar 当占位迁移

```xml
<!-- ❌ 旧代码：用 indeterminate ProgressBar 充当加载占位，语义与样式均不符 -->
<ProgressBar IsIndeterminate="True" Height="8"/>

<!-- ✅ 新代码：骨架屏专为占位设计 -->
<skeleton:AvSkeleton Width="240" Height="16"/>
```

---

## 18. 常见问题

### Q1：`Rows` 设置了不生效？

`Rows` 为多行骨架预留属性，当前版本模板为单 `PART_Root` 结构，尚未消费该属性（见 §11.4）。多行生成规划在 Task D6.2，落地后 `Rows` 才会产生视觉变化。

### Q2：`IsLoading=false` 后骨架直接消失了？

这是**设计行为**：非加载态下 `Opacity=0` + `IsVisible=false` 整体隐藏，不占用布局。典型用法是加载完成后在骨架原位放置真实内容（可配合 `IsLoading` 绑定切换数据模板 / 可见性）。

### Q3：为什么设置 `IsCircle=true` 后不是正圆？

`IsCircle` 只把圆角拉满为 9999，正圆还要求 `Width == Height`。若宽高不等，呈现为圆角胶囊。

### Q4：骨架会随主题切换变色吗？

会。模板所有画刷通过 `DynamicResource` 引用（`Av.Brush.Skeleton.Bg` / `BgAnimated`），主题切换时实时刷新；两键均由 `GenericComponentBrushRule` 按命名约定自动推导（`Bg`→Neutral 200/700，`Animated`→Neutral 100/700），无需手写 Rule。

### Q5：shimmer 动画什么时候有？

当前"动画"仅为 `BgAnimated` 静态变色。平滑扫光（shimmer）动画在 Task D6.2 规划中，届时引入 `Av.Duration.Skeleton.*` / `Av.Easing.Skeleton.*` 令牌（见 §12）。

---

## 19. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.0 | 2026-08-12 | 初始文档（Task D6.1）；对齐 `AvSkeleton.cs` / `Generic.axaml` / `skeleton.toml` 现状，说明通用组件规则推导与 shimmer 规划 |
