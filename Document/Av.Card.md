# Av.Card 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-08-12
> **状态**: 规划中（Task F1.1）
> **相关任务**: `组件开发后续计划.md` § Phase F · 组件 F1 · Task F1.1 ~ F1.2
> **参考蓝本**: [Av.Steps.md](./Av.Steps.md) / [Av.Progress.md](./Av.Progress.md) / [Av.Dialog.md](./Av.Dialog.md)
> **主题依据**: [主题系统-通用组件规则.md](./主题系统-通用组件规则.md)（GenericComponentBrushRule 命名约定自动推导，**无需手写 Rule**）

> ⚠️ **本文档为需求文档（先文档后代码）**：`Av.Card` 组件尚未实现，F1.2 将完全按本文档实现控件 + 主题 + Demo。文中所有属性/枚举/事件/令牌/伪类/推导规则即为验收标准。

---

## 目录

1. [概述](#1-概述)
2. [属性列表](#2-属性列表)
3. [枚举类型](#3-枚举类型)
4. [路由事件](#4-路由事件)
5. [主题资源令牌](#5-主题资源令牌)
6. [模板结构](#6-模板结构)
7. [伪类映射](#7-伪类映射)
8. [折叠交互](#8-折叠交互)
9. [键盘交互与焦点链](#9-键盘交互与焦点链)
10. [主题 token（card.toml 目标结构）](#10-主题-tokencardtoml-目标结构)
11. [Size 规格](#11-size-规格)
12. [无障碍（Accessibility）](#12-无障碍accessibility)
13. [与 Ant Design / Element Plus Card 对比](#13-与-ant-design--element-plus-card-对比)
14. [单元测试矩阵](#14-单元测试矩阵)
15. [Demo 区规划](#15-demo-区规划)
16. [迁移指南](#16-迁移指南)
17. [常见问题与已知限制](#17-常见问题与已知限制)
18. [版本历史](#18-版本历史)

---

## 1. 概述

`Av.Card` 程序集提供**卡片容器**组件，包含 1 个控件类型 + 1 个枚举：

- **`AvCard`**：卡片容器控件，继承自 `ContentControl`，命名空间 `Av.Card.Controls`。将卡片划分为 头部（Header）/ 主体（Content）/ 底部（Footer）三个纵向区域，另提供右上角操作区（Extra）；支持头部可折叠（IsCollapsible）、边框显隐（IsBordered）、悬停阴影抬升（Hoverable）与四档尺寸（Size）。

组件参考 **Ant Design Card**（Header / Content / Footer / Extra 分区、`bordered` / `hoverable` 语义）与 **Element Plus Card**（`header` 插槽 + 默认无边框风格可配）设计，API 贴近两者以便迁移。

### 核心能力

- **四区布局**：`Header`（头部）/ `Content`（主体，继承自 `ContentControl`）/ `Footer`（底部）/ `Extra`（右上角操作区），各区域均有独立 `*Template` 数据模板
- **头部可折叠**：`IsCollapsible = true` 时头部可点击（也可键盘 Enter/Space 触发），折叠/展开**仅作用于主体 Content 区域**，Header 与 Footer 保持可见；`IsCollapsed` 受控属性支持 TwoWay 绑定
- **边框显隐**：`IsBordered`（默认 `true`）控制 1px 描边；关闭后卡片仅靠底色与阴影区隔（Element Plus 风格）
- **悬停抬升**：`Hoverable = true` 时悬停切换为更高层级阴影（`Av.BoxShadows.Card.Hover`），配合过渡动画
- **四档尺寸**：`Size = XS / SM / MD / LG`，联动内边距（8/12/16/20）、头部字号（12/14/16/18）与圆角（4/6/8/12）
- **主题自动推导**：全部画刷键遵循 `GenericComponentBrushRule` 命名约定，**无需手写 Rule**；F1.2 只做「模板引用 + toml 声明」
- **主题动态切换**：所有画刷/尺寸/动画通过 `DynamicResource` 引用，支持 Light/Dark 热切换
- **ReducedMotion**：折叠/悬停过渡时长/缓动走令牌，`ThemeManager.MotionScale == 0` 时禁用动画

### 视觉概览

```
┌──────────────────────────────────────────────┐
│ ▲  Collapsible Card          [Extra 操作区]   │ ← PART_Header（下分隔线）
│ ├────────────────────────────────────────────┤   （箭头 + Header 内容 + Extra）
│ │                                            │
│ │  主体内容（Content）                        │ ← PART_Content
│ │  任意控件 / 文本 / 数据模板                  │
│ │                                            │
│ ├────────────────────────────────────────────┤
│ │  Footer 内容（上分隔线）                    │ ← PART_Footer
│ └────────────────────────────────────────────┘
│  圆角 Card.RadiusMD=8 · 背景 Card.Background ·
│  描边 Card.Border（IsBordered）· 阴影 Av.BoxShadows.Card
```

### 与 Border + Grid 裸写的差异

| 裸写（Border + Grid 手拼） | AvCard |
|----------------------------|--------|
| 每次手写三段 Grid 行定义 + Padding 反复调 | 声明式四区属性，一行一个区域 |
| 颜色/圆角/间距散落硬编码，主题切换靠全局改样式 | 全部走 `Av.Brush.Card.*` / `Av.Corner.Card.*` / `Av.Thickness.Card.*` 令牌，Light/Dark 自动切换 |
| 折叠交互需要自己写状态 + 动画 + 事件 | `IsCollapsible` + `IsCollapsed` 内建，含动画与 `Collapsed` / `Expanded` 事件 |
| 键盘可达、读屏语义需要手工处理 | 头部焦点环、`AutomationProperties`、折叠状态播报内建（§12） |
| 尺寸规格每次重新调 | `Size` 四档一键切换 |

### 与计划文档的差异说明

`组件开发后续计划.md` F1.1 目标描述为「`Header` / `Content` / `Footer` / `Extra`（右上角操作区）/ `IsCollapsible` / `IsBordered` / `Hoverable` / `Size`」。本文档按任务要求细化：

- **新增属性（仅增不减）**：`HeaderTemplate` / `FooterTemplate` / `ExtraTemplate`（各区域数据模板）、`IsCollapsed`（受控折叠状态，TwoWay 可绑定）
- **复用基类**：`Content` / `ContentTemplate` 直接继承 `ContentControl`，不重新声明（§2.1 说明）
- **新增事件**：`Collapsed` / `Expanded` 两个路由事件（§4）
- **Content 折叠语义**：折叠仅影响主体区域，Header / Footer 保持可见（§8）

---

## 2. 属性列表

### 2.1 AvCard 控件自有属性（StyledProperty，11 个）

| 属性名 | 类型 | 默认值 | 说明 | 联动 |
|--------|------|--------|------|------|
| `Header` | `object?` | `null` | 卡片头部内容。可为任意对象（字符串/控件/数据对象），非空时由 `PART_HeaderPresenter` 呈现 | `:has-header` / `:has-chrome` |
| `HeaderTemplate` | `IDataTemplate?` | `null` | 头部数据模板。`Header` 为数据对象时用于呈现；`null` 时按默认规则呈现 `Header` | — |
| `Footer` | `object?` | `null` | 卡片底部内容，位于上分隔线之下，可放操作按钮/说明文字 | `:has-footer` |
| `FooterTemplate` | `IDataTemplate?` | `null` | 底部数据模板 | — |
| `Extra` | `object?` | `null` | 右上角操作区内容（如「编辑/更多」按钮组）。**位于头部行最右侧，不属于折叠点击区**（§8.1） | `:has-extra` |
| `ExtraTemplate` | `IDataTemplate?` | `null` | 操作区数据模板 | — |
| `IsCollapsible` | `bool` | `false` | 头部是否可折叠。`true` 时显示折叠箭头、头部可点击/可聚焦（键盘 Enter/Space 切换）；`false` 时头部不聚焦、点击无效 | `:collapsible` / `:has-chrome`、头部焦点链（§9） |
| `IsCollapsed` | `bool` | `false` | 受控折叠状态。**仅在 `IsCollapsible = true` 时生效**（§8.2 边界）；值变化（任何来源）同步触发 `Collapsed` / `Expanded` 事件与 `:collapsed` 伪类 | `:collapsed`、`Collapsed` / `Expanded` 事件 |
| `IsBordered` | `bool` | `true` | 是否显示 1px 描边（`Av.Brush.Card.Border` + `Av.Thickness.Card.Border`）。仅影响描边，不影响背景与阴影 | `:bordered` / `:borderless` |
| `Hoverable` | `bool` | `false` | 是否开启悬停阴影抬升。`true` 时 `:pointerover` 状态下切换 `Av.BoxShadows.Card.Hover`（更高层级阴影） | `:hoverable` |
| `Size` | `CardSize` | `MD` | 尺寸档位：XS / SM / MD / LG，联动内边距、头部字号与圆角（§11 规格表） | `:size-*` 四档 |

> **属性声明规范**（F1.2 必须遵守，见 `组件开发后续计划.md` §2.3）：
> - 全部使用 `AvaloniaProperty.Register<AvCard, TValue>` 声明 `StyledProperty`；
> - 每个属性必须写 XML doc（用途 / 默认值 / 影响范围），与上表一一对应；
> - 控件本体 + 属性声明显式标注 `?`（Nullable enable 强制生效）。

### 2.2 继承自 ContentControl 的属性（复用，不重新声明）

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Content` | `object?` | `null` | 卡片主体内容。继承自 `ContentControl`，由模板内 `PART_ContentPresenter` 呈现（`TemplateBinding Content`）。双向绑定语义与原生 ContentControl 一致 |
| `ContentTemplate` | `IDataTemplate?` | `null` | 主体数据模板（继承）。`Content` 为数据对象时用于呈现 |
| `DataContext` / `HorizontalContentAlignment` / `VerticalContentAlignment` 等 | — | — | 均继承自基类，直接可用 |

> **基类选择理由**：卡片本质是「带头部/底部的容器」，`ContentControl` 天然提供 `Content` + `ContentTemplate` + `DataContext` 继承链，避免为 Card 重复声明这三个语义，同时仍可自定义 `ControlTemplate` 完成四区布局（§6）。`HorizontalContentAlignment` / `VerticalContentAlignment` 一并继承，供主体内容对齐。

### 2.3 主题默认设置（非属性，由主题样式注入）

| 项 | 值 | 说明 |
|----|-----|------|
| `Focusable` | `False` | 卡片整体不可聚焦；仅 `IsCollapsible = true` 时头部（`PART_Header`）可聚焦（§9） |
| `Background` | `Transparent` | 模板根不设背景，背景由 `PART_Root` 承担（`Av.Brush.Card.Background`） |

### 2.4 使用示例

```xml
<card:AvCard Header="订单概览"
             Footer="创建于 2026-08-12"
             Size="MD">
  <card:AvCard.Extra>
    <StackPanel Orientation="Horizontal" Spacing="8">
      <Button Content="编辑" />
      <Button Content="更多" />
    </StackPanel>
  </card:AvCard.Extra>
  <StackPanel Spacing="8">
    <TextBlock Text="订单号：#20260812001" />
    <TextBlock Text="金额：¥ 1,299.00" Foreground="{DynamicResource Av.Brush.Card.TextFg}" />
  </StackPanel>
</card:AvCard>
```

```xml
<!-- 可折叠 + 受控状态（MVVM）：IsCollapsed TwoWay 绑定，点击头部折叠/展开会回写 VM -->
<card:AvCard Header="可折叠卡片"
             IsCollapsible="True"
             IsCollapsed="{Binding PanelCollapsed}"
             Collapsed="OnCollapsed" Expanded="OnExpanded">
  <TextBlock Text="点击头部可折叠本区域" TextWrapping="Wrap" />
</card:AvCard>
```

---

## 3. 枚举类型

### 3.1 CardSize（`Av.Card.Enums`）

```csharp
/// <summary>
/// 卡片尺寸档位。
/// </summary>
public enum CardSize
{
    /// <summary>极小：内边距 8，头部字号 12，圆角 4</summary>
    XS,
    /// <summary>小：内边距 12，头部字号 14，圆角 6</summary>
    SM,
    /// <summary>中（默认）：内边距 16，头部字号 16，圆角 8</summary>
    MD,
    /// <summary>大：内边距 20，头部字号 18，圆角 12</summary>
    LG
}
```

> 尺寸具体值见 [§11 Size 规格](#11-size-规格)。实现时枚举文件放 `Av.Card/Enums/CardSize.cs`（`组件开发后续计划.md` §2.2：枚举放 `Enums/` 子目录）。

---

## 4. 路由事件

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `Collapsed` | Bubble | `RoutedEventArgs` | 卡片进入折叠态后触发（`IsCollapsed` 由 `false` → `true`，且 `IsCollapsible = true`） |
| `Expanded` | Bubble | `RoutedEventArgs` | 卡片进入展开态后触发（`IsCollapsed` 由 `true` → `false`） |

**触发语义（F1.2 必须遵守）**：

1. **同步触发**：事件随 `IsCollapsed` 属性值变化**同步**触发（`SetValue` 返回后、属性变更回调内 raise），与折叠动画是否完成无关——动画只是视觉呈现层，事件语义 = 状态已切换；
2. **来源无关**：用户点击头部、键盘 Enter/Space、代码赋值、TwoWay 绑定回写——任何来源导致 `IsCollapsed` 值变化均触发；
3. **值未变化不触发**：重复赋相同值（`IsCollapsed` 已是 `true` 再赋 `true`）不触发；
4. **非可折叠不触发**：`IsCollapsible = false` 时设置 `IsCollapsed` 不触发任何事件（且视觉不生效，见 §8.2 边界）；
5. **事件参数**：无额外数据，使用 `RoutedEventArgs`（需要判断目标卡片时用 `sender`）。

> 事件声明示例：`public static readonly RoutedEvent<RoutedEventArgs> CollapsedEvent = RoutedEvent.Register<AvCard, RoutedEventArgs>("Collapsed", RoutingStrategies.Bubble);`（与库内既有组件一致的注册方式）。

---

## 5. 主题资源令牌

> 本组件**不写 SemanticRule**。全部画刷由 `GenericComponentBrushRule` 按命名约定自动推导（`Av.Brush.Card.*` 前缀），F1.2 只需：① 模板 `DynamicResource` 引用；② `Themes/tokens/card.toml` 声明 + `keys.toml` include。推导依据见 `Document/主题系统-通用组件规则.md` §3 映射推导表，下表「推导」列标注命中的规则分支。

### 5.1 画刷令牌（Av.Brush.Card.*，10 个）

| 令牌键 | 推导依据（命中分支） | Light 默认 | Dark 默认 | 用途 |
|--------|----------------------|-----------|----------|------|
| `Card.Background` | 含 `Background` → 中性容器背景 | `#FFFFFF`（`palette:Neutral:0`） | `palette:Neutral:800` | 卡片基底底色 |
| `Card.Border` | 含 `Border` → 中性边框 | `palette:Neutral:300` | `palette:Neutral:600` | 卡片 1px 描边（`IsBordered`） |
| `Card.Header.Border` | 含 `Border` → 中性边框 | `palette:Neutral:300` | `palette:Neutral:600` | 头部下分隔线 |
| `Card.Footer.Border` | 含 `Border` → 中性边框 | `palette:Neutral:300` | `palette:Neutral:600` | 底部上分隔线 |
| `Card.Foreground` | 含 `Foreground` → 主要文字 | `palette:Neutral:900` | `palette:Neutral:50` | 卡片内主要文字（头部标题/正文默认） |
| `Card.TextFg` | 含 `TextFg` → 次要文字 | `palette:Neutral:600` | `palette:Neutral:300` | 次要文字（Footer 说明、元信息） |
| `Card.Description` | 含 `Description` → 说明文字 | `palette:Neutral:500` | `palette:Neutral:400` | 说明性文字（正文摘要等） |
| `Card.Shadow` | 含 `Shadow` → 固定半透明黑 | `#1A000000` | `#1A000000` | 阴影色（供 `Av.BoxShadows.Card.*` 与自定义阴影使用） |
| `Card.FocusRing` | 含 `Focus` → 主色半透明 | `palette:Primary:500`（α 0.5） | `palette:Primary:400`（α 0.5） | 可折叠头部的键盘焦点环 |
| `Card.CollapseIcon` | 含 `Icon` → 中性图标 | `palette:Neutral:300` | `palette:Neutral:600` | 折叠箭头（chevron）描边色 |

> **命名避坑（F1.2 必须遵守）**：通用规则按**片段**匹配推导，键名改动会导致推导结果错误：
> - 分隔线必须用 `.Border` 段（→ 中性边框 300/600）；**切勿**用 `.Track` / `.Bg` 段（→ 中性基底 200/700，过浅）或 `.Fill` 段（→ 主色，错误）；
> - 头部标题文字复用 `Card.Foreground`（主要文字语义），**无需**单独 `Header.Foreground` 键；
> - 焦点环必须含 `Focus` 段（→ 主色半透明）；折叠箭头必须含 `Icon` 段（→ 中性图标），**切勿**命名为 `Card.Arrow` / `Card.Chevron`（无规则命中 → 默认兜底 300/400，语义不符）。
> - 验证方式：Debug 运行 Design 工程，`ThemeKeyAuditor` 会在启动时审计「模板引用 vs toml 声明」一致性；再人工切换 Light/Dark 目检各状态颜色。

### 5.2 尺寸令牌（Av.Double.Card.*，6 个）

| 令牌键 | 默认值 | 说明 |
|--------|--------|------|
| `Av.Double.Card.Header.FontSizeXS` | 12 | 头部字号（XS） |
| `Av.Double.Card.Header.FontSizeSM` | 14 | 头部字号（SM） |
| `Av.Double.Card.Header.FontSizeMD` | 16 | 头部字号（MD，默认） |
| `Av.Double.Card.Header.FontSizeLG` | 18 | 头部字号（LG） |
| `Av.Double.Card.Header.MinHeight` | 44 | 可折叠头部最小高度（`IsCollapsible = true` 时生效，保证点击/触摸目标 ≥ 44px，WCAG 2.5.8） |
| `Av.Double.Card.CollapseIconSize` | 16 | 折叠箭头宽高 |

### 5.3 厚度令牌（Av.Thickness.Card.*，5 个）

| 令牌键 | 默认值 | 说明 |
|--------|--------|------|
| `Av.Thickness.Card.Padding.XS` | `8` | 卡片内边距（XS，四区共用） |
| `Av.Thickness.Card.Padding.SM` | `12` | 卡片内边距（SM） |
| `Av.Thickness.Card.Padding.MD` | `16` | 卡片内边距（MD，默认） |
| `Av.Thickness.Card.Padding.LG` | `20` | 卡片内边距（LG） |
| `Av.Thickness.Card.Border` | `1` | 卡片描边厚度（`IsBordered`） |

> 内边距同时作用于头部/主体/底部三个区域的内部留白（各区域 `Padding` = `Av.Thickness.Card.Padding.*`，由 `:size-*` 选择器统一设置）。

### 5.4 圆角令牌（Av.Corner.Card.*，4 个）

| 令牌键 | 默认值 | 说明 |
|--------|--------|------|
| `Av.Corner.Card.RadiusXS` | 4 | 卡片圆角（XS） |
| `Av.Corner.Card.RadiusSM` | 6 | 卡片圆角（SM） |
| `Av.Corner.Card.RadiusMD` | 8 | 卡片圆角（MD，默认） |
| `Av.Corner.Card.RadiusLG` | 12 | 卡片圆角（LG） |

### 5.5 动画令牌（时长 / 缓动，4 个）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Duration.Card.Collapse` | Duration | `0:0:0.200` | 折叠/展开过渡时长（高度 + 内边距） |
| `Av.Easing.Card.Collapse` | Easing | `CubicOut` | 折叠/展开缓动 |
| `Av.Duration.Card.Hover` | Duration | `0:0:0.150` | 悬停阴影抬升过渡时长 |
| `Av.Easing.Card.Hover` | Easing | `CubicOut` | 悬停阴影抬升缓动 |

### 5.6 阴影令牌（Av.BoxShadows.Card.*，2 个）

| 令牌键 | 默认值 | 说明 |
|--------|--------|------|
| `Av.BoxShadows.Card` | `0 2 8 0 #1A000000` | 卡片基础阴影（`BoxShadow`，offsetY 2 / blur 8） |
| `Av.BoxShadows.Card.Hover` | `0 6 16 0 #1A000000` | 悬停抬升阴影（`:hoverable:pointerover` 时切换，offsetY 6 / blur 16） |

> **实现说明（F1.2）**：阴影采用库内既有模式（Dialog / Toast / Drawer / Button 一致）——模板根 `PART_Root`（Border）直接使用 `BoxShadow="{DynamicResource Av.BoxShadows.Card}"`；`:hoverable:pointerover` 选择器切换为 `.Hover`。悬停阴影**颜色不变**（同 `#1A000000`，与 `Card.Shadow` 画刷一致），仅抬升量与模糊半径变化——这是「阴影用 BoxShadow 令牌、不经过画刷推导规则」的原因：通用规则对 `Shadow` 段固定返回 `#1A000000`，无法推导"悬停加深"，故悬停差异由 BoxShadow 数值层表达（**无需具体 Rule**）。若目标 Avalonia 版本对 `BoxShadow` 不支持平滑过渡，则阴影瞬时切换，并辅以 `PART_Root` 的 `TranslateY` 抬升过渡兜底（时长 `Av.Duration.Card.Hover`）。

### 5.7 令牌汇总（31 个）

| 分组 | 数量 | 键前缀 |
|------|------|--------|
| 画刷 | 10 | `Av.Brush.Card.*` |
| 尺寸 | 6 | `Av.Double.Card.*` |
| 厚度 | 5 | `Av.Thickness.Card.*` |
| 圆角 | 4 | `Av.Corner.Card.*` |
| 时长 | 2 | `Av.Duration.Card.*` |
| 缓动 | 2 | `Av.Easing.Card.*` |
| 阴影 | 2 | `Av.BoxShadows.Card.*` |

---

## 6. 模板结构

### 6.1 布局示意

```
AvCard (ContentControl)                        ← Focusable=False（主题默认）
└── PART_Root (Border)                         ← 圆角/背景/描边/阴影：
    │                                            Background=Av.Brush.Card.Background
    │                                            BorderBrush=Av.Brush.Card.Border, BorderThickness=Av.Thickness.Card.Border
    │                                            CornerRadius=Av.Corner.Card.RadiusMD（:size-* 覆盖）
    │                                            BoxShadow=Av.BoxShadows.Card（:hoverable:pointerover → .Hover）
    │                                            ClipToBounds=True（折叠动画裁切）
    └── Grid (RowDefinitions: Auto, *, Auto)
        ├── PART_Header (Border)               ← Row 0；头部行
        │   │                                    IsVisible = :has-chrome（Header/Extra/IsCollapsible 任一成立）
        │   │                                    BorderThickness=0,0,0,1；BorderBrush=Av.Brush.Card.Header.Border
        │   │                                    Padding=Av.Thickness.Card.Padding.*（:size-*）
        │   │                                    MinHeight=Av.Double.Card.Header.MinHeight（仅 :collapsible 生效）
        │   │                                    Focusable=IsCollapsible（代码维护）；IsTabStop 同
        │   └── Grid (ColumnDefinitions: Auto, *, Auto)
        │       ├── PART_CollapseIcon (Path)   ← Col 0；chevron「▾」；IsVisible = :collapsible
        │       │                                Stroke=Av.Brush.Card.CollapseIcon, StrokeThickness=2
        │       │                                W/H=Av.Double.Card.CollapseIconSize
        │       │                                Data=CardCollapseIconGeometry（展开态 ▾）；:collapsed 时代码切换
        │       │                                  CardCollapseIconCollapsedGeometry（▴）——两几何居中、AABB 相同，
        │       │                                  无控件 RenderTransform，状态切换零偏移（NavMenu 同款折叠方案）
        │       ├── PART_HeaderPresenter (ContentPresenter)  ← Col 1；Content=Header, ContentTemplate=HeaderTemplate
        │       │                                FontSize=Av.Double.Card.Header.FontSizeMD（:size-* 覆盖）
        │       │                                FontWeight=SemiBold；Foreground=Av.Brush.Card.Foreground
        │       │                                VerticalAlignment=Center
        │       └── PART_Extra (ContentPresenter)             ← Col 2；Content=Extra, ContentTemplate=ExtraTemplate
        │                                                IsVisible = :has-extra；VerticalAlignment=Center
        ├── PART_FocusRing (Border)            ← 头部焦点环；默认 IsVisible=False
        │                                         （:collapsible:focus-visible → IsVisible=True，
        │                                           BorderBrush=Av.Brush.Card.FocusRing, BorderThickness=2）
        │                                         Grid.Row=0，与 PART_Header 同格叠加（Margin 为负内缩，不遮内容）
        ├── PART_Content (Border)              ← Row 1；主体容器（折叠动画对象，§8.3）
        │   │                                    Padding=Av.Thickness.Card.Padding.*（:size-*）
        │   │                                    Height=Auto（折叠时动画至 0，见 §8.3）
        │   └── PART_ContentPresenter (ContentPresenter)  ← Content=Content, ContentTemplate=ContentTemplate
        │                                             HorizontalContentAlignment / VerticalContentAlignment
        └── PART_Footer (Border)               ← Row 2；IsVisible = :has-footer
            │                                    BorderThickness=0,1,0,0；BorderBrush=Av.Brush.Card.Footer.Border
            │                                    Padding=Av.Thickness.Card.Padding.*（:size-*）
            └── PART_FooterPresenter (ContentPresenter)  ← Content=Footer, ContentTemplate=FooterTemplate
                                                       Foreground=Av.Brush.Card.TextFg（默认次要文字语义）
```

### 6.2 模板 PART 一览（10 个）

| PART 名 | 类型 | 作用 |
|---------|------|------|
| `PART_Root` | `Border` | 模板根：圆角 / 背景 / 描边 / 阴影 / 裁切 |
| `PART_Header` | `Border` | 头部行容器（下分隔线、可聚焦/点击） |
| `PART_CollapseIcon` | `Path` | 折叠箭头（`:collapsible` 显示；展开/折叠切换 Data ▾/▴，零偏移） |
| `PART_HeaderPresenter` | `ContentPresenter` | 头部内容（`Header` / `HeaderTemplate`） |
| `PART_Extra` | `ContentPresenter` | 右上角操作区（`Extra` / `ExtraTemplate`） |
| `PART_FocusRing` | `Border` | 头部键盘焦点环（`:collapsible:focus-visible`） |
| `PART_Content` | `Border` | 主体容器（折叠高度动画目标） |
| `PART_ContentPresenter` | `ContentPresenter` | 主体内容（`Content` / `ContentTemplate`） |
| `PART_Footer` | `Border` | 底部容器（上分隔线） |
| `PART_FooterPresenter` | `ContentPresenter` | 底部内容（`Footer` / `FooterTemplate`） |

### 6.3 PART 常量定义

```csharp
public static class CardParts
{
    public const string Root = "PART_Root";
    public const string Header = "PART_Header";
    public const string CollapseIcon = "PART_CollapseIcon";
    public const string HeaderPresenter = "PART_HeaderPresenter";
    public const string Extra = "PART_Extra";
    public const string FocusRing = "PART_FocusRing";
    public const string Content = "PART_Content";
    public const string ContentPresenter = "PART_ContentPresenter";
    public const string Footer = "PART_Footer";
    public const string FooterPresenter = "PART_FooterPresenter";
}
```

### 6.4 代码引用（F1.2 实现要点）

1. `OnApplyTemplate` 中查找 `PART_Header`（挂点击/键盘处理器、维护 `Focusable`）、`PART_Content`（折叠动画测量对象）、`PART_ContentPresenter`（折叠完成后读屏隐藏，§8.3）；
2. 其余 PART 的可见性与视觉属性一律由 `Card.States.axaml` 的模板选择器（`/template/`）按伪类覆盖，**不在代码中硬编码颜色/尺寸**；
3. 区域可见性映射：
   - `PART_Header.IsVisible` ← `:has-chrome`（`Header != null || Extra != null || IsCollapsible`）
   - `PART_HeaderPresenter.IsVisible` ← `:has-header`（`Header != null`）
   - `PART_Extra.IsVisible` ← `:has-extra`
   - `PART_Footer.IsVisible` ← `:has-footer`
   - `PART_CollapseIcon.IsVisible` ← `:collapsible`
4. 无模板（`OnApplyTemplate` 未命中 PART）时所有逻辑静默降级：属性/事件照常工作，仅视觉/动画不生效（保证无头测试可运行）。

---

## 7. 伪类映射

> 全部伪类使用**冒号前缀**（与 XAML 选择器语法一致），由代码 `UpdatePseudoClasses()` 维护（构造 + 相关属性变化时刷新）。

### 7.1 伪类清单（13 个）

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:size-xs` | `Size == XS` | 内边距 8 / 头部字号 12 / 圆角 4 |
| `:size-sm` | `Size == SM` | 内边距 12 / 头部字号 14 / 圆角 6 |
| `:size-md` | `Size == MD` | 内边距 16 / 头部字号 16 / 圆角 8 |
| `:size-lg` | `Size == LG` | 内边距 20 / 头部字号 18 / 圆角 12 |
| `:bordered` | `IsBordered == true` | `PART_Root` 显示 1px 描边 |
| `:borderless` | `IsBordered == false` | `PART_Root` 隐藏描边（BorderBrush=Transparent 或厚度 0） |
| `:hoverable` | `Hoverable == true` | 与 `:pointerover` 组合启用悬停阴影抬升（`Av.BoxShadows.Card.Hover`） |
| `:collapsible` | `IsCollapsible == true` | 显示折叠箭头、头部可聚焦/可点击 |
| `:collapsed` | `IsCollapsible && IsCollapsed` | 主体折叠（高度 0）、箭头切换为 ▴（Data 切换，与展开态同框零偏移） |
| `:has-header` | `Header != null` | 显示头部内容区 |
| `:has-extra` | `Extra != null` | 显示右上角操作区 |
| `:has-footer` | `Footer != null` | 显示底部区 |
| `:has-chrome` | `Header != null \|\| Extra != null \|\| IsCollapsible` | 显示头部行（含下分隔线） |

> 说明：
> - `:collapsed` 定义要求 `IsCollapsible && IsCollapsed` **同时成立**——`IsCollapsible = false` 时即使 `IsCollapsed = true` 也不折叠（§8.2 边界）；
> - `:pointerover` / `:focus-visible` 为框架内置伪类；悬停抬升只在 `:hoverable:pointerover` 组合下生效（`AvCard:hoverable:pointerover /template/ Border#PART_Root`）；
> - `:has-chrome` 与 `:has-header` 区分：前者决定头部行**整体**显隐（含仅剩箭头/仅剩 Extra 的场景），后者只决定头部内容区显隐。

### 7.2 伪类刷新时机

`UpdatePseudoClasses()` 在构造函数及以下属性变化时调用：`Size` / `IsBordered` / `Hoverable` / `IsCollapsible` / `IsCollapsed` / `Header` / `Extra` / `Footer`。

---

## 8. 折叠交互

> **本章为 F1.2 的直接实现依据**：点击区域、事件时序、动画与边界必须与本节一致。

### 8.1 点击区域

- 折叠点击区 = **「折叠箭头 + 头部内容」组合区域**（`PART_Header` 内 Grid 的 Col 0 + Col 1），即 `PART_CollapseIcon` + `PART_HeaderPresenter` 所在区域；
- **`PART_Extra`（Col 2）不属于点击区**：操作区可自由放置按钮等交互控件，点击不会误触折叠；
- `Extra == null` 时点击区横向延伸覆盖整行（Col 2 为空，点击区自然铺满）；
- 点击区仅当 `IsCollapsible = true` 时响应；`false` 时点击无任何效果（§8.2 边界）；
- 实现建议：点击处理器挂载在包裹 Col 0 + Col 1 的组合容器上（一个 `Border`/`Grid`，`Background="Transparent"` 以扩大命中区域），比挂在 `PART_Header` 根再判断命中来源更简单可靠。

### 8.2 边界语义（IsCollapsible / IsCollapsed 正交性）

| 场景 | 行为 |
|------|------|
| `IsCollapsible = true`，点击头部 | `IsCollapsed = !IsCollapsed`，触发对应事件（§4） |
| `IsCollapsible = true`，键盘 Enter/Space | 同点击（§9） |
| `IsCollapsible = false`，点击头部 | 无任何效果：`IsCollapsed` 不变、事件不触发 |
| `IsCollapsible = false`，`IsCollapsed = true`（代码/绑定） | 视觉不生效（`:collapsed` 不激活、Content 不折叠）、事件不触发；`IsCollapsed` 值保留（受控语义，不做隐式回写） |
| `IsCollapsible` true→false（已折叠状态下） | Content 立即恢复可见（`:collapsed` 取消），`IsCollapsed` 值保留 |
| 重复赋值相同值 | 值未变化 → 不触发事件、不重复动画 |

### 8.3 折叠动画

| 项 | 约定 |
|----|------|
| 动画对象 | `PART_Content`（Border）：`Height`（测量高度 → 0 / 0 → 测量高度）+ `Padding`（`Av.Thickness.Card.Padding.*` → 0，双向）双属性过渡 |
| 时长 / 缓动 | `Av.Duration.Card.Collapse` / `Av.Easing.Card.Collapse` |
| 裁切 | `PART_Root` 设 `ClipToBounds = true`，防止动画期间内容溢出圆角区域 |
| 测量 | 展开动画前先将 `PART_Content.Height` 置 `Auto` 并 `InvalidateMeasure`，取 `DesiredSize.Height` 作为动画目标高度；折叠动画取当前 `Bounds.Height` |
| ReducedMotion | `ThemeManager.MotionScale == 0` 时跳过动画，瞬时切换（高度/内边距直接赋值） |
| 读屏隐藏 | 折叠动画**结束后**（或瞬时切换时同步）将 `PART_ContentPresenter.IsVisible` 置 `false`，展开动画开始前恢复——保证折叠后读屏软件不朗读已折叠内容（§12） |

> 实现方式二选一：模板内 `<Transitions>`（Height + Padding 两条 `DoubleTransition` / `ThicknessTransition`，AnimateOut 语义）或代码 `Animation`。**禁止硬编码 `Duration="0:0:0.2"`**（`组件开发后续计划.md` §3.4）。

### 8.4 事件时序（一图流）

```
用户点击头部（IsCollapsible=true）
   │  IsCollapsed = !IsCollapsed
   ▼
IsCollapsed 属性变更回调（值确实变化）
   ├─▶ 更新 :collapsed 伪类（同步）
   ├─▶ raise Collapsed / Expanded（同步，§4）
   └─▶ 启动视觉动画（异步，§8.3；MotionScale=0 时瞬时）
          └─▶ 动画结束 → PART_ContentPresenter.IsVisible 按需隐藏
```

---

## 9. 键盘交互与焦点链

| 按键 | 行为 |
|------|------|
| `Tab` / `Shift+Tab` | 焦点移动到卡片头部（`IsCollapsible = true` 时）。`false` 时头部不可聚焦，卡片整体跳过 Tab 链 |
| `Enter` / `Space` | 头部获得焦点时切换折叠（等价鼠标点击，走 §8.4 事件时序） |

焦点链规则：

1. `PART_Header.Focusable = PART_Header.IsTabStop = IsCollapsible`（代码在属性变化时维护；默认 `false`）；
2. 焦点视觉：`:collapsible:focus-visible` → `PART_FocusRing` 显示（2px `Av.Brush.Card.FocusRing` 边框），不依赖颜色单通道（§12）；
3. 头部获得焦点后 Enter/Space 折叠，焦点**停留在头部**（不随折叠转移）；
4. 无焦点陷阱：卡片是页面内容的一部分，焦点可自然移入/移出；折叠/展开不强制抢焦点；
5. 卡片其余区域（Content / Footer / Extra）不参与本组件焦点管理——Extra 内的按钮等控件走自身焦点链（这正是 Extra 不属于点击区的理由）。

---

## 10. 主题 token（card.toml 目标结构）

### 10.1 card.toml 完整目标 TOML

```toml
# Themes/tokens/card.toml
# Card scoped visual states (Av.Brush.Card.* / Av.Double.Card.* / Av.Thickness.Card.* / Av.Corner.Card.* / Av.Duration.Card.* / Av.Easing.Card.* / Av.BoxShadows.Card.*)

# ---- 画刷（10 个） ----
[[tokens]]
name = "Card"
scoped = true
states = [
  # 卡片基底与描边
  "Background",
  "Border",
  # 头部 / 底部 分隔线
  "Header.Border",
  "Footer.Border",
  # 文字
  "Foreground",
  "TextFg",
  "Description",
  # 阴影 / 焦点环 / 折叠箭头
  "Shadow",
  "FocusRing",
  "CollapseIcon"
]

# ---- 尺寸（6 个 double） ----
[[tokens]]
name = "Double"
kind = "double"
values = [
  "Card.Header.FontSizeXS=12",
  "Card.Header.FontSizeSM=14",
  "Card.Header.FontSizeMD=16",
  "Card.Header.FontSizeLG=18",
  "Card.Header.MinHeight=44",
  "Card.CollapseIconSize=16"
]

# ---- 厚度（5 个 thickness） ----
[[tokens]]
name = "Thickness"
kind = "thickness"
values = [
  "Card.Padding.XS=8",
  "Card.Padding.SM=12",
  "Card.Padding.MD=16",
  "Card.Padding.LG=20",
  "Card.Border=1"
]

# ---- 圆角（4 个 radius） ----
[[tokens]]
name = "Corner"
kind = "radius"
values = [
  "Card.RadiusXS=4",
  "Card.RadiusSM=6",
  "Card.RadiusMD=8",
  "Card.RadiusLG=12"
]

# ---- 动画时长（2 个 duration） ----
[[tokens]]
name = "Duration"
kind = "duration"
values = [
  "Card.Collapse=0:0:0.200",
  "Card.Hover=0:0:0.150"
]

# ---- 动画缓动（2 个 easing） ----
[[tokens]]
name = "Easing"
kind = "easing"
values = [
  "Card.Collapse=CubicOut",
  "Card.Hover=CubicOut"
]

# ---- 阴影（2 个 boxshadow） ----
[[tokens]]
name = "BoxShadows"
kind = "boxshadow"
values = [
  "Card=0 2 8 0 #1A000000",
  "Card.Hover=0 6 16 0 #1A000000"
]
```

### 10.2 keys.toml 接入

在 `Themes/keys.toml` 的 include 区追加（建议插在 `#include "tokens/progress.toml"` 之后，与 `steps.toml` 相邻，保持与现有顺序一致的风格）：

```toml
#include "tokens/card.toml"
```

### 10.3 主题文件分层（F1.2）

| 文件 | 内容 |
|------|------|
| `Themes/Card.Template.axaml` | `AvCard` 的 ControlTemplate（§6 结构，全部 `DynamicResource` 引用） |
| `Themes/Card.States.axaml` | §7 全部 13 个伪类选择器（`/template/` 引用 PART 覆盖属性；`:hoverable:pointerover` 阴影切换 + `:collapsible:focus-visible` 焦点环；箭头两态 Data 由代码切换，见 §6.1/§8.1） |
| `Themes/Card.Base.axaml` | 整合入口（引用 Template + States） |
| `Themes/Generic.axaml` | `avares://Av.Card/Themes/Card.Base.axaml` 引用（Avalonia 12 绝对 URI） |

> 分层与 Av.Steps 一致（4 文件）；如需「无 Av.Theme 时的回退值」，可额外提供 `Card.Resources.axaml`（参照 Dialog/Toast 的 `*.Resources.axaml` 模式），非必须。

### 10.4 动画接入

- 折叠/展开：`PART_Content` 的 Height + Padding 过渡（§8.3），时长/缓动取 `Av.Duration.Card.Collapse` / `Av.Easing.Card.Collapse`；
- 悬停抬升：`:hoverable:pointerover` 切换 `BoxShadow`，过渡取 `Av.Duration.Card.Hover` / `Av.Easing.Card.Hover`；
- `ReducedMotion`：`ThemeManager.MotionScale == 0` 时禁用过渡（框架统一处理，模板不得写死 `Duration`）。

---

## 11. Size 规格

| Size | 内边距（`Av.Thickness.Card.Padding.*`） | 头部字号（`Av.Double.Card.Header.FontSize*`） | 圆角（`Av.Corner.Card.Radius*`） |
|------|------|------|------|
| XS | 8 | 12 | 4 |
| SM | 12 | 14 | 6 |
| MD（默认） | 16 | 16 | 8 |
| LG | 20 | 18 | 12 |

实现要点：

1. 内边距由 `Card.States.axaml` 中 `:size-*` 选择器**同时**设置 `PART_Header` / `PART_Content` / `PART_Footer` 三个区域的 `Padding`（`<Style Selector="local:AvCard:size-xs /template/ Border#PART_Content"><Setter Property="Padding" .../></Style>` 等，逐一覆盖）；
2. 头部字号由 `:size-*` 选择器覆盖 `PART_HeaderPresenter.FontSize`；`PART_ContentPresenter` / `PART_FooterPresenter` 继承应用默认字号（14），不随 Size 变化；
3. 圆角由 `:size-*` 选择器覆盖 `PART_Root.CornerRadius`；
4. 折叠箭头尺寸（`Av.Double.Card.CollapseIconSize`）与头部最小高度（`Av.Double.Card.Header.MinHeight`，仅 `:collapsible`）不随 Size 变化。

---

## 12. 无障碍（Accessibility）

1. **语义角色**：`AvCard` 设置 `AutomationProperties.AutomationId = "Card"`、`Role = "group"`；`PART_Header` 设 `Role = "group"`、`AutomationProperties.Name = Header 文本（如可解析）`；`PART_Content` / `PART_Footer` 同理按内容承载
2. **折叠状态播报**：`IsCollapsible = true` 时，头部设置 `AutomationProperties.HelpText` 或扩展值（如「已折叠，按 Enter 展开」/「已展开，按 Enter 折叠」）随 `:collapsed` 状态刷新；实现 `ExpandCollapsePattern` 自动化模式（Avalonia 11+ 支持）以符合标准读屏协议，若目标版本不支持则退化为 HelpText 播报
3. **键盘可达**：`IsCollapsible = true` 时头部 Tab 可达、Enter/Space 可触发（§9）；禁用折叠时头部不聚焦
4. **不依赖颜色单通道**：折叠状态由三重信息传达——（a）箭头方向（▾ ⇄ ▴ 两态 Data 切换，形状变化且与展开态同框零偏移）；（b）内容区域结构显隐（折叠动画结束后 `PART_ContentPresenter.IsVisible = false`，读屏不再朗读）；（c）自动化状态播报。颜色不承担状态信息
5. **焦点视觉**：`:collapsible:focus-visible` 显示 2px 主色焦点环（`Av.Brush.Card.FocusRing`），非仅颜色变化
6. **对比度**：文字令牌全部来自中性调色板（`Foreground` 900/50、`TextFg` 600/300、`Description` 500/400），由 `Av.Theme.Contrast.DefaultContrastAdjuster` 保证 WCAG AA；分隔线/描边为辅助视觉（非信息通道）
7. **点击目标尺寸**：`:collapsible` 时头部 `MinHeight = 44px`（`Av.Double.Card.Header.MinHeight`），满足 WCAG 2.5.8（最小目标尺寸）
8. **ReducedMotion**：折叠/悬停过渡随 `MotionScale == 0` 禁用（§8.3）

---

## 13. 与 Ant Design / Element Plus Card 对比

| 特性 | Ant Design Card（Web） | Element Plus Card（Vue） | **AvCard（v1）** |
|------|------------------------|--------------------------|-------------------|
| 分区 | `title` / 默认 slot / `extra` | `header` slot / 默认 slot / `footer` slot | `Header` / `Content`（基类）/ `Footer` / `Extra` |
| 数据模板 | slot | slot | 每区 `*Template`（`IDataTemplate`） |
| 边框 | `bordered`（默认 true） | 默认无边框（`shadow="always"` 配置） | `IsBordered`（默认 true） |
| 悬停 | `hoverable`（仅阴影加深） | `shadow` 切换 | `Hoverable`（阴影层级切换 + 过渡） |
| 尺寸 | `size="small"`（两档） | 无 | `Size` XS/SM/MD/LG 四档 |
| 折叠 | 无内建（需自行组合 Collapse） | 无内建 | `IsCollapsible` + `IsCollapsed` + `Collapsed`/`Expanded` 事件 |
| 阴影 | `#1677ff` 系 / 默认弱阴影 | `always`/`hover`/`never` | `Av.BoxShadows.Card` / `.Hover` 两档（主题令牌化） |
| 圆角 | 8px | 4px | 令牌化，随 Size 4/6/8/12 |
| 键盘 | 无内建 | 无内建 | 头部 Tab + Enter/Space 折叠 |
| 受控 | — | — | `IsCollapsed` TwoWay 绑定（受控折叠） |

**差异设计说明**：

1. **折叠是本组件独有**：Ant/Element 卡片均无内建折叠，本组件提供 `IsCollapsible` 开关（默认关，保持与生态一致；开即得可折叠体验），折叠仅作用于主体区域（§8）；
2. **四档尺寸**：Ant 仅 small/默认两档，本组件 XS/SM/MD/LG 四档（内边距/字号/圆角三联动），适配更细的栅格密度需求；
3. **分区语义一致**：Ant 的 `title` / `extra` 分别对应 `Header` / `Extra`；Element 的 `footer` slot 对应 `Footer`——迁移时字段直接平移。

---

## 14. 单元测试矩阵

> F1.2 建立 `Av.Card.Tests` 项目（参照 `Av.Button.Tests` / `Av.Steps` 规划），以下 ≥12 用例为验收基线。

| # | 用例 | 预期 |
|---|------|------|
| 1 | 属性默认值 | `Header=null` / `HeaderTemplate=null` / `Footer=null` / `FooterTemplate=null` / `Extra=null` / `ExtraTemplate=null` / `IsCollapsible=false` / `IsCollapsed=false` / `IsBordered=true` / `Hoverable=false` / `Size=MD` |
| 2 | Content 继承基类 | `Content=null` 默认；设置 `Content` 对象后 `ContentControl.Content` 同步（基类行为不破坏） |
| 3 | Header/Footer/Extra 渲染 | 模板应用后（`OnApplyTemplate`）：`PART_HeaderPresenter` / `PART_FooterPresenter` / `PART_Extra` 的 `Content` 与对应属性同步（TemplateBinding 生效） |
| 4 | Size 伪类 | `XS/SM/MD/LG` → 对应 `:size-*` 唯一生效（`PseudoClasses` 断言） |
| 5 | IsBordered 伪类 | `true/false` → `:bordered` / `:borderless` 互斥唯一生效 |
| 6 | Hoverable 伪类 | `Hoverable` 切换 → `:hoverable` 唯一生效；`Hoverable=false` 时无 `:hoverable` |
| 7 | IsCollapsible 伪类 + 焦点 | `IsCollapsible=true` → `:collapsible` 生效、`PART_Header.Focusable == true`；`false` → 反向 |
| 8 | 折叠事件（代码赋值） | `IsCollapsible=true`，`IsCollapsed=true` → `Collapsed` 触发一次且 `:collapsed` 生效；再置 `false` → `Expanded` 触发一次 |
| 9 | 点击头部折叠 | `IsCollapsible=true`，模拟点击头部 → `IsCollapsed` 翻转 + 对应事件触发 |
| 10 | 非可折叠点击 | `IsCollapsible=false`，点击头部 → `IsCollapsed` 不变、无事件 |
| 11 | 非可折叠视觉不生效 | `IsCollapsible=false`，`IsCollapsed=true` → `:collapsed` 不生效（Content 不折叠）、无事件 |
| 12 | 键盘折叠 | `IsCollapsible=true`，头部聚焦 + Enter → 折叠；再 Enter → 展开（Space 同） |
| 13 | 事件同步性与来源无关 | 直接 `SetValue(IsCollapsedProperty, true)`（非点击）→ 事件同步触发（值确认变化后 raise） |
| 14 | 受控绑定 | `IsCollapsed` TwoWay 绑定 VM 属性，点击头部 → VM 值同步翻转（`true → false → true`） |
| 15 | 重复赋值不触发 | `IsCollapsed` 已为 `true` 再赋 `true` → 不触发 `Collapsed` |
| 16 | Content 读屏隐藏 | 折叠动画结束后 `PART_ContentPresenter.IsVisible == false`；展开后恢复（无模板时跳过，仅断言伪类） |
| 17 | 主题令牌完整性 | Debug 启动 `ThemeKeyAuditor`：10 画刷键无「缺失/未解析」报告；`Av.BoxShadows.Card` / `.Hover` 可解析 |

> 用例 1-2、4-15 为纯逻辑/行为测试（无模板亦可断言属性/伪类/事件）；用例 3、16-17 需模板已应用（`OnApplyTemplate` 后断言 PART）。

---

## 15. Demo 区规划

Demo 位于 `Gallery/Views/CardDemo/`（`CardDemoView.axaml` + `CardDemoViewModel.cs`），注册 `Routes.CardDemo` + `RouteRegistry` 工厂 + `AppShellView.axaml` 侧边栏「Card 卡片」入口，`Gallery/AvGallery.csproj` 引用 `Av.Card`，`App.axaml` 引入 `avares://Av.Card/Themes/Generic.axaml`。

**共 10 区**（100% 覆盖全部公开属性）：

| 区 | 标题 | 覆盖内容 |
|----|------|----------|
| 1 | 基础卡片 | `Header` + `Content` + `Footer` 三区齐备；Header 含标题文本、Footer 含「创建于…」次要文字（演示 `Card.TextFg`） |
| 2 | Size 四档 | XS / SM / MD / LG 并排，观察内边距/头部字号/圆角差异（`Size` 全覆盖） |
| 3 | 边框与悬停 | `IsBordered=true/false` × `Hoverable=true/false` 对照矩阵（4 卡片），悬停观察阴影抬升 |
| 4 | 可折叠（非受控） | `IsCollapsible=true`，点击头部折叠/展开，`Collapsed` / `Expanded` 事件日志面板实时追加 |
| 5 | 受控折叠 | `IsCollapsed` TwoWay 绑定 VM + 外部「折叠/展开」按钮与卡片头部双驱动，验证状态同步 |
| 6 | Extra 操作区 | `Extra` 放置「编辑 / 更多」按钮组，点击按钮**不触发**折叠（验证 §8.1 点击区隔离） |
| 7 | 模板定制 | `HeaderTemplate` / `ContentTemplate` / `FooterTemplate` 用数据对象（如 `OrderSummary`）呈现 |
| 8 | 网格卡片布局 | `WrapPanel` / `ItemsControl` 多卡片栅格，Content 内含表单（`Av.FormItem` 集成）、列表、统计数字等任意控件 |
| 9 | 键盘与无障碍 | `IsCollapsible=true` 卡片 + Tab 聚焦头部 + Enter 折叠演示；展示焦点环与箭头两态切换（▾/▴ 同框零偏移） |
| 10 | 空状态与组合场景 | 卡片 + `Av.Empty`（空内容）、卡片 + `Av.Skeleton`（加载中）、无 Header 仅 Extra 的极简卡片（验证 `:has-chrome`） |

> 全部 10 区覆盖 11 个自有属性 + 2 个继承属性（Content/ContentTemplate）+ 2 个事件 + 1 个枚举（4 值全用）。

---

## 16. 迁移指南

### 16.1 从 Border + Grid 裸写迁移

```xml
<!-- ❌ 旧代码：Border + Grid 手拼 -->
<Border CornerRadius="8"
        Background="{DynamicResource Av.Brush.Panel.Background}"
        BorderBrush="{DynamicResource Av.Brush.Panel.Border}"
        BorderThickness="1">
  <Grid RowDefinitions="Auto,*,Auto">
    <Border Grid.Row="0" BorderThickness="0,0,0,1" ...>
      <TextBlock Text="标题" FontSize="16" FontWeight="SemiBold" />
    </Border>
    <Grid Grid.Row="1" Margin="16">...主体...</Grid>
    <TextBlock Grid.Row="2" Margin="16,0,16,16" ...>底部说明</TextBlock>
  </Grid>
</Border>

<!-- ✅ 新代码：AvCard -->
<card:AvCard Header="标题" Footer="底部说明" Size="MD">
  ...主体...
</card:AvCard>
```

| 裸写元素 | AvCard 对应 |
|----------|-------------|
| 外层 Border（圆角/背景/描边） | `PART_Root`（令牌自动） |
| 三段 Grid 行 | `Header` / `Content` / `Footer` |
| 头部右侧按钮 | `Extra` |
| 手写折叠逻辑 | `IsCollapsible` + `IsCollapsed` |
| 手写 Padding | `Size` 四档（`Av.Thickness.Card.Padding.*`） |

### 16.2 从 Avalonia 原生 Border 迁移

原生 Border 无分区语义，迁移 = 属性平移（上表）。差异点：原生 `Border` 的 `CornerRadius` / `BorderThickness` 需要自行绑定令牌，AvCard 已内建；原生 `Border` 无折叠/悬停能力，如需则启用 `IsCollapsible` / `Hoverable`。

### 16.3 从 WPF（HandyControl / MahApps Card）迁移

| WPF 概念 | AvCard 对应 |
|----------|-------------|
| `HandyControl` Card 无 Header 语义（内容整体） | 内容放 `Content`；需要头部用 `Header` |
| `MahApps` `MetroCard`（仅样式） | 直接换 `<card:AvCard>`，`Title` → `Header` |
| WPF `Expander`（折叠） | `IsCollapsible="True"` + 头部点击，比 Expander 更贴近卡片语义 |
| `Border.Background` 自定义画刷 | 默认走令牌；需要强调时用样式覆盖 `Av.Brush.Card.Background` 或局部 `Background` |

### 16.4 从 MaterialDesign（MaterialCard / Card）迁移

| MaterialDesign 概念 | AvCard 对应 |
|---------------------|-------------|
| `materialDesign:Card`（`UniformCornerRadius`） | `Size` 联动圆角（4/6/8/12）或样式覆盖 `Av.Corner.Card.RadiusMD` |
| `materialDesign:Card` 的 `IsShadowed` | 阴影由 `Av.BoxShadows.Card` 令牌控制；抬升用 `Hoverable` |
| `Card.Elevation`（1-8 级） | 本组件两档（基础 / Hover）；需要更多档位时扩展 `BoxShadows` 令牌并在 toml 增加键 |
| `Expander` / `ExpanderAssist` | `IsCollapsible` |

---

## 17. 常见问题与已知限制

### Q1：Content 为什么不自己声明，而是继承 ContentControl？

`Content` / `ContentTemplate` / `DataContext` 是内容容器最通用的三个语义，`ContentControl` 已完整提供（含双向绑定、DataTemplate 解析、DataContext 继承链）。重复声明会引入与基类属性冲突/同步问题，无任何收益。基类选择理由见 [§2.2](#22-继承自-contentcontrol-的属性复用不重新声明)。

### Q2：折叠动画怎么关闭？

无需关闭开关——设置 `ThemeManager.MotionScale = 0` 即全局禁用（含折叠与悬停过渡，瞬时切换，§8.3）。若只想让单个卡片无动画，可在 Demo/业务侧为该卡片关闭 `TransitionBehavior`（若有）或覆盖 `Av.Duration.Card.Collapse` 为 `0:0:0`（模板不得硬编码时长，改令牌即可）。

### Q3：点击 Extra 里的按钮会触发折叠吗？

不会。折叠点击区 = 折叠箭头 + 头部内容区域（Col 0 + 1），`PART_Extra`（Col 2）被排除在外（§8.1），可放心放置按钮等交互控件。

### Q4：没有 Header 但想放操作区？

可以。`Extra` 非空时头部行仍显示（`:has-chrome` = `Header != null || Extra != null || IsCollapsible`），仅头部内容区隐藏、Extra 出现在行右侧（§6.4）。

### Q5：如何定制阴影（加深 / 自定义颜色）？

阴影颜色由 `Av.Brush.Card.Shadow`（画刷，固定 `#1A000000`）与 `Av.BoxShadows.Card.*`（BoxShadow 令牌）共同表达。要整体换阴影，改 `card.toml` 的 `BoxShadows` 段（数值 + 颜色）即可；要局部覆盖，在页面样式里重新定义 `Av.BoxShadows.Card` / `Av.BoxShadows.Card.Hover` 两个资源键。

### Q6：卡片可以嵌套吗？

可以，无任何限制——卡片内部 `Content` 放另一个 `AvCard`（或任意控件）均可。注意嵌套折叠卡片时键盘焦点互不干扰（各自头部独立聚焦，§9）。

### Q7：折叠后 Footer 为什么不隐藏？

设计如此：折叠**仅作用于主体 Content 区域**（计划基线「点击 Header 折叠/展开 Content」），Header / Footer 保持可见——Footer 通常承载操作按钮，折叠时仍需访问。如需「整卡折叠」语义，请外层再包一层 `AvCollapse` / `Expander` 类组件（后续 Phase F 若实现再行对接）。

### Q8：为什么悬停阴影不改颜色、只改抬升量？

通用画刷规则对 `Shadow` 段固定返回 `#1A000000`（`主题系统-通用组件规则.md` §3.2 ①），无法推导"悬停加深"色阶；阴影的抬升差异属于**数值层**而非色阶层，故用 `Av.BoxShadows.Card.Hover` 令牌表达（§5.6），这也是本组件**无需具体 Rule** 的原因。若未来需要「悬停阴影带主题色」，再补具体 Rule 覆盖（见 §5.6 说明）。

### 已知限制（v1）

| # | 限制 | 说明 / 后续 |
|---|------|-------------|
| 1 | 无整卡折叠 | 折叠仅作用主体（Q7）；整卡折叠建议用外层可折叠容器组合 |
| 2 | 阴影仅两档 | 基础 / Hover；多档 elevation 需扩展 `BoxShadows` 令牌（§16.4） |
| 3 | 头部不可拖拽 / 无 Card 间距组件 | 间距用外层 `StackPanel` / `WrapPanel` Spacing 或后续 `Av.Space`（Task F3.1）；拖拽排序不在 v1 范围 |
| 4 | 无 `Cover`（顶部封面图）区域 | 计划基线未含；需要时可在 `Content` 顶部自行放图片，或后续版本在 Header 与 Content 之间增加可选 Cover 区 |
| 5 | 折叠动画依赖模板 | 无模板（`OnApplyTemplate` 未命中）时视觉/动画降级，属性与事件仍工作（§6.4）——保证无头测试可运行 |
| 6 | 自动化模式依赖 Avalonia 版本 | `ExpandCollapsePattern` 若目标版本不支持，退化为 `HelpText` 播报（§12） |

---

## 18. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.0 | 2026-08-12 | 初始文档（Task F1.1）：AvCard 全量属性（11 自有 + 2 继承）/ 枚举 / 2 事件 / 13 伪类 / 10 PART / 31 令牌（10 画刷 + 6 尺寸 + 5 厚度 + 4 圆角 + 2 时长 + 2 缓动 + 2 阴影）/ 折叠交互时序 / 17 条测试用例规划 / 10 Demo 区 |
