# Av.Divider 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-08-12
> **状态**: 已完成（Task F3.1 文档部分）
> **相关任务**: `组件开发后续计划.md` § Phase F · 组件 F3 · Task F3.1
> **参考蓝本**: [Av.Steps.md](./Av.Steps.md) / [Av.Progress.md](./Av.Progress.md) / [Av.Breadcrumb.md](./Av.Breadcrumb.md)
> **主题依据**: [主题系统-通用组件规则.md](./主题系统-通用组件规则.md)（GenericComponentBrushRule 命名约定自动推导，**无需手写 Rule**）

> ⚠️ **本文档为需求文档（先文档后代码）**：`Av.Divider` 组件尚未实现，F3.1 将完全按本文档实现控件 + 主题 + Demo。文中所有属性/枚举/令牌/伪类/推导规则即为验收标准。

---

## 目录

1. [概述](#1-概述)
2. [属性列表](#2-属性列表)
3. [枚举类型](#3-枚举类型)
4. [路由事件](#4-路由事件)
5. [主题资源令牌](#5-主题资源令牌)
6. [模板结构](#6-模板结构)
7. [伪类映射](#7-伪类映射)
8. [布局与位置规格](#8-布局与位置规格)
9. [键盘交互](#9-键盘交互)
10. [焦点链](#10-焦点链)
11. [无障碍（Accessibility）](#11-无障碍accessibility)
12. [主题 token（divider.toml 目标结构）](#12-主题-tokendividertoml-目标结构)
13. [单元测试矩阵](#13-单元测试矩阵)
14. [Demo 区规划](#14-demo-区规划)
15. [迁移指南](#15-迁移指南)
16. [常见问题与已知限制](#16-常见问题与已知限制)
17. [版本历史](#17-版本历史)

---

## 1. 概述

`Av.Divider` 程序集提供**分割线**组件 `AvDivider`，继承自 `TemplatedControl`，命名空间 `Av.Divider.Controls`（项目名 `Av.Divider`，控件放 `.Controls` 子命名空间，枚举放 `Av.Divider.Enums`）。

分割线用于将内容在视觉上分组：页面区块之间的水平分隔、工具栏按钮之间的垂直分隔、以及"标题 + 分割线"的组合样式。组件参考 **Ant Design Divider**（`orientation` 左/中/右、`dashed`、带文字分割线）与 **Element Plus Divider**（`direction` / `contentPosition` / `border-style`）设计，API 尽量贴近以便迁移。

### 核心能力

- **两种方向**：`Orientation = Horizontal / Vertical`。Horizontal 横向分割（默认），Vertical 纵向分割（工具栏/内联场景）
- **可选内容**：`Content`（`object?`）承载中间文字或任意自定义内容；`Content == null` 时为单条贯穿线（无内容模式）
- **三种内容位置**：`ContentPosition = Left / Center / Right`（默认 Center）；Vertical 方向下语义映射为 Top / Center / Bottom
- **三种线型**：`Variant = Solid / Dashed / Dotted`（实线 / 虚线 / 点线）
- **主题自动推导**：全部画刷键遵循 `GenericComponentBrushRule` 命名约定，**无需手写 Rule**；F3.1 只做「模板引用 + toml 声明」
- **主题动态切换**：所有画刷/尺寸通过 `DynamicResource` 引用，支持 Light/Dark 热切换
- **非交互控件**：`Focusable = False`，不参与键盘/焦点导航

### 视觉概览

```
Horizontal（无内容）：          Horizontal（Center 内容）：
└──────────────────────────┘   └────────── 内容文字 ──────────┘

Horizontal（Left 内容）：       Horizontal（Right 内容）：
└── 内容文字 ─────────────────┘  └──────────────── 内容文字 ──┘

Vertical（工具栏按钮间）：       Vertical（带内容，Left→顶部短段）：
 [按钮1] │ [按钮2] │ [按钮3]      ┌── 标题 ──┐
                                  │          │
                                  └──────────┘
```

### 与计划文档的差异说明

`组件开发后续计划.md` F3.1 目标描述为「`Orientation` / `Content` / `ContentPosition(Left/Center/Right)` / `Variant(Solid/Dashed/Dotted)`」。本文档与此完全一致，无新增属性、无删除项，仅补齐属性联动、令牌、模板与测试细节。

---

## 2. 属性列表

### 2.1 AvDivider 控件属性（StyledProperty，4 个）

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Orientation` | `DividerOrientation` | `Horizontal` | 分割线方向：Horizontal（横向，默认）/ Vertical（纵向）。影响模板行列定义、线段走向与 `ContentPosition` 的语义映射（Vertical 时 Left↔Top、Right↔Bottom） |
| `Content` | `object?` | `null` | 中间内容（文字或任意自定义内容）。`null` → 无内容模式，渲染单条贯穿线；非 `null`（含空串 `""`）→ 有内容模式，`Content == null` 是"是否有内容"的唯一判定标准 |
| `ContentPosition` | `DividerContentPosition` | `Center` | 内容在分割线中的位置：Left / Center / Right。Horizontal 时决定短线段在左/两侧均衡/在右；Vertical 时 Left 映射为 Top（内容靠上）、Right 映射为 Bottom（内容靠下） |
| `Variant` | `DividerVariant` | `Solid` | 线型：Solid（实线）/ Dashed（虚线）/ Dotted（点线）。仅影响线段的 `StrokeDashArray` 呈现，不影响布局 |

### 2.2 属性联动说明（实现 Agent 依据）

| 属性变化 | 联动动作 |
|----------|----------|
| `Orientation` | ① 刷新 `:orientation-horizontal` / `:orientation-vertical` 伪类；② 重设 `PART_Root` 的行列定义（Horizontal → 3 列；Vertical → 3 行）；③ 重算线段坐标维护函数（X/Y 交换，见 §6.3）；④ 按新方向的 `ContentPosition` 重设列宽/行高分布 |
| `Content` | ① 刷新 `:has-content` 伪类（`Content != null`）；② 重设列宽/行高（`Content == null` 时短侧线段所在列/行宽高置 0，实现单线效果）。`PART_Content` 内容由 `TemplateBinding` 自动承载 |
| `ContentPosition` | ① 刷新 `:position-left` / `:position-center` / `:position-right` 伪类；② 按位置表（§8.3）重设列宽/行高分布 |
| `Variant` | 仅刷新 `:variant-solid` / `:variant-dashed` / `:variant-dotted` 伪类（`StrokeDashArray` 由 States.axaml 按伪类设置，见 §7） |

### 2.3 使用示例

```xml
<!-- 无内容分割线 -->
<avdivider:AvDivider/>

<!-- 带文字内容（默认居中） -->
<avdivider:AvDivider Content="基础信息"/>

<!-- 内容居左 + 虚线 -->
<avdivider:AvDivider Content="操作区" ContentPosition="Left" Variant="Dashed"/>

<!-- 垂直分割线（工具栏场景） -->
<StackPanel Orientation="Horizontal">
  <Button Content="保存"/>
  <avdivider:AvDivider Orientation="Vertical"/>
  <Button Content="取消"/>
</StackPanel>

<!-- 自定义内容（图标） -->
<avdivider:AvDivider>
  <StackPanel Orientation="Horizontal" Spacing="4">
    <Path Data="M12,2 L15,9 L22,9 ..." Fill="CurrentColor"/>
    <TextBlock Text="更多"/>
  </StackPanel>
</avdivider:AvDivider>
```

---

## 3. 枚举类型

### 3.1 DividerOrientation

```csharp
/// <summary>
/// 分割线方向。
/// </summary>
public enum DividerOrientation
{
    /// <summary>水平：从左到右的分割线，内容在中间</summary>
    Horizontal,
    /// <summary>垂直：从上到下的分割线，内容在中间</summary>
    Vertical
}
```

### 3.2 DividerContentPosition

```csharp
/// <summary>
/// 内容在分割线中的位置。Vertical 方向下语义映射为 Top / Center / Bottom。
/// </summary>
public enum DividerContentPosition
{
    /// <summary>靠左（Vertical 时 = 靠上，短线段在内容之前）</summary>
    Left,
    /// <summary>居中（两侧线段均衡）</summary>
    Center,
    /// <summary>靠右（Vertical 时 = 靠下，短线段在内容之后）</summary>
    Right
}
```

### 3.3 DividerVariant

```csharp
/// <summary>
/// 分割线线型。
/// </summary>
public enum DividerVariant
{
    /// <summary>实线（默认，无虚线数组）</summary>
    Solid,
    /// <summary>虚线（StrokeDashArray = 2,2）</summary>
    Dashed,
    /// <summary>点线（StrokeDashArray = 0.1,2 + Square 线帽）</summary>
    Dotted
}
```

---

## 4. 路由事件

`AvDivider` **未定义任何路由事件**（无 RoutedEvent）。分割线为纯展示控件，无交互、无通知需求；如需响应尺寸/方向变化，直接绑定对应属性即可。

---

## 5. 主题资源令牌

> 本组件**不写 SemanticRule**。所有画刷由 `GenericComponentBrushRule` 按命名约定自动推导（`Av.Brush.Divider.*` 前缀），F3.1 只需：① 模板 `DynamicResource` 引用；② `Themes/tokens/divider.toml` 声明 + `keys.toml` include。推导依据见 `Document/主题系统-通用组件规则.md` §3.2，下表「推导」列标注命中的规则分支。

### 5.1 画刷令牌（Av.Brush.Divider.*，2 个）

| 令牌键 | 推导依据（命中分支） | Light 默认 | Dark 默认 | 用途 |
|--------|----------------------|-----------|----------|------|
| `Divider.Line.Bg` | 含 `Bg` → 中性轨道/基底 | `palette:Neutral:200` | `palette:Neutral:700` | 分割线颜色（中性弱化，同 Steps 连线 `Line.Bg` 一致） |
| `Divider.Content.Foreground` | 含 `Foreground` → 主要文字 | `palette:Neutral:900` | `palette:Neutral:50` | 内容文字颜色（Ant/Element 分割线文字均用主文本色） |

> ⚠️ **命名避坑（F3.1 必须遵守）**：通用规则按**片段**推导——
> - 线段键**必须**用 `.Bg` 段（→ 中性轨道色）。**切勿**命名为 `Divider.Line.Fill` / `Divider.Line.Stroke`——含 `Fill`/`Stroke` 段会被推导为 **Primary 主色**，得到一条彩色分割线（除非刻意为之）。
> - 内容文字用 `.Foreground` 段（→ 主要文字）。若想要次要文字效果可改用 `.TextFg` 段（→ 次要文字 600/300），两者通用规则均支持；本文档默认取主要文字（生态一致）。
> - 验证方式：Debug 运行 Design 工程，`ThemeKeyAuditor` 会在启动时审计「模板引用 vs toml 声明」一致性。

### 5.2 尺寸令牌（Av.Double.Divider.*，3 个）

| 令牌键 | 默认值 | 说明 |
|--------|--------|------|
| `Av.Double.Divider.Content.FontSize` | 14 | 内容文字字号（仅作用于 `Content` 为字符串时生成的 TextBlock） |
| `Av.Double.Divider.Content.ShortLength` | 24 | 内容位置为 Left/Right 时，**短侧**线段的长度（Left → 内容之前；Right → 内容之后；Center 时两侧均为星号均分，不适用） |
| `Av.Double.Divider.Vertical.MinHeight` | 16 | Vertical 模式下最小高度。父容器为 Auto/内联场景时防止线段塌陷为不可见；父容器 Stretch 时以更大者为准 |

### 5.3 厚度令牌（Av.Thickness.Divider.*，2 个）

| 令牌键 | 默认值 | 说明 |
|--------|--------|------|
| `Av.Thickness.Divider.Line` | `1` | 分割线厚度（Horizontal 为线高；Vertical 为线宽）。走 `thickness` 类型（与 `Av.Thickness.Steps.Circle.Border` 同款，区别于 double 尺寸令牌） |
| `Av.Thickness.Divider.Content.Margin` | `8,0,8,0` | 内容与两侧线段的间距（Thickness 类型，**必须用 thickness 令牌而非 double**——`Margin` 属性期望 `Thickness`，double 令牌经 `DynamicResource` 绑定无法可靠转换）。Horizontal 时左右各 8；`:orientation-vertical` 选择器覆盖为 `0,8,0,8`（上下各 8，见 §7.2） |

> 令牌合计：**2 画刷 + 3 尺寸 + 2 厚度 = 7 个**（§12.1 toml 完整结构与此对应）。

---

## 6. 模板结构

### 6.1 AvDivider 模板

```
AvDivider (TemplatedControl)                     ← Background=Transparent, Focusable=False
└── PART_Root (Grid)                             ← 模板根；行列定义由代码维护（§6.2）
    ├── PART_LineStart (Shapes.Line)             ← 短侧线段（Horizontal 左侧 / Vertical 上侧；
    │   │                                          无内容模式或位置 Center 时宽度/高度为 0）
    │   │   Stroke=Divider.Line.Bg, StrokeThickness=Av.Thickness.Divider.Line
    │   │   StrokeStartLineCap/StrokeEndLineCap=Flat（:variant-dotted 时 Square）
    │   └── StrokeDashArray：由 :variant-* 伪类设置（默认无 → Solid）
    ├── PART_Content (ContentPresenter)          ← 内容承载；Content={TemplateBinding Content}，
    │   │                                          Foreground=Divider.Content.Foreground,
    │   │                                          FontSize=Divider.Content.FontSize,
    │   │                                          IsVisible=False（默认无内容，:has-content 时可见）
    └── PART_LineEnd (Shapes.Line)               ← 长侧线段（Horizontal 右侧 / Vertical 下侧），
                                                   配置同 PART_LineStart；无内容模式时占满全宽/全高
```

> 线段为什么用 `Shapes.Line` 而非 `Border`：Avalonia `Border` 无法绘制虚线/点线（无 `StrokeDashArray`），而 `Shapes.Rectangle` 的 `Stroke` 沿闭合矩形四边描边（会出现两端竖线）。`Shapes.Line` 只画一条线段，`StrokeDashArray` / `StrokeLineCap` 齐备，是唯一能满足三种线型且视觉正确的方案。代价是**线段坐标（X1/Y1/X2/Y2）需由代码维护**（§6.3），这是本组件模板中唯一必要的代码介入。

### 6.2 行列定义维护（代码）

`PART_Root` 的 `ColumnDefinitions` / `RowDefinitions` 由代码在 `OnApplyTemplate` 及 `Orientation` / `ContentPosition` / `Content` 变化时重建：

| Orientation | 分布方向 | 位置 | 三段尺寸（短侧 / 内容 / 长侧） |
|-------------|----------|------|-------------------------------|
| Horizontal | 3 列 | `Left` | `[ShortLength] [Auto] [*]` |
| Horizontal | 3 列 | `Center` | `[*] [Auto] [*]` |
| Horizontal | 3 列 | `Right` | `[*] [Auto] [ShortLength]` |
| Vertical | 3 行 | `Left`（=Top） | `[ShortLength] [Auto] [*]` |
| Vertical | 3 行 | `Center` | `[*] [Auto] [*]` |
| Vertical | 3 行 | `Right`（=Bottom） | `[*] [Auto] [ShortLength]` |

- `Content == null` 时：短侧段与内容段宽/高置 `0`，长侧段取 `*` → 视觉上为单条贯穿线（`PART_LineStart` 尺寸为 0 自然不可见，无需额外隐藏逻辑）
- 三段分别承载 `PART_LineStart`（短侧）、`PART_Content`（内容）、`PART_LineEnd`（长侧）

### 6.3 线段坐标维护（代码）

`Shapes.Line` 不随容器自动拉伸，坐标需代码维护。`UpdateLineCoordinates()` 在 `OnApplyTemplate`、控件 `SizeChanged`、`Orientation` 变化时调用：

```csharp
void UpdateLineCoordinates()
{
    double t = ThicknessValue;   // Av.Thickness.Divider.Line（1）
    if (Orientation == DividerOrientation.Horizontal)
    {
        SetLine(_lineStart, 0, t / 2, _lineStart.Bounds.Width, t / 2);
        SetLine(_lineEnd,   0, t / 2, _lineEnd.Bounds.Width,   t / 2);
    }
    else
    {
        SetLine(_lineStart, t / 2, 0, t / 2, _lineStart.Bounds.Height);
        SetLine(_lineEnd,   t / 2, 0, t / 2, _lineEnd.Bounds.Height);
    }
}

static void SetLine(Line l, double x1, double y1, double x2, double y2)
    => (l.X1, l.Y1, l.X2, l.Y2) = (x1, y1, x2, y2);
```

> Y 取 `t / 2`（线高的一半）使 1px 线段恰好落在控件条带垂直中心，避免亚像素模糊。

### 6.4 PART 常量定义

```csharp
public static class DividerParts
{
    public const string Root = "PART_Root";
    public const string LineStart = "PART_LineStart";
    public const string Content = "PART_Content";
    public const string LineEnd = "PART_LineEnd";
}
```

---

## 7. 伪类映射

> 全部伪类使用**冒号前缀**（与 XAML 选择器语法一致），由代码 `UpdatePseudoClasses()` 维护（构造 + 相关属性变化时刷新）。

### 7.1 AvDivider 伪类（9 个）

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:orientation-horizontal` | `Orientation == Horizontal` | 横向布局（3 列） |
| `:orientation-vertical` | `Orientation == Vertical` | 纵向布局（3 行） |
| `:position-left` | `ContentPosition == Left` | 短侧线段在内容之前 |
| `:position-center` | `ContentPosition == Center` | 两侧线段均衡（星号均分） |
| `:position-right` | `ContentPosition == Right` | 短侧线段在内容之后 |
| `:variant-solid` | `Variant == Solid` | 无虚线数组（模板默认，无需额外 Setter） |
| `:variant-dashed` | `Variant == Dashed` | `StrokeDashArray = "2,2"` |
| `:variant-dotted` | `Variant == Dotted` | `StrokeDashArray = "0.1,2"` + `StrokeLineCap = Square` |
| `:has-content` | `Content != null` | 显示 `PART_Content`（模板默认隐藏） |

> 说明：
> - `:has-content` 同时作为"内容模式"标记，States.axaml 中可据此为 `PART_Content` 设置 Margin（左右/上下取 `Av.Thickness.Divider.Content.Margin`）；行列布局本身由代码保证（§6.2），伪类不承担布局职责。
> - 线段的颜色/厚度在模板中已绑定令牌（`Divider.Line.Bg` / `Av.Thickness.Divider.Line`），三种 Variant 共享同一颜色——**线型只改变 dash 呈现，不改变颜色**（与 Ant/Element 一致）。

### 7.2 States.axaml 关键 Setter 示例

```xml
<!-- 内容模式：显示内容区 + 内容与线段的间距（Horizontal：左右各 8） -->
<Style Selector="local|AvDivider:has-content /template/ ContentPresenter#PART_Content">
  <Setter Property="IsVisible" Value="True"/>
  <Setter Property="Margin" Value="{DynamicResource Av.Thickness.Divider.Content.Margin}"/>
</Style>
<!-- Vertical 方向覆盖为上下间距 -->
<Style Selector="local|AvDivider:orientation-vertical:has-content /template/ ContentPresenter#PART_Content">
  <Setter Property="Margin" Value="0,8,0,8"/>
</Style>
<!-- 虚线 -->
<Style Selector="local|AvDivider:variant-dashed /template/ Line#PART_LineStart, local|AvDivider:variant-dashed /template/ Line#PART_LineEnd">
  <Setter Property="StrokeDashArray" Value="2,2"/>
</Style>
<!-- 点线 -->
<Style Selector="local|AvDivider:variant-dotted /template/ Line#PART_LineStart, local|AvDivider:variant-dotted /template/ Line#PART_LineEnd">
  <Setter Property="StrokeDashArray" Value="0.1,2"/>
  <Setter Property="StrokeLineCap" Value="Square"/>
</Style>
```

> 说明：Vertical 的间距覆盖 `0,8,0,8` 为结构常量，与 `Av.Thickness.Divider.Content.Margin` 令牌（`8,0,8,0`）仅方向不同，故直接写在 States.axaml 而非另设令牌（如需可扩展为 `Av.Thickness.Divider.Content.MarginVertical` 令牌，v1 从简）。

> ⚠️ **虚线参数不进入令牌流**：`2,2` / `0.1,2` 是**结构参数**（与 Steps 模板中 `Path.Data` 几何字符串同性质，非主题维度），直接写死在 States.axaml。原因：`StrokeDashArray` 是复合值集合（`IList<double>`），单个 double 令牌无法表达；主题只负责颜色与基础尺寸。

---

## 8. 布局与位置规格

### 8.1 尺寸总表

| 项 | 令牌 | 默认值 |
|----|------|--------|
| 线厚 | `Av.Thickness.Divider.Line` | 1 |
| 内容↔线段间距 | `Av.Thickness.Divider.Content.Margin` | `8,0,8,0`（Horizontal）/ `0,8,0,8`（Vertical） |
| 内容字号 | `Av.Double.Divider.Content.FontSize` | 14 |
| 短侧线段长 | `Av.Double.Divider.Content.ShortLength` | 24 |
| 垂直最小高度 | `Av.Double.Divider.Vertical.MinHeight` | 16 |

### 8.2 无内容模式

- `Content == null` → 短侧段/内容段宽高为 0，`PART_LineEnd` 星号占满 → 单条贯穿线
- 高度契约：Horizontal 模式控件高度 = 线厚（1px）；Vertical 模式宽度 = 线厚，高度优先 Stretch，Auto 场景保底 `Vertical.MinHeight`（16）

### 8.3 有内容模式布局

```
Horizontal + Left:      └── 内容 ────────────────────────────────┘
                        | 24px |  Auto  |        *         |
Horizontal + Center:    └──────────────── 内容 ────────────────┘
                        |   *   |  Auto  |        *         |
Horizontal + Right:     └──────────────────────────────── 内容 ──┘
                        |   *   |  Auto  |       24px       |

Vertical + Left(=Top):  ┌── 内容 ──┐
                        | 24px | Auto |  *  |
Vertical + Right(=Bottom):  └──────────────── 内容 ──┘   （* 段在上，24px 段在下）
```

### 8.4 线段端点与亚像素

- `Shapes.Line` 坐标 Y（Horizontal）/ X（Vertical）取 `thickness / 2`，确保 1px 线段像素对齐
- Solid / Dashed 线帽 `Flat`；Dotted 线帽 `Square`（`0.1,2` + Square 呈现约 1px×1px 的方形点）

---

## 9. 键盘交互

**不适用**。`AvDivider` 为纯展示控件：

- 主题样式设置 `Focusable = False`，不进入 Tab 导航链；
- 未重写 `OnKeyDown` / `OnKeyUp`，无任何按键行为；
- 内容中的可交互子元素（若 `Content` 传入了按钮等控件）由其自身管理焦点，`AvDivider` 不拦截。

---

## 10. 焦点链

**不适用**。组件自身不聚焦、不参与焦点链；若 `Content` 内包含可聚焦控件，焦点自然移入/移出，组件无焦点陷阱/焦点恢复逻辑。

---

## 11. 无障碍（Accessibility）

1. **装饰性优先**：无内容的纯分割线是装饰元素，建议对读屏隐藏——模板为 `PART_LineStart` / `PART_LineEnd` 设置 `AutomationProperties.IsImportant="False"`（或 `AccessibilityView="Raw"`），避免读屏播报无意义线段
2. **内容可读**：有内容时 `PART_Content` 内字符串经 TextBlock 呈现，读屏自然读取；`AutomationProperties.Name` 建议回退到 `Content` 的字符串形式（当 Content 为字符串时）
3. **非交互**：`Focusable = False`，不抢占 Tab 顺序
4. **不依赖颜色单通道**：分割线本身是中性弱化色（不承载关键信息）；内容文字为高对比文本（Light `Neutral:900` on 白底、Dark `Neutral:50` on 深底，满足 WCAG AA）
5. **线型辅助**：Dashed / Dotted 线型在黑白打印/色弱环境下仍可辨认（形态差异，非颜色差异）

---

## 12. 主题 token（divider.toml 目标结构）

### 12.1 divider.toml 完整目标 TOML

```toml
# Themes/tokens/divider.toml
# Divider scoped visual states (Av.Brush.Divider.* / Av.Double.Divider.* / Av.Thickness.Divider.*)

# ---- 画刷（2 个） ----
[[tokens]]
name = "Divider"
scoped = true
states = [
  # 线段颜色（含 Bg → 中性轨道色，避坑：不可用 Fill/Stroke 段，否则推导为主色）
  "Line.Bg",
  # 内容文字颜色（含 Foreground → 主要文字）
  "Content.Foreground"
]

# ---- 尺寸（3 个 double） ----
[[tokens]]
name = "Double"
kind = "double"
values = [
  "Divider.Content.FontSize=14",
  "Divider.Content.ShortLength=24",
  "Divider.Vertical.MinHeight=16"
]

# ---- 厚度（2 个 thickness） ----
[[tokens]]
name = "Thickness"
kind = "thickness"
values = [
  "Divider.Line=1",
  "Divider.Content.Margin=8,0,8,0"
]
```

### 12.2 keys.toml 接入

在 `Themes/keys.toml` 的 include 区追加（Phase F 新组，建议追加到 `topmenu.toml` 之后，与现有"按阶段分组"的文件风格保持一致）：

```toml
#include "tokens/topmenu.toml"
#include "tokens/divider.toml"
#include "tokens/space.toml"
```

### 12.3 主题文件分层（F3.1）

| 文件 | 内容 |
|------|------|
| `Themes/Divider.Template.axaml` | `AvDivider` 的 ControlTemplate（§6 结构） |
| `Themes/Divider.States.axaml` | §7 全部伪类选择器（`/template/` 引用 PART 覆盖属性，含虚线参数） |
| `Themes/Divider.Base.axaml` | 整合入口（引用 Template + States） |
| `Themes/Generic.axaml` | `avares://Av.Divider/Themes/Divider.Base.axaml` 引用（Avalonia 12 绝对 URI） |

> `Divider.Resources.axaml` 可省略：组件无动画、无过渡 DSL、无私有颜色别名，令牌全部来自 toml。

### 12.4 动画接入

**无**。分割线不定义任何动画令牌（`Av.Duration.Divider.*` / `Av.Easing.Divider.*` 均不存在）。如后续需要"内容淡入"等过渡，再补充令牌。

---

## 13. 单元测试矩阵

> F3.1 建立 `Av.Divider.Tests` 项目（参照 `Av.Button.Tests`），以下 ≥12 用例为验收基线。

| # | 用例 | 预期 |
|---|------|------|
| 1 | 属性默认值 | `Orientation=Horizontal` / `Content=null` / `ContentPosition=Center` / `Variant=Solid` |
| 2 | 无内容模式 | `Content=null` → `:has-content` 未设置、`PART_Content` 不可见、`PART_LineStart` 所在列宽为 0（单线效果） |
| 3 | 字符串内容 | `Content="分组"` → `:has-content` 生效、`PART_Content` 可见、内容文本正确呈现 |
| 4 | Content 绑定往返 | 绑定 `Content` 到 VM 字符串，改 VM → 控件内容更新；`Content` 设为复杂对象（如 `TextBlock`）→ `PART_Content` 呈现该对象 |
| 5 | 空串边界 | `Content=""` → 视为**有内容**（`:has-content` 生效，与 Ant 的 `children` 判定一致）；`Content=null` → 无内容 |
| 6 | Orientation 切换 | `Horizontal→Vertical` → `:orientation-*` 唯一生效 + `PART_Root` 由 3 列变 3 行 + 线段坐标 X/Y 交换 |
| 7 | ContentPosition 切换 | `Left/Center/Right` → `:position-*` 唯一生效 + 三段列宽分布符合 §8.3 位置表（`[24][Auto][*]` / `[*][Auto][*]` / `[*][Auto][24]`） |
| 8 | Vertical 语义映射 | `Orientation=Vertical, ContentPosition=Left` → 短侧行在上（高 24）；`Right` → 短侧行在下 |
| 9 | Variant 切换 | `Solid→Dashed→Dotted` → `:variant-*` 唯一生效 + `PART_LineEnd.StrokeDashArray` 分别为空 / `[2,2]` / `[0.1,2]`；Dotted 时 `StrokeLineCap=Square` |
| 10 | 模板应用 | `OnApplyTemplate` 后 `PART_Root` / `PART_LineStart` / `PART_Content` / `PART_LineEnd` 均存在 |
| 11 | 线段坐标维护 | 水平模式宽度变化（模拟 SizeChanged）→ `PART_LineEnd.X2 ≈ ActualWidth`、Y 坐标为厚度一半；垂直模式同理（X 为厚度一半、`Y2 ≈ ActualHeight`） |
| 12 | 主题令牌完整性 | Debug 启动 `ThemeKeyAuditor`：2 画刷 + 3 double + 2 thickness 共 7 键无「缺失/未解析」报告；Light/Dark 两套值可解析 |

> 用例 1-9、12 为纯逻辑/行为测试（无模板亦可断言伪类与列宽）；用例 10-11 需模板已应用。

---

## 14. Demo 区规划

Demo 位于 `Gallery/Views/DividerDemo/`（`DividerDemoView.axaml` + `DividerDemoViewModel.cs`），注册 `Routes.DividerDemo` + `RouteRegistry` 工厂 + `AppShellView.axaml` 侧边栏「Divider 分割线」入口，`Gallery/AvGallery.csproj` 引用 `Av.Divider`，`App.axaml` 引入 `avares://Av.Divider/Themes/Generic.axaml`。

**共 8 区**：

| 区 | 标题 | 覆盖内容 |
|----|------|----------|
| 1 | 基础水平线 | 无内容 `AvDivider`，实线，观察贯穿效果（§8.2 无内容模式） |
| 2 | 带文字内容 | `Content="基础信息"` 居中，`ContentPosition` 默认 Center |
| 3 | 内容位置对比 | Left / Center / Right 三行并排，观察短侧线段位置差异 |
| 4 | 线型对比 | Solid / Dashed / Dotted 三行并排（均带内容），观察 dash 差异 |
| 5 | 垂直分割线 | 工具栏场景：`Orientation=Vertical` 置于两个 `AvButton` 之间（与按钮同高） |
| 6 | 垂直 + 内容 | `Orientation=Vertical` + `ContentPosition=Left`（内容靠上）与 `Right`（内容靠下）两组对比 |
| 7 | 自定义内容 | `Content` 传 `StackPanel`（图标 Path + 文本），验证任意对象内容 |
| 8 | 内联文本场景 | 段落文字中的 `Orientation=Vertical` 内联分割（父容器 Auto 高度，验证 `Vertical.MinHeight` 保底） |

> 全部 8 区覆盖 4 个属性 + 3 个枚举的全部取值（Orientation 2 值 × ContentPosition 3 值 × Variant 3 值 × Content null/string/object 3 态）。

---

## 15. 迁移指南

### 从 Avalonia 原生 Separator / 手写分割线迁移

```xml
<!-- ❌ 旧代码：Separator（无内容能力、样式固定） -->
<Separator/>

<!-- ✅ 新代码：AvDivider -->
<avdivider:AvDivider/>
```

| 场景 | Separator / 手写 Border | AvDivider |
|------|--------------------------|-----------|
| 方向 | 仅横向 | `Orientation`：Horizontal / Vertical |
| 内容 | 无（需另叠加文本层） | `Content`（object?）+ `ContentPosition` |
| 线型 | 无虚线能力 | `Variant`：Solid / Dashed / Dotted |
| 主题 | 手写颜色（易硬编码） | `Divider.Line.Bg` / `Divider.Content.Foreground` 令牌自动推导 |
| 自定义样式 | 手写 Style 覆盖 | 伪类 + 令牌双通道 |

### 从 Ant Design Divider / Element Plus Divider 迁移

| Ant Design | Element Plus | AvDivider |
|------------|--------------|-----------|
| `type="horizontal/vertical"` | `direction` | `Orientation` |
| `orientation="left/center/right"` | `contentPosition` | `ContentPosition`（Vertical 下 Left↔Top、Right↔Bottom） |
| `dashed` | `border-style="dashed"` | `Variant`（新增 Dotted 档） |
| `children` | `default slot` | `Content`（object?，判定标准 `!= null`） |
| 无 | `plain` | 不需要（无内容模式即等价） |

---

## 16. 常见问题与已知限制

### Q1：只要一条线，不要内容？

```xml
<avdivider:AvDivider/>
```

`Content` 保持 `null` 即为单条贯穿线（无内容模式）。

### Q2：垂直分割线在工具栏里高度怎么控制？

默认 `VerticalAlignment=Stretch` 跟随父容器高度（如工具栏内与按钮同高）；父容器为 Auto/内联文本场景时，`Av.Double.Divider.Vertical.MinHeight`（16）保底，不会塌陷为 0。

### Q3：虚线/点线的疏密能调吗？

虚线参数（`2,2` / `0.1,2`）是**结构参数**，直接修改 `Divider.States.axaml` 中 `:variant-dashed` / `:variant-dotted` 选择器的 `StrokeDashArray` 即可（不进令牌流，理由见 §7.2）。

### Q4：Content 可以放按钮、图标等控件吗？

可以。`Content` 是 `object?`，任意对象经 `ContentPresenter` 呈现（§2.3 示例）。注意：内容区颜色/字号令牌仅作用于字符串内容；自定义控件由自身样式呈现。

### Q5：和原生 Separator 有什么区别？

见 §15 迁移表。核心差异：方向（垂直）、内容（对象级）、线型（三种）、主题化（令牌自动推导）。

### 已知限制（v1）

| # | 限制 | 说明 / 后续 |
|---|------|-------------|
| 1 | 无 `OrientationMargin`（内容与边距微调） | Ant 有 `orientationMargin`；v1 通过 `Av.Thickness.Divider.Content.Margin` 令牌 + 外层 Margin 替代，需要时新增属性 |
| 2 | 无虚线参数令牌 | dash 数组为复合值，v1 直接写 States.axaml（§7.2）；如需要"粗细虚线"等复杂线型，再评估自定义绘制 |
| 3 | 线段坐标需代码维护 | `Shapes.Line` 不自拉伸（§6.3）；如需纯 XAML 方案可改为自定义绘制控件（后续增强） |
| 4 | 无动画 | 分割线纯静态；如需内容淡入等过渡，补充 `Av.Duration.Divider.*` 令牌 |

---

## 17. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.0 | 2026-08-12 | 初始文档（Task F3.1 文档部分）：4 属性 / 3 枚举 / 无事件 / 7 令牌（2 画刷 + 3 double + 2 thickness）/ 9 伪类 / 12 测试用例 / 8 Demo 区 |
