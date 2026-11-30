# Av.RangeSlider 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-07-06
> **状态**: 规划中（Task B6.1 - 文档先行）
> **相关任务**: `组件开发后续计划.md` § Phase B · 组件 B6 · Task B6.1 ~ B6.2
> **参考蓝本**: [Av.Slider.md](./Av.Slider.md) / [Av.NumberInput.md](./Av.NumberInput.md) / [Av.Switch.md](./Av.Switch.md)

> **本文档与 Av.Slider.md 高度同步**。`AvRangeSlider` 在 `AvSlider` 基础上扩展**双拇指**、**LowerValue/UpperValue**、**区间约束**。所有未在本文档显式扩展的属性（`TickFrequency` / `Ticks` / `TickPlacement` / `Orientation` / `Size` / `Variant` / `Header` / `IsTooltipVisible` / `TooltipFormat` / `IsReadOnly` / `IsEnabled` / `HasError` / `ErrorMessage`）**完全复用** `Av.Slider.md` 的定义。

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
9. [数据源支持](#9-数据源支持)
10. [验证与夹紧逻辑](#10-验证与夹紧逻辑)
11. [动画集成](#11-动画集成)
12. [视觉规格（尺寸）](#12-视觉规格尺寸)
13. [使用示例](#13-使用示例)
14. [资源令牌完整表](#14-资源令牌完整表)
15. [模板结构（PART 速查）](#15-模板结构part-速查)
16. [键盘交互（详细表）](#16-键盘交互详细表)
17. [无障碍（Accessibility）](#17-无障碍accessibility)
18. [与 FormItem 集成契约](#18-与-formitem-集成契约)
19. [依赖](#19-依赖)
20. [完整 API 速查表](#20-完整-api-速查表)
21. [与 AvSlider / AvNumberInput 的差异](#21-与-avslider--avnumberinput-的差异)
22. [已知边界与后续增强](#22-已知边界与后续增强)

---

## 1. 概述

`AvRangeSlider` 是 Av UI 设计系统的**双值范围滑块**组件，提供在 `Min` ~ `Max` 范围内通过**两个拇指**（Lower Thumb + Upper Thumb）选择 `[LowerValue, UpperValue]` 区间的功能。命名空间为 `Av.Slider.Controls`，程序集为 `Av.Slider`（与 `AvSlider` 同一程序集，共享命名空间）。

> **Why 同程序集**：v1.0 阶段 `AvRangeSlider` 与 `AvSlider` 共享 Step / Tick / Orientation / Size / Variant / Theme / Animation 等基础设施；拆为两个程序集会导致重复引用与资源查找路径冲突。v1.1 计划提供 `Av.RangeSlider` 独立包，**仅**对需要 Range 功能的用户按需引用。

### 核心能力（在 Av.Slider 基础上扩展）

- **双拇指（Dual Thumb）**：Lower Thumb 控制 `LowerValue`，Upper Thumb 控制 `UpperValue`
- **区间约束（Range Constraint）**：`MinRange` 强制 `UpperValue - LowerValue ≥ MinRange`；`MaxRange` 强制差值 ≤ `MaxRange`
- **重叠策略（Overlap）**：`AllowOverlap=False`（默认）时拖动 Lower 越过 Upper 会被阻止（保持 `MinRange`）；`AllowOverlap=True` 时允许 Lower/Upper 交叉
- **可视选中区段（Selected Track）**：`LowerValue` 与 `UpperValue` 之间填充 `TrackFill`；区段外为 `TrackBg`
- **范围事件**：`RangeChanged`（任一端变更）/ `RangeCommitted`（两端均松手）
- **冲突解决**：拖动 Lower 时 Upper 撞到 MinRange → 拖动 Upper；Lower 越过 Max → 强制夹紧；Upper 越过 Min → 强制夹紧

### 视觉概览

```
       Horizontal Orientation
   ┌─────────────────────────────────────────┐
   │  ┊        ┊        ┊        ┊        ┊  │
   │━━━━━━━━━━━━●━━━━━━━━━━●━━━━━━━━━━━━━━━━│
   │         Lower         Upper            │
   │          25%          75%              │
   │ Min  0                          100 Max│
   └─────────────────────────────────────────┘
        ↓ 拖任一 Thumb 调整；点击轨道在最近端跳转
```

```
       Vertical Orientation
   ┌──────────┐
   │ Max  100 │ ↑
   │━━━━━━━━●━┤ │  ← Upper Thumb
   │┃        ┃│ │
   │┃        ┃│ │  ← Selected Range（半透明填充）
   │┃        ┃│ │
   │━●━━━━━━━━┤ │  ← Lower Thumb
   │ Min    0 │ ↓
   └──────────┘
```

### 继承关系

`AvRangeSlider` **不**继承自 `AvSlider`（避免 `Value` / `Min` / `Max` 等单值属性带来的语义混淆），而是**独立**继承 `TemplatedControl`，与 `AvSlider` 共享底层枚举类型。

> **Why 不继承 AvSlider**: 双拇指需要同时管理两个 `Value`（`LowerValue` / `UpperValue`），继承单值 `AvSlider` 会让 `Value` 的 setter 行为模糊（应同时改两个？只改 Lower？）。独立类让 API 表面更清晰。

### 范围与关系

- `AvRangeSlider` 与 `AvSlider` 共享 `Av.Slider` 程序集
- `AvRangeSlider` 不依赖 `AvNumberInput` / `AvTextBox`
- `AvRangeSlider` 可直接嵌入 `Av.FormItem` 作为表单域控件（典型场景：价格区间筛选、年龄范围、日期范围）

---

## 2. 属性列表

`AvRangeSlider` 自身定义 16 个属性（其中 9 个与 `AvSlider` 共用枚举 + 7 个新增）。

| 属性名 | 类型 | 默认值 | 来源 | 说明 |
|--------|------|--------|------|------|
| `LowerValue` | `double` | `0` | **新增** | 下限值（包含），受 `Min` / `UpperValue - MinRange` 约束 |
| `UpperValue` | `double` | `100` | **新增** | 上限值（包含），受 `Max` / `LowerValue + MinRange` 约束 |
| `Min` | `double` | `0` | **与 AvSlider 共享** | 最小值 |
| `Max` | `double` | `100` | **与 AvSlider 共享** | 最大值 |
| `Step` | `double` | `1` | **与 AvSlider 共享** | 步进幅度 |
| `MinRange` | `double` | `0` | **新增** | 最小区间宽度（`UpperValue - LowerValue ≥ MinRange`） |
| `MaxRange` | `double?` | `null` | **新增** | 最大区间宽度（`UpperValue - LowerValue ≤ MaxRange`），`null` 表示不限制 |
| `AllowOverlap` | `bool` | `false` | **新增** | `true` 时允许 Lower/Upper 交叉（`LowerValue > UpperValue`） |
| `TickFrequency` | `double` | `0` | **与 AvSlider 共享** | 自动刻度间隔 |
| `Ticks` | `IList<double>?` | `null` | **与 AvSlider 共享** | 自定义刻度集合 |
| `TickPlacement` | `SliderTickPlacement` | `BottomRight` | **与 AvSlider 共享** | 刻度位置 |
| `Orientation` | `SliderOrientation` | `Horizontal` | **与 AvSlider 共享** | 方向 |
| `Size` | `SliderSize` | `MD` | **与 AvSlider 共享** | 尺寸 |
| `Variant` | `SliderVariant` | `Solid` | **与 AvSlider 共享** | 视觉变体 |
| `IsReadOnly` | `bool` | `false` | **与 AvSlider 共享** | 只读 |
| `IsEnabled` | `bool` | `true` | **继承** | 启用 |
| `Header` | `string?` | `null` | **与 AvSlider 共享** | 标题文本 |
| `IsTooltipVisible` | `bool` | `true` | **与 AvSlider 共享** | Tooltip 显示 |
| `TooltipFormat` | `string?` | `null` | **与 AvSlider 共享** | Tooltip 格式 |
| `HasError` | `bool` | `false` | **与 AvSlider 共享** | 错误态 |
| `ErrorMessage` | `string?` | `null` | **与 AvSlider 共享** | 错误消息 |

> v1.0 范围属性统计：`AvRangeSlider` 新增 7 个属性（`LowerValue` / `UpperValue` / `MinRange` / `MaxRange` / `AllowOverlap` + 复用枚举对应属性），与 `AvSlider` 共用 12 个属性。

### 2.1 新增属性详解

#### `LowerValue` / `UpperValue`

| 维度 | 说明 |
|------|------|
| 类型 | `double` |
| 默认 | `0` / `100` |
| 受控 | 双向绑定（TwoWay） |
| 约束 | 受 `Min` / `Max` / `MinRange` / `MaxRange` / `AllowOverlap` 影响 |
| 触发事件 | `RangeChanged`（任一变更均触发，含两端 OldValue / NewValue） |
| 顺序保证 | `LowerValue ≤ UpperValue`（`AllowOverlap=False`）；`AllowOverlap=True` 时可逆序 |

#### `MinRange`

| 维度 | 说明 |
|------|------|
| 类型 | `double` |
| 默认 | `0`（不约束最小区间） |
| 取值 | `>= 0` |
| 行为 | 拖动 Lower 接近 Upper 时阻止越界（保持 `UpperValue - LowerValue >= MinRange`） |
| 触界处理 | 触发 `MinRangeReached` 路由事件 |
| 边界 | `MinRange > Max - Min` 时 Slider 退化为"无解"，**不**阻止但会发出警告 |

#### `MaxRange`

| 维度 | 说明 |
|------|------|
| 类型 | `double?` |
| 默认 | `null`（不约束最大区间） |
| 取值 | `>= MinRange`（若 `MinRange > 0`，则 `MaxRange >= MinRange`） |
| 行为 | 拖动 Upper 远离 Lower 时阻止越界（保持 `UpperValue - LowerValue <= MaxRange`） |
| 触界处理 | 触发 `MaxRangeReached` 路由事件 |

#### `AllowOverlap`

| 维度 | 说明 |
|------|------|
| 类型 | `bool` |
| 默认 | `false` |
| 行为 | `true` 时允许 `LowerValue > UpperValue`（区间为空 / 反向区间） |
| 视觉 | 选中区段**消失**（无 TrackFill），或**反向填充**（v1.0 决策：反向填充） |
| 路由事件 | `RangeOverlap`（进入 overlap 状态时） |

### 2.2 受控 vs 非受控

`AvRangeSlider` 同时支持受控与非受控模式，行为与 `AvSlider` 一致：

- **受控**：外部通过 `TwoWay` 绑定 `LowerValue` / `UpperValue`；用户拖拽时**先**更新内部值，松手时**才**写回绑定源（通过 `RangeCommitted` 事件）
- **非受控**：外部仅设初值；用户拖拽时直接修改

---

## 3. 枚举类型

`AvRangeSlider` **完全复用** `Av.Slider.Enums` 命名空间下的 4 个枚举（`SliderTickPlacement` / `SliderOrientation` / `SliderSize` / `SliderVariant`），**不**新增任何枚举。

### 3.1 复用的枚举

| 枚举 | 行为 | 备注 |
|------|------|------|
| `SliderTickPlacement` | 与 AvSlider 完全一致 | — |
| `SliderOrientation` | 与 AvSlider 完全一致 | 主轴 / 次轴键盘行为也一致 |
| `SliderSize` | 与 AvSlider 完全一致 | 拇指直径同样适用 |
| `SliderVariant` | 与 AvSlider 完全一致 | TrackFill 应用到选中区段 |

### 3.2 新增的枚举

**无**。所有"区间"语义由 `MinRange` / `MaxRange` / `AllowOverlap` 三个属性表达，无需枚举。

---

## 4. 路由事件

`AvRangeSlider` 定义 6 个**直接**（Direct）路由事件 + 2 个**冒泡**（Bubbling）事件，**新增 4 个 Range 特有事件**。

| 事件名 | 策略 | EventArgs | 触发时机 |
|--------|------|-----------|----------|
| `RangeChanged` | Direct | `RangeChangedEventArgs` | `LowerValue` 或 `UpperValue` 任一变更后 |
| `RangeCommitted` | Direct | `RangeCommittedEventArgs` | 两端**均**松手（拖拽结束 / 失焦 / Enter） |
| `LowerDragStarted` | Bubbling | `RangeDragEventArgs` | 用户**开始**拖拽 Lower Thumb |
| `LowerDragCompleted` | Bubbling | `RangeDragEventArgs` | 用户**结束**拖拽 Lower Thumb |
| `UpperDragStarted` | Bubbling | `RangeDragEventArgs` | 用户**开始**拖拽 Upper Thumb |
| `UpperDragCompleted` | Bubbling | `RangeDragEventArgs` | 用户**结束**拖拽 Upper Thumb |
| `MinReached` | Direct | `RoutedEventArgs` | `LowerValue` 被夹紧到 `Min` |
| `MaxReached` | Direct | `RoutedEventArgs` | `UpperValue` 被夹紧到 `Max` |
| `MinRangeReached` | Direct | `RoutedEventArgs` | 区间达到 `MinRange`（拖 Lower 撞 Upper / 拖 Upper 撞 Lower） |
| `MaxRangeReached` | Direct | `RoutedEventArgs` | 区间达到 `MaxRange` |
| `RangeOverlap` | Direct | `RoutedEventArgs` | `AllowOverlap=True` 时 Lower 越过 Upper（进入反向区间） |

> **事件数对比**：`AvRangeSlider` 有 10 个事件（2 个 Range 核心 + 4 个 Drag + 4 个边界），`AvSlider` 有 6 个事件。Range 特有事件：`RangeChanged` / `RangeCommitted` / `MinRangeReached` / `MaxRangeReached` / `RangeOverlap`。

### 4.1 EventArgs 定义

#### `RangeChangedEventArgs`

```csharp
namespace Av.Slider.Events;

public class RangeChangedEventArgs : RoutedEventArgs
{
    public double OldLowerValue { get; }       // 变更前 LowerValue
    public double NewLowerValue { get; }       // 变更后 LowerValue
    public double OldUpperValue { get; }       // 变更前 UpperValue
    public double NewUpperValue { get; }       // 变更后 UpperValue
    public RangeValueChangeSource Source { get; }
    public bool IsLowerChanged => Math.Abs(OldLowerValue - NewLowerValue) > 0;
    public bool IsUpperChanged => Math.Abs(OldUpperValue - NewUpperValue) > 0;
}

public enum RangeValueChangeSource
{
    Unknown,           // 代码 / 绑定赋值
    LowerPointer,      // 拖拽 Lower Thumb
    UpperPointer,      // 拖拽 Upper Thumb
    LowerKeyboard,     // 键盘调整 Lower（Tab 聚焦 Lower 时）
    UpperKeyboard,     // 键盘调整 Upper（Tab 聚焦 Upper 时）
    TrackClick,        // 点击轨道（向最近端跳转）
    Snap,              // IsSnapToTick 对齐后的二次修正
    Clamp,             // Min/Max/MinRange/MaxRange 夹紧后的二次修正
    Overlap            // AllowOverlap 切换时
}
```

#### `RangeCommittedEventArgs`

```csharp
public class RangeCommittedEventArgs : RoutedEventArgs
{
    public double LowerValue { get; }
    public double UpperValue { get; }
    public RangeValueCommitSource Source { get; }
    public bool IsCancelled { get; }
}

public enum RangeValueCommitSource
{
    PointerRelease,  // 拖拽松手（任一 Thumb）
    LostFocus,       // 失焦提交
    EnterKey,        // 按 Enter
    EscapeKey        // 按 Esc 取消（IsCancelled=true）
}
```

#### `RangeDragEventArgs`

```csharp
public class RangeDragEventArgs : RoutedEventArgs
{
    public double StartValue { get; }       // 拖拽开始时的值（Lower 或 Upper）
    public double CurrentValue { get; }     // 拖拽结束时的值
    public bool IsCancelled { get; }        // true: 拖拽被取消
    public RangeThumb Thumb { get; }        // Lower / Upper
}

public enum RangeThumb
{
    Lower,
    Upper
}
```

### 4.2 事件触发时机矩阵

| 触发动作 | `RangeChanged` | `RangeCommitted` | `LowerDragStarted/Completed` | `UpperDragStarted/Completed` | `MinReached` / `MaxReached` | `MinRangeReached` / `MaxRangeReached` | `RangeOverlap` |
|----------|:--------------:|:----------------:|:----------------------------:|:----------------------------:|:--------------------------:|:------------------------------------:|:--------------:|
| 拖拽 Lower 开始 | — | — | ✅ (Started) | — | — | — | — |
| 拖拽 Lower 移动 | ✅ (`Source=LowerPointer`) | — | — | — | 若触界 ✅ | 若触 MinRange ✅ | 若 AllowOverlap=True ✅ |
| 拖拽 Lower 松手 | ✅ | ✅ | ✅ (Completed) | — | — | — | — |
| 拖拽 Upper 开始 | — | — | — | ✅ (Started) | — | — | — |
| 拖拽 Upper 移动 | ✅ (`Source=UpperPointer`) | — | — | — | 若触界 ✅ | 若触 MaxRange ✅ | — |
| 拖拽 Upper 松手 | ✅ | ✅ | — | ✅ (Completed) | — | — | — |
| 按 `←` / `→`（聚焦 Lower） | ✅ (`Source=LowerKeyboard`) | — | — | — | 若触界 ✅ | 若触 MinRange ✅ | — |
| 按 `←` / `→`（聚焦 Upper） | ✅ (`Source=UpperKeyboard`) | — | — | — | 若触界 ✅ | 若触 MaxRange ✅ | — |
| 按 `Home`（聚焦 Lower） | ✅ | — | — | — | ✅ (MinReached) | — | — |
| 按 `End`（聚焦 Upper） | ✅ | — | — | — | ✅ (MaxReached) | — | — |
| 按 `Enter` | — | ✅ (`Source=EnterKey`) | — | — | — | — | — |
| 按 `Esc` 取消拖拽 | — | ✅ (`Source=EscapeKey`, `IsCancelled=true`) | ✅ (Completed, IsCancelled) | ✅ (Completed, IsCancelled) | — | — | — |
| 失焦（有未提交值） | ✅ | ✅ (`Source=LostFocus`) | ✅ (Completed) | ✅ (Completed) | — | — | — |
| 点击轨道（向 Lower 端跳） | ✅ (`Source=TrackClick`) | ✅ (`Source=PointerRelease`) | — | — | — | — | — |
| 点击轨道（向 Upper 端跳） | ✅ (`Source=TrackClick`) | ✅ (`Source=PointerRelease`) | — | — | — | — | — |
| 代码 `range.LowerValue = 25;` | ✅ (`Source=Unknown`, `IsLowerChanged=true`) | — | — | — | 若触界 ✅ | 若触 MinRange ✅ | — |
| 代码 `range.UpperValue = 75;` | ✅ (`Source=Unknown`, `IsUpperChanged=true`) | — | — | — | 若触界 ✅ | 若触 MaxRange ✅ | — |
| Clamp 修正 | ✅ (`Source=Clamp`) | — | — | — | ✅ | ✅ | — |

### 4.3 事件冲突规避

`AvRangeSlider` **不**定义 `ValueChanged` / `ValueCommitted`（避免与 `AvSlider` / `AvNumberInput` 重名）；改用 `RangeChanged` / `RangeCommitted` 表达"区间"语义。订阅时按 sender 实际类型 + 事件名判断。

---

## 5. 主题资源令牌

`AvRangeSlider` **完全复用** `Av.Slider` 的 41 个资源令牌，**不**新增令牌。

> **Why 复用**：选中区段、轨道背景、拇指、Tick、Focus / Tooltip 等视觉元素与 `AvSlider` 完全一致；区分只会造成 token 膨胀。Range 特有视觉（如 `:overlap` 反向填充、`:at-min-range` 高亮）由模板内的伪类直接控制颜色（基于现有 token）。

### 5.1 复用的令牌（41 个）

完整列表参考 [Av.Slider.md §5](#5-主题资源令牌)：

- 24 个画刷（`Av.Brush.Slider.*`）
- 11 个尺寸（`Av.Double.Slider.*`）
- 4 个动画时长（`Av.Duration.Slider.*`）
- 2 个圆角（`Av.Corner.Slider.*`）

### 5.2 不新增的令牌

`AvRangeSlider` **不**为以下 Range 特有视觉新增 token：
- 选中区段填充 → 复用 `Av.Brush.Slider.TrackFill`
- Overlap 状态反色 → 复用 `Av.Brush.Slider.TrackError`
- MinRange 触界高亮 → 复用 `Av.Brush.Slider.ThumbError`

> 未来若 Range 视觉与 Slider 显著分化（如 Range 有独立 `TrackFillHalf` / `TrackFillOverlap`），v1.1 计划新增 `Av.Brush.RangeSlider.*` 命名空间。

---

## 6. 模板结构

`AvRangeSlider` 的默认模板位于 `Av.Slider/Themes/RangeSlider.axaml`（fallback）+ `Av.Theme/Themes/Semantic/RangeSlider.axaml`（主题样式）。

### 6.1 视觉树

```
AvRangeSlider (TemplatedControl)
├── PART_Root              Border (背景, 焦点环, 错误态边框)
│   ├── TrackPanel        Canvas (PART_TrackPanel, ClipToBounds=False,代码端按 LowerValue/UpperValue 定位子元素)
│   │   ├── PART_Track    Border (TrackBg,代码端按 Size 决定厚度)
│   │   ├── PART_SelectedTrack  Border (Lower-Upper 之间选中区段,代码端按 (upperPx - lowerPx) + thumbD/2 设 Width)
│   │   ├── PART_TickBar  Canvas (Tick 标记层, IsHitTestVisible=false)
│   │   ├── PART_LowerThumb  Thumb (下限 Thumb,接受 DragStarted/DragDelta/DragCompleted)
│   │   ├── PART_UpperThumb  Thumb (上限 Thumb,接受 DragStarted/DragDelta/DragCompleted)
│   │   ├── PART_LowerTooltip  Border (Lower 拖拽时显示)
│   │   └── PART_UpperTooltip  Border (Upper 拖拽时显示)
```

### 6.2 PART_ 速查

| PART_ | 类型 | 必填 | 角色 |
|-------|------|------|------|
| `PART_Root` | `Border` | ✅ | 根容器 |
| `PART_TrackPanel` | `Canvas` | ✅ | 绝对定位容器,所有子元素位置由代码端按 LowerValue/UpperValue 计算 |
| `PART_Track` | `Border` | ✅ | 轨道背景;`Width/Height` 由 Size 伪类 + 水平/垂直模式决定 |
| `PART_SelectedTrack` | `Border` | ✅ | 选中区段（`LowerValue` 与 `UpperValue` 之间）;`Left/Top/Width/Height` 由代码端设置 |
| `PART_LowerThumb` | `Thumb` | ✅ | 下限拇指 |
| `PART_UpperThumb` | `Thumb` | ✅ | 上限拇指 |
| `PART_LowerTooltip` | `Border` | ❌ | Lower 拖拽 / 步进 Tooltip |
| `PART_UpperTooltip` | `Border` | ❌ | Upper 拖拽 / 步进 Tooltip |

### 6.3 与 AvSlider 模板的差异

| 差异点 | AvSlider | AvRangeSlider |
|--------|----------|---------------|
| Thumb 数量 | 1 | 2（Lower + Upper） |
| PART_Thumb | ✅ | ❌（拆为 PART_LowerThumb / PART_UpperThumb） |
| PART_SelectedTrack | ❌ | ✅（新增） |
| PART_Tooltip | 1 个 | 2 个（Lower / Upper 各一） |
| TrackFill 渲染 | 模板内 `TrackFill` 子元素 | 单独 `PART_SelectedTrack`（更易动画） |
| Tab 顺序 | 单一 Thumb | Lower → Upper |

### 6.4 选中区段定位算法

```csharp
// Horizontal 模式下的 SelectedTrack 位置
double trackWidth = PART_Track.Bounds.Width;
double lowerRatio = (LowerValue - Min) / (Max - Min);
double upperRatio = (UpperValue - Min) / (Max - Min);

PART_SelectedTrack.Width = (upperRatio - lowerRatio) * trackWidth;
Canvas.SetLeft(PART_SelectedTrack, lowerRatio * trackWidth);
```

---

## 7. 伪类映射

`AvRangeSlider` **完全复用** `AvSlider` 的 14 个伪类，**新增 4 个** Range 特有伪类。

### 7.1 复用的伪类（14 个）

| 伪类 | 用途 |
|------|------|
| `:horizontal` / `:vertical` | 方向 |
| `:size-sm` / `:size-md` / `:size-lg` | 尺寸 |
| `:variant-solid` / `:variant-outline` / `:variant-soft` | 视觉变体 |
| `:tick-*` | 刻度位置 |
| `:disabled` / `:readonly` / `:error` / `:focused` / `:pointerover` / `:pressed` / `:at-min` / `:at-max` / `:dragging` | 状态 |

> 详细定义参考 [Av.Slider.md §7](#7-伪类映射)。

### 7.2 新增的伪类（4 个）

| 伪类 | 触发条件 | 主要用途 |
|------|----------|----------|
| `:at-min-range` | `UpperValue - LowerValue == MinRange`（在 epsilon 范围内） | 两个 Thumb 描边切换为 Error 色 + 选中区段变 Error 色 |
| `:at-max-range` | `UpperValue - LowerValue == MaxRange` | 同上 |
| `:overlap` | `LowerValue > UpperValue`（仅 `AllowOverlap=True`） | 选中区段反向填充（TrackError 色）或隐藏 |
| `:lower-focused` / `:upper-focused` | 键盘焦点在 Lower / Upper Thumb | 对应 Thumb 显示 FocusRing |

### 7.3 伪类优先级

- `:disabled` > `:readonly` > `:error` > `:at-min-range` / `:at-max-range` > `:overlap` > `:focused` / `:lower-focused` / `:upper-focused` > `:pointerover` > `:pressed` > `:dragging`

---

## 8. 键盘交互

`AvRangeSlider` 的键盘交互在 `AvSlider` 基础上扩展**焦点切换**（Lower ↔ Upper）。

### 8.1 焦点切换

| 按键 | 行为 |
|------|------|
| `Tab`（进入 RangeSlider） | 焦点到 Lower Thumb |
| `Tab`（在 Lower 上） | 焦点到 Upper Thumb |
| `Tab`（在 Upper 上） | 离开 RangeSlider |
| `Shift+Tab`（在 Lower 上） | 离开 RangeSlider |
| `Shift+Tab`（在 Upper 上） | 焦点到 Lower Thumb |

### 8.2 主轴方向键（与 AvSlider 一致）

| 按键 | 行为 | 适用焦点 |
|------|------|----------|
| `←`（水平主轴） | `LowerValue -= Step`（聚焦 Lower）/ `UpperValue -= Step`（聚焦 Upper） | Lower / Upper |
| `→`（水平主轴） | `LowerValue += Step`（聚焦 Lower）/ `UpperValue += Step`（聚焦 Upper） | Lower / Upper |
| `↑`（垂直主轴） | 同 `→` | Lower / Upper |
| `↓`（垂直主轴） | 同 `←` | Lower / Upper |
| `Home` | `LowerValue = Min`（聚焦 Lower）/ `UpperValue = Min`（聚焦 Upper，且触发 `MinRange` 约束） | Lower / Upper |
| `End` | `UpperValue = Max`（聚焦 Upper）/ `LowerValue = Max`（聚焦 Lower，触发 MinRange） | Lower / Upper |
| `PageUp` | `LowerValue += 10*Step`（聚焦 Lower）/ `UpperValue += 10*Step`（聚焦 Upper） | Lower / Upper |
| `PageDown` | `LowerValue -= 10*Step` / `UpperValue -= 10*Step` | Lower / Upper |
| `Enter` | 提交（触发 `RangeCommitted`） | Lower / Upper |
| `Esc` | 取消当前拖拽（恢复 StartValue） | Lower / Upper |

### 8.3 触界处理

| 动作 | 触界 | 事件 |
|------|------|------|
| Lower 步进到 `Min` | ✅ | `MinReached` |
| Lower 步进撞到 `UpperValue - MinRange` | ✅ | `MinRangeReached` |
| Upper 步进到 `Max` | ✅ | `MaxReached` |
| Upper 步进撞到 `LowerValue + MinRange` | ✅ | `MinRangeReached` |
| Lower 步进到 `UpperValue - MaxRange` | ✅ | `MaxRangeReached` |
| Upper 步进到 `LowerValue + MaxRange` | ✅ | `MaxRangeReached` |
| `AllowOverlap=True` 时 Lower 越过 Upper | ✅ | `RangeOverlap` |

---

## 9. 数据源支持

`AvRangeSlider` 自身**不**内置数据源；支持通过 `LowerValue` / `UpperValue` 双向绑定与 ViewModel 通信。

### 9.1 MVVM 模式

```xml
<AvRangeSlider LowerValue="{Binding MinPrice, Mode=TwoWay}"
               UpperValue="{Binding MaxPrice, Mode=TwoWay}"
               Min="0" Max="10000" Step="10"
               Header="价格区间" />
```

```csharp
// ViewModel
[ObservableProperty]
private double _minPrice = 1000;

[ObservableProperty]
private double _maxPrice = 5000;
```

### 9.2 集合刻度

```xml
<AvRangeSlider Ticks="{Binding PriceMarks}"
               IsSnapToTick="True" />
```

```csharp
[ObservableProperty]
private IList<double> _priceMarks = new[] { 0.0, 1000.0, 5000.0, 10000.0 };
```

---

## 10. 验证与夹紧逻辑

`AvRangeSlider` 的"验证"包含**单值 Clamp** + **区间约束**两层。

### 10.1 单值 Clamp

```csharp
public double ClampValue(double value, RangeThumb thumb)
{
    if (thumb == RangeThumb.Lower)
    {
        if (value < Min) value = Min;
        if (value > Max - MinRange) value = Max - MinRange;  // 受 MinRange 约束
    }
    else
    {
        if (value > Max) value = Max;
        if (value < Min + MinRange) value = Min + MinRange;  // 受 MinRange 约束
    }
    return value;
}
```

### 10.2 区间约束

```csharp
public (double lower, double upper) ClampRange(double lower, double upper)
{
    // 1. 单值 Clamp
    lower = Math.Max(Min, Math.Min(lower, Max));
    upper = Math.Max(Min, Math.Min(upper, Max));

    // 2. MinRange 约束
    if (upper - lower < MinRange)
    {
        if (lower == Min) upper = Min + MinRange;  // 优先保持 Lower
        else if (upper == Max) lower = Max - MinRange;  // 优先保持 Upper
        else lower = upper - MinRange;  // 默认以 Upper 为锚
    }

    // 3. MaxRange 约束
    if (MaxRange.HasValue && upper - lower > MaxRange.Value)
    {
        if (lower == Min) upper = Min + MaxRange.Value;
        else if (upper == Max) lower = Max - MaxRange.Value;
        else lower = upper - MaxRange.Value;
    }

    // 4. AllowOverlap 检查
    if (!AllowOverlap && lower > upper)
    {
        (lower, upper) = lower < upper
            ? (lower, upper)
            : (upper - MinRange, upper);
    }

    return (lower, upper);
}
```

### 10.3 对齐（Snap）

Lower / Upper 分别独立对齐到 Tick（与 `AvSlider` 一致）：

```csharp
public double SnapToTick(double value)
{
    // 与 AvSlider.SnapToTick 完全一致
    // 单独对 LowerValue 和 UpperValue 调用
}
```

### 10.4 边界条件

| 输入 | 行为 |
|------|------|
| `LowerValue < Min` | 夹紧到 `Min`；触发 `MinReached` |
| `UpperValue > Max` | 夹紧到 `Max`；触发 `MaxReached` |
| `UpperValue - LowerValue < MinRange` | 触发 `MinRangeReached`；区间夹紧到 `MinRange` |
| `UpperValue - LowerValue > MaxRange` | 触发 `MaxRangeReached`；区间夹紧到 `MaxRange` |
| `MinRange > Max - Min` | 控制台警告；Slider 退化为"无解"（LowerValue = Min, UpperValue = Min + MinRange） |
| `LowerValue > UpperValue` 且 `AllowOverlap=False` | 自动以 `UpperValue` 为锚调整 `LowerValue` |
| `LowerValue > UpperValue` 且 `AllowOverlap=True` | 接受反向区间；触发 `RangeOverlap` |
| `MinRange == 0` | 不约束最小区间（可缩为单点） |
| `MaxRange == null` | 不约束最大区间 |
| `MaxRange < MinRange` | 抛 `ArgumentException` |

---

## 11. 动画集成

`AvRangeSlider` **完全复用** `AvSlider` 的 9 个过渡动画；**不**新增动画。

### 11.1 复用动画

- Thumb Halo 淡入淡出
- Thumb 缩放
- TrackFill 颜色切换
- FocusRing 淡入淡出
- Tooltip 淡入淡出

### 11.2 新增：SelectedTrack 动画

选中区段（`PART_SelectedTrack`）在 Lower / Upper 拖拽时**实时跟随**（无动画过渡）；仅在受控模式下松手时若外部重新设值，播放 100ms 的"区间对齐"动画（与 `AvSlider` 一致）。

---

## 12. 视觉规格（尺寸）

`AvRangeSlider` **完全复用** `AvSlider` 的尺寸规格（§12）；Thumb 直径、轨道高度、Tick 长度等均与 `AvSlider` 一致。

| 元素 | 尺寸（MD, Horizontal） |
|------|------------------------|
| 控件最小宽度 | 160px（容纳双拇指） |
| 控件推荐宽度 | 280px |
| 控件最小高度 | 24px |
| 轨道高度 | 6px |
| Lower / Upper Thumb 直径 | 18px（与 AvSlider 一致） |
| SelectedTrack 圆角 | 3px（与 AvSlider Track 一致） |
| 拇指间距（拖动时） | 最少 6px（防止重叠） |

> 完整规格参考 [Av.Slider.md §12](#12-视觉规格尺寸)。

---

## 13. 使用示例

### 13.1 基础用法

```xml
<AvRangeSlider LowerValue="20" UpperValue="80"
               Min="0" Max="100" Step="1" />
```

### 13.2 受控 + 双向绑定（价格区间）

```xml
<AvRangeSlider LowerValue="{Binding MinPrice, Mode=TwoWay}"
               UpperValue="{Binding MaxPrice, Mode=TwoWay}"
               Min="0" Max="10000" Step="50"
               MinRange="100"
               Header="价格区间"
               IsTooltipVisible="True"
               TooltipFormat="{}{0:C}" />
```

```csharp
[ObservableProperty]
private double _minPrice = 1000;

[ObservableProperty]
private double _maxPrice = 5000;
```

### 13.3 自定义刻度 + 对齐

```xml
<AvRangeSlider Ticks="{Binding AgeMarks}"
               IsSnapToTick="True"
               TickPlacement="BottomRight"
               MinRange="1" />
```

```csharp
[ObservableProperty]
private IList<double> _ageMarks = new[] { 0.0, 18.0, 30.0, 50.0, 80.0, 100.0 };
```

### 13.4 允许 Overlap（区间为空）

```xml
<AvRangeSlider LowerValue="40" UpperValue="30"
               Min="0" Max="100"
               AllowOverlap="True" />
```

> 视觉：选中区段**反向填充**为 `Av.Brush.Slider.TrackError` 颜色，表示区间无效。

### 13.5 垂直模式

```xml
<AvRangeSlider Orientation="Vertical"
               LowerValue="20" UpperValue="80"
               Min="0" Max="100"
               Height="200" Width="24" />
```

### 13.6 事件订阅

```csharp
range.RangeChanged += (s, e) =>
{
    if (e.IsLowerChanged)
        Console.WriteLine($"Lower: {e.OldLowerValue} → {e.NewLowerValue}");
    if (e.IsUpperChanged)
        Console.WriteLine($"Upper: {e.OldUpperValue} → {e.NewUpperValue}");
    Console.WriteLine($"Source: {e.Source}");
};

range.RangeCommitted += (s, e) =>
{
    if (e.IsCancelled) Console.WriteLine("用户取消");
    else Console.WriteLine($"提交范围: [{e.LowerValue}, {e.UpperValue}]");
};

range.MinRangeReached += (s, e) => Console.WriteLine("区间达到 MinRange 上限");
range.MaxRangeReached += (s, e) => Console.WriteLine("区间达到 MaxRange 上限");
range.RangeOverlap += (s, e) => Console.WriteLine("区间进入 overlap 状态");
```

### 13.7 与 FormItem 集成

```xml
<AvFormItem Label="年龄范围" Required="True">
    <AvFormItem.Control>
        <AvRangeSlider LowerValue="{Binding MinAge, Mode=TwoWay}"
                       UpperValue="{Binding MaxAge, Mode=TwoWay}"
                       Min="0" Max="120" Step="1"
                       MinRange="1"
                       HasError="{Binding HasAgeError, Mode=OneWay}"
                       ErrorMessage="{Binding AgeError, Mode=OneWay}" />
    </AvFormItem.Control>
</AvFormItem>
```

### 13.8 错误态

```xml
<AvRangeSlider LowerValue="50" UpperValue="60"
               Min="0" Max="100"
               MinRange="20"
               HasError="True"
               ErrorMessage="区间宽度（10）小于 MinRange（20）" />
```

### 13.9 主题切换

```xml
<AvRangeSlider LowerValue="20" UpperValue="80" Min="0" Max="100" />
<!-- 切换主题 -->
<Application.RequestedThemeVariantChanged>
    <Setter Target="MyRangeSlider" Property="Background" Value="{DynamicResource Av.Brush.Slider.TrackBg}" />
</Application.RequestedThemeVariantChanged>
```

---

## 14. 资源令牌完整表

`AvRangeSlider` **完全复用** `Av.Slider` 的 41 个资源令牌。完整列表参考 [Av.Slider.md §14](#14-资源令牌完整表)。

| 类别 | 数量 | 命名空间 | 复用 |
|------|------|----------|------|
| 画刷 | 24 | `Av.Brush.Slider.*` | ✅ 100% |
| 尺寸 | 11 | `Av.Double.Slider.*` | ✅ 100% |
| 动画时长 | 4 | `Av.Duration.Slider.*` | ✅ 100% |
| 圆角 | 2 | `Av.Corner.Slider.*` | ✅ 100% |
| **合计** | **41** | — | **100%** |

> 主题实现：`Av.Theme.Rules.SliderRule` 同时处理 `AvSlider` 与 `AvRangeSlider` 的资源注入；**不**新增 `RangeSliderRule`。

---

## 15. 模板结构（PART 速查）

参考 [§6](#6-模板结构) 的视觉树。

### 15.1 自定义模板指南

外部可重写 `AvRangeSlider.Template` 实现自定义视觉：

```xml
<Style Selector="AvRangeSlider">
    <Setter Property="Template">
        <ControlTemplate>
            <Border x:Name="PART_Root" Classes="myRangeRoot">
                <Grid>
                    <Border x:Name="PART_Track" Background="{DynamicResource Av.Brush.Slider.TrackBg}" />
                    <Rectangle x:Name="PART_SelectedTrack" 
                               Fill="{DynamicResource Av.Brush.Slider.TrackFill}" />
                    <Thumb x:Name="PART_LowerThumb" Classes="myRangeThumb" />
                    <Thumb x:Name="PART_UpperThumb" Classes="myRangeThumb" />
                    <Popup x:Name="PART_LowerTooltip" IsOpen="False">
                        <TextBlock Text="{Binding $parent[AvRangeSlider].LowerValue, StringFormat={}{0:F1}}" />
                    </Popup>
                    <Popup x:Name="PART_UpperTooltip" IsOpen="False">
                        <TextBlock Text="{Binding $parent[AvRangeSlider].UpperValue, StringFormat={}{0:F1}}" />
                    </Popup>
                </Grid>
            </Border>
        </ControlTemplate>
    </Setter>
</Style>
```

> 必填 PART：`PART_Root` / `PART_Track` / `PART_SelectedTrack` / `PART_LowerThumb` / `PART_UpperThumb`。若未提供 `PART_LowerTooltip` / `PART_UpperTooltip`，则 `IsTooltipVisible` 强制视为 `false`（不报错）。

---

## 16. 键盘交互（详细表）

参考 [§8](#8-键盘交互)。本节给出**完整**键盘行为矩阵（含所有修饰键组合）。

### 16.1 焦点切换路径

```
容器 → Tab → Lower → Tab → Upper → Tab → 容器
                    ← Shift+Tab ←
```

### 16.2 完整按键行为

| 按键 | Lower 聚焦 | Upper 聚焦 | 无焦点 |
|------|------------|------------|--------|
| `Tab` | → Upper | → 容器 | → Lower |
| `Shift+Tab` | → 容器 | → Lower | → 容器 |
| `←`（水平主轴） | `LowerValue -= Step` | `UpperValue -= Step` | → Lower |
| `→`（水平主轴） | `LowerValue += Step` | `UpperValue += Step` | → Lower |
| `↑`（垂直主轴） | `LowerValue += Step` | `UpperValue += Step` | → Lower |
| `↓`（垂直主轴） | `LowerValue -= Step` | `UpperValue -= Step` | → Lower |
| `Home` | `LowerValue = Min` | `UpperValue = Min`（+ `MinRange` 约束） | → Lower |
| `End` | `LowerValue = Max`（+ `MinRange` 约束） | `UpperValue = Max` | → Lower |
| `PageUp` | `LowerValue += 10*Step` | `UpperValue += 10*Step` | → Lower |
| `PageDown` | `LowerValue -= 10*Step` | `UpperValue -= 10*Step` | → Lower |
| `Enter` | 触发 `RangeCommitted` | 触发 `RangeCommitted` | → Lower |
| `Esc` | 取消拖拽 | 取消拖拽 | → 容器 |
| `Shift+←/→/↑/↓` | 同无 Shift（v1.0 不区分） | 同无 Shift | → Lower |
| `Ctrl+←/→/↑/↓` | 同无 Ctrl（v1.0 不区分） | 同无 Ctrl | → Lower |
| 任意字符键 | → 容器 | → 容器 | → 容器 |

### 16.3 焦点获取路径

- **鼠标点击 Lower**：Lower 获得焦点
- **鼠标点击 Upper**：Upper 获得焦点
- **鼠标点击轨道**：向最近端跳转并获得焦点（点击左半边 → Lower；点击右半边 → Upper）
- **拖拽中**：焦点保持在被拖拽的 Thumb
- **拖拽结束**：焦点保留在被拖拽的 Thumb（便于键盘继续调整）

### 16.4 焦点离开时的处理

- 若两端有未提交的拖拽中间值：触发 `RangeCommitted`（`Source=LostFocus`）
- 移除 `:lower-focused` / `:upper-focused` 伪类
- 若 `IsReadOnly=true`：**不**触发 `RangeCommitted`（值未变化）

---

## 17. 无障碍（Accessibility）

### 17.1 自动化属性

| 属性 | 来源 | 用途 |
|------|------|------|
| `AutomationProperties.Name` | `Header` 或控件 `Name` | 屏幕阅读器朗读 |
| `AutomationProperties.HelpText` | `ErrorMessage`（`HasError=true` 时） | 错误描述 |
| `AccessibilityRole` | `Slider` | UIA Role |
| `AccessibilityValue.Minimum` | `Min` | UIA RangeValue.Minimum |
| `AccessibilityValue.Maximum` | `Max` | UIA RangeValue.Maximum |
| `AccessibilityValue.Value` | `LowerValue`（或当前焦点 Thumb 的值） | UIA Value |
| `AccessibilityValue.SmallChange` | `Step` | UIA SmallChange |
| `AccessibilityValue.LargeChange` | `Step * 10` | UIA LargeChange |
| `AccessibilityValue.IsReadOnly` | `IsReadOnly` | UIA IsReadOnly |

> **v1.0 决策**：`AccessibilityValue.Value` 暴露**当前焦点** Thumb 的值（Lower 聚焦时为 `LowerValue`；Upper 聚焦时为 `UpperValue`）；无焦点时为 `LowerValue`。v1.1 计划暴露 `LowerValue` 与 `UpperValue` 两个 UIA Value 字段。

### 17.2 键盘可达性

- `Tab` 可达 Lower / Upper
- 方向键可调
- 屏幕阅读器朗读"X to Y of Z"（"20 to 80 of 100"）

### 17.3 高对比度模式

`Av.Theme` 在系统启用高对比度时自动将两个 Thumb 描边切换为 4px 宽高对比度白边。

---

## 18. 与 FormItem 集成契约

`AvRangeSlider` 可作为 `AvFormItem.Control` 嵌入；集成时遵循以下契约：

### 18.1 数据流

```
FormItem
  ├─ Label="年龄范围"   ─→ RangeSlider.Header (可选覆盖)
  ├─ Required="True"   ─→ RangeSlider 上无直接体现
  ├─ HasError="True"   ─→ RangeSlider.HasError="True"
  ├─ ErrorMessage="…"  ─→ RangeSlider.ErrorMessage="…"
  ├─ Value             ─→ RangeSlider.LowerValue (双向)
  └─ Value             ─→ RangeSlider.UpperValue (双向)
```

### 18.2 校验联动

```xml
<AvFormItem Label="年龄范围"
             HasError="{Binding HasAgeError}"
             ErrorMessage="{Binding AgeError}">
    <AvFormItem.Control>
        <AvRangeSlider LowerValue="{Binding MinAge, Mode=TwoWay}"
                       UpperValue="{Binding MaxAge, Mode=TwoWay}"
                       Min="0" Max="120"
                       MinRange="1"
                       HasError="{Binding HasAgeError, Mode=OneWay}"
                       ErrorMessage="{Binding AgeError, Mode=OneWay}" />
    </AvFormItem.Control>
</AvFormItem>
```

`RangeSlider` 不主动触发 `FormItem.Validate()`；校验由 ViewModel 负责。

### 18.3 必填校验

`FormItem.Required` 对 `RangeSlider` 无"必填"概念（永远有区间）；如需"区间必须有效"校验，ViewModel 自行检查 `MinRange` / `MaxRange` / `LowerValue < UpperValue`。

---

## 19. 依赖

### 19.1 项目引用

| 项目 | 是否依赖 | 用途 |
|------|----------|------|
| `Av.Animation` | ✅ | 接入 `TransitionBehavior` 过渡动画 |
| `Av.TextBox` | ❌ | — |
| `Av.NumberInput` | ❌ | — |
| `Av.FormItem` | ❌ | （运行时集成，不编译期依赖） |

### 19.2 命名空间依赖

| 命名空间 | 用途 |
|----------|------|
| `Avalonia.Controls.Primitives` | `Thumb` 控件 |
| `Avalonia.Controls` | `TemplatedControl` / `Control` |
| `Avalonia.Layout` | `Orientation` |
| `Avalonia.Animation` | 过渡动画 |
| `Av.Animation.Behaviors` | `TransitionBehavior` |
| `Av.Theme.Rules` | 主题规则接口 |

### 19.3 主题依赖

- `Av.Theme.Rules.SliderRule`（与 `AvSlider` 共享）
- `Av.Theme/Themes/Semantic/RangeSlider.axaml`
- `Av.Theme/Themes/Semantic/Slider.axaml`（fallback 引用）
- `Themes/tokens/slider.toml`（共享）
- `Themes/keys.toml` 中 `#include "tokens/slider.toml"`（共享）

### 19.4 共享 AvSlider

`AvRangeSlider` 与 `AvSlider` **共享**以下代码：

- 4 个枚举（`SliderTickPlacement` / `SliderOrientation` / `SliderSize` / `SliderVariant`）
- `SliderValueChangeSource` / `SliderValueCommitSource` 枚举可独立命名空间（已迁移至 `Av.Slider.Events`）
- `SnapToTick` / `ClampValue` 工具方法（提取到 `Av.Slider.Internal.SliderMath` 静态类）

> `AvRangeSlider` **不继承** `AvSlider`；通过共享内部工具类实现代码复用。

---

## 20. 完整 API 速查表

### 20.1 公共属性

| 名称 | 类型 | 默认 | 类别 |
|------|------|------|------|
| `LowerValue` | `double` | `0` | StyledProperty |
| `UpperValue` | `double` | `100` | StyledProperty |
| `Min` | `double` | `0` | StyledProperty |
| `Max` | `double` | `100` | StyledProperty |
| `Step` | `double` | `1` | StyledProperty |
| `MinRange` | `double` | `0` | StyledProperty |
| `MaxRange` | `double?` | `null` | StyledProperty |
| `AllowOverlap` | `bool` | `false` | StyledProperty |
| `TickFrequency` | `double` | `0` | StyledProperty |
| `Ticks` | `IList<double>?` | `null` | StyledProperty |
| `TickPlacement` | `SliderTickPlacement` | `BottomRight` | StyledProperty |
| `Orientation` | `SliderOrientation` | `Horizontal` | StyledProperty |
| `Size` | `SliderSize` | `MD` | StyledProperty |
| `Variant` | `SliderVariant` | `Solid` | StyledProperty |
| `IsReadOnly` | `bool` | `false` | StyledProperty |
| `Header` | `string?` | `null` | StyledProperty |
| `IsTooltipVisible` | `bool` | `true` | StyledProperty |
| `TooltipFormat` | `string?` | `null` | StyledProperty |
| `HasError` | `bool` | `false` | StyledProperty |
| `ErrorMessage` | `string?` | `null` | StyledProperty |

### 20.2 公共方法

| 名称 | 返回 | 说明 |
|------|------|------|
| `ClampValue(double, RangeThumb)` | `double` | 将单端值夹紧到 `[Min, Max] + MinRange` |
| `ClampRange(double, double)` | `(double, double)` | 区间夹紧（含 MinRange / MaxRange） |
| `SnapToTick(double)` | `double` | 将值对齐到最近刻度 |
| `StepValue(RangeThumb, double delta)` | `void` | 按增量步进（自动 Clamp + Snap） |
| `JumpToValue(RangeThumb, double)` | `void` | 直接设置（不触发 Clamp/Snap） |
| `CommitRange(RangeValueCommitSource)` | `void` | 触发 `RangeCommitted` 事件 |
| `CancelDrag(RangeThumb)` | `void` | 取消指定 Thumb 拖拽（恢复 StartValue） |

### 20.3 公共事件

| 名称 | EventArgs | 策略 |
|------|-----------|------|
| `RangeChanged` | `RangeChangedEventArgs` | Direct |
| `RangeCommitted` | `RangeCommittedEventArgs` | Direct |
| `LowerDragStarted` | `RangeDragEventArgs` | Bubbling |
| `LowerDragCompleted` | `RangeDragEventArgs` | Bubbling |
| `UpperDragStarted` | `RangeDragEventArgs` | Bubbling |
| `UpperDragCompleted` | `RangeDragEventArgs` | Bubbling |
| `MinReached` | `RoutedEventArgs` | Direct |
| `MaxReached` | `RoutedEventArgs` | Direct |
| `MinRangeReached` | `RoutedEventArgs` | Direct |
| `MaxRangeReached` | `RoutedEventArgs` | Direct |
| `RangeOverlap` | `RoutedEventArgs` | Direct |

### 20.4 静态方法

| 名称 | 返回 | 说明 |
|------|------|------|
| `RangeSlider.GetLowerValue(AvRangeSlider)` | `double` | 静态属性访问器 |
| `RangeSlider.SetLowerValue(AvRangeSlider, double)` | `void` | 静态属性设置器 |
| `RangeSlider.GetUpperValue(AvRangeSlider)` | `double` | 静态属性访问器 |
| `RangeSlider.SetUpperValue(AvRangeSlider, double)` | `void` | 静态属性设置器 |

---

## 21. 与 AvSlider / AvNumberInput 的差异

### 21.1 与 AvSlider 对比

| 维度 | AvSlider | AvRangeSlider |
|------|----------|---------------|
| 数据类型 | `double`（单值） | `double`（双值 Lower + Upper） |
| 拇指数量 | 1 | 2 |
| 核心属性 | `Value` | `LowerValue` / `UpperValue` |
| 约束 | `Min` / `Max` | `Min` / `Max` / `MinRange` / `MaxRange` |
| 视觉区段 | 单一填充 | 选中区段（Lower 与 Upper 之间） |
| 事件命名 | `ValueChanged` / `ValueCommitted` | `RangeChanged` / `RangeCommitted` |
| 触界事件 | `MinReached` / `MaxReached` | + `MinRangeReached` / `MaxRangeReached` / `RangeOverlap` |
| 路由事件数 | 6 | 11 |
| 模板 PART 数 | 4 | 7 |
| 工具方法 | `ClampValue` / `SnapToTick` | + `ClampRange` / `StepValue(RangeThumb, …)` |
| 依赖 | 无 | 共享 `AvSlider` 的枚举与 `SliderMath` 工具类 |
| 程序集 | `Av.Slider` | `Av.Slider`（同程序集） |

### 21.2 与 AvNumberInput 对比

| 维度 | AvNumberInput | AvRangeSlider |
|------|---------------|---------------|
| 输入方式 | 文本框 + Stepper | 双拇指拖拽 |
| 数据类型 | `double`（单值） | `double`（双值） |
| 范围 | `Min` / `Max` | `Min` / `Max` / `MinRange` / `MaxRange` |
| 字符串解析 | 有 | 无 |
| 必填校验 | 有（`Value==0`） | 无（永远有区间） |
| 路由事件数 | 5 | 11 |
| 依赖 | Av.TextBox | 无 |

### 21.3 不复用的内容

`AvRangeSlider` **不**复用以下 Av 既有组件：
- `AvTextBox`（无文本输入）
- `AvNumberInput`（无 Stepper）
- `AvSwitch`（二态模型不匹配）

`AvRangeSlider` **复用**：
- `Avalonia.Controls.Primitives.Thumb` × 2
- `Av.Slider.Enums` 命名空间下的 4 个枚举
- `Av.Slider.Internal.SliderMath` 工具类
- `Av.Theme` 主题系统 + `Av.Theme.Rules.SliderRule`（共享）
- `Av.Animation` 动画基础设施
- `Av.FormItem`（运行时集成）

---

## 22. 已知边界与后续增强

### 22.1 当前不支持

- **TrackDrag 模式**（v1.0 暂不实现）：点击轨道并拖动可同时移动 Lower / Upper；v1.1 计划
- **双向 RangeSlider 联动**：v1.0 不支持 `LowerValue` 与另一个 Slider 的 `Value` 同步
- **`MinRange > Max - Min` 异常保护**：仅控制台警告 + 退化处理
- **`Ticks` 自动排序**：v1.0 假设用户传入已排序的 `IList<double>`
- **`MaxRange < MinRange`**：抛 `ArgumentException`（B6.2 阶段校验）
- **触摸优化的 Thumb**：v1.0 Thumb 大小与桌面一致
- **触觉反馈（Haptics）**：v1.0 不提供
- **刻度标签（TickLabel）**：v1.0 仅画线
- **方向反转（RTL）**：v1.0 水平方向不反转
- **拖拽惯性（Inertia）**：v1.0 拖拽松手即停
- **RangeSlider 与 AvSlider 联动**：v1.0 各自独立，v1.1 计划通过 `IRangePart` 接口联动
- **`Min` / `Max` 动态绑定**：v1.0 假设 `Min` / `Max` 在初始化时设定
- **`Step` 动态绑定**：v1.0 假设 `Step` 在初始化时设定
- **Overlap 模式反色**：v1.0 选择"反向填充 TrackError 色"；v1.1 计划提供 `OverlapVisualStyle` 枚举（`ReverseFill` / `None` / `CustomBrush`）

### 22.2 后续增强候选

- **`ValueFormat` 全局格式化**：与 `TooltipFormat` 分开，控制 RangeSlider 旁标签显示（如"20-80"）
- **`Compound` 复合 RangeSlider**：3+ 拇指的 RangeSlider（v1.1 不计划）
- **`IRangePart` 标记接口**：`AvSlider` 实现此接口后可与 `AvRangeSlider` 联动
- **`LowerPlaceholder` / `UpperPlaceholder`**：拖拽前显示的占位标签
- **`Inverted` / `Direction`**：轨道方向反转
- **`Marks` 集合**：带标签的刻度
- **`Decimals` 属性**：自动四舍五入
- **`AllowWrap` 属性**：`UpperValue > Max` 自动跳回 `Min`
- **`StepButtons` 模式**：v1.0 不提供 +/- 按钮；v1.1 计划
- **`RangeSlider` 联动接口**：双向 `PartnerRangeSlider` 属性
- **触摸优化模式**：自动放大 Thumb
- **辅助功能扩展**：`AccessibilityDescription` 属性

### 22.3 与其他组件的协同

- **`AvNumberInput` 联动**：v1.1 计划 `AvNumberInput` 与 `AvRangeSlider` 共享数据源（用于精确输入）
- **`AvSelect` 集成**：提供预定义 MinRange 列表
- **`AvTooltip` 集成**：使用 `AvTooltip` 替换内置 Tooltip（富文本）
- **`AvFormItem` 增强**：支持 `AvRangeSlider` 的 `MinRange` / `MaxRange` 自动从 FormItem 同步
- **`AvDataGrid` 列筛选**：列筛选条用 `AvRangeSlider` 实现范围筛选（v1.1 计划）
- **`AvTree` 节点排序**：拖动节点到 `AvRangeSlider` 控制区段作为"权重"参考
- **`AvButton` 快捷重置**：双击 RangeSlider 重置为 `[Min, Max]`（v1.1 计划）

---

**文档结束**。后续 Task B6.2 起将按此文档实现控件骨架，本文档为需求单一来源。

> **下一步行动**：
> 1. B6.2 阶段在 `d:\Avalonia_Project\Design\Design\Av.Slider\Av.Slider.csproj` 增加 `AvRangeSlider` 控件（与 `AvSlider` 同程序集）
> 2. 实现 `AvRangeSlider.cs`（继承 `TemplatedControl`，定义 20 个属性 + 11 个事件 + 7 个 PART_）
> 3. 实现 `RangeSlider.Template.axaml`（按 §6 模板结构）
> 4. 实现 `RangeSlider.Events.cs`（`RangeChangedEventArgs` / `RangeCommittedEventArgs` / `RangeDragEventArgs` + 5 个枚举）
> 5. 在 `Av.Slider.Tests` 项目中增加 RangeSlider 测试（≥30 个 xUnit 测试）
> 6. B6.3 阶段实现 `Av.Theme/Themes/Semantic/RangeSlider.axaml` + Demo 视图
