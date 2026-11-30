# Av.NavMenu 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-08-12
> **状态**: 已完成（Task E2.1）
> **相关任务**: `组件开发后续计划.md` § Phase E · 组件 E2 · Task E2.1（本文档）~ E2.4
> **参考蓝本**: [Av.Drawer.md](./Av.Drawer.md)（21 章结构）/ [Av.Tree.md](./Av.Tree.md)（层级数据模型）/ [Av.Tooltip.md](./Av.Tooltip.md)（弹层）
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
11. [数据模型：IHierarchicalMenuItem](#11-数据模型ihierarchicalmenuitem)
12. [扁平化服务 MenuFlattener](#12-扁平化服务-menuflattener)
13. [交互模式与展开/折叠动画](#13-交互模式与展开折叠动画)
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

`Av.NavMenu` 程序集提供**侧边栏多级导航菜单**组件。核心类型：

- **`AvNavMenu`**：菜单主控件，继承自 `TemplatedControl`，命名空间 `Av.NavMenu.Controls`。接收层级数据源（`IHierarchicalMenuItem`），提供选中态、展开态、折叠（图标条）、Inline/Vertical 两种子菜单交互模式，全部样式走 `DynamicResource` 支持主题热切换。
- **`AvNavMenuItem`**：菜单项容器控件（呈现层），由 `ItemsControl` 的容器生成器递归创建，负责渲染图标/标题/展开箭头并驱动伪类。模板内使用，可被主题选择器定位。
- **`IHierarchicalMenuItem`** / **`NavMenuItem`**：层级数据模型接口与可绑定实现（Task E2.2 实现）。
- **`MenuFlattener`**：扁平化服务（Task E2.2 实现），把层级数据按展开路径展平为可见项列表，供渲染、选中反查、键盘导航共用。

> **与 Tree 的关系**：AvTree 面向"扁平数据 → 树形表格"（Id/ParentId 建模，支持列/编辑/级联选择）；AvNavMenu 面向"**导航**"（天然层级模型、单选、展开路径管理、折叠图标条、路由跳转）。二者不共用数据模型，但 `MenuFlattener` 的展平思路与 Tree 的 `TreeNode` 可见性级联一脉相承。

### 核心能力

- **多级层级数据**：任意深度，`IHierarchicalMenuItem` 接口模型
- **两种子菜单模式**：`Mode=Inline` 点击展开（Height 动画内联占位）/ `Mode=Vertical` 悬停飞出（Popup 面板）
- **选中态**：`SelectedKey` 双向绑定 + `SelectionChanged` 事件 + 自动展开父级（`AutoExpandParent`）
- **展开路径**：`OpenKeys` 双向绑定，展开/折叠集合与数据源同步
- **折叠图标条**：`IsCollapsed` 切换为图标条，`CollapsedWidth` 控制宽度，悬停弹出子菜单
- **键盘全导航**：↑↓←→ / Enter / Space / Home / End
- **命令执行**：菜单项可携带 `ICommand`，点击自动执行（参数 = `CommandParameter ?? 项自身`）
- **主题动态切换**：所有画刷/尺寸/动画通过 `DynamicResource` 引用，颜色由 `GenericComponentBrushRule` 按命名约定自动推导
- **ReducedMotion**：`ThemeManager.MotionScale == 0` 时禁用展开/飞出动画

### 视觉概览

```
┌──────────────────────────────┐
│  PART_HeaderPresenter        │ ← 头部内容槽（Logo/标题）
│  ┌────────────────────────┐  │
│  │ 导航菜单                 │  │
│  └────────────────────────┘  │
│  ┌────────────────────────┐  │
│  │ ▸ 仪表盘                │  │ ← 顶级项（图标+标题）
│  │ ▾ 系统设置       [▾]    │  │ ← 父项（展开中，Inline 模式）
│  │   ┌────────────────┐   │  │
│  │   │  个人资料       │   │  │ ← 子级（Depth=1 缩进）
│  │   │  安全中心       │   │  │
│  │   └────────────────┘   │  │ ← 子级宿主（Height 动画）
│  │   报表中心              │  │
│  └────────────────────────┘  │
│  ┌────────────────────────┐  │
│  │ [⬌] 折叠/展开          │  │ ← PART_CollapseToggle
│  └────────────────────────┘  │
└──────────────────────────────┘

折叠态（IsCollapsed=true, 宽度 = CollapsedWidth）：
┌──────────┐
│  [Logo]  │
│  [图标]   │ ← 仅图标居中
│  [图标]   │
│  [⬌]     │
└──────────┘
   悬停父项 → Popup 飞出子菜单（Vertical 模式）
```

---

## 2. 属性列表

### 2.1 AvNavMenu 数据与状态属性

| 属性名 | 类型 | 默认值 | 绑定模式 | 说明 |
|--------|------|--------|----------|------|
| `ItemsSource` | `IEnumerable<IHierarchicalMenuItem>?` | `null` | OneWay | 层级菜单数据源（根集合）。为 null 或空时显示空容器（`HasItems=false`） |
| `SelectedKey` | `string?` | `null` | TwoWay | 当前选中项的唯一标识。指向不存在的键时回退为 `null`（见 §12 边界规则） |
| `OpenKeys` | `IEnumerable<string>?` | `null` | TwoWay | 展开节点的 Key 集合。内部维护 `HashSet<string>`；用户展开/折叠时写回；外部变更时全量替换并重新展平。接受 `ObservableCollection<string>` 等可写集合 |
| `IsCollapsed` | `bool` | `false` | TwoWay | 是否折叠为图标条。切换触发 `MenuCollapsedChanged`；折叠后仅渲染顶层项，父项悬停弹出子菜单 |
| `Mode` | `NavMenuMode` | `Inline` | OneWay | 子菜单交互模式：`Inline` 点击内联展开（Height 动画）/ `Vertical` 悬停飞出（Popup） |
| `ThemeMode` | `NavigationThemeMode` | `Auto` | OneWay | 菜单明暗主题：`Auto` 跟随全局 `ThemeManager`；`Light`/`Dark` 强制覆盖（仅作用于菜单自身表面，不改变全局） |

> ⚠️ **避坑说明**：任务原定属性名 `Theme`，但 Avalonia 12 的 `Control.Theme`（类型 `ControlTheme?`）已被基类占用，重名会产生 CS0108 隐藏警告并破坏模板绑定，故命名为 **`ThemeMode`**（语义与任务一致，值为 `NavigationThemeMode` 枚举）。

### 2.2 AvNavMenu 布局与尺寸属性

| 属性名 | 类型 | 默认值 | 绑定模式 | 说明 |
|--------|------|--------|----------|------|
| `Width` | `double`（继承 `Layoutable.Width`） | `NaN` | OneWay | 展开态宽度。未显式设置时由模板 Setter 提供令牌默认值 `Av.Double.NavMenu.Width`(240)。**不重声明**，复用基类属性 |
| `CollapsedWidth` | `double` | `64` | OneWay | 折叠态宽度（图标条）。`IsCollapsed=true` 时通过 `:collapsed` 样式 Setter 应用（仅当 `Width` 未显式设置时生效，见 §13.3） |
| `ItemHeight` | `double?` | `null` | OneWay | 菜单项行高。`null` 表示跟随令牌 `Av.Double.NavMenu.Item.Height`(40)；显式设置则覆盖（透传给所有项） |
| `IconSize` | `double?` | `null` | OneWay | 菜单项图标尺寸。`null` 表示跟随令牌 `Av.Double.NavMenu.Item.IconSize`(16) |
| `IndentWidth` | `double` | `20` | OneWay | 子级每层缩进宽度（像素）。第 N 层项左侧缩进 `IndentWidth × N` |
| `AutoExpandParent` | `bool` | `true` | OneWay | 选中深层节点时是否自动展开其全部祖先（把祖先 Key 并入 `OpenKeys`）。参照 Ant Design 同名属性 |

### 2.3 AvNavMenu 内容与外观属性

| 属性名 | 类型 | 默认值 | 绑定模式 | 说明 |
|--------|------|--------|----------|------|
| `Header` | `object?` | `null` | OneWay | 头部内容槽（Logo/标题/用户信息）。非空时显示，触发 `:has-header` 伪类 |
| `ShowCollapseToggle` | `bool` | `true` | OneWay | 是否显示底部折叠/展开开关按钮（`PART_CollapseToggle`）。隐藏时仍可通过 `IsCollapsed` 编程切换 |
| `ItemTemplate` | `IDataTemplate?` | `null` | OneWay | 自定义菜单项内容模板（替代默认「图标 + 标题 + 箭头」三件套）。DataContext 为 `IHierarchicalMenuItem` |
| `IconTemplate` | `IDataTemplate?` | `null` | OneWay | 自定义图标渲染模板。DataContext 为 `IHierarchicalMenuItem.Icon`。默认实现按 `Icon` 类型分派：`Geometry` → Path、`string` → 字体图标文本（见 §6.3） |
| `FallbackToTextIcon` | `bool` | `true` | OneWay | 无图标项在**折叠态**是否以标题首字符充当放大图标（§13.3）。仅作用于默认图标分派（`IconTemplate` 非空时不生效） |

### 2.4 只读派生属性（DirectProperty）

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `HasItems` | `bool` | `ItemsSource` 非空且含至少一个可见项 |
| `SelectedItem` | `IHierarchicalMenuItem?` | 由 `SelectedKey` 反查到的原始数据项；无效键时为 `null` |

### 2.5 继承且被组件语义化的属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Background` | `IBrush?` | `Av.Brush.NavMenu.Background` | 菜单容器背景 |
| `BorderBrush` | `IBrush?` | `Av.Brush.NavMenu.Border` | 菜单容器边框 |
| `CornerRadius` | `CornerRadius` | `Av.Corner.NavMenu` | 菜单容器圆角 |
| `BorderThickness` | `Thickness` | `Av.Thickness.NavMenu.Border`（=0） | 菜单容器边框厚度 |

---

## 3. 枚举类型

### 3.1 NavMenuMode

子菜单交互模式。

```csharp
/// <summary>
/// NavMenu 子菜单交互模式。
/// </summary>
public enum NavMenuMode
{
    /// <summary>内联模式：点击父项展开/折叠，子级在容器内联占位（Height 动画）</summary>
    Inline,

    /// <summary>垂直模式：悬停父项弹出子菜单（Popup 飞出面板）</summary>
    Vertical
}
```

### 3.2 NavigationThemeMode

菜单明暗主题（与全局主题的关系）。

```csharp
/// <summary>
/// 菜单自身主题模式。
/// </summary>
public enum NavigationThemeMode
{
    /// <summary>跟随全局主题（ThemeManager.Current 的 PaletteMode）</summary>
    Auto,

    /// <summary>强制亮色（仅影响菜单自身表面）</summary>
    Light,

    /// <summary>强制暗色（仅影响菜单自身表面）</summary>
    Dark
}
```

> `ThemeMode=Auto` 时菜单颜色随全局主题热切换；`Light`/`Dark` 时菜单固定使用对应明暗推导值（模板通过 `:theme-light` / `:theme-dark` 伪类切换资源引用），不影响全局主题与其他组件。

### 3.3 NavMenuSelectionSource

选中变化的来源（供事件消费方区分交互路径）。

```csharp
/// <summary>
/// 选中变化来源。
/// </summary>
public enum NavMenuSelectionSource
{
    /// <summary>用户鼠标点击</summary>
    User,

    /// <summary>键盘导航（Enter/Space 确认）</summary>
    Keyboard,

    /// <summary>程序化赋值 SelectedKey / OpenKeys 联动</summary>
    Programmatic
}
```

---

## 4. 路由事件

### AvNavMenu 路由事件

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `SelectionChanged` | Bubble | `NavMenuSelectionChangedEventArgs` | 选中项变化后触发（含初始化为 null 的场景）。携带旧/新 Key、选中项、来源 |
| `MenuCollapsedChanged` | Bubble | `RoutedEventArgs` | `IsCollapsed` 切换后触发 |
| `OpenKeysChanged` | Bubble | `NavMenuOpenKeysChangedEventArgs` | 展开集合变化后触发。携带新增/移除的 Key 列表（程序化整集合替换时按 diff 计算） |
| `SubMenuExpanded` | Bubble | `NavMenuSubMenuEventArgs` | 某父项子菜单展开后触发（Inline 展开动画开始 / Vertical 飞出打开） |
| `SubMenuCollapsed` | Bubble | `NavMenuSubMenuEventArgs` | 某父项子菜单折叠后触发 |

### 事件参数类型

```csharp
// Events/NavMenuSelectionChangedEventArgs.cs
/// <summary>选中变化事件参数。</summary>
public class NavMenuSelectionChangedEventArgs : RoutedEventArgs
{
    /// <summary>旧选中 Key（首次选中为 null）</summary>
    public string? OldKey { get; }

    /// <summary>新选中 Key（取消选中为 null）</summary>
    public string? NewKey { get; }

    /// <summary>新选中项原始模型（NewKey 为 null 时为 null）</summary>
    public IHierarchicalMenuItem? SelectedItem { get; }

    /// <summary>变化来源（User / Keyboard / Programmatic）</summary>
    public NavMenuSelectionSource Source { get; }
}

// Events/NavMenuOpenKeysChangedEventArgs.cs
/// <summary>展开集合变化事件参数。</summary>
public class NavMenuOpenKeysChangedEventArgs : RoutedEventArgs
{
    /// <summary>本次新增的 Key 列表</summary>
    public IReadOnlyList<string> AddedKeys { get; }

    /// <summary>本次移除的 Key 列表</summary>
    public IReadOnlyList<string> RemovedKeys { get; }
}

// Events/NavMenuSubMenuEventArgs.cs
/// <summary>子菜单展开/折叠事件参数。</summary>
public class NavMenuSubMenuEventArgs : RoutedEventArgs
{
    /// <summary>父项 Key</summary>
    public string Key { get; }

    /// <summary>父项原始模型</summary>
    public IHierarchicalMenuItem Item { get; }
}
```

> 事件参数类型放入 `Av.NavMenu/Events/` 目录，构造时由控件内部填充。

---

## 5. 主题资源令牌

> 颜色由 `GenericComponentBrushRule` 按命名约定**自动推导**（见 `主题系统-通用组件规则.md` §3），本表 "Light/Dark 默认" 为推导结果，无需手写 Rule。模板引用键必须与 §10 navmenu.toml 声明完全一致（ThemeKeyAuditor 闭环）。

### 5.1 画刷令牌（Av.Brush.NavMenu.*，23 个）

| 令牌键 | 类型 | Light 推导 | Dark 推导 | 说明 |
|--------|------|-----------|----------|------|
| `Av.Brush.NavMenu.Background` | SolidColorBrush | `#FFFFFF` | `palette:Neutral:800` | 容器背景 |
| `Av.Brush.NavMenu.Border` | SolidColorBrush | `palette:Neutral:300` | `palette:Neutral:600` | 容器边框 |
| `Av.Brush.NavMenu.Separator` | SolidColorBrush | `palette:Neutral:200` | `palette:Neutral:600` | 分组分隔线 |
| `Av.Brush.NavMenu.Header.Foreground` | SolidColorBrush | `palette:Neutral:900` | `palette:Neutral:50` | 头部标题文字 |
| `Av.Brush.NavMenu.Header.Icon` | SolidColorBrush | `palette:Neutral:500` | `palette:Neutral:400` | 头部图标 |
| `Av.Brush.NavMenu.CollapseButton.Foreground` | SolidColorBrush | `palette:Neutral:500` | `palette:Neutral:400` | 折叠开关图标 |
| `Av.Brush.NavMenu.CollapseButton.Foreground.Hover` | SolidColorBrush | `palette:Neutral:700` | `palette:Neutral:100` | 折叠开关悬停图标（加深一档） |
| `Av.Brush.NavMenu.CollapseButton.Bg.Hover` | SolidColorBrush | `palette:Neutral:200` | `palette:Neutral:700` | 折叠开关悬停背景 |
| `Av.Brush.NavMenu.Item.Foreground` | SolidColorBrush | `palette:Neutral:900` | `palette:Neutral:50` | 菜单项文字 |
| `Av.Brush.NavMenu.Item.Icon` | SolidColorBrush | `palette:Neutral:500` | `palette:Neutral:400` | 菜单项图标 |
| `Av.Brush.NavMenu.Item.Arrow` | SolidColorBrush | `palette:Neutral:500` | `palette:Neutral:400` | 展开箭头 |
| `Av.Brush.NavMenu.Item.Bg.Hover` | SolidColorBrush | `palette:Neutral:200` | `palette:Neutral:700` | 项悬停背景（中性浅灰，与 TopMenu/Dropdown 同一交互语言） |
| `Av.Brush.NavMenu.Item.Bg.Pressed` | SolidColorBrush | `palette:Neutral:300` | `palette:Neutral:600` | 项按下背景（比悬停深一档） |
| `Av.Brush.NavMenu.Item.Focus` | SolidColorBrush | `palette:Primary:500` α0.5 | `palette:Primary:400` α0.5 | 键盘焦点环 |
| `Av.Brush.NavMenu.Item.Bg.Checked` | SolidColorBrush | `palette:Primary:100` | `palette:Primary:800` | 选中项填充背景（浅主色底，轻选中；悬停灰与选中底可区分） |
| `Av.Brush.NavMenu.Item.Bg.Checked.Hover` | SolidColorBrush | `palette:Primary:200` | `palette:Primary:700` | 选中项悬停背景（比选中底深一档） |
| `Av.Brush.NavMenu.Item.Check` | SolidColorBrush | `palette:Primary:600` | `palette:Primary:200` | 选中项文字（浅主色底上的主色前景 + SemiBold） |
| `Av.Brush.NavMenu.Item.Check.Icon` | SolidColorBrush | `palette:Primary:600` | `palette:Primary:200` | 选中项图标（同上） |
| `Av.Brush.NavMenu.Item.Foreground.Disabled` | SolidColorBrush | `palette:Neutral:400` α0.6 | `palette:Neutral:600` α0.6 | 禁用项文字 |
| `Av.Brush.NavMenu.Item.Icon.Disabled` | SolidColorBrush | `palette:Neutral:400` α0.6 | `palette:Neutral:600` α0.6 | 禁用项图标 |
| `Av.Brush.NavMenu.Popup.Background` | SolidColorBrush | `#FFFFFF` | `palette:Neutral:800` | 飞出面板背景 |
| `Av.Brush.NavMenu.Popup.Border` | SolidColorBrush | `palette:Neutral:300` | `palette:Neutral:600` | 飞出面板边框 |
| `Av.Brush.NavMenu.Popup.Shadow` | SolidColorBrush | `#1A000000` | `#1A000000` | 飞出面板阴影（固定键 Shadow） |

> 命名依据（对照通用规则 §4）：容器用 `Background`（→ Neutral 灰底/白底）；项背景统一用 `Bg` 段并叠加状态——交互态（`Hover`/`Pressed`）走 **Neutral 灰阶**（与 TopMenu/Dropdown 同一交互语言），选中态（`Checked`）走 **Primary 浅主色底**；选中项前景用 `Check` 段（Primary 主色文字 + SemiBold，主色文字语义前身是"反白"，2026-09-02 选中改为浅底后为"主色文字"）。**`Item.Bg.Checked` / `Item.Check` 中的 `Checked`/`Check` 不可互换**——`Checked` 命中状态色规则（Primary），`Check` 命中选中前景规则，二者都不可省。飞出面板项**复用** `Item.*` 键，不重复声明。

### 5.2 尺寸令牌（Av.Double.NavMenu.*，10 个）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Double.NavMenu.Width` | double | 240 | 展开态宽度（模板 Setter 默认值） |
| `Av.Double.NavMenu.CollapsedWidth` | double | 64 | 折叠态宽度 |
| `Av.Double.NavMenu.Header.Height` | double | 56 | 头部区域高度 |
| `Av.Double.NavMenu.Item.Height` | double | 40 | 菜单项行高 |
| `Av.Double.NavMenu.Item.Indent` | double | 20 | 子级每层缩进（与属性 `IndentWidth` 默认一致） |
| `Av.Double.NavMenu.Item.IconSize` | double | 16 | 菜单项图标尺寸 |
| `Av.Double.NavMenu.Item.TextIconSize` | double | 16 | 折叠态无图标项的文字兜底图标字号（§13.3，比标题 MD 放大一档） |
| `Av.Double.NavMenu.Item.ArrowSize` | double | 12 | 展开箭头尺寸 |
| `Av.Double.NavMenu.CollapseButton.Size` | double | 28 | 折叠开关按钮尺寸 |
| `Av.Double.NavMenu.Popup.MinWidth` | double | 160 | 飞出面板最小宽度 |
| `Av.Double.NavMenu.Popup.MaxHeight` | double | 320 | 飞出面板最大高度（§3.6.5 弹出面板强制项） |

### 5.3 厚度令牌（Av.Thickness.NavMenu.*，6 个）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Thickness.NavMenu.Padding` | Thickness | 8,8,8,8 | 容器内边距 |
| `Av.Thickness.NavMenu.Header.Padding` | Thickness | 16,0,16,0 | 头部内边距 |
| `Av.Thickness.NavMenu.Item.Padding` | Thickness | 12,0,12,0 | 菜单项水平内边距（缩进在此基础上叠加） |
| `Av.Thickness.NavMenu.Item.IconMargin` | Thickness | 0,0,8,0 | 图标与标题间距 |
| `Av.Thickness.NavMenu.Popup.Padding` | Thickness | 4,4,4,4 | 飞出面板内边距 |
| `Av.Thickness.NavMenu.Popup.Item.Padding` | Thickness | 12,0,12,0 | 飞出面板内菜单项内边距 |

### 5.4 圆角令牌（Av.Corner.NavMenu.*，3 个）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Corner.NavMenu` | CornerRadius | 4 | 容器圆角 |
| `Av.Corner.NavMenu.Item` | CornerRadius | 4 | 菜单项圆角（悬停/选中底色） |
| `Av.Corner.NavMenu.Popup` | CornerRadius | 4 | 飞出面板圆角 |

### 5.5 动画令牌（Duration / Easing / Transition / BoxShadows）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Duration.NavMenu.Expand` | Duration | 0:0:0.200 | 子菜单展开动画时长 |
| `Av.Duration.NavMenu.Collapse` | Duration | 0:0:0.150 | 子菜单折叠动画时长 |
| `Av.Duration.NavMenu.Hover` | Duration | 0:0:0.100 | 项背景色过渡时长 |
| `Av.Easing.NavMenu.Expand` | Easing | Decelerate (CubicOut) | 展开缓动 |
| `Av.Easing.NavMenu.Collapse` | Easing | Accelerate (CubicIn) | 折叠缓动 |
| `Av.Easing.NavMenu.Hover` | Easing | Linear | 背景色过渡缓动 |
| `Av.Transition.NavMenu.Expand` | Transition | `Height:MD:Decelerate` | 子级宿主 Height 过渡 DSL |
| `Av.Transition.NavMenu.Collapse` | Transition | `Height:SM:Accelerate` | 子级宿主 Height 折叠 DSL |
| `Av.Transition.NavMenu.Hover` | Transition | `Color:XS:Linear` | 项背景色过渡 DSL |
| `Av.BoxShadows.NavMenu.Popup` | BoxShadows | `0 2 8 0 #1A000000` | 飞出面板阴影 |

---

## 6. 模板结构

### 6.1 AvNavMenu 模板

```
AvNavMenu (TemplatedControl)
└── PART_Root (Border)                          ← 容器背景/边框/圆角
    └── Grid RowDefinitions="Auto,*,Auto"
        ├── PART_HeaderPresenter (ContentPresenter)  ← Row 0；Header 非空时可见（:has-header）
        ├── PART_ScrollViewer (ScrollViewer)    ← Row 1；菜单滚动容器（横向 Auto / 纵向 Auto，宽度自适应兜底 §13.3）
        │   └── PART_ItemsHost (StackPanel)     ← 顶层菜单项宿主（容器生成器挂载点）
        └── PART_CollapseToggle (Button)        ← Row 2；折叠开关（:show-collapse-toggle）
```

### 6.2 AvNavMenuItem 模板（容器控件）

```
AvNavMenuItem (TemplatedControl, 由生成器递归创建)
└── PART_ItemRoot (Border)                      ← 悬停/选中/焦点底色 + 圆角
    └── Grid Columns="Auto,*,Auto"
        ├── PART_ItemIcon (ContentPresenter)    ← Col 0；Icon 渲染（IconTemplate / 默认分派）
        ├── PART_ItemTitle (ContentPresenter)   ← Col 1；标题（Title）
        ├── PART_ItemArrow (Path)               ← Col 2；展开箭头（HasChildren 时可见）
        └── PART_ItemChildrenHost (Panel)       ← 子级宿主（仅 Inline 模式；Height 动画容器，ClipToBounds）
            └── ItemsControl (ItemsSource=Children)  ← 递归生成子 AvNavMenuItem
```

> **Vertical 模式的飞出面板**：不在项模板内联，由 `AvNavMenu` 层统一管理——每个"顶层父项 + 嵌套父项"在需要时通过 `Popup`（`Placement=RightEdgeAlignedLeft`，含 `MaxHeight` 绑定 `Av.Double.NavMenu.Popup.MaxHeight`）承载一组 `AvNavMenuItem`。折叠态（`:collapsed`）下飞出逻辑相同。

### 6.3 默认图标分派

`PART_ItemIcon` 默认（未设置 `IconTemplate` 时）按 `Icon` 运行时类型分派：

| Icon 类型 | 渲染方式 |
|-----------|----------|
| `Geometry` | `<Path Data="{Binding Icon}" .../>`，前景 `Av.Brush.NavMenu.Item.Icon` |
| `string` | `<TextBlock Text="{Binding Icon}" FontFamily="FontAwesome/图标字体"/>`，前景同上 |
| `IImage` / `IBitmap` | `<Image Source="..."/>` |
| 其他/null | 不渲染图标；**折叠态**（`IsCollapsed`）且 `FallbackToTextIcon=true` 时改渲染标题首字符放大图标（§13.3） |

### 6.4 PART 常量定义

```csharp
// Controls/NavMenuParts.cs
public static class NavMenuParts
{
    public const string Root = "PART_Root";
    public const string HeaderPresenter = "PART_HeaderPresenter";
    public const string ScrollViewer = "PART_ScrollViewer";
    public const string ItemsHost = "PART_ItemsHost";
    public const string CollapseToggle = "PART_CollapseToggle";
}

// Controls/NavMenuItemParts.cs
public static class NavMenuItemParts
{
    public const string ItemRoot = "PART_ItemRoot";
    public const string ItemIcon = "PART_ItemIcon";
    public const string ItemTitle = "PART_ItemTitle";
    public const string ItemArrow = "PART_ItemArrow";
    public const string ItemChildrenHost = "PART_ItemChildrenHost";
}
```

### 6.5 代码分文件规则（Task E2.3 执行）

- `Controls/AvNavMenu.cs`：AvaloniaProperty 声明 + 构造 + 静态构造（AddClassHandler）
- `Controls/AvNavMenu.Properties.cs`：属性访问器与联动（SelectedKey/OpenKeys/IsCollapsed/Mode/ThemeMode…）
- `Controls/AvNavMenu.Selection.cs`：选中逻辑 + 事件触发
- `Controls/AvNavMenu.Interaction.cs`：OnApplyTemplate / PART 挂载 / 键盘 / 飞出面板管理
- `Controls/AvNavMenuItem.cs`（+ `.Properties.cs`）：项容器（Depth/IsOpen/IsSelected 派生 + 伪类）
- `Enums/`、`Events/`、`Models/`、`Services/`：枚举/事件参数/数据模型/扁平化服务

---

## 7. 伪类映射

### 7.1 AvNavMenu 伪类

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:mode-inline` | `Mode == Inline` | 子级内联占位布局 |
| `:mode-vertical` | `Mode == Vertical` | 子级飞出（隐藏内联宿主） |
| `:collapsed` | `IsCollapsed == true` | 宽度切到 `CollapsedWidth`、头部/项图标居中、标题与箭头隐藏 |
| `:has-header` | `Header != null` | 显示头部行 |
| `:has-items` | `HasItems == true` | 显示项宿主 |
| `:show-collapse-toggle` | `ShowCollapseToggle == true` | 显示折叠开关 |
| `:theme-light` / `:theme-dark` | `ThemeMode` 解析结果（Auto 按全局解析后置位） | 切换明暗资源引用 |

### 7.2 AvNavMenuItem 伪类

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:selected` | 该项 Key == `SelectedKey` | 选中填充背景 + 主色文字/图标（浅主色底） |
| `:pointerover` | 指针悬停（Avalonia 原生伪类，即 hover） | 悬停视觉**只**挂在行 Border 的 `:pointerover` 上（`PART_ItemRoot:pointerover`）：控件级 `:pointerover` 会沿可视祖先链传播，鼠标移到子项行时父级项控件同样命中 → 父级行也被染色。行 Border 只在指针位于其几何内时进入命中链，故只有指针正下方那一行获得背景（悬停=中性浅灰，与 TopMenu/Dropdown 同语言；`:selected` 叠加时加深一阶） |
| `:pressed` | 按下 | 按下背景（灰阶更深一档） |
| `:has-children` | `Children` 非空 | 显示展开箭头 |
| `:leaf` | 无子级 | 隐藏展开箭头，标题占满行宽 |
| `:open` | 子菜单展开中（Inline 展开 / Vertical 飞出打开） | 箭头 ▸/▾ 切换 = 数据级几何切换（`NavMenuArrowGeometry` ⇄ `NavMenuArrowCollapsedGeometry`，均以 (6,6) 为中心烘焙），无控件 RotateTransform——两状态切换零偏移 |
| `:disabled` | `IsDisabled == true` | 禁用文字/图标色 + 不可交互 |
| `:collapsed` | 容器 `IsCollapsed == true`（由容器透传） | 图标居中、标题/箭头隐藏 |
| `:mode-inline` / `:mode-vertical` | 继承容器 Mode | 与容器一致的布局分支 |
| `:focus` | 键盘焦点（Avalonia 原生） | 焦点环（`Av.Brush.NavMenu.Item.Focus`） |

---

## 8. 键盘交互

焦点模型：菜单内焦点在**可见扁平项**（`MenuFlattener.Flatten` 结果）之间移动，禁用项与隐藏项一律跳过。

| 按键 | 行为 |
|------|------|
| `↑` / `↓` | 焦点移动到上一个/下一个可见项（跳过 `IsDisabled` 与不可见项） |
| `→` | 当前项有子级且未展开 → 展开（Inline）/ 打开飞出（Vertical）；已展开 → 焦点进入第一个子项 |
| `←` | 当前项已展开 → 折叠（Inline）/ 关闭飞出（Vertical）；未展开且有父级 → 焦点移回父级 |
| `Enter` / `Space` | 选中当前项：写 `SelectedKey`（`Source=Keyboard`）+ 执行 `Command`（参数 = `CommandParameter ?? 项自身`） |
| `Home` / `End` | 焦点移到第一个/最后一个可见项 |
| `Esc` | Vertical 飞出打开时关闭飞出并回到父项；折叠态下关闭弹出面板 |
| `Tab` | 焦点移出菜单（不拦截） |

**折叠态（图标条）键盘行为**：焦点仅在顶层项之间移动；`→`/`Enter` 打开飞出面板（焦点移入面板首个可聚焦项），面板内 ↑↓ 导航、`Esc`/`←` 关闭并回到父项。
**飞出链已打开但焦点不在链内**（悬停打开不抢占焦点，见 §9.4 / §13.2）：`↓`/`→`/`Enter` 进入面板首个可聚焦项，`Esc`/`←` 关闭整条链——与"打开即聚焦首项"时代的键盘可达性一致。

---

## 9. 焦点链

1. 菜单容器 `Focusable=true`，`Tab` 进入菜单时焦点落在**当前选中项**（无选中项时落在第一项）。
2. 菜单内方向键导航不跳出菜单。
3. Inline 子菜单展开动画**进行中**，其子项不可聚焦；动画完成后可聚焦（防焦点落入"半展开"区域）。
4. 飞出面板的焦点策略（2026-09-18 修订，与 Av.TopMenu 同一取舍）：**键盘 / 点击**打开时焦点移入面板首个可聚焦项；**指针悬停**打开时**不抢占焦点**（焦点环留给键盘——否则面板首项一打开即带 `:focus` 描边，锚点高亮随焦点进出反复闪动）。关闭时，焦点**原本在链内**才恢复到底部锚点；焦点在链外（纯悬停交互）时不恢复，避免锚点凭空出现焦点环。
5. 菜单失焦（Tab 移出 / 点击外部）时，Vertical 飞出自动关闭；Inline 展开状态保留（与 Ant 一致）。
6. 控件卸载 / `ItemsSource` 重建时清除内部焦点缓存。

---

## 10. 主题 token

### navmenu.toml 目标完整结构（Task E2.4 落盘内容）

```toml
# Themes/tokens/navmenu.toml
# NavMenu scoped visual states（Av.Brush.NavMenu.* / Av.Double.NavMenu.* / ...）
# 颜色由 GenericComponentBrushRule 按命名约定自动推导，无需手写 Rule

# ---- 画刷（23 个 state）----
[[tokens]]
name = "NavMenu"
scoped = true
states = [
  # 容器（3）
  "Background",
  "Border",
  "Separator",
  # 头部（2）
  "Header.Foreground",
  "Header.Icon",
  # 折叠开关（3）
  "CollapseButton.Foreground",
  "CollapseButton.Foreground.Hover",
  "CollapseButton.Bg.Hover",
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
  # 子菜单飞出面板（3）
  "Popup.Background",
  "Popup.Border",
  "Popup.Shadow"
]

# ---- 尺寸（10 个 double）----
[[tokens]]
name = "Double"
kind = "double"
values = [
  "NavMenu.Width=240",
  "NavMenu.CollapsedWidth=64",
  "NavMenu.Header.Height=56",
  "NavMenu.Item.Height=40",
  "NavMenu.Item.Indent=20",
  "NavMenu.Item.IconSize=16",
  "NavMenu.Item.TextIconSize=16",
  "NavMenu.Item.ArrowSize=12",
  "NavMenu.CollapseButton.Size=28",
  "NavMenu.Popup.MinWidth=160",
  "NavMenu.Popup.MaxHeight=320"
]

# ---- 厚度（6 个 thickness）----
[[tokens]]
name = "Thickness"
kind = "thickness"
values = [
  "NavMenu.Padding=8,8,8,8",
  "NavMenu.Header.Padding=16,0,16,0",
  "NavMenu.Item.Padding=12,0,12,0",
  "NavMenu.Item.IconMargin=0,0,8,0",
  "NavMenu.Popup.Padding=4,4,4,4",
  "NavMenu.Popup.Item.Padding=12,0,12,0"
]

# ---- 圆角（3 个 radius）----
[[tokens]]
name = "Corner"
kind = "radius"
values = [
  "NavMenu=4",
  "NavMenu.Item=4",
  "NavMenu.Popup=4"
]

# ---- 动画时长（3 个 duration）----
[[tokens]]
name = "Duration"
kind = "duration"
values = [
  "NavMenu.Expand=0:0:0.200",
  "NavMenu.Collapse=0:0:0.150",
  "NavMenu.Hover=0:0:0.100"
]

# ---- 动画缓动（3 个 easing）----
[[tokens]]
name = "Easing"
kind = "easing"
values = [
  "NavMenu.Expand=Decelerate",
  "NavMenu.Collapse=Accelerate",
  "NavMenu.Hover=Linear"
]

# ---- 过渡动画 DSL（3 个 transition）----
[[tokens]]
name = "Transition"
kind = "transition"
values = [
  "NavMenu.Expand=Height:MD:Decelerate",
  "NavMenu.Collapse=Height:SM:Accelerate",
  "NavMenu.Hover=Color:XS:Linear"
]

# ---- 阴影（1 个 boxshadow）----
[[tokens]]
name = "BoxShadows"
kind = "boxshadow"
values = ["NavMenu.Popup=0 2 8 0 #1A000000"]
```

### keys.toml 接入（Task E2.4 执行）

在 `Themes/keys.toml` 顶部 include 区**按字母序**插入（`loading` 与 `notification` 之间）：

```toml
#include "tokens/loading.toml"
#include "tokens/navmenu.toml"   # ← 新增
#include "tokens/notification.toml"
```

### 主题接入检查清单（对照计划 §3.6 / §8.2）

| 检查项 | 本组件结论 |
|--------|-----------|
| 3.6.1 tokens/navmenu.toml 存在 | ✅ 本文件 §10 目标结构即落盘内容 |
| 3.6.2 keys.toml include | ✅ 字母序插入 loading / notification 之间 |
| 3.6.3 SemanticRule | **`NavMenuRule.cs`（已建）**——选中态需"浅主色 tint 底 + 主色文字"（Ant 侧边栏语言），通用推导的实色 Primary 500/400 底 + 反白字过重，由 Rule 覆盖（§5.1 映射表逐键验证） |
| 3.6.4 模板键名一致 | ✅ 模板引用必须与 §5/§10 键名逐一相同（ThemeKeyAuditor 启动审计闭环） |
| 3.6.5 弹出面板 MaxHeight | ✅ `Av.Double.NavMenu.Popup.MaxHeight=320`，飞出面板必绑 |
| 8.2 伪类完整性 | ✅ `:selected`/`:open`/`:collapsed`/`:mode-*` 等全部有对应选择器；`:collapsed` 下隐藏标题/箭头并居中图标 |

---

## 11. 数据模型：IHierarchicalMenuItem

> 本节与 §12 由 **Task E2.2** 直接实现，接口/方法签名即最终契约，实现时不得改签名（可加内部辅助）。

### 11.1 接口定义

```csharp
// Models/IHierarchicalMenuItem.cs
namespace Av.NavMenu.Models;

/// <summary>
/// 层级菜单数据模型接口。实现类建议同时实现 <see cref="System.ComponentModel.INotifyPropertyChanged"/>
/// （属性变化实时刷新 UI）与 <see cref="System.Collections.Specialized.INotifyCollectionChanged"/>
/// （Children 集合运行时增删实时刷新），参考 <see cref="NavMenuItem"/>。
/// </summary>
public interface IHierarchicalMenuItem
{
    /// <summary>唯一标识，菜单内不可重复（重复 Key 视为非法，见 §12 边界规则）。</summary>
    string Key { get; }

    /// <summary>显示标题。为 null/空时不渲染标题文本。</summary>
    string? Title { get; }

    /// <summary>
    /// 图标数据（Geometry / string 字体图标 / IImage / 任意）。默认由 §6.3 规则分派渲染，
    /// 也可用 <see cref="AvNavMenu.IconTemplate"/> 完全自定义。
    /// </summary>
    object? Icon { get; }

    /// <summary>子级集合；null 或空集合视为叶子节点。</summary>
    IReadOnlyList<IHierarchicalMenuItem>? Children { get; }

    /// <summary>是否禁用。禁用项不可选中、不可聚焦、不可执行命令（视觉见 §15）。</summary>
    bool IsDisabled { get; }

    /// <summary>是否可见。false 时该项及其整棵子树都不渲染、不进入扁平列表。</summary>
    bool IsVisible { get; }

    /// <summary>点击/键盘确认时执行的命令；null 时静默跳过（不抛异常）。</summary>
    System.Windows.Input.ICommand? Command { get; }

    /// <summary>命令参数；null 时以项自身（IHierarchicalMenuItem）作为参数执行。</summary>
    object? CommandParameter { get; }

    /// <summary>任意附加数据（如路由字符串 / ViewModel 引用），组件不解释、原样透传。</summary>
    object? Tag { get; }
}
```

> 成员选择说明：`Key` 必填（导航与 `SelectedKey`/`OpenKeys` 的锚点）；`Title`/`Icon` 为呈现主数据；`Children` 用 `IReadOnlyList<IHierarchicalMenuItem>?`（`List<T>`/`ObservableCollection<T>` 均天然满足）；`IsDisabled`/`IsVisible` 是导航组件的两个关键状态（Ant 亦有 disabled/hidden）；`Command`/`CommandParameter`/`Tag` 支撑命令执行与路由集成。

### 11.2 可绑定模型 NavMenuItem

```csharp
// Models/NavMenuItem.cs
namespace Av.NavMenu.Models;

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

/// <summary>
/// IHierarchicalMenuItem 的可绑定默认实现（手写 INotifyPropertyChanged，
/// 组件库本体不依赖 CommunityToolkit.Mvvm，见计划 §2.4）。
/// </summary>
public class NavMenuItem : IHierarchicalMenuItem, INotifyPropertyChanged
{
    private string _key;
    private string? _title;
    private object? _icon;
    private ObservableCollection<IHierarchicalMenuItem>? _children;
    private bool _isDisabled;
    private bool _isVisible = true;
    private System.Windows.Input.ICommand? _command;
    private object? _commandParameter;
    private object? _tag;

    /// <summary>默认构造（Key 必填）。</summary>
    public NavMenuItem(string key) => _key = key;

    /// <summary>便捷构造：Key + 标题。</summary>
    public NavMenuItem(string key, string? title) : this(key) => _title = title;

    /// <summary>便捷构造：Key + 标题 + 子级。</summary>
    public NavMenuItem(string key, string? title, IEnumerable<IHierarchicalMenuItem> children)
        : this(key, title) => _children = new ObservableCollection<IHierarchicalMenuItem>(children);

    public string Key { get => _key; set => SetField(ref _key, value); }
    public string? Title { get => _title; set => SetField(ref _title, value); }
    public object? Icon { get => _icon; set => SetField(ref _icon, value); }
    public bool IsDisabled { get => _isDisabled; set => SetField(ref _isDisabled, value); }
    public bool IsVisible { get => _isVisible; set => SetField(ref _isVisible, value); }
    public System.Windows.Input.ICommand? Command { get => _command; set => SetField(ref _command, value); }
    public object? CommandParameter { get => _commandParameter; set => SetField(ref _commandParameter, value); }
    public object? Tag { get => _tag; set => SetField(ref _tag, value); }

    /// <summary>子级集合（可写，运行时增删触发 UI 刷新）。</summary>
    public ObservableCollection<IHierarchicalMenuItem>? Children
    {
        get => _children;
        set => SetField(ref _children, value);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
```

### 11.3 扩展方法

```csharp
// Models/IHierarchicalMenuItemExtensions.cs
namespace Av.NavMenu.Models;

public static class IHierarchicalMenuItemExtensions
{
    /// <summary>是否有子级（Children 非空）。</summary>
    public static bool HasChildren(this IHierarchicalMenuItem item)
        => item.Children is { Count: > 0 };

    /// <summary>是否为叶子节点。</summary>
    public static bool IsLeaf(this IHierarchicalMenuItem item)
        => !item.HasChildren();
}
```

### 11.4 数据构建示例

```csharp
var menuItems = new List<IHierarchicalMenuItem>
{
    new NavMenuItem("dashboard", "仪表盘") { Icon = "home" },
    new NavMenuItem("settings", "系统设置", new[]
    {
        new NavMenuItem("settings-profile", "个人资料") { Icon = "user" },
        new NavMenuItem("settings-security", "安全中心") { Icon = "shield" },
    }) { Icon = "gear" },
};
```

---

## 12. 扁平化服务 MenuFlattener

> 核心设计：渲染、选中反查、键盘导航**共用同一份扁平列表**，保证三者对"哪些项可见、顺序如何"的认知永远一致。

### 12.1 FlatMenuItem 视图模型

```csharp
// Models/FlatMenuItem.cs
namespace Av.NavMenu.Models;

/// <summary>扁平化后的菜单项视图（只读，由 MenuFlattener 生成）。</summary>
public sealed class FlatMenuItem
{
    public FlatMenuItem(IHierarchicalMenuItem item, IHierarchicalMenuItem? parent, int depth,
                        bool hasChildren, bool isOpen)
    {
        Item = item;
        Parent = parent;
        Depth = depth;
        HasChildren = hasChildren;
        IsOpen = isOpen;
    }

    /// <summary>原始层级数据项。</summary>
    public IHierarchicalMenuItem Item { get; }

    /// <summary>父项；根节点为 null。</summary>
    public IHierarchicalMenuItem? Parent { get; }

    /// <summary>层级深度（根为 0）。</summary>
    public int Depth { get; }

    /// <summary>是否有子级。</summary>
    public bool HasChildren { get; }

    /// <summary>是否展开（仅 HasChildren 时有意义，= openKeys.Contains(Key)）。</summary>
    public bool IsOpen { get; }

    public string Key => Item.Key;
}
```

### 12.2 服务方法签名

```csharp
// Services/MenuFlattener.cs
namespace Av.NavMenu.Services;

using Av.NavMenu.Models;

/// <summary>
/// 菜单层级扁平化服务：把层级数据按"展开路径"展平为可见项列表，
/// 供渲染 / 选中反查 / 键盘导航 / OpenKeys 同步共用。
/// </summary>
public static class MenuFlattener
{
    /// <summary>
    /// 按当前展开集合展平为"可见项"列表（前序遍历）。
    /// 仅当 openKeys 包含节点 Key 时下钻其 Children；
    /// IsVisible=false 的节点及其整棵子树跳过。
    /// 重复 Key 视为环：以首个为准，其余跳过并输出 Debug 警告。
    /// </summary>
    /// <param name="items">根集合；null/空返回空列表。</param>
    /// <param name="openKeys">展开 Key 集合；null 视为空。</param>
    public static IReadOnlyList<FlatMenuItem> Flatten(
        IEnumerable<IHierarchicalMenuItem>? items, IReadOnlySet<string>? openKeys);

    /// <summary>
    /// 全量展平（忽略 openKeys，所有层级全部展开）。
    /// 用于：初始全展开、AutoExpandParent 的祖先计算、隐藏项全量反查。
    /// </summary>
    public static IReadOnlyList<FlatMenuItem> FlattenAll(
        IEnumerable<IHierarchicalMenuItem>? items);

    /// <summary>
    /// 在可见扁平列表中按 Key 查找；未找到（含被折叠/隐藏而不可见）返回 null。
    /// </summary>
    public static FlatMenuItem? FindByKey(
        IReadOnlyList<FlatMenuItem> flat, string key);

    /// <summary>
    /// 计算"选中项需要展开的祖先 Key 集合"（AutoExpandParent 用）：
    /// 从选中节点沿 Parent 链向根收集；选中项自身不含在内。
    /// 目标不可见/不存在时返回空集合。
    /// </summary>
    public static IReadOnlySet<string> ResolveAncestorKeys(
        IEnumerable<IHierarchicalMenuItem>? items, string selectedKey);

    /// <summary>
    /// 从层级数据中定位到指定 Key 的原始节点（含不可见节点，全量搜索）。
    /// </summary>
    public static IHierarchicalMenuItem? FindNode(
        IEnumerable<IHierarchicalMenuItem>? items, string key);
}
```

### 12.3 算法说明（Flatten）

```
输入：根集合 items、展开集合 openKeys
输出：可见项列表（前序遍历，父在前子在后）

1. 初始化结果列表 result 与显式栈 stack；
   用 "逆序入栈" 技巧保证兄弟节点按原顺序出栈（Stack 后进先出）。
2. 环/重复保护：全局 visited: HashSet<string>（记录已产出节点的 Key）。
3. 弹出节点 node（携带 parent、depth）：
   a. 若 visited 已含 node.Key → 重复 Key，Debug.WriteLine 警告，丢弃；
   b. 否则加入 visited，构造 FlatMenuItem(item=node, parent, depth,
      hasChildren=node.HasChildren(), isOpen=openKeys.Contains(node.Key))，
      追加到 result；
   c. 若 hasChildren 且 isOpen → 将其 Children 逆序入栈（depth+1）。
4. 返回 result。

可见性：IsVisible=false 的节点在步骤 3 入栈前即被拦截（其子树自然不可达）。
复杂度：O(N)（N 为全树节点数）；空间 O(深度)。
```

**展开路径跟踪**：`Flatten` 的入参 `openKeys` 即"展开路径集合"——从根到任意可见节点的路径上，每个"有子级"的中间节点 Key 必然在 `openKeys` 中。因此：

- **选中反查**（`SelectedKey` → `SelectedItem`）：`FindByKey(Flatten(...), key)`，不可见键返回 null（→ §12.5 边界规则 ②）。
- **键盘导航**：焦点索引直接在扁平列表上 `index±1` 移动，天然跳过折叠分支（其子项不在列表内）。

### 12.4 OpenKeys 同步协议

内部状态：控件维护 `HashSet<string> _openKeys`（单一事实来源），`OpenKeys` 属性为对外视图。

| 方向 | 触发 | 行为 |
|------|------|------|
| 内部 → 外部 | 用户点击展开箭头/父项（Inline）、飞出打开/关闭（Vertical）、`AutoExpandParent` 自动展开 | 更新 `_openKeys` → 计算 diff（新增/移除）→ `SetCurrentValue(OpenKeysProperty, 新集合)`（TwoWay 写回绑定源）→ 触发 `OpenKeysChanged`（携带 diff）→ 重新 `Flatten` |
| 外部 → 内部 | 绑定源修改 `OpenKeys` | `CoerceValue` 转 `IReadOnlySet<string>`（null→空，无效 Key 忽略）→ 全量替换 `_openKeys` → 与旧集合 diff 后触发一次 `OpenKeysChanged` → 重新 `Flatten` |

要点：

1. **防递归**：内部写回与外部替换都经过同一 `CoerceValue`，用 `_isSyncingOpenKeys` 标志防止 TwoWay 回环（参照 CheckBoxGroup 的 `_isSyncing` 模式）。
2. **折叠项自动清理**：父项折叠时，其子孙 Key 一并从 `_openKeys` 移除（避免"记忆残留"导致下次展开瞬间整棵展开），`AddedKeys/RemovedKeys` 事件如实上报。
3. **AutoExpandParent 合并**：`SelectedKey` 变化且 `AutoExpandParent=true` 时，`ResolveAncestorKeys` 结果**并入** `_openKeys`（不覆盖用户已展开项），再按上表写回。

### 12.5 边界规则（Task E2.2 必须实现）

| # | 场景 | 行为 |
|---|------|------|
| ① | `ItemsSource` 为 null / 空 | `Flatten` 返回空列表；`HasItems=false`；`SelectedKey` 置 null 并触发 `SelectionChanged`（Source=Programmatic） |
| ② | `SelectedKey` 指向不可见键（折叠/隐藏/不存在） | `FindByKey` 返回 null → `SelectedKey` 回退 null，触发 `SelectionChanged`（Old=原值, New=null）。若 `AutoExpandParent=true` 且该键**存在但被折叠** → 先自动展开祖先使其可见，再完成选中（不触发回退） |
| ③ | `AutoExpandParent=false` 且程序化选中不可见项 | 保持 `SelectedKey` 不变，Debug 输出警告（不可见项不可被程序化选中） |
| ④ | 重复 Key | 扁平化以首个为准，后续重复项跳过 + Debug 警告；`SelectedKey`/`OpenKeys` 匹配首个 |
| ⑤ | `IsDisabled` 项 | 仍在扁平列表（可被鼠标看到），但键盘导航跳过、点击不选中、命令不执行 |
| ⑥ | `OpenKeys` 含无效 Key | 忽略（不影响其他键） |

---

## 13. 交互模式与展开/折叠动画

### 13.1 Inline 模式（点击展开）

- 点击**有子级**的项（含箭头）→ 切换展开/折叠（Ant Design 默认行为），**不**执行该项命令。
- 点击**叶子**项 → 选中（`SelectedKey` 写入，Source=User）+ 执行命令。
- 子级宿主 `PART_ItemChildrenHost` 使用 **Height 动画**：展开前先 `Measure` 获取子级 `DesiredHeight`，动画 `Height 0 → desired`（`Av.Duration.NavMenu.Expand` / `Av.Easing.NavMenu.Expand`）；折叠反向（`Collapse` 令牌）。宿主 `ClipToBounds=true`，动画期间子项不可聚焦（§9 ③）。
- **多级内联展开高度上溯（三级菜单）**：子级宿主高度是动画期间锁定的显式像素值——内层（第三级及更深）再展开时，若祖先宿主不增长，深层行会被父宿主 `ClipToBounds` 裁掉（表现=点了不展开）。每级收敛（动画完成 / 程序化跳变）后沿 `ParentItem` 链**上溯重测祖先宿主**并应用新高度（同步顺延动画），折叠同理反向收缩。宿主动画进行中上溯跳过，动画完成回调再收敛一次防漏。
  - **上溯重测必须先失效整棵子级子树的测量缓存**（2026-09-18）：`MeasureChildrenHeight` 是同步 `Measure`，而子级 `DesiredSize` 来自上一轮布局——当本次测量约束与上一轮**相同**（如横向可滚动容器把无限宽透传下来后，子级缓存约束即 `(∞,∞)`）且子级仍标记测量有效时，`Measure` 直接复用缓存，读不到"更深层宿主刚变化的高度"。实测（横向滚动改 `Auto` 后暴露）三级预展开时祖先宿主卡在 80 而非 120 → 第三级行被祖先宿主裁掉且不可命中。修复 = 测量前对子级子树 `InvalidateMeasureRecursive`。此前未暴露只因横向 `Disabled` 时缓存约束是 `(240,∞)`、与 `(∞,∞)` 不同而侥幸触发重测。
- **模板时序**：`OnApplyTemplate` 处于 Measure 途中，预置展开（OpenKeys 预展开）**不同步构建/测量子级**（子级模板会在测量中途应用，引发级联重测甚至递归）——延后到布局帧外收敛（幂等 + 高度 ≤0 时多帧重试）；模板重应用替换宿主时自动把已建子级重新挂载到新宿主。
- 展开/折叠完成时分别触发 `SubMenuExpanded` / `SubMenuCollapsed`。

### 13.2 Vertical 模式（悬停飞出）

- 指针悬停**有子级**的项 → 延迟（`Av.Duration.NavMenu.Hover`，默认 100ms）后打开 `Popup` 飞出面板；指针移出"项 + 面板"区域 → 延迟关闭。
- 飞出面板 `Placement=RightEdgeAlignedTop`（顶层与级联同级，锚点右缘对齐）；`MaxHeight` 绑定 `Av.Double.NavMenu.Popup.MaxHeight`；阴影 `Av.BoxShadows.NavMenu.Popup`；焦点追踪（参照 Av.Tooltip 的 TooltipManager 悬停保持逻辑）。
- **不启用 Light Dismiss**（2026-09-18，与 Av.TopMenu 2026-09-03 同款修复）：`IsLightDismissEnabled=true` 时其覆盖层铺满整个窗口并拦截命中——面板一打开锚点即被抢走指针（`PointerExited`）→ 安排关闭 → 覆盖层消失 → 锚点重获悬停 → 重开，形成与鼠标无关的「开→关→开」自持振荡（面板闪开闪合、锚点图标/悬停高亮不停切换；用户 2026-09-18 反馈"折叠后看不到二级菜单、图标一直闪"即此）。开合完全由「锚点 + 面板」区域的连续悬停 + 失焦 + `Esc` 驱动。
- **弹层逻辑父级挂到菜单**（`((ISetLogicalParent)popup).SetParent(this)`，关闭时解除）：无逻辑父级的 `Popup` 内容不会挂入窗口 overlay 宿主——表现为 `IsOpen` 已置位、锚点保持展开，但**面板始终不可见**（与 Av.TopMenu/Dropdown/Tooltip 同款做法）。本组回归用例把"弹层内容挂载到可视树 + 逻辑父级 = 菜单"固化为 headless 可断言指标。
- **悬停开关定时器互锁规则**（缺一即闪关 / 幽灵展开 / 级联丢失）：
  1. 进入**已在链内**的锚点（任意层级）→ 取消挂起关闭、不重开（旧实现只比对最深锚点 → 指针从面板/级联回到根锚点被判"未打开" → 整链闪关再重建）；
  2. 进入后未及打开延迟便离开 → 取消打开定时器（防"幽灵展开"）；
  3. 仅当退出的项是**整条链的根锚点**时安排关闭，面板内项由面板自身 `PointerExited` 覆盖；
  4. 关闭前置决策（`ExecuteHoverClose`）复查指针是否仍在「锚点 + 面板」区域，在则保持打开（Enter/Exit 因面板开合、焦点迁移错过配对时会残留"已离开"的关闭定时器）；
  5. 打开冲突面板时，锚点若落在链内**面板内容**中（面板内悬停子父项触发级联）→ 只关其更内层、父面板保持展开（否则二级面板被折叠重建、锚点图标/箭头来回切换）。
- **折叠事件单一来源**：飞出关闭由容器触发一次 `SubMenuCollapsed`；项自身在"无内联内容可折叠"分支不再重复触发（旧实现两边都发 → 同一父项连发两次事件）。
- 飞出打开/关闭同样触发 `SubMenuExpanded` / `SubMenuCollapsed`。
- Inline 模式中子级在容器内展开，**不**创建 Popup（两种模式互斥，由 `:mode-inline` / `:mode-vertical` 伪类切换模板分支）。

### 13.3 折叠图标条（IsCollapsed）

- `IsCollapsed=true`：`:collapsed` 样式 Setter 将容器 `Width` 切到 `CollapsedWidth`（用户未显式设 `Width` 时生效；显式设置时以用户为准，文档明示该边界）。
- 项仅渲染图标，**图标在外层图标条内横向居中**（AntD 惯例；`:collapsed` 伪类由容器透传到所有项）；标题与箭头隐藏。
  - 实现：图标 presenter 跨满三列（`Grid.ColumnSpan=3`）+ `HorizontalAlignment=Center` + 折叠态**清零** `Item.IconMargin`（8px 右间距会把"居中单元"整体推左 4px）；`Item.Padding` 沿用 12,0,12,0，居中基准 = 行内容区中心（64 宽条 → 32）；底部折叠开关同轴居中。
  - 取舍沿革：2026-08-26 曾居中，用户看效果后要求"两态绝对位置一致（切换不左右跳）"故改回左对齐（中心恒 21）；**2026-09-18 用户重新定案改回居中**——理由是折叠条里图标明显偏左、观感不平衡，接受"切换折叠/展开时图标横向位移 ≈11px"这一代价（`HorizontalAlignment` 变化不可动画 → 位移是**瞬时**的，本组无过渡动画；若要"滑动"效果需另加 `RenderTransform`/宽度动画，本轮未做）。消费壳里侧栏左右内边距对称时，居中于图标条即同时居中于侧栏（如 `SidebarWidth = 64 + 16` 的壳：图标绝对中心 = 侧栏中心 40）。
- **宽度自适应（2026-09-18，用户口径"改宽度不影响居中、左侧文字/图标任何时候可见、宽度不够只调横向滚动条"）**：
  - **居中基准与条宽无关**：折叠态行自然宽（图标 16 + `Item.Padding` 24 + 边框 2 = 42）≤ 视口时，`ScrollViewer` 把行拉伸到视口宽 →"行内容区中心 = 图标条几何中心"。实测 `CollapsedWidth` 48/56/64/80/96 下图标中心与折叠开关中心恒 = 条宽/2（1px 内）；纵向滚动条为覆盖式（不占布局宽）故也不影响基准。
  - **左侧恒可见**：滚动偏移从 0 开始，行内容起点是绝对坐标——展开态图标左缘恒 13、标题左缘恒 37（1 边框 + `Item.Padding.Left` 12 + 图标 16 + `Item.IconMargin` 8），与条宽无关，横向滚动永远不会把起点推出视口。
  - **宽度不够 → 横向滚动条，而不是裁切**：`PART_ScrollViewer` 横向 `Auto`（与 Av.Tree 同款策略）。行内容保留**自然宽**：标题不再被省略号吞掉，而是拿满自然宽 + 出滚动条、滚到末尾可读全（行背景随之超出视口）。默认宽度 240 + 常规标题**不出现**滚动条（护栏用例锁定）。
  - **折叠开关折叠态水平 Margin 归零**（`8,8` → `0,0`）：居中不被 Margin 推偏，且按钮所需宽度从 44 降到 28（= `CollapseButton.Size`）——条宽 ≥ 28 时按钮不再被挤压（旧实现条宽 40/36 时按钮被压到 24/20，内部 28px 底色与图标被按钮边界左右裁掉，即用户记忆中的"宽度给的太窄、左边被遮挡"）。
  - **物理下限**：条宽 < 42 时行保留自然宽（出横向滚动），居中基准随之为行中心，与条几何中心最多差 `(42 − 条宽)/2`；条宽 < 28 时折叠开关视觉本身放不下（无可再缩的余量）。故折叠条合理最小宽 ≈ 42（Gallery 滑杆给 48~80）。
  - 历史对照：2026-09-12 的同类问题是**壳外套 `ScrollViewer`** 把 240 菜单压进 236 视口导致水平裁切（当时对策 = 去掉外套，让模板自带的纵向滚动生效）。现在组件自身横向 `Auto` 把"视口比内容窄"变成**可滚动**而非裁切。
- **无图标项的文字兜底图标**：折叠态标题不可见，未配置图标的项会整列空白、无法辨识 → `FallbackToTextIcon`（默认 `true`）
  以**标题首个文本元素**（汉字即第一个汉字；代理对/组合字符按字素簇取，不会截出半个字符）生成放大字形图标
  （`TextBlock.navmenu-texticon`，字号令牌 `Av.Double.NavMenu.Item.TextIconSize`，默认 16 ≈ 标题 MD 放大一档），
  着色与几何图标同语言（`Item.Icon` / 选中 `Item.Check.Icon` / 禁用 `Item.Icon.Disabled`）。仅对**默认图标分派**生效
  （自定义 `IconTemplate` 由使用方自行兜底）；展开态标题已可见，不做兜底。
- 悬停任意**顶层父项** → 飞出子菜单（复用 §13.2 弹出机制，含其中的"不启用 Light Dismiss / 逻辑父级挂到菜单 / 悬停开关互锁"全部规则）；折叠态下 Inline/Vertical 的飞出行为一致。
- 切换触发 `MenuCollapsedChanged`；折叠/展开不改变 `SelectedKey` 与 `OpenKeys`（恢复后状态保持）。
- **容器靠左**：控件宽度是显式 `Width`，Avalonia 对"显式 Width + Stretch"按**居中**排布——放在比自身宽的容器
  （如固定宽侧栏列）里会浮到中间、两侧留对称空白。主题 Setter `HorizontalAlignment=Left` 使导航恒贴容器左缘。
  **容器列宽随折叠收窄由消费方布局负责**（推荐：`ColumnDefinitions="Auto,*"` + 侧栏 `Border Width` 绑定
  `SidebarWidth = (IsCollapsed ? 64 : 240) + 内边距`，并 `IsCollapsed="{Binding IsNavCollapsed, Mode=TwoWay}"`）——
  否则会出现"只有控件自己变窄、仍占着固定列居中浮着"的观感；Design 壳、LandMonitorOcr、SampleApp 三处已按此落地。
- **折叠开关图标用几何数据切换，不用控件 RenderTransform**：折叠态 ▶ = ◀ 几何绕 (6,6) 预烘焙的 180° 版本
  （`NavMenuExpandIconGeometry`）。实测（2026-09-12）Avalonia 12 渲染**不套用** `RenderTransformOrigin(0.5,0.5)`，
  控件旋转绕元素原点 (0,0) 生效 → 图标被画到自身盒子左上之外，再被 Button（`ClipToBounds=true`）裁掉左半，
  表现即用户反馈的"图标被截断、不在最中间"。改为切换 `Path.Data` 后图标恒居中于 12×12 盒，与行内展开箭头同机制。

### 13.4 ReducedMotion

`ThemeManager.MotionScale == 0` 时：子菜单 Height 动画与飞出动画**直接跳变**（无过渡），`Av.Transition.NavMenu.*` 不生效；悬停延迟归零。

---

## 14. 与 Ant Design Menu / Element Plus Menu 对比

| 维度 | Ant Design Menu | Element Plus Menu | AvNavMenu |
|------|-----------------|-------------------|-----------|
| 数据模型 | `items[]`（key/label/icon/children/disabled） | `MenuOption[]`（index/label/children/disabled） | `IHierarchicalMenuItem` 接口（Key 必填，含 Command/Tag） |
| 子菜单交互 | 横向 `horizontal` 悬停 / 内联 `inline` 点击 | 折叠面板/弹出层（`popper`） | `Mode` 枚举：`Inline` 点击内联 / `Vertical` 悬停飞出 |
| 选中模型 | `selectedKeys`（多选可配 `multiple`） | `model-value`（单选） | `SelectedKey` 单选 + `SelectionChanged` 事件 |
| 展开路径 | `openKeys`（受控/非受控） | `default-openeds`（一次性） | `OpenKeys` 双向绑定 + 展开/折叠 diff 事件 + 折叠清理子孙键 |
| 折叠图标条 | `inlineCollapsed`（宽度 80px） | `collapse` | `IsCollapsed` + `CollapsedWidth` 可配 |
| 自动展开父级 | `autoExpandParent` | 无（需手动配 openeds） | `AutoExpandParent=true` 默认开启 |
| 键盘导航 | 弱（Tab 可达，无方向键完整协议） | 无完整协议 | ↑↓←→ / Enter / Space / Home / End 全协议（§8） |
| 命令绑定 | `onClick` 回调 | `select` 事件 + 路由回调 | 项级 `ICommand`（参数=CommandParameter??项）+ 路由事件 |
| 图标 | `icon` 节点模板 | `icon` 插槽 | `Icon` 对象 + `IconTemplate` 自定义 |
| 主题 | CSS 变量 | SCSS 变量 | 令牌自动推导 + `ThemeMode` 明暗覆盖 |
| 自定义渲染 | `label` 函数式 | `render` 插槽 | `ItemTemplate` |
| 性能模型 | 全量渲染（大菜单需虚拟化） | 全量渲染 | 扁平化单遍 O(N)，无虚拟化（文档标注大列表限制，见 §20） |

**差异设计取舍**：选中视觉采用 **Ant 式"淡色 tint 背景 + 主色文字"**（`NavMenuRule.cs` 覆盖通用推导：`Item.Bg.Checked` → Primary 100/800 浅主色底 + `Item.Check` → Primary 主色文字 + SemiBold）；悬停/按下走 **Neutral 灰阶**（TopMenu/Dropdown 同语言），与选中底可区分。通用推导给的是实色（Primary 500/400 底 + 反白），与侧边栏"轻选中"语义不符，故由 NavMenuRule 覆盖。

---

## 15. 无障碍（Accessibility）

1. **语义角色**：容器 `AutomationProperties.AutomationId="NavMenu"` + `Role="menu"`；项 `Role="menuitem"`；飞出面板 `Role="menu"`。
2. **状态播报**：`aria-selected`（`:selected`）、`aria-expanded`（`:has-children` + `:open`）、`aria-disabled`（`:disabled`）、`aria-hidden`（`:collapsed` 下隐藏标题）。
3. **键盘可达**：全键盘协议见 §8，焦点环使用 `Av.Brush.NavMenu.Item.Focus`（对比度由 `DefaultContrastAdjuster` 保证，WCAG AA）。
4. **非颜色区分**：选中态 = 浅主色底 + 主色加粗文字（`FontWeight=SemiBold`），与悬停灰底从颜色与文字双重区分；禁用态 = 颜色变浅 + **键盘完全跳过** + 指针点击无响应（非仅靠颜色）。
5. **对比度**：正文/图标对比度符合 WCAG AA（4.5:1 / 3:1），由主题系统保证；`ThemeMode=Dark` 下同样走推导暗色值。
6. **ReducedMotion**：动画禁用见 §13.4，不影响功能。

---

## 16. 路由集成契约

> 参照现有 Demo 的 `NavigationService` 模式（`Design/Services/NavigationService.cs` + `Design/RouteConfig/`）：菜单项 `Tag` 携带路由字符串，选中后导航。

### 16.1 推荐模式（事件 + Tag 路由）

```csharp
// NavMenuDemoViewModel.cs（Demo 区 8 实现）
public partial class NavMenuDemoViewModel : ObservableObject
{
    private readonly Services.NavigationService _navigationService;

    public NavMenuDemoViewModel(Services.NavigationService navigationService)
    {
        _navigationService = navigationService;
        MenuItems = BuildMenu();
    }

    [ObservableProperty]
    private string? _selectedKey;

    [ObservableProperty]
    private List<IHierarchicalMenuItem> _menuItems;

    private List<IHierarchicalMenuItem> BuildMenu() => new()
    {
        new NavMenuItem("dashboard", "仪表盘") { Icon = "home", Tag = Routes.Home },
        new NavMenuItem("components", "组件", new[]
        {
            new NavMenuItem("components-button", "Button") { Tag = Routes.ButtonDemo },
            new NavMenuItem("components-tooltip", "Tooltip") { Tag = Routes.TooltipDemo },
        }) { Icon = "box", Tag = "components" },
    };

    // code-behind 转发（XAML 路由事件委托签名约束，参照 RadioButtonDemo 模式）
    public void OnSelectionChanged(NavMenuSelectionChangedEventArgs e)
    {
        if (e.SelectedItem?.Tag is string route && _navigationService is not null)
            _navigationService.NavigateTo(route);
    }
}
```

```xaml
<av:AvNavMenu
    ItemsSource="{Binding MenuItems}"
    SelectedKey="{Binding SelectedKey}"
    SelectionChanged="OnSelectionChanged" />
```

### 16.2 推荐模式（命令驱动）

```csharp
// 项级命令
new NavMenuItem("settings", "系统设置")
{
    Icon = "gear",
    Command = NavigateCommand,          // IAsyncRelayCommand<string>
    CommandParameter = Routes.Settings, // 参数 = 路由
    Tag = Routes.Settings,
};
```

### 16.3 初始化同步

页面加载时若 `SelectedKey` 指向深层页面（如刷新后恢复），依赖 `AutoExpandParent=true` 自动展开路径（§12.5 ②）；Demo 区 8 同时演示"侧边栏菜单选中 ↔ 当前页面"双向一致。

---

## 17. 单元测试矩阵

> 项目：`Av.NavMenu.Tests`（参照 `Av.Button.Tests` / `Av.TextBox.Tests` 结构），覆盖 Task E2.2 数据模型与扁平化、E2.3 选中/键盘逻辑。

| # | 用例 | 预期 |
|---|------|------|
| 1 | `NavMenuItem` 默认值 | `Title/Icon/Command/CommandParameter/Tag` 为 null，`IsDisabled=false`，`IsVisible=true`，`Children=null`，`Key` 保持构造值 |
| 2 | `HasChildren()` / `IsLeaf()` 扩展 | Children=null / 空集合 → false / true；非空 → true / false |
| 3 | `Flatten` 基础顺序 | 3 层树 + 全展开 openKeys → 前序列表（父先于子，兄弟按原序） |
| 4 | `Flatten` 展开分支裁剪 | 父未展开 → 其子树不在结果中 |
| 5 | `Flatten` 隐藏项裁剪 | `IsVisible=false` 的项及其整棵子树被跳过 |
| 6 | `Flatten` 空输入 | items=null / 空集合 → 空列表；openKeys=null 视为空 |
| 7 | `Flatten` 重复 Key 环保护 | 重复 Key 只产出首个，无死循环（带超时断言） |
| 8 | `SelectedKey` 双向（外部→内部） | 设置 `SelectedKey` → `SelectedItem` 反查正确；无效键回退 null 并触发 `SelectionChanged`（New=null） |
| 9 | `SelectedKey` 双向（内部→外部） | 点击项 → `SelectedKey` 写回绑定源（TwoWay），事件 `OldKey/NewKey/Source=User` 正确 |
| 10 | `AutoExpandParent` 展开路径 | 程序化选中深层节点 → 祖先 Key 全部并入 `OpenKeys`（不覆盖用户已展开项） |
| 11 | `AutoExpandParent=false` 不可见选中 | `SelectedKey` 保持不变，输出警告（不抛异常） |
| 12 | `OpenKeys` 同步（内部→外部） | 展开子菜单 → `OpenKeys` 增加该 Key；折叠 → 移除；事件 `AddedKeys/RemovedKeys` 正确 |
| 13 | `OpenKeys` 同步（外部→内部）+ 无效键 | 外部替换集合生效；无效 Key 被忽略；折叠父项时子孙 Key 一并清理 |
| 14 | `IsCollapsed` 切换 | 切换触发 `MenuCollapsedChanged`；扁平列表只剩顶层；`CollapsedWidth` 生效 |
| 15 | 折叠恢复状态保持 | 折叠前选中/展开状态在恢复后保持（`SelectedKey`/`OpenKeys` 不变） |
| 16 | 键盘导航 ↑↓ | 焦点在可见扁平项间移动；`IsDisabled` 项被跳过 |
| 17 | 键盘导航 ←→ | `→` 展开/进入子级；`←` 折叠/回到父级（Home/End 到首尾） |
| 18 | Enter 选中 + 命令执行 | Enter 写入 `SelectedKey`（Source=Keyboard）并执行 `Command`，参数 = `CommandParameter ?? 项自身` |
| 19 | 禁用项交互 | 点击不选中、命令不执行、键盘跳过（§12.5 ⑤） |
| 20 | Mode / ThemeMode 切换 | `Mode` 切换伪类 `:mode-inline/:mode-vertical`；`ThemeMode=Light/Dark` 覆盖、`Auto` 跟随全局（伪类断言） |

---

## 18. Demo 区规划

> `Design/Views/NavMenuDemo/NavMenuDemoView.axaml + .axaml.cs + NavMenuDemoViewModel.cs` + 路由注册（`Routes.NavMenuDemo` / `RouteRegistry` / `AppShellView` 侧边栏，插入「Notification 通知」之后）。

| 区 | 标题 | 覆盖内容 |
|----|------|----------|
| 1 | 基础多级导航 | `Mode=Inline` 三层菜单，点击展开/折叠 Height 动画，叶子点击选中 |
| 2 | 默认展开 | `OpenKeys` 初始值 + `AutoExpandParent` 自动展开路径 |
| 3 | 折叠模式 | `IsCollapsed` 图标条 + `CollapsedWidth` + 底部折叠开关 + 悬停弹出子菜单 |
| 4 | 选中态与事件 | `SelectedKey` 双向绑定 + `SelectionChanged` 事件卡（Old/New/Source）+ 禁用项 |
| 5 | 禁用与隐藏项 | `IsDisabled` 视觉 + `IsVisible=false` 整树隐藏 |
| 6 | 键盘导航 | ↑↓←→ / Enter / Space / Home / End 操作说明 + 焦点环展示 |
| 7 | 自定义图标与模板 | `IconTemplate`（字体图标/Geometry）+ `ItemTemplate` 自定义项渲染 |
| 8 | 路由集成 | `SelectedKey` + `Tag` 路由 → `NavigationService.NavigateTo` 页面切换（§16.1） |
| 9 | 主题切换 | `ThemeMode=Auto/Light/Dark` 对比 + 全局主题热切换联动 |
| 10 | Vertical 模式 | `Mode=Vertical` 悬停飞出子菜单（级联面板、阴影、MaxHeight） |

---

## 19. 迁移指南

### 从"ListBox 手写菜单"迁移

```csharp
// ❌ 旧代码：ListBox + 平铺项 + 手写展开逻辑
// listBox.ItemsSource = flatItems; // 展开逻辑散落在各处

// ✅ 新代码：层级模型 + OpenKeys/SelectedKey 自动管理
navMenu.ItemsSource = BuildHierarchicalMenu();
navMenu.SelectedKey = "dashboard";
```

### 从 Avalonia 内置 TreeView 迁移

TreeView 面向"数据浏览/多选"，NavMenu 面向"导航"：TreeView 的 `TreeDataTemplate` 换为 `IHierarchicalMenuItem`（`Children` 自动递归），`SelectedItem` 换为 `SelectedKey`，展开集合由 `OpenKeys` 接管（TreeView 需手写 `IsExpanded` 绑定）。

### 从 WPF Menu 迁移

`MenuItem.Header` → `Title`；`MenuItem.Icon` → `Icon`；`MenuItem.IsEnabled` → `IsDisabled`；`MenuItem.Command` → `Command`；`Click` 事件 → `SelectionChanged` + 项级 `Command`；`IsChecked` 单选逻辑 → `SelectedKey`。

---

## 20. 常见问题

### Q1：如何让选中项自动展开其父级？

`AutoExpandParent=true`（默认）。程序化设置深层 `SelectedKey` 时祖先自动并入 `OpenKeys`（§12.5 ②）。

### Q2：`OpenKeys` 为什么用集合而不是单项？

导航菜单允许多个父级同时展开（Ant 同款）。绑定 `ObservableCollection<string>` 即可双向同步（§12.4）。

### Q3：点击有子级的父项为什么不执行命令？

Inline 模式点击父项 = 展开/折叠（Ant 默认行为）。需要"父项也可点击"时，给父项配 `Command` 并在子级用 `Vertical` 模式（悬停展开、点击执行）。

### Q4：`ThemeMode` 和全局主题什么关系？

`Auto` 跟随全局；`Light`/`Dark` 仅覆盖菜单自身表面（如"左侧导航固定深色、右侧内容随全局"的经典布局），不改变全局（§3.2）。

### Q5：折叠后 `SelectedKey` 会丢吗？

不会。折叠只影响渲染宽度与子级可见性，`SelectedKey`/`OpenKeys` 状态保留（§13.3，测试用例 15）。

### Q6：为什么选中态是"浅主色 tint 底"而不是实底/反白？

`GenericComponentBrushRule` 只能推导实色（`Item.Bg.Checked` → Primary 500/400 底 + 反白字），对侧边栏过重；`NavMenuRule.cs` 已覆盖为 Ant 式"浅主色底（Primary 100/800）+ 主色文字"，悬停/按下走 Neutral 灰阶（TopMenu/Dropdown 同语言），悬停与选中可区分（2026-09-02 定稿）。

### Q7：菜单项特别多会卡吗？

扁平化是单遍 O(N)。上万项时建议：减少展开层级 + 分模块挂 `IsVisible=false`；完整虚拟化在 Roadmap（`AvNavMenu` 项宿主为 StackPanel，未虚拟化）。

### Q8：`Width` 显式设置了，`CollapsedWidth` 不生效？

设计如此：用户显式设置 `Width` 后折叠态以用户为准（§13.3 边界）。不显式设置时折叠态自动切到 `CollapsedWidth`。

---

## 21. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.0 | 2026-08-12 | 初始文档（Task E2.1）：21 章完整设计——18 属性行 / 3 枚举 / 5 路由事件 / 52 令牌 / 20 测试用例 / 10 Demo 区；`IHierarchicalMenuItem` + `NavMenuItem` + `MenuFlattener` 契约就绪，可直接进入 Task E2.2 |
| v1.1.0 | 2026-09-12 | 缺陷修复三则：① **折叠开关图标截断/偏移** 根因 = 控件 `RenderTransform` 旋转未套用 `RenderTransformOrigin`（Avalonia 12 渲染绕元素原点），改为几何 `Data` 切换（`NavMenuExpandIconGeometry` 预烘焙 180°）+ 模板移除 `RenderTransformOrigin` + 模板测试改写为"无 RenderTransform + 几何落在 12×12 盒内"；② 新增 `FallbackToTextIcon`（折叠态无图标项以标题首字素放大兜底，令牌 `NavMenu.Item.TextIconSize`，仅默认图标分派生效）；③ 主题 Setter `HorizontalAlignment=Left`（导航侧栏恒靠左，不再在固定宽列里居中浮动），壳集成推荐"Auto 列 + 侧栏宽绑定折叠态"。测试 **140/140 绿**（+6 新增用例：靠左两态 ×1、文字兜底 ×5；折叠图标模板用例为改写）；三处消费壳（Design AppShell、LandMonitorOcr、SampleApp）同步改造 |
| v1.2.0 | 2026-09-18 | 两类用户报告修复：① **折叠态悬停飞出"看不到二级菜单 + 图标一直闪"**——NavMenu 的飞出状态机是 Av.TopMenu 加固前的拷贝，六项对齐：不启用 Light Dismiss（覆盖层抢锚点指针 → 「开→关→开」自持振荡）、弹层挂逻辑父级（否则 overlay 宿主不挂载、面板不可见）、悬停打开不抢焦点（`OpenPopup` 拆 `OpenPopupCore(anchor, focusFirst)`；关闭仅在焦点原本位于链内时恢复）、悬停开关互锁五条（已在链内锚点取消挂起关闭、`_openScheduledFor` 防幽灵展开、只按根锚点安排关闭、关闭 tick 前复查指针、`CloseConflictingPopups` 认面板内容成员）、`SubMenuCollapsed` 单一来源（容器触发，项只在真的折叠内联内容时触发）、面板内项恒 `Mode=Vertical`（子级只由级联面板承载，不在面板里内联展开）；② **折叠态图标/折叠开关居中于图标条**（AntD 惯例，推翻 08-26 的"两态绝对位置一致"，接受切换时横向位移）。测试 **159/159 绿**（+16 新增：同步调度决策 12 + 异步真实鼠标 4；布局 3 例改写为居中口径），Av.TopMenu.Tests 66/66 不受影响 |
| v1.3.0 | 2026-09-18 | **宽度自适应三则（用户："菜单宽度调整后不能影响居中；宽度太窄导致左边被遮挡是 bug；宽度不够显示文字应该有横向滚动条、左侧文字或图标任何时候可见"）**：① `PART_ScrollViewer` 横向 `Disabled` → **`Auto`**（与 Av.Tree 同款）——行内容保留自然宽，宽度不足时出现横向滚动条而不是裁切，标题不再被省略号吞掉、滚到末尾可读全；宽度足够时行仍被拉伸到视口宽，故**折叠态居中基准 = 图标条几何中心且与条宽无关**（实测 48/56/64/80/96 下图标与折叠开关中心恒 = 条宽/2；默认 240 常规标题不出现滚动条）。② **折叠开关折叠态水平 Margin 归零**（`8,8`→`0,0`）：按钮所需宽度 44→28，条宽 ≥ 28 不再被挤压裁切（旧实现条宽 40/36 时按钮被压到 24/20、内部 28px 底色与图标被左右裁掉）。③ 顺带修出并修复横向 `Auto` 暴露的**潜伏缺陷**：`MeasureChildrenHeight` 同步 `Measure` 会复用子级上一轮布局缓存（约束相同即 `(∞,∞)` 时），导致三级预展开祖先宿主卡在 80 而非 120、第三级行被裁且不可命中——改为测量前对子级子树 `InvalidateMeasureRecursive`。测试 **166/166 绿**（+7 新用例：居中随条宽 ×5 档 / 微型条宽不挤压不裁切 / 窄宽度左侧可见 / 横向滚动替代裁切 / 默认宽无滚动条 / 纵向溢出不影响居中 / 三级缩进行可滚动到达），Av.TopMenu.Tests 66/66 不受影响 |

---

*文档版本: v1.3.0 | 组件版本: Av.NavMenu*
