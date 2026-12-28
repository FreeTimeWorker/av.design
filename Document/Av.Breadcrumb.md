# Av.Breadcrumb 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-08-12
> **状态**: 已完成（Task E5.1 · 文档先行）
> **相关任务**: `组件开发后续计划.md` § Phase E · 组件 E5 · Task E5.1（文档 + 控件 + 主题 + Demo 单 Task，本文件为文档部分，控件尚未实现，**本文档即需求**）
> **参考蓝本**: [Av.Drawer.md](./Av.Drawer.md) / [Av.Progress.md](./Av.Progress.md) / [主题系统-通用组件规则.md](./主题系统-通用组件规则.md)

---

## 目录

1. [概述](#1-概述)
2. [属性列表](#2-属性列表)
3. [枚举类型](#3-枚举类型)
4. [路由事件](#4-路由事件)
5. [数据模型与映射规则](#5-数据模型与映射规则)
6. [折叠逻辑（MaxVisible）](#6-折叠逻辑maxvisible)
7. [主题资源令牌](#7-主题资源令牌)
8. [模板结构](#8-模板结构)
9. [伪类映射](#9-伪类映射)
10. [主题 token（breadcrumb.toml 完整结构）](#10-主题-tokenbreadcrumbtoml-完整结构)
11. [键盘交互与焦点链](#11-键盘交互与焦点链)
12. [无障碍（Accessibility）](#12-无障碍accessibility)
13. [与 Ant Design Breadcrumb 对比](#13-与-ant-design-breadcrumb-对比)
14. [单元测试矩阵](#14-单元测试矩阵)
15. [Demo 区规划](#15-demo-区规划)
16. [已知限制与后续增强](#16-已知限制与后续增强)
17. [版本历史](#17-版本历史)

---

## 1. 概述

`Av.Breadcrumb` 程序集提供**面包屑导航**组件，包含 3 个类型：

- **`AvBreadcrumb`**：面包屑主控件，继承自 `ItemsControl`，命名空间 `Av.Breadcrumb.Controls`。接收 `ItemsSource` 数据源，自动渲染「项 + 分隔符」序列，支持中间项折叠（省略号）、点击导航与命令绑定。
- **`AvBreadcrumbItem`**：单项容器控件，继承自 `ContentControl`，命名空间 `Av.Breadcrumb.Controls`。由 `AvBreadcrumb` 自动生成，承载文本/图标/命令/当前页/禁用等状态，每个可点击项可独立获得焦点。
- **`BreadcrumbItem`**：内置数据模型类，命名空间 `Av.Breadcrumb.Models`。用户也可直接用 `string` 或任意对象 + 路径映射（`TextPath` / `CommandPath` 等，参照 `Av.CheckBoxGroup` 的 `LabelPath` 模式）。

组件通过 `DynamicResource` 引用 `Av.Brush.Breadcrumb.*` / `Av.Double.Breadcrumb.*` / `Av.Thickness.Breadcrumb.*` / `Av.Duration.Breadcrumb.*` / `Av.Easing.Breadcrumb.*` 主题令牌。画刷由**通用组件规则（GenericComponentBrushRule）按命名约定自动推导**（无需手写 BreadcrumbRule，见 [§7](#7-主题资源令牌)），支持 Light/Dark 动态切换。

> **本文档即需求**：Task E5.1 采用「文档先行」模式，控件、主题、Demo 均以本文档为唯一需求依据。文中所列属性、事件、PART、伪类、令牌为**设计目标**，实现时如有偏差须回改本文档。

### 核心能力

- **多源数据**：`string` / `BreadcrumbItem` / 任意对象（+ `TextPath`/`CommandPath` 等路径映射）
- **自定义分隔符**：`Separator` 默认 `"/"`，可改为任意内容或 `SeparatorTemplate` 自定义模板
- **中间折叠**：`MaxVisible > 0` 且项数超出时，中间项折叠为省略号 `…`
- **省略号展开**：MVP 点击省略号**展开全部**（`BreadcrumbCollapseBehavior.ExpandAll`，默认）
- **点击导航**：`ItemClicked` 路由事件 + 项级 `Command` 执行
- **最后一项保护**：`LastItemIsLink = false`（默认）时最后一项渲染为纯文本（当前页），不可点击
- **键盘可达**：每个可点击项 Tab 聚焦，Enter / Space 触发
- **主题动态切换**：所有画刷/尺寸/动画通过 `DynamicResource` 引用，无硬编码

### 视觉概览

```
默认 "/" 分隔符：                      MaxVisible=3 折叠（items=[首页,产品,分类,详情]）：
首页 / 产品 / 分类 / 详情              首页 / … / 详情
↑ 可点击项      ↑ 当前页(纯文本)        ↑ 省略号：点击展开全部
```

---

## 2. 属性列表

### 2.1 AvBreadcrumb 控件属性（StyledProperty）

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `ItemsSource` | `IEnumerable?`（继承 ItemsControl） | `null` | 面包屑数据源：`string` / `BreadcrumbItem` / 任意对象，见 [§5](#5-数据模型与映射规则) |
| `Separator` | `object?` | `"/"` | 项间分隔符内容。为 `string` 时直接显示文本；为对象时需配 `SeparatorTemplate` |
| `SeparatorTemplate` | `IDataTemplate?` | `null` | 分隔符内容模板。`null` 且 `Separator` 为 `string` 时按纯文本渲染 |
| `MaxVisible` | `int` | `0` | 最多可见项数。`0` = 不折叠；`< 3` 且触发折叠时按 3 钳制（折叠至少需要「首 + 省略号 + 尾」3 个槽位，见 [§6](#6-折叠逻辑maxvisible)） |
| `IsClickable` | `bool` | `true` | 全局开关：`false` 时所有项不可点击（纯展示），不接收焦点 |
| `LastItemIsLink` | `bool` | `false` | 最后一项是否可点击。`false`（遵循习惯）时最后一项视为当前页，即使有 `Command` 也不触发 |
| `TextPath` | `string?` | `null` | 对象数据源显示文本的反射路径（如 `"Name"`），不区分大小写 |
| `IconPath` | `string?` | `null` | 对象数据源图标的反射路径 |
| `CommandPath` | `string?` | `null` | 对象数据源命令的反射路径（属性类型 `ICommand`） |
| `CommandParameterPath` | `string?` | `null` | 对象数据源命令参数的反射路径 |
| `IsCurrentPath` | `string?` | `null` | 对象数据源「当前页」标记的反射路径（属性类型 `bool`） |
| `IsDisabledPath` | `string?` | `null` | 对象数据源「禁用」标记的反射路径（属性类型 `bool`） |
| `EllipsisText` | `string?` | `"…"` | 折叠省略号显示文本 |
| `CollapseBehavior` | `BreadcrumbCollapseBehavior` | `ExpandAll` | 折叠展开方式：`ExpandAll`（MVP，点击省略号展开全部）/ `Dropdown`（规划中，见 [§16](#16-已知限制与后续增强)） |

### 2.2 AvBreadcrumb 只读派生属性（DirectProperty）

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `IsExpanded` | `bool` | 折叠是否已展开。点击省略号后为 `true`（显示全部项）；`ItemsSource` / `MaxVisible` 变化时重置为 `false` |
| `HasMore` | `bool` | 数据源是否存在被折叠的项（= `MaxVisible > 0 && 可见数据项数 > MaxVisible`）。与 `IsExpanded` 无关，展开后仍为 `true` |

### 2.3 AvBreadcrumbItem 容器属性（StyledProperty）

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Text` | `string?` | `null` | 便捷文本属性。显示优先级：`Content`（继承，显式设置时优先）→ `Text` |
| `Icon` | `object?` | `null` | 图标内容（`Geometry` / 图标资源键 / 任意对象 + 模板）。`null` 时隐藏图标区 |
| `Command` | `ICommand?` | `null` | 点击时执行的命令。绑定失败静默（不抛异常，遵循 §2.4 约定） |
| `CommandParameter` | `object?` | `null` | 命令参数 |
| `IsCurrent` | `bool` | `false` | 当前页标记，渲染为 Active 色且不可点击（即使 `LastItemIsLink = true` 也优先遵循） |
| `IsDisabled` | `bool` | `false` | 禁用该项：不可点击、不可聚焦、`:disabled` 样式 |
| `IsLast` | `bool` | `false` | 是否为最后一项（**内部维护**，由 `AvBreadcrumb` 在容器准备阶段注入，一般无需手动设置）。为 `true` 时隐藏分隔符、按当前页规则处理点击 |
| `IsEllipsis` | `bool` | `false` | 是否为折叠省略号项（**内部维护**，`AvBreadcrumb` 生成省略号容器时置 `true`）。省略号项不渲染分隔符、可聚焦、点击触发 `EllipsisClicked` |

> 说明：`IsLast` / `IsEllipsis` 两个内部属性对用户透明，但保留公开以支持模板/测试断言。`AvBreadcrumb` 通过 `PrepareContainerForItemOverride` 注入 `Separator` / `SeparatorTemplate` / `IsLast` 等上下文。

---

## 3. 枚举类型

### 3.1 BreadcrumbCollapseBehavior

```csharp
namespace Av.Breadcrumb.Enums;

/// <summary>
/// 面包屑中间项折叠后的展开方式。
/// </summary>
public enum BreadcrumbCollapseBehavior
{
    /// <summary>
    /// 点击省略号后展开显示全部项（MVP 默认，无外部依赖）。
    /// </summary>
    ExpandAll,

    /// <summary>
    /// 点击省略号后弹出 Dropdown 列表展示被折叠项（可选增强，依赖 E1 Dropdown 组件，规划中）。
    /// </summary>
    Dropdown
}
```

> **方案决策说明**：折叠展开方式在「点击省略号展开全部」与「弹出 Dropdown 列表」二者中，MVP 定案为**展开全部**（`ExpandAll`）：
> 1. `Dropdown` 组件（E1）尚未实现，避免依赖未实现组件；
> 2. 展开全部实现简单、无弹层定位/焦点管理负担，且语义直观（查看全部路径）；
> 3. `Dropdown` 枚举值作为 API 预留，E1 完成后可无缝接入（届时仅影响省略号点击处理，不影响数据/主题/事件契约）。
>
> 当前版本将 `CollapseBehavior` 设为 `Dropdown` 时，行为与 `ExpandAll` 一致（不报错、不警告）。

---

## 4. 路由事件

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `ItemClicked` | Bubble | `BreadcrumbItemClickedEventArgs` | 可点击项被触发（鼠标点击 / Enter / Space）。**不触发场景**：最后一项（`LastItemIsLink=false` 或 `IsCurrent=true`）、`IsDisabled=true` 项、`IsClickable=false` |
| `EllipsisClicked` | Bubble | `RoutedEventArgs` | 点击折叠省略号。随后按 `CollapseBehavior` 处理（MVP：`IsExpanded = true`） |

### BreadcrumbItemClickedEventArgs 数据

```csharp
namespace Av.Breadcrumb.Events;

/// <summary>
/// 面包屑项点击事件参数。
/// </summary>
public sealed class BreadcrumbItemClickedEventArgs : RoutedEventArgs
{
    /// <summary>被点击的数据项（原始数据源对象，非容器控件）。</summary>
    public object? Item { get; init; }

    /// <summary>被点击项在数据源中的索引（展开后全量索引，非可见索引）。</summary>
    public int Index { get; init; }
}
```

> 事件触发顺序：先执行 `item.Command`（若可点击项存在命令），再冒泡 `ItemClicked`。`Command` 执行与事件通知解耦——订阅事件不影响命令执行。

---

## 5. 数据模型与映射规则

### 5.1 BreadcrumbItem 内置模型

```csharp
namespace Av.Breadcrumb.Models;

/// <summary>
/// AvBreadcrumb 内置数据模型。
/// <para>用户也可直接用 string，或自定义类型 + TextPath/IconPath/CommandPath/CommandParameterPath/IsCurrentPath/IsDisabledPath 路径映射替代。</para>
/// </summary>
public sealed class BreadcrumbItem
{
    /// <summary>显示文本。</summary>
    public string? Text { get; set; }

    /// <summary>图标内容（Geometry / 图标资源键 / 任意对象 + 模板）。</summary>
    public object? Icon { get; set; }

    /// <summary>点击时执行的命令。</summary>
    public ICommand? Command { get; set; }

    /// <summary>命令参数。</summary>
    public object? CommandParameter { get; set; }

    /// <summary>当前页标记（渲染 Active 色且不可点击）。</summary>
    public bool IsCurrent { get; set; }

    /// <summary>禁用该项。</summary>
    public bool IsDisabled { get; set; }
}
```

### 5.2 数据源类型解析优先级

`AvBreadcrumb` 将每个数据项解析为「文本 / 图标 / 命令 / 参数 / 当前页 / 禁用」六元组，解析优先级自上而下：

| 优先级 | 数据项类型 | 解析规则 |
|--------|-----------|----------|
| 1 | `BreadcrumbItem` | 直接读取属性（`Text` / `Icon` / `Command` / `CommandParameter` / `IsCurrent` / `IsDisabled`） |
| 2 | `string` | `Text = s`，其余元组均为默认值 |
| 3 | 其他对象 | 反射路径映射（见 5.3）；无路径或属性不存在时 `Text = item.ToString()`，其余为默认值 |

### 5.3 反射路径映射（TextPath / CommandPath 等）

参照 `Av.CheckBoxGroup.GetPathValue` 模式（`Av.CheckBox/Controls/AvCheckBoxGroup.cs`），逐项读取：

```csharp
private static object? GetPathValue(object obj, string? path)
{
    if (string.IsNullOrWhiteSpace(path)) return null;
    var prop = obj.GetType().GetProperty(
        path!,
        BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
    return prop?.GetValue(obj);
}
```

规则：

- 路径不区分大小写，仅支持公共实例属性（一层，不支持 `A.B` 嵌套）；
- `IsCurrentPath` / `IsDisabledPath` 读取结果为 `bool` 时生效，否则按 `false` 处理；
- `CommandPath` 读取结果为 `ICommand` 时生效，否则该项不可点击；
- 属性缺失/读取失败**静默**（不抛异常），回退默认值——与项目「绑定失败静默」约定一致。

### 5.4 可点击性判定（最终触发条件）

数据项可点击 ⇔ 同时满足：

1. `IsClickable == true`（全局开关）；
2. 该项 `IsDisabled == false`；
3. 该项非最后一项 —— 或 `LastItemIsLink == true` 且该项非 `IsCurrent`；
4. （可选）该项存在 `Command`：无命令的项仍可点击（仅冒泡 `ItemClicked`，用于导航回调场景）。

---

## 6. 折叠逻辑（MaxVisible）

### 6.1 折叠判定

| 条件 | 行为 |
|------|------|
| `MaxVisible <= 0` | 不折叠，全部项顺序渲染 |
| `MaxVisible > 0` 且可见项数 `<= MaxVisible` | 不折叠 |
| `MaxVisible > 0` 且可见项数 `> MaxVisible` | 折叠：首项恒显示，末尾 `MaxVisible - 2` 项显示，中间项折叠为省略号（总槽位 = 首项 + 省略号 + 尾项 = `MaxVisible`） |
| `MaxVisible < 3` 且触发折叠 | 按 `MaxVisible = 3` 钳制（折叠布局至少需要「首 + 省略号 + 尾」3 个槽位） |

> 注意：折叠判定的「可见项数」为**渲染项数**——若数据源中存在 `IsDisabled` 项，仍计入折叠判定（禁用不影响折叠计数，避免用户视角下位置跳动）。

### 6.2 折叠示例

`items = [A, B, C, D, E]`：

| MaxVisible | 渲染序列 | 说明 |
|------------|----------|------|
| 0 | `A / B / C / D / E` | 不折叠 |
| 4 | `A / … / D / E` | 首项 + 末尾 2 项 |
| 3 | `A / … / E` | 首项 + 末尾 1 项 |
| 2 | `A / … / E` | 钳制为 3 槽位 |

### 6.3 省略号项与展开

- 省略号在渲染序列中是一个**内部容器项**（`AvBreadcrumbItem`，`IsEllipsis = true`），内容为 `EllipsisText`（默认 `"…"`），样式由内部模板分支控制，**不受用户 `ItemTemplate` 影响**；
- 省略号项可聚焦，Enter / Space / 鼠标点击触发 `EllipsisClicked` 事件；
- MVP（`CollapseBehavior = ExpandAll`）：点击后 `IsExpanded = true`，渲染序列切换为**全量项**（省略号消失），此后保持展开，直到 `ItemsSource` 或 `MaxVisible` 变更时重置 `IsExpanded = false`；
- `HasMore` 与 `IsExpanded` 相互独立：展开后 `HasMore` 仍为 `true`（数据仍超限），`:collapsed` 移除而 `:has-more` 保留（见 [§9](#9-伪类映射)）；
- 省略号项**不参与** `ItemClicked`（仅 `EllipsisClicked`），不执行任何命令。

### 6.4 内部渲染序列维护

`AvBreadcrumb` 内部维护 `_renderedItems`（`ObservableCollection<object?>`）作为 `Items` 的呈现源：

- `ItemsSource` / `MaxVisible` / `CollapseBehavior` 变化 → 重建 `_renderedItems`（折叠或全量）；
- `IsExpanded` 翻转 → 重建 `_renderedItems`；
- 折叠时 `_renderedItems = [items[0], ellipsisMarker, items[count-(maxVisible-2)..count]]`，其中 `ellipsisMarker` 为内部 `BreadcrumbCollapsedItem` 标记实例（`Av.Breadcrumb.Models`，internal sealed，`ToString()` 返回 `EllipsisText`）；
- 容器生成统一走 `ItemContainerTheme`（`Style TargetType="avbr|AvBreadcrumbItem"`），省略号标记项的容器 `IsEllipsis = true`。

---

## 7. 主题资源令牌

### 7.1 画刷令牌（Av.Brush.Breadcrumb.*，6 个）

> 画刷由 **GenericComponentBrushRule** 按命名约定自动推导（无需 BreadcrumbRule、无需 SemanticMapper 注册、无需静态语义 axaml）。下表「Light / Dark」为按 [主题系统-通用组件规则.md](./主题系统-通用组件规则.md) §3.2 推导的**目标值**。

| 令牌键 | Light 默认 | Dark 默认 | 推导依据 | 用途 |
|--------|-----------|----------|----------|------|
| `Av.Brush.Breadcrumb.Item.Foreground` | `palette:Neutral:900` | `palette:Neutral:50` | 含 `Foreground` → 主要文字 | 普通项文字色 |
| `Av.Brush.Breadcrumb.Item.Foreground.Hover` | `palette:Neutral:900` | `palette:Neutral:50` | 含 `Foreground`（Hover 不偏移 Neutral 系） | 悬停项文字色（与基础同色，悬停反馈由 Opacity 过渡 + 下划线承担，见 7.5） |
| `Av.Brush.Breadcrumb.Item.Foreground.Active` | `palette:Primary:500` | `palette:Primary:400` | 含 `Active` → 主色 | 当前页（`IsCurrent` / 最后一项）文字色 |
| `Av.Brush.Breadcrumb.Item.Foreground.Disabled` | `palette:Neutral:600`（实色） | `palette:Neutral:200`（实色） | 含 `Disabled` → 实色中性灰（约 3.5:1，模板不再叠 Opacity） | 禁用项文字色 |
| `Av.Brush.Breadcrumb.Separator.TextFg` | `palette:Neutral:600` | `palette:Neutral:300` | 含 `TextFg` → 次要文字 | 分隔符颜色（比正文弱） |
| `Av.Brush.Breadcrumb.Item.Icon` | `palette:Neutral:300` | `palette:Neutral:600` | 含 `Icon` → 图标色 | 项图标颜色 |

> 命名注意：分隔符键用 `Separator.TextFg`（次要文字）而非 `Separator.Foreground`（会误推导为主要文字 900/50，视觉过重）；项图标键为 `Item.Icon`（段级不含 `On`/`Off`，避免误判状态色）。

### 7.2 尺寸令牌（Av.Double.Breadcrumb.*，3 个）

| 令牌键 | 默认值 | 说明 |
|--------|--------|------|
| `Av.Double.Breadcrumb.Item.Height` | 32 | 单项最小高度（含点击热区） |
| `Av.Double.Breadcrumb.Item.FontSize` | 14 | 项文本字号 |
| `Av.Double.Breadcrumb.Icon.Size` | 16 | 项图标尺寸（宽 = 高） |

### 7.3 厚度令牌（Av.Thickness.Breadcrumb.*，2 个）

| 令牌键 | 默认值 | 说明 |
|--------|--------|------|
| `Av.Thickness.Breadcrumb.Item.Padding` | `6,0,6,0` | 单项内边距（扩大点击热区） |
| `Av.Thickness.Breadcrumb.Separator.Margin` | `8,0,8,0` | 分隔符左右间距 |

### 7.4 动画令牌（Av.Duration.Breadcrumb.* / Av.Easing.Breadcrumb.*，2 个）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Duration.Breadcrumb.Color` | Duration | `0:0:0.150` | 悬停文字色 / 透明度过渡时长 |
| `Av.Easing.Breadcrumb.Color` | Easing | `CubicEaseOut` | 悬停过渡缓动 |

### 7.5 悬停反馈设计（与通用规则自洽）

因通用规则对 Neutral 系不施加 Hover 阶偏移，`Item.Foreground.Hover` 与基础色相同。悬停视觉反馈由以下**非画刷手段**承担：

1. `Opacity` 过渡（悬停时 0.75，时长走 `Av.Duration.Breadcrumb.Color`）；
2. `TextDecorations` 下划线（悬停时 `Underline`）；
3. （可选）悬停背景条：若产品需要，后续可补 `BreadcrumbRule` 具体规则覆盖（[通用规则 §5 特例](./主题系统-通用组件规则.md#5-特例处理)），本版本不引入。

> 该设计保证：零 Rule 开发、`ThemeKeyAuditor` 审计闭环（模板引用 = toml 声明 = 可解析映射）、无硬编码色值。

---

## 8. 模板结构

### 8.1 AvBreadcrumb 模板

```
AvBreadcrumb (ItemsControl)
└── PART_ItemsHost (ItemsPresenter)          ← 项容器；默认 ItemsPanel 为水平 StackPanel
                                                （Spacing 取 Item.Padding 派生；由主题注入）
```

模板极简：项序列（内容 + 分隔符）完全由 `AvBreadcrumbItem` 容器模板承担。

### 8.2 AvBreadcrumbItem 模板

```
AvBreadcrumbItem (ContentControl)
└── PART_Root (Border)                        ← 点击热区容器；Background=Transparent,
    │                                           Padding=Av.Thickness.Breadcrumb.Item.Padding,
    │                                           MinHeight=Av.Double.Breadcrumb.Item.Height
    ├── PART_Icon (ContentControl)            ← 图标区（文本字形 / 位图 / 自定义对象）；Content=Icon,
    │                                           Width/Height=Av.Double.Breadcrumb.Icon.Size,
    │                                           Foreground=Item.Icon,
    │                                           IsVisible = Icon != null 且 Icon 非 Geometry
    ├── PART_IconPath (Path)                  ← 几何图标区；Data=Icon（Geometry），Stretch=Uniform
    │                                           铺满图标槽，Fill=Item.Icon，
    │                                           IsVisible = Icon is Geometry
    ├── PART_ContentPresenter (ContentPresenter)  ← 标准内容承载；Content = Content ?? Text,
    │                                               Foreground=Item.Foreground,
    │                                               FontSize=Av.Double.Breadcrumb.Item.FontSize,
    │                                               VerticalAlignment=Center
    │                                               （States 按 :current/:disabled/:pointerover 覆盖）
    └── PART_Separator (ContentControl)       ← 分隔符；Content=Separator,
                                                ContentTemplate=SeparatorTemplate,
                                                Foreground=Separator.TextFg,
                                                Margin=Av.Thickness.Breadcrumb.Separator.Margin,
                                                IsVisible = !IsLast && !IsEllipsis
```

> 布局说明：分隔符渲染在**每个非末项容器尾部**（Ant Design 同款 per-item separator 方案），因此 `AvBreadcrumb` 无需在项之间插入额外元素；最后一项与省略号项不渲染分隔符。
> 图标分派：`Icon` 为 `Geometry` 时由代码写入 `PART_IconPath.Data`（几何经 Stretch 缩放居中于 16×16 槽），其余内容走 `PART_Icon` 的 ContentControl 承载——几何对象不落入文本回退槽（回退会渲染出不可预期的文本，2026-09-03 修复）。

### 8.3 PART 常量定义

```csharp
// AvBreadcrumb
public static class BreadcrumbParts
{
    public const string ItemsHost = "PART_ItemsHost";
}

// AvBreadcrumbItem
public static class BreadcrumbItemParts
{
    public const string Root = "PART_Root";
    public const string Icon = "PART_Icon";
    public const string IconPath = "PART_IconPath";
    public const string ContentPresenter = "PART_ContentPresenter";
    public const string Separator = "PART_Separator";
}
```

### 8.4 代码引用

- `AvBreadcrumb.OnApplyTemplate` 仅校验 `PART_ItemsHost` 存在（缺失则 Debug 警告）；
- `AvBreadcrumbItem.OnApplyTemplate` 查找 `PART_ContentPresenter` / `PART_Icon` / `PART_IconPath` / `PART_Separator`，按 `Text` / `Icon` / `IsLast` / `IsEllipsis` 设置初始可见性与内容（`Icon` 为 `Geometry` 时写 `PART_IconPath.Data`，否则写 `PART_Icon.Content`）；
- 其余视觉状态由 `Breadcrumb.States.axaml` 模板选择器（`/template/`）按伪类覆盖，代码不直接操作视觉元素。

### 8.5 主题文件分层（参照 §2.5）

| 文件 | 内容 |
|------|------|
| `Themes/Breadcrumb.Resources.axaml` | 本组件私有资源（省略号样式、图标默认模板等） |
| `Themes/Breadcrumb.Template.axaml` | 两个控件的 ControlTemplate |
| `Themes/Breadcrumb.States.axaml` | 伪类样式（`:collapsed` / `:has-more` / `:expanded` / `:behavior-*` / `:current` / `:pointerover` / `:disabled` / `:last` / `:ellipsis`） |
| `Themes/Breadcrumb.Base.axaml` | 整合入口（引用上述三文件 + 默认 `ItemContainerTheme` + 默认 `ItemTemplate`） |
| `Themes/Generic.axaml` | `avares://` 绝对 URI 引用 `Breadcrumb.Base.axaml` |

---

## 9. 伪类映射

### 9.1 AvBreadcrumb 伪类（代码维护）

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:has-more` | `MaxVisible > 0` 且数据项数 `> MaxVisible` | 数据存在折叠（供模板/样式感知，如显示"共 N 项"提示） |
| `:collapsed` | `HasMore && !IsExpanded` | 当前处于折叠显示状态（省略号可见） |
| `:expanded` | `IsExpanded == true` | 已展开全部 |
| `:behavior-expandall` | `CollapseBehavior == ExpandAll` | 省略号按钮风格（默认） |
| `:behavior-dropdown` | `CollapseBehavior == Dropdown` | 省略号按钮风格（预留，与 ExpandAll 视觉一致） |

> 伪类由 `UpdatePseudoClasses()` 维护，在 `MaxVisible` / `CollapseBehavior` / `IsExpanded` / 渲染项数变化时刷新。

### 9.2 AvBreadcrumbItem 伪类（代码维护 + 内置）

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:current` | `IsCurrent == true` | 文字色切 `Item.Foreground.Active`，FontWeight 增粗（SemiBold），无下划线 |
| `:pointerover` | 指针悬停（Avalonia 内置） | 仅对可点击项生效：**文本/图标区** `Opacity=0.75` + 文本下划线（2026-09-03 起收窄作用域，**分隔符不随项淡化**），过渡走 `Av.Duration.Breadcrumb.Color` |
| `:disabled` | `IsDisabled == true`（Avalonia 内置） | 文字色切 `Item.Foreground.Disabled`，光标 default |
| `:link` | 该项可点击（§5.4 判定） | 光标 hand；`:current` 优先于 `:link` |
| `:last` | `IsLast == true` | 隐藏 `PART_Separator` |
| `:ellipsis` | `IsEllipsis == true` | 省略号按钮样式（居中、可聚焦、`FocusRing` 可见） |

> 注意：`:pointerover` 即任务描述的「`:hover`」语义——遵循项目编码规则 §2.5 使用 Avalonia 标准 `:pointerover` 命名；全部伪类均带冒号前缀（项目约定）。

---

## 10. 主题 token（breadcrumb.toml 完整结构）

目标文件 `Themes/tokens/breadcrumb.toml`（并在 `Themes/keys.toml` 顶部按字母序追加 `#include "tokens/breadcrumb.toml"`，位于 `button.toml` 之前）：

```toml
# Breadcrumb scoped visual states
# (Av.Brush.Breadcrumb.* / Av.Double.Breadcrumb.* / Av.Thickness.Breadcrumb.* / Av.Duration.Breadcrumb.* / Av.Easing.Breadcrumb.*)
# 画刷由 GenericComponentBrushRule 按命名约定自动推导，无需 BreadcrumbRule

# ---- 画刷（6 个 state group） ----
[[tokens]]
name = "Breadcrumb"
scoped = true
states = [
  "Item.Foreground",
  "Item.Foreground.Hover",
  "Item.Foreground.Active",
  "Item.Foreground.Disabled",
  "Separator.TextFg",
  "Item.Icon"
]

# ---- 尺寸（3 个 double） ----
[[tokens]]
name = "Double"
kind = "double"
values = [
  "Breadcrumb.Item.Height=32",
  "Breadcrumb.Item.FontSize=14",
  "Breadcrumb.Icon.Size=16"
]

# ---- 厚度（2 个 thickness） ----
[[tokens]]
name = "Thickness"
kind = "thickness"
values = [
  "Breadcrumb.Item.Padding=6,0,6,0",
  "Breadcrumb.Separator.Margin=8,0,8,0"
]

# ---- 动画时长（1 个 duration） ----
[[tokens]]
name = "Duration"
kind = "duration"
values = [
  "Breadcrumb.Color=0:0:0.150"
]

# ---- 动画缓动（1 个 easing） ----
[[tokens]]
name = "Easing"
kind = "easing"
values = [
  "Breadcrumb.Color=CubicEaseOut"
]
```

**审计闭环要求**（§3.6 检查清单）：

- [ ] 模板中每个 `DynamicResource Av.*` 键与上表完全一致（键名/分组命名）；
- [ ] `keys.toml` 按字母序插入 include（`breadcrumb` 位于 `button` 之前）；
- [ ] 画刷键映射 Source 均可解析（Debug 启动 `ThemeKeyAuditor` 无 `[缺失]` / `[未解析]` 输出）；
- [ ] 模板无 `StaticResource`、无硬编码色值/时长/间距。

---

## 11. 键盘交互与焦点链

### 11.1 键盘交互

| 按键 | 行为 |
|------|------|
| `Tab` | 在**可点击项**（含省略号项）之间正向移动焦点；不可点击项（当前页 / 禁用项）跳过 |
| `Shift+Tab` | 反向移动 |
| `Enter` | 聚焦可点击项时：执行命令 + 冒泡 `ItemClicked`；聚焦省略号项时：触发 `EllipsisClicked` + 展开 |
| `Space` | 同 `Enter`（`AvBreadcrumbItem` 重写 `OnKeyDown` 处理，非依赖默认 Button 行为） |

> **鼠标点击触发（2026-09-03 修复）**：按下时项捕获指针；释放事件处理时 Avalonia 会把该项 `IsPointerOver` 复位为 `false`（直至下一次命中测试），若用 `IsPointerOver` 判命中则**正常点击永不触发**。现改为「释放点仍在项边界内」判定（按下后拖离项外释放 = 取消），语义等价且与捕获/命中测试解耦。

### 11.2 焦点可达性规则

| 项状态 | 可聚焦 |
|--------|--------|
| 可点击项（§5.4 判定通过） | ✅（`Focusable = true`） |
| 当前页（`IsCurrent` / 最后一项且 `LastItemIsLink=false`） | ❌ |
| 禁用项（`IsDisabled`） | ❌ |
| 省略号项 | ✅ |
| `IsClickable=false`（全局） | 全部 ❌ |

### 11.3 焦点链

- 组件不实现焦点陷阱（非弹层），焦点自然随 Tab 顺序流出；
- 点击省略号展开后，焦点保持在原省略号位置对应的第一个展开项（若焦点项因展开被移除，焦点落到容器 `PART_ItemsHost`）；
- 省略号项被移除时，代码将焦点归还给 `AvBreadcrumb` 自身（`Focus()`），避免焦点丢失。

---

## 12. 无障碍（Accessibility）

1. **语义角色**：`AvBreadcrumb` 设置 `AutomationProperties.AutomationId = "Breadcrumb"`；可点击项 `AutomationProperties.Role = "link"`，当前页项 `Role = "text"` + `AutomationProperties.ItemStatus = "current"`（屏幕阅读器播报"当前页"）；
2. **名称播报**：项名称 = 数据项文本（`Text` / `Content` 文本 / `ToString()`），图标不单独播报（`Icon` 区域 `AutomationProperties.IsAccessible = false`）；
3. **键盘可达**：可点击项全部 Tab 可达，Enter / Space 触发（见 [§11](#11-键盘交互与焦点链)）；
4. **状态不止颜色**：当前页通过「Active 色 + 加粗 + 非链接语义」三重区分；禁用项通过「淡化色 + 不可聚焦」区分，均不单靠颜色；
5. **对比度**：前景/背景对比度符合 WCAG AA（正文 4.5:1），由 `Av.Theme.Contrast.DefaultContrastAdjuster` 保证；
6. **省略号**：省略号项 `AutomationProperties.Name = "展开全部路径"`（可本地化），告知阅读器其行为。

---

## 13. 与 Ant Design Breadcrumb 对比

| 特性 | AvBreadcrumb | Ant Design Breadcrumb（React） |
|------|--------------|-------------------------------|
| 数据源 | `ItemsSource`：`string` / `BreadcrumbItem` / 对象 + 路径映射，声明式 | `items` 数组（React 元素 / 配置对象），命令式组装 |
| 分隔符 | `Separator`（默认 `"/"`）+ `SeparatorTemplate` 自定义模板 | `separator`（ReactNode），仅内容替换 |
| 折叠 | `MaxVisible`（0=不折叠）+ 点击省略号**展开全部**（MVP） | `maxCount` + 点击省略号**弹出 Dropdown 菜单**（列表式） |
| 最后一项 | `LastItemIsLink=false`（默认）渲染为当前页纯文本，双击保护 | 无 href 的 item 渲染为纯文本（同习惯，无独立开关） |
| 图标 | `BreadcrumbItem.Icon` / `IconPath` | `items[].icon`（ReactNode） |
| 点击回调 | `ItemClicked` 路由事件 + 项级 `Command`（MVVM 友好） | `items[].onClick`（回调函数，无事件冒泡机制） |
| 键盘/焦点 | 内置：可点击项 Tab 聚焦、Enter/Space 触发、焦点归还 | 无内置键盘导航（链接天然可聚焦，但无焦点管理） |
| 主题 | 动态令牌 + 通用规则自动推导，Light/Dark 热切换 | CSS token + `Breadcrumb` 组件级 token |
| 无障碍 | `Role=link`、`ItemStatus=current`、阅读器播报 | 依赖原生 `<a>` 语义 |

**AvBreadcrumb 相对优势**：MVVM 命令绑定、路由事件冒泡（容器可统一拦截）、反射路径映射（免写包装类）、键盘/无障碍内置、主题零 Rule 接入。
**Ant Design 相对优势**：`maxCount` 折叠默认弹出菜单更省空间（本组件规划为 `Dropdown` 增强）；`items` 配置式 API 在纯展示场景更简洁。

---

## 14. 单元测试矩阵

测试项目 `Av.Breadcrumb.Tests`（参照 `Av.Button.Tests`，xunit，net10.0）：

| # | 用例 | 预期 |
|---|------|------|
| 1 | 属性默认值 | `MaxVisible == 0`、`Separator == "/"`、`IsClickable == true`、`LastItemIsLink == false`、`EllipsisText == "…"`、`CollapseBehavior == ExpandAll` |
| 2 | `ItemsSource` 为 `string[]` | 每项文本 = 字符串，分隔符数量 = 项数 - 1 |
| 3 | `ItemsSource` 为 `BreadcrumbItem[]` | `Text` / `Command` / `CommandParameter` / `IsCurrent` / `IsDisabled` 逐一透传 |
| 4 | 对象数据源 + `TextPath` | `TextPath="Name"` 时文本 = 对象 `Name` 属性值（IgnoreCase 生效） |
| 5 | 分隔符自定义 | `Separator = ">"` 时渲染 `>` 文本 |
| 6 | `SeparatorTemplate` 自定义 | 设置模板后分隔符按模板渲染（内容为 `Separator` 对象） |
| 7 | `MaxVisible` 折叠 | `MaxVisible=3`、5 项 → 渲染 `[首, …省略号, 尾]`，`HasMore=true`、`:collapsed` 生效 |
| 8 | `MaxVisible=0` 不折叠 | 5 项全量渲染，`HasMore=false` |
| 9 | 点击省略号展开 | `EllipsisClicked` 触发，`IsExpanded=true`，渲染全量项，`:collapsed` 移除而 `:has-more` 保留 |
| 10 | 最后一项不可点击 | `LastItemIsLink=false` 时点击最后一项：不执行命令、不触发 `ItemClicked` |
| 11 | `LastItemIsLink=true` 最后一项可点 | 点击触发 `ItemClicked`（`Index == Count-1`）、执行命令 |
| 12 | 命令执行 | 点击可点击项 → `Command.Execute(CommandParameter)` 调用一次，`ItemClicked` 参数 `Item` / `Index` 正确 |
| 13 | `IsClickable=false` 全局禁用 | 所有项（含省略号）不可点击、不可聚焦、不触发任何事件 |
| 14 | `IsDisabled` 项 | 跳过焦点、不触发事件；`IsCurrent` 项即使有 `Command` 也不触发 |
| 15 | 主题令牌存在性 | `Av.Brush.Breadcrumb.Item.Foreground.Active` 等 6 画刷键在主题中可解析（对照 toml 声明，模拟 `ThemeKeyAuditor` 闭环） |
| 16 | Geometry 图标渲染 | `Icon` 为 `Geometry` 时模板 `PART_IconPath`（Path）呈现（`Data` = 原几何），`PART_Icon`（ContentControl）槽不承载几何内容 |
| 17 | 真实鼠标点击管线 | headless 真实 `MouseDown/Up` 驱动：点击省略号展开、点击链接先命令后 `ItemClicked`、点击当前页/禁用项不触发；悬停淡化不作用于分隔符与整项 |

---

## 15. Demo 区规划

Demo 文件：`Gallery/Views/BreadcrumbDemo/BreadcrumbDemoView.axaml + .axaml.cs + BreadcrumbDemoViewModel.cs`（CommunityToolkit.Mvvm），并注册路由 + 侧边栏入口。共 **7 区**：

| 区 | 标题 | 覆盖内容 |
|----|------|----------|
| 1 | 基础用法 | 默认 `/` 分隔符 + `string[]` 数据源；最后一项当前页样式 |
| 2 | 自定义分隔符 | `Separator=">"`、`Separator="/"`、`SeparatorTemplate`（图标箭头 + 间距演示） |
| 3 | 带图标 | `BreadcrumbItem.Icon`（首页/产品/分类图标） |
| 4 | 对象数据源 + 路径映射 | 自定义 record `BreadcrumbNode(Id, Name, IsDisabled)` + `TextPath`/`CommandPath`/`IsDisabledPath` |
| 5 | 折叠 | `MaxVisible` 3/4/0 对比；点击省略号展开全部；`:has-more`/`:collapsed`/`:expanded` 状态文案联动 |
| 6 | 点击导航 | `ItemClicked` 事件日志 + `Command` 绑定 + `LastItemIsLink` 开关 + `IsClickable` 开关 |
| 7 | 主题切换 | Light/Dark 热切换；当前页 Active 高亮、悬停下划线、禁用项淡化 |

---

## 16. 已知限制与后续增强

| 项 | 状态 | 说明 |
|----|------|------|
| `CollapseBehavior.Dropdown` | 规划中 | 依赖 E1 Dropdown 组件；E1 完成后接入「点击省略号弹出列表」，当前设值退化为 `ExpandAll` |
| 悬停色差 | 规划中 | 通用规则对 Neutral 不施加 Hover 偏移，当前悬停反馈为 Opacity + 下划线；如需色差补 `BreadcrumbRule` 覆盖（通用规则 §5 特例） |
| 路径映射嵌套 | 限制 | `TextPath` 等仅支持单层属性，不支持 `A.B` 嵌套；如需嵌套路径后续增强 |
| 折叠项 Dropdown 快捷键 | 规划中 | Dropdown 方案落地后补：省略号聚焦 + `Alt+↓` 打开列表 |
| 图标库 | 规划中 | Demo 图标暂用内联 Geometry，待 Task X1（Av.Icons）统一后迁移 |
| 分隔符响应式 | 规划中 | 窄屏自动隐藏中间项（当前需手动设 `MaxVisible`，后续可加 `AutoCollapse`） |

---

## 17. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.1 | 2026-09-03 | 用户反馈四修复（`AvBreadcrumbRegressionTests` 6 用例驱动）：① Geometry 图标走模板 `PART_IconPath`（Path）渲染，不再落入 ContentControl 文本回退槽；② 悬停 `Opacity=0.75` 收窄到文本/图标区，分隔符与整项不再随项淡化（States + Resources 过渡同步迁移）；③ 鼠标点击触发改为「释放点仍在项边界内」判定（`IsPointerOver` 在指针捕获后被框架复位导致点击永不触发）；④ 全项伪类/样式类仍遵循主题驱动（命名 PART + 令牌引用，无硬编码样式分支） |
| v1.0.0 | 2026-08-12 | 初始文档（Task E5.1 文档先行）：17 章，24 属性条目 / 1 枚举 / 2 路由事件 / 13 主题令牌 / 15 测试用例 / 7 Demo 区；定案折叠方案 = 点击省略号展开全部（MVP），Dropdown 为预留增强 |
