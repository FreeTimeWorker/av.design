# Av.Space 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-08-12
> **状态**: 已完成（Task F3.1 文档部分）
> **相关任务**: `组件开发后续计划.md` § Phase F · 组件 F3 · Task F3.1
> **参考蓝本**: [Av.Steps.md](./Av.Steps.md) / [Av.Progress.md](./Av.Progress.md) / [Av.Breadcrumb.md](./Av.Breadcrumb.md)
> **主题依据**: [主题系统-通用组件规则.md](./主题系统-通用组件规则.md)（GenericComponentBrushRule 命名约定自动推导，**无需手写 Rule**）

> ⚠️ **本文档为需求文档（先文档后代码）**：`Av.Space` 组件尚未实现，F3.1 将完全按本文档实现控件 + 主题 + Demo。文中所有属性/枚举/令牌/伪类/推导规则即为验收标准。

---

## 目录

1. [概述](#1-概述)
2. [属性列表](#2-属性列表)
3. [枚举类型](#3-枚举类型)
4. [路由事件](#4-路由事件)
5. [主题资源令牌](#5-主题资源令牌)
6. [模板结构](#6-模板结构)
7. [伪类映射](#7-伪类映射)
8. [间距规格](#8-间距规格)
9. [键盘交互](#9-键盘交互)
10. [焦点链](#10-焦点链)
11. [无障碍（Accessibility）](#11-无障碍accessibility)
12. [主题 token（space.toml 目标结构）](#12-主题-tokenspacetoml-目标结构)
13. [单元测试矩阵](#13-单元测试矩阵)
14. [Demo 区规划](#14-demo-区规划)
15. [迁移指南](#15-迁移指南)
16. [常见问题与已知限制](#16-常见问题与已知限制)
17. [版本历史](#17-版本历史)

---

## 1. 概述

`Av.Space` 程序集提供**间距布局**组件 `AvSpace`，继承自 `ItemsControl`，命名空间 `Av.Space.Controls`。配套两个内部类型：

- **`AvSpacePanel`**（继承 `Panel`）：换行/不换行的间距布局面板，作为 `PART_ItemsHost` 的 ItemsPanel，支持 `Direction` / `Spacing` / `Wrap` 三个布局参数
- **`SpaceItemContainer`**（继承 `StackPanel`）：条目容器，承载"内容 + 分隔符"，由 `AvSpace` 在容器生成时创建

`AvSpace` 为多个子元素提供**统一间距**，可选**换行**与**元素间分隔符**，用于替代手工 `Margin` / `StackPanel Spacing` 拼接。组件参考 **Ant Design Space**（`size` / `direction` / `wrap` / `split`）与 **Element Plus Space**（`size` / `direction` / `wrap` / `split` / `spacer`）设计，API 保持一致以便迁移。

### 核心能力

- **四档间距**：`Size = XS / SM / MD / LG`，映射间距 4 / 8 / 16 / 24（MD 默认，与生态 middle=16 一致；XS 为紧凑档）
- **两种方向**：`Direction = Horizontal / Vertical`（默认 Horizontal）
- **可选换行**：`Wrap = true` 时容器宽度不足自动换行，行间距与行内间距一致（同档位值）
- **可选分隔符**：`Split`（`object?`）在元素之间插入分隔内容（如 `"|"`、图标）；`null` 表示不用分隔符
- **双数据入口**：继承 `ItemsControl`，天然支持 XAML 声明式子元素与 `ItemsSource` + `ItemTemplate`（`DataTemplate`）两种用法
- **主题自动推导**：唯一画刷键 `Space.Split.TextFg` 遵循 `GenericComponentBrushRule` 命名约定，**无需手写 Rule**；F3.1 只做「模板引用 + toml 声明」
- **主题动态切换**：间距值经 `DynamicResource` 引用（`Av.Double.Space.Size*`），支持 Light/Dark 热切换
- **非交互控件**：`Focusable = False`，不抢占焦点；子元素各自保留自身语义与焦点行为

### 视觉概览

```
Horizontal（Size=MD，默认）：   Vertical + Split="|"：
[按钮1]  [按钮2]  [按钮3]       [步骤1]
                                  |
Wrap=true（窄容器）：             [步骤2]
[按钮1] [按钮2]                    |
[按钮3] [按钮4]                  [步骤3]

Horizontal + Split="|"：
[保存] | [取消] | [重置]
```

### 与计划文档的差异说明

`组件开发后续计划.md` F3.1 目标描述为「`Size(XS/SM/MD/LG)` / `Direction` / `Wrap` / `Split(分隔符)`」。本文档与此完全一致，无属性增删；差异仅为补充：继承 `ItemsControl` 带来的 `ItemsSource` / `ItemTemplate` 双数据入口（§2.3）、容器/面板内部类型的结构定义（§6）。

---

## 2. 属性列表

### 2.1 AvSpace 控件属性（StyledProperty，4 个）

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Size` | `SpaceSize` | `MD` | 子元素间距档位：XS / SM / MD / LG，映射间距 4 / 8 / 16 / 24。驱动 `:size-*` 伪类；面板 `Spacing` 由 States.axaml 按伪类绑定对应令牌（§6.3），行间距（Wrap 换行时）与行内间距同值 |
| `Direction` | `SpaceDirection` | `Horizontal` | 排列方向：Horizontal（水平，默认）/ Vertical（垂直）。驱动 `:direction-*` 伪类，同时由代码注入 `PART_Panel.Direction` 与各容器方向（§6.2） |
| `Wrap` | `bool` | `false` | 是否换行。`true` → `PART_Panel.Wrap = true`，容器宽度不足时子元素自动换行；`false` → 单行/单列排列。驱动 `:wrap` 伪类 |
| `Split` | `object?` | `null` | 元素之间的分隔符内容（如 `"|"`、图标、任意对象）。`null` → 不用分隔符。非 `null` 时每个**非最后**容器的 `PART_Split` 可见（§6.2）。**v1 建议传字符串/值类型**：`Control` 实例受 Avalonia 单父限制，不能同时挂到多个容器（详见 §16 Q2） |

### 2.2 属性联动说明（实现 Agent 依据）

| 属性变化 | 联动动作 |
|----------|----------|
| `Size` | 刷新 `:size-xs/sm/md/lg` 伪类（唯一生效）；面板 `Spacing` 由 States.axaml 的 `:size-*` 选择器 Setter 绑定 `DynamicResource Av.Double.Space.Size*` 自动更新（无需代码） |
| `Direction` | 刷新 `:direction-horizontal/vertical` 伪类；注入 `PART_Panel.Direction`；为**已生成**的 `SpaceItemContainer` 更新方向（容器内部 content+split 的排列方向跟随，见 §6.2） |
| `Wrap` | 刷新 `:wrap` 伪类；注入 `PART_Panel.Wrap`（面板重排，无需重建容器） |
| `Split` | 刷新 `:has-split` 伪类；为**所有**已生成容器刷新 `PART_Split` 可见性（`Split != null && !IsLastItem`） |

### 2.3 继承自 ItemsControl 的能力（不重新声明）

`AvSpace : ItemsControl`，以下基类能力**直接可用**、F3.1 不得重新声明：

| 能力 | 用法 |
|------|------|
| XAML 声明式子元素 | `<avspace:AvSpace><Button Content="A"/><Button Content="B"/></avspace:AvSpace>`（元素进入 `Items`） |
| `ItemsSource` 数据源 | 绑定集合，配合 `ItemTemplate`（`DataTemplate`）渲染业务对象 |
| `ItemTemplate` / `ItemContainerTheme` | 数据模板与容器主题 |
| 容器机制 | `GetContainerForItemOverride` / `PrepareContainerForItemOverride`（本组件覆写以创建 `SpaceItemContainer` 并注入 Split，见 §6.2） |

### 2.4 使用示例

```xml
<!-- 声明式：统一间距 -->
<avspace:AvSpace Size="MD">
  <Button Content="保存"/>
  <Button Content="取消"/>
  <Button Content="重置"/>
</avspace:AvSpace>

<!-- 分隔符 + 换行 -->
<avspace:AvSpace Wrap="True" Split="|">
  <Button Content="编辑"/>
  <Button Content="删除"/>
  <Button Content="复制"/>
</avspace:AvSpace>

<!-- 垂直方向 + 图标分隔符 -->
<avspace:AvSpace Direction="Vertical" Size="SM">
  <TextBlock Text="步骤一"/>
  <Path Data="M5,5 L12,12" Stroke="{DynamicResource Av.Brush.Space.Split.TextFg}"/>
  <TextBlock Text="步骤二"/>
</avspace:AvSpace>

<!-- ItemsSource 数据绑定 -->
<avspace:AvSpace ItemsSource="{Binding Actions}" Split="|">
  <avspace:AvSpace.ItemTemplate>
    <DataTemplate>
      <Button Content="{Binding Name}" Command="{Binding Action}"/>
    </DataTemplate>
  </avspace:AvSpace.ItemTemplate>
</avspace:AvSpace>
```

---

## 3. 枚举类型

### 3.1 SpaceSize

```csharp
/// <summary>
/// 子元素间距档位。
/// </summary>
public enum SpaceSize
{
    /// <summary>紧凑：间距 4</summary>
    XS,
    /// <summary>小：间距 8（对应 antd small）</summary>
    SM,
    /// <summary>中（默认）：间距 16（对应 antd middle）</summary>
    MD,
    /// <summary>大：间距 24（对应 antd large）</summary>
    LG
}
```

### 3.2 SpaceDirection

```csharp
/// <summary>
/// 元素排列方向。
/// </summary>
public enum SpaceDirection
{
    /// <summary>水平：元素从左到右，Split 在元素右侧</summary>
    Horizontal,
    /// <summary>垂直：元素从上到下，Split 在元素下方</summary>
    Vertical
}
```

---

## 4. 路由事件

`AvSpace` **未定义任何路由事件**（无 RoutedEvent）。间距布局为纯布局容器，不向外通知事件；如需要响应子元素变化，使用基类 `ItemsControl` 的 `ItemsChanged` 或直接绑定 `ItemsSource`。

---

## 5. 主题资源令牌

> 本组件**不写 SemanticRule**。画刷由 `GenericComponentBrushRule` 按命名约定自动推导（`Av.Brush.Space.*` 前缀），F3.1 只需：① 模板 `DynamicResource` 引用；② `Themes/tokens/space.toml` 声明 + `keys.toml` include。推导依据见 `Document/主题系统-通用组件规则.md` §3.2，下表「推导」列标注命中的规则分支。

### 5.1 画刷令牌（Av.Brush.Space.*，1 个）

| 令牌键 | 推导依据（命中分支） | Light 默认 | Dark 默认 | 用途 |
|--------|----------------------|-----------|----------|------|
| `Space.Split.TextFg` | 含 `TextFg` → 次要文字 | `palette:Neutral:600` | `palette:Neutral:300` | 分隔符文字颜色（如 `"|"`）。取**次要**文字：Ant/Element 的分隔符（split/spacer）均为次级强调，弱于正文 |

> ⚠️ **命名避坑（F3.1 必须遵守）**：
> - 分隔符文字键**必须**用 `.TextFg` 段（→ 次要文字 600/300）。**切勿**命名为 `Space.Split.Foreground`——含 `Foreground` 段会命中「主要文字」分支（900/50），分隔符过重；也**切勿**用 `Space.Split.Border` / `Space.Split.Bg`——会得到边框/基底色而非文字色。
> - `Split` 段不会命中 `Off` 等状态词（段级精确匹配，`Split != Off`），安全。
> - 验证方式：Debug 运行 Design 工程，`ThemeKeyAuditor` 会在启动时审计「模板引用 vs toml 声明」一致性。

### 5.2 尺寸令牌（Av.Double.Space.*，5 个）

| 令牌键 | 默认值 | 说明 |
|--------|--------|------|
| `Av.Double.Space.SizeXS` | 4 | 元素间距（XS 档） |
| `Av.Double.Space.SizeSM` | 8 | 元素间距（SM 档） |
| `Av.Double.Space.SizeMD` | 16 | 元素间距（MD 档，默认） |
| `Av.Double.Space.SizeLG` | 24 | 元素间距（LG 档） |
| `Av.Double.Space.Split.Gap` | 8 | 容器内"内容 ↔ 分隔符"的间距（`SpaceItemContainer` 内部 Spacing） |

> 令牌合计：**1 画刷 + 5 尺寸 = 6 个**（§12.1 toml 完整结构与此对应）。
> 尺寸档位与生态对应：antd `small/middle/large = 8/16/24`，Element Plus `8/16/24`；`XS=4` 为 Av 组件库四档模式新增的紧凑档（与 TextBox 的 Size 四档对齐）。

---

## 6. 模板结构

### 6.1 AvSpace 模板

```
AvSpace (ItemsControl)                           ← Focusable=False, Background=Transparent；
│                                                  控件本体即条目宿主（无需嵌套 ItemsControl）
└── ItemsPanel: PART_Panel (AvSpacePanel)        ← ItemsPanelTemplate 内 x:Name（§6.3 获取）
    │   Direction / Wrap 由代码注入；Spacing 由 :size-* 样式 Setter 绑定令牌
    └── Items: SpaceItemContainer × N            ← 由 GetContainerForItemOverride 生成（§6.2）
        ├── PART_Content (ContentPresenter)      ← 业务内容（StackPanel 子项 0）
        └── PART_Split (Border)                  ← 分隔符承载（StackPanel 子项 1）；
                                                   内容 = Split；IsVisible 由代码控制
```

> 说明：`AvSpace` 自身就是 `ItemsControl`，**控件本体即条目宿主**——与 Steps 的 `PART_ItemsHost`（模板内嵌套一个 ItemsControl）不同，Space 无需额外根容器，模板只需为 `ItemsControl.ItemsPanel` 提供 `ItemsPanelTemplate`（内含 `AvSpacePanel x:Name="PART_Panel"`）。F3.1 不声明 `PART_ItemsHost` 常量，直接维护控件自身的 ItemsPanel 即可。

### 6.2 容器生成与 Split 注入（代码）

```csharp
// GetContainerForItemOverride：创建自定义容器
protected override Control GetContainerForItemOverride()
{
    var c = new SpaceItemContainer
    {
        Direction = Direction,   // 容器内部 content+split 的排列方向
        Spacing = SplitGapValue  // Av.Double.Space.Split.Gap（8）
    };
    return c;
}

// PrepareContainerForItemOverride：注入内容与 Split 可见性
protected override void PrepareContainerForItemOverride(Control element, object? item)
{
    base.PrepareContainerForItemOverride(element, item);
    var c = (SpaceItemContainer)element;
    c.SetContent(item);                      // PART_Content.Content = item
    c.IsLastItem = IndexFromContainer(c) == Items.Count - 1;
    c.UpdateSplitVisibility(Split != null && !c.IsLastItem);
}
```

- `SpaceItemContainer : StackPanel`，两个子元素：`PART_Content`（ContentPresenter，承载业务元素）+ `PART_Split`（Border，承载分隔符，`Margin` 取 `Split.Gap` 令牌）；容器自身 `Spacing = Av.Double.Space.Split.Gap`
- **Split 可见性规则**：`Split != null && !IsLastItem` 时 `PART_Split.IsVisible = true`，否则隐藏。该判断是**逐容器代码逻辑**（`IsLastItem` 是每个容器独立的实例状态，无法用单一伪类表达），`:has-split` 伪类仅用于样式挂钩（如 `PART_Split` 内文本前景色），不承担可见性
- **Split 呈现**：`PART_Split` 为 `Border > ContentPresenter`，`Content = Split`。字符串经 TextPresenter 渲染，前景色绑定 `Av.Brush.Space.Split.TextFg`；复杂对象由对象自身呈现
- **Wrap 换行语义**：换行单位 = **容器整体**（内容 + 分隔符）。行尾若"元素+分隔符"整体放不下则整组换行，行尾不残留孤立分隔符（与 Element Plus wrap 行为一致）
- **容器重建时机**：仅 `Items` / `ItemsSource` 结构变化时重建（基类机制）；`Direction` / `Wrap` / `Size` / `Split` 变化**不重建容器**，仅更新面板/容器属性或可见性

### 6.3 AvSpacePanel（内部面板，代码注入）

`PART_Panel` 为 `AvSpacePanel`（继承 `Panel`），暴露三个依赖属性，由 `AvSpace` 在 `OnApplyTemplate` 后通过 `GetTemplateChild("PART_Panel")` 获取实例并注入：

| 属性 | 类型 | 说明 |
|------|------|------|
| `Direction` | `SpaceDirection` | 排列方向（Horizontal/Vertical） |
| `Spacing` | `double` | 元素间距（行内） |
| `Wrap` | `bool` | 是否换行 |

- `Spacing` **不经代码注入**，由 States.axaml 的 `:size-*` 选择器 Setter 绑定令牌：

```xml
<Style Selector="local|AvSpace:size-xs /template/ local:AvSpacePanel#PART_Panel">
  <Setter Property="Spacing" Value="{DynamicResource Av.Double.Space.SizeXS}"/>
</Style>
<!-- :size-sm / :size-md / :size-lg 同理 -->
```

- `Wrap = false`：单行/单列排列，等价于带 `Spacing` 的 `StackPanel`（测量：方向为主轴累计 `Spacing`；交叉轴取子元素最大）
- `Wrap = true`：主轴累计超宽/超高时换行（仿 `WrapPanel`），**行间距（交叉轴方向相邻行间距）与行内间距同值**（`Spacing`）
- 交叉轴对齐：`Horizontal` → `VerticalAlignment = Center`（默认）；`Vertical` → `HorizontalAlignment = Left`（默认）

### 6.4 PART 常量定义

```csharp
public static class SpaceParts
{
    // 控件本体即条目宿主（§6.1），无需 PART_ItemsHost 常量
    public const string Panel = "PART_Panel";
}

public static class SpaceItemContainerParts
{
    public const string Content = "PART_Content";
    public const string Split = "PART_Split";
}
```

---

## 7. 伪类映射

> 全部伪类使用**冒号前缀**（与 XAML 选择器语法一致），由代码 `UpdatePseudoClasses()` 维护（构造 + 相关属性变化时刷新）。

### 7.1 AvSpace 伪类（8 个）

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:direction-horizontal` | `Direction == Horizontal` | 面板与容器横向排列 |
| `:direction-vertical` | `Direction == Vertical` | 面板与容器纵向排列 |
| `:size-xs` | `Size == XS` | 面板 `Spacing = Av.Double.Space.SizeXS`（4） |
| `:size-sm` | `Size == SM` | 面板 `Spacing = Av.Double.Space.SizeSM`（8） |
| `:size-md` | `Size == MD` | 面板 `Spacing = Av.Double.Space.SizeMD`（16） |
| `:size-lg` | `Size == LG` | 面板 `Spacing = Av.Double.Space.SizeLG`（24） |
| `:wrap` | `Wrap == true` | 面板换行模式 |
| `:has-split` | `Split != null` | `PART_Split` 前景色/边框样式生效（可见性由代码控制，§6.2） |

### 7.2 States.axaml 关键 Setter 示例

```xml
<!-- 分隔符文字颜色 -->
<Style Selector="local|AvSpace:has-split /template/ Border#PART_Split">
  <Setter Property="Foreground" Value="{DynamicResource Av.Brush.Space.Split.TextFg}"/>
</Style>
```

> 说明：`PART_Split` 内文本经 TextPresenter 呈现时继承 Border 的 `Foreground`；若实现时 `PART_Split` 直接承载字符串，也可为 `PART_Split` 的 ContentPresenter 设置该前景色。**Spacing 类属性不进伪类视觉表之外的部分**——面板间距完全由 `:size-*` 选择器驱动（§6.3）。

---

## 8. 间距规格

### 8.1 间距档位表

| Size | 间距（`Av.Double.Space.Size*`） | 生态对应 |
|------|-------------------------------|----------|
| XS | 4 | 紧凑档（Av 四档模式新增） |
| SM | 8 | antd small / el-space small |
| MD（默认） | 16 | antd middle / el-space default |
| LG | 24 | antd large / el-space large |

### 8.2 布局规则

| 场景 | 规则 |
|------|------|
| 水平不换行（默认） | 元素横向排列，相邻间距 = 档位值；行内总宽超出容器时超出部分裁剪/溢出（不换行） |
| 垂直不换行 | 元素纵向排列，相邻间距 = 档位值 |
| 换行（`Wrap=true`） | 主轴超宽/超高自动换行；**行间距 = 行内间距 = 档位值** |
| 分隔符 | 容器内"内容 ↔ 分隔符"间距 = `Split.Gap`（8）；元素与元素之间 = 档位值（分隔符占据中间间隙，两侧各 `Split.Gap`） |
| 空内容 | 无子元素（`Items` 与 `ItemsSource` 皆空）→ 不渲染任何容器，控件高度为 0，不崩溃 |

### 8.3 分隔符占位示意

```
Horizontal + Split="|"（Size=MD）：
[保存]   8px  |    8px  [取消]   8px  |    8px  [重置]
       └── Gap ──┘         └── Gap ──┘
       （Split 元素宽 = 分隔符自身宽，Gap 由容器内部 Spacing 承担）

Vertical + Split="|"：
[步骤1]
  8px
  |
  8px
[步骤2]
```

---

## 9. 键盘交互

**部分适用**。`AvSpace` 自身不响应按键：

- 主题样式设置 `Focusable = False`，控件本体不进入 Tab 导航链；
- 未重写 `OnKeyDown` / `OnKeyUp`，无任何按键行为；
- **子元素完全保留自身键盘交互**（如内部的按钮 Tab 可达、Enter/Space 触发），`AvSpace` 不拦截、不包装；Tab 按子元素在容器中的顺序自然遍历

---

## 10. 焦点链

**不适用（容器不聚焦）**。`AvSpace` 本身不聚焦、不参与焦点链；子元素各自管理焦点，焦点可自然移入/移出容器。容器重建时（`Items` 变化）若聚焦元素被移除，焦点行为由框架默认处理（无自定义焦点恢复逻辑）。

---

## 11. 无障碍（Accessibility）

1. **容器语义透明**：`AvSpace` 不设置 `Role`，不向读屏暴露"间距容器"语义——子元素各自的 `AutomationProperties` / `Role` 原样保留
2. **子元素可达**：子元素（含 `ItemsSource` 模板生成的）保留 Tab 顺序与语义，读屏逐个播报
3. **分隔符处理**：`Split` 为装饰性内容。v1 建议为 `PART_Split` 设置 `AutomationProperties.IsImportant="False"`（读屏跳过"|"等装饰文本）；字符串分隔符因 TextPresenter 呈现，默认会被播报，设置后跳过
4. **非交互**：`Focusable = False`，容器不抢占 Tab 顺序
5. **不依赖颜色单通道**：分隔符颜色为次要文字色（弱化），但其形态（字符/图标）本身承载分隔语义，不依赖颜色传达
6. **间距与对比度**：间距是布局度量，不涉及对比度；`Split.TextFg`（Light `Neutral:600` / Dark `Neutral:300`）满足 WCAG AA

---

## 12. 主题 token（space.toml 目标结构）

### 12.1 space.toml 完整目标 TOML

```toml
# Themes/tokens/space.toml
# Space scoped visual states (Av.Brush.Space.* / Av.Double.Space.*)

# ---- 画刷（1 个） ----
[[tokens]]
name = "Space"
scoped = true
states = [
  # 分隔符文字颜色（含 TextFg → 次要文字；避坑：不可用 Foreground 段，否则推导为主文字）
  "Split.TextFg"
]

# ---- 尺寸（5 个 double） ----
[[tokens]]
name = "Double"
kind = "double"
values = [
  "Space.SizeXS=4",
  "Space.SizeSM=8",
  "Space.SizeMD=16",
  "Space.SizeLG=24",
  "Space.Split.Gap=8"
]
```

### 12.2 keys.toml 接入

在 `Themes/keys.toml` 的 include 区追加（与 divider.toml 同组，Phase F 新组，建议追加到 `topmenu.toml` 之后）：

```toml
#include "tokens/topmenu.toml"
#include "tokens/divider.toml"
#include "tokens/space.toml"
```

### 12.3 主题文件分层（F3.1）

| 文件 | 内容 |
|------|------|
| `Themes/Space.Template.axaml` | `AvSpace` 的 ControlTemplate（§6 结构：ItemsPanelTemplate 内 `AvSpacePanel x:Name="PART_Panel"`） |
| `Themes/Space.States.axaml` | §7 全部伪类选择器（`:size-*` 绑定间距令牌、`:has-split` 前景色） |
| `Themes/Space.Base.axaml` | 整合入口（引用 Template + States） |
| `Themes/Generic.axaml` | `avares://Av.Space/Themes/Space.Base.axaml` 引用（Avalonia 12 绝对 URI） |

> `Space.Resources.axaml` 可省略：组件无动画、无过渡 DSL、无私有颜色别名，令牌全部来自 toml。

### 12.4 动画接入

**无**。间距布局不定义动画令牌（`Av.Duration.Space.*` / `Av.Easing.Space.*` 均不存在）。如后续需要"间距过渡/元素入场"动画，再补充令牌（推荐：换行布局变化走 `TransitionBehavior` + `Av.Transition.*` 通用令牌）。

---

## 13. 单元测试矩阵

> F3.1 建立 `Av.Space.Tests` 项目（参照 `Av.Button.Tests` / `Av.Steps.Tests`），以下 ≥12 用例为验收基线。

| # | 用例 | 预期 |
|---|------|------|
| 1 | 属性默认值 | `Size=MD` / `Direction=Horizontal` / `Wrap=false` / `Split=null` |
| 2 | 声明式子元素渲染 | XAML 声明 3 个 Button → 生成 3 个 `SpaceItemContainer`，`PART_Content` 内容正确 |
| 3 | Size 切换 | XS/SM/MD/LG → `:size-*` 伪类唯一生效 + `PART_Panel.Spacing` 分别为 4/8/16/24（与令牌一致） |
| 4 | Direction 切换 | `Horizontal→Vertical` → `:direction-*` 唯一生效 + `PART_Panel.Direction` 更新 + 已生成容器方向更新 |
| 5 | Wrap=false | 窄容器内 4 个元素 → 单行排列（面板仅 1 行），不换行 |
| 6 | Wrap=true | 窄容器内 4 个元素 → 换行为多行 + `:wrap` 生效；行间距 = 行内间距 = 档位值 |
| 7 | Split="\|" 注入 | 3 个元素 + `Split="\|"` → 前 2 个容器的 `PART_Split` 可见，**最后 1 个隐藏**；分隔符文本正确 |
| 8 | Split=null | 无任何分隔符 + `:has-split` 未设置 |
| 9 | Split 变更联动 | `Split=null → "\|"` → 所有非最后容器 `PART_Split` 变为可见；反向隐藏（不重建容器） |
| 10 | ItemsSource + DataTemplate | 绑定 3 个业务对象 + `ItemTemplate` → 容器数量 3、内容按模板渲染、Split 正常注入 |
| 11 | 空内容不崩溃 | `Items` 与 `ItemsSource` 皆空 → 无容器、控件高度 0、无异常 |
| 12 | 主题令牌完整性 | Debug 启动 `ThemeKeyAuditor`：1 画刷 + 5 double 共 6 键无「缺失/未解析」报告；Light/Dark 两套值可解析 |

> 用例 1-6、8-11 为纯逻辑/行为测试（无模板亦可断言伪类与面板属性）；用例 7、12 需模板已应用（`OnApplyTemplate` 后断言 `PART_Split` 可见性与令牌解析）。

---

## 14. Demo 区规划

Demo 位于 `Gallery/Views/SpaceDemo/`（`SpaceDemoView.axaml` + `SpaceDemoViewModel.cs`），注册 `Routes.SpaceDemo` + `RouteRegistry` 工厂 + `AppShellView.axaml` 侧边栏「Space 间距」入口，`Gallery/AvGallery.csproj` 引用 `Av.Space`，`App.axaml` 引入 `avares://Av.Space/Themes/Generic.axaml`。

**共 8 区**：

| 区 | 标题 | 覆盖内容 |
|----|------|----------|
| 1 | 基础水平间距 | `Size=MD`（默认），3-4 个 `AvButton` 并排，观察统一间距 |
| 2 | Size 四档对比 | XS / SM / MD / LG 四行并排，观察间距差异（含 `Split="\|"` 对照） |
| 3 | 垂直方向 | `Direction=Vertical`，纵向排列表单操作按钮 |
| 4 | 换行 | `Wrap=true` + 窄容器（`MaxWidth` 限制），多按钮自动换行，观察行间距与行内间距一致 |
| 5 | 文本分隔符 | `Split="\|"`（横向），按钮组 `[保存] \| [取消] \| [重置]` |
| 6 | 自定义分隔符 | `Split` 传图标 `Path`（竖线几何），验证 `object?` 分隔符与 `Split.TextFg` 令牌 |
| 7 | 垂直 + 分隔符 | `Direction=Vertical` + `Split="\|"`，纵向步骤分隔（观察 Split 在元素下方） |
| 8 | ItemsSource 绑定 | `ItemsSource` + `ItemTemplate` 渲染命令列表 + `Split="\|"`，验证双数据入口 |

> 全部 8 区覆盖 4 个属性 + 2 个枚举的全部取值（Size 4 值 × Direction 2 值 × Wrap 2 值 × Split null/string/object 3 态）+ ItemsSource 继承能力。

---

## 15. 迁移指南

### 从手写 Margin / StackPanel Spacing / UniformGrid 迁移

```xml
<!-- ❌ 旧代码：手写 Margin（每处都要改，易漂移） -->
<StackPanel Orientation="Horizontal">
  <Button Content="保存" Margin="0,0,16,0"/>
  <Button Content="取消" Margin="0,0,16,0"/>
  <Button Content="重置"/>
</StackPanel>

<!-- ✅ 新代码：AvSpace（间距集中声明，支持换行与分隔符） -->
<avspace:AvSpace Size="MD">
  <Button Content="保存"/>
  <Button Content="取消"/>
  <Button Content="重置"/>
</avspace:AvSpace>
```

| 场景 | 旧方案 | AvSpace |
|------|--------|---------|
| 统一间距 | 每个子元素手写 Margin | `Size` 四档集中声明 |
| 换行 | `WrapPanel`（无统一间距语义） | `Wrap=true`（行内/行间间距一致） |
| 分隔符 | 手工插入 `TextBlock`/`Border`（含末项处理） | `Split` 自动注入（末项自动隐藏） |
| 方向 | 换用不同面板 | `Direction` 一键切换 |

### 从 Ant Design Space / Element Plus Space 迁移

| Ant Design | Element Plus | AvSpace |
|------------|--------------|---------|
| `size="small/middle/large"` | `size`（8/16/24） | `Size`：XS/SM/MD/LG（4/8/16/24，XS 为新增紧凑档） |
| `direction="horizontal/vertical"` | `direction` | `Direction` |
| `wrap` | `wrap` | `Wrap` |
| `split`（ReactNode，默认不渲染） | `split` / `spacer` | `Split`（object?，null 不用） |
| 子元素 | 默认插槽 | XAML 声明式 / `ItemsSource` + `ItemTemplate` |

---

## 16. 常见问题与已知限制

### Q1：想要 4 档之外的自定义间距？

两档之间取近似档位 + 子元素自身 `Margin` 微调；或直接修改 `Av.Double.Space.Size*` 令牌（影响全局）。v1 不提供"任意值间距"属性（与 antd 一致，antd 也仅三档）。

### Q2：Split 能放控件（如图标 Path）吗？

可以，但注意 Avalonia **单父限制**：同一个 `Control` 实例不能同时挂到多个容器。v1 规则：
- `string` / 值类型 / 简单内容 → 每个间隙各渲染一份（推荐，如 `"|"`、`"/"`）
- `Control` 实例（如 `Path`）→ 仅当元素数 ≤ 2（只产生 1 个间隙）时安全；多元素场景**需自行在 `ItemTemplate` 中实现分隔符**或改用 `string`

### Q3：换行时行间距是多少？能单独调吗？

行间距 = 行内间距 = 当前 `Size` 档位值（§8.2）。v1 不提供独立行间距属性（Element Plus 同样不提供）；需要区分时建议改用 `WrapPanel` + 子元素 Margin。

### Q4：支持数据绑定集合吗？

支持。`AvSpace : ItemsControl`，`ItemsSource` + `ItemTemplate` 直接可用（§2.3、Demo 区 8）。

### Q5：和 StackPanel 有什么区别？

`StackPanel` 只提供方向；`AvSpace` 在此之上提供：统一间距档位（令牌驱动、可主题化）、换行（行间/行内间距一致）、分隔符自动注入（含末项隐藏）、四档尺寸。分隔符与换行是 StackPanel 需要大量手写代码才能实现的。

### 已知限制（v1）

| # | 限制 | 说明 / 后续 |
|---|------|-------------|
| 1 | 无任意值间距属性 | 4 档 + 子元素 Margin 替代；需要时新增 `Spacing`（double）属性 |
| 2 | `Split` 传 `Control` 实例受单父限制 | 多间隙场景建议 string / 值类型（Q2）；需要复杂分隔符时可在 `ItemTemplate` 内自行实现 |
| 3 | 无独立行间距 | 行间距恒等于行内间距（Q3） |
| 4 | 容器重建无焦点恢复 | `Items` 变化重建容器时，若聚焦元素被移除，焦点行为走框架默认（§10） |
| 5 | 无间距动画 | 布局变化瞬时生效；需要动画时补充 `Av.Duration.Space.*` 令牌（§12.4） |

---

## 17. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.0 | 2026-08-12 | 初始文档（Task F3.1 文档部分）：4 属性 / 2 枚举 / 无事件 / 6 令牌（1 画刷 + 5 double）/ 8 伪类 / 12 测试用例 / 8 Demo 区 |
