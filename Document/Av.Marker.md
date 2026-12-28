# Av.Marker 组件文档（Tag / Badge / Avatar 三合一）

> **文档版本**: v1.0.0
> **创建日期**: 2026-08-12
> **状态**: 规划中（Task F2.1，文档即需求）
> **相关任务**: `组件开发后续计划.md` § Phase F · 组件 F2 · Task F2.1 ~ F2.3
> **参考蓝本**: [Av.Steps.md](./Av.Steps.md) / [Av.Progress.md](./Av.Progress.md) / [Av.Dropdown.md](./Av.Dropdown.md)
> **主题依据**: [主题系统-通用组件规则.md](./主题系统-通用组件规则.md)（GenericComponentBrushRule 命名约定自动推导，**无需手写 Rule**）

> ⚠️ **本文档为需求文档（先文档后代码）**：`Av.Marker` 组件尚未实现，F2.2 / F2.3 将完全按本文档实现控件 + 主题 + Demo。文中所有属性/枚举/事件/令牌/伪类/推导规则即为验收标准。文档中所有画刷键均按通用组件规则自动推导，**本组件不需要写 SemanticRule**（唯一可选特例见 §13.4，供开发 Agent 决定）。

---

## 目录

1. [概述](#1-概述)
2. [属性列表](#2-属性列表)
3. [枚举类型](#3-枚举类型)
4. [路由事件](#4-路由事件)
5. [派生属性与联动](#5-派生属性与联动)
6. [主题资源令牌](#6-主题资源令牌)
7. [模板结构](#7-模板结构)
8. [伪类映射](#8-伪类映射)
9. [主题 token（tag.toml / badge.toml / avatar.toml）](#9-主题-token)
10. [Size 规格](#10-size-规格)
11. [Badge 定位方案（OnHost 附加属性）](#11-badge-定位方案onhost-附加属性)
12. [Tag 彩色外观合成规则](#12-tag-彩色外观合成规则)
13. [Avatar 随机底色](#13-avatar-随机底色)
14. [键盘交互与焦点链](#14-键盘交互与焦点链)
15. [无障碍（Accessibility）](#15-无障碍accessibility)
16. [组合场景](#16-组合场景)
17. [单元测试矩阵](#17-单元测试矩阵)
18. [Demo 区规划](#18-demo-区规划)
19. [迁移指南](#19-迁移指南)
20. [常见问题与已知限制](#20-常见问题与已知限制)
21. [版本历史](#21-版本历史)

---

## 1. 概述

`Av.Marker` 程序集提供**三个展示类原子控件**（Task F2.1 三合一），共享 `Av.Marker` 项目与 `Av.Marker.Controls` 命名空间：

- **`AvTag`**：标签。轻量内容标记（状态/分类/筛选项），支持实底/描边/淡底三种变体、四档尺寸、任意颜色、可关闭。
- **`AvBadge`**：徽标。挂载在宿主右上角的小标记（计数/圆点/文本），支持数字上限截断（`99+`）、纯圆点模式、位置偏移；既可包裹内容独立使用，也可通过**附加属性 `AvBadge.OnHost`** 挂到任意 `Control` 上。
- **`AvAvatar`**：头像。图片/文字/图标三种内容模式，圆形/方形两种形状，四档尺寸，文字头像按**确定性哈希**从内置色板取底色。

### 核心能力

- **AvTag**：`Variant(Solid/Outline/Soft)` × `Size(XS/SM/MD/LG)` 全组合；`Color` 支持任意画刷（主题色通过 `{DynamicResource Av.Brush.Primary.500}` 等键引用）；`IsClosable` 提供可聚焦关闭按钮 + `Closed` 路由事件
- **AvBadge**：`Max` 数字截断（`Value=100, Max=99 → "99+"`）；`Dot` 纯圆点模式；`OnHost` 附加属性经 **AdornerLayer** 挂到任意控件右上角（推荐方案，§11）；`Offset` 精确微调位置
- **AvAvatar**：`Source`（图片）/ `Icon`（几何）/ `Text`（文字首字符）三模式，优先级 `Source > Icon > Text`；`Shape(Circle/Square)`；`Color` 覆盖底色
- **主题自动推导**：全部画刷键遵循 `GenericComponentBrushRule` 命名约定（`Av.Brush.Tag.*` / `Av.Brush.Badge.*` / `Av.Brush.Avatar.*`），**无需手写 Rule**；F2.2 / F2.3 只需「模板 `DynamicResource` 引用 + 三个 toml 声明 + keys.toml include」
- **主题动态切换**：所有画刷/尺寸/动画通过 `DynamicResource` 引用，支持 Light/Dark 热切换
- **组件内置逻辑**（不走主题）：`Color` 非空时的彩色外观合成（§12）、Avatar 随机底色内置色板（§13）——这两处是**组件功能语义**而非主题语义，文档已给出完整规则供实现 Agent 直接照做

### 视觉概览

```
AvTag（Solid 主色默认 / Outline / Soft）：
  ┌────────┐   ┌────────┐   ┌────────┐
  │ 进行中  │   │ 草稿   │   │ 已完成  │
  └────────┘   └────────┘   └────────┘
  Solid 实底     Outline 描边   Soft 淡底+细边

AvBadge（独立包裹 / OnHost 附加）：
  ┌──────────────┐      ┌───────────┐
  │ [按钮]  ⑮    │      │  [🔔]     │ ← Badge.OnHost 挂按钮/图标
  └──────────────┘      └───────────┘
    徽标中心锚定右上角、半身外溢        Dot 模式：小圆点

AvAvatar（图片 / 文字 / 图标）：
  ┌────┐  ┌────┐  ┌────┐
  │ ▓▓ │  │ 张 │  │ ▶  │
  └────┘  └────┘  └────┘
  Source    Text      Icon
  （首字符 + 哈希色板）
```

### 与计划文档的差异说明

`组件开发后续计划.md` F2.1 目标描述为「`AvTag`（Content/Color/IsClosable/Variant/Size）、`AvBadge`（Value/Max/Dot/Color/Offset/OnHost）、`AvAvatar`（Source/Text/Icon/Size/Shape/Color）」。本文档按任务要求细化：

- **AvBadge 增加继承属性 `Content`**（继承 `ContentControl`，独立包裹用法需要承载宿主内容，§2.2）
- **AvBadge 增加派生只读属性 `DisplayText` / `IsEmpty`**（§5）
- **AvBadge 增加 4 个附加配置属性** `HostMax` / `HostDot` / `HostColor` / `HostOffset`（与 `OnHost` 配套，§2.3）
- **`Color` 统一为 `IBrush?`**：`null` → 主题令牌默认；非 `null` → 组件运行时合成彩色外观（§12），主题色通过现有 `Av.Brush.<调色板>.<色阶>` 键（`DirectBrushVariantRule` 处理）以 `DynamicResource` 引用
- **三控件共用项目 `Av.Marker`**（Task F2.2 指定 `Av.Marker/Controls/`），主题分文件分 toml（§9）

---

## 2. 属性列表

### 2.1 AvTag 控件属性（StyledProperty）

`AvTag` 继承自 `TemplatedControl`，命名空间 `Av.Marker.Controls`。

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Content` | `object?` | `null` | 标签内容（文本或任意内容），由 `PART_Content`（ContentPresenter）呈现。`string` 直接显示文本；复杂对象按默认模板呈现。为 `null` 时标签为空胶囊（仍占位） |
| `Color` | `IBrush?` | `null` | **颜色覆盖画刷**。`null` → 使用主题令牌默认外观（Solid=主色实底 / Outline、Soft=中性，§6.1）。非 `null` → 按变体合成彩色外观（§12）：Solid 实底填 `Color`、Outline 描边与文字用 `Color`、Soft 以 `Color` 低透明度叠加。主题色引用方式：`Color="{DynamicResource Av.Brush.Primary.500}"`（`Error.500` / `Success.500` / `Warning.500` / `Info.500` 同理）或任意 `IBrush`。**影响范围**：背景/边框/文字色整体 |
| `IsClosable` | `bool` | `false` | 是否显示关闭按钮（`PART_CloseButton`）。`true` → 显示 ✕ 按钮，Tab 可聚焦，Enter/Space/点击触发 `Closed` 路由事件（§4）。**影响范围**：模板元素可见性 + `:closable` 伪类 + 键盘可达性 |
| `Variant` | `TagVariant` | `Solid` | 视觉变体：Solid（实底）/ Outline（描边）/ Soft（淡底+细边）。**影响范围**：背景/边框/文字的组合方式（§12 彩色合成 + §8.1 伪类） |
| `Size` | `TagSize` | `MD` | 尺寸档位：XS / SM / MD / LG，联动高度/字号/关闭图标尺寸/水平内边距（§10.1）。**影响范围**：`PART_Root` 高度与内边距、`PART_Content` 字号、`PART_CloseButton` 图标尺寸（`:size-*` 伪类驱动） |

> **属性联动**：`IsClosable` 变化 → 刷新 `:closable` 伪类 + 切换 `PART_CloseButton` 可见性；`Variant` / `Size` / `Color` 变化 → 刷新对应伪类并（彩色模式）重算合成画刷（§12.4）。

### 2.2 AvBadge 控件属性（StyledProperty）

`AvBadge` 继承自 `ContentControl`（默认 `ContentProperty` 即 `Content`），命名空间 `Av.Marker.Controls`。

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Content` | `object?`（继承 `ContentControl`） | `null` | 被包裹的宿主内容（独立包裹用法：`<AvBadge Value="5"><Button/></AvBadge>`）。`OnHost` 附加模式下该属性为 `null`，徽标内容来自 `OnHost` 值（§11.3） |
| `Value` | `object?` | `null` | 徽标内容（数字/文本/任意对象）。**数值型且 `> Max` → 显示 `"{Max}+"`；非数值 → 原样 `ToString()` 显示**；`null` 或空字符串 → 徽标隐藏（`IsEmpty=true`）。数字 `0` 正常显示为 "0"（不隐藏）。**影响范围**：`DisplayText` 派生值 + `:has-value` 伪类 + `PART_Badge` 可见性 |
| `Max` | `int` | `99` | 数字上限（`overflowCount` 语义）。仅对可解析为数值的 `Value` 生效；`Value > Max` 时显示 `"{Max}+"`（如 "99+"）。**`Max < 1` 按 `1` 处理**（任何正数显示 "1+"，避免除零/负上限）。**影响范围**：`DisplayText` 截断逻辑 |
| `Dot` | `bool` | `false` | 纯圆点模式。`true` → 隐藏 `Value`（忽略 `Max`），显示小圆点（`Av.Brush.Badge.Dot.Fill`，直径 `Av.Double.Badge.Dot.Size`）。**影响范围**：`PART_Text` 可见性 + `:dot` 伪类 |
| `Color` | `IBrush?` | `null` | **颜色覆盖画刷**。`null` → `Av.Brush.Badge.Fill`（主色底）+ `Av.Brush.Badge.Check`（白字）。非 `null` → 直接作为徽标底色（文字保持 `Badge.Check` 白字；若 `Color` 为浅色导致对比度不足，文字自动切换为 `Badge.Foreground` 深色，规则同 §12.2 亮度判定）。**影响范围**：徽标底色 + 文字色 |
| `Offset` | `Point` | `(0, 0)` | 徽标相对宿主右上角锚点的位置偏移（正 `X` 右移、正 `Y` 下移）。独立模式与 `OnHost` 模式语义一致（§11.4）。**影响范围**：徽标定位 |

> **属性联动**：`Value` / `Max` 变化 → 重算 `DisplayText` 并刷新 `PART_Text`；`Dot` 变化 → 刷新 `:dot` 伪类与文本可见性；`Value` 空态 → `PART_Badge` 隐藏。

### 2.3 AvBadge 附加属性（宿主 `Control` 上，静态类 `AvBadge`）

> 用于「挂到任意控件」场景（§11）。宿主无需任何模板配合，`AvBadge` 静态类内部经 `AdornerLayer` 自动挂载/卸载徽标实例。

| 附加属性名 | 类型 | 默认值 | 说明 |
|------------|------|--------|------|
| `OnHost` | `object?` | `null` | **徽标启用开关 + 内容值**。`null` → 未启用；非 `null` → 在宿主右上角悬挂徽标，**该值即徽标内容**（数字/文本，与 `Value` 语义相同，走同一截断逻辑）。宿主挂载到可视树后自动创建装饰器（§11.3） |
| `HostMax` | `int` | `99` | 附加模式的数字上限（等价控件 `Max`） |
| `HostDot` | `bool` | `false` | 附加模式的纯圆点开关（等价控件 `Dot`） |
| `HostColor` | `IBrush?` | `null` | 附加模式的颜色覆盖（等价控件 `Color`） |
| `HostOffset` | `Point` | `(0, 0)` | 附加模式的位置偏移（等价控件 `Offset`） |

> XAML 用法（`xmlns:badge="using:Av.Marker.Controls"`）：
>
> ```xml
> <Button Content="消息" badge:AvBadge.OnHost="{Binding UnreadCount}"
>         badge:AvBadge.HostMax="99" badge:AvBadge.HostColor="{DynamicResource Av.Brush.Error.500}"/>
> <Button Content="通知" badge:AvBadge.OnHost="true" badge:AvBadge.HostDot="true"/>
> ```
>
> 5 个附加属性为**整组生效**：任一 `Host*` 配置属性变化都会更新既有徽标实例（不重建）；`OnHost` 置 `null` → 卸载徽标（§11.5 生命周期）。

### 2.4 AvAvatar 控件属性（StyledProperty）

`AvAvatar` 继承自 `TemplatedControl`，命名空间 `Av.Marker.Controls`。

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Source` | `IImage?` | `null` | 图片头像。**内容优先级最高**（`Source > Icon > Text`）。非 `null` 时显示 `PART_Image`（图片按 `Stretch=UniformToFill` 填满圆形/方形容器并裁剪）。**影响范围**：`:has-source` 伪类 + 内容元素可见性 |
| `Icon` | `Geometry?` | `null` | 图标头像（`Geometry` 路径）。`Source` 为 `null` 时生效，显示 `PART_Icon`（Path，填充 `Av.Brush.Avatar.Icon`）。**影响范围**：`:has-icon` 伪类 + 内容元素可见性 |
| `Text` | `object?` | `null` | 文字头像。`Source` / `Icon` 均 `null` 时生效，显示 **`Text.ToString()` 的首字符**（`"张三" → "张"`）。取首字符规则见 §2.4 注。**影响范围**：`:has-text` 伪类 + 内容元素可见性 + 随机底色哈希输入 |
| `Size` | `AvatarSize` | `MD` | 尺寸档位：XS / SM / MD / LG，联动容器直径/字号/图标尺寸（§10.3）。**影响范围**：`PART_Root` 宽高（`:size-*` 伪类驱动） |
| `Shape` | `AvatarShape` | `Circle` | 形状：Circle（`CornerRadius=9999`）/ Square（`Av.Corner.Avatar.Corner`，默认 6）。**影响范围**：`PART_Root` 圆角（`:shape-*` 伪类驱动） |
| `Color` | `IBrush?` | `null` | **底色覆盖画刷**。`null` → 文字模式按文本**确定性哈希**取内置色板（§13）；图标/默认模式用 `Av.Brush.Avatar.Background`。非 `null` → 直接作为底色（文字亮度判定同 §12.2）。**影响范围**：容器底色 + 文字色 |

> **取首字符规则（实现要点）**：`var s = Text?.ToString();` 若 `string.IsNullOrEmpty(s)` → 无文字（`:has-text` 不生效）；否则 `PART_Text.Text = s[..1]`（v1 取首个 UTF-16 code unit；代理对 emoji 会截半，属已知限制，§20）。字号随 `Size` 档位（§10.3）。
>
> **内容优先级（实现要点）**：`Source != null` → 显示图片；否则 `Icon != null` → 显示图标；否则 `Text` 非空 → 显示文字；三者皆空 → 空容器（显示底色，`:has-source/:has-icon/:has-text` 均不生效）。

### 2.5 使用示例

```xml
<!-- AvTag：主题色 + 可关闭 -->
<StackPanel Orientation="Horizontal" Spacing="8">
  <avtag:AvTag Content="进行中" Color="{DynamicResource Av.Brush.Primary.500}"/>
  <avtag:AvTag Content="草稿" Variant="Outline" Color="{DynamicResource Av.Brush.Neutral.600}"/>
  <avtag:AvTag Content="错误" Variant="Soft" Color="{DynamicResource Av.Brush.Error.500}"/>
  <avtag:AvTag Content="可关闭" IsClosable="True" Closed="OnTagClosed"/>
</StackPanel>

<!-- AvBadge：独立包裹用法 -->
<avbadge:AvBadge Value="{Binding CartCount}" Max="99">
  <Button Content="购物车"/>
</avbadge:AvBadge>

<!-- AvBadge：附加属性挂宿主（无需包裹，任意 Control） -->
<Button Content="消息" avbadge:AvBadge.OnHost="{Binding Unread}" avbadge:AvBadge.HostMax="99"/>

<!-- AvAvatar：三种内容模式 -->
<avavatar:AvAvatar Text="张三"/>
<avavatar:AvAvatar Source="{Binding UserPhoto}"/>
<avavatar:AvAvatar Icon="{DynamicResource IconUser}" Shape="Square"/>
<avavatar:AvAvatar Text="李四" Color="{DynamicResource Av.Brush.Success.500}" Size="LG"/>
```

---

## 3. 枚举类型

全部位于 `Av.Marker.Enums`。

### 3.1 TagSize

```csharp
/// <summary>
/// 标签尺寸档位（联动高度/字号/关闭图标/内边距，§10.1）。
/// </summary>
public enum TagSize
{
    /// <summary>特小：高 18，字号 11</summary>
    XS,
    /// <summary>小：高 22，字号 12</summary>
    SM,
    /// <summary>中（默认）：高 26，字号 13</summary>
    MD,
    /// <summary>大：高 32，字号 15</summary>
    LG
}
```

### 3.2 TagVariant

```csharp
/// <summary>
/// 标签视觉变体。
/// </summary>
public enum TagVariant
{
    /// <summary>实底：背景填满（默认主色实底 + 白字；彩色时背景 = Color）</summary>
    Solid,
    /// <summary>描边：透明底 + 边框（彩色时边框/文字 = Color）</summary>
    Outline,
    /// <summary>淡底：浅色底 + 细边（彩色时 Color 低透明度合成）</summary>
    Soft
}
```

### 3.3 AvatarSize

```csharp
/// <summary>
/// 头像尺寸档位（联动容器直径/字号/图标尺寸，§10.3）。
/// </summary>
public enum AvatarSize
{
    /// <summary>特小：直径 24</summary>
    XS,
    /// <summary>小：直径 32</summary>
    SM,
    /// <summary>中（默认）：直径 40</summary>
    MD,
    /// <summary>大：直径 48</summary>
    LG
}
```

### 3.4 AvatarShape

```csharp
/// <summary>
/// 头像形状。
/// </summary>
public enum AvatarShape
{
    /// <summary>圆形（CornerRadius = 9999）</summary>
    Circle,
    /// <summary>方形（圆角 = Av.Corner.Avatar.Corner，默认 6）</summary>
    Square
}
```

---

## 4. 路由事件

仅 `AvTag` 定义路由事件；`AvBadge` / `AvAvatar` 为纯状态驱动，**无任何路由事件**（数字/文本变化直接绑定 `Value` / `Text` 等属性即可）。

### 4.1 Tag.Closed

| 项 | 值 |
|----|-----|
| 事件名 | `Closed` |
| 路由策略 | Bubble |
| 事件数据类型 | `RoutedEventArgs`（不携带额外数据） |
| 声明 | `public static readonly RoutedEvent<RoutedEventArgs> ClosedEvent = RoutedEvent.Register<RoutedEventArgs>("Closed", RoutingStrategies.Bubble, typeof(AvTag));` |

**触发时机**：`IsClosable = true` 时，用户点击 `PART_CloseButton`（鼠标/触摸），或键盘聚焦该按钮后按 `Enter` / `Space`（§14）。

**触发后行为（实现要点，按序）**：

1. 触发 `Closed` 路由事件（Bubble）；
2. **若业务方在事件处理中设置 `e.Handled = true`** → 控件不做自动移除（业务自行管理标签生命周期）；
3. 否则控件尝试**从逻辑父级自动移除**：`(this as Control).DetachFromLogicalParent()`（挂于 StackPanel / ItemsControl / Grid 等容器时有效）；
4. 若移除失败（如标签是窗口/页面直接子级等无逻辑父场景）→ 兜底 `IsVisible = false`。

> 与 Ant Design Tag `onClose` 语义对齐：Ant 由业务在 `onClose` 里自行移除标签；本组件「默认自动移除 + `Handled` 可接管」兼顾开箱即用与可控性。**不要**依赖父容器对子级移除事件做额外处理。

---

## 5. 派生属性与联动

### 5.1 AvBadge 只读派生属性（DirectProperty）

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `DisplayText` | `string` | 徽标显示文本（`PART_Text.Text` 数据源）。计算规则见 5.2。任何相关输入变化（`Value` / `Max`）即重算 |
| `IsEmpty` | `bool` | 徽标是否为空态：`Value` 为 `null` 或 `ToString()` 后为空字符串 → `true`（`PART_Badge` 隐藏，`:has-value` 伪类移除）。数字 `0` 不是空态 |

### 5.2 DisplayText 计算规则（实现要点，伪代码）

```csharp
// Max 有效范围钳制
int effectiveMax = Math.Max(Max, 1);

// 数值判定：Value 为数值类型（int/long/double/decimal 等 IConvertible 数值）
// 或 string 且 double.TryParse 成功（InvariantCulture，允许小数/负数）
if (TryParseNumeric(Value, out double numeric))
{
    return numeric > effectiveMax ? $"{effectiveMax}+" : Value.ToString()!;
}
return Value?.ToString() ?? string.Empty;   // 非数值：原样显示；null → 空
```

| 输入 | 输出 |
|------|------|
| `Value = null` | `""`（徽标隐藏） |
| `Value = 5` | `"5"` |
| `Value = 100, Max = 99` | `"99+"` |
| `Value = 1.5, Max = 99` | `"1.5"`（小数不截断，仅比较数值） |
| `Value = -5, Max = 99` | `"-5"`（负数正常显示） |
| `Value = 1, Max = 0` | `"1+"`（`Max < 1` 按 1 处理） |
| `Value = "新"` | `"新"`（非数值原样） |
| `Value = "12", Max = 10` | `"10+"`（可解析字符串参与截断） |
| `Value = 0` | `"0"`（数字 0 非空态） |

> **实现提示**：`TryParseNumeric` 对 `Value` 为数值类型直接 `Convert.ToDouble`（catch 溢出/非数值型），为 `string` 用 `double.TryParse(Value, NumberStyles.Float, CultureInfo.InvariantCulture, out _)`；其余类型返回 false。`DisplayText` 使用 `DirectProperty` 注册（只读派生）。

### 5.3 联动汇总

| 控件 | 输入属性 | 派生/联动 |
|------|----------|-----------|
| AvTag | `Variant` / `Size` / `Color` / `IsClosable` | 伪类刷新 + 彩色合成重算（§12.4） |
| AvBadge | `Value` / `Max` | `DisplayText` / `IsEmpty` 重算 + `:has-value` 刷新 |
| AvBadge | `Dot` / `Color` / `Offset` | 伪类 / 画刷 / 定位刷新 |
| AvAvatar | `Source` / `Icon` / `Text` | `:has-*` 内容模式伪类 + 内容元素可见性 + 色板哈希（Text 模式） |

---

## 6. 主题资源令牌

> **本组件不写 SemanticRule**。全部画刷由 `GenericComponentBrushRule` 按命名约定自动推导（§3 映射推导表），F2.2 / F2.3 只需：① 模板 `DynamicResource` 引用；② `Themes/tokens/tag.toml` + `badge.toml` + `avatar.toml` 声明 + `keys.toml` include。下表「推导」列标注命中的规则分支（Light 默认 / Dark 默认取该分支标准色阶）。

### 6.1 Tag 画刷令牌（Av.Brush.Tag.*，6 个）

| 令牌键 | 推导依据（命中分支） | Light 默认 | Dark 默认 | 用途 |
|--------|----------------------|-----------|----------|------|
| `Tag.Solid.Fill` | 含 `Fill` → 主色 | `palette:Primary:500` | `palette:Primary:400` | **Solid 变体默认底色**（主色实底，§1 生态对齐） |
| `Tag.Solid.Check` | 含 `Check` → 浅色前景 | `palette:Neutral:50` | `palette:Neutral:50` | Solid 实底上的白色文字（默认主色底 / 彩色暗底共用，§12.2） |
| `Tag.Background` | 含 `Background` → 中性容器 | `#FFFFFF` | `palette:Neutral:800` | Soft 变体默认淡底（彩色 Soft 的合成基底，§12.2） |
| `Tag.Border` | 含 `Border` → 中性边框 | `palette:Neutral:300` | `palette:Neutral:600` | Outline 默认边框 / Soft 细边 / 彩色模式的亮度对比底（§12.2） |
| `Tag.Foreground` | 含 `Foreground` → 主要文字 | `palette:Neutral:900` | `palette:Neutral:50` | 默认文字色 / 彩色**亮底**上的深色文字（§12.2） |
| `Tag.Close.Icon` | 含 `Icon` → 中性图标 | `palette:Neutral:300` | `palette:Neutral:600` | 关闭按钮 ✕ 图标色（hover 用 Opacity 反馈，无需独立键，§8.1） |

### 6.2 Tag 尺寸令牌（Av.Double.Tag.*，20 个）

| 令牌键 | 默认值 | 说明 |
|--------|--------|------|
| `Tag.HeightXS` | 18 | 标签高度（XS） |
| `Tag.HeightSM` | 22 | 标签高度（SM） |
| `Tag.HeightMD` | 26 | 标签高度（MD，默认） |
| `Tag.HeightLG` | 32 | 标签高度（LG） |
| `Tag.FontSizeXS` | 11 | 内容字号（XS） |
| `Tag.FontSizeSM` | 12 | 内容字号（SM） |
| `Tag.FontSizeMD` | 13 | 内容字号（MD，默认） |
| `Tag.FontSizeLG` | 15 | 内容字号（LG） |
| `Tag.Close.IconXS` | 10 | 关闭图标尺寸（XS） |
| `Tag.Close.IconSM` | 12 | 关闭图标尺寸（SM） |
| `Tag.Close.IconMD` | 14 | 关闭图标尺寸（MD，默认） |
| `Tag.Close.IconLG` | 16 | 关闭图标尺寸（LG） |
| `Tag.PaddingHXS` | 6 | 水平内边距（XS） |
| `Tag.PaddingHSM` | 8 | 水平内边距（SM） |
| `Tag.PaddingHMD` | 10 | 水平内边距（MD，默认） |
| `Tag.PaddingHLG` | 12 | 水平内边距（LG） |
| `Tag.GapXS` | 4 | 内容与关闭按钮间距（XS/SM） |
| `Tag.GapSM` | 4 | 内容与关闭按钮间距（SM） |
| `Tag.GapMD` | 6 | 内容与关闭按钮间距（MD，默认） |
| `Tag.GapLG` | 6 | 内容与关闭按钮间距（LG） |

### 6.3 Tag 其他令牌（4 个）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Corner.Tag.Corner` | Corner（radius） | `4` | 标签圆角（胶囊感，Ant 默认小圆角） |
| `Av.Thickness.Tag.Border` | Thickness | `1` | 标签边框厚度（Outline / Soft 使用） |
| `Av.Duration.Tag.StateChange` | Duration | `0:0:0.150` | 状态/颜色过渡时长（hover、彩色切换） |
| `Av.Easing.Tag.StateChange` | Easing | `CubicOut` | 状态/颜色过渡缓动 |

> Tag 令牌合计：**6 画刷 + 20 尺寸 + 1 圆角 + 1 厚度 + 1 时长 + 1 缓动 = 30 个**。

### 6.4 Badge 画刷令牌（Av.Brush.Badge.*，4 个）

| 令牌键 | 推导依据（命中分支） | Light 默认 | Dark 默认 | 用途 |
|--------|----------------------|-----------|----------|------|
| `Badge.Fill` | 含 `Fill` → 主色 | `palette:Primary:500` | `palette:Primary:400` | 计数徽标默认底色（**主色**；要红色用 `Color="{DynamicResource Av.Brush.Error.500}"`，§20 Q3） |
| `Badge.Check` | 含 `Check` → 浅色前景 | `palette:Neutral:50` | `palette:Neutral:50` | 徽标内文字（白字，彩色底上的浅色前景） |
| `Badge.Dot.Fill` | 含 `Fill` → 主色（**Fill 行先于 Dot 行命中**） | `palette:Primary:500` | `palette:Primary:400` | Dot 模式圆点色 |
| `Badge.Border` | 含 `Border` → 中性边框 | `palette:Neutral:300` | `palette:Neutral:600` | 徽标与宿主之间的分离描边（OnHost 模式 2px） |

> ⚠️ **命名避坑（F2.2 / F2.3 必须遵守）**：Dot 圆点键**必须**命名为 `Badge.Dot.Fill`（含 `Fill` → 主色）；**切勿**命名 `Badge.Dot`（无后缀）——该键命中「含 `Thumb`、`Dot` 或 `Check` → `Neutral:50`」分支，会被推导为**白色圆点**（不可见）。同理徽标文字键必须用 `Badge.Check`（白色前景），**切勿**用 `Badge.Foreground`（→ 主要文字深色，在彩色底上看不清）。

### 6.5 Badge 尺寸/厚度/圆角令牌（6 个）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Double.Badge.Height` | double | `16` | 计数徽标最小高度（内容更高时自适应撑高） |
| `Av.Double.Badge.FontSize` | double | `12` | 徽标内文字字号 |
| `Av.Double.Badge.Dot.Size` | double | `8` | Dot 模式圆点直径 |
| `Av.Double.Badge.PaddingX` | double | `6` | 徽标水平内边距（宽内容如 "99+" 自适应） |
| `Av.Thickness.Badge.Border` | Thickness | `2` | 徽标与宿主分离描边厚度（OnHost 模式） |
| `Av.Corner.Badge.Corner` | Corner（radius） | `9999` | 徽标圆角（胶囊） |

> Badge 令牌合计：**4 画刷 + 4 尺寸 + 1 厚度 + 1 圆角 = 10 个**。v1 无动画令牌（徽标挂载/卸载为瞬时行为，如需淡入可后续补充 `Av.Duration.Badge.Show`）。

### 6.6 Avatar 画刷令牌（Av.Brush.Avatar.*，4 个）

| 令牌键 | 推导依据（命中分支） | Light 默认 | Dark 默认 | 用途 |
|--------|----------------------|-----------|----------|------|
| `Avatar.Background` | 含 `Background` → 中性容器 | `#FFFFFF` | `palette:Neutral:800` | 图标模式/无内容模式默认底色（中性容器） |
| `Avatar.Check` | 含 `Check` → 浅色前景 | `palette:Neutral:50` | `palette:Neutral:50` | 色板底 / 彩色暗底上的白色文字（§12.2 亮度判定） |
| `Avatar.Foreground` | 含 `Foreground` → 主要文字 | `palette:Neutral:900` | `palette:Neutral:50` | 彩色**亮底**上的深色文字（§12.2） |
| `Avatar.Icon` | 含 `Icon` → 中性图标 | `palette:Neutral:300` | `palette:Neutral:600` | 图标模式图标色 |

### 6.7 Avatar 尺寸/圆角/厚度令牌（14 个）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Double.Avatar.SizeXS` | double | `24` | 容器直径（XS） |
| `Av.Double.Avatar.SizeSM` | double | `32` | 容器直径（SM） |
| `Av.Double.Avatar.SizeMD` | double | `40` | 容器直径（MD，默认） |
| `Av.Double.Avatar.SizeLG` | double | `48` | 容器直径（LG） |
| `Av.Double.Avatar.FontSizeXS` | double | `12` | 文字字号（XS） |
| `Av.Double.Avatar.FontSizeSM` | double | `14` | 文字字号（SM） |
| `Av.Double.Avatar.FontSizeMD` | double | `16` | 文字字号（MD，默认） |
| `Av.Double.Avatar.FontSizeLG` | double | `18` | 文字字号（LG） |
| `Av.Double.Avatar.IconSizeXS` | double | `14` | 图标尺寸（XS） |
| `Av.Double.Avatar.IconSizeSM` | double | `18` | 图标尺寸（SM） |
| `Av.Double.Avatar.IconSizeMD` | double | `22` | 图标尺寸（MD，默认） |
| `Av.Double.Avatar.IconSizeLG` | double | `26` | 图标尺寸（LG） |
| `Av.Corner.Avatar.Corner` | Corner（radius） | `6` | Square 形状圆角 |
| `Av.Thickness.Avatar.Border` | Thickness | `1` | 可选描边厚度（默认不启用描边，预留） |

> Avatar 令牌合计：**4 画刷 + 12 尺寸 + 1 圆角 + 1 厚度 = 18 个**。

### 6.8 令牌总量

| 控件 | 画刷 | 尺寸 | 圆角 | 厚度 | 时长 | 缓动 | 小计 |
|------|------|------|------|------|------|------|------|
| Tag | 6 | 20 | 1 | 1 | 1 | 1 | **30** |
| Badge | 4 | 4 | 1 | 1 | 0 | 0 | **10** |
| Avatar | 4 | 12 | 1 | 1 | 0 | 0 | **18** |
| **合计** | 14 | 36 | 3 | 3 | 1 | 1 | **58** |

> 验证方式：Debug 运行 Design 工程，`ThemeKeyAuditor` 会在启动时审计「模板引用 vs toml 声明」一致性；再人工切换 Light/Dark 目检各状态颜色（通用规则推导示例见 `主题系统-通用组件规则.md` §6 试点结果表）。

---

## 7. 模板结构

### 7.1 AvTag 模板

```
AvTag (TemplatedControl)
└── PART_Root (Border)                        ← 标签容器：CornerRadius=Av.Corner.Tag.Corner，
    │                                            背景/边框由 :variant-* 伪类 + 彩色合成驱动（§12）
    └── Grid (2 列：Auto, Auto)               ← 内容 + 关闭按钮
        ├── PART_Content (ContentPresenter)   ← Content；字号 = FontSizeMD（:size-* 覆盖），
        │                                        前景 = Tag.Foreground（彩色模式由代码设置）
        └── PART_CloseButton (Button)         ← 关闭按钮；IsVisible=IsClosable（:closable），
                                                └── Path（✕ 几何，Stroke=Tag.Close.Icon，
                                                    尺寸 = Close.IconMD，:size-* 覆盖）
```

- `PART_CloseButton` 必须为原生 `Button`（自带键盘 Enter/Space 触发 + 焦点态），样式内禁用默认背景（`Background=Transparent`、无边框），仅显示 ✕ 图标
- `PART_CloseButton` 与 `PART_Content` 间距 = `Tag.GapMD`（`:size-*` 覆盖）
- 关闭按钮图标几何：`M5,5 L11,11 M11,5 L5,11`（10×10 viewbox，StrokeThickness≈1.5，Round 端点），`Stretch=Uniform`

### 7.2 AvBadge 模板

```
AvBadge (ContentControl)
└── PART_Root (Grid)                          ← 透明根：内容 + 右上角徽标
    ├── PART_Content (ContentPresenter)       ← 被包裹内容（独立用法）；OnHost 模式为 null → 隐藏
    └── PART_Badge (Border)                   ← 徽标本体：Background=Badge.Fill（:dot 时 Dot.Fill），
        │                                         CornerRadius=Badge.Corner，BorderBrush=Badge.Border，
        │                                         BorderThickness=Badge.Border，
        │                                         定位：Grid 右上角锚点 + Offset（§11.4）
        └── PART_Text (TextBlock)             ← DisplayText；Foreground=Badge.Check，
                                                FontSize=Badge.FontSize，:dot 时隐藏
```

- `PART_Badge` 最小尺寸：`MinWidth=MinHeight=Av.Double.Badge.Height`，`Padding=(PaddingX, 0)`
- `:has-value` 伪类缺失（`IsEmpty`）时 `PART_Badge.IsVisible=false`；`:dot` 时隐藏 `PART_Text`、徽标退化为 `Dot.Size` 圆点
- 独立模式的「右上角锚定 + 半身外溢」由模板内布局完成（`HorizontalAlignment=Right` / `VerticalAlignment=Top` + 负 Margin，§11.4 公式）；`OnHost` 模式的定位由装饰器 + 代码完成（§11.3）

### 7.3 AvAvatar 模板

```
AvAvatar (TemplatedControl)
└── PART_Root (Border)                        ← 容器：W/H=SizeMD（:size-* 覆盖），
    │                                            圆角 = :shape-*（Circle→9999 / Square→Avatar.Corner），
    │                                            背景 = 色板/Color/Avatar.Background（§12/§13），
    │                                            溢出裁剪（ClipToBounds 或 CornerRadius 天然裁剪）
    ├── PART_Image (Image)                    ← Source；Stretch=UniformToFill，:has-source 显示
    ├── PART_Icon (Path)                      ← Icon；Fill=Avatar.Icon，尺寸=IconSizeMD（:size-*），
    │                                            水平/垂直居中，:has-icon 显示
    └── PART_Text (TextBlock)                 ← 首字符；FontSize=FontSizeMD（:size-*），
                                                水平/垂直居中，前景=Avatar.Check（色板/暗底）或
                                                Avatar.Foreground（亮底，§12.2），:has-text 显示
```

### 7.4 PART 常量定义

```csharp
// AvTag
public static class TagParts
{
    public const string Root = "PART_Root";
    public const string Content = "PART_Content";
    public const string CloseButton = "PART_CloseButton";
}

// AvBadge
public static class BadgeParts
{
    public const string Root = "PART_Root";
    public const string Content = "PART_Content";
    public const string Badge = "PART_Badge";
    public const string Text = "PART_Text";
}

// AvAvatar
public static class AvatarParts
{
    public const string Root = "PART_Root";
    public const string Image = "PART_Image";
    public const string Icon = "PART_Icon";
    public const string Text = "PART_Text";
}
```

---

## 8. 伪类映射

> 全部伪类使用**冒号前缀**（与 XAML 选择器语法一致），由代码 `UpdatePseudoClasses()` 维护（构造 + 相关属性变化时刷新）。`PART_CloseButton` 的 `:pointerover` / `:pressed` / `:focus-visible` 为 Button 内置，无需控件代码维护。

### 8.1 AvTag 伪类（9 个）

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:size-xs` | `Size == XS` | 高 18 / 字号 11 / 关闭图标 10 / 内边距 6 / 间距 4 |
| `:size-sm` | `Size == SM` | 高 22 / 字号 12 / 关闭图标 12 / 内边距 8 / 间距 4 |
| `:size-md` | `Size == MD` | 高 26 / 字号 13 / 关闭图标 14 / 内边距 10 / 间距 6 |
| `:size-lg` | `Size == LG` | 高 32 / 字号 15 / 关闭图标 16 / 内边距 12 / 间距 6 |
| `:variant-solid` | `Variant == Solid` | 实底：背景 = `Tag.Solid.Fill`（默认主色），文字 = `Tag.Solid.Check`，无边框 |
| `:variant-outline` | `Variant == Outline` | 描边：透明底，边框 = `Tag.Border`，文字 = `Tag.Foreground` |
| `:variant-soft` | `Variant == Soft` | 淡底：背景 = `Tag.Background`，细边 = `Tag.Border`，文字 = `Tag.Foreground` |
| `:closable` | `IsClosable == true` | 显示 `PART_CloseButton` |
| `:has-color` | `Color != null` | 彩色模式标记（States 中用于文字色/图标色微调；**主要画刷由代码合成，§12.3**） |

> 关闭按钮反馈（`:closable` 时）：`PART_CloseButton:pointerover` → Opacity 0.7（`Tag.StateChange` 过渡）；`:pressed` → Opacity 0.5。关闭按钮永远不显示自身背景。

### 8.2 AvBadge 伪类（3 个）

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:dot` | `Dot == true` | `PART_Badge` 退化为 `Dot.Size` 圆点（`Badge.Dot.Fill`），隐藏 `PART_Text` |
| `:has-value` | `!IsEmpty`（`Value` 非空） | 显示 `PART_Badge`（缺失时隐藏） |
| `:has-color` | `Color != null` | 彩色模式标记（徽标底色由代码直接设置，§12.3） |

### 8.3 AvAvatar 伪类（10 个）

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:size-xs` | `Size == XS` | 直径 24 / 字号 12 / 图标 14 |
| `:size-sm` | `Size == SM` | 直径 32 / 字号 14 / 图标 18 |
| `:size-md` | `Size == MD` | 直径 40 / 字号 16 / 图标 22 |
| `:size-lg` | `Size == LG` | 直径 48 / 字号 18 / 图标 26 |
| `:shape-circle` | `Shape == Circle` | `PART_Root` 圆角 9999 |
| `:shape-square` | `Shape == Square` | `PART_Root` 圆角 = `Avatar.Corner`（6） |
| `:has-source` | `Source != null` | 显示 `PART_Image`（隐藏 Icon/Text） |
| `:has-icon` | `Icon != null`（且 `Source == null`） | 显示 `PART_Icon`（隐藏 Image/Text） |
| `:has-text` | `Text` 非空（且 Source/Icon 均 null） | 显示 `PART_Text`（隐藏 Image/Icon） |
| `:has-color` | `Color != null` | 彩色模式标记（底色由代码直接设置） |

> 内容可见性也可由代码直接切换 `IsVisible`（`OnApplyTemplate` 与内容属性变化时维护）；推荐伪类 + States.axaml 选择器方案（与 Steps `:has-custom-icon` 同模式）。`AvTag` / `AvAvatar` 的 `:pointerover` 无交互反馈（纯展示，非按钮语义）；仅 `PART_CloseButton` 有悬停/按下反馈。

---

## 9. 主题 token

### 9.1 tag.toml 完整目标 TOML

```toml
# Themes/tokens/tag.toml
# Tag scoped visual states (Av.Brush.Tag.* / Av.Double.Tag.* / Av.Corner.Tag.* / Av.Thickness.Tag.* / Av.Duration.Tag.* / Av.Easing.Tag.*)

# ---- 画刷（6 个） ----
[[tokens]]
name = "Tag"
scoped = true
states = [
  # 实底（默认主色底 + 白字）
  "Solid.Fill",
  "Solid.Check",
  # 中性默认（Soft 淡底 / Outline 边框 / 默认文字）
  "Background",
  "Border",
  "Foreground",
  # 关闭按钮
  "Close.Icon"
]

# ---- 尺寸（20 个 double） ----
[[tokens]]
name = "Double"
kind = "double"
values = [
  "Tag.HeightXS=18",
  "Tag.HeightSM=22",
  "Tag.HeightMD=26",
  "Tag.HeightLG=32",
  "Tag.FontSizeXS=11",
  "Tag.FontSizeSM=12",
  "Tag.FontSizeMD=13",
  "Tag.FontSizeLG=15",
  "Tag.Close.IconXS=10",
  "Tag.Close.IconSM=12",
  "Tag.Close.IconMD=14",
  "Tag.Close.IconLG=16",
  "Tag.PaddingHXS=6",
  "Tag.PaddingHSM=8",
  "Tag.PaddingHMD=10",
  "Tag.PaddingHLG=12",
  "Tag.GapXS=4",
  "Tag.GapSM=4",
  "Tag.GapMD=6",
  "Tag.GapLG=6"
]

# ---- 圆角（1 个 radius） ----
[[tokens]]
name = "Corner"
kind = "radius"
values = ["Tag.Corner=4"]

# ---- 厚度（1 个 thickness） ----
[[tokens]]
name = "Thickness"
kind = "thickness"
values = ["Tag.Border=1"]

# ---- 动画时长（1 个 duration） ----
[[tokens]]
name = "Duration"
kind = "duration"
values = ["Tag.StateChange=0:0:0.150"]

# ---- 动画缓动（1 个 easing） ----
[[tokens]]
name = "Easing"
kind = "easing"
values = ["Tag.StateChange=CubicOut"]
```

### 9.2 badge.toml 完整目标 TOML

```toml
# Themes/tokens/badge.toml
# Badge scoped visual states (Av.Brush.Badge.* / Av.Double.Badge.* / Av.Thickness.Badge.* / Av.Corner.Badge.*)

# ---- 画刷（4 个） ----
[[tokens]]
name = "Badge"
scoped = true
states = [
  "Fill",        # 徽标底色（主色；Dot 圆点同源色阶）
  "Check",       # 徽标内文字（白）
  "Dot.Fill",    # Dot 模式圆点（含 Fill → 主色，勿命名为 "Dot"！见 §6.4 避坑）
  "Border"       # 与宿主分离描边
]

# ---- 尺寸（4 个 double） ----
[[tokens]]
name = "Double"
kind = "double"
values = [
  "Badge.Height=16",
  "Badge.FontSize=12",
  "Badge.Dot.Size=8",
  "Badge.PaddingX=6"
]

# ---- 厚度（1 个 thickness） ----
[[tokens]]
name = "Thickness"
kind = "thickness"
values = ["Badge.Border=2"]

# ---- 圆角（1 个 radius） ----
[[tokens]]
name = "Corner"
kind = "radius"
values = ["Badge.Corner=9999"]
```

### 9.3 avatar.toml 完整目标 TOML

```toml
# Themes/tokens/avatar.toml
# Avatar scoped visual states (Av.Brush.Avatar.* / Av.Double.Avatar.* / Av.Corner.Avatar.* / Av.Thickness.Avatar.*)

# ---- 画刷（4 个） ----
[[tokens]]
name = "Avatar"
scoped = true
states = [
  "Background",  # 图标/无内容模式默认底色（中性容器）
  "Check",       # 色板/暗底上的白色文字
  "Foreground",  # 彩色亮底上的深色文字（§12.2 亮度判定）
  "Icon"         # 图标模式图标色
]

# ---- 尺寸（12 个 double） ----
[[tokens]]
name = "Double"
kind = "double"
values = [
  "Avatar.SizeXS=24",
  "Avatar.SizeSM=32",
  "Avatar.SizeMD=40",
  "Avatar.SizeLG=48",
  "Avatar.FontSizeXS=12",
  "Avatar.FontSizeSM=14",
  "Avatar.FontSizeMD=16",
  "Avatar.FontSizeLG=18",
  "Avatar.IconSizeXS=14",
  "Avatar.IconSizeSM=18",
  "Avatar.IconSizeMD=22",
  "Avatar.IconSizeLG=26"
]

# ---- 圆角（1 个 radius） ----
[[tokens]]
name = "Corner"
kind = "radius"
values = ["Avatar.Corner=6"]

# ---- 厚度（1 个 thickness） ----
[[tokens]]
name = "Thickness"
kind = "thickness"
values = ["Avatar.Border=1"]
```

### 9.4 keys.toml 接入

在 `Themes/keys.toml` 的 include 区按字母顺序插入（avatar → badge → tag）：

```toml
#include "tokens/avatar.toml"
#include "tokens/badge.toml"
#include "tokens/tag.toml"
```

### 9.5 主题文件分层（F2.2 / F2.3）

| 文件 | 内容 |
|------|------|
| `Themes/Tag.Resources.axaml` | Tag 私有资源（如需尺寸别名/过渡 DSL；v1 可直接省并到 States） |
| `Themes/Tag.Template.axaml` | `AvTag` ControlTemplate（§7.1） |
| `Themes/Tag.States.axaml` | §8.1 全部伪类选择器（`/template/` 引用 PART 覆盖属性） |
| `Themes/Tag.Base.axaml` | 整合入口（引用 Template + States） |
| `Themes/Badge.Resources.axaml` | Badge 私有资源（同左） |
| `Themes/Badge.Template.axaml` | `AvBadge` ControlTemplate（§7.2） |
| `Themes/Badge.States.axaml` | §8.2 伪类选择器 |
| `Themes/Badge.Base.axaml` | 整合入口 |
| `Themes/Avatar.Resources.axaml` | Avatar 私有资源（同左） |
| `Themes/Avatar.Template.axaml` | `AvAvatar` ControlTemplate（§7.3） |
| `Themes/Avatar.States.axaml` | §8.3 伪类选择器 |
| `Themes/Avatar.Base.axaml` | 整合入口 |
| `Themes/Generic.axaml` | `avares://Av.Marker/Themes/*.Base.axaml` 三个引用（Avalonia 12 绝对 URI） |

### 9.6 动画接入

- Tag 状态/颜色过渡：`PART_Root` 的 `Background` / `BorderBrush`、`PART_Content` 的 `Foreground` 挂 `BrushTransition`（`Duration={DynamicResource Av.Duration.Tag.StateChange}`）
- `ReducedMotion`：`ThemeManager.MotionScale == 0` 时禁用过渡（框架统一处理，模板不得写死 `Duration="0:0:0.15"`）
- Badge / Avatar v1 无动画

---

## 10. Size 规格

### 10.1 AvTag 尺寸表

| Size | 高度 | 字号 | 关闭图标 | 水平内边距 | 内容↔关闭间距 |
|------|------|------|----------|------------|--------------|
| XS | 18 | 11 | 10 | 6 | 4 |
| SM | 22 | 12 | 12 | 8 | 4 |
| MD（默认） | 26 | 13 | 14 | 10 | 6 |
| LG | 32 | 15 | 16 | 12 | 6 |

- 高度由 `PART_Root` 的 `Height` 设定（非 MinHeight——标签固定高度，内容垂直居中）
- `PART_Content` 的 `FontSize` 与 `PART_CloseButton` 内 Path 的 `Width/Height` 随档位切换

### 10.2 AvBadge 尺寸（固定，无档位）

| 项 | 值 | 说明 |
|----|-----|------|
| 徽标最小高度 | 16 | `MinHeight`，内容更高时自适应 |
| 文字字号 | 12 | |
| Dot 直径 | 8 | |
| 水平内边距 | 6 | |
| 分离描边 | 2 | OnHost 模式 |

### 10.3 AvAvatar 尺寸表

| Size | 容器直径 | 文字字号 | 图标尺寸 |
|------|----------|----------|----------|
| XS | 24 | 12 | 14 |
| SM | 32 | 14 | 18 |
| MD（默认） | 40 | 16 | 22 |
| LG | 48 | 18 | 26 |

---

## 11. Badge 定位方案（OnHost 附加属性）

> 本章为 F2.2 的直接实现依据。核心问题：把徽标「挂到任意控件右上角」而不侵入宿主视觉树、不改变宿主布局。

### 11.1 方案对比与结论

| 方案 | 原理 | 优点 | 缺点 | 结论 |
|------|------|------|------|------|
| **AdornerLayer 装饰器** | `Avalonia.Controls.Primitives.AdornerLayer`：`AdornerLayer.GetAdornerLayer(host)` 找到宿主所在装饰层（位于 `TopLevel`），`Add(adorner, host)` 将徽标叠加在宿主上方 | 不侵入宿主视觉树；不影响宿主布局/测量；宿主移动/缩放时装饰层自动跟随重排；同一 `AdornerLayer` 可服务多个宿主 | 需要处理宿主未挂载/卸载时序（§11.5）；装饰器命中测试默认拦截指针（需 `IsHitTestVisible=false`） | ✅ **推荐** |
| 附加容器（包裹宿主） | 把宿主包进 Grid，徽标作兄弟元素 | 实现简单 | 必须改宿主父级（XAML 结构被破坏）；`ItemsControl` 等场景无法包裹；破坏逻辑树 | ❌ 不推荐 |
| `OverlayLayer` 手动叠加 | 挂到 `TopLevel.OverlayLayer`，代码手动同步位置 | 可控性强 | 需监听宿主 `Bounds` 变化手动重排，代码量大；与 Popup 的层叠关系需自行维护 | 备选（Adorner 不可用时） |

> 参考：`Av.Toast.md` §8.2 已提及「`AdornerLayer` 或 `OverlayLayer`」两条路径，本组件采用 AdornerLayer 为主方案。**实现时以 Avalonia 12.0.5 实测 API 为准**（命名空间若迁移，参照 `Avalonia 12 API 变更清单` 处理）。

### 11.2 AdornerLayer 定位原理

```
TopLevel
└── AdornerLayer（每 TopLevel 一个实例）
    ├── Adorner₁（宿主 A 的 AvBadge 实例，Arrange 区域 = 宿主 A bounds）
    └── Adorner₂（宿主 B 的 AvBadge 实例，Arrange 区域 = 宿主 B bounds）
```

- `AdornerLayer.GetAdornerLayer(Visual)` 返回宿主所属装饰层；装饰层将每个 adorner **按宿主 bounds 排布**（布局期自动跟随宿主移动/尺寸变化）
- `AvBadge` 作为 adorner 时其 `PART_Root` 铺满宿主 bounds（透明），`PART_Badge` 在内部锚定右上角 + `Offset`
- 宿主位于 Popup 内时，`GetAdornerLayer` 返回该 Popup 的独立装饰层，定位自动正确

### 11.3 挂载流程（实现要点）

```csharp
// 伪代码：AvBadge 静态类
static void OnHostChanged(Control host, object? oldValue, object? newValue)
{
    if (newValue == null)  { Unmount(host); return; }          // 卸载
    if (oldValue == null)  { TryMount(host, newValue); return; } // 首次挂载
    UpdateBadge(host);                                          // 值变化：更新既有徽标
}

void TryMount(Control host, object value)
{
    var layer = AdornerLayer.GetAdornerLayer(host);
    if (layer == null)
    {
        // 宿主尚未挂载可视树 → 延迟：订阅 host.AttachedToVisualTree（一次），挂载后重试
        return;
    }
    var badge = new AvBadge
    {
        Value = value,
        Max   = GetHostMax(host),
        Dot   = GetHostDot(host),
        Color = GetHostColor(host),
        Offset= GetHostOffset(host),
        IsHitTestVisible = false,        // 徽标不拦截宿主指针事件（设计约定，§20 Q6）
        Focusable = false
    };
    layer.Add(badge, host);              // AdornerLayer.Add(adorner, adornedElement)
    _badges[host] = badge;
}
```

**更新规则**：任一 `Host*` 附加属性或 `OnHost` 值变化 → 更新既有 `AvBadge` 实例对应属性（`Value` / `Max` / `Dot` / `Color` / `Offset`），**不重建**实例（避免闪烁与装饰层抖动）。

> **实现注意（2026-09-03 实测，两处裁剪必须同时关闭）**：
> 1. **`ClipToBounds`（渲染期，两种模式同源根因）**：Avalonia 12.0.5 中 `ContentControl` 默认 `ClipToBounds=true`（实测 `Control`=false、`ContentControl`/`Button`/`TextBlock`=true），AvBadge 继承该默认值会把超出控件边界的半身外溢部分在**渲染期**裁掉——表现为"角标只显示与宿主/按钮重叠的部分"。headless 布局测试不可见（布局期 `Clip` 为 null），必须在真实渲染验证。修复：`AvBadge` 静态构造 `ClipToBoundsProperty.OverrideDefaultValue(typeof(AvBadge), false)` + 模板 Style Setter 双保险。
> 2. **`AdornerLayer.IsClipEnabled`（OnHost 模式）**：默认 **true**——徽标（adorner）会被裁剪到宿主 bounds。`SetIsClipEnabled(adorner, false)` **必须在 `SetAdorner(host, adorner)` 挂载之前调用**：真实渲染的裁剪走组合标志 `CompositionVisual.AdornerIsClipped`，该标志在 adorner 加入图层那一刻捕获，挂载后再修改 `IsClipEnabled` 只更新布局期 `Clip`（ArrangeOverride 路径），组合标志不再刷新——表现为布局测试正常、真实渲染仍被裁。

### 11.4 偏移语义（Offset 公式）

**锚点定义**：宿主右上角（`host.Bounds.TopRight`）。

**默认（`Offset = (0,0)`）**：徽标的**几何中心**与宿主右上角重合——即徽标半身外溢于宿主右上方（Ant Design 默认外观）：

```
                    ┌──────┐
                    │  ⑮   │  ← 徽标中心 = 宿主右上角，半身溢出
              ┌─────┴──┐   │
              │ [按钮]  │   │
              └────────┘   │
                    └──────┘
```

**带偏移**：`徽标中心 = 宿主右上角 + (Offset.X, Offset.Y)`（正 X 右移、正 Y 下移）。

**独立模式（包裹用法）**：语义一致——`PART_Badge` 中心 = 内容区域右上角 + `Offset`，由模板内布局实现：

```xml
<!-- Badge.Template.axaml 内 PART_Badge 定位（独立模式） -->
<Border x:Name="PART_Badge"
        Grid.Row="0" Grid.Column="1"
        HorizontalAlignment="Right" VerticalAlignment="Top"
        Margin="{TemplateBinding ...}">   <!-- 由代码按 Offset 计算负 Margin：
                                                右 = -BadgeWidth/2 + Offset.X
                                                上 = -BadgeHeight/2 + Offset.Y -->
```

> **实现要点**：`OnHost` 模式中徽标实例的 `PART_Root` 铺满宿主 bounds，`PART_Badge` 在内部用同样公式定位（`Canvas.SetLeft = Width - badgeW/2 + offset.X`、`Canvas.SetTop = -badgeH/2 + offset.Y`，或负 Margin 方案，二选一，需与独立模式视觉一致）。

### 11.5 生命周期与清理

| 时机 | 行为 |
|------|------|
| `OnHost` 从 `null` → 非 null | 挂载（§11.3；宿主未挂载 → 延迟到 `AttachedToVisualTree`） |
| `OnHost` 从非 null → `null` | 从装饰层移除徽标实例，清字典 |
| 宿主 `DetachedFromVisualTree` | 移除徽标实例（装饰层随宿主销毁，防悬挂） |
| 宿主被卸载（离开逻辑树） | 同上（`DetachedFromVisualTree` 已覆盖） |
| 任一 `Host*` 变化 | 更新既有实例（不重建） |
| 多宿主 | 每宿主独立徽标实例，互不影响（字典键 = 宿主实例引用） |

> **注意**：不要依赖 `WeakReference` 之外的强引用缓存宿主——徽标实例强引用宿主（AdornerLayer 关联），宿主生命周期由装饰层统一管理，宿主销毁即随层销毁。

---

## 12. Tag 彩色外观合成规则

> 本章为 F2.2 的直接实现依据。`Color != null` 时的彩色外观由**控件代码运行时合成**（不走主题推导）；`Color == null` 时完全由主题令牌（§6.1）驱动。

### 12.1 默认外观（Color == null，纯令牌）

| 变体 | 背景 | 边框 | 文字 |
|------|------|------|------|
| Solid | `Tag.Solid.Fill`（主色实底） | 无 | `Tag.Solid.Check`（白字） |
| Outline | `Transparent` | `Tag.Border`（1px） | `Tag.Foreground` |
| Soft | `Tag.Background`（中性淡底） | `Tag.Border`（1px 细边） | `Tag.Foreground` |

### 12.2 彩色外观（Color != null，代码合成）

设 `c = Color`（`SolidColorBrush` 时取其 `Color`，其余画刷直接作为背景）：

| 变体 | 背景 | 边框 | 文字 |
|------|------|------|------|
| Solid | `Color`（原样） | 无 | 亮度判定（下） |
| Outline | `Transparent` | `Color`（1px） | `Color`（原样，**深色文字直接可用**） |
| Soft | `Color` 以 **12% alpha** 合成于 `Tag.Background` 之上 | `Color` 以 **40% alpha** 合成 | `Color`（原样） |

**亮度判定规则**（Solid 变体 + 彩色底文字，`AvAvatar` 的 `Color` 模式复用）：

```
L = 0.2126 * R' + 0.7152 * G' + 0.0722 * B'    // sRGB 线性化：C' = (C/255 ≤ 0.03928) ? C/255/12.92 : ((C/255+0.055)/1.055)^2.4
L ≥ 0.45  → 文字 = Tag.Foreground（深色文字，主题主要文字色）
L <  0.45  → 文字 = Tag.Solid.Check（白色文字）
```

**透明度合成**（Soft 变体）：`合成色 = Color × alpha + 基底色 × (1 - alpha)`（alpha = 0.12 / 0.40）；基底 = `Tag.Background` 的当前解析值（`TryFindResource` 读取，支持主题切换）。

**非 `SolidColorBrush` 的 `Color`**（渐变/图片画刷）：Soft 变体无法做透明度合成 → **直接原样使用 `Color` 作为背景**（退化为实底观感），文档注明此边界。

### 12.3 代码与样式的分工

| 层 | 职责 |
|----|------|
| States.axaml 样式 | 中性默认外观（§12.1）+ 布局（尺寸/内边距/间距）+ `:has-color` 文字色微调 |
| 控件代码 | `Color != null` 时对 `PART_Root.Background` / `PART_Root.BorderBrush` / `PART_Content.Foreground` **`SetValue` 本地值覆盖**（优先级高于样式）；`Color` 切回 `null` 时对上述属性 **`ClearValue` 清除本地值**，样式重新生效 |

> 实现要点：`Color` 属性变化回调（`AffectsRender`）中调 `UpdateColoredAppearance()`；`Variant` 变化同样触发重算（同色不同变体的合成方式不同）。伪类 `:has-color` 与代码合成并存：伪类驱动 States 中可叠加的微调（如彩色模式下关闭按钮图标透明度），画刷主体由代码负责。

### 12.4 重算触发

`Color` / `Variant` 任一变化 → 重算并应用合成画刷 + 刷新 `:has-color` / `:variant-*` 伪类；`Size` / `IsClosable` 变化 → 仅刷新伪类（不改画刷）。

---

## 13. Avatar 随机底色

### 13.1 需求与约束

`Text` 模式且 `Color == null` 时，为不同文本分配**稳定且可区分**的底色（Ant Design Avatar 的 `hash` 配色语义）。约束：

1. **确定性**：同一文本在任何进程/任何运行时刻都得到同一色（§20 Q5 解释为何不能用 `string.GetHashCode`）；
2. **对比度**：所有色板色 + 白色文字必须满足 WCAG AA（≥ 4.5:1）；
3. **不依赖主题**：色板是「同文本同色」的功能语义，随主题切换会破坏稳定性。

### 13.2 确定性哈希算法（实现要点）

```csharp
// FNV-1a（32 位）变体，逐 UTF-16 code unit 计算，避免 .NET string.GetHashCode 的进程随机化
static int StableHash(string s)
{
    unchecked
    {
        uint hash = 2166136261;
        foreach (char ch in s)
        {
            hash ^= ch;
            hash *= 16777619;
        }
        return (int)hash;
    }
}

int paletteIndex = Math.Abs(StableHash(text)) % 9;   // 色板 9 色，索引 [0, 8]
```

### 13.3 内置色板（9 色，深色系，全部满足白字 WCAG AA）

| 索引 | 颜色 | 说明 |
|------|------|------|
| 0 | `#0958D9` | 蓝（Primary 700 档） |
| 1 | `#722ED1` | 紫 |
| 2 | `#08979C` | 青（700 档） |
| 3 | `#389E0D` | 绿（700 档） |
| 4 | `#D46B08` | 橙（700 档） |
| 5 | `#CF1322` | 红（700 档） |
| 6 | `#C41D7F` | 粉（700 档） |
| 7 | `#1D39C4` | 靛（700 档） |
| 8 | `#5B8C00` | 黄绿（700 档） |

> 选色说明：色板取自 Ant Design 调色板 700 档（该档设计目标即「彩色底 + 白字 ≥ AA」）。**浅色（如 500 档黄）会被剔除**——白字对比度不达标（§15 无障碍）。文字恒用 `Avatar.Check`（白）。

### 13.4 合规说明与可选主题化

- **v1 采用内置 C# 常量色板**（`private static readonly Color[] AvatarPalette`）。与 `主题系统-通用组件规则.md` §3.3「组件不在代码中硬编码颜色」的冲突说明：该规则针对**主题语义颜色**（应随主题切换）；色板是**功能语义**（确定性配色），主题化反而破坏「同名同色」稳定性，故作为合理特例。若团队仍希望色板走主题，可选方案：新增 `Avatar.Palette0..8` 键 + **具体 Rule `AvatarPaletteRule`**（映射 10 键，注册到 `SemanticMapper` 通用规则之前），此时需要具体 Rule——**该特例非必须，由开发 Agent 在 F2.3 决定**（v1 默认内置常量）。
- `Color != null` 时：底色 = `Color`，文字按 §12.2 亮度判定（亮底 → `Avatar.Foreground` 深字；暗底 → `Avatar.Check` 白字）。

---

## 14. 键盘交互与焦点链

### 14.1 AvTag

| 按键 | 行为 |
|------|------|
| `Tab` / `Shift+Tab` | 标签主体 `Focusable = false`（纯展示）；`IsClosable = true` 时 `PART_CloseButton`（Button）可聚焦，进入 Tab 导航链 |
| `Enter` / `Space` | 焦点位于关闭按钮时触发关闭（等价鼠标点击，走 §4.1 事件流） |

- `PART_CloseButton` 的键盘行为由原生 `Button` 保证（Enter/Space 触发 Click），控件代码**无需**重写 `OnKeyDown`
- 关闭按钮焦点视觉：`PART_CloseButton:focus-visible` → 图标色加深（Opacity 1.0 或前景切换），不得仅靠颜色（§15）

### 14.2 AvBadge / AvAvatar

**不适用**：

- `AvBadge` 为纯展示：`Focusable = false`，无键盘行为；`OnHost` 模式下徽标实例额外设 `IsHitTestVisible = false`（不拦截宿主指针，§11.3）
- `AvAvatar` 为纯展示：`Focusable = false`，无键盘行为

### 14.3 焦点链

三控件均为页面内容的一部分，无焦点陷阱/焦点恢复需求。唯一的焦点节点是 `AvTag` 的关闭按钮（`IsClosable = true` 时）；`AvBadge` / `AvAvatar` 不参与焦点链。

---

## 15. 无障碍（Accessibility）

### 15.1 AvTag

1. **内容语义**：`AutomationProperties.Name` 默认取 `Content`（若为 `string` 自动设置；非字符串内容由业务方设置 Name，控件不强行覆盖）
2. **关闭语义**：`PART_CloseButton` 设 `AutomationProperties.Name = "关闭"`（v1 中文硬编码，随 §G6 国际化迁移到资源）；关闭按钮是真实 Button，读屏可聚焦可激活
3. **非颜色单通道**：状态/可关闭信息同时以图标（✕ 按钮存在）承载，不依赖颜色；彩色与中性由文字本身区分

### 15.2 AvBadge

1. **数值播报**：`AutomationProperties.Name` 默认取 `DisplayText`（"5" / "99+"）；`Dot` 模式取「通知」或空（不播报无意义数字）
2. **文本承载**：计数信息以文本呈现（`PART_Text`），读屏可直接读取，不依赖颜色单通道
3. **宿主语义不冲突**：`OnHost` 模式徽标实例 `IsHitTestVisible=false`，读屏焦点保持在宿主上；徽标信息挂在**宿主**的 `AutomationProperties.HelpText` 上（附加属性实现时同步设置），避免读屏在宿主与徽标间跳动

### 15.3 AvAvatar

1. **名称语义**：`AutomationProperties.Name` 由业务方设置（人名/角色名）；未设置时读屏读出「头像」占位
2. **对比度**：内置色板 9 色 + 白字全部满足 WCAG AA（§13.3）；主题色路径由 `Avatar.Check` / `Avatar.Foreground` 按亮度判定保证（§12.2）
3. **ReducedMotion**：Tag 状态过渡随 `MotionScale == 0` 禁用（§9.6）

---

## 16. 组合场景

> 三控件为展示类原子组件，几乎无依赖（Phase F 定位），以下为推荐组合用法（Demo 中体现）。

| 场景 | 组合 | 说明 |
|------|------|------|
| 状态筛选条 | `ItemsControl` + `AvTag` | 订单状态筛选器：`Variant=Soft` 列表 + 选中项 `Solid`；`IsClosable` 供「清除筛选」 |
| 导航标记 | `AvTag` + `AvNavMenu` / `AvTabs` | 菜单项/标签页旁的计数标记（NavMenu Demo 已有 Tag→NavigationService 集成先例） |
| 通知计数 | `AvBadge.OnHost` + `AvButton` / 图标按钮 | 消息/未读计数挂按钮右上角；`HostDot` 无数字纯提醒 |
| 购物车 | `AvBadge` 包裹 + `Max=99` | 独立包裹用法：`<AvBadge Value="{Binding CartCount}" Max="99"><Button/></AvBadge>` |
| 用户列表 | `ItemsControl` + `AvAvatar` | 评论/成员列表：`Text` 首字符 + 哈希色板，无需图片资源 |
| 会话头像 | `AvAvatar` + `AvBadge.OnHost` | 在线状态圆点（`HostDot=true` + `HostColor` 绿色）叠在头像右上角 |
| 表单校验徽标 | `AvBadge` + `AvFormItem` | 表单项错误计数（`Color="{DynamicResource Av.Brush.Error.500}"`） |

---

## 17. 单元测试矩阵

> F2.2 / F2.3 建立 `Av.Marker.Tests` 项目（参照 `Av.Button.Tests` / `Av.Steps.Tests`），以下 28 用例为验收基线（≥15 要求的 1.8 倍）。

### 17.1 AvTag（10 用例）

| # | 用例 | 预期 |
|---|------|------|
| 1 | 属性默认值 | `Content=null` / `Color=null` / `IsClosable=false` / `Variant=Solid` / `Size=MD` |
| 2 | Size 伪类切换 | `XS/SM/MD/LG` → 对应 `:size-*` 唯一生效；`:has-color` 不存在 |
| 3 | Variant 伪类切换 | `Solid/Outline/Soft` → 对应 `:variant-*` 唯一生效 |
| 4 | IsClosable | `true` → `:closable` 伪类 + 模板应用后 `PART_CloseButton` 可见 |
| 5 | 点击关闭 | `IsClosable=true` 触发关闭按钮 Click → `Closed` 事件触发一次 |
| 6 | 关闭后自动移除 | 挂于 `StackPanel` 的标签关闭后 → 从 `StackPanel.Children` 移除 |
| 7 | Closed Handled 接管 | 处理器设 `e.Handled=true` → 标签**不**移除 |
| 8 | 键盘关闭 | 焦点在关闭按钮 + `Enter` → `Closed` 触发（Tab 可达性另断言 `IsTabStop`） |
| 9 | Color=null 默认外观 | 模板应用后 `PART_Root.Background` == `Tag.Solid.Fill` 资源解析值（Solid） |
| 10 | Color 彩色合成 | `Color=白`（亮）Solid → 文字前景 == `Tag.Foreground`；`Color=黑`（暗）Solid → 文字前景 == `Tag.Solid.Check`；`Color=红` Outline → 边框与文字 == 红；`Color` 切回 null → 恢复令牌值（ClearValue 生效） |

### 17.2 AvBadge（10 用例）

| # | 用例 | 预期 |
|---|------|------|
| 11 | 属性默认值 | `Value=null` / `Max=99` / `Dot=false` / `Color=null` / `Offset=(0,0)` |
| 12 | DisplayText 基础 | `Value=5` → `"5"`；`Value=0` → `"0"` |
| 13 | Max 截断 | `Value=100, Max=99` → `"99+"`；`Value=99, Max=99` → `"99"` |
| 14 | 非数值不截断 | `Value="新"` → `"新"`；`Value="12", Max=10` → `"10+"`（可解析字符串截断） |
| 15 | Max 下界钳制 | `Max=0, Value=1` → `"1+"`（`Max<1` 按 1 处理） |
| 16 | Dot 模式 | `Dot=true` → `:dot` 伪类、`PART_Text` 隐藏、`PART_Badge` 背景为 `Badge.Dot.Fill` |
| 17 | 空态隐藏 | `Value=null` / `Value=""` → `IsEmpty=true`、`:has-value` 移除、`PART_Badge` 不可见 |
| 18 | OnHost 挂载 | 宿主入可视树后 `AdornerLayer` 中出现徽标实例，`Value` 与 `OnHost` 值一致；`OnHost` 值变化 → 徽标 `Value` 同步（不重建实例） |
| 19 | OnHost 卸载 | `OnHost=null` / 宿主 `DetachedFromVisualTree` → 装饰器中无残留徽标（无泄漏） |
| 20 | HostOffset 生效 | `HostOffset=(4,8)` → 徽标位置 = 宿主右上角 + (4,8)（断言 Canvas 坐标/负 Margin 合成值） |

### 17.3 AvAvatar（8 用例）

| # | 用例 | 预期 |
|---|------|------|
| 21 | 属性默认值 | `Source=null` / `Icon=null` / `Text=null` / `Size=MD` / `Shape=Circle` / `Color=null` |
| 22 | 内容优先级 | `Source+Text` 同设 → `:has-source` 唯一生效、`PART_Image` 可见、`PART_Text` 隐藏 |
| 23 | 首字符 | `Text="张三"` → `PART_Text.Text=="张"`；`Text=123` → `"1"` |
| 24 | Text 空串 | `Text=""` → `:has-text` 不生效、无文字 |
| 25 | 哈希确定性 | 同一文本两次实例化 → 色板索引一致（跨实例稳定） |
| 26 | 色板范围 | 任意文本 → 索引 ∈ [0, 8]；`StableHash("")` 不抛异常 |
| 27 | Size/Shape 伪类 | 4 档 `:size-*` 唯一生效；`Circle/Square` → 对应 `:shape-*` + `PART_Root` 圆角 9999/6 |
| 28 | Color 覆盖 | `Color=红` → `PART_Root` 背景 == 红（非色板）；文字按亮度判定（红暗 → `Avatar.Check` 白字） |

> 用例 5-8、10、12-17 为纯逻辑/行为测试（无需模板）；用例 9、16、17、20、22、23、28 需模板已应用（`OnApplyTemplate` 后断言 PART 元素）。Adorner 相关用例（18-20）需宿主挂载到测试窗口（参照 `Av.Steps.Tests` 无头测试基建）。

---

## 18. Demo 区规划

Demo 位于 `Gallery/Views/MarkerDemo/`（`MarkerDemoView.axaml` + `MarkerDemoViewModel.cs`），注册 `Routes.MarkerDemo` + `RouteRegistry` 工厂 + `AppShellView.axaml` 侧边栏「Tag / Badge / Avatar」入口；`Gallery/AvGallery.csproj` 引用 `Av.Marker`，`App.axaml` 引入 `avares://Av.Marker/Themes/Generic.axaml`。

**共 12 区**（三控件各 4 区，100% 覆盖全部公开属性）：

| 区 | 标题 | 覆盖内容 |
|----|------|----------|
| 1 | Tag 基础 | `Content`（文本/图标内容）+ `Variant` 三变体并排对比（Solid 主色默认 / Outline / Soft） |
| 2 | Tag 主题色 | `Color` 用 `{DynamicResource Av.Brush.Primary/Success/Warning/Error/Info.500}` + 任意十六进制色，三变体 × 多色矩阵 |
| 3 | Tag 尺寸 | `Size` XS/SM/MD/LG 四档并排（观察高度/字号/内边距差异） |
| 4 | Tag 可关闭 | `IsClosable` + `Closed` 事件日志（关闭后标签移除演示）+ 键盘操作提示（Tab + Enter） |
| 5 | Badge 计数 | 独立包裹用法：`Value` 双向增减（-10/+10 按钮），徽标中心锚定右上角半身外溢 |
| 6 | Badge 截断 | `Value` 95→105 滑动观察 "99+"；`Max` 自定义（如 10 → "10+"） |
| 7 | Badge Dot | `Dot=true` 纯圆点 + `Color` 定制（如 Error 红点） |
| 8 | Badge OnHost | 附加属性挂按钮/图标/文本三种宿主 + `HostMax` / `HostDot` / `HostColor` / `HostOffset` 微调 |
| 9 | Avatar 图片 | `Source` 多张图片（圆形/方形裁剪效果） |
| 10 | Avatar 文字 | `Text` 哈希色板 9 色效果（多文本对比，观察「同名同色」）+ 首字符展示 |
| 11 | Avatar 图标 | `Icon` Geometry（复用 Av.Icons 图标） |
| 12 | Avatar 尺寸形状 | `Size` XS/SM/MD/LG × `Shape` Circle/Square 矩阵 + `Color` 覆盖 |

> 全部 12 区覆盖：AvTag 5 属性 + 2 枚举 + 1 事件；AvBadge 5 属性（含继承 Content）+ 2 派生 + 5 附加属性；AvAvatar 6 属性 + 2 枚举；主题令牌随 Demo 主题切换验证。

---

## 19. 迁移指南

### 19.1 从 Avalonia 原生 / 其他库迁移

**Tag**：

```xml
<!-- ❌ 旧代码（手写 Border + TextBlock + 硬编码色） -->
<Border Background="#1677FF" CornerRadius="4"><TextBlock Text="进行中" Foreground="White"/></Border>

<!-- ✅ 新代码 -->
<avtag:AvTag Content="进行中" Color="{DynamicResource Av.Brush.Primary.500}"/>
```

**Badge**：

```xml
<!-- ❌ 旧代码（手写 Grid + 负 Margin 徽标，位置全靠手工） -->
<Grid><Button Content="消息"/><Border Background="Red" CornerRadius="8"
        HorizontalAlignment="Right" VerticalAlignment="Top" Margin="0,-8,-8,0"><TextBlock Text="5"/></Border></Grid>

<!-- ✅ 新代码（附加属性，无需包裹） -->
<Button Content="消息" avbadge:AvBadge.OnHost="5"/>
```

**Avatar**：

```xml
<!-- ❌ 旧代码（手写圆形裁剪 + 取色逻辑） -->
<Ellipse Width="40" Height="40"><Ellipse.Fill><SolidColorBrush Color="#0958D9"/></Ellipse.Fill></Ellipse>

<!-- ✅ 新代码 -->
<avavatar:AvAvatar Text="张三"/>
```

### 19.2 与 Ant Design / Element Plus 对照

| 特性 | Ant Design | Element Plus | **AvMarker（v1）** |
|------|-----------|--------------|--------------------|
| Tag 变体 | 默认 + 彩色（color 任意色） | `effect`：dark/light/plain | `Variant`：Solid / Outline / Soft |
| Tag 尺寸 | `size`：default/small | 无 | `Size`：XS/SM/MD/LG 四档 |
| Tag 关闭 | `closable` + `onClose` | `closable` + `close` 事件 | `IsClosable` + `Closed`（默认自动移除，`Handled` 可接管） |
| Tag 颜色 | `color` 任意 CSS 色 | `type`：success/warning/… | `Color: IBrush?`（主题色键或任意画刷，§12） |
| Badge 计数 | `count` + `overflowCount=99` | `value` + `max=99` | `Value` + `Max=99`（"99+"） |
| Badge 圆点 | `dot` | `is-dot` | `Dot` |
| Badge 挂载 | 包裹子元素 | 包裹子元素 | 包裹 **或** 附加属性 `OnHost`（不侵入宿主） |
| Badge 偏移 | `offset: [x, y]` | 无 | `Offset: Point`（正 X 右、正 Y 下，§11.4） |
| Avatar 类型 | `src` / `icon` / 文字 | `src` / `icon` / 文字 | `Source` / `Icon` / `Text`（优先级 Source > Icon > Text） |
| Avatar 形状 | `shape`：circle/square | `shape` | `Shape`：Circle / Square |
| Avatar 底色 | `color` 预设 | 随机预设 | `Color` 覆盖 + Text 模式确定性哈希 9 色板 |
| 键盘 | 无内建 | 无内建 | Tag 关闭按钮 Tab + Enter/Space |

**迁移注意**：

1. Ant `count` / Element `value` 的数字截断均只对数值生效——本组件语义一致（§5.2），非数值原样显示
2. Ant Badge `offset` 相对「徽标中心」语义与本文档 §11.4 一致；Ant 默认角对齐，本文档默认**中心锚定右上角半身外溢**（Ant Design 实际默认观感），迁移时 `offset` 原值可直接带入
3. Ant Tag 的 `color` 传任意 CSS 色 → 本组件 `Color` 传任意 `IBrush`；主题色建议引用 `Av.Brush.<调色板>.<色阶>` 键而非硬编码色值

---

## 20. 常见问题与已知限制

### Q1：如何让 Tag 显示主题主色/错误色？

```xml
<avtag:AvTag Content="进行中" Color="{DynamicResource Av.Brush.Primary.500}"/>
<avtag:AvTag Content="错误"   Color="{DynamicResource Av.Brush.Error.500}"/>
```

`Av.Brush.<调色板>.<色阶>`（Primary/Success/Warning/Error/Info/Neutral × 各色阶）由 `DirectBrushVariantRule` 处理，随 Light/Dark 主题自动切换。

### Q2：彩色 Soft 变体是怎么工作的？

`Color` 以 12% 透明度合成于 `Tag.Background` 之上、边框 40%、文字用 `Color` 原样（§12.2）。非 `SolidColorBrush` 的 `Color` 无法合成透明度 → 直接原样作背景（退化为实底观感，已知边界）。

### Q3：如何让 Badge 显示红色（Ant Design 默认红）？

```xml
<avbadge:AvBadge Value="5" Color="{DynamicResource Av.Brush.Error.500}">…</avbadge:AvBadge>
<!-- 或附加属性 -->
<Button avbadge:AvBadge.OnHost="5" avbadge:AvBadge.HostColor="{DynamicResource Av.Brush.Error.500}">消息</Button>
```

本组件默认 `Badge.Fill` 为主色（生态对齐、通用规则零特例）；红色属「强调语义」，由 `Color` 指定。

### Q4：关闭标签后如何自己控制移除时机？

`Closed` 处理器中设 `e.Handled = true` 即可阻止自动移除（§4.1）：

```csharp
private void OnTagClosed(object? sender, RoutedEventArgs e)
{
    e.Handled = true;                     // 接管：不做自动移除
    // 自行处理（如通知 ViewModel 移除数据源项）
}
```

### Q5：Avatar 颜色会不会每次运行都不一样？

**不会**。色板索引由 **FNV-1a 确定性哈希**（§13.2）计算，同一文本任何进程/时刻结果一致。注意**不要**改用 `string.GetHashCode()`——.NET 对其做进程随机化（每次运行不同），曾是多处实现踩坑点。

### Q6：OnHost 徽标为什么不响应点击？

设计约定：徽标实例 `IsHitTestVisible = false`（§11.3），指针事件穿透到宿主（Ant Design 徽标虽可点击，但 v1 选择不拦截——徽标是「信息标记」而非「交互控件」；如需点击统计徽标，业务侧在宿主上处理即可）。若后续需要可点击徽标，新增 `HostIsHitTestVisible` 附加属性（v2 候选）。

### Q7：宿主在 Popup 里，Badge 定位正确吗？

正确。`AdornerLayer.GetAdornerLayer(host)` 返回宿主所在 Popup 的独立装饰层，徽标随 Popup 内容层叠加（§11.2）。

### Q8：Badge 显示小数/负数会怎样？

小数原样显示（"1.5"），仅当数值 > Max 时截断（§5.2）；负数正常显示（"-5"），不参与截断。数字 0 显示 "0"（非空态）。

### 已知限制（v1）

| # | 限制 | 说明 / 后续 |
|---|------|-------------|
| 1 | `Text` 首字符按 UTF-16 code unit 截取 | 代理对 emoji 会截半（§2.4）；后续可用 `StringInfo` 改进 |
| 2 | 非 `SolidColorBrush` 的 `Color` 无法做 Soft 透明度合成 | 退化为实底观感（§12.2） |
| 3 | Avatar 内置色板不随主题切换 | 功能语义特例（§13.4）；如需主题化 → `AvatarPaletteRule` 具体 Rule |
| 4 | Badge 无动画 | 挂载/卸载瞬时；如需淡入补 `Av.Duration.Badge.Show` 令牌 |
| 5 | 关闭按钮「关闭」文案硬编码中文 | 随 §G6 国际化迁移到资源 |
| 6 | OnHost 徽标不可点击 | 设计约定（Q6）；v2 可加 `HostIsHitTestVisible` |
| 7 | `Badge.Value` 为集合/复杂对象 | 按 `ToString()` 显示，不做内容模板化（v1）；如需徽标内放自定义内容，用包裹用法 + Content 区自定义 |

---

## 21. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.0 | 2026-08-12 | 初始文档（Task F2.1）：AvTag + AvBadge + AvAvatar 三合一需求文档。5+5+6 实例属性 + 2 派生 + 5 附加属性；4 枚举；1 路由事件；58 令牌（Tag 30 / Badge 10 / Avatar 18）；9+3+10 伪类；28 测试用例；12 Demo 区；AdornerLayer OnHost 方案（§11）；Tag 彩色合成亮度规则（§12）；Avatar FNV-1a 确定性哈希 + 9 色板（§13）。全组件**无需具体 Rule**（Avatar 色板主题化为可选特例，§13.4） |
