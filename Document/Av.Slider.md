# Av.Slider 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-07-06
> **状态**: 规划中（Task B6.1 - 文档先行）
> **相关任务**: `组件开发后续计划.md` § Phase B · 组件 B6 · Task B6.1 ~ B6.2
> **参考蓝本**: [Av.NumberInput.md](./Av.NumberInput.md) / [Av.Switch.md](./Av.Switch.md) / [Av.CheckBox.md](./Av.CheckBox.md)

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
21. [与 AvNumberInput / AvSwitch 的差异](#21-与-avnumberinput--avswitch-的差异)
22. [已知边界与后续增强](#22-已知边界与后续增强)

---

## 1. 概述

`AvSlider` 是 Av UI 设计系统的**单值滑块**组件，提供在指定 `Min` ~ `Max` 范围内通过轨道 + 拇指（Thumb）拖拽、键盘步进、点击轨道跳转的方式选择一个 `double` 数值。命名空间为 `Av.Slider.Controls`，程序集为 `Av.Slider`。

### 核心能力

- **数值约束**：`Min` / `Max` 范围限制；拖拽越界或键盘步进越界时自动**夹紧**至边界
- **步进**：`Step` 控制键盘方向键 / `Home` / `End` 步进幅度；`0` 表示不步进（连续）
- **刻度标记（Ticks）**：`TickFrequency` 在轨道上等距生成刻度线；`Ticks` 自定义刻度集合
- **对齐（Snap）**：`IsSnapToTick=True` 时 `Value` 始终对齐到最近的 Tick / Step 倍数
- **方向**：`Orientation` 支持 `Horizontal`（默认）/ `Vertical`
- **拖拽**：按住 Thumb 横向 / 纵向拖动；按下轨道空白处直接跳到该位置
- **悬浮 Tooltip**：`IsTooltipVisible=True` 时拖拽中显示当前值（受 `TooltipFormat` 控制）
- **受控 / 非受控**：双向绑定的 `Value` 属性同时支持受控（`TwoWay`）与非受控（仅设初值）模式
- **FormItem 集成**：`HasError` / `ErrorMessage` 包装自 `FormItem`
- **主题动态切换**：所有画刷 / 尺寸通过 `DynamicResource` 引用，支持 `RequestedThemeVariant` 切换
- **无障碍**：`AutomationProperties.Name`（来自 `Header` 文本）、`Minimum` / `Maximum` / `Value` 自动暴露给屏幕阅读器

### 视觉概览

```
       Horizontal Orientation
   ┌─────────────────────────────────────────┐
   │  ┊        ┊        ┊        ┊        ┊  │  ← TickPlacement=BottomRight（默认）
   │━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━│
   │━━━●━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━│   ← Thumb 在 25% 位置
   │ Min                                Max │
   │ 0                                   100│
   └─────────────────────────────────────────┘
        ↓ 拖拽 Thumb 可调；点击轨道空白直接跳转
```

```
       Vertical Orientation
   ┌──────────┐
   │ Max  100 │ ↑
   │          │ │
   │━━━━━━━●━━┤ │  ← Thumb 在 75% 位置
   │          │ │  ← 轨道垂直方向拖拽
   │          │ ↓
   │ Min    0 │
   └──────────┘
```

### 继承关系

`AvSlider` 继承自 `TemplatedControl`（**不**继承自 `RangeBase` —— 避免与 WPF/UWP 的 `RangeBase` 概念混淆并保持 API 纯净）。`Min` / `Max` / `Value` 在 `AvSlider` 上**直接**定义为 `StyledProperty<double>`，不依赖 `RangeBase`。

> **Why 不继承 RangeBase**: Avalonia 的 `RangeBase` 是为旧版 Slider/ScrollBar 设计的抽象基类，其 6 个属性 + 2 个事件 + OnApplyTemplate 钩子与 Av 的语义组件模型不匹配。直接继承 `TemplatedControl` 让 API 表面更小（仅 18 个属性），未来若要支持双向 `RangeSlider` 联动时单独定义 `IRangePart` 标记接口即可。

### 范围与关系

- `AvSlider` 自身**不依赖** `AvNumberInput` / `AvTextBox`（独立使用）
- `AvRangeSlider`（`Document/Av.RangeSlider.md`）依赖 `AvSlider` 的 `Tick` 计算逻辑
- `AvSlider` 可直接嵌入 `Av.FormItem` 作为表单域控件

---

## 2. 属性列表

`AvSlider` 自身定义 18 个属性（含 4 个新增枚举 `SliderTickPlacement` / `SliderOrientation` / `SliderSize` / `SliderVariant`）。

| 属性名 | 类型 | 默认值 | 来源 | 说明 |
|--------|------|--------|------|------|
| `Value` | `double` | `0` | **新增** | 当前数值，受控属性，双向绑定 |
| `Min` | `double` | `0` | **新增** | 最小值（包含），可与 `Max` 相等（表示单点） |
| `Max` | `double` | `100` | **新增** | 最大值（包含），**必须 ≥ Min** |
| `Step` | `double` | `1` | **新增** | 步进幅度，`> 0` 启用步进对齐；`= 0` 表示连续（不按 Step 对齐） |
| `IsSnapToTick` | `bool` | `false` | **新增** | `true` 时 `Value` 始终对齐到 `TickFrequency` 或 `Ticks` 中的最近刻度 |
| `TickFrequency` | `double` | `0` | **新增** | 自动刻度间隔，`> 0` 时沿轨道等距生成刻度；与 `Ticks` 互斥（同时设置时 `Ticks` 优先） |
| `Ticks` | `IList<double>?` | `null` | **新增** | 自定义刻度集合，每项为 `double` 值；按升序排列；`null` 表示不显示自定义刻度 |
| `TickPlacement` | `SliderTickPlacement` | `BottomRight` | **新增** | 刻度显示位置（TopLeft / BottomRight / Outside / Inside / None） |
| `Orientation` | `SliderOrientation` | `Horizontal` | **新增** | 方向（Horizontal / Vertical） |
| `Size` | `SliderSize` | `MD` | **新增** | 尺寸变体（`SM` / `MD` / `LG`），影响 Thumb 直径与轨道高度 |
| `Variant` | `SliderVariant` | `Solid` | **新增** | 视觉样式变体（`Solid` / `Outline` / `Soft`） |
| `IsReadOnly` | `bool` | `false` | **新增** | 只读，仍可聚焦与显示 Tooltip；拖拽 / 键盘 / 轨道点击均失效 |
| `IsEnabled` | `bool` | `true` | **继承** | 来自 `Control.IsEnabled`，`false` 时禁用所有交互 |
| `Header` | `string?` | `null` | **新增** | 标题文本（用于 `AutomationProperties.Name`） |
| `IsTooltipVisible` | `bool` | `true` | **新增** | 拖拽 / 键盘步进时是否显示 Tooltip |
| `TooltipFormat` | `string?` | `null` | **新增** | Tooltip 文本格式（参考 `string.Format` 占位符 `{0}`），`null` 时显示 `Value.ToString(CultureInfo.InvariantCulture)` |
| `HasError` | `bool` | `false` | **新增** | 错误态开关，触发 `:error` 伪类 |
| `ErrorMessage` | `string?` | `null` | **新增** | 错误提示文本（与 `HasError` 联动） |

### 2.1 属性分类

#### 数值核心（7 个）
`Value` / `Min` / `Max` / `Step` / `IsSnapToTick` / `TickFrequency` / `Ticks`

#### 视觉与布局（4 个）
`Orientation` / `Size` / `Variant` / `TickPlacement`

#### 状态（4 个）
`IsReadOnly` / `IsEnabled`（继承） / `HasError` / `ErrorMessage`

#### 辅助（3 个）
`Header` / `IsTooltipVisible` / `TooltipFormat`

### 2.2 受控 vs 非受控

`AvSlider` 同时支持受控与非受控模式，与 `AvTextBox` / `AvNumberInput` 行为一致：

- **受控**：外部通过 `TwoWay` 绑定 `Value`；用户拖拽时控件**先**更新内部 `Value` 临时值，松手（`PointerReleased`）时**才**写回绑定源（通过 `ValueCommitted` 事件）
- **非受控**：外部仅设初值；用户拖拽时直接修改 `Value`（不通知绑定源等待确认）

> **受控模式细节**：受控模式下，外部在 `ValueChanged` 回调中若判定新值不合法，可重新赋一个 `Value`；控件会**保留**新值（不撤销），仅触发下一次 `ValueChanged`（同 `Source=Unknown`）。

### 2.3 双向 RangeSlider 联动（v1.0 暂不实现）

v1.0 阶段 `AvSlider` 不暴露 `PartnerSlider` 属性；联动需通过共享 `ViewModel` 实现。v1.1 计划引入标记接口 `IRangePart` 用于双向同步。

---

## 3. 枚举类型

`AvSlider` 新增 4 个枚举（**不**复用 `Av.TextBox.Enums.*` —— Slider 是独立语义域）。

### 3.1 `SliderTickPlacement`

```csharp
namespace Av.Slider.Enums;

public enum SliderTickPlacement
{
    None,           // 不显示刻度
    TopLeft,        // 水平：刻度在线上方；垂直：刻度在线左方
    BottomRight,    // 水平：刻度在线下方（默认）；垂直：刻度在线右方
    Outside,        // 水平：刻度在线两侧（上下都画）；垂直：刻度在线两侧（左右都画）
    Inside          // 刻度从轨道向内延伸（拇指滑过时盖住刻度）
}
```

> **默认值规则**：`TickPlacement=None` 仅在 `TickFrequency=0` **且** `Ticks=null` 时由系统隐式设值；用户显式设置 `TickPlacement=BottomRight` 而未设 `TickFrequency` / `Ticks` 时仍不显示刻度（无数据源）。

### 3.2 `SliderOrientation`

```csharp
namespace Av.Slider.Enums;

public enum SliderOrientation
{
    Horizontal,  // 水平（默认）：← → 调整值；↑↓ 为 Tab 导航
    Vertical     // 垂直：↑↓ 调整值；← → 为 Tab 导航
}
```

> **键盘行为差异**：水平 / 垂直模式下，**主轴**方向键（水平 = `← →` / 垂直 = `↑↓`）调整值，**次轴**方向键用于 Tab 焦点跳转（与其他控件一致）。

### 3.3 `SliderSize`

```csharp
namespace Av.Slider.Enums;

public enum SliderSize
{
    SM,  // Thumb 直径 14px；轨道高度 4px；Tick 长度 6px
    MD,  // Thumb 直径 18px；轨道高度 6px；Tick 长度 8px（默认）
    LG   // Thumb 直径 22px；轨道高度 8px；Tick 长度 10px
}
```

### 3.4 `SliderVariant`

```csharp
namespace Av.Slider.Enums;

public enum SliderVariant
{
    Solid,    // 实心填充：已选区段填充实色（默认）
    Outline,  // 描边：整个轨道为描边样式，已选区段填充半透明
    Soft      // 柔色：已选区段填充 10% 透明度的 Primary 色
}
```

### 3.5 不新增的枚举

v1.0 **不**为 `AvSlider` 引入：
- `SliderErrorMode` —— 错误态由 `HasError` + `ErrorMessage` 组合表达，无需枚举
- `SliderTickMode` —— 刻度数据源由 `TickFrequency` / `Ticks` 二选一表达
- `SliderDirection` —— 方向由 `SliderOrientation` 表达

---

## 4. 路由事件

`AvSlider` 定义 4 个**直接**（Direct）路由事件 + 2 个**冒泡**（Bubbling）事件。

| 事件名 | 策略 | EventArgs | 触发时机 |
|--------|------|-----------|----------|
| `ValueChanged` | Direct | `SliderValueChangedEventArgs` | `Value` 变更后（含用户操作 / 代码赋值 / 绑定回写） |
| `ValueCommitted` | Direct | `SliderValueCommittedEventArgs` | 用户**松手**（拖拽结束 / 键盘 Enter / 失焦）时**最终值**确定 |
| `DragStarted` | Bubbling | `SliderDragEventArgs` | 用户**开始**拖拽 Thumb 时（首次 PointerMoved 越过 3px 阈值） |
| `DragCompleted` | Bubbling | `SliderDragEventArgs` | 用户**结束**拖拽（PointerReleased / 取消）时 |
| `MinReached` | Direct | `RoutedEventArgs` | `Value` 被夹紧到 `Min`（与变更来源无关） |
| `MaxReached` | Direct | `RoutedEventArgs` | `Value` 被夹紧到 `Max`（与变更来源无关） |

### 4.1 EventArgs 定义

#### `SliderValueChangedEventArgs`

```csharp
namespace Av.Slider.Events;

public class SliderValueChangedEventArgs : RoutedEventArgs
{
    public double OldValue { get; }       // 变更前的数值
    public double NewValue { get; }       // 变更后的数值（已 Clamp + Snap）
    public bool IsUserInitiated { get; }  // true: 用户触发（拖拽/键盘/点击轨道）；false: 代码或绑定
    public SliderValueChangeSource Source { get; }
}

public enum SliderValueChangeSource
{
    Unknown,           // 代码 / 绑定赋值
    Pointer,           // 鼠标 / 触摸拖拽
    Keyboard,          // ←/→/↑/↓/Home/End/PageUp/PageDown
    TrackClick,        // 点击轨道空白处直接跳转
    Snap,              // IsSnapToTick 对齐后的二次修正（OldValue != NewValue）
    Clamp              // Min/Max 夹紧后的二次修正
}
```

#### `SliderValueCommittedEventArgs`

```csharp
public class SliderValueCommittedEventArgs : RoutedEventArgs
{
    public double Value { get; }                    // 提交时的最终值
    public SliderValueCommitSource Source { get; }  // 提交来源
    public bool IsCancelled { get; }                // true: 用户按 Esc 取消拖拽
}

public enum SliderValueCommitSource
{
    PointerRelease,  // 拖拽松手
    LostFocus,       // 失焦提交
    EnterKey,        // 按 Enter
    EscapeKey        // 按 Esc 取消（IsCancelled=true）
}
```

#### `SliderDragEventArgs`

```csharp
public class SliderDragEventArgs : RoutedEventArgs
{
    public double StartValue { get; }     // 拖拽开始时的 Value
    public double CurrentValue { get; }   // 拖拽结束时的 Value（仅 DragCompleted 有效）
    public bool IsCancelled { get; }      // true: 拖拽被取消（Escape / 焦点丢失）
}
```

### 4.2 事件触发时机矩阵

| 触发动作 | `ValueChanged` | `ValueCommitted` | `DragStarted` | `DragCompleted` | `MinReached` / `MaxReached` |
|----------|:--------------:|:----------------:|:-------------:|:---------------:|:--------------------------:|
| 用户开始拖拽 Thumb | — | — | ✅ | — | — |
| 拖拽中移动 | ✅ (`Source=Pointer`) | — | — | — | 若触界 ✅ |
| 松手结束拖拽 | ✅ | ✅ (`Source=PointerRelease`) | — | ✅ | — |
| 按 `←` / `→` / `↑` / `↓` | ✅ (`Source=Keyboard`) | — | — | — | 若触界 ✅ |
| 按 `Home` / `End` | ✅ (`Source=Keyboard`) | — | — | — | 必触界 ✅ |
| 按 `PageUp` / `PageDown` | ✅ (`Source=Keyboard`) | — | — | — | 若触界 ✅ |
| 按 `Enter` | — | ✅ (`Source=EnterKey`) | — | — | — |
| 按 `Esc` 取消拖拽 | — | ✅ (`Source=EscapeKey`, `IsCancelled=true`) | — | ✅ (`IsCancelled=true`) | — |
| 失焦（有未提交值） | ✅ | ✅ (`Source=LostFocus`) | — | ✅ | — |
| 点击轨道空白 | ✅ (`Source=TrackClick`) | ✅ (`Source=PointerRelease`) | — | — | 若触界 ✅ |
| 代码 `slider.Value = 50;` | ✅ (`Source=Unknown`, `IsUserInitiated=false`) | — | — | — | 若触界 ✅ |
| Snap 修正到 Tick | ✅ (`Source=Snap`) | — | — | — | — |
| Clamp 修正到边界 | ✅ (`Source=Clamp`) | — | — | — | ✅ |

### 4.3 事件冲突规避

`AvSlider` 不继承 `RangeBase`，因此与 `Control` / `InputElement` 的事件**无**重名冲突。`ValueChanged` 与 `AvNumberInput.ValueChanged` EventArgs 类型不同（独立 `Av.Slider.Events` 命名空间），订阅时按 sender 实际类型判断。

---

## 5. 主题资源令牌

所有令牌通过 `DynamicResource` 引用，由 `Av.Theme` 系统的 `SliderRule` 注入。下表列出全部令牌，分为 5 大类：**画刷** / **尺寸** / **动画时长** / **圆角**。

### 5.1 画刷令牌（24 个）

#### Track 相关（8 个）

| 令牌 | Light | Dark | 用途 |
|------|-------|------|------|
| `Av.Brush.Slider.TrackBg` | `palette:Neutral:100` | `palette:Neutral:800` | 整个轨道背景 |
| `Av.Brush.Slider.TrackFill` | `palette:Primary:500` | `palette:Primary:400` | 已选区段填充（Solid 变体） |
| `Av.Brush.Slider.TrackFillSoft` | `palette:Primary:50` | `palette:Primary:900` | Soft 变体填充（10% 透明） |
| `Av.Brush.Slider.TrackBorder` | `palette:Neutral:300` | `palette:Neutral:600` | Outline 变体描边 |
| `Av.Brush.Slider.TrackFillDisabled` | `palette:Neutral:200` | `palette:Neutral:700` | 禁用时已选区段 |
| `Av.Brush.Slider.TrackBgDisabled` | `palette:Neutral:100` | `palette:Neutral:800` | 禁用时未选区段 |
| `Av.Brush.Slider.TrackFillReadOnly` | `palette:Neutral:300` | `palette:Neutral:600` | 只读时已选区段 |
| `Av.Brush.Slider.TrackError` | `palette:Error:500` | `palette:Error:400` | 错误态已选区段 |

#### Thumb 相关（10 个）

| 令牌 | Light | Dark | 用途 |
|------|-------|------|------|
| `Av.Brush.Slider.ThumbBg` | `#FFFFFF` | `palette:Neutral:50` | Thumb 填充 |
| `Av.Brush.Slider.ThumbBorder` | `palette:Primary:500` | `palette:Primary:400` | Thumb 描边（默认） |
| `Av.Brush.Slider.ThumbBorderHover` | `palette:Primary:600` | `palette:Primary:300` | Thumb 悬停时描边 |
| `Av.Brush.Slider.ThumbBorderPressed` | `palette:Primary:700` | `palette:Primary:200` | Thumb 按下时描边 |
| `Av.Brush.Slider.ThumbBorderFocus` | `palette:Primary:500` | `palette:Primary:400` | 键盘焦点时描边 |
| `Av.Brush.Slider.ThumbBorderDisabled` | `palette:Neutral:300` | `palette:Neutral:600` | 禁用时 Thumb 描边 |
| `Av.Brush.Slider.ThumbFill` | `palette:Primary:500` | `palette:Primary:400` | Thumb 内部填充（Solid 变体） |
| `Av.Brush.Slider.ThumbHalo` | `palette:Primary:100` | `palette:Primary:800` | Thumb 悬停时外圈光晕 |
| `Av.Brush.Slider.ThumbHaloPressed` | `palette:Primary:200` | `palette:Primary:700` | Thumb 按下时光晕 |
| `Av.Brush.Slider.ThumbError` | `palette:Error:500` | `palette:Error:400` | 错误态 Thumb 描边 |

#### Tick 相关（4 个）

| 令牌 | Light | Dark | 用途 |
|------|-------|------|------|
| `Av.Brush.Slider.TickMark` | `palette:Neutral:400` | `palette:Neutral:500` | 刻度线颜色 |
| `Av.Brush.Slider.TickMarkActive` | `palette:Primary:500` | `palette:Primary:400` | 已通过 Thumb 区段的刻度（高亮） |
| `Av.Brush.Slider.TickMarkDisabled` | `palette:Neutral:300` | `palette:Neutral:600` | 禁用时刻度 |
| `Av.Brush.Slider.TickLabel` | `palette:Neutral:600` | `palette:Neutral:400` | 刻度标签文本（v1.1 计划） |

#### Focus / Tooltip 相关（2 个）

| 令牌 | Light | Dark | 用途 |
|------|-------|------|------|
| `Av.Brush.Slider.FocusRing` | `palette:Primary:500` | `palette:Primary:400` | 键盘焦点环 |
| `Av.Brush.Slider.TooltipBg` | `palette:Neutral:800` | `palette:Neutral:200` | Tooltip 背景 |
| `Av.Brush.Slider.TooltipFg` | `#FFFFFF` | `palette:Neutral:900` | Tooltip 文本 |

### 5.2 尺寸令牌（11 个）

| 令牌 | 默认值 | 用途 |
|------|--------|------|
| `Av.Double.Slider.TrackHeightSM` | `4` | SM 轨道高度 |
| `Av.Double.Slider.TrackHeightMD` | `6` | MD 轨道高度（默认） |
| `Av.Double.Slider.TrackHeightLG` | `8` | LG 轨道高度 |
| `Av.Double.Slider.ThumbDiameterSM` | `14` | SM Thumb 直径 |
| `Av.Double.Slider.ThumbDiameterMD` | `18` | MD Thumb 直径（默认） |
| `Av.Double.Slider.ThumbDiameterLG` | `22` | LG Thumb 直径 |
| `Av.Double.Slider.TickLengthSM` | `6` | SM Tick 长度 |
| `Av.Double.Slider.TickLengthMD` | `8` | MD Tick 长度（默认） |
| `Av.Double.Slider.TickLengthLG` | `10` | LG Tick 长度 |
| `Av.Double.Slider.TickThickness` | `2` | Tick 粗细 |
| `Av.Double.Slider.HitAreaPadding` | `12` | 扩展点击区域（轨道上下 / 左右各 12px） |

### 5.3 动画时长（4 个）

| 令牌 | 默认值 | 用途 |
|------|--------|------|
| `Av.Duration.Slider.ThumbHover` | `150ms` | Thumb 悬停光晕淡入 |
| `Av.Duration.Slider.ThumbPress` | `80ms` | Thumb 按下缩放 |
| `Av.Duration.Slider.TrackFill` | `120ms` | 已选区段颜色切换 |
| `Av.Duration.Slider.FocusRing` | `100ms` | 焦点环淡入 |

### 5.4 圆角（2 个）

| 令牌 | 默认值 | 用途 |
|------|--------|------|
| `Av.Corner.Slider.Track` | `3` | 轨道圆角（半高 = 圆胶囊） |
| `Av.Corner.Slider.Thumb` | `9999` | Thumb 圆角（永远圆形） |

> 完整令牌表与对应值见 [§14](#14-资源令牌完整表)。

---

## 6. 模板结构

`AvSlider` 的默认模板位于 `Av.Slider/Themes/Slider.axaml`（fallback）+ `Av.Theme/Themes/Semantic/Slider.axaml`（主题样式）。

### 6.1 视觉树

```
AvSlider (TemplatedControl)
├── PART_Root              Border (背景, 焦点环, 错误态边框)
│   ├── TrackPanel        Canvas (PART_TrackPanel, ClipToBounds=False,代码端按 Value 定位子元素)
│   │   ├── PART_Track    Border (TrackBg,代码端按 Size 决定厚度,水平/垂直居中于 TrackPanel)
│   │   ├── PART_TrackFill Border (已选区段,代码端按 Value 设 Left/Top/Width/Height)
│   │   ├── PART_TickBar  Canvas (Tick 标记层, IsHitTestVisible=false)
│   │   ├── PART_Thumb    Thumb (圆形 Thumb,接受 DragStarted/DragDelta/DragCompleted)
│   │   │   └── ThumbInner Ellipse (中心填充, 仅 Solid 变体可见)
│   │   └── PART_Tooltip  Border (拖拽时显示当前值,代码端跟随 Thumb 位置)

### 6.2 PART_ 速查

| PART_ | 类型 | 必填 | 角色 |
|-------|------|------|------|
| `PART_Root` | `Border` | ✅ | 根容器，承载焦点环 / 错误态边框 / 整体布局 |
| `PART_TrackPanel` | `Canvas` | ✅ | 绝对定位容器,所有子元素位置由代码端按 Value 计算 |
| `PART_Track` | `Border` | ✅ | 轨道背景;`Width/Height` 由 Size 伪类 + 水平/垂直模式决定 |
| `PART_TrackFill` | `Border` | ✅ | 已选区段;`Left/Top/Width/Height` 由代码端按 Value 设置 |
| `PART_Thumb` | `Thumb`（继承自 `Thumb`） | ✅ | 拇指控件,承载拖拽 / 键盘 / 焦点逻辑 |
| `PART_Tooltip` | `Border` | ❌ | 拖拽 / 步进时的 Tooltip;缺失时禁用 Tooltip |

> **Thumb 实现**：v1.0 直接使用 `Avalonia.Controls.Primitives.Thumb`（内置）以复用其 `DragStarted` / `DragCompleted` / `DragDelta` 三个事件。`PART_Thumb` 上挂载 `DragDelta` 处理计算 `Value` 增量，外部事件 `DragStarted` / `DragCompleted` 通过 `AddHandler` 在 `OnApplyTemplate` 中桥接。

### 6.3 关键布局规则

> **核心实现变更（v1.0 → v1.1）**：模板根由 `Grid (TrackPanel)` 改为 `Canvas (PART_TrackPanel)`,所有子元素位置由 `AvSlider.UpdateLayoutPositions()` 在 `OnApplyTemplate` / `OnSizeChanged` / `OnValueOrBoundaryChanged` 三个钩子里用 `Canvas.SetLeft` / `Canvas.SetTop` / `Width` / `Height` 显式设置。Canvas 不会自动拉伸子元素,故子元素必须显式提供 `Width` / `Height`;定位全部由代码端控制。

- **Horizontal 模式**：
  - `PART_Track` 居中于 TrackPanel 垂直方向(上下),`Width=TrackPanel.Bounds.Width, Height=TrackHeight{MD}`
  - `PART_TrackFill` `Left=0, Top=(TrackH - TrackThickness) / 2, Width=ratio * (TrackW - ThumbD) + ThumbD/2, Height=TrackThickness`
  - `PART_Thumb` `Left=ratio * (TrackW - ThumbD), Top=(TrackH - ThumbD) / 2, Width=Height=ThumbDiameter{MD}`
  - `PART_Tooltip` 跟随 Thumb 上方(`Top=thumbY - TooltipH - 8`),横向居中
- **Vertical 模式**：
  - `PART_Track` `Width=TrackHeight, Height=TrackPanel.Bounds.Height`
  - `PART_TrackFill` `Left=(TrackW - TrackThickness) / 2, Top=(1 - ratio) * (TrackH - ThumbD), Width=TrackThickness, Height=ratio * (TrackH - ThumbD) + ThumbD/2`(底=Min,顶=Max)
  - `PART_Thumb` 居中于水平方向,`Top=(1 - ratio) * (TrackH - ThumbD)`
  - `PART_Tooltip` 跟随 Thumb 右侧,纵向居中
- **TrackClick 命中区**:`PART_Track` 仍可响应 `PointerPressedEvent`,代码端按点击位置设 Value,触发 `OnValueOrBoundaryChanged` → `UpdateLayoutPositions`

### 6.4 Thumb 定位算法

```csharp
// Horizontal 模式下的 Thumb 位置（Canvas.Left）
double trackWidth = PART_Track.Bounds.Width - PART_Thumb.Bounds.Width;
double ratio = (Value - Min) / (Max - Min);  // [0, 1]
Canvas.SetLeft(PART_Thumb, ratio * trackWidth);

// Vertical 模式下的 Thumb 位置（Canvas.Bottom）
double trackHeight = PART_Track.Bounds.Height - PART_Thumb.Bounds.Height;
double ratio = (Value - Min) / (Max - Min);
Canvas.SetBottom(PART_Thumb, ratio * trackHeight);
```

> **性能**：Thumb 位置仅在 `Value` 变化、控件尺寸变化、`Orientation` 切换时刷新；拖拽中通过 `DragDelta` 增量更新（不每次重算 ratio）。

---

## 7. 伪类映射

`AvSlider` 支持以下伪类（由 `UpdatePseudoClasses` 在状态变化时刷新）：

| 伪类 | 触发条件 | 主要用途 |
|------|----------|----------|
| `:horizontal` | `Orientation=Horizontal` | 模板分支：水平模式样式 |
| `:vertical` | `Orientation=Vertical` | 模板分支：垂直模式样式 |
| `:size-sm` / `:size-md` / `:size-lg` | `Size` 枚举值 | 模板分支：尺寸相关尺寸 / 字体 |
| `:variant-solid` / `:variant-outline` / `:variant-soft` | `Variant` 枚举值 | 模板分支：视觉变体 |
| `:tick-bottomright` / `:tick-topleft` / `:tick-outside` / `:tick-inside` / `:tick-none` | `TickPlacement` 枚举值 | 模板分支：刻度位置 |
| `:disabled` | `IsEnabled=false` | 整体禁用态 |
| `:readonly` | `IsReadOnly=true` | 只读态（保留 Tooltip 但禁止拖拽） |
| `:error` | `HasError=true` | 错误态边框 + Thumb 描边切换为 Error 色 |
| `:focused` | 控件获得键盘焦点 | FocusRing 显示 |
| `:pointerover` | 鼠标悬停在 Track / Thumb 上 | Thumb 描边切换为 Hover 色 |
| `:pressed` | 拖拽中 | Thumb 描边切换为 Pressed 色 + 轻微放大 |
| `:at-min` | `Value == Min`（在 epsilon 范围内） | Thumb 视觉切换（轻微向左 / 向下偏移 1px） |
| `:at-max` | `Value == Max` | Thumb 视觉切换（轻微向右 / 向上偏移 1px） |
| `:dragging` | 拖拽中 | 隐藏 FocusRing；显示 Tooltip |

### 7.1 伪类优先级

- `:disabled` > `:readonly` > `:error` > `:focused` > `:pointerover` > `:pressed` > `:dragging`
- `:at-min` / `:at-max` 可与任何状态组合

### 7.2 触发时机

| 状态变化 | 触发刷新的方法 |
|----------|----------------|
| `IsEnabled` 变化 | `OnIsEnabledChanged` → `UpdatePseudoClasses` |
| `Orientation` 变化 | `OnPropertyChanged` → `UpdatePseudoClasses` |
| `Size` / `Variant` / `TickPlacement` 变化 | `OnPropertyChanged` → `UpdatePseudoClasses` |
| `Value` 触界 | `ClampValue` → `UpdatePseudoClasses` |
| `HasError` 变化 | `OnPropertyChanged` → `UpdatePseudoClasses` |
| 焦点变化 | `OnGotFocus` / `OnLostFocus` → `UpdatePseudoClasses` |
| 拖拽状态 | `OnDragStarted` / `OnDragCompleted` → `UpdatePseudoClasses` |
| 鼠标悬停 | `OnPointerEnter` / `OnPointerLeave` → `UpdatePseudoClasses` |

---

## 8. 键盘交互

`AvSlider` 在 Thumb 获得焦点时响应以下键盘输入：

| 按键 | Horizontal 模式 | Vertical 模式 | 备注 |
|------|-----------------|---------------|------|
| `←` | `Value -= Step` | Tab 焦点跳转 | 主轴减 |
| `→` | `Value += Step` | Tab 焦点跳转 | 主轴加 |
| `↑` | Tab 焦点跳转 | `Value += Step` | 主轴加（垂直） |
| `↓` | Tab 焦点跳转 | `Value -= Step` | 主轴减（垂直） |
| `Home` | `Value = Min` | `Value = Min` | 跳到最小值 |
| `End` | `Value = Max` | `Value = Max` | 跳到最大值 |
| `PageUp` | `Value += 10 * Step` | 同左 | 大步进（10×Step） |
| `PageDown` | `Value -= 10 * Step` | 同左 | 大步进减 |
| `Enter` | 提交（触发 `ValueCommitted`） | 同左 | 等价于松手 |
| `Esc` | 取消拖拽（恢复 `StartValue`） | 同左 | 仅在拖拽中响应 |
| `Tab` | 离开 Slider | 离开 Slider | — |
| `Shift+Tab` | 回到上一个焦点 | 同左 | — |

### 8.1 步进算法

```csharp
private void StepValue(double delta)
{
    double newValue = Value + delta;
    newValue = ClampValue(newValue);
    if (IsSnapToTick) newValue = SnapToTick(newValue);
    SetCurrentValue(ValueProperty, newValue);
}
```

### 8.2 触界处理

步进到 `Min` / `Max` 时：
1. 触发 `ValueChanged` (`Source` 视原步进动作而定)
2. 触发 `MinReached` / `MaxReached` 路由事件
3. 追加伪类 `:at-min` / `:at-max`
4. **不**播放特殊动画（保持当前 Thumb 视觉不变）

### 8.3 Step 为 0 时的行为

`Step=0` 表示**连续**（不按 Step 对齐），键盘 `←` / `→` 使用 `1` 作为步进（与 `Step=1` 行为一致）。`IsSnapToTick` 强制开启时按 `TickFrequency` / `Ticks` 对齐。

## 9. 数据源支持

`AvSlider` 自身**不**内置数据源；支持通过 `Value` 双向绑定 + `INotifyPropertyChanged` 与 ViewModel 通信。

### 9.1 MVVM 模式

```xml
<AvSlider Value="{Binding Volume, Mode=TwoWay}"
          Min="0" Max="100" Step="1"
          Header="音量" />
```

```csharp
// ViewModel
[ObservableProperty]
private double _volume = 50;
```

### 9.2 单向绑定（受控模式）

```xml
<AvSlider Value="{Binding CurrentValue, Mode=OneWay}"
          Min="{Binding Min}" Max="{Binding Max}" />
```

外部需在 `ValueChanged` 回调中重新设值（以防循环）：

```csharp
slider.ValueChanged += (s, e) =>
{
    if (e.IsUserInitiated && e.NewValue > _vm.MaxAllowed)
    {
        ((AvSlider)s!).Value = _vm.MaxAllowed;  // 强制夹紧
    }
};
```

### 9.3 集合刻度

```xml
<AvSlider Ticks="{Binding TemperatureMarks}"
          IsSnapToTick="True" />
```

```csharp
[ObservableProperty]
private IList<double> _temperatureMarks = new[] { -20.0, 0.0, 25.0, 100.0, 200.0 };
```

---

## 10. 验证与夹紧逻辑

`AvSlider` 的"验证"特指**数值约束**与**对齐**；无字符串解析（与 `AvNumberInput` 不同）。

### 10.1 夹紧（Clamp）

```csharp
public double ClampValue(double value)
{
    if (value < Min) value = Min;
    if (value > Max) value = Max;
    if (Max - Min < 0) value = Math.Max(Min, Math.Min(Max, value));  // Min > Max 异常
    return value;
}
```

### 10.2 对齐（Snap）

```csharp
public double SnapToTick(double value)
{
    if (!IsSnapToTick) return value;

    if (Ticks != null && Ticks.Count > 0)
    {
        // 找最近的自定义刻度
        double closest = Ticks[0];
        double minDist = Math.Abs(value - closest);
        for (int i = 1; i < Ticks.Count; i++)
        {
            double dist = Math.Abs(value - Ticks[i]);
            if (dist < minDist) { minDist = dist; closest = Ticks[i]; }
        }
        return closest;
    }

    if (TickFrequency > 0)
    {
        // 对齐到 TickFrequency 倍数
        double offset = value - Min;
        long count = (long)Math.Round(offset / TickFrequency, MidpointRounding.AwayFromZero);
        return Min + count * TickFrequency;
    }

    // 退化到 Step 对齐
    if (Step > 0)
    {
        double offset = value - Min;
        long count = (long)Math.Round(offset / Step, MidpointRounding.AwayFromZero);
        return Min + count * Step;
    }

    return value;
}
```

### 10.3 边界条件

| 输入 | 行为 |
|------|------|
| `Value < Min` | 自动夹紧到 `Min`；触发 `MinReached` |
| `Value > Max` | 自动夹紧到 `Max`；触发 `MaxReached` |
| `Min == Max` | Slider 退化为单点；Thumb 固定在轨道中央；任何调整都保持 `Min` |
| `Min > Max`（用户配置错误）| 控制台警告；`Value` 仍按 `Max` 夹紧（保护） |
| `Ticks` 未排序 | **不**自动排序；显示与对齐可能错乱（v1.0 行为，v1.1 计划自动排序） |
| `Ticks` 包含 `Min` / `Max` 之外的值 | **不**绘制轨道外的刻度 |
| `TickFrequency` 与 `Ticks` 同时设置 | `Ticks` 优先；`TickFrequency` 被忽略 |
| `Step <= 0` | 抛 `ArgumentException`（B6.2 阶段校验） |

---

## 11. 动画集成

`AvSlider` 使用 `Av.Animation.Behaviors.TransitionBehavior` 接入过渡动画。

### 11.1 动画列表

| 动画 | 触发 | 时长 | 缓动 |
|------|------|------|------|
| ThumbHalo 淡入 | PointerEnter | `Av.Duration.Slider.ThumbHover` | CubicEaseInOut |
| ThumbHalo 淡出 | PointerLeave | `Av.Duration.Slider.ThumbHover` | CubicEaseInOut |
| Thumb 缩放 1.0→1.1 | PointerPressed | `Av.Duration.Slider.ThumbPress` | CubicEaseOut |
| Thumb 缩放 1.1→1.0 | PointerReleased | `Av.Duration.Slider.ThumbPress` | CubicEaseOut |
| TrackFill 颜色切换 | `IsEnabled` 变化 | `Av.Duration.Slider.TrackFill` | Linear |
| FocusRing 淡入 | GotFocus | `Av.Duration.Slider.FocusRing` | CubicEaseOut |
| FocusRing 淡出 | LostFocus | `Av.Duration.Slider.FocusRing` | CubicEaseIn |
| Tooltip 淡入 | 拖拽开始 / 键盘步进 | `150ms` | CubicEaseOut |
| Tooltip 淡出 | 拖拽结束 / 失焦 | `150ms` | CubicEaseIn |

### 11.2 拖拽中的 Thumb 跟随

拖拽中 Thumb 位置**不**做动画过渡（直接跟随 Pointer），仅在松手时若外部 `Value` 被重新设置（受控模式）时播放 100ms 的"对齐"动画。

```xml
<Style Selector="Thumb.PART_Thumb">
    <Setter Property="RenderTransform">
        <TranslateTransform />
    </Setter>
</Style>
```

### 11.3 减少动画偏好

用户开启系统"减少动画"（`MotionReducer`）时，自动停用 `ThumbHover` / `FocusRing` / `Tooltip` 动画，仅保留必要的 `TrackFill` 颜色切换。

---

## 12. 视觉规格（尺寸）

### 12.1 默认尺寸（Size=MD, Variant=Solid, Orientation=Horizontal）

| 元素 | 尺寸 |
|------|------|
| 控件最小宽度 | 120px |
| 控件推荐宽度 | 240px |
| 控件最小高度 | 24px（容纳 Thumb） |
| 轨道高度 | 6px（`Av.Double.Slider.TrackHeightMD`） |
| 轨道圆角 | 3px（`Av.Corner.Slider.Track`） |
| Thumb 直径 | 18px（`Av.Double.Slider.ThumbDiameterMD`） |
| Thumb 圆角 | 9999（圆形） |
| Thumb 描边 | 2px |
| Tick 长度 | 8px（`Av.Double.Slider.TickLengthMD`） |
| Tick 粗细 | 2px（`Av.Double.Slider.TickThickness`） |
| HitArea 扩展 | 12px（`Av.Double.Slider.HitAreaPadding`） |

### 12.2 三种 Size 对照

| 维度 | SM | MD | LG |
|------|-----|-----|-----|
| 轨道高度 | 4px | 6px | 8px |
| Thumb 直径 | 14px | 18px | 22px |
| Tick 长度 | 6px | 8px | 10px |
| 推荐最小宽度 | 80px | 120px | 160px |
| 推荐最小高度 | 20px | 24px | 28px |

### 12.3 垂直模式

垂直模式下"宽"和"高"互换：

| 维度 | Horizontal | Vertical |
|------|------------|----------|
| 控件最小宽度 | 120px（MD） | 24px（MD） |
| 控件最小高度 | 24px（MD） | 120px（MD） |
| 轨道方向 | 水平 | 垂直 |
| Thumb 移动方向 | 水平 | 垂直 |

---

## 13. 使用示例

### 13.1 基础用法

```xml
<AvSlider Min="0" Max="100" Step="1" />
```

### 13.2 受控 + 双向绑定

```xml
<AvSlider Value="{Binding Volume, Mode=TwoWay}"
          Min="0" Max="100" Step="1"
          Header="音量"
          IsTooltipVisible="True"
          TooltipFormat="{}{0}%" />
```

### 13.3 自定义刻度 + 对齐

```xml
<AvSlider Min="0" Max="100"
          Ticks="{Binding TemperatureMarks}"
          IsSnapToTick="True"
          TickPlacement="BottomRight" />
```

```csharp
[ObservableProperty]
private IList<double> _temperatureMarks = new[] { 0.0, 25.0, 50.0, 75.0, 100.0 };
```

### 13.4 垂直模式

```xml
<AvSlider Orientation="Vertical"
          Min="0" Max="10" Step="0.5"
          Height="200" Width="24" />
```

### 13.5 事件订阅

```csharp
slider.ValueChanged += (s, e) =>
{
    Console.WriteLine($"值从 {e.OldValue} 变为 {e.NewValue}（来源: {e.Source}）");
};

slider.ValueCommitted += (s, e) =>
{
    if (e.IsCancelled) Console.WriteLine("用户取消");
    else Console.WriteLine($"提交最终值: {e.Value}（来源: {e.Source}）");
};

slider.DragStarted += (s, e) => Console.WriteLine($"开始拖拽，起始值: {e.StartValue}");
slider.DragCompleted += (s, e) => Console.WriteLine($"结束拖拽，最终值: {e.CurrentValue}");
```

### 13.6 与 FormItem 集成

```xml
<AvFormItem Label="音量" Required="True" HasError="{Binding HasVolumeError}">
    <AvFormItem.Control>
        <AvSlider Value="{Binding Volume, Mode=TwoWay}"
                  Min="0" Max="100"
                  HasError="{Binding HasVolumeError, Mode=OneWay}"
                  ErrorMessage="{Binding VolumeError}" />
    </AvFormItem.Control>
</AvFormItem>
```

### 13.7 错误态

```xml
<AvSlider Value="150" Min="0" Max="100"
          HasError="True"
          ErrorMessage="音量超出有效范围" />
```

### 13.8 主题切换

```xml
<AvSlider Value="50" Min="0" Max="100" />
<!-- 切换主题 -->
<Application.RequestedThemeVariantChanged>
    <Setter Target="MySlider" Property="Background" Value="{DynamicResource Av.Brush.Slider.TrackBg}" />
</Application.RequestedThemeVariantChanged>
```

---

## 14. 资源令牌完整表

按 `Themes/tokens/slider.toml` 注册顺序列出全部令牌。

### 14.1 画刷（24 个）

```toml
# Track
"Av.Brush.Slider.TrackBg"            = "palette:Neutral:100"        # Light
"Av.Brush.Slider.TrackBg"            = "palette:Neutral:800"        # Dark
"Av.Brush.Slider.TrackFill"          = "palette:Primary:500"        # Light
"Av.Brush.Slider.TrackFill"          = "palette:Primary:400"        # Dark
"Av.Brush.Slider.TrackFillSoft"      = "palette:Primary:50"         # Light
"Av.Brush.Slider.TrackFillSoft"      = "palette:Primary:900"        # Dark
"Av.Brush.Slider.TrackBorder"        = "palette:Neutral:300"        # Light
"Av.Brush.Slider.TrackBorder"        = "palette:Neutral:600"        # Dark
"Av.Brush.Slider.TrackFillDisabled"  = "palette:Neutral:200"        # Light
"Av.Brush.Slider.TrackFillDisabled"  = "palette:Neutral:700"        # Dark
"Av.Brush.Slider.TrackBgDisabled"    = "palette:Neutral:100"        # Light
"Av.Brush.Slider.TrackBgDisabled"    = "palette:Neutral:800"        # Dark
"Av.Brush.Slider.TrackFillReadOnly"  = "palette:Neutral:300"        # Light
"Av.Brush.Slider.TrackFillReadOnly"  = "palette:Neutral:600"        # Dark
"Av.Brush.Slider.TrackError"         = "palette:Error:500"          # Light
"Av.Brush.Slider.TrackError"         = "palette:Error:400"          # Dark

# Thumb
"Av.Brush.Slider.ThumbBg"            = "#FFFFFF"                    # Light
"Av.Brush.Slider.ThumbBg"            = "palette:Neutral:50"         # Dark
"Av.Brush.Slider.ThumbBorder"        = "palette:Primary:500"        # Light
"Av.Brush.Slider.ThumbBorder"        = "palette:Primary:400"        # Dark
"Av.Brush.Slider.ThumbBorderHover"   = "palette:Primary:600"        # Light
"Av.Brush.Slider.ThumbBorderHover"   = "palette:Primary:300"        # Dark
"Av.Brush.Slider.ThumbBorderPressed" = "palette:Primary:700"        # Light
"Av.Brush.Slider.ThumbBorderPressed" = "palette:Primary:200"        # Dark
"Av.Brush.Slider.ThumbBorderFocus"   = "palette:Primary:500"        # Light
"Av.Brush.Slider.ThumbBorderFocus"   = "palette:Primary:400"        # Dark
"Av.Brush.Slider.ThumbBorderDisabled"= "palette:Neutral:300"        # Light
"Av.Brush.Slider.ThumbBorderDisabled"= "palette:Neutral:600"        # Dark
"Av.Brush.Slider.ThumbFill"          = "palette:Primary:500"        # Light
"Av.Brush.Slider.ThumbFill"          = "palette:Primary:400"        # Dark
"Av.Brush.Slider.ThumbHalo"          = "palette:Primary:100"        # Light
"Av.Brush.Slider.ThumbHalo"          = "palette:Primary:800"        # Dark
"Av.Brush.Slider.ThumbHaloPressed"   = "palette:Primary:200"        # Light
"Av.Brush.Slider.ThumbHaloPressed"   = "palette:Primary:700"        # Dark
"Av.Brush.Slider.ThumbError"         = "palette:Error:500"          # Light
"Av.Brush.Slider.ThumbError"         = "palette:Error:400"          # Dark

# Tick
"Av.Brush.Slider.TickMark"           = "palette:Neutral:400"        # Light
"Av.Brush.Slider.TickMark"           = "palette:Neutral:500"        # Dark
"Av.Brush.Slider.TickMarkActive"     = "palette:Primary:500"        # Light
"Av.Brush.Slider.TickMarkActive"     = "palette:Primary:400"        # Dark
"Av.Brush.Slider.TickMarkDisabled"   = "palette:Neutral:300"        # Light
"Av.Brush.Slider.TickMarkDisabled"   = "palette:Neutral:600"        # Dark
"Av.Brush.Slider.TickLabel"          = "palette:Neutral:600"        # Light
"Av.Brush.Slider.TickLabel"          = "palette:Neutral:400"        # Dark

# Focus / Tooltip
"Av.Brush.Slider.FocusRing"          = "palette:Primary:500"        # Light
"Av.Brush.Slider.FocusRing"          = "palette:Primary:400"        # Dark
"Av.Brush.Slider.TooltipBg"          = "palette:Neutral:800"        # Light
"Av.Brush.Slider.TooltipBg"          = "palette:Neutral:200"        # Dark
"Av.Brush.Slider.TooltipFg"          = "#FFFFFF"                    # Light
"Av.Brush.Slider.TooltipFg"          = "palette:Neutral:900"        # Dark
```

### 14.2 尺寸（11 个）

```toml
"Av.Double.Slider.TrackHeightSM"     = 4
"Av.Double.Slider.TrackHeightMD"     = 6
"Av.Double.Slider.TrackHeightLG"     = 8
"Av.Double.Slider.ThumbDiameterSM"   = 14
"Av.Double.Slider.ThumbDiameterMD"   = 18
"Av.Double.Slider.ThumbDiameterLG"   = 22
"Av.Double.Slider.TickLengthSM"      = 6
"Av.Double.Slider.TickLengthMD"      = 8
"Av.Double.Slider.TickLengthLG"      = 10
"Av.Double.Slider.TickThickness"     = 2
"Av.Double.Slider.HitAreaPadding"    = 12
```

### 14.3 动画时长（4 个）

```toml
"Av.Duration.Slider.ThumbHover"      = "150ms"
"Av.Duration.Slider.ThumbPress"      = "80ms"
"Av.Duration.Slider.TrackFill"       = "120ms"
"Av.Duration.Slider.FocusRing"       = "100ms"
```

### 14.4 圆角（2 个）

```toml
"Av.Corner.Slider.Track"             = 3
"Av.Corner.Slider.Thumb"             = 9999
```

> 注：上述令牌名实际由 `Av.Theme.Rules.SliderRule` 的 `Handle` 方法按前缀 `Av.Brush.Slider.*` / `Av.Double.Slider.*` / `Av.Duration.Slider.*` / `Av.Corner.Slider.*` 匹配并转换；`Themes/tokens/slider.toml` 仅有原始颜色 / 数值定义。

---

## 15. 模板结构（PART 速查）

参考 [§6](#6-模板结构) 的视觉树。

### 15.1 自定义模板指南

外部可重写 `AvSlider.Template` 实现自定义视觉：

```xml
<Style Selector="AvSlider">
    <Setter Property="Template">
        <ControlTemplate>
            <Border x:Name="PART_Root" Classes="mySliderRoot">
                <Grid>
                    <Border x:Name="PART_Track" Background="{DynamicResource Av.Brush.Slider.TrackBg}" />
                    <Thumb x:Name="PART_Thumb" Classes="mySliderThumb" />
                    <Popup x:Name="PART_Tooltip" IsOpen="False">
                        <TextBlock Text="{Binding $parent[AvSlider].Value, StringFormat={}{0:F1}}" />
                    </Popup>
                </Grid>
            </Border>
        </ControlTemplate>
    </Setter>
</Style>
```

> 必填 PART：`PART_Root` / `PART_Track` / `PART_Thumb`。若未提供 `PART_Tooltip`，则 `IsTooltipVisible` 强制视为 `false`（不报错）。

---

## 16. 键盘交互（详细表）

参考 [§8](#8-键盘交互)。本节给出**完整**键盘行为矩阵（含所有修饰键组合）。

| 按键 | 行为 |
|------|------|
| `←`（水平主轴） | `Value -= Step`，触发 `ValueChanged` |
| `→`（水平主轴） | `Value += Step` |
| `↑`（垂直主轴） | `Value += Step` |
| `↓`（垂直主轴） | `Value -= Step` |
| `Home` | `Value = Min` |
| `End` | `Value = Max` |
| `PageUp` | `Value = Min(Value + 10*Step, Max)` |
| `PageDown` | `Value = Max(Value - 10*Step, Min)` |
| `Enter` | 触发 `ValueCommitted`（`Source=EnterKey`） |
| `Esc` | 若在拖拽中，恢复 `StartValue` + 触发 `ValueCommitted`（`IsCancelled=true`） |
| `Tab` | 焦点离开 Slider |
| `Shift+Tab` | 焦点回到上一个控件 |
| `Shift+←` / `Shift+→` | 同 `←` / `→`（v1.0 不区分 Shift 修饰） |
| `Ctrl+←` / `Ctrl+→` | 同 `←` / `→`（v1.0 不区分 Ctrl 修饰） |
| 任意字符键 | 焦点离开 Slider（默认 Tab 行为） |

### 16.1 焦点获取路径

- **鼠标点击 Thumb**：Thumb 获得焦点，触发 `GotFocus`
- **鼠标点击轨道**：Thumb 获得焦点并移动到该位置
- **Tab 键进入**：Thumb 获得焦点
- **拖拽中**：焦点保持（即便鼠标移出控件）
- **拖拽结束**：焦点保留在 Thumb（便于键盘继续调整）

### 16.2 焦点离开时的处理

- 若有未提交的拖拽中间值：触发 `ValueCommitted`（`Source=LostFocus`）
- 若 `IsReadOnly=true`：**不**触发 `ValueCommitted`（值未变化）
- 移除 `:focused` 伪类

---

## 17. 无障碍（Accessibility）

### 17.1 自动化属性

| 属性 | 来源 | 用途 |
|------|------|------|
| `AutomationProperties.Name` | `Header` 或控件 `Name` 属性 | 屏幕阅读器朗读 |
| `AutomationProperties.HelpText` | `ErrorMessage`（`HasError=true` 时） | 错误描述 |
| `AutomationProperties.AcceleratorKey` | （v1.0 不实现） | — |
| `AccessibilityRole` | `Slider` | UIA Role |
| `AccessibilityValue.Minimum` | `Min` | UIA RangeValue |
| `AccessibilityValue.Maximum` | `Max` | UIA RangeValue |
| `AccessibilityValue.Value` | `Value` | UIA Value |
| `AccessibilityValue.SmallChange` | `Step` | UIA SmallChange |
| `AccessibilityValue.LargeChange` | `Step * 10` | UIA LargeChange |

### 17.2 键盘可达性

- `Tab` 可达
- 方向键可调
- 屏幕阅读器朗读"X of Y"（"50 of 100"）

### 17.3 高对比度模式

`Av.Theme` 在系统启用高对比度时自动将 `ThumbBorder` 切换为 4px 宽高对比度白边（具体值由 `HighContrast` Token 决定）。

---

## 18. 与 FormItem 集成契约

`AvSlider` 可作为 `AvFormItem.Control` 嵌入；集成时遵循以下契约：

### 18.1 数据流

```
FormItem
  ├─ Label="音量"        ─→ Slider.Header (可选覆盖)
  ├─ Required="True"     ─→ Slider 上无直接体现，由 FormItem 红星标识
  ├─ HasError="True"     ─→ Slider.HasError="True" (包装)
  ├─ ErrorMessage="..."  ─→ Slider.ErrorMessage="..." (包装)
  └─ Value               ─→ Slider.Value (双向)
```

### 18.2 校验联动

```xml
<AvFormItem Label="音量"
             HasError="{Binding HasVolumeError}"
             ErrorMessage="{Binding VolumeError}">
    <AvFormItem.Control>
        <AvSlider Min="0" Max="100"
                  Value="{Binding Volume, Mode=TwoWay}"
                  HasError="{Binding HasVolumeError, Mode=OneWay}"
                  ErrorMessage="{Binding VolumeError, Mode=OneWay}" />
    </AvFormItem.Control>
</AvFormItem>
```

`Slider` 不主动触发 `FormItem.Validate()`（与 `AvNumberInput` 一致）；校验由 ViewModel 负责。

### 18.3 必填校验

`FormItem.Required` 对 `Slider` 无"必填"概念（Slider 永远有值，默认为 `Min`）；如需"必须为某值"校验，ViewModel 自行检查。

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

- `Av.Theme.Rules.SliderRule`（`AvSlider` 专用）
- `Av.Theme/Themes/Semantic/Slider.axaml`
- `Themes/tokens/slider.toml`
- `Themes/keys.toml` 中 `#include "tokens/slider.toml"`

---

## 20. 完整 API 速查表

### 20.1 公共属性

| 名称 | 类型 | 默认 | 类别 |
|------|------|------|------|
| `Value` | `double` | `0` | StyledProperty |
| `Min` | `double` | `0` | StyledProperty |
| `Max` | `double` | `100` | StyledProperty |
| `Step` | `double` | `1` | StyledProperty |
| `IsSnapToTick` | `bool` | `false` | StyledProperty |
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
| `ClampValue(double)` | `double` | 将值夹紧到 `[Min, Max]` |
| `SnapToTick(double)` | `double` | 将值对齐到最近刻度 |
| `StepValue(double delta)` | `void` | 按增量步进（自动 Clamp + Snap） |
| `JumpToValue(double)` | `void` | 直接设置（不触发 Clamp/Snap） |
| `CommitValue(SliderValueCommitSource)` | `void` | 触发 `ValueCommitted` 事件 |
| `CancelDrag()` | `void` | 取消当前拖拽（恢复 `StartValue`） |

### 20.3 公共事件

| 名称 | EventArgs | 策略 |
|------|-----------|------|
| `ValueChanged` | `SliderValueChangedEventArgs` | Direct |
| `ValueCommitted` | `SliderValueCommittedEventArgs` | Direct |
| `DragStarted` | `SliderDragEventArgs` | Bubbling |
| `DragCompleted` | `SliderDragEventArgs` | Bubbling |
| `MinReached` | `RoutedEventArgs` | Direct |
| `MaxReached` | `RoutedEventArgs` | Direct |

### 20.4 静态方法

| 名称 | 返回 | 说明 |
|------|------|------|
| `Slider.GetValue(AvSlider)` | `double` | 静态属性访问器 |
| `Slider.SetValue(AvSlider, double)` | `void` | 静态属性设置器 |

---

## 21. 与 AvNumberInput / AvSwitch 的差异

### 21.1 与 AvNumberInput 对比

| 维度 | AvNumberInput | AvSlider |
|------|---------------|----------|
| 输入方式 | 文本框 + Stepper | 拖拽 Thumb + 点击轨道 |
| 取值范围 | 连续 double | 连续 double + 步进 |
| 刻度 | 无 | 有（Tick） |
| 字符串解析 | 有（`Parser` / `Formatter`） | 无 |
| 必填校验 | 有（`Value==0` 视为未填） | 无（永远有值） |
| 失焦提交 | 有 | 有 |
| Esc 还原 | 有（还原 `CommittedValue`） | 有（还原 `StartValue`） |
| 鼠标滚轮 | 调整值 | 无（无滚轮交互） |
| 路由事件数 | 5 个 | 6 个 |
| 模板 | Grid 2 列（TextBox + Stepper） | Border + Grid（Track + Tick + Thumb） |
| 依赖 | Av.TextBox | 无 |
| 数据类型 | `double` | `double` |

### 21.2 与 AvSwitch 对比

| 维度 | AvSwitch | AvSlider |
|------|----------|----------|
| 用途 | 二态切换 | 连续值选择 |
| 数据类型 | `bool` | `double` |
| 视觉 | 胶囊 + 圆点 | 轨道 + 拇指 |
| 交互 | 点击切换 | 拖拽 / 步进 |
| 状态 | `IsOn` / `IsOff` | `Value` 在 `[Min, Max]` |
| 路由事件 | `Toggled` | `ValueChanged` / `ValueCommitted` |
| 错误态 | 无（v1.0） | 有 |

### 21.3 不复用的内容

`AvSlider` **不**复用以下 Av 既有组件：
- `AvTextBox`（无文本输入）
- `AvNumberInput`（无 Stepper 按钮）
- `AvSwitch`（二态模型不匹配）
- `AvRadioButton` / `AvCheckBox`（选择模型不匹配）

`AvSlider` **复用**：
- `Avalonia.Controls.Primitives.Thumb`（拖拽基础设施）
- `Av.Theme` 主题系统
- `Av.Animation` 动画基础设施
- `Av.FormItem`（运行时集成）

---

## 22. 已知边界与后续增强

### 22.1 当前不支持

- **双向 RangeSlider 联动**：v1.0 仅 `AvSlider` 单值；`AvRangeSlider` 是独立控件
- **`Min > Max` 异常保护**：仅控制台警告 + Clamp 保护，不抛异常
- **`Ticks` 自动排序**：v1.0 假设用户传入已排序的 `IList<double>`；v1.1 计划自动排序
- **`TickPlacement` 与 `Orientation` 自动适配**：v1.0 仍需用户根据 Orientation 选择 `TopLeft` / `BottomRight`；v1.1 计划提供 `Auto` 模式
- **触摸优化的 Thumb**：v1.0 Thumb 大小与桌面一致；v1.1 计划触摸模式放大到 28px
- **触觉反馈（Haptics）**：v1.0 不提供；v1.1 计划在拖拽越过 Tick 时触发轻微震动
- **刻度标签（TickLabel）**：v1.0 仅画线，不画文字；v1.1 计划支持 `TickLabelFormat` 自动绘制标签
- **方向反转（RightToLeft）**：v1.0 水平方向不反转（与 Material 一致）；v1.1 评估 RTL 支持
- **触摸拖拽锁定轴**：v1.0 触摸拖拽不锁定水平 / 垂直轴，可能误触；v1.1 计划根据 `Orientation` 锁定
- **拖拽惯性（Inertia）**：v1.0 拖拽松手即停；v1.1 计划加 200ms 减速惯性
- **多滑块联动（Compound Slider）**：v1.0 不支持多 Thumb（`AvRangeSlider` 是独立控件）
- **滑块标签跟随（Floating Label）**：v1.0 不支持；v1.1 评估
- **`Min` / `Max` 动态绑定**：v1.0 假设 `Min` / `Max` 在初始化时设定，运行时改变需要 `RefreshLayout` 触发

### 22.2 后续增强候选

- **`ValueFormat` 全局格式化**：与 `TooltipFormat` 分开，控制 Slider 旁标签显示
- **`Marks` 集合（带标签的刻度）**：每项为 `SliderMark { Value, Label }`
- **`Decimals` 属性**：自动按 `Math.Round(value, Decimals)` 四舍五入
- **`AllowWrap` 属性**：`true` 时 `Value > Max` 自动跳回 `Min`
- **`Inverted` 属性**：`true` 时轨道方向反转（值方向 = 视觉反方向）
- **`Direction` 属性**：控制值增长方向（LeftToRight / RightToLeft / TopToBottom / BottomToTop）
- **`TickColorActive` 渐变**：已通过 Thumb 区段的刻度从主色渐变到错误色（用于错误态渐变）
- **`ThumbCommand` 属性**：`ICommand` 模式替代 `DragStarted` / `DragCompleted` 事件
- **`StepButtons` 模式**：v1.0 不提供 +/- 按钮；v1.1 计划可选 Stepper 按钮（与 `AvNumberInput` 共享样式）
- **`RangeSlider` 联动接口**：`IRangePart` 标记接口 + 双向 `PartnerSlider` 属性
- **触摸优化模式**：自动识别触摸设备，放大 Thumb / 延长 HitArea
- **辅助功能扩展**：`AccessibilityDescription` 属性 + 自定义 `IsInertial` 屏幕阅读器朗读

### 22.3 与其他组件的协同

- **`AvNumberInput` 联动**：v1.1 计划 `AvNumberInput` 与 `AvSlider` 共享数据源
- **`AvSelect` 集成**：提供预定义 Step 列表（如 `[0.1, 0.5, 1, 5, 10]`），用户可在 `Select` 中选择步进
- **`AvTooltip` 集成**：使用 `AvTooltip` 替换内置 Tooltip（自动支持富文本）
- **`AvFormItem` 增强**：支持 `AvSlider` 的 `Min` / `Max` 自动从 FormItem 同步（v1.0 阶段需手动同步）
- **`AvDataGrid` 列筛选**：列筛选条用 `AvSlider` 实现范围筛选（v1.1 计划）
- **`AvTree` 节点排序**：拖动节点到 `AvSlider` 控制区段作为"权重"参考

---

**文档结束**。后续 Task B6.2 起将按此文档实现控件骨架，本文档为需求单一来源。

> **下一步行动**：
> 1. B6.2 阶段创建 `d:\Avalonia_Project\Design\Design\Av.Slider\Av.Slider.csproj`（目标框架 `net10.0` + Avalonia 12.0.5 + `ProjectReference Av.Animation`）
> 2. 实现 `AvSlider.cs`（继承 `TemplatedControl`，定义 17 个属性 + 6 个事件 + 4 个 PART_）
> 3. 实现 `Slider.Template.axaml`（按 §6 模板结构）
> 4. 实现 `Slider.Events.cs`（`SliderValueChangedEventArgs` / `SliderValueCommittedEventArgs` / `SliderDragEventArgs` + 3 个枚举）
> 5. 实现 `Av.Slider.Tests` 项目（80+ xUnit 测试覆盖：默认值、值变化、边界、Step 对齐、Tick 渲染、Orientation 切换、键盘事件、拖拽事件、ThemeVariant 切换）
> 6. B6.3 阶段实现 `Av.Theme.Rules.SliderRule` + `Slider.axaml` Light/Dark + Demo（10+ 场景）

