# Av.Dropdown 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-08-12
> **状态**: 已完成（Task E1.1）
> **相关任务**: `组件开发后续计划.md` § Phase E · 组件 E1 · Task E1.1 ~ E1.3
> **参考蓝本**: [Av.Drawer.md](./Av.Drawer.md) / [Av.Tooltip.md](./Av.Tooltip.md) / [Av.Select.md](./Av.Select.md)
> **主题依据**: `主题系统-通用组件规则.md`（GenericComponentBrushRule 命名约定自动推导，无需手写 Rule）

> **⚠️ 设计稿声明**：本文档是**设计稿**，组件尚未实现。文档即需求——Task E1.2（Menu 数据结构 + 呈现层）与 Task E1.3（Popup 定位 + 键盘导航 + 主题 + Demo）将**完全按本文档实现**。所有属性、枚举、事件、令牌、PART、伪类、交互行为均为实现目标；如有冲突以本文档为准。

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
11. [触发模式与 Placement](#11-触发模式与-placement)
12. [数据与呈现模型（IMenuItem + 递归 ItemsControl）](#12-数据与呈现模型imenuitem--递归-itemscontrol)
13. [子菜单与展开/收起动画](#13-子菜单与展开收起动画)
14. [与 Avalonia 原生 Menu / ToolTip / Select 的差异](#14-与-avalonia-原生-menu--tooltip--select-的差异)
15. [无障碍（Accessibility）](#15-无障碍accessibility)
16. [与 FormItem 集成契约](#16-与-formitem-集成契约)
17. [单元测试矩阵](#17-单元测试矩阵)
18. [Demo 区规划](#18-demo-区规划)
19. [迁移指南](#19-迁移指南)
20. [常见问题](#20-常见问题)
21. [版本历史](#21-版本历史)

---

## 1. 概述

`Av.Dropdown` 程序集提供**下拉菜单**组件族，命名空间 `Av.Dropdown.Controls`，包含 4 个核心控件类型 + 1 个数据接口：

| 类型 | 基类 | 职责 |
|------|------|------|
| **`AvDropdown`** | `TemplatedControl` | 主控件：包裹任意触发器内容 + 弹出 Menu 面板 |
| **`AvMenuItem`** | `TemplatedControl`，实现 `IMenuItem` | 菜单项：标题/图标/命令/可勾选/快捷键/子菜单嵌套 |
| **`AvMenuSeparator`** | `Control`，实现 `IMenuItem` | 分隔线 |
| **`AvSubMenu`** | `HeaderedItemsControl` | 子菜单容器：递归 ItemsControl + 子菜单弹出层 |
| **`IMenuItem`** | 接口（`Av.Dropdown.Models`） | 菜单数据契约，支持数据驱动（ViewModel 实现） |

组件提供 2 种触发模式（`Click` / `Hover`）、12 方位弹出（与 `AvTooltip` 对齐）、子菜单递归嵌套、分组与分隔线、键盘导航（↑↓←→ / Enter / Esc / Home / End）、点击外部关闭、展开/收起缩放 + 透明度动画。所有样式均通过 `DynamicResource` 引用，颜色由 `GenericComponentBrushRule` 按命名约定自动推导，支持主题动态切换。

> **与 Avalonia 原生 `Menu` / `ToolTip` 的关键差异**（详见 §14）：
> 1. **任意触发器**：`Content` 或附加属性均可作为触发器，不限于菜单栏结构；原生 `Menu` 需挂在 `Menu` 控件树中
> 2. **主题化**：颜色/尺寸/动画全部走 `Av.*` 令牌 + 自动推导，原生样式不可控
> 3. **数据驱动**：`IMenuItem` 接口 + 递归 ItemsControl，ViewModel 可直接实现接口
> 4. **12 方位定位**：与 `AvTooltip` 一致的 12 方位枚举 + 自动翻转

### 核心能力

- **触发器灵活**：`Content` 包裹模式 + `AvDropdown.Menu` 等附加属性模式（Tooltip 式，作用于任意控件）
- **2 种触发模式**：`Click`（点击切换）/ `Hover`（悬停展开，TopMenu 场景）
- **12 方位弹出**：`DropdownPlacement` 枚举，空间不足自动翻转（`ActualPlacement` 反映）
- **子菜单嵌套**：`AvMenuItem.ItemsSource` 非空即呈现为子菜单（`:submenu`），深度不限
- **分组与分隔线**：`IMenuItem.GroupName` 分组头 + `IsSeparator` / `AvMenuSeparator` 分隔线
- **键盘导航**：↑↓ 移动、←→ 进出子菜单、Enter 执行、Esc 关闭、Home/End 跳转
- **点击外部关闭**：`Popup.IsLightDismissEnabled`（默认开）
- **动画**：面板缩放 + 透明度（`Scale 0.95→1` + `Opacity 0→1`），时长/缓动走令牌
- **ReducedMotion**：`ThemeManager.MotionScale == 0` 时禁用全部动画（瞬时开合）
- **主题动态切换**：全部走 `DynamicResource`，颜色由命名约定自动推导（零 Rule 开发）

### 视觉概览

```
    ┌──────────────────┐
    │  [触发器内容] ▼  │  ← AvDropdown（PART_Root + PART_ContentPresenter）
    └────────┬─────────┘
             │ Placement=Bottom
    ┌────────▼─────────┐
    │  PART_MenuPanel  │  ← 菜单面板（Bg/Border/Shadow/圆角/MinWidth/MaxHeight）
    │  ┌─────────────┐ │
    │  │ 新建文件     │ │  ← AvMenuItem（Icon + Header + InputGestureText）
    │  │ 打开文件  Ctrl+O│
    │  ├─────────────┤ │  ← AvMenuSeparator / IsSeparator=true
    │  │ 最近使用     │ │  ← GroupHeader（分组头）
    │  │   └ 文档A    │ │
    │  │   └ 文档B    │ │
    │  ├─────────────┤ │
    │  │ 导出 ▸       │ │  ← :submenu 项（→ 展开 AvSubMenu 弹出层）
    │  └─────────────┘ │
    └──────────────────┘
```

---

## 2. 属性列表

### 2.1 AvDropdown 控件属性（StyledProperty）

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Content` | `object?` | `null` | 触发器内容：`string` 直接显示文本；`object` 渲染为 ContentPresenter 内容（Button/图标/任意控件）。为 `null` 时控件渲染为空触发器（此时应通过附加属性模式或代码控制开合） |
| `ItemsSource` | `IEnumerable?` | `null` | 菜单数据源，元素须为 `IMenuItem`（或可被 `ItemTemplate` 呈现的对象）。为 `null` 时菜单面板为空 |
| `ItemTemplate` | `IDataTemplate?` | `null` | 菜单项自定义数据模板；为 `null` 时使用内置 `AvMenuItem` 呈现 |
| `IsDropDownOpen` | `bool` | `false` | 菜单面板是否展开；可双向绑定（TwoWay 语义），代码可读写 |
| `Trigger` | `DropdownTrigger` | `Click` | 触发模式：`Click`（点击切换）/ `Hover`（悬停展开 + 离开关闭，详见 §11） |
| `Placement` | `DropdownPlacement` | `Bottom` | 首选弹出方位，12 种选择（详见 §3.2）；空间不足自动翻转 |
| `CloseOnSelect` | `bool` | `true` | 选中（激活）菜单项后是否自动关闭面板；`false` 时面板保持展开 |
| `CloseOnEscape` | `bool` | `true` | 按 `Esc` 是否关闭面板 |
| `IsLightDismissEnabled` | `bool` | `true` | 点击触发器外部区域是否自动关闭面板（映射到 `Popup.IsLightDismissEnabled`） |
| `HorizontalOffset` | `double` | `0` | 水平偏移量（像素），正值向右 |
| `VerticalOffset` | `double` | `0` | 垂直偏移量（像素），正值向下（与 `Placement` 计算叠加） |

> 面板 `MinWidth` / `MaxHeight` 等几何约束由主题令牌 `Av.Double.Dropdown.Panel.Size.*` 提供（§5.2 / §3.6.5 强制项），不设属性；如需覆盖请使用样式 Setter 或主题重载。

### 2.2 AvDropdown 只读派生属性（DirectProperty）

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `ActualPlacement` | `DropdownPlacement` | 实际弹出方位（首选方位空间不足时自动翻转后的结果），只读 |
| `HasItems` | `bool` | `ItemsSource` 是否非空且含至少一个元素，只读 |

### 2.3 AvDropdown 附加属性（AttachedProperty，作用于任意 `Control`）

附加属性模式：将下拉菜单"贴"到任意控件上，宿主无需被包裹，由 `AvDropdown` 内部动态创建弹出层（与 `AvTooltip` 附加属性服务同构）。宿主控件必须已挂入视觉树。

| 附加属性名 | 类型 | 默认值 | 说明 |
|------------|------|--------|------|
| `AvDropdown.Menu` | `IEnumerable<IMenuItem>?` | `null` | 附加模式的菜单数据源（等价实例 `ItemsSource`） |
| `AvDropdown.IsOpen` | `bool` | `false` | 附加模式的展开状态（等价实例 `IsDropDownOpen`） |
| `AvDropdown.MenuTrigger` | `DropdownTrigger` | `Click` | 附加模式的触发方式（等价实例 `Trigger`） |
| `AvDropdown.MenuPlacement` | `DropdownPlacement` | `Bottom` | 附加模式的弹出方位（等价实例 `Placement`） |

> 附加模式未单独暴露的配置（`CloseOnSelect` / `CloseOnEscape` / `IsLightDismissEnabled` / 偏移）沿用实例默认值。
> 访问器：`AvDropdown.GetMenu(control)` / `AvDropdown.SetMenu(control, items)` 等。

```xml
<!-- 附加属性模式：任意控件直接获得下拉菜单 -->
<Button Content="更多操作"
        avdd:AvDropdown.Menu="{Binding MoreMenu}"
        avdd:AvDropdown.MenuPlacement="BottomRight" />
```

### 2.4 AvMenuItem 控件属性（StyledProperty）

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Header` | `object?` | `null` | 菜单项标题：`string` 显示文本；`object` 渲染为 ContentPresenter（如带图标的复合标题） |
| `Icon` | `object?` | `null` | 菜单项图标（Geometry / Path / 任意控件）；为 `null` 时图标槽位收为 0 宽（`:has-icon`，见 §7.2） |
| `Command` | `ICommand?` | `null` | 激活时执行的命令；`CanExecute=false` 时该项自动禁用（`:disabled`） |
| `CommandParameter` | `object?` | `null` | 传给 `Command` 的参数 |
| `IsChecked` | `bool?` | `null` | 选中态三态：`null`=未定义（无勾选显示）、`false`=未选中、`true`=选中（显示勾选标记） |
| `IsSeparator` | `bool` | `false` | 是否为分隔线（数据驱动菜单中 `IMenuItem.IsSeparator=true` 等价）；`true` 时忽略其他呈现属性 |
| `InputGestureText` | `string?` | `null` | 快捷键提示文本（如 `"Ctrl+O"`），仅展示不消费按键 |
| `ItemsSource` | `IEnumerable?` | `null` | 子菜单项集合；非空时该项呈现为子菜单（`:submenu` + 右侧箭头），悬停/高亮展开 `AvSubMenu` 弹出层 |
| `ItemTemplate` | `IDataTemplate?` | `null` | 子菜单项自定义数据模板（仅 `ItemsSource` 非空时生效） |
| `GroupName` | `string?` | `null` | 所属分组名。分组头自动渲染；同一分组内可勾选项按单选语义联动（互斥勾选） |
| `IsEnabled` | `bool`（继承 `InputElement`） | `true` | 是否可用；禁用项不可高亮、不可激活（键盘导航跳过） |

### 2.5 AvMenuItem 只读派生属性（DirectProperty）

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `IsHighlighted` | `bool` | 是否为键盘导航当前高亮项（与 `:highlighted` 伪类同步），只读 |
| `HasItems` | `bool` | `ItemsSource` 是否非空，只读 |
| `IsSubMenu` | `bool` | 是否为子菜单项（`HasItems == true`），只读，驱动 `:submenu` 伪类 |

### 2.6 AvMenuSeparator 属性

无自定义属性。继承 `Control`；`IsEnabled` 恒为 `false`（不参与交互与导航）。实现 `IMenuItem` 时 `IsSeparator` 恒为 `true`。

### 2.7 AvSubMenu 属性（StyledProperty + DirectProperty）

`AvSubMenu` 继承 `HeaderedItemsControl`（自带 `Header` / `ItemsSource` / `ItemTemplate`），新增：

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `IsOpen` | `bool` | `false` | 子菜单弹出层是否展开（由父项高亮/悬停驱动，也可代码控制） |
| `IsHighlighted` | `bool` | `false` | 是否为当前键盘高亮目标（DirectProperty，只读） |
| `HasItems` | `bool` | `false` | `ItemsSource` 是否非空（DirectProperty，只读） |

---

## 3. 枚举类型

### 3.1 DropdownTrigger

```csharp
/// <summary>
/// Dropdown 触发模式。
/// </summary>
public enum DropdownTrigger
{
    /// <summary>点击触发器切换展开/收起（默认）</summary>
    Click,
    /// <summary>悬停触发器展开，指针离开触发器与面板区域后关闭（TopMenu 场景）</summary>
    Hover
}
```

### 3.2 DropdownPlacement

与 `Av.Tooltip` 的 `TooltipPlacement` **完全对齐**（12 值，命名规则：方向 + 对齐），方便定位逻辑复用与迁移：

```csharp
/// <summary>
/// Dropdown 弹出方位，12 种选择。
/// 命名规则：方向 + 对齐（Bottom = 下方居中对齐，BottomLeft = 下方左对齐，BottomRight = 下方右对齐）。
/// </summary>
public enum DropdownPlacement
{
    /// <summary>上方居中</summary>
    Top,
    /// <summary>上方左对齐</summary>
    TopLeft,
    /// <summary>上方右对齐</summary>
    TopRight,
    /// <summary>下方居中（默认）</summary>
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

---

## 4. 路由事件

### 4.1 AvDropdown 路由事件

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `DropDownOpened` | Bubble | `RoutedEventArgs` | 菜单面板展开动画开始后触发 |
| `DropDownClosed` | Bubble | `RoutedEventArgs` | 菜单面板收起后触发 |
| `ItemClicked` | Bubble | `ItemClickedEventArgs` | 任意可交互菜单项被激活（鼠标点击 / 键盘 Enter / Space）时触发，沿视觉树冒泡 |

### 4.2 AvMenuItem 路由事件

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `Click` | Bubble | `RoutedEventArgs` | 该项被激活时触发（激活 = 点击 / 键盘 Enter / Space；先执行 `Command`，再触发事件） |

### 4.3 AvSubMenu 路由事件

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `Opened` | Bubble | `RoutedEventArgs` | 子菜单弹出层展开后触发 |
| `Closed` | Bubble | `RoutedEventArgs` | 子菜单弹出层收起后触发 |

### 4.4 ItemClickedEventArgs 数据

```csharp
namespace Av.Dropdown.Events;

/// <summary>
/// 菜单项激活事件参数（命名空间 Av.Dropdown.Events）。
/// </summary>
public class ItemClickedEventArgs : RoutedEventArgs
{
    public ItemClickedEventArgs(RoutedEvent routedEvent, object? source, IMenuItem? item)
        : base(routedEvent, source) => Item = item;

    /// <summary>被激活的菜单项数据（可能为 null：如分组头/分隔线不可激活，不会触发本事件）</summary>
    public IMenuItem? Item { get; }
}
```

---

## 5. 主题资源令牌

> 颜色由 `GenericComponentBrushRule` 按命名约定自动推导（详见 `主题系统-通用组件规则.md`）：下表「推导」列给出 Light/Dark 的推导结果（`palette:Neutral:0/800` 等），实际值随主题调色板变化，无需手写 Rule。**模板引用键 = toml 声明键**（ThemeKeyAuditor 启动审计保证闭环）。

### 5.1 画刷令牌（Av.Brush.Dropdown.*）

| 令牌键 | 类型 | 推导（Light / Dark） | 说明 |
|--------|------|----------------------|------|
| `Av.Brush.Dropdown.Menu.Background` | SolidColorBrush | `Neutral:0` / `Neutral:800` | 菜单面板背景（含 Background → 容器背景色） |
| `Av.Brush.Dropdown.Menu.Border` | SolidColorBrush | `Neutral:300` / `Neutral:600` | 菜单面板边框 |
| `Av.Brush.Dropdown.Menu.Foreground` | SolidColorBrush | `Neutral:900` / `Neutral:50` | 面板默认文字色（含 Foreground → 主要文字） |
| `Av.Brush.Dropdown.Menu.Shadow` | SolidColorBrush | `#1A000000` / `#1A000000` | 面板阴影（含 Shadow → 固定半透明黑） |
| `Av.Brush.Dropdown.Foreground.Disabled` | SolidColorBrush | `Neutral:600`(实色) / `Neutral:200`(实色) | 触发器禁用态文字色（`:disabled` 时仅换前景，不再整体降透明度） |
| `Av.Brush.Dropdown.Item.Background` | SolidColorBrush | `Neutral:0` / `Neutral:800` | 菜单项默认背景（与面板同色，视觉透明） |
| `Av.Brush.Dropdown.Item.Background.Disabled` | SolidColorBrush | `Neutral:100`(实色) / `Neutral:700`(实色) | 禁用项背景（组件样式已不再使用，禁用项只灰化文字/图标） |
| `Av.Brush.Dropdown.Item.Bg.Hover` | SolidColorBrush | `Neutral:200` / `Neutral:700` | 悬停/指针悬停高亮（含 Bg → 中性轨道色；命名用 `Bg` 而非 `Background.Hover`，保证自动推导出与默认背景不同的高亮色） |
| `Av.Brush.Dropdown.Item.Bg.Pressed` | SolidColorBrush | `Neutral:200` / `Neutral:700` | 按下高亮（自动推导中性系无 Pressed 阶偏移，与悬停同色，实现上允许省略） |
| `Av.Brush.Dropdown.Item.Foreground` | SolidColorBrush | `Neutral:900` / `Neutral:50` | 菜单项文字 |
| `Av.Brush.Dropdown.Item.Foreground.Disabled` | SolidColorBrush | `Neutral:600`(实色) / `Neutral:200`(实色) | 禁用项文字 |
| `Av.Brush.Dropdown.Item.Icon` | SolidColorBrush | `Neutral:300` / `Neutral:600` | 菜单项图标（含 Icon → 中性图标色） |
| `Av.Brush.Dropdown.Item.Icon.Disabled` | SolidColorBrush | `Neutral:600`(实色) / `Neutral:200`(实色) | 禁用项图标 |
| `Av.Brush.Dropdown.Item.Checked` | SolidColorBrush | `Primary:500` / `Primary:400` | 选中标记（勾选图标）颜色（含 Checked → 主色） |
| `Av.Brush.Dropdown.Item.Focus` | SolidColorBrush | `Primary:500`(α0.5) / `Primary:400`(α0.5) | 键盘导航高亮背景（含 Focus → 主色半透明） |
| `Av.Brush.Dropdown.SubMenu.Bg.Hover` | SolidColorBrush | `Neutral:200` / `Neutral:700` | 子菜单标题悬停背景 |
| `Av.Brush.Dropdown.SubMenu.Icon` | SolidColorBrush | `Neutral:300` / `Neutral:600` | 子菜单展开箭头颜色 |
| `Av.Brush.Dropdown.Separator` | SolidColorBrush | `Neutral:300` / `Neutral:400` | 分隔线颜色（未命中特殊语义 → 中性兜底） |
| `Av.Brush.Dropdown.GroupHeader.Label` | SolidColorBrush | `Neutral:600` / `Neutral:300` | 分组头文字（含 Label → 次要文字） |

> **命名约定说明**（供实现者遵守）：`Item.Background` 默认项背景；悬停/按下用 `Item.Bg.Hover` / `Item.Bg.Pressed`（`Bg` 段命中「轨道/基底」映射，自动与默认背景区分）；键盘高亮用 `Item.Focus`；勾选标记用 `Item.Checked`（**不得**用作文字色，否则自动推导为 Primary 与勾选背景混淆）。

### 5.2 尺寸令牌（Av.Double.Dropdown.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Double.Dropdown.Panel.Size.MinWidth` | double | 160 | 菜单面板最小宽度（不足时按内容撑开） |
| `Av.Double.Dropdown.Panel.Size.MaxHeight` | double | 360 | 菜单面板最大高度（超出时 PART_ScrollViewer 滚动；**§3.6.5 强制项**） |
| `Av.Double.Dropdown.Panel.Offset` | double | 4 | 面板与触发器之间的间距（叠加在 Placement 计算上） |
| `Av.Double.Dropdown.Item.Size.Height` | double | 32 | 菜单项行高 |
| `Av.Double.Dropdown.Item.Size.IconSize` | double | 16 | 图标槽位尺寸（Icon / 勾选标记 / 子菜单箭头统一） |
| `Av.Double.Dropdown.Item.Size.Gap` | double | 8 | 图标与标题之间的间距 |
| `Av.Double.Dropdown.SubMenu.Size.ArrowSize` | double | 8 | 子菜单箭头尺寸 |
| `Av.Double.Dropdown.FontSize` | double | 13 | 菜单项字号 |
| `Av.Double.Dropdown.GroupHeader.FontSize` | double | 12 | 分组头字号 |

### 5.3 厚度令牌（Av.Thickness.Dropdown.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Thickness.Dropdown.Panel.Padding` | Thickness | 4,4,4,4 | 面板内边距（项列表与外框的留白） |
| `Av.Thickness.Dropdown.Border` | Thickness | 1,1,1,1 | 面板边框厚度 |
| `Av.Thickness.Dropdown.Item.Padding` | Thickness | 12,0,12,0 | 菜单项内边距（左右 12，垂直由行高控制） |
| `Av.Thickness.Dropdown.Separator.Margin` | Thickness | 12,4,12,4 | 分隔线外边距 |
| `Av.Thickness.Dropdown.GroupHeader.Margin` | Thickness | 12,8,12,4 | 分组头外边距 |

### 5.4 圆角令牌（Av.Corner.Dropdown.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Corner.Dropdown.Panel` | CornerRadius | 6 | 菜单面板圆角 |
| `Av.Corner.Dropdown.Item` | CornerRadius | 4 | 菜单项悬停/高亮背景圆角 |

### 5.5 动画令牌（Av.Duration.Dropdown.* / Av.Easing.Dropdown.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Duration.Dropdown.Panel.Show` | Duration | 0:0:0.150 | 面板展开动画时长 |
| `Av.Duration.Dropdown.Panel.Hide` | Duration | 0:0:0.100 | 面板收起动画时长 |
| `Av.Duration.Dropdown.Item.Background` | Duration | 0:0:0.080 | 菜单项背景（hover/checked/disabled）过渡时长 |
| `Av.Duration.Dropdown.SubMenu.Show` | Duration | 0:0:0.100 | 子菜单弹出层展开时长 |
| `Av.Easing.Dropdown.Panel.Show` | Easing | CubicEaseOut | 面板展开缓动 |
| `Av.Easing.Dropdown.Panel.Hide` | Easing | CubicEaseIn | 面板收起缓动 |
| `Av.Easing.Dropdown.SubMenu.Show` | Easing | CubicEaseOut | 子菜单展开缓动 |

### 5.6 过渡动画令牌（Av.Transition.Dropdown.*）

> 定义于组件私有资源 `Dropdown.Resources.axaml`（`ThemeDictionaries` 之外），**不入 toml**（与 `Av.Tooltip` 的 `Av.Transition.Tooltip.*` 处理一致）；模板通过 `Transitions` 或 `TransitionBehavior` 引用。

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Transition.Dropdown.Panel.Opacity` | Transition | Opacity 150ms CubicEaseOut | 面板透明度过渡（展开用） |
| `Av.Transition.Dropdown.Panel.Scale` | Transition | Scale 0.95→1 150ms CubicEaseOut | 面板缩放过渡（展开用，以触发器侧为原点缩放） |

---

## 6. 模板结构

### 6.1 AvDropdown 模板

```
AvDropdown (TemplatedControl)
└── PART_Root (Border)                          ← 根容器（触发器区域，接收点击/悬停）
    └── PART_ContentPresenter (ContentPresenter) ← 触发器内容（Content）
└── PART_Popup (Popup)                          ← 弹出层
    │   Placement 由 DropdownPlacement 映射；IsLightDismissEnabled 绑定；
    │   HorizontalOffset/VerticalOffset 叠加；动画挂接在面板上
    └── PART_MenuPanel (Border)                 ← 菜单面板（Menu.Background/Border/Shadow/圆角）
        │   MinWidth / MaxHeight 绑定 Panel.Size.* 令牌
        └── PART_ScrollViewer (ScrollViewer)    ← 滚动容器（超出 MaxHeight 滚动）
            └── PART_ItemsControl (ItemsControl) ← 根菜单项列表
                    ItemsSource="{TemplateBinding ItemsSource}"
                    ItemTemplate="{TemplateBinding ItemTemplate}"
```

> 打开/收起动画：`PART_MenuPanel` 挂 `RenderTransform`（Scale）+ `Opacity`，由 `:open` / `:closed` 伪类选择器 + `Av.Duration.Dropdown.Panel.*` / `Av.Transition.Dropdown.Panel.*` 驱动（ReducedMotion 时禁用）。

### 6.2 AvMenuItem 模板

```
AvMenuItem (TemplatedControl)
└── PART_Root (Border)                          ← 项容器（圆角/背景：默认、:pointerover、:highlighted、:checked、:disabled）
    └── Grid ColumnDefinitions="Auto,Auto,*,Auto,Auto"
        ├── PART_CheckIcon (Path)               ← 勾选标记（:checked 时可见，Item.Checked 色）
        ├── PART_IconPresenter (ContentPresenter) ← 图标（Icon，IconSize 槽位）
        ├── PART_HeaderPresenter (ContentPresenter) ← 标题（Header / HeaderTemplate）
        ├── PART_GestureText (TextBlock)        ← 快捷键文本（InputGestureText，右对齐）
        └── PART_Arrow (Path)                   ← 子菜单箭头（:submenu 时可见，SubMenu.Icon 色）
└── PART_SubMenuHost (Popup)                    ← 子菜单弹出层宿主（:submenu 时挂载 AvSubMenu）
```

### 6.3 AvSubMenu 模板

```
AvSubMenu (HeaderedItemsControl)
└── PART_Root (Border)                          ← 子菜单标题行（悬停/高亮背景；嵌入模式下视觉透明，仅作定位锚点）
    └── PART_HeaderPresenter (ContentPresenter) ← 标题（Header）
    └── PART_Arrow (Path)                       ← 展开箭头
└── PART_Popup (Popup)                          ← 子菜单弹出层（Placement=Right，自动翻转）
    └── PART_MenuPanel (Border)                 ← 子面板（同菜单面板外观）
        └── PART_ScrollViewer (ScrollViewer)
            └── PART_ItemsControl (ItemsControl) ← 递归子项列表（ItemsSource + ItemTemplate）
```

> **嵌入模式**：`AvSubMenu` 作为 `AvMenuItem` 的子菜单挂载时（`ParentItem` 非空，`IsEmbedded=true`，`:embedded` 伪类），
> 标题行（PART_Root）视觉透明（背景透明、内容隐藏）——父项标题已在根菜单呈现，再渲染标题行会出现重复的"二级标题"。
> 子面板弹出层（PART_Popup）锚定**父项 `AvMenuItem`**（跨一层 Popup 定位可靠）；锚定第二层 Popup 内容的元素会导致坐标错位（面板跑到窗口左上角）。
> 独立使用（`Header` + `ItemsSource` + `IsOpen`）时标题行正常显示，子面板以标题行为锚点（同层 Popup）。

### 6.4 AvMenuSeparator 模板

```
AvMenuSeparator (Control)
└── PART_Line (Border)                          ← 分隔线（Separator 色，1px 高，Separator.Margin）
```

### 6.5 PART 常量定义

```csharp
// AvDropdown
public static class DropdownParts
{
    public const string Root = "PART_Root";
    public const string ContentPresenter = "PART_ContentPresenter";
    public const string Popup = "PART_Popup";
    public const string MenuPanel = "PART_MenuPanel";
    public const string ScrollViewer = "PART_ScrollViewer";
    public const string ItemsControl = "PART_ItemsControl";
}

// AvMenuItem
public static class MenuItemParts
{
    public const string Root = "PART_Root";
    public const string CheckIcon = "PART_CheckIcon";
    public const string IconPresenter = "PART_IconPresenter";
    public const string HeaderPresenter = "PART_HeaderPresenter";
    public const string GestureText = "PART_GestureText";
    public const string Arrow = "PART_Arrow";
    public const string SubMenuHost = "PART_SubMenuHost";
}

// AvSubMenu
public static class SubMenuParts
{
    public const string Root = "PART_Root";
    public const string HeaderPresenter = "PART_HeaderPresenter";
    public const string Arrow = "PART_Arrow";
    public const string Popup = "PART_Popup";
    public const string MenuPanel = "PART_MenuPanel";
    public const string ScrollViewer = "PART_ScrollViewer";
    public const string ItemsControl = "PART_ItemsControl";
}

// AvMenuSeparator
public static class MenuSeparatorParts
{
    public const string Line = "PART_Line";
}
```

---

## 7. 伪类映射

> 全部使用**冒号前缀**，与 XAML 选择器语法一致。

### 7.1 AvDropdown 伪类

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:open` | `IsDropDownOpen == true` | 面板展开目标态（Opacity=1, Scale=1） |
| `:closed` | `IsDropDownOpen == false` | 面板收起态（Opacity=0, Scale=0.95） |
| `:trigger-click` | `Trigger == Click` | 触发区域按点击处理（光标/点击反馈） |
| `:trigger-hover` | `Trigger == Hover` | 触发区域按悬停处理 |
| `:placement-top` | `Placement ∈ Top/TopLeft/TopRight`（或翻转后实际朝向） | 面板从上方弹出 |
| `:placement-bottom` | `Placement ∈ Bottom/BottomLeft/BottomRight` | 面板从下方弹出（默认） |
| `:placement-left` | `Placement ∈ Left/LeftTop/LeftBottom` | 面板从左侧弹出 |
| `:placement-right` | `Placement ∈ Right/RightTop/RightBottom` | 面板从右侧弹出 |
| `:has-items` | `HasItems == true` | 有菜单项 |
| `:no-items` | `HasItems == false` | 无菜单项（面板仍可打开，展示空态） |
| `:disabled` | `IsEnabled == false`（继承） | 整体禁用，不响应触发 |

### 7.2 AvMenuItem 伪类

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:pointerover` | 鼠标悬停（Avalonia 内置） | `Item.Bg.Hover` 背景 + `Item.Foreground` |
| `:checked` | `IsChecked == true` | 显示勾选标记（`Item.Checked` 色） |
| `:unchecked` | `IsChecked == false` | 隐藏勾选标记（有勾选功能时保留槽位） |
| `:indeterminate` | `IsChecked == null` | 无勾选状态（等同 unchecked 呈现） |
| `:checkable` | `GroupName` 非空或 `IsChecked == true` | 勾选槽位占位（16px，见下） |
| `:has-icon` | `Icon` 非空 | 图标槽位占位（16px） |
| `:disabled` | `IsEnabled == false` 或 `Command.CanExecute == false` | `Item.*.Disabled` 全部半透明 |
| `:submenu` | `HasItems == true` | 显示右侧箭头 + 子菜单弹出层 |
| `:separator` | `IsSeparator == true` | 渲染为分隔线（忽略其他视觉） |
| `:highlighted` | `IsHighlighted == true` | `Item.Focus` 键盘导航高亮背景 |
| `:open` | 子菜单弹出层已展开 | 子菜单项背景保持高亮 |

> **槽位按需占位（§7.2）**：勾选槽位（16px）与图标槽位（16px）仅在有勾选功能（`:checkable`）或有图标（`:has-icon`）的项上占位，间距槽位（8px）随二者出现。无图标且无勾选功能的菜单（最常见的纯文本操作菜单），标题直接从内边距（12px）起始，与常见下拉样式一致；勾选菜单通过 `GroupName` 保证组内文本对齐稳定。

### 7.3 AvSubMenu 伪类

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:open` | `IsOpen == true` | 弹出层展开态 |
| `:closed` | `IsOpen == false` | 弹出层收起态 |
| `:highlighted` | `IsHighlighted == true` | 标题行键盘高亮 |
| `:embedded` | 作为 `AvMenuItem` 子菜单挂载（`IsEmbedded=true`） | 标题行视觉透明（仅定位锚点，见 §6.3） |

### 7.4 AvMenuSeparator 伪类

无自定义伪类（`IsEnabled=false`，不参与交互）。

### 7.5 伪类分组（实现约定）

```csharp
// 方位伪类（互斥分组，四选一）
private static readonly string[] PlacementClasses =
{
    ":placement-top", ":placement-bottom", ":placement-left", ":placement-right"
};

// 开合伪类（互斥分组）
private static readonly string[] OpenClasses = { ":open", ":closed" };

// 勾选伪类（互斥分组，三选一）
private static readonly string[] CheckedClasses = { ":checked", ":unchecked", ":indeterminate" };
```

---

## 8. 键盘交互

### 8.1 打开阶段（焦点在触发器 / AvDropdown 自身）

| 按键 | 行为 |
|------|------|
| `Enter` / `Space` | `Trigger=Click` 时切换 `IsDropDownOpen` |
| `↓` / `↑` | 打开面板并高亮第一个/最后一个可交互项 |
| `Alt+↓` / `Alt+↑` | 同 `↓` / `↑`（与 DatePicker 习惯对齐） |

### 8.2 菜单导航阶段（焦点在菜单面板内）

| 按键 | 行为 |
|------|------|
| `↑` / `↓` | 高亮在可交互项之间移动（**跳过**禁用项与分隔线；到达首/尾边界时停在边界，不循环） |
| `→` | 高亮项为子菜单（`:submenu`）→ 展开子菜单弹出层并将高亮移入其第一项；否则无操作 |
| `←` | 当前在子菜单内 → 收起子菜单并将高亮移回父项；当前在根菜单 → 无操作 |
| `Enter` / `Space` | 激活高亮项：执行 `Command`（带 `CommandParameter`）→ 触发 `Click` / `ItemClicked` → 按 `CloseOnSelect` 决定是否收起；子菜单项则等价 `→` 展开；可勾选项切换 `IsChecked` |
| `Esc` | 收起最内层子菜单；根菜单时按 `CloseOnEscape` 收起整个面板（并恢复焦点到触发器） |
| `Home` / `End` | 高亮跳到第一个 / 最后一个可交互项 |
| `Tab` / `Shift+Tab` | 收起面板，焦点移出菜单区域，进入正常 Tab 链（见 §9 焦点陷阱） |

### 8.3 行为细则

- **高亮可见性**：键盘导航时高亮项若超出可视区，`PART_ScrollViewer` 自动滚动使其可见（滚动偏移对齐高亮项）。
- **鼠标与键盘协同**：鼠标悬停即设置高亮（与键盘高亮同一状态，`:highlighted`），`Enter` 直接激活当前悬停项；鼠标移出后高亮保留在最后悬停项，直到键盘重新移动。
- **禁用项**：不可高亮、不可激活；`↑↓` 自动跳过。
- **可勾选项激活**：`Enter` / 点击切换 `IsChecked`（`null→true→false→true…`）；同 `GroupName` 的勾选项互斥（勾选一个取消同组其他）。
- **`CloseOnSelect=false`**：激活后面板保持展开，高亮留在该项（便于连续操作）。

---

## 9. 焦点链

### 9.1 打开

1. 用户激活触发器（点击 / 键盘 Enter / `↓`）。
2. `IsDropDownOpen=true`：面板展开动画启动；**焦点移入** `PART_ItemsControl`（`Focusable=true`），键盘打开时高亮首个可交互项，鼠标打开时高亮由悬停驱动。
3. 根菜单与子菜单为**同一焦点域**：`→` 展开子菜单时焦点随高亮移入子菜单 `PART_ItemsControl`。

### 9.2 关闭与恢复

1. `Esc` / 点击外部 / 选择后关闭（`CloseOnSelect`）→ 面板收起。
2. **焦点恢复到打开前的触发器**（`AvDropdown` 自身或 `Content` 内的原焦点元素）；子菜单关闭时焦点逐级回退到父项。

### 9.3 焦点陷阱（菜单打开期间）

- 菜单展开期间，**Tab 不进入菜单内部循环**（菜单为模态菜单导航，不参与 Tab 链）；`Tab` 直接收起面板并将焦点移出到下一个可聚焦元素（`Shift+Tab` 反向）。
- 菜单内部导航完全由方向键 + Enter/Esc 承担（§8.2），避免焦点在嵌套弹出层间游离。

---

## 10. 主题 token

### 10.1 dropdown.toml 完整目标文本

```toml
# Themes/tokens/dropdown.toml
# Dropdown scoped visual states（Av.Brush.Dropdown.*）
# 颜色由 GenericComponentBrushRule 按命名约定自动推导，无需手写 Rule

# ── 画刷（18 个 state；state 不含 Brush. 前缀） ──
[[tokens]]
name = "Dropdown"
scoped = true
states = [
  # Menu 容器 (4)
  "Menu.Background",
  "Menu.Border",
  "Menu.Foreground",
  "Menu.Shadow",
  # Item (10)
  "Item.Background",
  "Item.Background.Disabled",
  "Item.Bg.Hover",
  "Item.Bg.Pressed",
  "Item.Foreground",
  "Item.Foreground.Disabled",
  "Item.Icon",
  "Item.Icon.Disabled",
  "Item.Checked",
  "Item.Focus",
  # SubMenu (2)
  "SubMenu.Bg.Hover",
  "SubMenu.Icon",
  # Separator / GroupHeader (2)
  "Separator",
  "GroupHeader.Label"
]

# ── 尺寸（9 个 double） ──
[[tokens]]
name = "Double"
kind = "double"
values = [
  "Dropdown.Panel.Size.MinWidth=160",
  "Dropdown.Panel.Size.MaxHeight=360",
  "Dropdown.Panel.Offset=4",
  "Dropdown.Item.Size.Height=32",
  "Dropdown.Item.Size.IconSize=16",
  "Dropdown.Item.Size.Gap=8",
  "Dropdown.SubMenu.Size.ArrowSize=8",
  "Dropdown.FontSize=13",
  "Dropdown.GroupHeader.FontSize=12"
]

# ── 厚度（5 个 thickness） ──
[[tokens]]
name = "Thickness"
kind = "thickness"
values = [
  "Dropdown.Panel.Padding=4,4,4,4",
  "Dropdown.Border=1,1,1,1",
  "Dropdown.Item.Padding=12,0,12,0",
  "Dropdown.Separator.Margin=12,4,12,4",
  "Dropdown.GroupHeader.Margin=12,8,12,4"
]

# ── 圆角（2 个 radius） ──
[[tokens]]
name = "Corner"
kind = "radius"
values = [
  "Dropdown.Panel=6",
  "Dropdown.Item=4"
]

# ── 动画时长（4 个 duration） ──
[[tokens]]
name = "Duration"
kind = "duration"
values = [
  "Dropdown.Panel.Show=0:0:0.150",
  "Dropdown.Panel.Hide=0:0:0.100",
  "Dropdown.Item.Background=0:0:0.080",
  "Dropdown.SubMenu.Show=0:0:0.100"
]

# ── 动画缓动（3 个 easing） ──
[[tokens]]
name = "Easing"
kind = "easing"
values = [
  "Dropdown.Panel.Show=CubicEaseOut",
  "Dropdown.Panel.Hide=CubicEaseIn",
  "Dropdown.SubMenu.Show=CubicEaseOut"
]
```

### 10.2 接入步骤（Task E1.3 执行清单）

1. 在 `Themes/keys.toml` 顶部 include 区追加 `#include "tokens/dropdown.toml"`（插入位置：`tokens/drawer.toml` 之后、`tokens/progress.toml` 之前，保持字母序）。
2. 模板（`Dropdown.Base.axaml` / `MenuItem.Base.axaml` / `SubMenu.Base.axaml` / `MenuSeparator.Base.axaml`）中所有引用必须为 `DynamicResource Av.Brush.Dropdown.*` 等，与 §5 键名**逐字一致**（§3.6.4 检查项）。
3. `PART_MenuPanel` / `PART_ScrollViewer` 必须绑定 `MaxHeight = {DynamicResource Av.Double.Dropdown.Panel.Size.MaxHeight}`、`MinWidth = {DynamicResource Av.Double.Dropdown.Panel.Size.MinWidth}`（§3.6.5 强制项）。
4. Debug 构建启动后检查 `ThemeKeyAuditor` 输出：模板引用键与 toml 声明键闭环，无 `[缺失]` / `[未解析]`。
5. **不写** `DropdownRule.cs`、不注册 `SemanticMapper`、不维护静态语义 axaml（通用规则接管）。

---

## 11. 触发模式与 Placement

### 11.1 Click 模式（默认）

```
点击触发器 → IsDropDownOpen 取反（toggle）
面板展开（Scale+Opacity 动画）→ 焦点进入菜单
点击外部区域（IsLightDismissEnabled）→ 收起
点击菜单项 → 激活（命令/勾选/子菜单）→ 按 CloseOnSelect 收起
```

### 11.2 Hover 模式（TopMenu 场景）

```
指针进入触发器 → 启动 OpenDelay(200ms) 计时 → 到期展开
指针离开触发器与面板区域 → 启动 CloseDelay(300ms) 计时 → 到期收起
指针在触发器 ↔ 面板之间移动 → 重置/取消计时，保持展开
子菜单：指针悬停子菜单项 → OpenDelay 后展开；移出 → CloseDelay 后收起
```

- `OpenDelay = 200ms`、`CloseDelay = 300ms` 为**实现常量**（不入主题令牌，与 Tooltip 的延迟语义一致：延迟是交互时序而非视觉资源）。
- Hover 模式下点击菜单项同样激活并（按 `CloseOnSelect`）收起。

### 11.3 DropdownPlacement → Popup.Placement 映射

与 `AvTooltip.ToPlacementMode` 完全一致（Avalonia 12 的 `Popup.Placement`）：

| DropdownPlacement | PlacementMode | DropdownPlacement | PlacementMode |
|-------------------|---------------|-------------------|---------------|
| Top | `Top` | Bottom | `Bottom` |
| TopLeft | `TopEdgeAlignedLeft` | BottomLeft | `BottomEdgeAlignedLeft` |
| TopRight | `TopEdgeAlignedRight` | BottomRight | `BottomEdgeAlignedRight` |
| Left | `Left` | Right | `Right` |
| LeftTop | `LeftEdgeAlignedTop` | RightTop | `RightEdgeAlignedTop` |
| LeftBottom | `LeftEdgeAlignedBottom` | RightBottom | `RightEdgeAlignedBottom` |

### 11.4 自动翻转

首选方位空间不足时翻转到对侧（对齐保持不变），`ActualPlacement` 更新并驱动方位伪类：

| 首选 | 翻转目标 |
|------|----------|
| Top → | Bottom |
| Bottom → | Top |
| Left → | Right |
| Right → | Left |

例：`BottomLeft` → `TopLeft`。子菜单（默认 `Right`）在屏幕右侧边缘时翻转为 `Left`。翻转后叠加 `Dropdown.Panel.Offset` 与 `HorizontalOffset` / `VerticalOffset`。

---

## 12. 数据与呈现模型（IMenuItem + 递归 ItemsControl）

> 本节为 **Task E1.2** 的实现契约。

### 12.1 IMenuItem 接口

```csharp
namespace Av.Dropdown.Models;

/// <summary>
/// 菜单项数据契约。数据驱动模式下由 ViewModel 实现，或直接使用 <see cref="AvMenuItem"/> / <see cref="AvMenuSeparator"/>。
/// </summary>
public interface IMenuItem
{
    /// <summary>标题：string 直接显示；object 走 HeaderTemplate / ToString 兜底</summary>
    object? Header { get; }

    /// <summary>图标（可选）</summary>
    object? Icon { get; }

    /// <summary>激活时执行的命令；CanExecute=false 时该项禁用</summary>
    ICommand? Command { get; }

    /// <summary>命令参数</summary>
    object? CommandParameter { get; }

    /// <summary>是否可用（false 时不可高亮/激活，键盘导航跳过）</summary>
    bool IsEnabled { get; }

    /// <summary>是否为分隔线（true 时忽略其他呈现属性）</summary>
    bool IsSeparator { get; }

    /// <summary>选中态三态：null / false / true</summary>
    bool? IsChecked { get; }

    /// <summary>快捷键提示文本（仅展示）</summary>
    string? InputGestureText { get; }

    /// <summary>分组名：同组渲染分组头；同组可勾选项单选联动</summary>
    string? GroupName { get; }

    /// <summary>子菜单项（null/空 = 叶子项；非空 = 子菜单项）</summary>
    IEnumerable<IMenuItem>? Children { get; }
}
```

### 12.2 递归呈现规则

- `AvDropdown.ItemsSource` / `AvMenuItem.ItemsSource` / `AvSubMenu.ItemsSource` 的元素按如下优先级决定呈现：
  1. 元素为 `IMenuItem.IsSeparator == true` 或元素类型为 `AvMenuSeparator` → 分隔线模板（`AvMenuSeparator` 或 `:separator` 样式）。
  2. 元素为 `IMenuItem` → `AvMenuItem` 呈现（内置 `ItemTemplate`）。
  3. 其他对象 → 交给 `ItemTemplate`；未提供模板时 `ToString()` 兜底为纯文本项。
- **递归**：`AvMenuItem.ItemsSource` 非空 → 该项挂载 `AvSubMenu`（`PART_SubMenuHost` 弹出层内递归 `ItemsControl`），嵌套深度不限。
- **分组头**：`ItemsControl` 生成容器时按 `GroupName` 相邻分组自动插入分组头（使用 `GroupHeader.Label` 色 + `GroupHeader.FontSize`）；分组间自动插入分隔线（组间分隔线由呈现层在分组切换处生成，与显式 `IsSeparator` 等效）。
- **数据变更**：`ItemsSource` 为 `INotifyCollectionChanged` 时增量刷新；`IMenuItem` 实现类建议实现 `INotifyPropertyChanged`（`IsEnabled` / `IsChecked` / `Header` 变更即时反映）。
- **⚠️ Control 数据项不可跨控件共享**：`AvMenuItem` 实例是 `Control`，Avalonia 的 `ItemsControl` 直接以其自身作为容器（不另行包装）。因此**同一批 `AvMenuItem` 实例不能同时作为多个 `AvDropdown`（或同一 `AvDropdown` 的多个层级）的 `ItemsSource` 数据**——第二个控件打开时容器重挂会抛 `InvalidOperationException: The control ... already has a visual parent ...`（WPF 同款框架约束）。多个下拉共享同一份菜单数据时，应使用**非 Control 数据**（ViewModel 实现 `IMenuItem`，容器由默认模板新建，共享安全）；确需使用 `AvMenuItem` 实例，则每个控件提供独立实例。

### 12.3 激活管线（激活 = 点击 / Enter / Space）

```
激活项
  ├─ IsSeparator / 分组头 → 忽略（不可激活）
  ├─ 子菜单项（Children 非空）→ 展开子菜单（等价 → 键）
  └─ 叶子项 →
       1. IsChecked 可勾选（实现为三态勾选）→ 切换 IsChecked（同 GroupName 互斥）
       2. Command != null 且 CanExecute → Command.Execute(CommandParameter)
       3. 触发 Click（AvMenuItem）/ ItemClicked（AvDropdown，Bubble）
       4. CloseOnSelect == true → 逐级收起至根面板
```

---

## 13. 子菜单与展开/收起动画

### 13.1 展开/收起规则

| 场景 | 行为 |
|------|------|
| 悬停 / 高亮子菜单项 | `OpenDelay`(200ms) 后展开子菜单弹出层 |
| 高亮移出子菜单项（移到同层其他项） | 收起当前子菜单 |
| 进入子菜单内部（移动/导航到子面板） | 保持展开 |
| `←` / Esc | 收起子菜单 |
| 根面板收起 | 全部子菜单级联收起 |

同一时刻**每层最多一个子菜单展开**（展开新子菜单时自动收起同层旧子菜单）。

### 13.2 动画规格

| 对象 | 动画 | 时长 / 缓动 | 令牌 |
|------|------|-------------|------|
| 根面板展开 | Scale 0.95→1 + Opacity 0→1 | 150ms CubicEaseOut | `Av.Duration.Dropdown.Panel.Show` / `Av.Easing.Dropdown.Panel.Show` |
| 根面板收起 | Scale 1→0.95 + Opacity 1→0 | 100ms CubicEaseIn | `Av.Duration.Dropdown.Panel.Hide` / `Av.Easing.Dropdown.Panel.Hide` |
| 子菜单展开 | Scale 0.95→1 + Opacity 0→1 | 100ms CubicEaseOut | `Av.Duration.Dropdown.SubMenu.Show` / `Av.Easing.Dropdown.SubMenu.Show` |
| 项背景过渡 | Background 过渡 | 80ms | `Av.Duration.Dropdown.Item.Background` |

- 缩放原点：根面板以触发器侧边缘为原点（Placement=Bottom 时 `RenderTransformOrigin` 顶部居中），子菜单以父项侧边缘为原点——视觉上"从触发器/父项生长出来"。
- **ReducedMotion**：`ThemeManager.MotionScale == 0` 时全部动画禁用（`Opacity/Scale` 瞬时切换，收起后立即从视觉树卸载）。

---

## 14. 与 Avalonia 原生 Menu / ToolTip / Select 的差异

### 14.1 与 Avalonia 原生 `Menu` / `MenuItem` 对比

| 特性 | Avalonia Menu / MenuItem | AvDropdown / AvMenuItem |
|------|--------------------------|-------------------------|
| 使用方式 | 需挂在 `Menu` 控件树（菜单栏/上下文菜单） | `AvDropdown` 包裹任意触发器内容即用 |
| 触发器 | 菜单栏项 / 右键宿主 | `Content` 或附加属性（任意控件） |
| 定位 | 系统上下文菜单 / 固定栏位 | 12 方位 + 自动翻转（`DropdownPlacement`） |
| 数据驱动 | `ItemsSource` + 对象需适配 | `IMenuItem` 接口，ViewModel 直接实现 |
| 分组头 | 无原生支持 | `GroupName` 自动分组头 + 组间分隔线 |
| 勾选 | `IsChecked` | `IsChecked` 三态 + 同组单选联动 |
| 主题 | 系统样式，不可控 | 全 `Av.*` 令牌 + 命名约定自动推导，Light/Dark 热切换 |
| 动画 | 无 | Scale + Opacity，走 `Av.Duration.*` / `Av.Easing.*`，支持 ReducedMotion |
| 快捷键文本 | `InputGesture` | `InputGestureText`（仅展示，语义对齐 WPF） |

### 14.2 与 `AvTooltip` 对比（同弹层技术栈）

| 特性 | AvTooltip | AvDropdown |
|------|-----------|------------|
| 用途 | 悬浮提示（只读展示） | 菜单（可交互、可执行命令） |
| Placement | 12 方位，默认 Top | 12 方位（同一枚举结构），默认 Bottom |
| 触发 | Hover / Focus / Manual | Click / Hover |
| 交互 | 不可点选内容 | 项可激活、可勾选、可嵌套 |
| 焦点 | 不接收焦点 | 菜单面板接收焦点，方向键导航 |

### 14.3 与 `AvSelect` 对比（下拉面板模式）

| 特性 | AvSelect | AvDropdown |
|------|----------|------------|
| 语义 | 值选择器（单选/多选 + 筛选） | 动作菜单（命令/导航/勾选/嵌套） |
| 触发输入框 | 内嵌 TextBox（可筛选） | 任意触发器内容 |
| 面板内容 | 数据项列表（虚拟化） | 递归菜单（子菜单弹出层） |
| 选中语义 | `SelectedItem` 值绑定 | `IsChecked` / 命令执行，无选中值 |

> 两者均以 `PART_Popup`（`IsLightDismissEnabled`）+ 面板 `MaxHeight` + 键盘导航为共同骨架，实现时复用定位与动画经验；不共享内部实现（职责不同）。

---

## 15. 无障碍（Accessibility）

### 15.1 ARIA / AutomationProperties 语义

| 元素 | AutomationId | AutomationProperties.Role | 附加 |
|------|--------------|---------------------------|------|
| 根面板 `PART_MenuPanel` | `"AvDropdownPanel"` | `Menu` | — |
| 叶子项 | `"AvMenuItem"` | `MenuItem` | `HelpText = InputGestureText`（如 `"Ctrl+O"`） |
| 子菜单项 | `"AvSubMenuItem"` | `MenuItem` | `HasPopup=true`；展开时 `IsExpanded=true`，收起时 `false` |
| 勾选项 | — | `MenuItem` | `IsChecked` 反映 `IsChecked` 状态 |
| 分隔线 | `"AvMenuSeparator"` | `Separator` | — |
| 分组头 | — | `Group` | 标题文本为 `Header` |

### 15.2 键盘可达

- 全部功能可键盘完成：触发（Enter/Space/↓）、导航（↑↓←→/Home/End）、激活（Enter/Space）、关闭（Esc）、跳出（Tab）。
- 焦点管理见 §9：打开移入、关闭恢复、无焦点陷阱滞留。

### 15.3 对比度与高对比度

- 文字/背景对比度符合 WCAG AA（正文 4.5:1），由 `Av.Theme.Contrast.DefaultContrastAdjuster` 在推导时保证。
- 选中/禁用/高亮状态**不仅靠颜色区分**：选中辅以勾选图标（`Item.Checked`）、禁用辅以半透明 + 不可交互、键盘高亮辅以边框或图标差异（模板中 `:highlighted` 项同时保持文字色不变，仅背景变化 + 可由 `:focus-visible` 风格强化）。

### 15.4 ReducedMotion

`ThemeManager.MotionScale == 0` 时禁用 §13.2 全部动画（面板瞬时开合），交互时序不变。

---

## 16. 与 FormItem 集成契约

`AvDropdown` 可作为 FormItem 的输入控件（如"状态"下拉动作菜单 / 字段级操作菜单），契约如下：

```xml
<avfi:AvFormItem Label="操作">
  <avdd:AvDropdown Content="选择操作" ItemsSource="{Binding Actions}">
    <avdd:AvDropdown.Styles>
      <!-- 可继承 FormItem 校验错误时触发器描边（HasError 联动） -->
      <Style Selector="avdd|AvDropdown.error">
        <Setter Property="BorderBrush" Value="{DynamicResource Av.Brush.Dropdown.Menu.Border}"/>
      </Style>
    </avdd:AvDropdown.Styles>
  </avdd:AvDropdown>
</avfi:AvFormItem>
```

- **只读展示**：FormItem 展示态下设置 `IsEnabled=false` 即可禁用触发（菜单不可开）。
- **校验联动**：FormItem 的 `HasError` 通过触发器内容控件样式或模板绑定呈现（AvDropdown 本身不内置错误伪类——错误语义由触发器内容承担，保持组件职责单一）。
- **键盘可达**：`Tab` 进入触发器 → Enter/Space/↓ 打开菜单，满足表单全键盘操作。

---

## 17. 单元测试矩阵

> 建立 `Av.Dropdown.Tests` 项目（参照 `Av.Button.Tests`），以下用例全部为目标（≥12）。

### 17.1 属性与状态

| # | 测试用例 | 预期结果 |
|---|----------|----------|
| 1 | 属性默认值 | `IsDropDownOpen=false`、`Trigger=Click`、`Placement=Bottom`、`CloseOnSelect=true`、`CloseOnEscape=true`、`IsLightDismissEnabled=true` |
| 2 | `ItemsSource` 空 / null | `HasItems=false`，`:no-items` 伪类；打开后面板展示空态 |
| 3 | `Content` 设置/清空 | 触发器内容正确呈现；`Content=null` 时控件仍可代码开合 |

### 17.2 触发模式

| # | 测试用例 | 预期结果 |
|---|----------|----------|
| 4 | `Trigger=Click` 点击切换 | 点击触发器 → `IsDropDownOpen=true` 且 `DropDownOpened` 触发；再点 → 关闭且 `DropDownClosed` 触发 |
| 5 | `Trigger=Hover` 悬停/离开 | 悬停触发器 → OpenDelay 后展开；离开触发器+面板 → CloseDelay 后收起 |
| 6 | 点击外部关闭 | `IsLightDismissEnabled=true` 时点击外部区域收起；`false` 时保持展开 |

### 17.3 菜单项与命令

| # | 测试用例 | 预期结果 |
|---|----------|----------|
| 7 | 命令执行 | 激活项 → `Command.Execute(CommandParameter)` 被调用，参数正确 |
| 8 | `CanExecute=false` 禁用 | 该项 `:disabled`；`↑↓` 导航跳过；Enter/点击不执行 |
| 9 | 选中态三态 | `IsChecked=true/false/null` 分别驱动 `:checked` / `:unchecked` / `:indeterminate`；勾选图标可见性正确 |
| 10 | 分隔线 | `IsSeparator=true` 与 `AvMenuSeparator` 元素均渲染分隔线模板，不参与导航/激活 |
| 11 | 分组头 | 相邻 `GroupName` 项之间插入分组头；同组勾选项互斥 |

### 17.4 键盘与焦点

| # | 测试用例 | 预期结果 |
|---|----------|----------|
| 12 | `↑↓` 高亮移动 | 高亮在可交互项间移动，跳过禁用/分隔线；到达首尾停止 |
| 13 | `←→` 进出子菜单 | `→` 展开子菜单并高亮其首项；`←` 收起并回到父项 |
| 14 | `Enter` 激活 / `Esc` 关闭 | Enter 执行命令并（`CloseOnSelect=true`）收起；Esc 按 `CloseOnEscape` 关闭，焦点恢复触发器 |
| 15 | 焦点恢复 | 打开前焦点在触发器 → 关闭后焦点回到触发器 |

### 17.5 子菜单与事件

| # | 测试用例 | 预期结果 |
|---|----------|----------|
| 16 | 子菜单嵌套 | `ItemsSource` 非空项呈现 `:submenu` + 箭头；展开 `AvSubMenu`（`Opened`/`Closed` 事件）；深层嵌套（≥3 层）导航正确 |
| 17 | 事件冒泡 | 激活叶子项 → `ItemClicked` 沿树冒泡至 `AvDropdown`，`Item` 为对应 `IMenuItem` |

### 17.6 主题

| # | 测试用例 | 预期结果 |
|---|----------|----------|
| 18 | 主题令牌闭环 | toml 声明键与模板 `DynamicResource` 引用键一一对应（`ThemeKeyAuditor` 无 `[缺失]`/`[未解析]`）；面板 `MaxHeight`/`MinWidth` 绑定生效；Light/Dark 切换面板/项/勾选/分隔线颜色正确跟随 |
| 19 | ReducedMotion | `MotionScale==0` 时开合无动画（瞬时切换） |

---

## 18. Demo 区规划

> `Gallery/Views/DropdownDemo/DropdownDemoView.axaml + .axaml.cs + ViewModel.cs`，≥8 区，侧边栏入口「Dropdown 下拉菜单」。

| 区 | 标题 | 覆盖内容 |
|----|------|----------|
| 1 | 基础用法 | `Content` 触发器 + `ItemsSource` 简单文本菜单；点击切换；选择后关闭 |
| 2 | 触发模式 | `Trigger=Click` / `Trigger=Hover` 对比（Hover 区模拟 TopMenu 悬停展开） |
| 3 | Placement 方位 | 12 方位网格按钮，每按钮对应一个方位打开；含窗口边缘触发自动翻转演示 |
| 4 | 复杂菜单 | 图标 + `InputGestureText` 快捷键文本 + 禁用项 + `IsSeparator` 分隔线 + `GroupName` 分组头 |
| 5 | 子菜单嵌套 | 2~3 层子菜单（`Children` 递归），鼠标悬停与键盘 `←→` 进出 |
| 6 | 数据绑定模式 | ViewModel 实现 `IMenuItem` + `[RelayCommand]`；`CanExecute` 动态禁用；勾选/单选组（`GroupName` 互斥） |
| 7 | 自定义 ItemTemplate | 自定义项模板（如带颜色圆点/多行标题）；`ItemClicked` 事件订阅 |
| 8 | 附加属性模式 | 外部 `Button` + `AvDropdown.Menu` / `AvDropdown.IsOpen` 绑定 |
| 9 | 键盘导航 | 说明面板 + 实时演示：打开 → `↑↓` 移动 → `→` 进子菜单 → `Enter` 执行 → `Esc` 关闭；高亮滚动跟随 |
| 10 | 主题切换 | Light / Dark 切换，面板/悬停/勾选/分隔线/分组头颜色正确跟随；ReducedMotion 开关对比 |

---

## 19. 迁移指南

### 19.1 从 Avalonia 原生 `MenuItem` / 上下文菜单迁移

| 步骤 | 操作 |
|------|------|
| 1 | 添加命名空间 `xmlns:avdd="using:Av.Dropdown.Controls"` |
| 2 | 将 `MenuItem.Header` 改为 `avdd:AvMenuItem.Header`（或数据对象实现 `IMenuItem`） |
| 3 | 将 `MenuItem.Click` 改为 `Click` 事件或 `Command` + `CommandParameter` |
| 4 | 将 `MenuItem.Icon` / `InputGestureText` / `IsChecked` / `IsEnabled` 直接对应迁移 |
| 5 | 将右键 `ContextMenu` 替换为：触发器（如按钮）+ `AvDropdown`（`Placement` 选 `BottomRight`）或附加属性模式 |
| 6 | 删除 `Menu` 容器层级，改为 `AvDropdown` 包裹触发器 |

```xml
<!-- ❌ 迁移前（原生 ContextMenu） -->
<Button Content="右键菜单">
  <Button.ContextMenu>
    <ContextMenu>
      <MenuItem Header="复制" Command="{Binding CopyCommand}"/>
      <MenuItem Header="粘贴" IsEnabled="False"/>
    </ContextMenu>
  </Button.ContextMenu>
</Button>

<!-- ✅ 迁移后（AvDropdown） -->
<avdd:AvDropdown Content="操作" Placement="BottomRight">
  <avdd:AvDropdown.ItemsSource>
    <x:Array Type="avdd:AvMenuItem">
      <avdd:AvMenuItem Header="复制" Command="{Binding CopyCommand}"/>
      <avdd:AvMenuItem Header="粘贴" IsEnabled="False"/>
    </x:Array>
  </avdd:AvDropdown.ItemsSource>
</avdd:AvDropdown>
```

### 19.2 从 `AvTooltip` 迁移（弹层参数）

`Placement` 枚举值一一对应（`TooltipPlacement.Bottom` → `DropdownPlacement.Bottom`），可直接替换；`HorizontalOffset` / `VerticalOffset` 语义一致。

---

## 20. 常见问题

### Q1：如何让点击外部不关闭？

设置 `IsLightDismissEnabled="False"`，并配合 `CloseOnEscape="False"` 实现"常开"面板，由业务代码控制 `IsDropDownOpen`。

### Q2：为什么悬停高亮与面板背景色相同（hover 不生效）？

模板中悬停背景必须引用 **`Av.Brush.Dropdown.Item.Bg.Hover`**（而非 `Item.Background.Hover`）：命名约定下 `Background` 推导为面板同色，`Bg.Hover` 才推导出中性高亮色（见 §5.1 命名约定说明）。

### Q3：菜单项如何加勾选？

实现 `IMenuItem` 时 `IsChecked` 返回 `bool?`；或直接使用 `AvMenuItem` 设置 `IsChecked="True"`。同组互斥：给项设置相同 `GroupName`。

### Q4：子菜单无法展开？

检查 `ItemsSource`（`Children`）是否非空且元素可识别（`IMenuItem` 或 `ItemTemplate`）；`:submenu` 伪类未出现说明 `HasItems=false`。

### Q5：菜单项很多，面板会撑满屏幕吗？

不会。`PART_MenuPanel` 的 `MaxHeight` 绑定 `Av.Double.Dropdown.Panel.Size.MaxHeight`（默认 360），超出后 `PART_ScrollViewer` 滚动，键盘高亮自动滚动跟随（§3.6.5 强制项）。

### Q6：键盘导航时高亮丢失？

高亮与鼠标悬停共用 `:highlighted` 状态：鼠标移出后面板保留最后高亮项；若菜单被外部因素刷新（`ItemsSource` 变更），高亮重置到首项。若希望重置不打断连续操作，保持 `CloseOnSelect=false` 场景下 `ItemsSource` 稳定。

### Q7：能否在 Window 边缘弹出？

可以。`Placement` 空间不足自动翻转（§11.4），`ActualPlacement` 反映实际方位；配合 `HorizontalOffset` / `VerticalOffset` 微调。

### Q8：与 DataGrid 单元格操作菜单怎么配合？

触发器可用 DataGrid 行内按钮 + `AvDropdown.Menu` 附加属性模式；菜单打开期间滚动 DataGrid 会收起菜单（`Popup` 光栅定位跟随，超出视口自动关闭），避免位置错位——与 `AvTooltip` 滚动关闭行为一致。

### Q9：页面有滚动条时，滚轮滚动后面板位置？

Content 模式下组件监听父级 `ScrollViewer.ScrollChanged`，滚动时**强制重定位面板**（Avalonia 的 Popup 不自动跟随 ScrollViewer 内容平移，需手动刷新——Select 同款机制），面板始终紧贴触发器；打开的子菜单面板级联跟随。触发器滚出可视区域时面板自动关闭，避免面板悬空。

---

## 21. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.0 | 2026-08-12 | 初始文档（Task E1.1 设计稿）：4 控件 + IMenuItem 接口 + 2 枚举 + 6 路由事件 + 34 属性条目 + 43 令牌 + 21 PART + 23 伪类 + 19 测试用例 + 10 Demo 区 |
