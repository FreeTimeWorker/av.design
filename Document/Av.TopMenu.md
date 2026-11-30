# Av.TopMenu 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-08-12
> **状态**: 已完成（Task E4.1）
> **相关任务**: `组件开发后续计划.md` § Phase E · 组件 E4 · Task E4.1（本文档）~ E4.2
> **参考蓝本**: [Av.NavMenu.md](./Av.NavMenu.md)（数据模型 / 属性语义 / 21 章结构）/ [Av.Drawer.md](./Av.Drawer.md)（21 章结构）/ [Av.Tooltip.md](./Av.Tooltip.md)（弹层）
> **主题规则**: `主题系统-通用组件规则.md`（GenericComponentBrushRule 自动推导，**无需手写 Rule**）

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
11. [数据模型（复用 NavMenu）](#11-数据模型复用-navmenu)
12. [交互模式与弹出时序](#12-交互模式与弹出时序)
13. [与 NavMenu 的对比差异](#13-与-navmenu-的对比差异)
14. [与 Ant Design Menu / Element Plus Menu 对比](#14-与-ant-design-menu--element-plus-menu-对比)
15. [无障碍（Accessibility）](#15-无障碍accessibility)
16. [路由集成契约](#16-路由集成契约)
17. [单元测试矩阵](#17-单元测试矩阵)
18. [Demo 区规划](#18-demo-区规划)
19. [迁移指南](#19-迁移指南)
20. [常见问题](#20-常见问题)
21. [版本历史](#21-版本历史)

---

## 1. 概述

`Av.TopMenu` 程序集提供**顶部水平导航菜单**组件。核心类型：

- **`AvTopMenu`**：菜单主控件，继承自 `TemplatedControl`，命名空间 `Av.TopMenu.Controls`。接收层级数据源（`IHierarchicalMenuItem`，**复用自 Av.NavMenu**），一级项水平排列，带子级的一级项通过 **Popup 弹出面板**展示子菜单（`Trigger=Hover` 悬停展开 / `Trigger=Click` 点击展开），子菜单支持多级级联。全部样式走 `DynamicResource` 支持主题热切换。
- **`AvTopMenuItem`**：菜单项容器控件（呈现层），由 `AvTopMenu` 创建，负责渲染图标/标题/展开箭头并驱动伪类。一级项与弹出面板内的子级项复用同一控件（`:root` / `:sub` 伪类区分两种形态）。
- **`IHierarchicalMenuItem`** / **`NavMenuItem`** / **`MenuFlattener`**：**直接复用 Av.NavMenu 程序集**（ProjectReference），不复制、不另设计模型（见 §11）。

> **与 NavMenu 的关系**：NavMenu 是**垂直侧边栏**（Inline 点击内联展开 / Vertical 悬停飞出，支持折叠图标条）；TopMenu 是**水平顶栏**（一级项横排，子菜单统一走 Popup 弹出，悬停/点击两种触发方式）。两者共享同一套数据模型与选中/展开语义，差异清单见 §13。

### 核心能力

- **多级层级数据**：任意深度，直接复用 `IHierarchicalMenuItem`（Key/Title/Icon/Children/IsDisabled/IsVisible/Command/CommandParameter/Tag）
- **水平布局**：一级项横排；带子级的一级项右侧显示箭头（指向下方）
- **两种触发方式**：`Trigger=Hover` 悬停延迟展开（默认）/ `Trigger=Click` 点击开合，二者均支持多级级联 Popup（右侧飞出）
- **选中态**：`SelectedKey` 双向绑定 + `SelectionChanged` 事件 + `AutoExpandParent` 程序化选中自动展开弹出链
- **弹出状态**：`OpenKeys` 双向绑定（单一弹出链：同一时刻至多一条「根 → 最深层」路径），展开/折叠 diff 事件
- **键盘全导航**：←→ 移动一级项、Enter 展开/选中、↓/→ 进入子菜单、↑↓ 面板内导航、←/Esc 关闭弹出并回退、Home/End
- **命令执行**：菜单项可携带 `ICommand`，点击/键盘确认自动执行（参数 = `CommandParameter ?? 项自身`）
- **主题动态切换**：所有画刷/尺寸/动画通过 `DynamicResource` 引用，颜色由 `GenericComponentBrushRule` 按命名约定自动推导
- **ReducedMotion**：`ThemeManager.MotionScale == 0` 时弹出淡入动画跳变、悬停延迟归零

### 视觉概览

```
┌──────────────────────────────────────────────────────────────┐
│  PART_Root（容器背景/边框/圆角）                                │
│  ┌──────────┬───────────────┬───────────┬──────────┐         │
│  │ ◉ 首页    │ ▣ 组件    [▾]  │ ⚙ 系统    [▾] │ ★ 关于    │ ← 一级项横排 │
│  └──────────┴───────┬───────┴─────┬─────┴──────────┘         │
└──────────────────────┼────────────┼──────────────────────────┘
                       ▼            ▼
              ┌──────────────┐  ┌──────────────┐
              │ Popup(根级)   │  │ Popup(级联)   │
              │  用户管理     │  │  角色权限     │  ← 多级嵌套
              │  权限管理 [▸] │──▶│  数据权限     │
              │  菜单管理     │  │  操作日志     │
              └──────────────┘  └──────────────┘
```

---

## 2. 属性列表

### 2.1 AvTopMenu 数据与状态属性

| 属性名 | 类型 | 默认值 | 绑定模式 | 说明 |
|--------|------|--------|----------|------|
| `ItemsSource` | `IEnumerable<IHierarchicalMenuItem>?` | `null` | OneWay | 层级菜单数据源（根集合）。为 null 或空时显示空容器（`HasItems=false`） |
| `SelectedKey` | `string?` | `null` | TwoWay | 当前选中项的唯一标识。指向不可见键时按 §12.5 边界规则回退（与 NavMenu §12.5 语义一致） |
| `OpenKeys` | `IEnumerable<string>?` | `null` | TwoWay | 弹出链的 Key 集合（单一链：根 → 最深层路径）。内部维护 `HashSet<string>`；用户展开/折叠时写回；外部变更时全量替换并重建弹出链。接受 `ObservableCollection<string>` 等可写集合 |
| `ThemeMode` | `NavigationThemeMode` | `Auto` | OneWay | 菜单明暗主题：`Auto` 跟随全局 `ThemeManager`；`Light`/`Dark` 强制覆盖（仅作用于菜单自身表面，不改变全局）。**类型复用 Av.NavMenu 的 `NavigationThemeMode`** |

> ⚠️ **避坑说明**：与 NavMenu 相同，任务原定属性名 `Theme` 被 Avalonia 12 基类 `Control.Theme`（类型 `ControlTheme?`）占用，故命名为 **`ThemeMode`**（§2.1 语义与 NavMenu 完全一致）。

### 2.2 AvTopMenu 交互属性

| 属性名 | 类型 | 默认值 | 绑定模式 | 说明 |
|--------|------|--------|----------|------|
| `Trigger` | `TopMenuTrigger` | `Hover` | OneWay | 一级菜单展开方式：`Hover` 悬停延迟展开（移出「项 + 面板」区域延迟关闭）/ `Click` 点击开合（再点收起或点击外部关闭）。通过 `:trigger-hover` / `:trigger-click` 伪类切换样式分支 |
| `AutoExpandParent` | `bool` | `true` | OneWay | 程序化选中深层节点时是否自动打开其全部祖先的子菜单弹出（把祖先 Key 并入 `OpenKeys` 并重建弹出链）。参照 NavMenu 同名属性 |

### 2.3 继承且被组件语义化的属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Height` | `double`（继承 `Layoutable.Height`） | `Av.Double.TopMenu.Height`(40) | 菜单栏高度。**不重声明**，复用基类属性；模板 Setter 提供令牌默认值，用户显式设置时以用户为准 |
| `Background` | `IBrush?` | `Av.Brush.TopMenu.Background` | 菜单容器背景 |
| `BorderBrush` | `IBrush?` | `Av.Brush.TopMenu.Border` | 菜单容器边框 |
| `CornerRadius` | `CornerRadius` | `Av.Corner.TopMenu` | 菜单容器圆角 |
| `BorderThickness` | `Thickness` | `0` | 菜单容器边框厚度（结构性零值，未在 toml 声明，避免 ThemeKeyAuditor 误报） |

### 2.4 只读派生属性（DirectProperty）

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `HasItems` | `bool` | `ItemsSource` 非空且含至少一个可见项 |
| `SelectedItem` | `IHierarchicalMenuItem?` | 由 `SelectedKey` 反查到的原始数据项；无效键时为 `null` |

---

## 3. 枚举类型

### 3.1 TopMenuTrigger（本组件新增）

```csharp
// Enums/TopMenuTrigger.cs
namespace Av.TopMenu.Enums;

/// <summary>
/// TopMenu 一级菜单展开触发方式。
/// </summary>
public enum TopMenuTrigger
{
    /// <summary>悬停触发：指针悬停父项（延迟）展开子菜单，移出「项 + 面板」区域延迟关闭（默认）</summary>
    Hover,

    /// <summary>点击触发：点击父项展开/收起，点击外部（Light Dismiss）或再次点击收起</summary>
    Click
}
```

### 3.2 NavigationThemeMode（复用 NavMenu）

**类型复用** `Av.NavMenu.Enums.NavigationThemeMode`（`Auto` / `Light` / `Dark`），语义与 NavMenu §3.2 完全一致：`Auto` 跟随全局主题热切换；`Light`/`Dark` 仅覆盖菜单自身表面（模板通过 `:theme-light` / `:theme-dark` 伪类切换资源引用），不影响全局主题与其他组件。

### 3.3 NavMenuSelectionSource（复用 NavMenu）

**类型复用** `Av.NavMenu.Enums.NavMenuSelectionSource`（`User` / `Keyboard` / `Programmatic`），供 `SelectionChanged` 事件消费方区分交互路径。

---

## 4. 路由事件

### AvTopMenu 路由事件

| 事件名 | 路由策略 | 事件数据类型（复用 NavMenu） | 说明 |
|--------|----------|------------------------------|------|
| `SelectionChanged` | Bubble | `NavMenuSelectionChangedEventArgs` | 选中项变化后触发（含初始化为 null 的场景）。携带旧/新 Key、选中项、来源 |
| `OpenKeysChanged` | Bubble | `NavMenuOpenKeysChangedEventArgs` | 弹出链集合变化后触发。携带新增/移除的 Key 列表（程序化整集合替换时按 diff 计算） |
| `SubMenuOpened` | Bubble | `NavMenuSubMenuEventArgs` | 某父项子菜单弹出打开后触发（含程序化打开） |
| `SubMenuClosed` | Bubble | `NavMenuSubMenuEventArgs` | 某父项子菜单弹出关闭后触发 |

> **事件参数全部复用 Av.NavMenu.Events 的类型**，消费方可用同一套事件参数同时处理 NavMenu 与 TopMenu。

---

## 5. 主题资源令牌

> 颜色由 `GenericComponentBrushRule` 按命名约定**自动推导**（见 `主题系统-通用组件规则.md` §3），本表 "Light/Dark 默认" 为推导结果，无需手写 Rule。模板引用键必须与 §10 topmenu.toml 声明完全一致（ThemeKeyAuditor 闭环）。

### 5.1 画刷令牌（Av.Brush.TopMenu.*，20 个）

| 令牌键 | 类型 | Light 推导 | Dark 推导 | 说明 |
|--------|------|-----------|----------|------|
| `Av.Brush.TopMenu.Background` | SolidColorBrush | `palette:Neutral:0` | `palette:Neutral:800` | 容器背景 |
| `Av.Brush.TopMenu.Border` | SolidColorBrush | `palette:Neutral:300` | `palette:Neutral:600` | 容器边框 |
| `Av.Brush.TopMenu.Item.Foreground` | SolidColorBrush | `palette:Neutral:900` | `palette:Neutral:50` | 菜单项文字 |
| `Av.Brush.TopMenu.Item.Icon` | SolidColorBrush | `palette:Neutral:300` | `palette:Neutral:600` | 菜单项图标 |
| `Av.Brush.TopMenu.Item.Arrow` | SolidColorBrush | `palette:Neutral:300` | `palette:Neutral:400` | 展开箭头（默认兜底） |
| `Av.Brush.TopMenu.Item.Bg.Hover` | SolidColorBrush | `palette:Neutral:200` | `palette:Neutral:700` | 项悬停背景 |
| `Av.Brush.TopMenu.Item.Bg.Pressed` | SolidColorBrush | `palette:Neutral:200` | `palette:Neutral:700` | 项按下背景 |
| `Av.Brush.TopMenu.Item.Focus` | SolidColorBrush | `palette:Primary:500` α0.5 | `palette:Primary:400` α0.5 | 键盘焦点环 |
| `Av.Brush.TopMenu.Item.Bg.Checked` | SolidColorBrush | `palette:Primary:500` | `palette:Primary:400` | 选中项填充背景 |
| `Av.Brush.TopMenu.Item.Bg.Checked.Hover` | SolidColorBrush | `palette:Primary:600` | `palette:Primary:300` | 选中项悬停背景（Checked + Hover 阶偏移） |
| `Av.Brush.TopMenu.Item.Check` | SolidColorBrush | `palette:Neutral:50` | `palette:Neutral:50` | 选中项文字（Primary 底上的浅色前景） |
| `Av.Brush.TopMenu.Item.Check.Icon` | SolidColorBrush | `palette:Neutral:50` | `palette:Neutral:50` | 选中项图标（同上） |
| `Av.Brush.TopMenu.Item.Foreground.Disabled` | SolidColorBrush | `palette:Neutral:300` α0.5 | `palette:Neutral:600` α0.5 | 禁用项文字 |
| `Av.Brush.TopMenu.Item.Icon.Disabled` | SolidColorBrush | `palette:Neutral:300` α0.5 | `palette:Neutral:600` α0.5 | 禁用项图标 |
| `Av.Brush.TopMenu.Popup.Background` | SolidColorBrush | `palette:Neutral:0` | `palette:Neutral:800` | 弹出面板背景 |
| `Av.Brush.TopMenu.Popup.Border` | SolidColorBrush | `palette:Neutral:300` | `palette:Neutral:600` | 弹出面板边框 |
| `Av.Brush.TopMenu.Popup.Shadow` | SolidColorBrush | `#1A000000` | `#1A000000` | 弹出面板阴影（固定键 Shadow） |

> 命名依据与 NavMenu §5.1 相同：容器 `Background`（→ Neutral 0/800）；项背景统一 `Bg` 段（→ Neutral 200/700 悬停底色）并叠加 `Checked` 状态（→ Primary）；选中前景用 `Check` 段（→ Neutral:50 反白）。**`Item.Bg.Checked` / `Item.Check` 不可互换**。弹出面板内子级项**复用** `Item.*` 键，不重复声明。

### 5.2 尺寸令牌（Av.Double.TopMenu.*，7 个）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Double.TopMenu.Height` | double | 40 | 菜单栏高度（模板 Setter 默认值） |
| `Av.Double.TopMenu.Item.Height` | double | 40 | 菜单项行高 |
| `Av.Double.TopMenu.Item.MinWidth` | double | 80 | 一级项最小宽度 |
| `Av.Double.TopMenu.Item.IconSize` | double | 16 | 菜单项图标尺寸 |
| `Av.Double.TopMenu.Item.ArrowSize` | double | 12 | 展开箭头尺寸 |
| `Av.Double.TopMenu.Popup.MinWidth` | double | 160 | 弹出面板最小宽度 |
| `Av.Double.TopMenu.Popup.MaxHeight` | double | 320 | 弹出面板最大高度（§3.6.5 弹出面板强制项） |

### 5.3 厚度令牌（Av.Thickness.TopMenu.*，5 个）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Thickness.TopMenu.Padding` | Thickness | 4,4,4,4 | 容器内边距 |
| `Av.Thickness.TopMenu.Item.Padding` | Thickness | 16,0,16,0 | 一级项水平内边距 |
| `Av.Thickness.TopMenu.Item.IconMargin` | Thickness | 0,0,8,0 | 图标与标题间距 |
| `Av.Thickness.TopMenu.Popup.Padding` | Thickness | 4,4,4,4 | 弹出面板内边距 |
| `Av.Thickness.TopMenu.Popup.Item.Padding` | Thickness | 12,0,12,0 | 弹出面板内子级项内边距 |

### 5.4 圆角令牌（Av.Corner.TopMenu.*，3 个）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Corner.TopMenu` | CornerRadius | 4 | 容器圆角 |
| `Av.Corner.TopMenu.Item` | CornerRadius | 4 | 菜单项圆角（悬停/选中底色） |
| `Av.Corner.TopMenu.Popup` | CornerRadius | 4 | 弹出面板圆角 |

### 5.5 动画令牌（Duration / Easing / Transition / BoxShadows）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Duration.TopMenu.Open` | Duration | 0:0:0.150 | 弹出面板淡入时长 |
| `Av.Duration.TopMenu.Close` | Duration | 0:0:0.100 | 弹出面板关闭时长（预留） |
| `Av.Duration.TopMenu.Hover` | Duration | 0:0:0.080 | 悬停展开/关闭延迟（ReducedMotion 时归零） |
| `Av.Easing.TopMenu.Open` | Easing | Decelerate (CubicOut) | 淡入缓动 |
| `Av.Easing.TopMenu.Close` | Easing | Accelerate (CubicIn) | 关闭缓动（预留） |
| `Av.Easing.TopMenu.Hover` | Easing | Linear | 项背景色过渡缓动 |
| `Av.Transition.TopMenu.Open` | Transition | `Opacity:SM:Decelerate` | 弹出面板淡入过渡 DSL |
| `Av.Transition.TopMenu.Close` | Transition | `Opacity:XS:Accelerate` | 弹出面板关闭过渡 DSL |
| `Av.Transition.TopMenu.Hover` | Transition | `Color:XS:Linear` | 项背景色过渡 DSL |
| `Av.BoxShadows.TopMenu.Popup` | BoxShadows | `0 2 8 0 #1A000000` | 弹出面板阴影 |

---

## 6. 模板结构

### 6.1 AvTopMenu 模板

```
AvTopMenu (TemplatedControl)
└── PART_Root (Border)                          ← 容器背景/边框/圆角
    └── PART_ItemsHost (StackPanel, 水平)       ← 一级项宿主（代码递归构建 AvTopMenuItem，IsRoot=true）
```

### 6.2 AvTopMenuItem 模板（容器控件，一级项与子级项共用）

```
AvTopMenuItem (TemplatedControl)
└── PART_ItemRoot (Border)                      ← 悬停/选中/焦点底色 + 圆角（:root 附加 MinWidth，:sub 使用面板内边距）
    └── Grid Columns="Auto,*,Auto"
        ├── PART_ItemIcon (ContentPresenter)    ← Col 0；Icon 渲染（默认分派，见 §6.3）
        ├── PART_ItemTitle (ContentPresenter)   ← Col 1；标题（Title）
        └── PART_ItemArrow (Path)               ← Col 2；展开箭头（:has-children 时可见）
```

> **子菜单弹出面板**：不在项模板内联，由 `AvTopMenu` 层统一管理——每个"一级父项 + 嵌套父项"在需要时通过 `Popup` 承载一组 `AvTopMenuItem`（`:sub` 形态）。根级弹出 `Placement=BottomEdgeAlignedLeft`（面板出现在一级项正下方）；级联弹出 `Placement=RightEdgeAlignedTop`（面板出现在父项右侧）。面板含 `MaxHeight` 绑定 `Av.Double.TopMenu.Popup.MaxHeight`（§3.6.5 强制项）。

### 6.3 默认图标分派

`PART_ItemIcon` 默认（无 `IconTemplate` 概念，本组件不提供模板属性）按 `Icon` 运行时类型分派：

| Icon 类型 | 渲染方式 |
|-----------|----------|
| `Geometry` | `<Path Data="{Binding Icon}" .../>`，前景 `Av.Brush.TopMenu.Item.Icon` |
| `string` | `<TextBlock Text="{Binding Icon}" .../>`，前景同上 |
| `IImage` / `IBitmap` | `<Image Source="..."/>` |
| 其他/null | 不渲染图标 |

### 6.4 PART 常量定义

```csharp
// Controls/TopMenuParts.cs
public static class TopMenuParts
{
    public const string Root = "PART_Root";
    public const string ItemsHost = "PART_ItemsHost";
}

// Controls/TopMenuItemParts.cs
public static class TopMenuItemParts
{
    public const string ItemRoot = "PART_ItemRoot";
    public const string ItemIcon = "PART_ItemIcon";
    public const string ItemTitle = "PART_ItemTitle";
    public const string ItemArrow = "PART_ItemArrow";
}
```

### 6.5 代码分文件规则（Task E4.2 执行）

- `Controls/AvTopMenu.cs`：AvaloniaProperty 声明 + 构造 + 静态构造（AddClassHandler）+ 路由事件
- `Controls/AvTopMenu.Properties.cs`：属性访问器 + 伪类（`:trigger-*` / `:theme-*` / `:has-items`）+ ThemeMode 解析
- `Controls/AvTopMenu.Selection.cs`：选中逻辑 + OpenKeys 同步 + 点击/悬停入口
- `Controls/AvTopMenu.Interaction.cs`：OnApplyTemplate / PART 挂载 / 项工厂 / 键盘协议 / 弹出面板管理
- `Controls/AvTopMenuItem.cs`（+ `.Interaction.cs`）：项容器（IsRoot/Depth/IsOpen/IsSelected + 伪类 + 指针输入）
- `Enums/`：`TopMenuTrigger`（唯一新增类型）

---

## 7. 伪类映射

### 7.1 AvTopMenu 伪类

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:trigger-hover` | `Trigger == Hover` | 悬停展开分支（默认） |
| `:trigger-click` | `Trigger == Click` | 点击展开分支 |
| `:theme-light` / `:theme-dark` | `ThemeMode` 解析结果（Auto 按全局解析后置位） | 切换明暗资源引用 |
| `:has-items` | `HasItems == true` | 显示项宿主 |

### 7.2 AvTopMenuItem 伪类

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:root` | `IsRoot == true`（一级项） | 一级项形态：MinWidth 令牌 + 一级内边距；箭头默认指向下（0°） |
| `:sub` | `IsRoot == false`（弹出面板内子级项） | 子级项形态：面板内边距；箭头默认指向右（90°） |
| `:selected` | 该项 Key == `SelectedKey` | 选中填充背景 + 反白文字/图标 |
| `:pointerover` | 指针悬停（Avalonia 原生伪类） | 悬停背景（`:selected` 时叠加为选中悬停背景） |
| `:pressed` | 按下 | 按下背景 |
| `:has-children` | `Children` 非空 | 显示展开箭头 |
| `:leaf` | 无子级 | 隐藏展开箭头，标题占满行宽 |
| `:open` | 该项子菜单弹出打开中 | 箭头旋转（`:root` 0°→180° 指向上下翻转；`:sub` 90°→0° 指向下；Fluent 实心几何居中于 Path，旋转零偏移） |
| `:disabled` | `IsDisabled == true` | 禁用文字/图标色 + 不可交互 |
| `:focus` | 键盘焦点（Avalonia 原生） | 焦点环（`Av.Brush.TopMenu.Item.Focus`） |

---

## 8. 键盘交互

焦点模型：**根级焦点**在一级项之间移动（跳过禁用）；**面板内焦点**在当前弹出面板的项之间移动（跳过禁用）。弹出链打开时按键由面板自身处理（焦点在面板内，事件不冒泡到菜单容器）。

### 8.1 根级（焦点在一级项上，无弹出打开）

| 按键 | 行为 |
|------|------|
| `←` / `→` | 焦点移动到上一个/下一个一级项（跳过 `IsDisabled`） |
| `→`（有子级） | 展开子菜单弹出（焦点移入面板首个可聚焦项） |
| `↓` | 当前项有子级 → 展开子菜单弹出（焦点移入面板首项） |
| `Enter` | 当前项有子级 → 展开子菜单弹出；叶子 → 选中（`SelectedKey`，Source=Keyboard）+ 执行 `Command` |
| `Home` / `End` | 焦点移到第一个/最后一个一级项 |
| `Esc` | 无弹出时无操作 |

### 8.2 面板内（焦点在子菜单项上）

| 按键 | 行为 |
|------|------|
| `↑` / `↓` | 焦点移动到上一个/下一个同级项（跳过 `IsDisabled` 与隐藏项） |
| `→` / `Enter` | 当前项有子级 → 打开级联弹出（焦点移入）；叶子 → 选中并关闭整条弹出链 |
| `←` / `Esc` | 关闭当前弹出，焦点回到父级锚点（若外层弹出仍开）或根级锚点 |
| `Home` / `End` | 焦点移到面板第一个/最后一个可聚焦项 |

### 8.3 弹出链打开但焦点在根级（如 Click 模式点击父项后焦点未移入）

`Esc` / `←` 关闭整条弹出链；其余按键不响应（避免与面板内键盘冲突）。

---

## 9. 焦点链

1. 菜单容器 `Focusable=true`，`Tab` 进入菜单时焦点落在**当前选中的一级项**（无选中项时落在第一个可聚焦一级项）。
2. 一级项之间 `←→` 导航不跳出菜单。
3. 键盘（`↓`/`→`/`Enter`）打开弹出时，焦点移入面板首个可聚焦项（焦点环 = 键盘操作指示）；**悬停 / 点击打开不抢占焦点**（避免面板首项一打开就带 `:focus` 描边框）——弹出开着且焦点仍在链外/根级时，按 `↓`/`→`/`Enter` 进入面板首项；`Tab` 移出弹出或点击外部（Light Dismiss）时弹出关闭。
4. 弹出关闭时恢复焦点：级联关闭 → 外层锚点；整链关闭 → 根级锚点。
5. 控件卸载 / `ItemsSource` 重建时清除内部焦点缓存。
6. 焦点离开弹出面板且不在弹出链内（`LostFocus` + 焦点检查）→ 自动关闭整链。

---

## 10. 主题 token

### topmenu.toml 完整结构（Task E4.2 落盘内容）

```toml
# Themes/tokens/topmenu.toml
# TopMenu scoped visual states（Av.Brush.TopMenu.* / Av.Double.TopMenu.* / ...）
# 颜色由 GenericComponentBrushRule 按命名约定自动推导，无需手写 Rule

# ---- 画刷（20 个 state）----
[[tokens]]
name = "TopMenu"
scoped = true
states = [
  # 容器（2）
  "Background",
  "Border",
  # 菜单项基础（3）
  "Item.Foreground",
  "Item.Icon",
  "Item.Arrow",
  # 菜单项交互（3）
  "Item.Bg.Hover",
  "Item.Bg.Pressed",
  "Item.Focus",
  # 菜单项选中（4）
  "Item.Bg.Checked",
  "Item.Bg.Checked.Hover",
  "Item.Check",
  "Item.Check.Icon",
  # 菜单项禁用（2）
  "Item.Foreground.Disabled",
  "Item.Icon.Disabled",
  # 子菜单弹出面板（3）
  "Popup.Background",
  "Popup.Border",
  "Popup.Shadow"
]

# ---- 尺寸（7 个 double）----
[[tokens]]
name = "Double"
kind = "double"
values = [
  "TopMenu.Height=40",
  "TopMenu.Item.Height=40",
  "TopMenu.Item.MinWidth=80",
  "TopMenu.Item.IconSize=16",
  "TopMenu.Item.ArrowSize=12",
  "TopMenu.Popup.MinWidth=160",
  "TopMenu.Popup.MaxHeight=320"
]

# ---- 厚度（5 个 thickness）----
[[tokens]]
name = "Thickness"
kind = "thickness"
values = [
  "TopMenu.Padding=4,4,4,4",
  "TopMenu.Item.Padding=16,0,16,0",
  "TopMenu.Item.IconMargin=0,0,8,0",
  "TopMenu.Popup.Padding=4,4,4,4",
  "TopMenu.Popup.Item.Padding=12,0,12,0"
]

# ---- 圆角（3 个 radius）----
[[tokens]]
name = "Corner"
kind = "radius"
values = [
  "TopMenu=4",
  "TopMenu.Item=4",
  "TopMenu.Popup=4"
]

# ---- 动画时长（3 个 duration）----
[[tokens]]
name = "Duration"
kind = "duration"
values = [
  "TopMenu.Open=0:0:0.150",
  "TopMenu.Close=0:0:0.100",
  "TopMenu.Hover=0:0:0.080"
]

# ---- 动画缓动（3 个 easing）----
[[tokens]]
name = "Easing"
kind = "easing"
values = [
  "TopMenu.Open=Decelerate",
  "TopMenu.Close=Accelerate",
  "TopMenu.Hover=Linear"
]

# ---- 过渡动画 DSL（3 个 transition）----
[[tokens]]
name = "Transition"
kind = "transition"
values = [
  "TopMenu.Open=Opacity:SM:Decelerate",
  "TopMenu.Close=Opacity:XS:Accelerate",
  "TopMenu.Hover=Color:XS:Linear"
]

# ---- 阴影（1 个 boxshadow）----
[[tokens]]
name = "BoxShadows"
kind = "boxshadow"
values = ["TopMenu.Popup=0 2 8 0 #1A000000"]
```

### keys.toml 接入（由主 agent 统一集成，本任务不修改 keys.toml）

在 `Themes/keys.toml` 顶部 include 区**按字母序**插入（`tabs` 之后）：

```toml
#include "tokens/tabs.toml"
#include "tokens/topmenu.toml"   # ← 新增（主 agent 集成）
```

### 主题接入检查清单（对照计划 §3.6 / §8.2）

| 检查项 | 本组件结论 |
|--------|-----------|
| 3.6.1 tokens/topmenu.toml 存在 | ✅ 本文件 §10 目标结构即落盘内容（`Themes/tokens/topmenu.toml` 已创建） |
| 3.6.2 keys.toml include | ⏳ **待主 agent 集成**（`Themes/keys.toml` 属严禁修改清单，include 行由集成方按字母序追加） |
| 3.6.3 SemanticRule | **无需**——`GenericComponentBrushRule` 接管（§5.1 已逐键验证推导结果） |
| 3.6.4 模板键名一致 | ✅ 模板引用必须与 §5/§10 键名逐一相同（ThemeKeyAuditor 启动审计闭环） |
| 3.6.5 弹出面板 MaxHeight | ✅ `Av.Double.TopMenu.Popup.MaxHeight=320`，弹出面板必绑 |
| 8.2 伪类完整性 | ✅ `:selected`/`:open`/`:root`/`:sub`/`:trigger-*`/`:theme-*` 全部有对应选择器 |

---

## 11. 数据模型（复用 NavMenu）

> **本组件不新增任何数据模型文件**，全部复用 Av.NavMenu 程序集（`Av.TopMenu.csproj` 中 `ProjectReference ..\Av.NavMenu\Av.NavMenu.csproj`）：

| 类型 | 出处 | 用途 |
|------|------|------|
| `IHierarchicalMenuItem` | `Av.NavMenu.Models` | 层级菜单数据接口（Key/Title/Icon/Children/IsDisabled/IsVisible/Command/CommandParameter/Tag），契约见 Av.NavMenu.md §11.1 |
| `NavMenuItem` | `Av.NavMenu.Models` | 可绑定默认实现（手写 INotifyPropertyChanged，组件库零依赖），契约见 Av.NavMenu.md §11.2 |
| `IHierarchicalMenuItemExtensions` | `Av.NavMenu.Models` | `HasChildren()` / `IsLeaf()` 扩展 |
| `FlatMenuItem` | `Av.NavMenu.Models` | 扁平化视图模型（Item/Parent/Depth/HasChildren/IsOpen） |
| `MenuFlattener` | `Av.NavMenu.Services` | `Flatten`（按 openKeys 展平可见项）/ `FlattenAll` / `FindByKey` / `FindNode` / `ResolveAncestorKeys` |

**复用方式**（与 NavMenu 相同的消费语义，契约见 Av.NavMenu.md §12）：

- **可见列表**：`MenuFlattener.Flatten(ItemsSource, _openKeys)` 产出当前可见项（根级 + 打开弹出链内的项），用于 `SelectedKey` 反查校验与 `HasItems` 判定；
- **选中反查**：`FindByKey(_flat, key)`——可见即选中；不可见时 `FindNode` 定位原始节点；
- **AutoExpandParent**：`ResolveAncestorKeys(ItemsSource, key)` 计算祖先 Key 集合并入 `OpenKeys`，随后重建弹出链使目标可见；
- **重复 Key / 隐藏项 / 禁用项边界**：与 NavMenu §12.5 完全一致（扁平化以首个为准 + Debug 警告；`IsVisible=false` 整树不可达；禁用项仍在扁平列表但不可选中/聚焦）。

**边界规则摘要**（行为与 NavMenu §12.5 逐条对齐）：

| # | 场景 | 行为 |
|---|------|------|
| ① | `ItemsSource` 为 null / 空 | 空容器；`HasItems=false`；`SelectedKey` 置 null 并触发 `SelectionChanged`（Source=Programmatic） |
| ② | `SelectedKey` 指向不可见键 | 键不存在 → 回退 null + 事件；存在但弹出未开且 `AutoExpandParent=true` → 自动打开祖先弹出链后选中 |
| ③ | `AutoExpandParent=false` 且程序化选中不可见项 | 保持 `SelectedKey` 不变，Debug 警告 |
| ④ | 重复 Key | 以首个为准 + Debug 警告 |
| ⑤ | `IsDisabled` 项 | 仍在扁平列表（鼠标可见），键盘跳过、点击不选中、命令不执行 |
| ⑥ | `OpenKeys` 含无效 Key | 忽略（不影响其他键） |

---

## 12. 交互模式与弹出时序

### 12.1 单一弹出链不变量

同一时刻**至多一条弹出链**：`OpenKeys` 恒为「根 → 最深层」路径（至多一个打开的根级 Key）。打开新的根级弹出前先关闭既有整链；级联弹出在父链之上叠加。

### 12.2 Trigger=Hover（悬停展开，默认）

- 指针悬停**有子级**的一级项 → 延迟 `Av.Duration.TopMenu.Hover`（80ms）后打开弹出面板（`Placement=BottomEdgeAlignedLeft`）；
- 悬停面板内**有子级**的项 → 延迟后打开级联面板（`Placement=RightEdgeAlignedTop`）；
- 指针移入「面板区域」→ 取消关闭计时；移出「锚点项 + 面板」区域 → 延迟关闭**整条链**；
- **不启用 Light Dismiss**（`IsLightDismissEnabled=false`）：覆盖层会铺满窗口并拦截命中，打开瞬间抢走锚点/菜单栏上的指针 → 锚点 PointerExited → 关闭 → 覆盖层消失 → 锚点重获悬停 → 重开，形成与鼠标无关的自持振荡（面板闪开闪合、展开箭头不停切换）。悬停模式开合完全由「锚点 + 面板」连续悬停驱动，不依赖点击外部关闭；
- 点击父项 = 显式切换（打开时点击收起）；点击叶子 = 选中 + 收起整链。

### 12.3 Trigger=Click（点击展开）

- 点击**有子级**的一级项 → 切换打开/收起（再点收起）；打开时点击其子级父项 → 切换其级联；
- 点击叶子 → 选中（`SelectedKey`，Source=User）+ 执行命令 + 收起整链；
- 点击外部（`IsLightDismissEnabled=true`）→ 收起整链（不恢复焦点）；
- 指针悬停不触发打开（仅悬停高亮）。

### 12.4 弹出面板规格（两种模式共用）

- `Placement`：根级 `BottomEdgeAlignedLeft` / 级联 `RightEdgeAlignedTop`，`PlacementTarget` = 锚点项；
- `MaxHeight` 绑定 `Av.Double.TopMenu.Popup.MaxHeight`（320）；阴影 `Av.BoxShadows.TopMenu.Popup`；`MinWidth` 绑定令牌；
- `IsLightDismissEnabled` 随触发模式：Click = `true`（点击外部关闭）+ `OverlayDismissEventPassThrough=false`；Hover = `false`（覆盖层会抢走锚点悬停，见 §12.2）；
- **弹层必须设置逻辑父级**（`((ISetLogicalParent)popup).SetParent(menu)`，关闭时解除）：无逻辑父级的代码创建 Popup 内容不会挂入窗口 overlay 宿主 → `IsOpen` 已置位但面板画不出来（2026-09-03 实机复现 + headless 对照实验实证；Dropdown/Tooltip 同款做法，与 Avalonia 内置 ToolTip.Open 一致）；
- 打开时面板淡入（`Av.Duration.TopMenu.Open` / `Av.Easing.TopMenu.Open`），ReducedMotion 时跳变；淡入在 `IsOpen=true` 之后启动（内容挂载后动画才有时钟驱动）；关闭无动画；
- 打开/关闭分别触发 `SubMenuOpened` / `SubMenuClosed`；同时同步 `OpenKeys`（§11 复用 NavMenu §12.4 同步协议：内部写回 `SetCurrentValue` + `_isSyncingOpenKeys` 防递归 + 折叠清理子孙键）。

### 12.5 ReducedMotion

`ThemeManager.MotionScale == 0` 时：弹出淡入直接跳变；悬停延迟归零（立即展开）。

---

## 13. 与 NavMenu 的对比差异

> 本组件与 NavMenu 共享数据模型与选中/展开语义，以下为**明确差异**（消费方迁移时对照本表）：

| 维度 | AvNavMenu（垂直侧边栏） | AvTopMenu（水平顶栏） |
|------|------------------------|----------------------|
| **布局轴向** | 垂直（一级项竖排，子级缩进） | **水平**（一级项横排，无缩进概念） |
| **子菜单承载** | `Mode=Inline` 容器内联占位（Height 动画）/ `Mode=Vertical` Popup 飞出，二选一 | **一律 Popup 弹出**，无内联模式（无 `Mode` 属性） |
| **一级项展开方式** | 点击（Inline）/ 悬停（Vertical）由 `Mode` 决定 | **`Trigger` 属性**：`Hover`（默认）/ `Click`，全局统一 |
| **弹出定位** | `RightEdgeAlignedTop`（右侧飞出） | 根级 `BottomEdgeAlignedLeft`（一级项正下方下拉）；级联 `RightEdgeAlignedTop`（右侧飞出） |
| **弹出链约束** | Vertical 模式可多链并存（多父项同时飞出） | **单一弹出链**：同一时刻至多一条「根 → 最深层」路径 |
| **键盘主轴** | ↑↓ 在扁平可见项间移动；←→ 展开/折叠/进出子级 | **←→ 移动一级项**；↓/Enter 进入子菜单；↑↓ 面板内导航；←/Esc 关闭弹出回退 |
| **折叠图标条** | `IsCollapsed` + `CollapsedWidth` + `:collapsed` | **无**（水平菜单不折叠） |
| **头部内容槽 / 折叠开关** | `Header` / `ShowCollapseToggle` + `PART_CollapseToggle` | **无**（纯菜单栏） |
| **项模板属性** | `ItemTemplate` / `IconTemplate`（DataTemplate 自定义） | **无**（图标走 §6.3 默认分派，保持轻量） |
| **缩进** | `IndentWidth`（子级逐层缩进） | 无（弹出面板内平铺） |
| **复用关系** | 数据模型 + 枚举 + 事件参数 + `MenuFlattener` 为**源头** | 全部**复用** NavMenu（`ProjectReference`），仅新增 `TopMenuTrigger` 枚举与控件本身 |
| **共有语义** | `SelectedKey` / `OpenKeys` / `ThemeMode` / `AutoExpandParent` / `SelectionChanged` / 边界规则 §12.5 | **完全一致**（同一套事件参数类型，消费方可共用处理器） |

**差异设计取舍**：
1. 取消 `Mode`（Inline/Vertical）二态——水平顶栏的行业惯例（Windows 菜单栏 / Ant Design horizontal）就是 Popup 下拉，Inline 内联在水平布局下没有视觉意义；
2. 弹出链约束为单链——水平菜单同一时刻只应展示一条路径，多链并存会造成锚点歧义（悬停 A 时再悬停 B，A 的链必须收起）；
3. 键盘主轴改为 ←→——水平布局中 ←→ 是自然移动轴，↑↓ 留给弹出面板内部导航。

---

## 14. 与 Ant Design Menu / Element Plus Menu 对比

| 维度 | Ant Design Menu (horizontal) | Element Plus Menu (horizontal) | AvTopMenu |
|------|-----------------------------|-------------------------------|-----------|
| 数据模型 | `items[]`（key/label/icon/children/disabled） | `MenuOption[]`（index/label/children/disabled） | 复用 `IHierarchicalMenuItem`（Key 必填，含 Command/Tag） |
| 触发方式 | `triggerSubMenuAction`（hover/click） | `trigger`（hover/click） | `Trigger=Hover/Click`（默认 Hover） |
| 弹出实现 | CSS 定位下拉 | Popper 下拉 | `Popup`（根级下拉 + 级联右飞），`MaxHeight` 令牌限高 |
| 选中模型 | `selectedKeys` | `model-value` | `SelectedKey` 单选 + `SelectionChanged` 事件 |
| 键盘导航 | 弱（Tab 可达，无完整协议） | 弱 | ←→ 一级项 / ↑↓ 面板内 / Enter 展开选中 / Esc 关闭 全协议（§8） |
| 命令绑定 | `onClick` 回调 | `select` 事件 | 项级 `ICommand`（参数=CommandParameter??项）+ 路由事件 |
| 主题 | CSS 变量 | SCSS 变量 | 令牌自动推导 + `ThemeMode` 明暗覆盖 |
| 多级嵌套 | 支持（级联） | 支持（级联） | 支持（任意深度级联弹出） |

**差异设计取舍**：选中视觉采用"Primary 实底填充 + 反白文字"（Material/Fluent 风格），与 NavMenu 保持一致（通用规则只能推导实色；如需 Ant 的"淡色 tint"需补 `TopMenuRule.cs` 覆盖，§10 检查清单已注明）。

---

## 15. 无障碍（Accessibility）

1. **语义角色**：容器 `AutomationProperties.AutomationId="TopMenu"` + `Role="menu"`；项 `Role="menuitem"`；弹出面板 `Role="menu"`。
2. **状态播报**：`aria-selected`（`:selected`）、`aria-expanded`（`:has-children` + `:open`）、`aria-disabled`（`:disabled`）。
3. **键盘可达**：全键盘协议见 §8，焦点环使用 `Av.Brush.TopMenu.Item.Focus`（对比度由 `DefaultContrastAdjuster` 保证，WCAG AA）。
4. **非颜色区分**：选中态 = 实底填充 + 反白文字 + 选中项文字加粗 `FontWeight=SemiBold`；禁用态 = 颜色变浅 + **键盘完全跳过** + 指针点击无响应（非仅靠颜色）。
5. **对比度**：正文/图标对比度符合 WCAG AA（4.5:1 / 3:1），由主题系统保证；`ThemeMode=Dark` 下同样走推导暗色值。
6. **ReducedMotion**：动画禁用见 §12.5，不影响功能。

---

## 16. 路由集成契约

> 与 NavMenu §16 完全一致：菜单项 `Tag` 携带路由字符串，选中后导航。

### 16.1 推荐模式（事件 + Tag 路由）

```csharp
// TopMenuDemoViewModel.cs（Demo 区 9 实现）
public partial class TopMenuDemoViewModel : ObservableObject
{
    private readonly Services.NavigationService? _navigationService;

    public TopMenuDemoViewModel() { }

    public TopMenuDemoViewModel(Services.NavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    [ObservableProperty]
    private string? _routeSelectedKey;

    public IReadOnlyList<IHierarchicalMenuItem> RouteMenuItems { get; } = new List<IHierarchicalMenuItem>
    {
        new NavMenuItem("r-1", "首页", new[]
        {
            new NavMenuItem("r-1-1", "主题演示") { Tag = Routes.ThemeDemo },
            new NavMenuItem("r-1-2", "动画演示") { Tag = Routes.AnimationDemo },
        }) { Icon = "◉" },
        new NavMenuItem("r-4", "设置") { Icon = "⚙", Tag = Routes.Settings },
    };

    // code-behind 转发（XAML 路由事件委托签名约束，参照 NavMenuDemo 模式）
    public void OnSelectionChanged(NavMenuSelectionChangedEventArgs e)
    {
        if (e.SelectedItem?.Tag is string route && _navigationService is not null)
        {
            _navigationService.NavigateTo(route);
        }
    }
}
```

```xaml
<av:AvTopMenu
    ItemsSource="{Binding RouteMenuItems}"
    SelectedKey="{Binding RouteSelectedKey}"
    SelectionChanged="OnRouteMenuSelectionChanged" />
```

### 16.2 推荐模式（命令驱动）

```csharp
new NavMenuItem("settings", "系统设置")
{
    Icon = "gear",
    Command = NavigateCommand,          // IAsyncRelayCommand<string>
    CommandParameter = Routes.Settings, // 参数 = 路由
    Tag = Routes.Settings,
};
```

### 16.3 初始化同步

页面加载时若 `SelectedKey` 指向深层页面（如刷新后恢复），依赖 `AutoExpandParent=true` 自动打开祖先弹出链（§12.5 ②）；Demo 区 9 同时演示"顶栏选中 ↔ 当前页面"双向一致。

---

## 17. 单元测试矩阵

> 项目：`Av.TopMenu.Tests`（参照 `Av.Button.Tests` 结构，**待后续 Task 落地**；本任务范围不含测试项目）。核心逻辑（数据模型/扁平化/边界规则）由 `Av.NavMenu.Tests` 覆盖，本组件测试聚焦控件行为。

| # | 用例 | 预期 |
|---|------|------|
| 1 | `TopMenuTrigger` 枚举值 | `Hover` / `Click` 两个值，默认 `Hover` |
| 2 | `ItemsSource` null / 空 | 空容器、`HasItems=false`、`SelectedKey` 回退 null + 事件（Source=Programmatic） |
| 3 | `SelectedKey` 双向（外部→内部） | 设置 `SelectedKey` → `SelectedItem` 反查正确；无效键回退 null 并触发事件 |
| 4 | `SelectedKey` 双向（内部→外部） | 点击叶子 → `SelectedKey` 写回绑定源（TwoWay），事件 `OldKey/NewKey/Source=User` 正确 |
| 5 | `AutoExpandParent` 打开弹出链 | 程序化选中深层节点 → 祖先 Key 并入 `OpenKeys` 且弹出链重建（目标可见） |
| 6 | `AutoExpandParent=false` 不可见选中 | `SelectedKey` 保持不变，输出警告（不抛异常） |
| 7 | `OpenKeys` 同步（内部→外部） | 打开弹出 → `OpenKeys` 增加锚点 Key；关闭 → 移除（含子孙清理）；diff 事件正确 |
| 8 | `OpenKeys` 同步（外部→内部）+ 无效键 | 外部替换生效；无效 Key 忽略；单一链约束（多根 Key 时只保留首个） |
| 9 | `Trigger=Hover` 悬停时序 | 悬停父项延迟打开；移出「项+面板」延迟关闭；进入面板取消关闭 |
| 10 | `Trigger=Click` 点击开合 | 点击父项展开、再点收起、点击叶子选中并收起整链、点击外部关闭 |
| 11 | 单一弹出链不变量 | 悬停切换根级父项 → 旧链关闭、新链打开（无重复面板） |
| 12 | 键盘 ←→ | 一级项间移动；跳过禁用项；`→` 有子级展开 |
| 13 | 键盘 Enter | 父项展开（焦点入面板首项）；叶子选中（Source=Keyboard）+ 命令执行 |
| 14 | 键盘 ↑↓ / ← / Esc（面板内） | 面板内导航跳过禁用；`←`/`Esc` 关闭当前面板并回退焦点 |
| 15 | 禁用项交互 | 点击不选中、命令不执行、键盘跳过（§11 边界⑤） |
| 16 | `ThemeMode` 切换 | `Light`/`Dark` 置位 `:theme-light`/`:theme-dark`；`Auto` 跟随全局（伪类断言） |
| 17 | `Trigger` 切换 | `:trigger-hover` / `:trigger-click` 伪类切换 |

---

## 18. Demo 区规划

> `Design/Views/TopMenuDemo/TopMenuDemoView.axaml + .axaml.cs + TopMenuDemoViewModel.cs` + 路由注册（`Routes.TopMenuDemo` / `RouteRegistry` / `AppShellView` 侧边栏，**由主 agent 集成**）。

| 区 | 标题 | 覆盖内容 |
|----|------|----------|
| 1 | 基础水平 | `Trigger=Hover`（默认）三层菜单，一级项横排 + 下拉弹出 + 级联，选中态 |
| 2 | 悬停展开 | `Trigger=Hover` 显式：延迟展开、移出关闭、进入面板保持、级联嵌套 |
| 3 | 点击展开 | `Trigger=Click`：点击父项开合、再点收起、点击叶子选中收起、点击外部关闭 |
| 4 | 选中态与事件 | `SelectedKey` 双向绑定 + `SelectionChanged` / `SubMenuOpened` / `SubMenuClosed` 事件卡 + `OpenKeys` 只读展示 + `AutoExpandParent` 开关 + 程序化选中深层节点 |
| 5 | 禁用与隐藏 | `IsDisabled` 视觉 + `IsVisible=false` 整树隐藏 |
| 6 | 键盘导航 | ←→ / ↓ / Enter / ↑↓ / Esc / Home / End 操作说明 + 焦点环展示 |
| 7 | 自定义图标 | `Icon=Geometry` / `string` 字体图标（§6.3 默认分派） |
| 8 | 主题切换 | `ThemeMode=Auto/Light/Dark` 对比 + 全局主题热切换联动 |
| 9 | 路由集成 | `SelectedKey` + `Tag` 路由 → `NavigationService.NavigateTo` 页面切换（§16.1） |

---

## 19. 迁移指南

### 从 NavMenu（垂直）迁移到 TopMenu（水平）

1. **数据不动**：`IHierarchicalMenuItem` 树原样复用（`ItemsSource` 直接赋值）。
2. **属性更名**：无 `Mode`/`IsCollapsed`/`Header`/`ItemTemplate`；子菜单展开方式改为 `Trigger=Hover/Click`。
3. **键盘习惯**：↑↓ 轴向改为 ←→ 一级项；子菜单内仍用 ↑↓。
4. **事件不变**：`SelectionChanged` / `OpenKeysChanged` / `SubMenuOpened` / `SubMenuClosed` 使用同一套事件参数类型，既有处理器可直接复用。

### 从"水平手写菜单 + 手写弹出"迁移

```csharp
// ❌ 旧代码：手写 Popup 定位 + 手写展开/关闭状态
// ✅ 新代码：Trigger 开箱即用
topMenu.ItemsSource = BuildHierarchicalMenu();
topMenu.Trigger = Av.TopMenu.Enums.TopMenuTrigger.Hover;
topMenu.SelectedKey = "dashboard";
```

### 从 Avalonia 内置 Menu 迁移

`MenuItem.Header` → `Title`；`MenuItem.Icon` → `Icon`；`MenuItem.IsEnabled` → `IsDisabled`；`MenuItem.Command` → `Command`；`Click` 事件 → `SelectionChanged` + 项级 `Command`；子菜单自动从 `Children` 派生（无需手写嵌套 MenuItem）。

---

## 20. 常见问题

### Q1：`Trigger` 和 NavMenu 的 `Mode` 是什么关系？

`Mode` 是 NavMenu 的 Inline/Vertical 二态（含内联占位）；TopMenu 没有内联模式，`Trigger` 只决定"怎么触发弹出"（悬停还是点击），弹出形式固定为 Popup（§13）。

### Q2：悬停模式下点击父项会怎样？

= 显式切换：弹出打开时点击收起，关闭时点击展开（§12.2）。悬停本身已负责打开，点击提供明确的"收起"手势。

### Q3：`OpenKeys` 为什么一定是"单一链"？

水平菜单同一时刻只应展示一条路径（§12.1 不变量）。外部传入多个根 Key 时只保留首个（其余忽略并 Debug 警告）。

### Q4：程序化选中深层节点为什么没高亮？

确认 `AutoExpandParent=true`（默认）。若为 false，不可见项不可被程序化选中（§11 边界③）。开启后祖先弹出链自动打开，目标项高亮（§11 边界②）。

### Q5：`ThemeMode` 和全局主题什么关系？

与 NavMenu 完全一致：`Auto` 跟随全局；`Light`/`Dark` 仅覆盖菜单自身表面，不改变全局（§3.2）。

### Q6：运行时修改 `Children` 集合会怎样？

若该项的弹出面板正打开，面板内容原地重建（不闪烁）；否则下次打开时生效。

### Q7：菜单项特别多会卡吗？

扁平化是单遍 O(N)（复用 `MenuFlattener`）。一级项为水平 StackPanel（未虚拟化），建议控制一级项数量；弹出面板受 `MaxHeight` 限高并内置滚动。

### Q8：为什么没有 `ItemTemplate` / `IconTemplate`？

水平顶栏以简洁为设计目标，图标走 §6.3 默认分派（Geometry/string/IImage 均支持）。需要完全自定义渲染时可自行替换 `AvTopMenuItem` 的 ControlTemplate。

---

## 21. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.0 | 2026-08-12 | 初始文档（Task E4.1）：21 章完整设计——8 属性行 / 1 新增枚举（+2 复用）/ 4 路由事件（复用参数类型）/ 45 令牌 / 17 测试用例 / 9 Demo 区；数据模型与边界规则全部复用 Av.NavMenu（§11）；差异清单见 §13 |

---

*文档版本: v1.0.0 | 组件版本: Av.TopMenu（Task E4.2 起实现）*
