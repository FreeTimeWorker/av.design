# Av.Pagination 组件文档

> 状态：需求与实现契约（2026-09-12 起草，待实现落地后回填实测数据）
> 关联：`Av.DataGrid`（表格，无分页）、`Av.Select`（每页条数下拉复用）、`Av.Button`（按钮语言）
> 触发来源：组件库缺陷清单——"DataGrid 没有配套分页，集成到一起或者单独写都可以"（用户 2026-09-12）
> 设计取向：**独立分页组件**（不并入 DataGrid），理由见 §13.1

## 目录

1. [概述](#1-概述)
2. [属性列表](#2-属性列表)
3. [枚举类型](#3-枚举类型)
4. [派生规则与页号窗口算法](#4-派生规则与页号窗口算法)
5. [路由事件与命令](#5-路由事件与命令)
6. [主题资源令牌](#6-主题资源令牌)
7. [模板结构](#7-模板结构)
8. [伪类映射](#8-伪类映射)
9. [主题 token（pagination.toml 目标结构）](#9-主题-tokenpaginationtoml-目标结构)
10. [键盘交互与焦点链](#10-键盘交互与焦点链)
11. [无障碍（Accessibility）](#11-无障碍accessibility)
12. [与 DataGrid 集成：三种模式](#12-与-datagrid-集成三种模式)
13. [为什么是独立组件（而不是 DataGrid 内置）](#13-为什么是独立组件而不是-datagrid-内置)
14. [与 Ant Design / Element Plus 分页对比](#14-与-ant-design--element-plus-分页对比)
15. [单元测试矩阵](#15-单元测试矩阵)
16. [Demo 区规划](#16-demo-区规划)
17. [常见问题与已知限制](#17-常见问题与已知限制)
18. [版本历史](#18-版本历史)

---

## 1. 概述

`Av.Pagination` 是**纯展示型分页控件**：它只知道"总条数、每页条数、当前页"，不持有也不理解任何数据。数据怎么来（本地集合切片 / 服务端查询）由使用方决定。

组件库风格：`TemplatedControl` + 主题令牌 + 伪类驱动，无内嵌字体、无外部依赖，控件命名空间统一 `https://av.design/ui`。

### 核心能力

| 能力 | 说明 |
| --- | --- |
| 页号窗口 | 中间页号按钮数量上限 `MaxVisiblePages`（默认 7），超出用省略号折叠，首末页恒可见 |
| 上一页 / 下一页 | 图标按钮，边界自动禁用（`:first-page` / `:last-page`） |
| 每页条数切换 | 内置下拉（`Av.Select`），`PageSizeOptions` 可配，`ShowSizeChanger` 可关 |
| 总条数展示 | "共 N 条"，`ShowTotal` 可关 |
| 快速跳页 | 数字输入 + 跳转，`ShowQuickJumper` 默认关 |
| 三档尺寸 | `PaginationSize.SM/MD/LG`（`:size-sm` 等伪类联动令牌） |
| 双通道通知 | `PageChanged` 路由事件 + `PageChangedCommand` 命令，`Current` 双向绑定 |
| 禁用 | `IsDisabled` 整体禁用（含全部内部按钮） |

### 视觉概览

```
┌──────────────────────────────────────────────────────────────────────────┐
│  共 128 条        每页 [10 ▾] 条     ‹  1  2  …  6  7  ›      跳至 [3] 页 │
│  └─ ShowTotal ─┘   └─ ShowSizeChanger ┘  └──── 页号窗口 ────┘  └─ QuickJumper ┘
└──────────────────────────────────────────────────────────────────────────┘
```

- 当前页：浅主色底 + 主色文字（与 NavMenu/TopMenu 的"轻选中"语言一致，非实色块）。
- 悬停：中性浅灰底（与 NavMenu/TopMenu/Dropdown/Tree 同一交互语言）。
- 省略号：不可点击的纯文本 `…`。

### 与计划文档的差异说明

- `Development-Roadmap.md` 只写了"分页集成"一句，未定形态；本文档定案为独立组件 + 三种集成模式（§12）。
- 简易模式（`IsSimple`：只显示"‹ 3/12 ›"）判定为 v2 候选，v1 不做（§17 已知限制）——移动端窄容器形态留待移动化阶段与壳布局一起定。

---

## 2. 属性列表

### 2.1 AvPagination 控件属性（StyledProperty）

| 属性 | 类型 | 默认 | 说明 |
| --- | --- | --- | --- |
| `TotalCount` | `int` | `0` | 总条数。负值按 0 处理。`PageCount = Ceiling(TotalCount / PageSize)` |
| `PageSize` | `int` | `10` | 每页条数。`<= 0` 时按 `1` 处理（不抛异常，避免 XAML 设计期炸） |
| `PageIndex` | `int` | `1` | **当前页（1 基，双向绑定）**。写入时钳制到 `[1, max(PageCount,1)]`；`TotalCount=0` 时恒为 1 |
| `MaxVisiblePages` | `int` | `7` | 页号窗口内按钮数量上限（含首末页与省略号槽位）。`< 5` 时按 5 处理 |
| `PageSizeOptions` | `IList<int>` | `[10,20,50,100]` | 每页条数候选（下拉数据源）；实例级独立列表（避免静态共享串扰） |
| `ShowTotal` | `bool` | `true` | 显示"共 N 条" |
| `ShowSizeChanger` | `bool` | `true` | 显示每页条数切换下拉 |
| `ShowQuickJumper` | `bool` | `false` | 显示"跳至 N 页"输入 |
| `IsDisabled` | `bool` | `false` | 整体禁用（内部按钮全部不可点，伪类 `:disabled`） |
| `Size` | `PaginationSize` | `MD` | 尺寸档（`:size-sm/:size-md/:size-lg`） |
| `PageChangedCommand` | `ICommand?` | `null` | 命令通道，参数 = `PaginationChangedEventArgs` |

### 2.2 AvPagination 只读派生属性（DirectProperty）

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| `PageCount` | `int` | 总页数（`TotalCount=0` → 0；否则 `Ceiling(Total/Size)`） |
| `HasPrevPage` | `bool` | `PageIndex > 1` |
| `HasNextPage` | `bool` | `PageIndex < PageCount` |
| `VisiblePages` | `IReadOnlyList<PaginationEntry>` | 当前页号窗口（见 §4.2），供模板 `ItemsControl` 生成；条目含 `Kind`（Page/Ellipsis）与 `PageIndex` |

### 2.3 使用示例

```xml
<!-- 服务端查询：翻页 → ViewModel 重新拉数据 -->
<av:AvPagination TotalCount="{Binding TotalCount}"
                 PageIndex="{Binding PageIndex, Mode=TwoWay}"
                 PageSize="{Binding PageSize, Mode=TwoWay}"
                 ShowQuickJumper="True"
                 PageChangedCommand="{Binding ReloadCommand}"/>
```

```csharp
// ViewModel（CommunityToolkit.Mvvm）
[ObservableProperty] private int _totalCount;
[ObservableProperty] private int _pageIndex = 1;
[ObservableProperty] private int _pageSize = 20;

[RelayCommand]
private async Task ReloadAsync(PaginationChangedEventArgs e)
{
    // e.Reason: Page / Prev / Next / Jump / PageSize
    Rows = await _api.QueryAsync(e.NewPageIndex, e.NewPageSize);
}
```

---

## 3. 枚举类型

### 3.1 PaginationSize

| 值 | 说明 | 尺寸令牌前缀 |
| --- | --- | --- |
| `SM` | 紧凑（工具栏/嵌入式） | `Av.Double.Pagination.*SM` |
| `MD` | 默认 | `Av.Double.Pagination.*` |
| `LG` | 宽松（触屏/移动） | `Av.Double.Pagination.*LG` |

### 3.2 PaginationChangeReason

| 值 | 触发 |
| --- | --- |
| `Page` | 点击页号 |
| `Prev` | 点击上一页 |
| `Next` | 点击下一页 |
| `Jump` | 快速跳页输入提交 |
| `PageSize` | 切换每页条数（可能同时改变 `PageIndex`） |

### 3.3 PaginationEntryKind

| 值 | 说明 |
| --- | --- |
| `Page` | 可点击页号（`PageIndex` = 页码） |
| `Ellipsis` | 省略号（不可点） |

---

## 4. 派生规则与页号窗口算法

### 4.1 输入与钳制

| 输入 | 规则 |
| --- | --- |
| `TotalCount < 0` | 按 `0` |
| `PageSize <= 0` | 按 `1` |
| `MaxVisiblePages < 5` | 按 `5`（否则窗口放不下"首 + 省略 + 当前 + 省略 + 末"） |
| `PageIndex` 写入越界 | 钳制到 `[1, max(PageCount, 1)]`；`PageCount=0` → `PageIndex=1` |
| `TotalCount`/`PageSize` 变化导致 `PageIndex` 越界 | 自动回钳（不静默停在不存在的页）；钳制**不**触发 `PageChanged`（避免"改数据 → 事件 → 再查询"回环） |
| `PageSize` 变化且 `PageIndex` 仍合法 | 保持 `PageIndex` 不变（不做 Ant 的"按位置重算"，语义更可预期） |

### 4.2 页号窗口（伪代码，实现按此写）

```
window = []                          // 结果条目列表
total   = PageCount
max     = MaxVisiblePages            // >= 5
if total <= max:
    window = [1..total]              // 全展示，无省略
else:
    // 需要省略：窗口 = 首 + 省略? + [start..end] + 省略? + 末
    inner   = max - 4                // 去掉首、末、两个省略槽位后中间可展示的数量
    start   = clamp(PageIndex - inner / 2, 2, total - inner - 1)
    end     = start + inner - 1
    window.add(1)
    if start > 2: window.add(Ellipsis)
    window.add([start..end])
    if end < total - 1: window.add(Ellipsis)
    window.add(total)
```

约束（测试断言用）：

1. 首末页**恒在**窗口内。
2. 当前页**恒在**窗口内。
3. 窗口条目数 `<= MaxVisiblePages`。
4. 省略号**不重复**（`1 2 … … 9` 这类不出现）。
5. `total <= max` 时不产生省略号。

示例（`MaxVisiblePages=7` → 中间窗口 inner = 7-4 = **3** 页）：

| PageCount | PageIndex | window | 条目数 |
| --- | --- | --- | --- |
| 5 | 3 | `1 2 3 4 5` | 5 |
| 20 | 1 | `1 2 3 4 … 20` | 6 |
| 20 | 10 | `1 … 9 10 11 … 20` | 7 |
| 20 | 20 | `1 … 17 18 19 20` | 6 |
| 1 | 1 | `1` | 1 |
| 0 | 1 | `（空）` | 0 |

> 实测断言见 `Av.Pagination.Tests/AvPaginationTests.cs`（`Window_Uses_Ellipsis_Beyond_Max` /
> `Window_Always_Contains_First_Last_And_Current`：1..20 页逐页校验首/末/当前恒在、条目数 ≤ 上限、省略号不连续）。

---

## 5. 路由事件与命令

### 5.1 PageChanged（RoutedEvent）

```csharp
public event EventHandler<PaginationChangedEventArgs>? PageChanged;   // 便捷事件
public static readonly RoutedEvent<PaginationChangedEventArgs> PageChangedEvent;
```

触发时机：**只在实际变化时**触发（`PageIndex` 或 `PageSize` 真正改变）。初始化/属性回钳到原值/绑定回写相同值不触发；
外部程序化写入若造成真实变化同样触发（Reason 取默认 `Page` / `PageSize`）——因此"VM 赋值 → 事件 → 再查询 →
回写同值"链路会自然收敛，不会成环。
**例外**：`TotalCount` 变化导致的页码回钳、`MaxVisiblePages` 变化不触发（见 §4.1）。

### 5.2 PaginationChangedEventArgs 数据

| 字段 | 类型 | 说明 |
| --- | --- | --- |
| `OldPageIndex` | `int` | 变化前页码 |
| `NewPageIndex` | `int` | 变化后页码 |
| `OldPageSize` | `int` | 变化前每页条数 |
| `NewPageSize` | `int` | 变化后每页条数 |
| `Reason` | `PaginationChangeReason` | 触发来源（§3.2） |

### 5.3 PageChangedCommand

`ICommand`，参数为同一个 `PaginationChangedEventArgs`（与 `ItemsControl` 系命令参数惯例一致）。事件与命令**同时**可用，互不排斥。

---

## 6. 主题资源令牌

沿用导航类组件的"轻选中 + 中性灰交互"语言。

### 6.1 画刷令牌（`Av.Brush.Pagination.*`，19 个）

| 令牌 | 用途 | 亮色 | 暗色 |
| --- | --- | --- | --- |
| `Item.Background` | 页号按钮底 | `#FFFFFF` | `Neutral:800` |
| `Item.Foreground` | 页号文字 | `Neutral:900` | `Neutral:50` |
| `Item.Border` | 页号描边 | `Neutral:300` | `Neutral:600` |
| `Item.Background.Hover` | 悬停底（中性灰） | `Neutral:200` | `Neutral:700` |
| `Item.Background.Pressed` | 按下底 | `Neutral:300` | `Neutral:600` |
| `Item.Background.Active` | 当前页底（浅主色） | `Primary:100` | `Primary:800` |
| `Item.Background.Active.Hover` | 当前页悬停底 | `Primary:200` | `Primary:700` |
| `Item.Foreground.Active` | 当前页文字 | `Primary:600` | `Primary:200` |
| `Item.Border.Active` | 当前页描边 | `Primary:300` | `Primary:700` |
| `Item.Icon` | 上/下页图标 | `Neutral:500` | `Neutral:400` |
| `Item.Icon.Hover` | 上/下页图标悬停 | `Neutral:700` | `Neutral:100` |
| `Total.Foreground` | "共 N 条"文字 | `Neutral:600` | `Neutral:300` |
| `Ellipsis.Foreground` | 省略号 | `Neutral:400` | `Neutral:500` |
| `SizeChanger.Label` | "每页"标签 | `Neutral:600` | `Neutral:300` |
| `QuickJumper.Label` | "跳至/页"标签 | `Neutral:600` | `Neutral:300` |
| `Focus` | 焦点环 | `Primary:500`（50% 透明） | `Primary:400`（50%） |
| `Disabled.Foreground` | 禁用文字 | `Neutral:600` | `Neutral:200` |
| `Disabled.Background` | 禁用底 | `Neutral:100` | `Neutral:800` |
| `Disabled.Border` | 禁用描边 | `Neutral:200` | `Neutral:700` |

> 命名约定注意：`Item.Background.Active` 命中通用规则的 `Active` 分支会推导成实色 `Primary:500`（过重），
> `Item.Background.Hover` 命中 `Background` 分支推导成纸面白（悬停无变化）——因此**必须**有 `PaginationRule`
> 显式接管（§9.3），与 NavMenu/TopMenu 同理（通用推导只覆盖"从零推导也合理"的场景）。

### 6.2 尺寸令牌（`Av.Double.Pagination.*`，13 个）

| 令牌 | 默认 | 用途 |
| --- | --- | --- |
| `Item.Size` | `32` | 页号按钮**高度**（MD）；上/下页按钮宽高 |
| `Item.SizeSM` | `24` | 尺寸档 SM（高度 + 最小宽） |
| `Item.SizeLG` | `40` | 尺寸档 LG（高度 + 最小宽） |
| `Item.MinWidth` | `32` | 页号按钮**最小宽**（多位数页号可自然撑宽，故按钮用 MinWidth 而非 Width） |
| `Item.FontSize` | `14` | 页号字号（MD） |
| `Item.FontSizeSM` | `12` | 页号字号（SM） |
| `Item.FontSizeLG` | `16` | 页号字号（LG） |
| `Item.IconSize` | `12` | 上/下页图标尺寸 |
| `Item.IconStroke` | `2` | 上/下页图标描边厚 |
| `Item.Spacing` | `8` | 元素间距（按钮之间 / 段之间） |
| `QuickJumper.Width` | `48` | 跳页输入框宽 |
| `SizeChanger.Width` | `88` | 每页条数下拉宽 |
| `Focus.RingThickness` | `1` | 焦点环描边厚 |

### 6.3 圆角与动效

| 令牌 | 值 | 来源 |
| --- | --- | --- |
| 页号按钮圆角 | `Av.Corner.MD`（4） | 基础圆角标尺（与 Button 一致） |
| 悬停/选中过渡时长 | `Av.Duration.Button.Hover`（100ms） | 复用按钮交互时长，避免新增动效令牌 |

---

## 7. 模板结构

```
AvPagination（TemplatedControl）
└─ StackPanel#PART_Root            Orientation=Horizontal, Spacing=Item.Spacing（对齐跟随控件 HorizontalAlignment）
   ├─ TextBlock#PART_Total         共 N 条（ShowTotal）
   ├─ StackPanel#PART_SizeChanger  "每页" + Av.Select#PART_PageSizeBox + "条"（ShowSizeChanger）
   ├─ Button#PART_Prev             ‹ 上一页（HasPrevPage=false 或 IsDisabled 时禁用）
   ├─ StackPanel#PART_Pages        页号 / 省略号宿主（**代码生成**，见下）
   ├─ Button#PART_Next             › 下一页
   └─ StackPanel#PART_QuickJumper  "跳至" + AvTextBox#PART_JumpBox + "页"（ShowQuickJumper）
```

### 7.4 PART 常量定义（`PaginationParts.cs`）

```csharp
public static class PaginationParts
{
    public const string Root = "PART_Root";
    public const string Total = "PART_Total";
    public const string SizeChanger = "PART_SizeChanger";
    public const string PageSizeBox = "PART_PageSizeBox";
    public const string Prev = "PART_Prev";
    public const string Next = "PART_Next";
    public const string Pages = "PART_Pages";
    public const string QuickJumper = "PART_QuickJumper";
    public const string JumpBox = "PART_JumpBox";
}
```

### 7.5 页号生成与点击（实现要点）

- 页号/省略号**不为每个页号建 PART**，也不走 `ItemsControl` 模板：`RebuildPages()` 按 `VisiblePages`
  在 `PART_Pages` 内**池化复用**控件（页号 = `Button.pagination-item` + `Tag=页码`；
  省略号 = `TextBlock.pagination-ellipsis`），翻页只改内容与 `.active` 类、不重建控件树
  （复用断言：`Page_Window_Repaints_After_Paging`）。
- 点击走**宿主委托**：`PART_Pages.AddHandler(Button.ClickEvent, handler, RoutingStrategies.Bubble)`
  一处订阅，从 `e.Source.Tag` 取页码；模板重应用时在 `DetachParts()` 统一摘除（避免重复订阅/悬空订阅）。
- 每页条数下拉：`PART_PageSizeBox.SelectedItem` 由 `UpdateSizeChangerSelection()` 同步
  （`_suspendSizeChanger` 防回环）；用户选择走 `Av.Select.SelectionChanged` → 写 `PageSize`。
  `Av.Select` 的 `SelectionChanged` 只在其内部选择入口（`SelectSingleItem` / 行点击）触发，
  外部直接写 `SelectedItem` 不触发，因此同步写入不会自激（**Av.Pagination 依赖 Av.Select / Av.TextBox 两个项目**）。

---

## 8. 伪类映射

| 伪类 | 条件 | 用途 |
| --- | --- | --- |
| `:disabled` | `IsDisabled = true` | 整体弱化（透明度/禁用色） |
| `:size-sm` / `:size-md` / `:size-lg` | `Size` | 尺寸档联动 `Av.Double.Pagination.*SM/LG` |
| `:first-page` | `HasPrevPage = false` | 上一页按钮禁用态视觉 |
| `:last-page` | `HasNextPage = false` | 下一页按钮禁用态视觉 |
| `:empty` | `PageCount = 0` | 空数据（页号区只剩 `1`，可选弱化或隐藏） |

**约定**：伪类字符串一律带冒号前缀（与 Avalonia 选择器语法一致），只能由控件自身 `PseudoClasses.Set` 添加。

---

## 9. 主题 token（pagination.toml 目标结构）

### 9.1 pagination.toml 完整目标 TOML

```toml
# Themes/tokens/pagination.toml
# Pagination scoped visual states (Av.Brush.Pagination.* / Av.Double.Pagination.*)

# ---- 画刷（19 个） ----
[[tokens]]
name = "Pagination"
scoped = true
states = [
  "Item.Background", "Item.Foreground", "Item.Border",
  "Item.Background.Hover", "Item.Background.Pressed",
  "Item.Background.Active", "Item.Background.Active.Hover",
  "Item.Foreground.Active", "Item.Border.Active",
  "Item.Icon", "Item.Icon.Hover",
  "Total.Foreground", "Ellipsis.Foreground",
  "SizeChanger.Label", "QuickJumper.Label",
  "Focus",
  "Disabled.Foreground", "Disabled.Background", "Disabled.Border"
]

# ---- 尺寸（12 个 double） ----
[[tokens]]
name = "Double"
kind = "double"
values = [
  "Pagination.Item.Size=32",
  "Pagination.Item.SizeSM=24",
  "Pagination.Item.SizeLG=40",
  "Pagination.Item.MinWidth=32",
  "Pagination.Item.FontSize=14",
  "Pagination.Item.FontSizeSM=12",
  "Pagination.Item.FontSizeLG=16",
  "Pagination.Item.IconSize=12",
  "Pagination.Item.Spacing=8",
  "Pagination.QuickJumper.Width=48",
  "Pagination.SizeChanger.Width=88",
  "Pagination.Focus.RingThickness=1"
]
```

### 9.2 keys.toml 接入

在 `Themes/keys.toml` 的组件片段列表末尾（`icons.toml` 之前）加一行：

```toml
#include "tokens/pagination.toml"
```

顺序规则不变：组件片段之间无覆盖关系，`icons.toml` 保持最后（几何资源）。

### 9.3 主题文件分层（Av.Pagination/Themes/）

| 文件 | 内容 |
| --- | --- |
| `Generic.axaml` | `Styles.Resources`（合并 `Pagination.Resources.axaml`）+ `StyleInclude` Template/States——消费方一行 `StyleInclude` 入口 |
| `Pagination.Resources.axaml` | 组件自有几何兜底：上一页/下一页 chevron **紧凑画布族 12×12 描边几何**（`PaginationPrevIconGeometry` / `PaginationNextIconGeometry`，两者互为镜像、几何中心均为 (6,6)），资源字典**根级**（无变体差异）。不引用 `Av.Geometry.Icon.ChevronLeft/Right` 的原因：注册表那两枚是 24 画布描边图标，放进 12px 盒需靠 `Stretch` 缩放，而本库的紧凑画布族先例（NavMenu 行内箭头/折叠开关）是"数据即尺寸"；且**不使用控件 RenderTransform / Stretch**，从根上避开"变换把图标移出盒子再被 Button 裁切"（NavMenu 折叠开关 2026-09-12 实测回归同类问题） |
| `Pagination.Template.axaml` | `AvPagination` 模板（§7 结构）+ 尺寸/字体等基础 Setter |
| `Pagination.States.axaml` | 伪类样式（`:disabled`/`:size-*`）+ 页号/省略号/导航按钮自绘 `ControlTemplate` 与交互态（`Button.pagination-item` / `Button.pagination-nav`，避免 Fluent Button 的 Padding 与微交互干扰尺寸令牌） |

> 页号/省略号本身不是模板 PART（代码生成到 `PART_Pages`）；模板只声明 `PART_*` 固定部件，见 §7.4。

### 9.4 PaginationRule 注册位置

`Av.Theme/Semantic/SemanticMapper.cs` 规则链中，插入到 `NavMenuRule` 之后、`GenericComponentBrushRule` **之前**：

```csharp
new NavMenuRule(),       // NavMenu 组件语义
new PaginationRule(),    // Pagination 组件语义（轻选中 + 中性灰交互；覆盖通用推导）
new GenericComponentBrushRule(),  // 通用组件语义
```

映射明细对照 §6.1（`Item.Background.Hover` 等键必须由本 Rule 显式给出，通用推导给的纸面白会让悬停无反馈）。

---

## 10. 键盘交互与焦点链

| 按键 | 行为 |
| --- | --- |
| `Tab` / `Shift+Tab` | 依次进入"每页下拉 → 上一页 → 页号按钮 → 下一页 → 跳页输入" |
| `Enter` / `Space` | 激活聚焦按钮（Button 内建语义） |
| `←` / `→` | 在页号区移动焦点（省略号跳过）；不改变页码（避免误翻页） |
| `Home` / `End` | 焦点落到第一页/最后一页按钮 |
| 跳页输入 `Enter` | 提交跳页（越界钳制到 `[1, PageCount]`，非法输入还原） |

焦点可视：`:focus-visible` 时按钮套 `Av.Brush.Pagination.Focus` 焦点环（`Focus.RingThickness`）。

---

## 11. 无障碍（Accessibility）

| 元素 | AutomationProperties |
| --- | --- |
| `AvPagination` | `ControlType = Group`，`Name = "分页"`，`HelpText = "共 N 条，当前第 X 页，共 Y 页"` |
| 上一页/下一页 | `Name = "上一页" / "下一页"`，`ControlType = Button` |
| 页号按钮 | `Name = "第 N 页"`，当前页加 `HelpText = "当前页"` |
| 每页条数下拉 | `Name = "每页条数"` |
| 跳页输入 | `Name = "跳至页码"` |

---

## 12. 与 DataGrid 集成：三种模式

### 12.1 模式 A：本地切片（数据全在内存）

```xml
<Grid RowDefinitions="*,Auto">
    <av:DataGrid Grid.Row="0" ItemsSource="{Binding PagedRows}" Editable="False"/>
    <av:AvPagination Grid.Row="1" Margin="0,12,0,0"
                     TotalCount="{Binding AllRows.Count}"
                     PageIndex="{Binding PageIndex, Mode=TwoWay}"
                     PageSize="{Binding PageSize, Mode=TwoWay}"/>
</Grid>
```

```csharp
partial void OnPageIndexChanged(int value) => RefreshPage();
partial void OnPageSizeChanged(int value) => RefreshPage();
private void RefreshPage()
    => PagedRows = new ObservableCollection<Row>(
        AllRows.Skip((PageIndex - 1) * PageSize).Take(PageSize));
```

要点：`TotalCount` 绑**全量**集合数量；`PageIndex`/`PageSize` 双向；切片结果给 DataGrid。

### 12.2 模式 B：服务端查询（推荐用于大表）

```csharp
[RelayCommand]
private async Task ReloadAsync(PaginationChangedEventArgs e)
{
    IsQuerying = true;
    try
    {
        var page = await _service.QueryAsync(e.NewPageIndex, e.NewPageSize);
        TotalCount = page.Total;
        Rows = page.Items;                 // DataGrid 换数据源
        PageIndex = e.NewPageIndex;        // 服务端可能回钳页码
    }
    finally { IsQuerying = false; }
}
```

要点：`PageChangedCommand` 是唯一入口；`PageIndex` 由服务端结果回写（双向绑定收敛）；查询在途时用业务态禁用交互（`IsDisabled="{Binding IsQuerying}"`）。

### 12.3 模式 C：不必写分页（虚拟滚动/大数据）

`Av.DataGrid` 已支持虚拟化（`virtualization`），几千行以内直接全量给 DataGrid 更省事；分页的收益点是**减少往返/减少渲染**，不是"表格必须分页"。

### 12.4 布局建议

- DataGrid 与分页器同一卡片内：`Grid RowDefinitions="*,Auto"`，分页器 `Margin="0,12,0,0"`。
- 分页器右对齐跟随表格主轴（`HorizontalAlignment="Right"`），或 `Center`（栅格卡片场景）。
- 窄容器（< 560px）：关掉 `ShowQuickJumper`，必要时 `ShowTotal="False"`。

---

## 13. 为什么是独立组件（而不是 DataGrid 内置）

### 13.1 决策

**独立 `Av.Pagination`**，DataGrid 不加分页属性、不内嵌分页条。

理由：

1. **职责边界**：DataGrid 是纯视图（`ItemsSource`），没有"查询/总数"概念；把分页塞进 DataGrid 就必须同时塞进"数据获取契约"（谁切片、谁查库），组件立刻变成半个数据框架。
2. **可复用**：分页不止表格用——Tree（大数据懒加载）、Card 列表、SelectTable 服务端分页都要它。LandMonitorOcr 项目里已经手写了"上一页/下一页 + PageText"三件套（`TaskViewModel.HasPrevPage/HasNextPage`），正是独立组件的直接需求证据。
3. **与 Ant Design / Element Plus 一致**：都是独立 `Pagination` 组件 + 表格示例，生态验证过。
4. **组合优于配置**：`DataGrid` + `Av.Pagination` 两个显式组件，消费者一眼知道数据怎么流；内置分页属性（`IsPagingEnabled/PageIndex/TotalCount`）会让 DataGrid 的属性面板继续膨胀（当前已 20+ 属性）。

### 13.2 代价与对策

- 代价：消费者要自己写切片/查询逻辑（< 5 行）。
- 对策：文档 §12 给三种模式的可复制代码；Demo 提供"本地切片 + 模拟服务端"两个完整样例。

---

## 14. 与 Ant Design / Element Plus 分页对比

| 能力 | Ant Design `Pagination` | Element Plus `Pagination` | Av.Pagination |
| --- | --- | --- | --- |
| 总条数 | `showTotal` | `total` + `layout` | `ShowTotal`（默认开） |
| 每页条数 | `showSizeChanger` + `pageSizeOptions` | `page-sizes` | `ShowSizeChanger` + `PageSizeOptions` |
| 快速跳页 | `showQuickJumper` | `layout` 里的 `jumper` | `ShowQuickJumper` |
| 页号窗口 | 内部算法（`showLessItems`） | `pager-count`（5~21） | `MaxVisiblePages`（显式条数，默认 7） |
| 尺寸 | `size=default/small` | `size=large/default/small` | `PaginationSize` 三档 |
| 简易模式 | `simple` | 无（靠 `layout` 裁剪） | v1 不做（§17） |
| 每页条数选择器位置 | 可选 | `layout` 自由排列 | 固定顺序（总条数→每页→页号→跳页） |
| 事件 | `onChange/onShowSizeChange` | `current-change/size-change` | 单一 `PageChanged`（带 `Reason`）+ 命令 |
| 页号按钮外观 | 方形描边 | 方形描边 | 圆角 4px（组件库统一语言） |

差异说明：Av 只给一个合并事件（`Reason` 区分来源），减少消费者分支；不提供 `layout` 这种"模板字符串 DSL"（Avalonia 用 XAML 模板 + 属性开关更自然）。

---

## 15. 单元测试矩阵

| # | 用例 | 断言 |
| --- | --- | --- |
| 1 | 属性默认值 | `TotalCount=0, PageSize=10, PageIndex=1, MaxVisiblePages=7, ShowTotal/ShowSizeChanger=true, ShowQuickJumper=false, Size=MD` |
| 2 | `PageCount` 派生 | `(128,10)→13`；`(0,10)→0`；`(1,10)→1`；`(10,3)→4` |
| 3 | `PageIndex` 钳制 | 写入 `0`/`-5` → `1`；写入 `99`（总 3 页）→ `3`；`TotalCount=0` → `1` |
| 4 | `PageSize<=0` 容错 | `PageSize=0` → 按 1；`PageSize=-3` → 按 1 |
| 5 | 页号窗口 | §4.2 全部示例行逐条断言（含无重复省略号、首末恒在、条目数 `<= MaxVisiblePages`） |
| 6 | 窗口边界 | `PageIndex=1/2/中间/倒数第二/最后` 各一组 |
| 7 | 点击页号 | 事件 + 命令各触发一次，`Reason=Page`，`NewPageIndex` 正确 |
| 8 | 上一页/下一页 | `Reason=Prev/Next`；`HasPrevPage=false`/`HasNextPage=false` 时按钮禁用且不触发事件 |
| 9 | 快速跳页 | 输入 `5` + Enter → `Reason=Jump`；输入 `0`/`999`/`abc` → 钳制/还原，不抛 |
| 10 | 每页条数切换 | `Reason=PageSize`，`OldPageSize/NewPageSize` 正确；`PageSizeOptions` 变更刷新下拉 |
| 11 | 相同值写入 | 不触发 `PageChanged`（避免"改数据→事件→再查询"回环） |
| 12 | 双向绑定 | `PageIndex` TwoWay：控件内点击 → VM 属性更新；VM 赋值 → 视觉跟手 |
| 13 | `IsDisabled` | 内部按钮全部不可点、不触发事件；伪类 `:disabled` |
| 14 | 尺寸伪类 | `Size=SM/LG` → `:size-sm`/`:size-lg` 存在，按钮边长取令牌 |
| 15 | 开关属性 | `ShowTotal/ShowSizeChanger/ShowQuickJumper=false` → 对应 PART 不可见/不占位 |
| 16 | 布局 | 页号按钮命中 `Item.Size`；`:first-page` 时上一页禁用；`TotalCount=0` 时窗口只剩 1 |
| 17 | 键盘 | `←/→` 移动焦点、`Home/End` 边界、跳页输入 Enter 提交 |
| 18 | 主题令牌 | `ThemeBuilder.Build(keys.toml)` + `ThemeManager.Apply` 后，19 个画刷键与 12 个尺寸键均可解析；`Item.Background.Hover != Item.Background` |

> 测试工程：`Av.Pagination.Tests`（`[Collection("Avalonia")]` + headless + 真实主题加载，参照 `Av.Empty.Tests`）。

### 15.1 实测落地（2026-09-12）

| 用例组 | 文件 | 结果 |
| --- | --- | --- |
| 逻辑（用例 1~12 / 15 的部分） | `AvPaginationTests.cs`（31 用例） | **31/31 绿**：默认值（含 `PageSizeOptions` 实例隔离）、`PageCount` 取整、页码钳制与 `PageSize<=0` 容错、`TotalCount` 收缩回钳不发事件、窗口算法逐页校验、事件/命令双通道、相同值不发、伪类 |
| 模板/交互（用例 7~10 / 13~18） | `AvPaginationInteractionTests.cs`（12 用例） | **12/12 绿**：PART 装配、页号生成与**控件复用**、真实鼠标点击翻页（`Reason=Page`）、上下页边界禁用、每页条数切换（`SelectSingleItem` 走 Av.Select 真实链路 → `Reason=PageSize`）、跳页回车（越界钳制 / 非法回显）、禁用拦截、区段开关、三档尺寸实测 24/32/40px、几何居中、13 个尺寸令牌 + 关键画刷键可解析且交互态互不相同 |
| 主题键完整性 | `Av.Theme.Tests/ThemeKeyAuditorTests.cs` | **111/111 绿**：新增组件的全部 `Av.Brush.Pagination.*` / `Av.Double.Pagination.*` 引用均已在 `pagination.toml` 声明、无不可解析 Source |
| 单包消费登记 | `PackagingLoop/Consume.AvDesign.Tests/XmlnsRegistrationAuditTests.cs` | **6/6 绿**：`Av.Pagination` 已加入统一 xmlns 审计清单，重新打包后包内程序集注册 `https://av.design/ui` |

---

## 16. Demo 区规划

| 区 | 内容 | 断言点 |
| --- | --- | --- |
| 1 | 基础分页 + 属性回显表 | 只改 `PageIndex`，`PageCount/VisiblePages` 跟随 |
| 2 | 每页条数切换（含 `PageSizeOptions` 自定义） | `Reason=PageSize` 日志 |
| 3 | 快速跳页与三档尺寸 | `ShowQuickJumper` + `Size=SM/MD/LG` |
| 4 | 禁用 / 空数据 / 单页边界 | `IsDisabled`、`TotalCount=0`、`TotalCount<=PageSize` |
| 5 | **与 DataGrid 集成（本地切片）** | 表格行数 = `min(PageSize, 剩余)`；翻页表格内容替换 |
| 6 | **与 DataGrid 集成（模拟服务端查询）** | `PageChangedCommand` → 延迟 400ms 后返回"服务端"数据，查询中 `IsDisabled` |
| 7 | 事件与命令双通道日志 | 事件参数（Old/New/Reason）打印 |

Demo 文件：`Gallery/Views/PaginationDemo/PaginationDemoView.axaml(+.cs)` + `PaginationDemoViewModel.cs`；
路由 `Routes.PaginationDemo`（挂 `cat-data`「数据与表单」分类，紧随 DataGrid 之后）；`Gallery/App.axaml` 增加
`<StyleInclude Source="avares://Av.Pagination/Themes/Generic.axaml"/>`；单包消费侧 `Av.Design/AppHost.cs`
的 `ComponentStyles` 已登记 `avares://Av.Pagination/Themes/Generic.axaml`（新增带样式组件必须登记）。

### 16.1 实测落地（2026-09-12）

七个区全部实现并接入 Demo 壳（`AppShellView` 左栏「数据与表单 → Pagination 分页」）：
区 1 基础 + 回显（总条数/每页/当前页/总页数）、区 2 自定义候选 + 事件日志、区 3 三档尺寸 + 快跳 + 右对齐、
区 4 禁用 / 空数据 / 单页、区 5 DataGrid 本地切片（43 条 → 每页 10）、区 6 DataGrid 模拟服务端（137 条，
`PageChangedCommand` + 400ms 往返 + 查询中 `IsDisabled`）、区 7 事件与命令双通道日志。

---

## 17. 常见问题与已知限制

### Q1：为什么改 `TotalCount` 不会自动跳到第一页？

保持"页码不因数据量变化而突变"的原则，只做越界回钳。需要"筛选条件变化 → 回第一页"时由消费者显式 `PageIndex = 1`（分页器不猜业务）。

### Q2：服务端返回的总数和我传的 `TotalCount` 不一致？

分页器不做一致性校验，按传入值渲染。推荐流程见 §12.2（用返回值回写 `TotalCount` 与 `PageIndex`）。

### Q3：能显示"每页 20 条 / 共 128 条 / 第 3 页"这种复合文案吗？

v1 只有"共 N 条"（`ShowTotal`）。复合文案请在分页器外侧自行拼 `TextBlock`（组件不引入文案模板引擎）。

### Q4：`PageIndex` 从 1 开始还是 0 开始？

**1 基**（面向用户的页码）。内部切片用 `Skip((PageIndex-1)*PageSize)`。与 Ant/Element 一致。

### Q5：与 `Av.Select` 的依赖关系？

每页条数下拉复用 `Av.Select`，因此 `Av.Pagination` 项目引用 `Av.Select`。若不希望这个依赖，可把下拉换成 `TextBlock + 内置 Popup` 实现（v2 备选）。

### 已知限制（v1）

1. **无简易模式**（`IsSimple`）：窄容器/移动端形态待移动化阶段与壳布局一起定（见 `mobile-adaptive-roadmap` 记录）。
2. **无"每页条数选择器位置/文案"自定义**：顺序固定，文案走令牌（`SizeChanger.Label` 等）不做模板。
3. **无跨页多选支持**：DataGrid 多选 + 分页的"跨页保留选中"属于 DataGrid 侧能力，未在 v1 联动。
4. **无 `ShowFirstLastButtons`**：首页/末页通过快速跳页输入实现；页号窗口首末恒可见，收益有限。

---

## 18. 版本历史

| 版本 | 日期 | 变更 |
| --- | --- | --- |
| v1 文档 | 2026-09-12 | 需求与契约起草（属性/窗口算法/令牌/PART/测试矩阵/Demo 规划） |
| v1 实现 | 2026-09-12 | 落地 `Av.Pagination` 项目（Controls 三分部：属性 / 逻辑 / 交互）、`pagination.toml`（19 画刷 + 13 尺寸）、`PaginationRule`、主题四文件、Demo 七区、单包登记；测试 43/43 绿；文档与实现对齐（窗口示例表、MinWidth 语义、PART_Pages 代码生成、几何自持）。落地时修正 3 处文档与实现差异：① 窗口示例原表与 `MaxVisiblePages=7` 自相矛盾（已按 inner=上限-4 重算）；② 页号按钮原设计 `Width` 固定 32 与 `MinWidth` 冲突（改为 Height+MinWidth 以支持多位数页号）；③ 上一页/下一页图标改用组件内 12×12 紧凑几何（不借用 24 画布注册表图标，避免 Stretch 缩放） |
