# Av.Tabs 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-08-12
> **状态**: 已完成（Task E3.1）
> **相关任务**: `组件开发后续计划.md` § Phase E · 组件 E3 · Task E3.1（本文档）/ E3.2（控件 + 指示条滑动动画）/ E3.3（主题 + Demo）
> **参考蓝本**: [Av.Drawer.md](./Av.Drawer.md)（21 章结构）/ [Av.Select.md](./Av.Select.md)（ItemsControl + 选中管理 + ItemsSource 映射）/ [Av.Progress.md](./Av.Progress.md)（令牌与伪类写法）/ [主题系统-通用组件规则.md](./主题系统-通用组件规则.md)（画刷自动推导）

> **文档即需求**：组件**尚未实现**，遵循"先文档后代码"流程。Task E3.2 / E3.3 将完全按本文档实现；未实现部分不标注"待实现"，本文档即目标设计。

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
11. [位置 / 变体 / 尺寸规格](#11-位置--变体--尺寸规格)
12. [指示条滑动动画机制](#12-指示条滑动动画机制)
13. [ItemsSource 映射与项容器](#13-itemssource-映射与项容器)
14. [关闭 / 添加 / 延迟加载交互](#14-关闭--添加--延迟加载交互)
15. [无障碍（Accessibility）](#15-无障碍accessibility)
16. [与 FormItem 集成契约](#16-与-formitem-集成契约)
17. [单元测试矩阵](#17-单元测试矩阵)
18. [Demo 区规划](#18-demo-区规划)
19. [迁移指南](#19-迁移指南)
20. [常见问题](#20-常见问题)
21. [版本历史](#21-版本历史)

---

## 1. 概述

`Av.Tabs` 程序集提供**标签页（Tabs）**导航组件，包含 2 个核心类型：

- **`AvTabs`**：标签页主控件，继承自 `ItemsControl`，命名空间 `Av.Tabs.Controls`。管理标签集合（`ItemsSource` / XAML 直接声明）、选中状态（`SelectedIndex` / `SelectedItem`）、4 种位置（Top/Right/Bottom/Left）、3 种变体（Line/Card/Segment）、3 档尺寸（SM/MD/LG），并内置指示条滑动动画、键盘导航、可关闭标签、添加按钮与延迟加载。
- **`AvTabItem`**：标签项容器，继承自 `ContentControl`，命名空间 `Av.Tabs.Controls`。承载单个标签的 `Header`（标签头）、`Content`（标签内容）、可选 `Icon`，以及 `IsClosable` / `IsDisabled` / `IsSelected` 状态。可被 `AvTabs` 自动生成，也可在 XAML 中直接声明。

组件通过 `DynamicResource` 引用 `Av.Brush.Tabs.*` / `Av.Double.Tabs.*` / `Av.Thickness.Tabs.*` / `Av.Corner.Tabs.*` / `Av.Duration.Tabs.*` / `Av.Easing.Tabs.*` 主题令牌。**画刷颜色由 `GenericComponentBrushRule` 按命名约定自动推导**（详见 [主题系统-通用组件规则.md](./主题系统-通用组件规则.md)），**无需手写 Rule**；模板引用键与 `tabs.toml` 声明键一一对应，由 `ThemeKeyAuditor` 在 Debug 启动时审计。

### 核心能力

- **3 种变体**：`Variant = Line`（底部指示条）/ `Card`（卡片选中态，无滑动指示条）/ `Segment`（胶囊背景滑动）
- **4 种位置**：`Position = Top / Right / Bottom / Left`，指示条随位置自动切换方位（下/左/上/右）
- **三档尺寸**：`Size = SM / MD / LG`，联动项高度、字号、最小宽度、指示条厚度、胶囊高度
- **指示条滑动动画**（核心）：Line 变体选中切换时 `TranslateX + Width` 双动画平滑过渡，时长/缓动走令牌；Segment 变体白色胶囊背景滑动；`MotionScale == 0`（ReducedMotion）时降级为直接跳变
- **数据驱动**：`ItemsSource` → `AvTabItem` 容器自动映射（string / 对象 / `HeaderPath` 反射 / `AvTabItem` 直用）
- **选中管理**：`SelectedIndex`（int，默认 -1）与派生 `SelectedItem`（object?）双向同步
- **可关闭标签**：`Closable` 全局开关 + `AvTabItem.IsClosable` 单项覆盖；关闭按钮点击自动选中相邻标签；`TabClosed` 路由事件可取消
- **添加按钮**：`AddButton=true` 显示「+」，点击触发 `AddRequested` 路由事件
- **键盘交互**：← →（Top/Bottom）/ ↑ ↓（Left/Right）、Home/End、Delete 关闭当前、Ctrl+Tab 循环
- **延迟加载**：`LazyLoad=true` 时标签内容首次选中才实例化
- **溢出滚动**：`IsScrollable=true` 时 TabList 横向滚动，选中项自动滚动到可视区域
- **主题动态切换**：全部画刷/尺寸/动画通过 `DynamicResource` 引用，无硬编码

### 视觉概览（Position=Top）

**Line 变体（默认）**：

```
┌────────────────────────────────────────────────────────┐
│   首页    组件    主题    指南      ← 标签项（文字 + 可选图标）│
│  ─────  ─────  ─────  ─────      ← InkBar 指示条（主色 2px）│
│────────────────────────────────────────────────────────│ ← 底部边框（Tabs.Border）
│                      内容区（选中项 Content）               │
└────────────────────────────────────────────────────────┘
```

**Card 变体**：

```
┌──────┐ ┌──────┐ ┌──────┐ ┌──────┐
│ 首页  │ │ 组件  │ │ 主题  │ │ 指南  │  ← 卡片：未选中=灰底+边框；选中=白底+主色边框+主色文字
└──────┘ └──────┘ └──────┘ └──────┘
──────────────────────────────────────── ← 底部边框
             内容区（选中项 Content）
```

**Segment 变体**：

```
┌──────────────────────────────────────────┐
│  ╭────────╮  组件    主题    指南          │  ← 灰色圆角轨道
│  │  首页   │                            │  ← 白色胶囊（Segment.Thumb）随选中滑动
│  ╰────────╯                            │    选中文字 = 主色（Item.Active）
└──────────────────────────────────────────┘
             内容区（选中项 Content）
```

### 实现文件规划（Task E3.2，按编码规则 §2.2 拆分）

| 文件 | 职责 |
|------|------|
| `Av.Tabs/Av.Tabs.csproj` | net10.0 + Avalonia 12.0.5 + ProjectReference Av.Animation |
| `Av.Tabs/Controls/AvTabs.cs` | 主类：AvaloniaProperty 声明 + 构造 + 静态 AddClassHandler 注册 |
| `Av.Tabs/Controls/AvTabs.Properties.cs` | 属性 getter/setter 联动（Position/Variant/Size/Closable 等 → 伪类刷新） |
| `Av.Tabs/Controls/AvTabs.Selection.cs` | 选中管理：SelectedIndex/SelectedItem 同步、键盘导航、关闭逻辑、相邻选中 |
| `Av.Tabs/Controls/AvTabs.Containers.cs` | ItemsSource 映射 + 项容器生成（GetContainerForItemOverride / PrepareContainerForItemOverride） |
| `Av.Tabs/Controls/AvTabs.InkBar.cs` | 指示条：宽度测量、位移计算、滑动动画、ReducedMotion 降级 |
| `Av.Tabs/Controls/AvTabs.Events.cs` | 路由事件：SelectionChanged / TabClosed / AddRequested |
| `Av.Tabs/Controls/AvTabItem.cs` | 项容器：Header/Icon/IsClosable/IsDisabled/IsSelected + 伪类维护 |
| `Av.Tabs/Enums/TabsPosition.cs` / `TabsVariant.cs` / `TabsSize.cs` | 三个枚举 |
| `Av.Tabs/Events/TabClosedEventArgs.cs` | 可取消的关闭事件参数 |
| `Av.Tabs/Themes/Generic.axaml` + `Tabs.Base.axaml` / `Tabs.Template.axaml` / `Tabs.States.axaml` | 主题四层（E3.3） |

---

## 2. 属性列表

### 2.1 AvTabs 控件属性（StyledProperty）

| 属性名 | 类型 | 默认值 | 绑定模式 | 说明 |
|--------|------|--------|----------|------|
| `ItemsSource` | `IEnumerable?` | `null` | OneWay | 标签数据源集合。项可为 `string` / 任意对象 / `AvTabItem`（详见 [§13](#13-itemssource-映射与项容器)） |
| `HeaderPath` | `string?` | `null` | OneWay | 数据源为对象时，反射读取该属性名作为标签 Header 文本；未设置时用 `ToString()` |
| `SelectedIndex` | `int` | `-1` | TwoWay | 当前选中项索引；`-1` 表示无选中。越界值忽略（回滚）；项增删后自动钳制 |
| `SelectedItem` | `object?` | `null` | TwoWay | 当前选中项对象（派生：`SelectedIndex >= 0 ? Items[i] : null`） |
| `Position` | `TabsPosition` | `Top` | OneWay | 标签位置：Top / Right / Bottom / Left，联动指示条方位与键盘方向 |
| `Variant` | `TabsVariant` | `Line` | OneWay | 视觉变体：Line（指示条）/ Card（卡片）/ Segment（胶囊） |
| `Closable` | `bool` | `false` | OneWay | 是否允许关闭标签（显示 × 按钮）。单项可被 `AvTabItem.IsClosable` 覆盖 |
| `AddButton` | `bool` | `false` | OneWay | 是否显示添加按钮（+），点击触发 `AddRequested` 事件 |
| `LazyLoad` | `bool` | `false` | OneWay | 延迟加载：标签内容首次选中时才实例化（详见 [§14](#14-关闭--添加--延迟加载交互)） |
| `IsScrollable` | `bool` | `false` | OneWay | 标签溢出时是否横向滚动；`true` 时启用 ScrollViewer 并自动滚动选中项到可视区 |
| `Size` | `TabsSize` | `MD` | OneWay | 尺寸档位：SM / MD / LG，联动项高度/字号/最小宽度/指示条厚度/胶囊高度 |

> 继承自 `ItemsControl` 的属性（`Items`、`ItemTemplate` 等）照常可用；`ItemsSource` 为 ItemsControl 标准声明（`IEnumerable?`）。`ItemsPanel` 由主题样式固定为横向 `StackPanel`（见 [§6](#6-模板结构)）。

### 2.2 AvTabs 只读派生属性（DirectProperty）

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `SelectedItem` | `object?` | 派生自 `SelectedIndex`（列于 2.1，TwoWay 读写）；设置时反向解析索引并钳制 |

### 2.3 AvTabItem 控件属性

| 属性名 | 类型 | 默认值 | 绑定模式 | 说明 |
|--------|------|--------|----------|------|
| `Header` | `object?` | `null` | OneWay | 标签头内容（文本 / 控件 / 数据对象）。ItemsSource 自动生成时由映射规则填充 |
| `Content` | `object?`（继承 ContentControl） | `null` | OneWay | 标签内容区内容，由 `AvTabs` 的 `PART_Content` 呈现选中项的内容 |
| `Icon` | `object?` | `null` | OneWay | 可选标签图标（任意对象，模板中以 ContentControl 呈现）；`null` 时隐藏图标槽位 |
| `IsClosable` | `bool` | `true` | OneWay | 单项是否可关闭。**关闭按钮最终显示条件 = `AvTabs.Closable && IsClosable`** |
| `IsDisabled` | `bool` | `false` | OneWay | 单项禁用：不可选中、不可关闭、键盘导航跳过、样式走 `:disabled` |
| `IsSelected` | `bool` | `false` | 只读（Direct） | 是否选中，由 `AvTabs` 维护，驱动 `:selected` 伪类；外部不可写 |

> `AvTabItem` 未定义独立路由事件；交互事件（选中、关闭）统一由 `AvTabs` 抛出（[§4](#4-路由事件)）。

---

## 3. 枚举类型

### 3.1 TabsPosition

```csharp
/// <summary>
/// 标签位置。
/// </summary>
public enum TabsPosition
{
    /// <summary>顶部（默认）：指示条在标签下方，横向排列</summary>
    Top,
    /// <summary>右侧：指示条在标签左侧，纵向排列</summary>
    Right,
    /// <summary>底部：指示条在标签上方，横向排列</summary>
    Bottom,
    /// <summary>左侧：指示条在标签右侧，纵向排列</summary>
    Left
}
```

### 3.2 TabsVariant

```csharp
/// <summary>
/// 标签视觉变体。
/// </summary>
public enum TabsVariant
{
    /// <summary>线条式（默认）：底部主色指示条 + 滑动动画</summary>
    Line,
    /// <summary>卡片式：独立卡片选中态，无滑动指示条</summary>
    Card,
    /// <summary>分段式：灰色轨道 + 白色胶囊背景滑动，选中文字主色</summary>
    Segment
}
```

### 3.3 TabsSize

```csharp
/// <summary>
/// 标签尺寸档位。
/// </summary>
public enum TabsSize
{
    /// <summary>小</summary>
    SM,
    /// <summary>中（默认）</summary>
    MD,
    /// <summary>大</summary>
    LG
}
```

---

## 4. 路由事件

### AvTabs 路由事件

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `SelectionChanged` | Bubble | `SelectionChangedEventArgs` | 选中项变化时触发（含 AddedItems / RemovedItems） |
| `TabClosed` | Bubble | `TabClosedEventArgs` | 标签即将关闭时触发，**可取消**（`e.Cancel = true` 保留标签）；仅在 `Closable` 且项 `IsClosable` 时触发 |
| `AddRequested` | Bubble | `RoutedEventArgs` | 点击添加按钮（+）时触发，组件不自动添加，由业务侧处理 |

### TabClosedEventArgs 数据

```csharp
/// <summary>
/// 标签关闭事件参数（可取消）。
/// </summary>
public class TabClosedEventArgs : RoutedEventArgs
{
    /// <summary>即将关闭的标签容器</summary>
    public AvTabItem? Tab { get; }
    /// <summary>即将关闭的标签索引</summary>
    public int Index { get; }
    /// <summary>设为 true 取消关闭（标签保留）</summary>
    public bool Cancel { get; set; }
}
```

> 事件时序：点击 × / Delete 键 → 冒泡 `TabClosed`（此时 `SelectedIndex` 尚未变化）→ 若未取消 → 从数据源/Items 移除 → 选中相邻标签（见 [§14](#14-关闭--添加--延迟加载交互)）→ 抛出 `SelectionChanged`。

---

## 5. 主题资源令牌

> 全部键名遵循通用规则命名约定（[主题系统-通用组件规则.md](./主题系统-通用组件规则.md) §4），颜色由 `GenericComponentBrushRule` 自动推导，**不手写 Rule**。模板引用键与 `tabs.toml` 声明键必须完全一致（§3.6.4 检查项）。

### 5.1 画刷令牌（Av.Brush.Tabs.*，19 个）

| 令牌键 | 命中规则（路径特征） | Light 默认 | Dark 默认 | 用途 |
|--------|----------------------|-----------|----------|------|
| `Av.Brush.Tabs.Background` | `Background` → 容器背景 | `#FFFFFF`（Neutral:0） | `palette:Neutral:800` | TabArea 容器背景 |
| `Av.Brush.Tabs.Border` | `Border` → 边框 | `palette:Neutral:300` | `palette:Neutral:600` | 容器/底部边框（Line、Card 底部线） |
| `Av.Brush.Tabs.Item.Foreground` | `Foreground` → 主要文字 | `palette:Neutral:900` | `palette:Neutral:50` | 未选中标签文字 |
| `Av.Brush.Tabs.Item.HoverBg` | `Bg` → 轨道/基底 | `palette:Neutral:200` | `palette:Neutral:700` | 标签悬停底色（Line/Segment） |
| `Av.Brush.Tabs.Item.Active` | `Active` → 强调（主色） | `palette:Primary:500` | `palette:Primary:400` | 选中标签文字（Line/Card）；Segment 白胶囊上由静态选择器覆盖为深档 `Av.Brush.Primary.700`（hover `Primary:800`）保证对比（2026-09-03） |
| `Av.Brush.Tabs.Item.Active.Hover` | `Active` + `Hover` 偏移 | `palette:Primary:600` | `palette:Primary:300` | 选中且悬停时的文字色 |
| `Av.Brush.Tabs.Item.Disabled` | `Disabled` → 禁用 | `palette:Neutral:300`（α 0.5） | `palette:Neutral:600`（α 0.5） | 禁用标签文字/图标 |
| `Av.Brush.Tabs.Item.Icon` | `Icon` → 图标 | `palette:Neutral:300` | `palette:Neutral:600` | 未选中标签图标 |
| `Av.Brush.Tabs.Item.ActiveIcon` | `Active`（优先于 Icon） | `palette:Primary:500` | `palette:Primary:400` | 选中标签图标（主色） |
| `Av.Brush.Tabs.InkBar.Active` | `Active` → 强调 | `palette:Primary:500` | `palette:Primary:400` | Line 变体指示条颜色 |
| `Av.Brush.Tabs.Segment.Track` | `Track` → 轨道 | `palette:Neutral:200` | `palette:Neutral:700` | Segment 变体轨道背景 |
| `Av.Brush.Tabs.Segment.Thumb` | `Thumb` → 浅色前景 | `palette:Neutral:50` | `palette:Neutral:50` | Segment 变体滑动胶囊背景（白色） |
| `Av.Brush.Tabs.CardBg` | `Bg` → 基底 | `palette:Neutral:200` | `palette:Neutral:700` | Card 变体未选中卡片底色 |
| `Av.Brush.Tabs.Card.Active` | `Active` → 强调 | `palette:Primary:500` | `palette:Primary:400` | Card 变体选中卡片边框 |
| `Av.Brush.Tabs.CloseIcon` | `Icon` → 图标 | `palette:Neutral:300` | `palette:Neutral:600` | 关闭按钮（×）图标 |
| `Av.Brush.Tabs.CloseHoverBg` | `Bg` → 基底 | `palette:Neutral:200` | `palette:Neutral:700` | 关闭按钮悬停圆形底色 |
| `Av.Brush.Tabs.AddIcon` | `Icon` → 图标 | `palette:Neutral:300` | `palette:Neutral:600` | 添加按钮（+）图标 |
| `Av.Brush.Tabs.AddHoverBg` | `Bg` → 基底 | `palette:Neutral:200` | `palette:Neutral:700` | 添加按钮悬停圆形底色 |
| `Av.Brush.Tabs.Focus` | `Focus` → Primary α 0.5 | `palette:Primary:500`（α 0.5） | `palette:Primary:400`（α 0.5） | 键盘焦点指示（聚焦标签的描边/底光） |

### 5.2 尺寸令牌（Av.Double.Tabs.*，15 个）

| 令牌键 | 默认值 | 说明 |
|--------|--------|------|
| `Av.Double.Tabs.Item.HeightSM` | 32 | 标签项高度（SM） |
| `Av.Double.Tabs.Item.HeightMD` | 40 | 标签项高度（MD，默认） |
| `Av.Double.Tabs.Item.HeightLG` | 48 | 标签项高度（LG） |
| `Av.Double.Tabs.Item.FontSizeSM` | 13 | 标签文字字号（SM） |
| `Av.Double.Tabs.Item.FontSizeMD` | 14 | 标签文字字号（MD，默认） |
| `Av.Double.Tabs.Item.FontSizeLG` | 16 | 标签文字字号（LG） |
| `Av.Double.Tabs.Item.MinWidthSM` | 64 | 标签项最小宽度（SM） |
| `Av.Double.Tabs.Item.MinWidthMD` | 80 | 标签项最小宽度（MD，默认） |
| `Av.Double.Tabs.Item.MinWidthLG` | 96 | 标签项最小宽度（LG） |
| `Av.Double.Tabs.InkBar.ThicknessSM` | 2 | Line 指示条厚度（SM） |
| `Av.Double.Tabs.InkBar.ThicknessMD` | 2 | Line 指示条厚度（MD，默认） |
| `Av.Double.Tabs.InkBar.ThicknessLG` | 3 | Line 指示条厚度（LG） |
| `Av.Double.Tabs.Segment.ThumbHeightSM` | 24 | Segment 胶囊高度（SM，= 项高 - 上下留白） |
| `Av.Double.Tabs.Segment.ThumbHeightMD` | 28 | Segment 胶囊高度（MD，默认） |
| `Av.Double.Tabs.Segment.ThumbHeightLG` | 32 | Segment 胶囊高度（LG） |

### 5.3 厚度令牌（Av.Thickness.Tabs.*，5 个）

| 令牌键 | 默认值 | 说明 |
|--------|--------|------|
| `Av.Thickness.Tabs.Item.PaddingSM` | 16,0,16,0 | 标签项水平内边距（SM） |
| `Av.Thickness.Tabs.Item.PaddingMD` | 16,0,16,0 | 标签项水平内边距（MD，默认） |
| `Av.Thickness.Tabs.Item.PaddingLG` | 20,0,20,0 | 标签项水平内边距（LG） |
| `Av.Thickness.Tabs.TabList.Padding` | 4,0,4,0 | TabList 左右内边距（Segment 轨道留白，其余变体通用） |
| `Av.Thickness.Tabs.Content.Padding` | 16,16,16,16 | 内容区内边距 |

### 5.4 圆角令牌（Av.Corner.Tabs.*，5 个）

| 令牌键 | 默认值 | 说明 |
|--------|--------|------|
| `Av.Corner.Tabs.Segment.Track` | 9999 | Segment 轨道圆角（胶囊形） |
| `Av.Corner.Tabs.Segment.Thumb` | 9999 | Segment 胶囊圆角（胶囊形） |
| `Av.Corner.Tabs.Card` | 6 | Card 变体卡片圆角 |
| `Av.Corner.Tabs.CloseButton` | 9999 | 关闭按钮悬停圆形底圆角 |
| `Av.Corner.Tabs.AddButton` | 9999 | 添加按钮悬停圆形底圆角 |

### 5.5 动画令牌（Av.Duration.Tabs.* / Av.Easing.Tabs.*，4 个）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Duration.Tabs.InkBar.Slide` | Duration | 200（ms） | 指示条/胶囊滑动动画时长 |
| `Av.Duration.Tabs.Content.Fade` | Duration | 150（ms） | 内容区切换淡入淡出时长 |
| `Av.Easing.Tabs.InkBar.Slide` | Easing | CubicEaseOut | 指示条/胶囊滑动缓动 |
| `Av.Easing.Tabs.Content.Fade` | Easing | CubicEaseOut | 内容区淡入淡出缓动 |

---

## 6. 模板结构

### 6.1 AvTabs 模板

```
AvTabs (ItemsControl)                        ← Focusable=false（焦点落在标签项上）
└── PART_Root (Grid)                         ← 2 行 × 2 列：Auto / Star；位置布局由 :position-* 伪类 setter 决定
    ├── PART_TabArea (Border)                ← 容器背景/边框（Background=Av.Brush.Tabs.Background,
    │   │                                       BorderBrush=Av.Brush.Tabs.Border）
    │   └── PART_ScrollViewer (ScrollViewer) ← IsScrollable=true 时 HorizontalScrollBarVisibility=Auto，
    │       │                                   否则 Disabled（溢出裁剪）
    │       └── PART_TabList (Grid)          ← 两列 Auto,Auto；Padding=Av.Thickness.Tabs.TabList.Padding
    │           ├── 项与指示条层 (Grid, 列 0) ← 指示条位于项下层（ZIndex=0 < 项 ZIndex=1）
    │           │   ├── PART_ItemsPresenter (ItemsPresenter)  ← ZIndex=1；ItemsPanel=横向 StackPanel
    │           │   └── PART_InkBar (Border) ← ZIndex=0；HorizontalAlignment=Left；
    │           │                               Line: Height=InkBar.Thickness*、VerticalAlignment=Bottom、
    │           │                               Background=InkBar.Active（:variant-line）
    │           │                               Segment: Height=Segment.ThumbHeight*、
    │           │                               VerticalAlignment=Center、Background=Segment.Thumb（:variant-segment）
    │           │                               Card: IsVisible=false（:variant-card）
    │           └── PART_AddButton (Button)   ← 列 1；IsVisible=AddButton；点击触发 AddRequested；
    │                                           内容「+」Path，Background=AddHoverBg 悬停底
    └── PART_Content (ContentPresenter)       ← 行/列按 :position-* 分配；Padding=Content.Padding；
                                                 Content = 选中 AvTabItem.Content（代码维护，LazyLoad 时延迟）
```

**Position 布局（PART_Root 2×2 网格，由 States.axaml 按伪类 setter 分配行列）**：

| 伪类 | PART_TabArea | PART_Content |
|------|--------------|--------------|
| `:position-top` | Row=0, Column=0, ColumnSpan=2 | Row=1, Column=0, ColumnSpan=2 |
| `:position-bottom` | Row=1, Column=0, ColumnSpan=2 | Row=0, Column=0, ColumnSpan=2 |
| `:position-left` | Row=0, Column=0, RowSpan=2 | Row=0, Column=1, RowSpan=2 |
| `:position-right` | Row=0, Column=1, RowSpan=2 | Row=0, Column=0, RowSpan=2 |

> **行/列定义反转（Bottom/Right）**：模板 `PART_Root` 的 Row/ColumnDefinitions 静态为 `Auto,*`（适配 Top）。
> Bottom 时 TabArea 由位置伪类移入 Row1（star 行）会被拉伸填满窗口（实测高 352/400，指示条与文字相隔整条空白），
> Right 同理被 star 列拉伸；故代码 `ApplyPositionGrid()` 按位置反转——Bottom 行序 `[*,Auto]`、Right 列序 `[*,Auto]`，
> 在模板应用与 `Position` 变化时调用（2026-09-03 修复）。

### 6.2 AvTabItem 模板

```
AvTabItem (ContentControl)                   ← Focusable=true；Content 不在本模板呈现（由 AvTabs.PART_Content 呈现）
└── PART_Root (Border)                       ← 背景/圆角/边框；MinWidth=Item.MinWidth*（:size-* 后代选择器注入）
    └── Grid Columns="*,Auto"
        ├── StackPanel（水平，HorizontalAlignment=Center） ← 图标 + 标签头作为内容组整体居中，
        │                                                  防止 * 列拉伸把文本挤成靠左（md/lg 无图标时
        │                                                  文字明显左偏，2026-09-03 修复）
        │   ├── PART_Icon (ContentControl)       ← Content=Icon；IsVisible=Icon!=null；Foreground=Item.Icon
        │   │                                      （:selected 时切 Item.ActiveIcon）
        │   └── PART_HeaderHost (ContentPresenter) ← Content=Header；Foreground=Item.Foreground
        │                                           （:selected 切 Item.Active；:hover 叠加 HoverBg；
        │                                            :disabled 走 Item.Disabled）
        └── PART_CloseButton (Button)            ← 列 1（右侧固定，不参与内容组居中）；IsVisible=:closable 有效值；
                                                  IsEnabled=!IsDisabled；内容「×」Path（CloseIcon / CloseHoverBg）
```

> **变体与尺寸的注入方式**：`AvTabItem` 自身无 `:variant-*` / `:size-*` 伪类，其视觉由 AvTabs 伪类经**后代选择器**驱动，例如：
> - `AvTabs:variant-card AvTabItem /template/ PART_Root` → 卡片底色/圆角/边框
> - `AvTabs:variant-segment AvTabItem /template/ PART_Root` → 透明背景（让胶囊透出）
> - `AvTabs:size-md AvTabItem /template/ PART_Root` → Height / MinWidth / Padding / FontSize（子元素）
> - `AvTabs:variant-line /template/ PART_InkBar` → 指示条高度/对齐（同控件选择器，如 Progress 模式）

### 6.3 PART 常量定义

```csharp
public static class TabsParts
{
    public const string Root = "PART_Root";
    public const string TabArea = "PART_TabArea";
    public const string ScrollViewer = "PART_ScrollViewer";
    public const string TabList = "PART_TabList";
    public const string ItemsPresenter = "PART_ItemsPresenter";
    public const string InkBar = "PART_InkBar";
    public const string AddButton = "PART_AddButton";
    public const string Content = "PART_Content";
}

public static class TabItemParts
{
    public const string Root = "PART_Root";
    public const string Icon = "PART_Icon";
    public const string HeaderHost = "PART_HeaderHost";
    public const string CloseButton = "PART_CloseButton";
}
```

### 6.4 代码引用（OnApplyTemplate）

- `PART_InkBar`：指示条定位/动画（仅 Line/Segment 变体使用，见 [§12](#12-指示条滑动动画机制)）
- `PART_ScrollViewer`：IsScrollable 时设置滚动条可见性、监听 ScrollChanged 重算指示条、选中项 BringIntoView
- `PART_AddButton`：点击事件 → AddRequested
- `PART_Content`：选中项 Content / ContentTemplate 维护（LazyLoad 时延迟实例化）
- 每个生成的 `AvTabItem`：订阅 CloseButton 点击、Click 选中、IsSelected 同步、伪类维护

---

## 7. 伪类映射

### 7.1 AvTabs 伪类（10 个，均带冒号前缀）

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:position-top` | `Position == Top` | TabArea 在上、内容在下；指示条底部对齐 |
| `:position-right` | `Position == Right` | TabArea 在右、内容在左；指示条左侧对齐 |
| `:position-bottom` | `Position == Bottom` | TabArea 在下、内容在上；指示条顶部对齐 |
| `:position-left` | `Position == Left` | TabArea 在左、内容在右；指示条右侧对齐 |
| `:variant-line` | `Variant == Line` | 显示底部指示条（InkBar）；TabArea 底部边框 |
| `:variant-card` | `Variant == Card` | 隐藏指示条；标签呈卡片态（CardBg/Card.Active） |
| `:variant-segment` | `Variant == Segment` | 显示滑动胶囊（Segment.Thumb）+ 轨道（Segment.Track） |
| `:size-sm` | `Size == SM` | 项高 32 / 字号 13 / 最小宽 64 / 指示条 2 / 胶囊 24 |
| `:size-md` | `Size == MD` | 项高 40 / 字号 14 / 最小宽 80 / 指示条 2 / 胶囊 28 |
| `:size-lg` | `Size == LG` | 项高 48 / 字号 16 / 最小宽 96 / 指示条 3 / 胶囊 32 |

> 由 `AvTabs.UpdatePseudoClasses()` 维护：`Position` / `Variant` / `Size` 属性变更时刷新（每组伪类唯一生效）。`SelectedIndex` / `ItemsSource` 变更不触发本组伪类。

### 7.2 AvTabItem 伪类（4 个）

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:selected` | `IsSelected == true` | 文字/图标切主色（Line/Card；Segment 白胶囊上取深档 `Primary:700` 保证对比，见 [§10.3](#103-画刷推导表genericcomponentbrushrule-自动映射无手写-rule)） |
| `:pointerover` | 鼠标悬停（Avalonia 标准） | 底色 `Item.HoverBg` 淡入（:selected 时叠加 `Item.Active.Hover` 文字色） |
| `:disabled` | `IsDisabled == true` 或 `IsEnabled == false` | 文字/图标/关闭按钮降透明（`Item.Disabled`），不可交互 |
| `:closable` | `AvTabs.Closable && IsClosable`（有效值） | 显示关闭按钮；`AvTabs.Closable` 变化时由 AvTabs 统一刷新各项 |

> 说明：计划文档简写中的「`:hover`」对应 Avalonia 标准 `:pointerover` 伪类（编码规则 §2.5 同款约定）；`IsSelected` / `IsDisabled` / 有效 `:closable` 为自定义伪类，在代码中 `PseudoClasses.Add/Remove`。

---

## 8. 键盘交互

键盘处理在 `AvTabs.OnKeyDown` 层完成（事件自聚焦的 `AvTabItem` 冒泡上来），方向键按 `Position` 决定横/纵：

| 按键 | 行为 |
|------|------|
| `→` | `Position == Top/Bottom` 时选中下一项（跳过 `IsDisabled`；到头停止，不循环） |
| `←` | `Position == Top/Bottom` 时选中上一项（跳过禁用；到头停止） |
| `↓` | `Position == Left/Right` 时选中下一项（同上） |
| `↑` | `Position == Left/Right` 时选中上一项（同上） |
| `Home` | 选中第一项（跳过禁用） |
| `End` | 选中最后一项（跳过禁用） |
| `Enter` / `Space` | 在聚焦项上确认选中（若焦点项未选中则选中它） |
| `Delete` | `Closable` 且当前项 `IsClosable` 且未禁用 → 触发关闭流程（等同点击 ×） |
| `Ctrl+Tab` | 循环选中下一项（最后一项后回到第一项）；空/单项无操作 |
| `Ctrl+Shift+Tab` | 循环选中上一项 |

> 键盘移动选中时，焦点跟随选中项（`item.Focus()`），指示条同步滑动动画。`Ctrl+Tab` 循环为默认启用（后续如有需要可增加关闭属性，v1.0.0 不做）。

---

## 9. 焦点链

1. **进入**：Tab 键聚焦当前选中项；无选中时聚焦第一项（`IsDisabled` 的项跳过）
2. **项焦点**：`AvTabItem.Focusable = true`；单击项 / 键盘方向键均将焦点移到该项
3. **键盘处理**：焦点项上的按键事件冒泡至 `AvTabs`，统一在 `OnKeyDown` 处理（[§8](#8-键盘交互)）
4. **关闭后**：焦点移到相邻选中项（右侧优先，见 [§14](#14-关闭--添加--延迟加载交互)）；若已无标签，焦点回到 TabArea（`PART_TabArea.Focusable = true` 兜底）
5. **添加按钮**：`PART_AddButton` 可 Tab 到达；`AddButton=false` 时不在焦点链中
6. **内容区**：`PART_Content` 内的可交互控件照常进入焦点链（Tabs 不设焦点陷阱，无模态语义）
7. **移出**：Tab / Shift+Tab 正常移出到下一个控件

---

## 10. 主题 token

### 10.1 tabs.toml 完整结构（目标文件 `Themes/tokens/tabs.toml`）

```toml
# Tabs scoped visual states
# (Av.Brush.Tabs.* / Av.Double.Tabs.* / Av.Thickness.Tabs.* / Av.Corner.Tabs.* / Av.Duration.Tabs.* / Av.Easing.Tabs.*)

# ---- 画刷（19 个状态）----
[[tokens]]
name = "Tabs"
scoped = true
states = [
  # 容器（2）
  "Background",
  "Border",
  # Tab 项（7）
  "Item.Foreground",
  "Item.HoverBg",
  "Item.Active",
  "Item.Active.Hover",
  "Item.Disabled",
  "Item.Icon",
  "Item.ActiveIcon",
  # 指示条 / Segment 胶囊（3）
  "InkBar.Active",
  "Segment.Track",
  "Segment.Thumb",
  # Card 变体（2）
  "CardBg",
  "Card.Active",
  # 关闭 / 添加按钮（4）
  "CloseIcon",
  "CloseHoverBg",
  "AddIcon",
  "AddHoverBg",
  # 焦点（1）
  "Focus"
]

# ---- 尺寸（15 个 double）----
[[tokens]]
name = "Double"
kind = "double"
values = [
  "Tabs.Item.HeightSM=32",
  "Tabs.Item.HeightMD=40",
  "Tabs.Item.HeightLG=48",
  "Tabs.Item.FontSizeSM=13",
  "Tabs.Item.FontSizeMD=14",
  "Tabs.Item.FontSizeLG=16",
  "Tabs.Item.MinWidthSM=64",
  "Tabs.Item.MinWidthMD=80",
  "Tabs.Item.MinWidthLG=96",
  "Tabs.InkBar.ThicknessSM=2",
  "Tabs.InkBar.ThicknessMD=2",
  "Tabs.InkBar.ThicknessLG=3",
  "Tabs.Segment.ThumbHeightSM=24",
  "Tabs.Segment.ThumbHeightMD=28",
  "Tabs.Segment.ThumbHeightLG=32"
]

# ---- 厚度（5 个 thickness）----
[[tokens]]
name = "Thickness"
kind = "thickness"
values = [
  "Tabs.Item.PaddingSM=16,0,16,0",
  "Tabs.Item.PaddingMD=16,0,16,0",
  "Tabs.Item.PaddingLG=20,0,20,0",
  "Tabs.TabList.Padding=4,0,4,0",
  "Tabs.Content.Padding=16,16,16,16"
]

# ---- 圆角（5 个 radius）----
[[tokens]]
name = "Corner"
kind = "radius"
values = [
  "Tabs.Segment.Track=9999",
  "Tabs.Segment.Thumb=9999",
  "Tabs.Card=6",
  "Tabs.CloseButton=9999",
  "Tabs.AddButton=9999"
]

# ---- 动画时长（2 个 duration）----
[[tokens]]
name = "Duration"
kind = "duration"
values = [
  "Tabs.InkBar.Slide=200",
  "Tabs.Content.Fade=150"
]

# ---- 动画缓动（2 个 easing）----
[[tokens]]
name = "Easing"
kind = "easing"
values = [
  "Tabs.InkBar.Slide=CubicEaseOut",
  "Tabs.Content.Fade=CubicEaseOut"
]
```

### 10.2 keys.toml include（Task E3.3 落地）

在 `Themes/keys.toml` 中按字母序插入（介于 `tokens/switch.toml` 与 `tokens/timepicker.toml` 之间）：

```toml
#include "tokens/switch.toml"
#include "tokens/tabs.toml"     # ← 新增
#include "tokens/timepicker.toml"
```

### 10.3 画刷推导表（GenericComponentBrushRule 自动映射，无手写 Rule）

| 键（Av.Brush.Tabs.*） | 路径特征命中 | 推导结果 |
|-----------------------|--------------|----------|
| `Background` | `Background` | Light `#FFFFFF` / Dark `Neutral:800` |
| `Border` | `Border` | Light `Neutral:300` / Dark `Neutral:600` |
| `Item.Foreground` | `Foreground` | Light `Neutral:900` / Dark `Neutral:50` |
| `Item.HoverBg` | `Bg` | Light `Neutral:200` / Dark `Neutral:700` |
| `Item.Active` | `Active` | Light `Primary:500` / Dark `Primary:400` |
| `Item.Active.Hover` | `Active` + `Hover` 偏移 | Light `Primary:600` / Dark `Primary:300` |
| `Item.Disabled` | `Disabled` | Light `Neutral:300` α0.5 / Dark `Neutral:600` α0.5 |
| `Item.Icon` | `Icon` | Light `Neutral:300` / Dark `Neutral:600` |
| `Item.ActiveIcon` | `Active`（先于 `Icon` 命中） | Light `Primary:500` / Dark `Primary:400` |
| `InkBar.Active` | `Active` | Light `Primary:500` / Dark `Primary:400` |
| `Segment.Track` | `Track` | Light `Neutral:200` / Dark `Neutral:700` |
| `Segment.Thumb` | `Thumb` | `Neutral:50`（浅色前景，恒白） |
| `CardBg` | `Bg` | Light `Neutral:200` / Dark `Neutral:700` |
| `Card.Active` | `Active` | Light `Primary:500` / Dark `Primary:400` |
| `CloseIcon` | `Icon` | Light `Neutral:300` / Dark `Neutral:600` |
| `CloseHoverBg` | `Bg` | Light `Neutral:200` / Dark `Neutral:700` |
| `AddIcon` | `Icon` | Light `Neutral:300` / Dark `Neutral:600` |
| `AddHoverBg` | `Bg` | Light `Neutral:200` / Dark `Neutral:700` |
| `Focus` | `Focus` | Light `Primary:500` α0.5 / Dark `Primary:400` α0.5 |

> **设计说明（Segment 胶囊）**：通用规则无法派生「主色实底胶囊 + 白色文字」组合（白字仅能经 `Thumb/Dot/Check` 得到）。故 Segment 采用 **iOS 风格**：灰色轨道（`Segment.Track`）+ 白色胶囊（`Segment.Thumb`，语义同滑块 Thumb——在轨道上滑动的"拇指"）+ 主色选中文字（`Item.Active`），对比度与视觉均达标。若 E3.3 落地后发现需微调，可照 [主题系统-通用组件规则.md](./主题系统-通用组件规则.md) §5 补一个具体 `TabsRule` 覆盖（注册在通用规则之前），静态 axaml 无需维护。

---

## 11. 位置 / 变体 / 尺寸规格

### 11.1 Position 布局（PART_Root 2×2 网格）

| Position | TabArea 位置 | Content 位置 | 指示条对齐 | 键盘方向 |
|----------|--------------|--------------|------------|----------|
| Top（默认） | 上（Row 0，跨两列） | 下（Row 1） | 底部（VerticalAlignment=Bottom） | ← → |
| Right | 右（Column 1，跨两行） | 左（Column 0） | 左侧（HorizontalAlignment=Left） | ↑ ↓ |
| Bottom | 下（Row 1，跨两列） | 上（Row 0） | 顶部（VerticalAlignment=Top） | ← → |
| Left | 左（Column 0，跨两行） | 右（Column 1） | 右侧（HorizontalAlignment=Right） | ↑ ↓ |

> 纵向排列（Left/Right）时 ItemsPanel 自动切换为纵向 `StackPanel`（由 `:position-left/right` 选择器覆盖 `PART_ItemsPresenter` 的 ItemsPanel）；内容区与 TabArea 互换行列即可，模板元素不增不减。

### 11.2 Variant 视觉对照

| 特性 | Line | Card | Segment |
|------|------|------|---------|
| 滑动指示条 | ✅ InkBar（主色 2~3px） | ❌ 无（卡片选中态） | ✅ 白色胶囊 |
| 项底色 | 透明（hover 时 `Item.HoverBg`） | 未选中 `CardBg` / 选中 `Tabs.Background` | 透明（胶囊透出） |
| 项边框 | 无 | `Tabs.Border`（未选中）/ `Card.Active`（选中） | 无 |
| 选中文字 | `Item.Active` | `Item.Active` | `Item.Active` |
| 容器底边线 | `Tabs.Border` | `Tabs.Border` | 无（轨道自带圆角底） |
| 轨道 | 无 | 无 | `Segment.Track` 圆角底 |

### 11.3 Size 尺寸表

| Size | 项高 | 字号 | 最小宽 | 水平内边距 | InkBar 厚度 | Segment 胶囊高 |
|------|------|------|--------|------------|-------------|----------------|
| SM | 32 | 13 | 64 | 16,0,16,0 | 2 | 24 |
| MD（默认） | 40 | 14 | 80 | 16,0,16,0 | 2 | 28 |
| LG | 48 | 16 | 96 | 20,0,20,0 | 3 | 32 |

---

## 12. 指示条滑动动画机制

> 本机制为组件**核心**（Task E3.2 目标：「`TranslateX + Width` 平滑过渡」），涉及 `AvTabs.InkBar.cs` 与 `PART_InkBar`。

### 12.1 结构前提

- `PART_InkBar`（Border）与 `PART_ItemsPresenter` 同处 TabList 项层的**同一 Grid 单元格**（[§6.1](#61-avtabs-模板)），ZIndex 0（项下层）。
- 两者坐标天然一致：**滚动时随 ScrollViewer 内容同步平移**，因此位移计算无需额外扣除滚动偏移。
- InkBar `HorizontalAlignment=Left`，代码只写 `Width` 与 `RenderTransform`（`TranslateTransform.X`）。

### 12.2 宽度测量（Tab 实际宽度）

选中切换时测量**目标项容器的实际布局宽度**，而非估算值：

1. 取 `SelectedItem` 对应的 `AvTabItem` 容器；
2. `item.Bounds.Width` 即标签实际宽度（含 MinWidth 约束与 Padding）；
3. **测量时机**：若 `Bounds.Width == 0`（项刚生成/未布局），挂起重试——监听 `LayoutUpdated` 或 `Dispatcher.UIThread.Post`，待布局完成后补一次定位，避免首次切换跳到 0 宽。

### 12.3 位移计算

```csharp
// target = 目标项容器；tabList = PART_TabList（滚动内容坐标系）
var p = target.TranslatePoint(new Point(0, 0), tabList) ?? new Point(0, 0);
double targetX = p.X;            // 相对 TabList 内容原点（含 TabList.Padding 与滚动偏移）
double targetWidth = target.Bounds.Width;
```

- 位移目标 `targetX`、宽度目标 `targetWidth` 每帧只有一个输入，直接作为动画终点；
- **纵向位置（Left/Right）**：`TranslateX` 换为 `TranslateTransform.Y`，`Width` 换为 `Height`（同一套逻辑，`:position-left/right` 时切换轴向）；
- 横向（Top/Bottom）：Y 轴由对齐方式固定（Bottom/Top），仅动画 X 与 Width。

### 12.4 动画执行（TranslateX + Width 双动画）

- 使用 Avalonia `Animation`（或 `Animate` 扩展）对 `InkBar.Width` 与 `RenderTransform.(TranslateTransform).X` 同时驱动；
- 时长/缓动**运行时读取令牌**（不硬编码）：

```csharp
double durationMs = TryFindResource("Av.Duration.Tabs.InkBar.Slide") as double? ?? 200.0;
var easing = TryFindResource("Av.Easing.Tabs.InkBar.Slide") as IEasing ?? new CubicEaseOut();
```

- 主题热切换时令牌变化：重新读取后**重放当前位移动画**（或按 MotionScale 归一化时长）；
- **首次定位不动画**：模板应用 / 首帧布局时直接设置终点（`SetCurrentValue` 或直接赋值），避免打开即滑；
- **动画结束回写**：动画完成后将终点值写入属性，避免残留中间态。

### 12.5 触发时机与联动

| 事件 | 行为 |
|------|------|
| `SelectedIndex` 变化 | 测量新选中项 → 动画（或首帧直跳） |
| 模板应用 / 首次布局 | 直跳定位，不播放动画 |
| `Position` 变化 | 轴向切换后重定位（直跳，不滑动） |
| `Variant` 变化 | 切到 Card → `InkBar.IsVisible=false`；切回 Line/Segment → 显示并重定位 |
| `Size` 变化 | 项尺寸变化 → `LayoutUpdated` 后重定位（动画） |
| 项增删 | 重算当前选中项位置（动画） |
| 滚动（IsScrollable） | 监听 ScrollViewer.ScrollChanged → 依滚动偏移重定位（跟随滚动，不额外动画） |
| 窗口/容器尺寸变化 | `LayoutUpdated` 后重定位 |

### 12.6 ReducedMotion 降级

- 遵循编码规则 §3.4：`ThemeManager.MotionScale == 0` 时**禁用动画**——直接写入终点值（直跳）；
- `MotionScale` 变化时：0 → 非 0 恢复动画；非 0 → 0 立即完成当前动画并落位；
- 动画时长可按 `MotionScale` 缩放（`durationMs * MotionScale`），非 0 档保持一致观感。

### 12.7 与 Segment 胶囊的差异

- 胶囊（`Segment.Thumb`）复用同一套测量/位移/动画逻辑，仅**高度与对齐**不同：高度 = `Av.Double.Tabs.Segment.ThumbHeight*`，`VerticalAlignment=Center`；
- 胶囊与指示条共享 `InkBar.Slide` 时长/缓动令牌。

---

## 13. ItemsSource 映射与项容器

### 13.1 容器生成规则

`AvTabs` 重写 ItemsControl 项容器机制：

| 项类型 | 容器处理 |
|--------|----------|
| `AvTabItem` | 项自身即容器（`IsItemItsOwnContainerOverride` 返回 true），直接使用其 `Header` / `Content` / `Icon` / `IsClosable` / `IsDisabled` |
| `string` | 生成新 `AvTabItem`：`Header = string`、`Content = string` |
| 其他对象 | 生成新 `AvTabItem`：`Header = HeaderPath 反射值 ?? ToString()`、`Content = 对象本身`（内容区以该对象为 DataContext 呈现） |
| `null` 项 | 跳过（不生成容器） |

- 映射在 `PrepareContainerForItemOverride` 中完成：`HeaderPath` 反射用 `Type.GetProperty(name)?.GetValue(item)`，属性不存在时回退 `ToString()`；
- `ItemsSource` 替换（新集合）时：重新生成容器，`SelectedIndex` 保持原值并钳制到新集合范围（见 §17 用例 9）；
- 集合项增删（`INotifyCollectionChanged`）时：容器随 ItemsControl 标准流程增删，`SelectedIndex` 越界钳制。

### 13.2 选中管理（SelectedIndex ↔ SelectedItem）

- `SelectedIndex`（Styled，TwoWay）为**唯一事实来源**；`SelectedItem`（Direct 派生）读写双向：
  - 设置 `SelectedIndex` → 刷新派生 `SelectedItem`、同步各容器 `IsSelected`、更新指示条、抛 `SelectionChanged`；
  - 设置 `SelectedItem` → 反向查找 `Items` 索引 → 写回 `SelectedIndex`（未找到 → -1）；
- 越界处理：`SelectedIndex < -1 || >= Items.Count` → 忽略并回滚（不抛异常）；
- 无选中（-1）：所有项 `IsSelected=false`，指示条隐藏（Line/Segment），`PART_Content` 清空。

### 13.3 有效可关闭判断

```csharp
bool EffectiveClosable(AvTabItem item)
    => Closable && item.IsClosable && !item.IsDisabled;
```

- 由 `AvTabs.Closable` 变化时统一刷新各项 `:closable` 伪类与关闭按钮可见性。

---

## 14. 关闭 / 添加 / 延迟加载交互

### 14.1 关闭流程（点击 × 或 Delete 键）

1. 校验：`EffectiveClosable` 为 false（未开启 / 单项关闭 / 禁用）→ 无操作；
2. 抛出 `TabClosed`（`TabClosedEventArgs`，Bubble，携带 `Tab` / `Index`）——此时选中尚未变化；
3. `e.Cancel == true` → 流程中止，标签保留（含选中态）；
4. 未取消 → 移除标签：
   - `ItemsSource` 为可变 `IList` → 从数据源移除对应项（`IList.RemoveAt`）；
   - 无 `ItemsSource`（XAML 直接声明）→ 从 `Items` 移除容器；
   - `ItemsSource` 为只读集合（非 IList）→ 仅移除容器（`Items.Remove`），数据源不同步；
5. **自动选中相邻标签**：优先右侧相邻（`index`），其次左侧相邻（`index - 1`），无剩余 → `SelectedIndex = -1`；
6. 选中变化时照常抛 `SelectionChanged`，指示条动画到新选中项。

### 14.2 添加按钮

- `AddButton=true` 时 `PART_AddButton` 可见（TabList 末尾，「+」图标，悬停圆形底 `AddHoverBg`）；
- 点击 → 抛 `AddRequested`（Bubble，`RoutedEventArgs`）——**组件不自动添加标签**，由业务侧在事件中处理（追加 `ItemsSource` 项或声明式 Items 追加）；
- 键盘可达：可 Tab 聚焦、Enter/Space 触发。

### 14.3 LazyLoad 延迟加载

- `LazyLoad=true` 时，未选中标签的 `Content` **不实例化**（`PART_Content` 不呈现其视觉树）；
- 首次选中时才将 `AvTabItem.Content`（及 `ContentTemplate`）挂到 `PART_Content`，并**缓存**该容器——再次切走再切回不重建；
- 数据对象场景：`Content` 为数据对象时，模板实例化本身由 ContentPresenter 延迟；LazyLoad 主要约束**声明式内容**（XAML 内嵌的复杂视觉树）与重复选中；
- 实现要点：容器级 `_contentRealized` 标志；首次选中时执行一次挂载；`LazyLoad=false` 时行为等同常驻（切换即换 Content，可配 `Content.Fade` 淡入淡出）。

---

## 15. 无障碍（Accessibility）

1. **语义角色**：`PART_TabArea` 设置 `AutomationProperties.Name`（可通过 `HeaderPath`/首个标签联动，v1.0.0 至少保证可读文本）；每个 `AvTabItem` 设置 `AutomationProperties.Name = Header 文本（ToString 兜底）`，读屏可逐项朗读；
2. **选中播报**：选中项以 `IsSelected` 语义 + 文字/图标主色双重承载；读屏聚焦选中项时朗读「标签 N / 共 M，已选中」；切换时跟随焦点（见 [§9](#9-焦点链)）；
3. **键盘可达**：完整键盘导航（[§8](#8-键盘交互)），所有交互（选中/关闭/添加）均可键盘完成；
4. **状态不只靠颜色**：选中 = 文字主色 + 指示条/胶囊/卡片边框；禁用 = 文字降透明（α 0.5）且不可交互；焦点 = `Focus` 描边/底光（Primary α 0.5）；
5. **高对比度**：前景/背景对比度符合 WCAG AA（正文 4.5:1），由 `Av.Theme.Contrast.DefaultContrastAdjuster` 保证；Segment 白胶囊 + 主色文字对比度充足；
6. **ReducedMotion**：指示条滑动与内容淡入淡出在 `MotionScale == 0` 时禁用（[§12.6](#126-reducedmotion-降级)）；
7. **焦点可见**：键盘导航时选中项始终带焦点指示（`Focus` 令牌），不依赖悬停。

---

## 16. 与 FormItem 集成契约

标签页为**容器/导航控件**，与表单值绑定、校验体系无直接交互（`FormItem` 集成**不适用**）：

- 不参与校验：无 `HasError` / `ErrorMessage` 联动；
- 不参与双向值绑定：`SelectedIndex` 仅为选择状态，非表单值；
- 适用场景：Form 内部可用 Tabs 组织分区（如「基本信息 / 高级设置」），表单控件放入各标签的 `Content` 中，随表单整体走主题令牌；FormItem 校验错误可跨标签展示（如错误徽标由业务侧实现，v1.0.0 不内置）。

---

## 17. 单元测试矩阵

**规划**：Task E3.2 建立 `Av.Tabs.Tests` 项目（参照 `Av.Button.Tests` / `Av.Slider.Tests`），以下用例清单 ≥14 个：

| # | 用例 | 预期 |
|---|------|------|
| 1 | 属性默认值 | `ItemsSource=null` / `SelectedIndex=-1` / `SelectedItem=null` / `Position=Top` / `Variant=Line` / `Closable=false` / `AddButton=false` / `LazyLoad=false` / `IsScrollable=false` / `Size=MD` / `HeaderPath=null` |
| 2 | `SelectedIndex` 双向同步 | 设 `SelectedIndex=2` → `SelectedItem==Items[2]`；设 `SelectedItem=Items[1]` → `SelectedIndex==1` |
| 3 | `SelectedIndex` 越界 | `-5` / `>= Count` → 忽略并回滚（不抛异常，值不变） |
| 4 | `SelectedIndex=-1` 无选中 | `SelectedItem=null`；全部容器 `IsSelected=false`；内容区清空 |
| 5 | ItemsSource 映射 string | `ItemsSource={"A","B"}` → 容器 0 `Header=="A"` 且 `Content=="A"` |
| 6 | ItemsSource 映射对象 + HeaderPath | 对象含 `Name="X"`，`HeaderPath="Name"` → `Header=="X"`、`Content==对象` |
| 7 | 无 HeaderPath 回退 | 对象无 HeaderPath → `Header==ToString()` |
| 8 | ItemsSource 直用 AvTabItem | 集合含 `AvTabItem(Header="H", IsClosable=false)` → 容器即该项，属性保留 |
| 9 | ItemsSource 替换 | 换新集合 → 容器重建；原 `SelectedIndex` 在新范围内保持，越界则钳制 |
| 10 | Position 伪类 | `Top/Right/Bottom/Left` → 对应 `:position-*` 唯一生效；Left 时键盘 ↑↓ 生效 |
| 11 | Variant 伪类 + InkBar 可见性 | `Line/Segment` → `:variant-*` 唯一生效且 `PART_InkBar` 可见；`Card` → InkBar 隐藏 |
| 12 | 指示条动画参数 | 模板应用 + 选中 index=1 → InkBar `Width==Items[1].Bounds.Width`、`TranslateX==offset`（动画终点断言；首帧直跳） |
| 13 | Size 伪类 | `SM/MD/LG` → `:size-*` 唯一生效，项 Height 取对应令牌值 |
| 14 | 关闭选中相邻（右侧优先） | `Closable=true`，选中 1，关闭 1 → `SelectedIndex==2`；关闭 2 → `SelectedIndex==1` |
| 15 | 关闭最后一个 | 仅 1 项且关闭 → `SelectedIndex==-1`、容器移除 |
| 16 | TabClosed 取消 | `e.Cancel=true` → 标签保留、选中不变、无 `SelectionChanged` |
| 17 | TabClosed 正常 | 未取消 → 标签移除 + `SelectionChanged` 触发 |
| 18 | AddButton | 点击 `PART_AddButton` → `AddRequested` 触发；`AddButton=false` 时按钮不可见 |
| 19 | 键盘导航 | → 选中下一项、← 上一项、Home/End；`Position=Left` 时 ↑↓；到头停止不循环；跳过 `IsDisabled` 项 |
| 20 | Delete 关闭当前 | `Closable=true` 且项 `IsClosable` → Delete 触发关闭流程；`Closable=false` → 无操作 |
| 21 | LazyLoad | `LazyLoad=true`：首次选中前内容视觉树不存在；选中后存在且再切回不重建（缓存） |
| 22 | 禁用项 | `IsDisabled=true`：点击不选中、关闭按钮不可用、键盘导航跳过、`:disabled` 生效 |

---

## 18. Demo 区规划

Demo 位于 `Design/Views/TabsDemo/`（`TabsDemoView.axaml` + `TabsDemoViewModel.cs`，Task E3.3 落地路由注册 + 侧边栏入口「Tabs 标签页」）。**共 12 区**，覆盖全部公开属性：

| 区 | 标题 | 覆盖内容 |
|----|------|----------|
| 1 | 基础用法 | ItemsSource（string 列表）+ 受控 `SelectedIndex` 显示；Line/Top/MD 默认组合 |
| 2 | 变体切换 | 单选按钮切换 `Variant`（Line/Card/Segment）同源数据，观察指示条/胶囊差异 |
| 3 | 位置四向 | 单选按钮切换 `Position`（Top/Right/Bottom/Left），观察布局与指示条方位 |
| 4 | 尺寸三档 | 单选按钮切换 `Size`（SM/MD/LG） |
| 5 | 可关闭标签 | `Closable=true` + 关闭按钮，观察自动选中相邻标签与 `TabClosed` 日志 |
| 6 | 添加按钮 | `AddButton=true` + `AddRequested` 动态追加标签（VM 侧操作 ItemsSource） |
| 7 | 延迟加载 | `LazyLoad=true`，日志输出内容实例化时机（首次选中才出现） |
| 8 | 键盘交互 | 提示 ← → / Home / End / Delete / Ctrl+Tab；Label 说明文字 |
| 9 | 禁用项 | `IsDisabled` 混合（禁用的标签置灰、不可选中/关闭） |
| 10 | 受控绑定 | ViewModel `SelectedIndex` / `SelectedItem` 双向绑定 + 显示当前值 |
| 11 | 滚动溢出 | `IsScrollable=true` + 20 个标签，横向滚动、选中自动滚动到可视区 |
| 12 | XAML 声明 + 图标 | 无 ItemsSource，直接声明 `AvTabItem`（Header + Icon + 自定义 Content） |

> FormItem 集成区**不规划**（[§16](#16-与-formitem-集成契约)：Tabs 为导航容器，无表单值语义）。

---

## 19. 迁移指南

### 从 Avalonia 原生 TabControl 迁移

```xml
<!-- ❌ 旧代码：Avalonia TabControl -->
<TabControl SelectedIndex="0">
    <TabItem Header="首页"><TextBlock Text="首页内容" /></TabItem>
    <TabItem Header="组件"><TextBlock Text="组件内容" /></TabItem>
</TabControl>

<!-- ✅ 新代码：AvTabs -->
<tabs:AvTabs SelectedIndex="0">
    <tabs:AvTabItem Header="首页"><TextBlock Text="首页内容" /></tabs:AvTabItem>
    <tabs:AvTabItem Header="组件"><TextBlock Text="组件内容" /></tabs:AvTabItem>
</tabs:AvTabs>
```

| 场景 | TabControl / TabItem | AvTabs / AvTabItem |
|------|----------------------|--------------------|
| 位置 | 无（固定顶部） | `Position`：Top/Right/Bottom/Left |
| 视觉 | 默认卡片 | `Variant`：Line/Card/Segment（含滑动动画） |
| 尺寸 | 自定义样式 | `Size`：SM/MD/LG |
| 数据源 | `ItemsSource` + Header 模板 | `ItemsSource` + `HeaderPath` / string / AvTabItem 直用 |
| 关闭标签 | 需自行实现 | `Closable` + `IsClosable` + `TabClosed`（可取消） |
| 添加标签 | 需自行实现 | `AddButton` + `AddRequested` |
| 选中事件 | `SelectionChanged` | `SelectionChanged`（语义一致） |
| 延迟加载 | `Content` 懒加载需自行控制 | `LazyLoad` |
| 滚动 | 需自行包裹 ScrollViewer | `IsScrollable` |

### 从 WPF TabControl 迁移

- 属性名映射：`SelectedIndex` 一致；`TabItem.Header` 一致；`TabItem.IsSelected` 在 Av 侧为只读（由 `AvTabs` 维护）；
- 事件：WPF `SelectionChanged` / `TabControl` 无内置可取消关闭事件 → 用 `TabClosed`。

---

## 20. 常见问题

### Q1：如何关闭标签时提示确认？

订阅 `TabClosed` 事件并取消：

```csharp
tabs.TabClosed += (s, e) =>
{
    if (e.Tab?.Header is string h && MessageBox.Show($"关闭「{h}」？", "确认") != DialogResult.OK)
        e.Cancel = true;   // 取消关闭，标签保留
};
```

### Q2：AddButton 点击后如何真正添加标签？

`AddRequested` 只负责通知，业务侧处理：

```csharp
tabs.AddRequested += (s, e) => Items.Add($"新标签 {Items.Count + 1}");
```

### Q3：为什么关闭后选中的是右侧的标签？

设计如此：关闭当前标签后**优先选中右侧相邻**（更接近用户视觉流向），无右侧才选左侧；最后一个被关闭则无选中（`SelectedIndex=-1`）。若需改选左侧，可自行在 `TabClosed` 中先取消再设置 `SelectedIndex`。

### Q4：Segment 变体为什么是"白胶囊 + 主色文字"而不是"主色胶囊 + 白字"？

受通用画布规则（`GenericComponentBrushRule`）表达力限制：该规则无法派生"彩色实底上的白色前景文字"，因此采用 iOS 风格（灰轨道 + 白胶囊 + 主色文字），对比度与观感均达标（见 [§10.3](#103-画刷推导表genericcomponentbrushrule-自动映射无手写-rule) 设计说明）。如需主色胶囊，可补一个具体 `TabsRule` 覆盖（主题系统文档 §5 特例处理）。

### Q5：数据源对象太多，标签溢出怎么办？

`IsScrollable=true` 启用横向滚动，选中项自动滚动到可视区域；指示条位移与滚动偏移天然同步（[§12](#12-指示条滑动动画机制)）。

### Q6：ItemsSource 是只读集合时关闭标签会怎样？

关闭按钮仍可用（`Closable && IsClosable` 判定与数据源可变性无关）：组件从 `Items` 移除对应容器，数据源集合本身不修改。若数据源需同步删除，请使用可变 `IList`。

### Q7：如何让某个标签永不可关闭/永远禁用？

XAML 声明式：`<tabs:AvTabItem Header="首页" IsClosable="False" />` 或 `IsDisabled="True"`。数据源场景可在 `PrepareContainerForItemOverride` 后按数据特征设置（或直接让数据项是 `AvTabItem`）。

---

## 21. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.0 | 2026-08-12 | 初始文档（Task E3.1）：21 章结构，17 属性 / 3 枚举 / 3 路由事件 / 48 主题令牌 / 12 PART / 14 伪类 / 22 测试用例 / 12 Demo 区；确定 Segment 白胶囊设计决策与指示条动画机制 |
