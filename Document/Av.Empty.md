# Av.Empty 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-08-12
> **状态**: 已完成（Task D6.1）
> **相关任务**: `组件开发后续计划.md` § Phase D · 组件 D6 · Task D6.1 ~ D6.2
> **参考蓝本**: [Av.Drawer.md](./Av.Drawer.md) / [Av.Switch.md](./Av.Switch.md)

---

## 目录

1. [概述](#1-概述)
2. [属性列表](#2-属性列表)
3. [公共属性详解](#3-公共属性详解)
4. [路由事件](#4-路由事件)
5. [主题资源令牌](#5-主题资源令牌)
6. [模板结构](#6-模板结构)
7. [伪类映射](#7-伪类映射)
8. [键盘交互](#8-键盘交互)
9. [焦点链](#9-焦点链)
10. [主题 token](#10-主题-token)
11. [视觉规格](#11-视觉规格)
12. [无障碍（Accessibility）](#12-无障碍accessibility)
13. [与 Skeleton / Loading 的协同](#13-与-skeleton--loading-的协同)
14. [已知限制与后续增强](#14-已知限制与后续增强)
15. [单元测试矩阵](#15-单元测试矩阵)
16. [Demo 区规划](#16-demo-区规划)
17. [迁移指南](#17-迁移指南)
18. [常见问题](#18-常见问题)
19. [版本历史](#19-版本历史)

---

## 1. 概述

`Av.Empty` 程序集提供单一控件：

- **`AvEmpty`**：空状态占位控件，继承自 Avalonia 的 `ContentControl`，命名空间 `Av.Empty.Controls`。用于展示"无数据 / 空结果 / 空列表"场景的提示信息。

控件采用**三层纵向结构**，自上而下依次为：

1. **Icon**（图标层）：`object?` 内容槽，可放置任意控件（Path 矢量图标、emoji 文本、自定义控件等）
2. **Description**（描述层）：`string?` 描述文字，空状态主文案
3. **Content**（内容 Slot）：继承自 `ContentControl`，可放置按钮组 / 引导操作等富内容（如"刷新""新建"按钮）

组件为**纯展示型非交互控件**：模板默认 `Focusable=False`，不参与焦点链、无键盘交互、无路由事件。所有颜色均通过 `DynamicResource` 引用主题令牌，支持主题动态切换；主题色走 `GenericComponentBrushRule` 通用组件规则按命名约定自动推导，**无独立 EmptyRule**（设计行为，见 §10）。

> **当前实现状态**：`AvEmpty` 控件 + 模板 + 主题令牌均已实现；**尚无独立 EmptyDemo**。当前唯一用例为 `SkeletonDemo` 区 4（`Gallery/Views/SkeletonDemo/SkeletonDemoView.axaml`）；`Gallery/Views/EmptyPage/` 是 DataCenter 的留空占位页，**并非** AvEmpty 演示（详见 §16）。

### 核心能力

- **图标 + 文字 + 操作**三层结构，覆盖绝大多数空状态场景
- **Icon 任意内容**：`object?` 槽位，Path / 文本 / 控件皆可
- **Description 快捷通道**：`string?` 直接绑定文本，免去手写 TextBlock
- **Content 富内容 Slot**：按钮组 / 引导操作 / 自定义视图
- **主题自动映射**：2 个画刷键由通用组件规则推导，启动审计保证键完整性
- **非交互**：不抢焦点、不拦截键盘，作为占位提示对用户"隐形"

### 视觉概览

```
┌──────────────────────────────────┐
│                                  │
│          [  📭  ]  ← Icon（object?，48px 内容槽）
│                                  │
│        暂无数据        ← Description（string?，14px 描述文字）
│                                  │
│     [ 刷新 ] [ 新建 ]  ← Content（object? 自定义 Slot）
│                                  │
└──────────────────────────────────┘
```

---

## 2. 属性列表

### 2.1 AvEmpty 控件属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Icon` | `object?` | `null` | 图标内容槽，任意对象/控件（Path、TextBlock、emoji 文本等）；渲染在描述上方，字号 48 |
| `Description` | `string?` | `null` | 描述文字（空状态主文案）；渲染在图标下方，字号 14；非空时触发 `:has-description` 伪类 |
| `Content` | `object?` (继承) | `null` | 自定义内容 Slot（按钮组 / 引导操作等）；渲染在最底部 |

### 2.2 模板默认 Setter（主题样式层）

以下属性由 `Themes/Generic.axaml` 的样式 Setter 提供默认值，控件代码中不显式声明：

| 属性 | 默认值 | 说明 |
|------|--------|------|
| `Background` | `Transparent` | 背景透明（占位控件不画背景） |
| `Focusable` | `False` | 不可聚焦，不参与焦点链 / Tab 导航 |
| `HorizontalAlignment` | `Center` | 水平居中 |
| `VerticalAlignment` | `Center` | 垂直居中 |

> **Note**：`Focusable=False` 是空状态控件的关键设计——它保证了占位提示永远不打断用户的操作流（详见 §8 / §12）。

---

## 3. 公共属性详解

### 3.1 `Icon`（图标内容槽）

```csharp
public static readonly StyledProperty<object?> IconProperty =
    AvaloniaProperty.Register<AvEmpty, object?>(nameof(Icon));
```

`object?` 类型，可放置任意 Avalonia 内容。模板内由内层 `ContentControl` 承载（`Content="{TemplateBinding Icon}"`），并统一施加 `FontSize=48` 与前景色 `Av.Brush.Empty.Icon`：

- 文本类内容（emoji、字符）继承 `FontSize=48` 与图标前景色
- 矢量类内容（`Path`）尺寸由自身 `Width` / `Height` 决定，颜色由自身 `Fill` / `Stroke` 决定（模板前景色仅作为文本继承源）
- `null` 时内层 ContentControl 渲染为空，不显示、不占位

```xml
<avempty:AvEmpty Description="暂无数据">
  <avempty:AvEmpty.Icon>
    <Path Data="..." Width="64" Height="64" Fill="{DynamicResource Av.Brush.Empty.Icon}"/>
  </avempty:AvEmpty.Icon>
</avempty:AvEmpty>
```

### 3.2 `Description`（描述文字）

```csharp
public static readonly StyledProperty<string?> DescriptionProperty =
    AvaloniaProperty.Register<AvEmpty, string?>(nameof(Description));
```

`string?` 快捷通道，绑定即显示，免去手写 `TextBlock`。模板内由 `TextBlock` 承载（`Text="{TemplateBinding Description}"`），字号 14，前景色 `Av.Brush.Empty.Description`。

**伪类联动**：`DescriptionProperty.Changed` 挂载 `AddClassHandler<AvEmpty>` → `UpdatePseudoClasses()`，维护 `:has-description` / `:no-description` 两个互斥伪类：

- `Description` 非空 → `:has-description=true`、`:no-description=false`
- `Description` 为空 → `:has-description=false`、`:no-description=true`

多行文本直接包含换行符即可（TextBlock 自动换行），无需额外设置。

### 3.3 `Content`（自定义内容 Slot）

继承自 `ContentControl`，模板底部由 `ContentPresenter` 承载（`Content="{TemplateBinding Content}"`），水平居中。典型用法：空状态下的操作按钮组 / 引导链接 / 自定义视图。

**三层优先级**：`Icon` → `Description` → `Content`，自上而下渲染；三者为并列关系，互不遮挡、互不依赖。仅设置 `Content` 时，控件只显示内容 Slot 一行。

---

## 4. 路由事件

**无。** `AvEmpty` 为纯展示控件，不声明任何路由事件（无 `Click` / `Opened` / `Closed` 等）。业务侧的操作事件（如"刷新"按钮）由放入 `Content` Slot 的内部控件自行触发。

---

## 5. 主题资源令牌

组件共使用 **2 个** `Av.Brush.*` 令牌，全部通过 `DynamicResource` 引用（禁止硬编码颜色），由 `GenericComponentBrushRule` 通用组件规则按命名约定推导（详见 [主题系统-通用组件规则.md](./主题系统-通用组件规则.md)）。

### 5.1 画刷令牌（Av.Brush.Empty.*）

| 令牌键 | 类型 | Light 默认 | Dark 默认 | 用途 |
|--------|------|-----------|----------|------|
| `Av.Brush.Empty.Icon` | SolidColorBrush | `palette:Neutral:300` | `palette:Neutral:600` | 图标层前景色（含 Icon 语义片段 → Neutral 图标色推导） |
| `Av.Brush.Empty.Description` | SolidColorBrush | `palette:Neutral:500` | `palette:Neutral:400` | 描述文字颜色（含 Description 语义片段 → Neutral 说明文字推导） |

> **映射依据**（§3.2 通用规则）：`Icon` 命中"含 `Icon` → Neutral 图标：亮 `300` / 暗 `600`"；`Description` 命中"含 `Description` 或 `Message` → Neutral 说明文字：亮 `500` / 暗 `400`"。试点阶段该映射与已删除的 `EmptyRule.cs` 旧实现**完全一致**（见 主题系统-通用组件规则.md §6 试点结果表）。

> **Note**：组件**无**尺寸 / 厚度 / 圆角 / 动画令牌——模板中 `FontSize=48`（图标）、`FontSize=14`（描述）、`Spacing=16` 均为模板字面量，未令牌化（后续增强候选，见 §14）。

---

## 6. 模板结构

模板定义在 `Av.Empty/Themes/Generic.axaml`。**模板内无命名 PART**（无 `PART_*` 常量，`OnApplyTemplate` 无需要引用的命名元素），结构为单一 `StackPanel` 承载三行内容：

```
AvEmpty (ContentControl)             ← Background=Transparent / Focusable=False / 居中
└── StackPanel                       ← Spacing=16，Horizontal/VerticalAlignment=Center
    ├── ContentControl               ← 图标层：Content="{TemplateBinding Icon}"
    │                                    FontSize=48（文本继承）
    │                                    Foreground={DynamicResource Av.Brush.Empty.Icon}
    ├── TextBlock                    ← 描述层：Text="{TemplateBinding Description}"
    │                                    FontSize=14
    │                                    Foreground={DynamicResource Av.Brush.Empty.Description}
    └── ContentPresenter             ← 内容 Slot：Content="{TemplateBinding Content}"
                                         HorizontalAlignment=Center
```

| 元素 | 绑定 | 作用 |
|------|------|------|
| `StackPanel`（根） | — | 三行纵向布局，间距 16，整体居中 |
| `ContentControl`（图标层） | `{TemplateBinding Icon}` | 承载图标内容，字号 48，前景色 `Av.Brush.Empty.Icon` |
| `TextBlock`（描述层） | `{TemplateBinding Description}` | 承载描述文字，字号 14，前景色 `Av.Brush.Empty.Description` |
| `ContentPresenter`（内容 Slot） | `{TemplateBinding Content}` | 承载自定义操作内容，水平居中 |

> **Why 无 PART**：`AvEmpty` 不实现任何交互逻辑、不访问模板内部元素，三行内容全部由属性驱动（`TemplateBinding`），因此无需命名元素与 `OnApplyTemplate` 钩子——模板即声明，逻辑为零。

---

## 7. 伪类映射

控件通过 `UpdatePseudoClasses()` 维护 **2 个**互斥伪类（均带冒号前缀，符合 `PseudoClasses.Set` 约定）：

| 伪类 | 触发条件 | 说明 |
|------|----------|------|
| `:has-description` | `Description` 非空 | 描述文字存在 |
| `:no-description` | `Description` 为空 | 描述文字缺失（构造时默认） |

> **Note**：
> 1. 伪类仅在 `Description` 变化时更新（`DescriptionProperty.Changed` + 构造函数各调用一次 `UpdatePseudoClasses`）；**`Icon` 无 Changed 处理器**，不维护 `:has-icon` / `:no-icon` 伪类——图标的有无由模板内 ContentControl 空内容自然隐藏实现（见 §14）。
> 2. 当前模板未消费这两个伪类（模板为固定三行结构，无需条件显示）；保留伪类用于后续主题增强（如无描述时调整间距、图标态色调微调）。
> 3. 组件无 `:pointerover` / `:pressed` / `:focus` / `:disabled` 等交互伪类——非交互控件不参与。

---

## 8. 键盘交互

**无。** 模板默认 `Focusable=False`，控件不接收焦点，因而无任何键盘交互：Tab 不会聚焦到 AvEmpty，方向键 / Space / Enter 均无效。所有键盘操作由 `Content` Slot 内的实际交互控件（按钮等）负责。

---

## 9. 焦点链

`AvEmpty` **不参与焦点链**：

1. 不可聚焦（`Focusable=False`），Tab 导航直接跳过
2. 不接收、不拦截焦点；打开空状态视图时焦点保持在宿主页面原有控件上
3. 放置于可滚动容器中时仅作为普通内容参与布局，不影响滚动焦点行为

> **Why**：空状态是"过渡提示"而非"交互目标"。若 AvEmpty 可聚焦，用户 Tab 遍历表单时会被空白占位打断，违背无障碍最小干扰原则（详见 §12）。

---

## 10. 主题 token

### empty.toml 完整结构

```toml
# Themes/tokens/empty.toml
# Empty scoped visual states

[[tokens]]
name = "Empty"
scoped = true
states = [
  "Icon",
  "Description"
]
```

`scoped = true` + `states` 声明只派生 **Brush 状态键**（无变体 / 无模式），由 `KeysTomlParser` 按 `Av.Brush.<组名>.<状态>` 展开为：

| 生成的语义键 | 声明来源 |
|--------------|----------|
| `Av.Brush.Empty.Icon` | `states[0] = "Icon"` |
| `Av.Brush.Empty.Description` | `states[1] = "Description"` |

已通过 `Themes/keys.toml` 第 26 行 `#include "tokens/empty.toml"` 纳入 token 流。

### 映射机制（GenericComponentBrushRule）

`AvEmpty` **没有独立 SemanticRule 文件**——这是设计行为。`Av.Theme/Semantic/Rules/GenericComponentBrushRule.cs` 按命名约定自动推导：

1. 模板引用 `Av.Brush.Empty.Icon` → 命中"含 `Icon`" → Neutral 图标色：亮 `300` / 暗 `600`
2. 模板引用 `Av.Brush.Empty.Description` → 命中"含 `Description`" → Neutral 说明文字：亮 `500` / 暗 `400`

新组件主题色最小流程（两步，无需写 Rule）：模板写 `DynamicResource Av.Brush.<组件>.<语义键>` → `tokens/<组件>.toml` 声明 `states` 并在 `keys.toml` 追加 include。Debug 启动时 `ThemeKeyAuditor` 自动审计"模板引用 = toml 声明"闭环。

---

## 11. 视觉规格

### 11.1 布局与尺寸（模板字面量）

| 元素 | 字号 | 颜色令牌 | 间距 |
|------|------|----------|------|
| Icon 层 | 48（文本继承） | `Av.Brush.Empty.Icon` | — |
| Description 层 | 14 | `Av.Brush.Empty.Description` | — |
| 行间距 | — | — | 16（StackPanel `Spacing`） |

整体水平 / 垂直居中（模板 Setter + StackPanel 对齐）。控件自身高度由内容撑起：三行全空时渲染为空白区域（不占可见空间，仅保留布局尺寸）。

### 11.2 状态过渡

**无动画**。空状态为静态呈现，无入场 / 悬停 / 按压过渡；图标、描述、内容均随属性设置即时刷新（`Description` 文本变化走 `TextBlock` 原生刷新，无过渡动画）。

### 11.3 颜色规格（默认主题）

| 元素 | Light | Dark | 说明 |
|------|-------|------|------|
| Icon 前景 | `palette:Neutral:300` | `palette:Neutral:600` | 弱化图标存在感，与页面内容形成层级对比 |
| Description 前景 | `palette:Neutral:500` | `palette:Neutral:400` | 说明性次要文字，对比度满足 WCAG AA 正文要求 |

> 两色均低于主文字色阶（`Foreground` 为 Neutral 900/50），体现"空状态是次要信息"的视觉层级。

---

## 12. 无障碍（Accessibility）

`AvEmpty` 是**非交互占位提示**，其无障碍设计核心是"最小干扰 + 信息可达"：

1. **不可聚焦**：`Focusable=False`，不进入 Tab 链、不产生焦点环，屏幕阅读器用户不会被空占位打断操作流
2. **信息可达**：`Description` 通过模板内 `TextBlock` 以普通文本呈现，屏幕阅读器可直接朗读；`Content` Slot 内的交互控件（按钮等）保留各自的可达性
3. **AutomationProperties.Name**：建议在 `Description` 为空、但 `Content` 有语义时，由宿主为 AvEmpty 显式设置 `AutomationProperties.Name`（如"暂无数据"），保证阅读器播报完整语义
4. **无动态刷新**：控件内容为静态呈现，无需 `LiveRegion` / aria-live 声明；若业务在运行时切换空状态文案，建议由宿主在 `Description` 变化时主动触发一次播报（可选增强）
5. **高对比度**：图标 / 描述前景取自 Neutral 调色板，与页面背景（`Background=Transparent` 透出宿主背景）对比度满足 WCAG AA 正文要求（≥ 4.5:1）
6. **非文本对比**：图标色 Neutral 300/600 属装饰性图形，不承载唯一信息（描述文字始终可读），符合 WCAG 1.4.11 豁免条件

> **Why 非交互设计**：空状态出现的时刻往往是用户操作流的低谷（列表刷新完成、筛选无结果）。若该占位可聚焦，键盘用户每次经过都会被"吸走"焦点；保持不可聚焦是保证流程连贯性的关键。

---

## 13. 与 Skeleton / Loading 的协同

`AvEmpty` 与 `AvSkeleton` / `AvLoading` 同属 Phase D 组件 D6（Task D6.2 三件套），在"加载 → 空结果"场景中天然衔接：

| 阶段 | 控件 | 典型状态 |
|------|------|----------|
| 数据加载中 | `AvSkeleton` | 骨架屏占位（shimmer 动画） |
| 全屏阻塞 | `AvLoading` | 全局遮罩 + spinner（附加属性 `AvLoading.IsLoading`） |
| 加载完成 · 有数据 | 业务列表 | 正常渲染 |
| 加载完成 · 无数据 | **`AvEmpty`** | 图标 + 描述 + 引导操作 |

**推荐组合模式**：列表视图绑定 `IsEmpty` 状态，`ItemsControl` 为空时以 `AvEmpty` 替换显示（可用 `ItemsControl.EmptyContent` 或视图层 DataTrigger 切换）；空状态下的"刷新 / 新建"操作放入 `Content` Slot。

> **现状**：`SkeletonDemo` 区 4 已演示 Skeleton → Empty 的衔接（见 §16）。

---

## 14. 已知限制与后续增强

### 14.1 当前不支持

- **无 `:has-icon` 伪类**：`Icon` 未挂 `Changed` 处理器，不维护图标相关伪类；图标显隐由模板内 ContentControl 空内容自然隐藏（无需伪类，但主题无法按"有无图标"差异化调整间距）
- **尺寸 / 间距未令牌化**：`FontSize=48`、`FontSize=14`、`Spacing=16` 为模板字面量，未走 `Av.Double.*` 令牌；主题无法统一缩放空状态尺寸
- **无独立 Demo**：尚无 `EmptyDemo` 视图（规划见 §16）；`EmptyPage` 为 DataCenter 占位页，非 AvEmpty 演示
- **无单元测试项目**：暂无 `Av.Empty.Tests`（测试矩阵规划见 §15）

### 14.2 后续增强候选

- `EmptyImage` / `EmptyIconTemplate`：为图标槽提供 DataTemplate 快捷注入（Path 矢量图库集成）
- 尺寸令牌化：`Av.Double.Empty.IconSize`（48）/ `Av.Double.Empty.DescriptionSize`（14）/ `Av.Double.Empty.Spacing`（16），支持 `Size` 变体（SM / MD / LG）
- `:has-icon` 伪类：Icon 挂 `Changed` 处理器，主题可针对"有图标 / 无图标"布局差异化
- `Action` 快捷属性：`string?` 按钮文案 + `ICommand` 一键生成主操作按钮（免手写 Content Slot）
- 与 `AvFormItem` 集成：空状态作为表单区占位提示的规范化用法

---

## 15. 单元测试矩阵

> 规划清单（待 `Av.Empty.Tests` 项目落地时实施，基于 Avalonia.Headless 测试框架，与本库既有测试项目模式一致）。

| # | 用例 | 预期 |
|---|------|------|
| 1 | 默认值 | `Icon=null`、`Description=null`、`Content=null`；构造后 `:no-description` 伪类已置位 |
| 2 | 设置 Description | 模板内 TextBlock 文本更新为 `Description`；`:has-description=true`、`:no-description=false` |
| 3 | 清空 Description | 文本清空；伪类切回 `:has-description=false` / `:no-description=true` |
| 4 | 设置 Icon | 模板内图标层 ContentControl 内容为所设对象（Path / TextBlock / emoji 均通过） |
| 5 | 切换 Icon | 重新赋值 Icon 后，图标层内容即时替换为新对象 |
| 6 | 三层共存 | Icon / Description / Content 同时设置时，自上而下渲染 Icon → Description → Content 三行 |
| 7 | 仅 Content | 只设置 Content（无 Icon / Description）时，仅渲染内容 Slot 一行 |
| 8 | 仅 Icon | 只设置 Icon 时，仅渲染图标一行 |
| 9 | 全空渲染 | 三者皆空时，控件渲染为空白（无可见子内容） |
| 10 | 不可聚焦 | `Focusable=false`；`IsTabStop` 无效，Tab 导航跳过 AvEmpty |
| 11 | 主题令牌 | 亮 / 暗主题切换后，图标与描述前景分别解析为 `Av.Brush.Empty.Icon` / `Av.Brush.Empty.Description` 对应色阶 |
| 12 | 键完整性 | 模板引用的 2 个 `Av.Brush.Empty.*` 键全部在 empty.toml 声明（ThemeKeyAuditor 无缺失报告） |

---

## 16. Demo 区规划

> **现状说明**：独立 `EmptyDemo` **尚未实现**。当前 AvEmpty 唯一用例是 `SkeletonDemo` 区 4（`Gallery/Views/SkeletonDemo/SkeletonDemoView.axaml`，展示"📭 图标 + 暂无数据"基础用法）；`Gallery/Views/EmptyPage/` 仅为 DataCenter 的留空占位页（蓝色"留空页面"文本），**不是** AvEmpty 演示。以下为规划中的独立 EmptyDemo 视图（5 区），待 Task D6.2 Demo 阶段实现。

| 区 | 标题 | 覆盖内容 |
|----|------|----------|
| 1 | 基础图文 | 默认图标（emoji / Path）+ `Description` 组合，最常见空状态 |
| 2 | 自定义图标 | `Icon` 注入矢量 Path / 自定义控件，展示 `object?` 槽位的灵活性 |
| 3 | 自定义描述 | 多行描述文本（含换行）、超长文案截断表现 |
| 4 | 自定义内容 Slot | `Content` 放置"刷新 / 新建"按钮组，演示引导操作场景 |
| 5 | 大小与主题切换 | 宿主容器尺寸变化下的居中表现；亮 / 暗主题切换时图标 / 描述颜色随令牌变化 |

---

## 17. 迁移指南

### 从手写 StackPanel 迁移

```xml
<!-- ❌ 旧代码：手写三件套，颜色硬编码 -->
<StackPanel HorizontalAlignment="Center" VerticalAlignment="Center" Spacing="16">
  <TextBlock Text="📭" FontSize="48" HorizontalAlignment="Center"/>
  <TextBlock Text="暂无数据" FontSize="14" Foreground="#9CA3AF" HorizontalAlignment="Center"/>
  <Button Content="刷新"/>
</StackPanel>

<!-- ✅ 新代码：AvEmpty 三层结构，主题自动映射 -->
<avempty:AvEmpty Description="暂无数据">
  <avempty:AvEmpty.Icon>
    <TextBlock Text="📭" FontSize="48" HorizontalAlignment="Center"/>
  </avempty:AvEmpty.Icon>
  <Button Content="刷新"/>
</avempty:AvEmpty>
```

迁移收益：

1. 颜色从硬编码改为 `DynamicResource` 令牌，随主题自动切换
2. 布局（居中、间距 16、字号 48/14）由模板统一保证，无需手写
3. 描述文字走 `Description` 属性，ViewModel 可直接绑定（`Description="{Binding EmptyHint}"`）

### XAML 命名空间

```xml
xmlns:avempty="using:Av.Empty.Controls"
```

---

## 18. 常见问题

### Q1：如何自定义图标？

`Icon` 是 `object?` 槽位，放什么显示什么：

- 文本 / emoji：`<TextBlock Text="📭" FontSize="48"/>`（继承模板前景色与字号）
- 矢量：`<Path Data="..." Width="64" Height="64" Fill="{DynamicResource Av.Brush.Empty.Icon}"/>`（尺寸、颜色由自身决定）
- 任意控件：`<Grid>...</Grid>`

### Q2：为什么没有 `:has-icon` 伪类？

`Icon` 未挂 `Changed` 处理器（代码只订阅了 `DescriptionProperty.Changed`）。图标的有无由模板内 ContentControl 空内容自然隐藏，功能上无缺失；若需按"有无图标"做主题差异化，见 §14.2 增强候选。

### Q3：如何调整图标 / 文字大小？

当前字号是模板字面量（图标 48、描述 14），不提供属性。文本类图标可在 `Icon` 内的 TextBlock 上显式覆盖 `FontSize`；矢量图标用 `Width` / `Height` 控制。全局统一缩放将在尺寸令牌化后支持（§14.2）。

### Q4：AvEmpty 与 EmptyPage 是什么关系？

没有关系。`Gallery/Views/EmptyPage/` 是 DataCenter 的**留空占位页**（蓝字"留空页面"），与 `AvEmpty` 组件无关。AvEmpty 的演示用例当前在 `SkeletonDemo` 区 4，独立 `EmptyDemo` 在规划中（§16）。

### Q5：空状态也要显示操作按钮？

可以。把按钮组放进 `Content`（第 3 层），如"刷新 / 新建"；按钮的交互（点击、焦点、键盘）由其自身负责，不受 AvEmpty 非交互设计影响。

---

## 19. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.0 | 2026-08-12 | 初始文档（Task D6.1），与实际代码对齐：AvEmpty 三层结构、2 个画刷令牌、2 个伪类；标注独立 EmptyDemo 未实现 |
