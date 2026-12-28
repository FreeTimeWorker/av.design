# Av.Steps 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-08-12
> **状态**: 已完成（Task E6.1）
> **相关任务**: `组件开发后续计划.md` § Phase E · 组件 E6 · Task E6.1 ~ E6.2
> **参考蓝本**: [Av.Drawer.md](./Av.Drawer.md) / [Av.Progress.md](./Av.Progress.md) / [Av.Dialog.md](./Av.Dialog.md)
> **主题依据**: [主题系统-通用组件规则.md](./主题系统-通用组件规则.md)（GenericComponentBrushRule 命名约定自动推导，**无需手写 Rule**）

> ⚠️ **本文档为需求文档（先文档后代码）**：`Av.Steps` 组件尚未实现，E6.2 将完全按本文档实现控件 + 主题 + Demo。文中所有属性/枚举/事件/令牌/伪类/推导规则即为验收标准。

---

## 目录

1. [概述](#1-概述)
2. [属性列表](#2-属性列表)
3. [枚举类型](#3-枚举类型)
4. [数据模型与 ItemsSource 映射](#4-数据模型与-itemssource-映射)
5. [路由事件](#5-路由事件)
6. [状态推导规则](#6-状态推导规则)
7. [主题资源令牌](#7-主题资源令牌)
8. [模板结构](#8-模板结构)
9. [伪类映射](#9-伪类映射)
10. [主题 token（steps.toml 目标结构）](#10-主题-tokenstepstoml-目标结构)
11. [键盘交互与焦点链](#11-键盘交互与焦点链)
12. [无障碍（Accessibility）](#12-无障碍accessibility)
13. [与 Ant Design Steps / Element Plus Steps 对比](#13-与-ant-design-steps--element-plus-steps-对比)
14. [单元测试矩阵](#14-单元测试矩阵)
15. [Demo 区规划](#15-demo-区规划)
16. [常见问题与已知限制](#16-常见问题与已知限制)
17. [版本历史](#17-版本历史)

---

## 1. 概述

`Av.Steps` 程序集提供**步骤条**组件，包含 2 个控件类型 + 1 个数据模型：

- **`AvSteps`**：步骤条主控件，继承自 `TemplatedControl`，命名空间 `Av.Steps.Controls`。管理 `Current` / `Status` / `Direction` / `Variant` / `Size` / `LabelPlacement`，负责**状态推导**与步骤条目生成。
- **`AvStepItem`**：单步控件，继承自 `TemplatedControl`，命名空间 `Av.Steps.Controls`。由 `AvSteps` 内部生成（模板 PART 承载），渲染圆圈 + 序号/图标 + 标题/描述 + 连接线。
- **`StepItem`**：步骤数据模型，命名空间 `Av.Steps.Models`。携带 `Title` / `Description` / `Icon` / `Status`（单步覆盖）/ `IsDisabled`，供声明式用法与内部推导使用。

组件参考 **Ant Design Steps**（默认变体、Navigation 箭头变体、`status` 仅作用于当前步等语义）与 **Element Plus Steps**（Dot 圆点变体、LabelPlacement 纵向标签）设计，API 尽量贴近两者以便迁移。

### 核心能力

- **状态推导**：`Current` 之前的步自动 Finish、当前步 Process、之后 Wait；全局 `Status` 作用于**当前步**；`StepItem.Status` 可**覆盖任意步**（最高优先级）
- **两种方向**：`Direction = Horizontal / Vertical`，连线跟随方向（水平向右 / 垂直向下）
- **三种变体**：`Variant = Default`（圆圈+序号）/ `Navigation`（箭头分段，可点击）/ `Dot`（圆点，无序号）
- **三档尺寸**：`Size = SM / MD / LG`，联动圆圈直径 24/32/40 与字号 12/14/16
- **标签位置**：`LabelPlacement = Horizontal`（标题在圈右侧）/ `Vertical`（标题在圈下方）
- **点击跳转**：`IsClickable = true` 时步骤可点击，触发 `StepClicked` 事件 + `StepCommand` 命令 + 更新 `Current`
- **自定义图标**：`StepItem.Icon` 替换默认序号/对勾/错误图标
- **主题自动推导**：全部画刷键遵循 `GenericComponentBrushRule` 命名约定，**无需手写 Rule**；E6.2 只做「模板引用 + toml 声明」
- **主题动态切换**：所有画刷/尺寸/动画通过 `DynamicResource` 引用，支持 Light/Dark 热切换
- **ReducedMotion**：状态过渡动画时长/缓动走令牌，`ThemeManager.MotionScale == 0` 时禁用

### 视觉概览

```
Default（横向）：
┌──────────────────────────────────────────────────────────────────┐
│  ┌───┐        ┌───┐        ┌───┐        ┌───┐                    │
│  │ 1 │═══════▶│ 2 │───────▶│ 3 │───────▶│ 4 │                    │
│  └───┘        └───┘        └───┘        └───┘                    │
│   步骤一       步骤二        步骤三        步骤四                    │
│  填写信息      确认内容      支付方式      提交完成                    │
│  ▲ Finish     ▲ Process    ▲ Wait       ▲ Wait                   │
│   (主色填充+   (主色填充+    (白底+灰框+    (白底+灰框+                 │
│    白对勾)      白序号)      灰序号)      灰序号)                    │
└──────────────────────────────────────────────────────────────────┘

Default（纵向）：              Navigation（箭头形分段）：
┌────────────────┐            ┌────────────────────────────────┐
│ ┌───┐ 步骤一    │            │ ┌─────────┐   ┌─────────┐      │
│ │✓ │ 填写信息   │            │ │▶ 步骤一  │▶▶│▶ 步骤二  │▶▶▶   │
│ └───┘          │            │ └─────────┘   └─────────┘      │
│  │  (连线向下)  │            │  ▲ Wait 段     ▲ Process 段      │
│ ┌───┐ 步骤二    │            └────────────────────────────────┘
│ │ 2 │ 确认内容   │
│ └───┘          │
└────────────────┘
```

### 与计划文档的差异说明

`组件开发后续计划.md` E6.1 目标描述为「`Steps` / `Current` / `Direction(H/V)` / `Status(Wait/Process/Finish/Error)` / `Variant(Default/Navigation/Dot)`」。本文档按任务要求细化：`Steps` 与 `ItemsSource` 双数据入口（`ItemsSource` 优先）、`LabelPlacement`、`IsClickable` / `StepCommand`、`TitlePath` / `DescriptionPath` 映射、`StepClicked` / `CurrentChanged` 事件。**Finish 状态色取舍**见 [§7.4](#74-finish-状态用主色还是-success色取舍)，**状态推导规则**见 [§6](#6-状态推导规则)。

---

## 2. 属性列表

### 2.1 AvSteps 控件属性（StyledProperty）

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `ItemsSource` | `IEnumerable<object>?` | `null` | 业务对象集合数据源。非空时优先于 `Steps`，配合 `TitlePath` / `DescriptionPath` 映射 Title/Description |
| `Steps` | `IList<StepItem>?` | 空列表（`new List<StepItem>()`） | 直接承载 `StepItem` 的集合，支持 XAML 集合语法；赋 `null` 视为清空 |
| `Current` | `int` | `0` | 当前步索引（0 基）。推导时钳制到 `[0, Count-1]`；无步骤时为 `-1` |
| `Direction` | `StepsDirection` | `Horizontal` | 布局方向：Horizontal / Vertical |
| `Status` | `StepsStatus` | `Process` | 全局状态，**只作用于当前步**（Ant Design 语义） |
| `Variant` | `StepsVariant` | `Default` | 视觉变体：Default / Navigation / Dot |
| `Size` | `StepsSize` | `MD` | 尺寸档位：SM / MD / LG，联动圈直径与字号 |
| `LabelPlacement` | `StepsLabelPlacement` | `Horizontal` | 标签位置：Horizontal（圈右侧）/ Vertical（圈下方） |
| `IsClickable` | `bool` | `false` | 步骤是否可点击跳转。`true` 时生成可聚焦条目，点击触发 `StepClicked` + `StepCommand` + 更新 `Current` |
| `StepCommand` | `ICommand?` | `null` | 点击命令，参数为被点击步的 `StepItem`（`null` 时不调用） |
| `TitlePath` | `string?` | `null` | ItemsSource 模式下取标题的属性名（反射取值，缺属性/取空 → 空字符串，不抛异常） |
| `DescriptionPath` | `string?` | `null` | ItemsSource 模式下取描述的属性名（同上） |

### 2.2 AvSteps 只读派生属性（DirectProperty）

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `EffectiveSteps` | `IReadOnlyList<StepItem>` | 状态推导后的最终步骤列表（每项含 `EffectiveStatus` / `Index` / `IsLast` / `Data`）。`Steps` / `ItemsSource` / `Current` / `Status` / `TitlePath` / `DescriptionPath` 任一变化即重算 |
| `EffectiveCurrent` | `int` | 钳制后的当前索引：`Count == 0 ? -1 : Clamp(Current, 0, Count - 1)` |

### 2.3 AvStepItem 控件属性（StyledProperty，由 AvSteps 生成时注入）

> `AvStepItem` 为内部条目控件，业务代码一般**不直接声明**；以下属性由 `AvSteps` 在条目生成时写入。

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Index` | `int` | `0` | 步骤序号（0 基），显示为 `Index + 1` |
| `Title` | `string?` | `null` | 步骤标题 |
| `Description` | `string?` | `null` | 步骤描述 |
| `Icon` | `object?` | `null` | 自定义图标内容（任意对象）；非空时替代默认序号/对勾/错误图标 |
| `Status` | `StepsStatus` | `Wait` | **最终生效状态**（推导结果，非原始覆盖值），驱动 `:status-*` 伪类 |
| `IsDisabled` | `bool` | `false` | 禁用（不可点击、不聚焦、文字/圈弱化） |
| `IsLast` | `bool` | `false` | 是否为最后一步（隐藏尾部连线） |
| `IsClickable` | `bool` | `false` | 是否可点击（由 AvSteps.IsClickable 注入） |
| `Direction` | `StepsDirection` | `Horizontal` | 布局方向（由父级注入，决定连线走向） |
| `LabelPlacement` | `StepsLabelPlacement` | `Horizontal` | 标签位置（由父级注入） |
| `Variant` | `StepsVariant` | `Default` | 变体（由父级注入） |
| `Size` | `StepsSize` | `MD` | 尺寸档位（由父级注入，驱动 `:size-*` 伪类） |

### 2.4 使用示例

```xml
<!-- 声明式：Steps 集合 -->
<avsteps:AvSteps Current="{Binding Current}"
                 Status="Process"
                 Direction="Horizontal"
                 IsClickable="True"
                 StepCommand="{Binding JumpCommand}">
  <avsteps:AvSteps.Steps>
    <avsteps:StepItem Title="填写信息" Description="第一步：填写基础资料" />
    <avsteps:StepItem Title="确认内容"  Description="第二步：核对提交内容" IsDisabled="True" />
    <avsteps:StepItem Title="提交完成"  Description="第三步：提交并等待结果" />
  </avsteps:AvSteps.Steps>
</avsteps:AvSteps>
```

```csharp
// ItemsSource 模式：业务对象集合 + 属性名映射
public class OrderStep { public string? Name { get; set; } public string? Detail { get; set; } }

var vm = new
{
    Steps = new[] { new OrderStep { Name = "下单", Detail = "生成订单" }, /* ... */ },
};

// XAML: <avsteps:AvSteps ItemsSource="{Binding Steps}" TitlePath="Name" DescriptionPath="Detail" />
```

> 数据入口优先级：`ItemsSource != null` → 使用 ItemsSource（映射生成 StepItem）；否则使用 `Steps`；两者皆空 → 不渲染任何步骤。

---

## 3. 枚举类型

### 3.1 StepsDirection

```csharp
/// <summary>
/// 步骤条布局方向。
/// </summary>
public enum StepsDirection
{
    /// <summary>水平：步骤从左到右，连线向右</summary>
    Horizontal,
    /// <summary>垂直：步骤从上到下，连线向下</summary>
    Vertical
}
```

### 3.2 StepsStatus

```csharp
/// <summary>
/// 步骤状态。作为全局 Status 时仅作用于当前步；作为 StepItem.Status 时覆盖单步。
/// </summary>
public enum StepsStatus
{
    /// <summary>等待（中性色圈）</summary>
    Wait,
    /// <summary>进行中（主色圈 + 序号）</summary>
    Process,
    /// <summary>已完成（主色圈 + 对勾，连线变主色）</summary>
    Finish,
    /// <summary>出错（错误色圈 + 错误图标，标题变红）</summary>
    Error
}
```

### 3.3 StepsVariant

```csharp
/// <summary>
/// 步骤条视觉变体。
/// </summary>
public enum StepsVariant
{
    /// <summary>默认：圆圈 + 序号/图标 + 直线连线</summary>
    Default,
    /// <summary>导航：箭头形分段（参考 Ant Design Steps Navigation），整段可点击</summary>
    Navigation,
    /// <summary>圆点：小圆点代替圆圈，不显示序号/图标</summary>
    Dot
}
```

### 3.4 StepsSize

```csharp
/// <summary>
/// 步骤条尺寸档位。
/// </summary>
public enum StepsSize
{
    /// <summary>小：圈直径 24，字号 12</summary>
    SM,
    /// <summary>中（默认）：圈直径 32，字号 14</summary>
    MD,
    /// <summary>大：圈直径 40，字号 16</summary>
    LG
}
```

### 3.5 StepsLabelPlacement

```csharp
/// <summary>
/// 步骤标签（标题/描述）相对圆圈的位置。
/// </summary>
public enum StepsLabelPlacement
{
    /// <summary>标题在圆圈右侧（Ant Design 默认）</summary>
    Horizontal,
    /// <summary>标题在圆圈下方（Ant Design labelPlacement="vertical"）</summary>
    Vertical
}
```

---

## 4. 数据模型与 ItemsSource 映射

### 4.1 StepItem 数据模型

`StepItem` 为纯数据类（`Av.Steps.Models`，非控件），`AvSteps` 推导后回写只读字段。

| 成员 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `Title` | `string?` | `null` | 步骤标题 |
| `Description` | `string?` | `null` | 步骤描述 |
| `Icon` | `object?` | `null` | 自定义图标（任意内容，如 `Path` 几何 / 文本 / 控件）。非空时替代该步默认序号/对勾/错误图标（Dot 变体除外，见 §6.3） |
| `Status` | `StepsStatus?` | `null` | **单步状态覆盖**。有值 → 该步最终状态 = 该值（**优先于一切全局推导**，忽略位置）；`null` → 跟随全局推导（§6） |
| `IsDisabled` | `bool` | `false` | 禁用该步：不可点击、不聚焦、视觉弱化 |
| `Data` | `object?` | `null` | ItemsSource 模式下的原始业务对象（控件注入，供命令/事件取回上下文）；声明式用法恒为 `null` |

> **Status 覆盖规则（一句话）**：`StepItem.Status` 有值即生效，`null` 才参与全局推导——覆盖优先于位置推导，且覆盖不受 `Current` 前后位置限制（如「未来步」也可显示 Process/Error）。

### 4.2 ItemsSource 对象映射

当 `ItemsSource != null` 时，`AvSteps` 为每个原始对象生成 `StepItem`：

```
StepItem = new StepItem
{
    Title       = TitlePath != null ? GetProp(obj, TitlePath) ?? "" : null,
    Description = DescriptionPath != null ? GetProp(obj, DescriptionPath) ?? "" : null,
    Data        = obj,          // 原始对象
    Status      = null,         // 对象映射不支持逐项状态覆盖（v1）；需要覆盖用声明式 Steps
    IsDisabled  = false,
    Icon        = null
}
```

- `GetProp`：`obj.GetType().GetProperty(path)?.GetValue(obj)`；属性不存在或值为 `null` → 空字符串，**静默不抛异常**
- 映射模式不支持逐项 `Status` / `Icon` / `IsDisabled` 覆盖（v1 限制，见 §16）；如需完整控制使用声明式 `Steps`
- `EffectiveSteps` 中的 `Data` 即原始对象，`StepClickedEventArgs.Data` 与 `StepCommand` 参数（`StepItem.Data`）可据此还原上下文

---

## 5. 路由事件

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `StepClicked` | Bubble | `StepClickedEventArgs` | 用户点击某一步（仅 `IsClickable = true` 且该步未禁用时触发）。触发后按序执行：更新 `Current` → 调用 `StepCommand` |
| `CurrentChanged` | Bubble | `CurrentChangedEventArgs` | `Current` 变化后触发（来源：用户点击跳转或代码赋值） |

### StepClickedEventArgs 数据

| 字段 | 类型 | 说明 |
|------|------|------|
| `Index` | `int` | 被点击步的索引（0 基） |
| `Item` | `StepItem?` | 被点击步的推导后数据 |
| `Data` | `object?` | ItemsSource 模式下对应的原始业务对象（等价 `Item.Data`） |

### CurrentChangedEventArgs 数据

| 字段 | 类型 | 说明 |
|------|------|------|
| `OldValue` | `int` | 变化前的 `Current` |
| `NewValue` | `int` | 变化后的 `Current`（已钳制） |

---

## 6. 状态推导规则

> **本章为 E6.2 的直接实现依据**：`AvSteps` 在任何相关属性变化后必须按本节规则重算 `EffectiveSteps`，并把结果写入各 `AvStepItem`。

### 6.1 输入与优先级

状态推导有且仅有三个输入，优先级从高到低：

```
① StepItem.Status（单步覆盖）  —— 有值即生效，忽略位置
② 位置推导（i 与 EffectiveCurrent 的关系）
③ 全局 Status（只作用于当前步）
```

### 6.2 推导算法（伪代码，E6.2 按此实现）

```csharp
int count = effectiveSteps.Count;
int effectiveCurrent = count == 0 ? -1 : Math.Clamp(Current, 0, count - 1); // Current 钳制

for (int i = 0; i < count; i++)
{
    var item = effectiveSteps[i];

    // ① 单步覆盖最高优先级
    if (item.Status.HasValue)
    {
        item.EffectiveStatus = item.Status.Value;
    }
    // ② 位置推导
    else if (i < effectiveCurrent)
    {
        item.EffectiveStatus = StepsStatus.Finish;   // 当前步之前 → 自动 Finish
    }
    else if (i == effectiveCurrent)
    {
        item.EffectiveStatus = Status;               // 当前步 → 全局 Status（默认 Process）
    }
    else
    {
        item.EffectiveStatus = StepsStatus.Wait;     // 之后 → Wait
    }

    item.Index  = i;
    item.IsLast = i == count - 1;
}
```

**关键点**：

1. `Current` 先钳制再参与推导：`Current < 0` → 0（第 0 步为 Process）；`Current >= Count` → `Count - 1`（最后一步为 Process）；`Count == 0` → 不生成任何条目，`EffectiveCurrent = -1`
2. 全局 `Status` 是**枚举值直通**：`Status = Finish` 时当前步显示 Finish（整条链 ≤ Current 全 Finish）；`Status = Wait` 时当前步显示 Wait（整条链仅 < Current 为 Finish）
3. 单步覆盖**忽略位置**：未来步可被覆盖为 Process/Error/Finish，过去步也可被覆盖为 Wait（用户显式表达，控件不纠正）
4. **连线状态**：第 `i` 步之后的那段连线，仅当 `EffectiveStatus(i) == Finish` 时使用主色（`Steps.Line.Fill`），其余（Wait/Process/Error）一律中性色（`Steps.Line.Bg`）。Error 步的出线保持中性——与 Ant Design 一致
5. 覆盖只影响**该步本身**的圈/文字/图标颜色；`IsLast` 尾部无连线；`IsDisabled` 不参与状态推导（禁用与状态正交）

### 6.3 推导结果 → 视觉行为对照

| EffectiveStatus | 圈 | 圈内容 | 标题 | 尾部连线 |
|-----------------|-----|--------|------|----------|
| Wait | `Steps.Circle.Wait.Background`（白/深底）+ `Steps.Circle.Wait.Border` | 序号（灰，`Steps.Circle.Wait.Icon`） | 默认色 | 中性 |
| Process | `Steps.Circle.Process.Fill`（主色） | 序号（白，`Steps.Circle.Check`） | 默认色 | 中性 |
| Finish | `Steps.Circle.Finish.Fill`（主色） | 对勾（白，`Steps.Circle.Check`） | 默认色 | **主色** |
| Error | `Steps.Circle.Error.Fill`（错误色） | 错误图标（白，`Steps.Circle.Check`） | **红色**（`Steps.Title.ForegroundError`） | 中性 |

> 图标优先级：`StepItem.Icon != null` → 自定义图标；否则按状态取序号/对勾/错误图标。**Dot 变体**下不显示任何圈内容（含自定义 Icon），圈退化为小圆点。

### 6.4 推导触发时机

以下任一变化必须触发 `EffectiveSteps` 重算并刷新条目：

- `Steps` / `ItemsSource` / `TitlePath` / `DescriptionPath`（结构变化 → 整体重建条目）
- `Current` / `Status`（仅重算状态，尽量复用既有 `AvStepItem` 实例，仅更新属性与伪类）

---

## 7. 主题资源令牌

> 本组件**不写 SemanticRule**。所有画刷由 `GenericComponentBrushRule` 按命名约定自动推导（`Av.Brush.Steps.*` 前缀），E6.2 只需：① 模板 `DynamicResource` 引用；② `Themes/tokens/steps.toml` 声明 + `keys.toml` include。推导依据见 `Document/主题系统-通用组件规则.md`，下表「推导」列标注命中的规则分支。

### 7.1 画刷令牌（Av.Brush.Steps.*，19 个）

| 令牌键 | 推导依据（命中分支） | Light 默认 | Dark 默认 | 用途 |
|--------|----------------------|-----------|----------|------|
| `Steps.Circle.Wait.Background` | 含 `Background` → 中性容器 | `#FFFFFF` | `palette:Neutral:800` | Wait 圈底色（白底，Ant 一致） |
| `Steps.Circle.Wait.Border` | 含 `Border` → 中性边框 | `palette:Neutral:300` | `palette:Neutral:600` | Wait 圈 1px 边框 |
| `Steps.Circle.Wait.Icon` | 含 `Icon` → 中性图标 | `palette:Neutral:300` | `palette:Neutral:600` | Wait 圈内序号（弱化灰） |
| `Steps.Circle.Process.Fill` | 含 `Fill` → 主色 | `palette:Primary:500` | `palette:Primary:400` | Process 圈填充 |
| `Steps.Circle.Finish.Fill` | 含 `Fill` → 主色 | `palette:Primary:500` | `palette:Primary:400` | Finish 圈填充 |
| `Steps.Circle.Error.Fill` | 含 `Error` → 错误色 | `palette:Error:500` | `palette:Error:400` | Error 圈填充 |
| `Steps.Circle.Check` | 含 `Check` → 浅色前景 | `palette:Neutral:50` | `palette:Neutral:50` | **彩色圈上的内容**（Process 序号 / Finish 对勾 / Error 图标，共用，白） |
| `Steps.Circle.FocusRing` | 含 `Focus` → 主色半透明 | `palette:Primary:500`（α 0.5） | `palette:Primary:400`（α 0.5） | 可点击项 `:focus-visible` 焦点环 |
| `Steps.Circle.Disabled.Background` | 含 `Background` → 中性容器 | `palette:Neutral:100` | `palette:Neutral:700` | 禁用圈底色 |
| `Steps.Circle.Disabled.Border` | 含 `Border` → 中性边框 | `palette:Neutral:300` | `palette:Neutral:400` | 禁用圈边框 |
| `Steps.Circle.Disabled.Foreground` | 含 `Foreground` → 中性实色 | `palette:Neutral:600` | `palette:Neutral:200` | 禁用圈内序号 / 勾 / 错误图标 |
| `Steps.Line.Bg` | 含 `Bg` → 中性基底 | `palette:Neutral:200` | `palette:Neutral:700` | 未完成连线 |
| `Steps.Line.Fill` | 含 `Fill` → 主色 | `palette:Primary:500` | `palette:Primary:400` | 已完成连线 |
| `Steps.Title.Foreground` | 含 `Foreground` → 主要文字 | `palette:Neutral:900` | `palette:Neutral:50` | 标题默认色 |
| `Steps.Title.ForegroundError` | 含 `Error` → 错误色 | `palette:Error:500` | `palette:Error:400` | Error 步标题 |
| `Steps.Title.ForegroundDisabled` | 含 `Disabled` → 中性实色 | `palette:Neutral:600`（实色） | `palette:Neutral:200`（实色） | 禁用步标题 |
| `Steps.Description.Foreground` | 含 `Description` → 说明文字 | `palette:Neutral:500` | `palette:Neutral:400` | 描述默认色 |
| `Steps.Description.ForegroundError` | 含 `Error` → 错误色 | `palette:Error:500` | `palette:Error:400` | Error 步描述 |
| `Steps.Navigation.Fill` | 含 `Fill` → 主色 | `palette:Primary:500` | `palette:Primary:400` | Navigation 段底色（Process/Finish 段） |
| `Steps.Navigation.Bg` | 含 `Bg` → 中性基底 | `palette:Neutral:200` | `palette:Neutral:700` | Navigation 段底色（Wait 段） |
| `Steps.Navigation.Foreground` | 含 `Foreground` → 主要文字 | `palette:Neutral:900` | `palette:Neutral:50` | Navigation Wait 段文字（深字） |
| `Steps.Navigation.Check` | 含 `Check` → 浅色前景 | `palette:Neutral:50` | `palette:Neutral:50` | Navigation 主色段文字（白字） |

### 7.2 尺寸令牌（Av.Double.Steps.*，15 个）

| 令牌键 | 默认值 | 说明 |
|--------|--------|------|
| `Av.Double.Steps.Circle.SizeSM` | 24 | 圈直径（SM） |
| `Av.Double.Steps.Circle.SizeMD` | 32 | 圈直径（MD，默认） |
| `Av.Double.Steps.Circle.SizeLG` | 40 | 圈直径（LG） |
| `Av.Double.Steps.Circle.FontSizeSM` | 12 | 圈内序号字号（SM） |
| `Av.Double.Steps.Circle.FontSizeMD` | 14 | 圈内序号字号（MD） |
| `Av.Double.Steps.Circle.FontSizeLG` | 16 | 圈内序号字号（LG） |
| `Av.Double.Steps.Dot.SizeSM` | 6 | Dot 变体圆点直径（SM） |
| `Av.Double.Steps.Dot.SizeMD` | 8 | Dot 变体圆点直径（MD） |
| `Av.Double.Steps.Dot.SizeLG` | 10 | Dot 变体圆点直径（LG） |
| `Av.Double.Steps.Title.FontSize` | 14 | 标题字号 |
| `Av.Double.Steps.Description.FontSize` | 12 | 描述字号 |
| `Av.Double.Steps.Line.Thickness` | 1 | 连线厚度（水平/垂直共用） |
| `Av.Double.Steps.Item.Spacing` | 24 | 步骤间距（水平方向：相邻步骤水平间隙；垂直方向：相邻步骤垂直间隙，Ant 均 24） |
| `Av.Double.Steps.Label.Spacing` | 8 | 圈与标签（标题）的间距 |
| `Av.Double.Steps.Navigation.Height` | 32 | Navigation 分段高度 |

### 7.3 其他令牌（厚度 / 时长 / 缓动，3 个）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Thickness.Steps.Circle.Border` | Thickness | `1` | Wait 圈边框厚度 |
| `Av.Duration.Steps.StatusChange` | Duration | `0:0:0.200` | 状态切换过渡（圈填充色/连线色渐变） |
| `Av.Easing.Steps.StatusChange` | Easing | `CubicOut` | 状态切换缓动 |

### 7.4 Finish 状态用主色还是 Success 色：**用主色（Primary）**

**结论**：`Finish` 的圈填充、连线、Navigation 分段统一使用 **Primary 主色**，不使用 Success 绿。理由：

1. **生态一致**：Ant Design 与 Element Plus 默认对已完成步骤均使用主色（`#1677ff` / `#409eff`），绿色仅用于 `finish-status="success"` 显式指定或整个流程最终成功态。跟随生态 = 用户迁移零心智成本。
2. **语义区分**：步骤条表达的是**过程推进**（"走到第几步"），主色链传达"当前处于哪一阶段"；Success 绿表达的是**结果性成功**（"全部完成且成功"）。两者语义不同，混用会让"步骤链位置"与"最终结果"混淆。
3. **无障碍对比度**：主色 500 底 + 白字（`Neutral:50`）对比度 ≈ 4.6:1，满足 WCAG AA；Success 500 绿（≈ `#52c41a`）底 + 白字仅 ≈ 2.2:1，不达标。用主色在无障碍上更优。
4. **可扩展性**：本组件 `StepsStatus` 枚举无 Success 值（v1）。未来如需"成功强调"，可新增 `finish-status` 类属性或扩展枚举，届时在 toml 增加 `Steps.Circle.Finish.FillSuccess` 等键即可（含 `Success` 段的键由通用规则自动映射 Success 调色板，无需 Rule）。

> ⚠️ **命名避坑（E6.2 必须遵守）**：通用规则按**片段匹配**推导，键名改动会导致推导结果错误：
> - 彩色填充圈必须用 `.Fill` 段（→ 主色/状态色）；**切勿**用 `.Background` 段（→ 强制映射中性白/深底）。
> - Wait 圈恰相反，用 `.Background` + `.Border` + `.Icon` 段（中性容器语义）。
> - 彩色圈上的内容（序号/对勾/错误图标）必须用 `.Check` 段（→ `Neutral:50` 白）。**切勿**把 Error 写进内容键（如 `Steps.Circle.Error.Check`）——含 `Error` 段的键会被推导为 Error 调色板，而非白色前景。
> - 验证方式：Debug 运行 Design 工程，`ThemeKeyAuditor` 会在启动时审计「模板引用 vs toml 声明」一致性；再人工切换 Light/Dark 目检各状态颜色。

---

## 8. 模板结构

### 8.1 AvSteps 模板

```
AvSteps (TemplatedControl)                     ← 只承载条目容器，自身无背景
└── PART_ItemsHost (ItemsControl)              ← 条目宿主
    └── Items:  AvStepItem × N                ← 由代码生成（见 8.3）
```

- `PART_ItemsHost` 的 `ItemsPanel`：`Direction == Horizontal` → `StackPanel Orientation="Horizontal"`；`Direction == Vertical` → `StackPanel Orientation="Vertical"`。由代码在 `OnApplyTemplate` 与 `Direction` 变化时维护（比样式切换 ItemsPanel 简单可靠，样式侧不重复设置）
- 条目间距 `Av.Double.Steps.Item.Spacing` 通过 `ItemsPanel` 的 `Spacing` 绑定该令牌

### 8.2 AvStepItem 模板

```
AvStepItem (TemplatedControl)                  ← 一个步骤
└── PART_ItemRoot (Grid, 2 行 × 2 列)          ← 布局锚点
    │   行 0：圈行；行 1：标签行（LabelPlacement=Vertical 时启用）
    │   列 0：圈列；列 1：标签列（LabelPlacement=Horizontal 时启用）
    ├── PART_Circle (Border)                   ← 圆圈：CornerRadius=9999，W/H=Av.Double.Steps.Circle.SizeMD
    │   │   （States 按 :size-* 覆盖直径；Dot 变体退化为小圆点）
    │   │   背景 = Wait.Background（默认）/ 按 :status-* 覆盖为各 Fill
    │   └── Grid (内容层)
    │       ├── PART_Number (TextBlock)        ← 序号 Index+1；Wait 灰 / Process 白
    │       ├── PART_CheckHost (Grid)          ← 对勾尺寸宿主（W/H=Av.Double.Steps.Circle.CheckSizeMD，:size-* 覆盖）
    │       │   └── PART_Check (Path)          ← 对勾（Finish），白色描边；无显式尺寸，Stretch 缩放后几何居中于宿主
    │       ├── PART_ErrorIcon (Path)          ← 错误图标（Error），白色描边
    │       └── PART_CustomIcon (ContentPresenter) ← StepItem.Icon 内容（非空时显示）
    ├── PART_Label (StackPanel)                ← 标签区（Grid.Row/Column 由 :label-* 伪类切换）
    │   ├── PART_Title (TextBlock)             ← 标题；FontSize=Av.Double.Steps.Title.FontSize
    │   │                                       Foreground=Title.Foreground（:status-error/:disabled 覆盖）
    │   └── PART_Description (TextBlock)       ← 描述；FontSize=Av.Double.Steps.Description.FontSize
    │                                           Foreground=Description.Foreground
    └── PART_Line (Border / Path)              ← 连线：水平 → 列 1 垂直居中（右伸）；垂直 → 行 1 水平居中（下伸）
        （:status-finish → Steps.Line.Fill；其余 → Steps.Line.Bg；
          :last → 隐藏；Navigation 变体 → 箭头 Path 填充段色）
```

### 8.3 条目生成与内容规则（E6.2 实现要点）

1. **生成**：`AvSteps` 在 `OnApplyTemplate` 及结构属性（`Steps` / `ItemsSource` / `TitlePath` / `DescriptionPath`）变化时重建 `PART_ItemsHost.Items`——为每个 `EffectiveSteps[i]` 创建 `AvStepItem`，注入 `Index` / `Title` / `Description` / `Icon` / `Status`（推导值）/ `IsDisabled` / `IsLast` / `IsClickable` / `Direction` / `LabelPlacement` / `Variant` / `Size`
2. **内容可见性**（代码或伪类控制，推荐伪类 + `IsVisible` 转换）：
   - `:status-wait` / `:status-process` → 显示 `PART_Number`
   - `:status-finish` → 显示 `PART_Check`
   - `:status-error` → 显示 `PART_ErrorIcon`
   - `:has-custom-icon`（`Icon != null`）→ 显示 `PART_CustomIcon`，隐藏其余三个
   - `:variant-dot` → 四个内容元素全部隐藏
3. **点击**：`IsClickable && !IsDisabled` 时订阅 `AvStepItem` 指针按下 + 键盘 Enter/Space，触发 §5 事件流
4. **连线**：`PART_Line` 厚度 = `Av.Double.Steps.Line.Thickness`；`:last` 隐藏；`IsLast` 由代码注入（也可用 ItemsControl 最后项索引转换，代码注入更简单）
5. **焦点环**：`:focus-visible` 时 `PART_Circle` 套 1px `Steps.Circle.FocusRing` 边框

### 8.4 PART 常量定义

```csharp
// AvSteps
public static class StepsParts
{
    public const string ItemsHost = "PART_ItemsHost";
}

// AvStepItem
public static class StepItemParts
{
    public const string ItemRoot = "PART_ItemRoot";
    public const string Circle = "PART_Circle";
    public const string Number = "PART_Number";
    public const string CheckHost = "PART_CheckHost";
    public const string Check = "PART_Check";
    public const string ErrorIcon = "PART_ErrorIcon";
    public const string CustomIcon = "PART_CustomIcon";
    public const string Label = "PART_Label";
    public const string Title = "PART_Title";
    public const string Description = "PART_Description";
    public const string Line = "PART_Line";
}
```

---

## 9. 伪类映射

> 全部伪类使用**冒号前缀**（与 XAML 选择器语法一致），由代码 `UpdatePseudoClasses()` 维护（构造 + 相关属性变化时刷新）。

### 9.1 AvSteps 伪类（10 个）

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:direction-horizontal` | `Direction == Horizontal` | 横向布局（ItemsHost 水平 StackPanel） |
| `:direction-vertical` | `Direction == Vertical` | 纵向布局（ItemsHost 垂直 StackPanel） |
| `:variant-default` | `Variant == Default` | 默认圈 + 直线连线 |
| `:variant-navigation` | `Variant == Navigation` | 箭头分段样式 |
| `:variant-dot` | `Variant == Dot` | 圆点样式（隐藏圈内容） |
| `:size-sm` | `Size == SM` | 圈直径 24 / 字号 12 / 对勾 12、线宽 2 |
| `:size-md` | `Size == MD` | 圈直径 32 / 字号 14 / 对勾 14、线宽 2.5 |
| `:size-lg` | `Size == LG` | 圈直径 40 / 字号 16 / 对勾 16、线宽 3 |
| `:label-horizontal` | `LabelPlacement == Horizontal` | 标签在圈右侧 |
| `:label-vertical` | `LabelPlacement == Vertical` | 标签在圈下方 |

> 注：`:label-horizontal` / `:label-vertical` 共 2 个，合计 10 个伪类（上表 10 行）。

### 9.2 AvStepItem 伪类（13 个）

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:status-wait` | `Status == Wait` | 圈 = Wait.Background + Wait.Border，序号灰 |
| `:status-process` | `Status == Process` | 圈 = Process.Fill，序号白 |
| `:status-finish` | `Status == Finish` | 圈 = Finish.Fill，对勾白，**连线主色** |
| `:status-error` | `Status == Error` | 圈 = Error.Fill，错误图标白，标题/描述红 |
| `:clickable` | `IsClickable == true` | 显示点击反馈（悬停/按下），可聚焦 |
| `:disabled` | `IsDisabled == true` | 圈与标题换成禁用灰（`Circle.Disabled.*` / `Title.ForegroundDisabled`），不可点击不聚焦 |
| `:last` | `IsLast == true` | 隐藏尾部连线 |
| `:has-custom-icon` | `Icon != null` | 显示 PART_CustomIcon，隐藏默认序号/图标 |
| `:direction-horizontal` | `Direction == Horizontal` | 连线向右 |
| `:direction-vertical` | `Direction == Vertical` | 连线向下 |
| `:label-horizontal` | `LabelPlacement == Horizontal` | 标签在圈右侧 |
| `:label-vertical` | `LabelPlacement == Vertical` | 标签在圈下方 |
| `:variant-dot` | `Variant == Dot` | 圈退化为圆点 |

> `:pointerover` / `:pressed` / `:focus-visible` 为框架内置伪类，视觉反馈仅在 `:clickable:not(:disabled)` 组合下生效（点击反馈走 `Av.Duration.Steps.StatusChange` 过渡令牌）。`AvStepItem` 的 `Direction` / `LabelPlacement` / `Variant` / `Size` 由父级生成时注入，其伪类在各自属性变化时独立维护。

---

## 10. 主题 token（steps.toml 目标结构）

### 10.1 steps.toml 完整目标 TOML

```toml
# Themes/tokens/steps.toml
# Steps scoped visual states (Av.Brush.Steps.* / Av.Double.Steps.* / Av.Thickness.Steps.* / Av.Duration.Steps.* / Av.Easing.Steps.*)

# ---- 画刷（19 个） ----
[[tokens]]
name = "Steps"
scoped = true
states = [
  # Circle — Wait（中性容器圈）
  "Circle.Wait.Background",
  "Circle.Wait.Border",
  "Circle.Wait.Icon",
  # Circle — 彩色填充圈（Process / Finish / Error）
  "Circle.Process.Fill",
  "Circle.Finish.Fill",
  "Circle.Error.Fill",
  # Circle — 彩色圈上的浅色前景（序号/对勾/错误图标，共用白色）
  "Circle.Check",
  # Circle — 焦点环（可点击项）
  "Circle.FocusRing",
  # 连线
  "Line.Bg",
  "Line.Fill",
  # 文字
  "Title.Foreground",
  "Title.ForegroundError",
  "Title.ForegroundDisabled",
  "Description.Foreground",
  "Description.ForegroundError",
  # Navigation 变体
  "Navigation.Fill",
  "Navigation.Bg",
  "Navigation.Foreground",
  "Navigation.Check"
]

# ---- 尺寸（21 个 double） ----
[[tokens]]
name = "Double"
kind = "double"
values = [
  "Steps.Circle.SizeSM=24",
  "Steps.Circle.SizeMD=32",
  "Steps.Circle.SizeLG=40",
  "Steps.Circle.CheckSizeSM=12",
  "Steps.Circle.CheckSizeMD=14",
  "Steps.Circle.CheckSizeLG=16",
  "Steps.Circle.CheckStrokeSM=2",
  "Steps.Circle.CheckStrokeMD=2.5",
  "Steps.Circle.CheckStrokeLG=3",
  "Steps.Circle.FontSizeSM=12",
  "Steps.Circle.FontSizeMD=14",
  "Steps.Circle.FontSizeLG=16",
  "Steps.Dot.SizeSM=6",
  "Steps.Dot.SizeMD=8",
  "Steps.Dot.SizeLG=10",
  "Steps.Title.FontSize=14",
  "Steps.Description.FontSize=12",
  "Steps.Line.Thickness=1",
  "Steps.Item.Spacing=24",
  "Steps.Label.Spacing=8",
  "Steps.Navigation.Height=32"
]

# ---- 厚度（1 个 thickness） ----
[[tokens]]
name = "Thickness"
kind = "thickness"
values = ["Steps.Circle.Border=1"]

# ---- 动画时长（1 个 duration） ----
[[tokens]]
name = "Duration"
kind = "duration"
values = ["Steps.StatusChange=0:0:0.200"]

# ---- 动画缓动（1 个 easing） ----
[[tokens]]
name = "Easing"
kind = "easing"
values = ["Steps.StatusChange=CubicOut"]
```

### 10.2 keys.toml 接入

在 `Themes/keys.toml` 的 include 区追加（保持与现有顺序一致的风格，建议插在 `progress.toml` 之后）：

```toml
#include "tokens/steps.toml"
```

### 10.3 主题文件分层（E6.2）

| 文件 | 内容 |
|------|------|
| `Themes/Steps.Resources.axaml` | 本组件私有资源（如需尺寸别名/过渡 DSL，参照 Button 分层；v1 可直接省并到 States） |
| `Themes/Steps.Template.axaml` | `AvSteps` + `AvStepItem` 的 ControlTemplate（§8 结构） |
| `Themes/Steps.States.axaml` | §9 全部伪类选择器（`/template/` 引用 PART 覆盖属性） |
| `Themes/Steps.Base.axaml` | 整合入口（引用 Template + States） |
| `Themes/Generic.axaml` | `avares://Av.Steps/Themes/Steps.Base.axaml` 引用（Avalonia 12 绝对 URI） |

### 10.4 动画接入

- 状态切换过渡：圈填充色 / 连线色使用 `Av.Transition.Steps.StatusChange` 风格过渡或 `TransitionBehavior`，时长/缓动取 `Av.Duration.Steps.StatusChange` / `Av.Easing.Steps.StatusChange`
- `ReducedMotion`：`ThemeManager.MotionScale == 0` 时禁用过渡（框架统一处理，模板不得写死 `Duration="0:0:0.2"`）

---

## 11. 键盘交互与焦点链

| 按键 | 行为 |
|------|------|
| `Tab` / `Shift+Tab` | 在可点击步骤（`IsClickable && !IsDisabled`）之间移动焦点；`IsClickable = false` 时无任何条目可聚焦 |
| `Enter` / `Space` | 在聚焦的可点击步骤上触发点击（等价鼠标，走 §5 事件流） |
| `←` / `→`（横向）/ `↑` / `↓`（纵向） | 在步骤间移动焦点 —— **可选增强，v1 非必须**（任务标注） |
| `Home` / `End` | 跳到首/末步 —— 可选增强，v1 非必须 |

焦点链规则：

1. `AvStepItem.Focusable = IsClickable && !IsDisabled`（代码在生成/属性变化时设置）
2. 键盘触发的焦点视觉：`:focus-visible` → `PART_Circle` 套 `Steps.Circle.FocusRing` 1px 边框（不依赖颜色单通道，见 §12）
3. 点击跳转后焦点停留在被点击步（不强制移焦到新 Current 步——与 Ant 一致）
4. 无焦点陷阱需求：步骤条是页面内容的一部分，焦点可自然移入/移出

---

## 12. 无障碍（Accessibility）

1. **语义角色**：`AvSteps` 设置 `AutomationProperties.AutomationId = "Steps"`、`Role = "list"`；每个 `AvStepItem` 设 `Role = "listitem"`、`AutomationProperties.Name = "{Title}"`、`IsVisible` 语义随 `:disabled`
2. **状态播报**：当前步（Process）设 `AutomationProperties.HelpText` 或 `AccessKey` 声明「当前步骤」，帮助读屏区分位置；状态变化播报依赖 Name/描述文本（信息同时以文本承载，非仅颜色）
3. **键盘可达**：可点击步骤 Tab 可达、Enter/Space 可触发（§11）；禁用步不聚焦
4. **不依赖颜色单通道**：状态同时由 圈内容差异（序号/对勾/错误图标）+ 文字呈现，颜色仅作增强（符合 §3.5「关键状态不得仅靠颜色区分」）
5. **对比度**：白字（`Neutral:50`）on 主色 500 ≈ 4.6:1、on 错误色 500 ≈ 5.9:1，均满足 WCAG AA；Wait 灰字 on 白底 ≈ 2.5:1 属**刻意弱化**（非信息承载通道，序号旁有文字标题）；标题/描述满足 AA。此为 Finish 用主色而非 Success 色的附加理由（Success 绿 + 白字不达标）
6. **ReducedMotion**：状态过渡随 `MotionScale == 0` 禁用

---

## 13. 与 Ant Design Steps / Element Plus Steps 对比

| 特性 | Ant Design Steps（Web） | Element Plus Steps（Vue） | **AvSteps（v1）** |
|------|------------------------|--------------------------|-------------------|
| 数据入口 | `items`（数组） | `steps`（数组） | `Steps`（StepItem 集合）+ `ItemsSource`（对象映射） |
| 当前步 | `current`（默认 0） | `active`（默认 0） | `Current`（钳制 [0, Count-1]） |
| 全局状态 | `status`（作用于当前步，默认 process） | `process-status` / `finish-status` | `Status`（Wait/Process/Finish/Error，作用于当前步） |
| 方向 | `direction`（horizontal/vertical） | `direction` | `Direction` |
| 变体 | 默认 + navigation + 简版（progress 类） | 默认 + dot | `Variant`：Default / Navigation / Dot |
| 标签位置 | `labelPlacement`（vertical 时标题在圈下） | `align-center`（居中） | `LabelPlacement`（Horizontal/Vertical） |
| 尺寸 | `size`（small/默认） | 无 | `Size`（SM/MD/LG 三档） |
| 点击 | 无内建点击语义（需自包） | `@click` 自定义 | `IsClickable` + `StepClicked` + `StepCommand` |
| 单步覆盖 | `status`（item 级，支持 error/finish/wait/process） | `status`（item 级） | `StepItem.Status`（最高优先级覆盖） |
| 自定义图标 | `icon` | `icon` | `StepItem.Icon` |
| 禁用 | 无 | `disabled`（item 级） | `StepItem.IsDisabled` |
| 完成色 | 主色（`finish-status="success"` 才绿） | 主色 | **主色**（§7.4 取舍理由） |
| 连线着色 | 已完成段主色 | 已完成段主色 | `EffectiveStatus == Finish` 段主色 |
| 键盘 | 无内建 | 无内建 | Tab + Enter/Space（v1）；方向键可选增强 |
| 受控 | current 受控 | active 受控 | `Current` 双向绑定 + `CurrentChanged` |

**差异设计说明**：

1. **点击跳转是本组件独有**：Ant/Element 步骤条默认不可点击，AvSteps 提供 `IsClickable` 开关（默认关，保持与生态一致；开即得导航式体验）
2. **对象映射**：Ant/Element 需逐项构造对象，AvSteps 额外提供 `ItemsSource + TitlePath/DescriptionPath` 反射映射，适配 MVVM 业务集合
3. **全局状态语义一致**：均只作用于当前步——迁移时 `status` / `process-status` 直接对应 `Status`

---

## 14. 单元测试矩阵

> E6.2 建立 `Av.Steps.Tests` 项目（参照 `Av.Button.Tests` / `Av.Slider.Tests`），以下 ≥14 用例为验收基线。

| # | 用例 | 预期 |
|---|------|------|
| 1 | 属性默认值 | `Current=0` / `Direction=Horizontal` / `Status=Process` / `Variant=Default` / `Size=MD` / `LabelPlacement=Horizontal` / `IsClickable=false` / `ItemsSource=null` / `Steps` 为空列表 / `TitlePath=null` / `DescriptionPath=null` / `StepCommand=null` |
| 2 | 空数据不崩溃 | `Steps` 空 + `ItemsSource=null` → `EffectiveSteps` 空、`EffectiveCurrent=-1`、无异常、无条目生成 |
| 3 | Current 下界钳制 | 3 步，`Current=-3` → `EffectiveCurrent=0`，第 0 步为 Process |
| 4 | Current 上界钳制 | 3 步，`Current=99` → `EffectiveCurrent=2`，第 2 步为 Process |
| 5 | 状态推导矩阵（无覆盖） | 3 步，`Current=1`：`Status=Process` → [Finish,Process,Wait]；`Status=Error` → [Finish,Error,Wait]；`Status=Finish` → [Finish,Finish,Wait]；`Status=Wait` → [Finish,Wait,Wait] |
| 6 | item 覆盖优先于全局 | `Steps[1].Status=Error`，`Current=1`，`Status=Process` → step1=Error（忽略全局） |
| 7 | item 覆盖未来步 | `Steps[2].Status=Process`，`Current=1` → step2=Process（覆盖忽略位置） |
| 8 | item.Status=null 跟随推导 | `Steps[i].Status=null` → 与用例 5 推导一致 |
| 9 | ItemsSource 对象映射 | `TitlePath="Name"` / `DescriptionPath="Desc"` → 各步 Title/Description 正确填充，`Data` = 原始对象 |
| 10 | TitlePath 缺属性 | `TitlePath="NoSuchProp"` → 空字符串，不抛异常 |
| 11 | 方向切换 | `Horizontal→Vertical` → PART_ItemsHost 面板方向变 + `:direction-*` 伪类唯一生效 |
| 12 | Variant 切换 | `Default→Dot→Navigation` → `:variant-*` 伪类唯一生效（含隐藏圈内容逻辑） |
| 13 | Size / LabelPlacement 切换 | SM/MD/LG → `:size-*` 唯一生效；Horizontal/Vertical → `:label-*` 唯一生效 |
| 14 | 点击跳转 | `IsClickable=true` 点击第 2 步 → `StepClicked` 触发一次（`Index=2`）+ `Current=2` |
| 15 | IsClickable=false 点击 | 无 `StepClicked`、`Current` 不变 |
| 16 | IsDisabled 点击 | `Steps[1].IsDisabled=true`，点击 → 无 `StepClicked` |
| 17 | StepCommand | 点击后命令执行一次，参数为该步 `StepItem`（`Data` 正确） |
| 18 | 键盘 Enter | `IsClickable=true`，聚焦第 1 步 + Enter → `StepClicked(Index=0)` |
| 19 | Current 变化重算 | `Current` 1→2 → 各步 `EffectiveStatus` 重算 + 各 `AvStepItem` `:status-*` 伪类刷新 |
| 20 | 连线状态 | 3 步 `Current=1` → step0 出线主色（`Steps.Line.Fill`）、step1/step2 出线中性；`:last` 步无连线 |
| 21 | 主题令牌完整性 | Debug 启动 `ThemeKeyAuditor`：19 画刷键无「缺失/未解析」报告；Light/Dark 两套值可解析 |

> 用例 1-8、11-19 为纯逻辑/行为测试（无模板亦可断言推导与伪类）；用例 9-10 需注入假业务对象；用例 20-21 需模板已应用（`OnApplyTemplate` 后断言 `PART_Line` 画刷）。

---

## 15. Demo 区规划

Demo 位于 `Gallery/Views/StepsDemo/`（`StepsDemoView.axaml` + `StepsDemoViewModel.cs`），注册 `Routes.StepsDemo` + `RouteRegistry` 工厂 + `AppShellView.axaml` 侧边栏「Steps 步骤条」入口，`Gallery/AvGallery.csproj` 引用 `Av.Steps`，`App.axaml` 引入 `avares://Av.Steps/Themes/Generic.axaml`。

**共 10 区**：

| 区 | 标题 | 覆盖内容 |
|----|------|----------|
| 1 | 基础横向 | 4 步 Default 变体，`Current` 受控推进（「上一步/下一步」按钮），观察状态推导 Finish→Process→Wait |
| 2 | 纵向 | `Direction=Vertical`，连线向下，含描述长文本换行 |
| 3 | Dot 变体 | `Variant=Dot`，3 档尺寸对比，观察无序号圆点 |
| 4 | Navigation 变体 | `Variant=Navigation` + `IsClickable=true`，箭头分段可点击跳转 |
| 5 | 错误状态 | `Status=Error` 联动 `Current=2`：第 3 步红圈 + 红标题，观察错误图标 |
| 6 | 可点击跳转 + 命令 | `IsClickable=true` + `StepCommand`，点击记录日志（Index/Data） |
| 7 | 自定义图标 | `StepItem.Icon`（如 ✓ 几何 / 数字徽标 / 文本），替换默认序号/对勾 |
| 8 | 受控 Current | `Current` 双向绑定 + `CurrentChanged` 事件日志，外部按钮与点击双向驱动 |
| 9 | 标签位置 | 横向 + `LabelPlacement=Vertical`（标题在圈下），与区 1 并排对比 |
| 10 | 尺寸与禁用 | SM/MD/LG 三档并排；含 `IsDisabled` 步骤；`IsClickable=false` 对照组 |

> 全部 10 区覆盖 12 个 AvSteps 属性 + 5 个枚举 + 6 个 StepItem 成员 + 2 个事件 + 1 命令。

---

## 16. 常见问题与已知限制

### Q1：如何把某一步标红（出错）？

```xml
<avsteps:AvSteps Current="2" Status="Error" ...>
  <!-- Status=Error 只作用于当前步（索引 2），显示红圈 + 红标题 -->
</avsteps:AvSteps>
<!-- 或逐项覆盖： -->
<avsteps:StepItem Title="支付" Status="Error" />
```

### Q2：点击某一步后想同时拿到业务对象？

使用 ItemsSource 模式，事件/命令参数中的 `Data` 即原始对象：

```csharp
private void OnStepClicked(object? sender, StepClickedEventArgs e)
    => Console.WriteLine($"点击 {e.Index}: {e.Data}"); // Data = 原始业务对象
```

### Q3：Current 越界会怎样？

不会崩溃。`Current` 先钳制到 `[0, Count-1]` 再推导；`Current=-1` 时第 0 步显示为 Process。空数据时 `EffectiveCurrent=-1`、无条目。

### Q4：Process 步能显示 spinner 吗？

v1 显示**白色序号**（§6.3）。任务标注 spinner 为可选：E6.2 可预留 `:status-process` 下的 spinner 分支（旋转动画走 `Av.Duration.*` 令牌），如时间不足则省略并在本文档版本历史登记。

### Q5：为什么 Wait 圈用 `.Background`、彩色圈用 `.Fill`、内容用 `.Check`？

`GenericComponentBrushRule` 按**片段**推导：`Background` 段 → 中性容器色（白/深底）；`Fill` 段 → 主色/状态色；`Check` 段 → 近白浅色前景。若统一命名会导致错误色阶（详见 §7.4 命名避坑）。**E6.2 不得重命名这些键**，否则需自写 Rule 兜底。

### Q6：Finish 为什么不用绿色（Success）？

见 §7.4：生态一致（Ant/Element 均主色）、语义区分（过程推进 vs 结果成功）、对比度达标（Success 绿 + 白字仅 2.2:1，不满足 WCAG AA）。

### 已知限制（v1）

| # | 限制 | 说明 / 后续 |
|---|------|-------------|
| 1 | ItemsSource 不订阅集合变更通知 | `ObservableCollection` 增删不会自动刷新（v1）；声明式 `Steps` 同样。后续可订阅 `INotifyCollectionChanged` 触发重建 |
| 2 | 对象映射不支持逐项 Status/Icon/IsDisabled | 需要完整控制用声明式 `Steps`（§4.2） |
| 3 | Process spinner 未实现 | 可选增强（Q4） |
| 4 | 方向键/Home/End 焦点导航未实现 | 可选增强（§11），任务标注非必须 |
| 5 | 无 `finish-status="success"` 类属性 | 需要时扩展枚举 + 补 `*.FillSuccess` 键（通用规则已支持 Success 段映射） |
| 6 | Navigation 变体圈仍为圆形 | Ant 导航段内为小方块；v1 简化（保持圆形），后续可加 `Steps.Navigation.Corner` 圆角令牌 |

---

## 17. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.1 | 2026-08-26 | 修复 Finish 对勾在 SM 档撑满圆圈 + 整体偏上（AgriSync 实测反馈）：① 新增 `Steps.Circle.CheckSizeSM/MD/LG`（12/14/16）+ `CheckStrokeSM/MD/LG`（2/2.5/3）6 个 double 令牌，对勾尺寸/线宽随 `:size-*` 档位联动（原固定 16×16 且 `Stretch=Uniform` 撑满盒子，SM 圈 24px 内视觉占比 77% 顶边；现收至 ~60% 与字号协调）；② 对勾改为宿主 Grid（`PART_CheckHost`，尺寸 = CheckSize token）+ 无显式尺寸 Path——Avalonia `Shape.Stretch` 为**左上角对齐**（源码 `CalculateSizeAndTransform` 仅平移 bbox 至原点再缩放，无居中），显式盒子下宽扁几何（11×7.5）只占盒子高度 68% → 对勾偏上 ~1.9px（SM）；Path 布局尺寸 = Stretch 缩放后几何尺寸后居中宿主，几何与序号视觉中心一致 |
| v1.0.0 | 2026-08-12 | 初始文档（Task E6.1）：AvSteps + AvStepItem + StepItem 全量属性/枚举/事件/令牌/伪类/状态推导规则/Demo 规划；Finish 用主色取舍（§7.4）；19 画刷 + 15 尺寸 + 3 其他 = 37 令牌；21 条测试用例规划 |
