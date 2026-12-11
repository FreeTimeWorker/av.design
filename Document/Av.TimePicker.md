# Av.TimePicker 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-07-19
> **状态**: 规划中（Task C2.1 - 文档先行）
> **相关任务**: `组件开发后续计划.md` § Phase C · 组件 C2 · Task C2.1 ~ C2.4
> **参考蓝本**: [Av.DatePicker.md](./Av.DatePicker.md) / [Av.NumberInput.md](./Av.NumberInput.md) / [Av.TextBox.md](./Av.TextBox.md)

> **本文档与 Av.DatePicker.md 高度同步**。`AvTimePicker` 在 `AvTextBox` 基础上扩展**时间语义**（`SelectedTime` / `Format` / `MinuteStep` / `SecondStep` / `Use12Hours`）、**弹出式时间面板**（`AvTimePanel`）。所有未在本文档显式扩展的属性（`Placeholder` / `IsReadOnly` / `IsClearable` / `Size` / `Variant` / `IsEnabled` / `HasError` / `ErrorMessage` / `Background` / `Foreground` / `BorderBrush` / `BorderThickness` / `CornerRadius` / `Padding`）**完全复用** `Av.TextBox.md` 的定义。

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
11. [Size / Variant](#11-size--variant)
12. [IsClearable / Shortcuts](#12-isclearable--shortcuts)
13. [AvTimePanel 面板控件](#13-avtimepanel-面板控件)
14. [国际化](#14-国际化)
15. [无障碍（Accessibility）](#15-无障碍accessibility)
16. [与 FormItem 集成契约](#16-与-formitem-集成契约)
17. [与 AvDatePicker 集成](#17-与-avdatepicker-集成)
18. [单元测试矩阵](#18-单元测试矩阵)
19. [Demo 11 区规划](#19-demo-11-区规划)
20. [迁移指南](#20-迁移指南)
21. [常见问题](#21-常见问题)
22. [版本历史](#22-版本历史)

---

## 1. 概述

`AvTimePicker` 是 Av UI 设计系统的**时间选择**组件，提供在 00:00:00 ~ 23:59:59 范围内选择时间的能力，支持 12/24 小时制、分钟/秒步长设置。UI 由"输入框 + 触发按钮 + 弹出式 `AvTimePanel` 面板"三部分组成。命名空间为 `Av.TimePicker.Controls`，程序集为 `Av.TimePicker`（与 `Av.DatePicker` 共享 `Av.DatePicker` 程序集，或拆为独立程序集）。

> **程序集决策**：v1.0 将 TimePicker 放入 `Av.DatePicker` 程序集（共享时间相关基础设施），后续视代码量决定是否拆分为 `Av.TimePicker`。

### 核心能力

- **时间值**：`SelectedTime`（`TimeSpan?`，受控/非受控均支持）
- **格式**：`Format` 控制显示文本（默认 `HH:mm`，支持 `HH:mm:ss`）
- **步长**：`MinuteStep` / `SecondStep` 控制分钟/秒选择面板的步进间隔
- **12/24 小时制**：`Use12Hours` 切换显示模式，自动添加 AM/PM 指示器
- **范围**：`MinTime` / `MaxTime` 限制可选范围（`null` 表示不限制）
- **禁用时间**：`DisabledTimes` 提供不可选时间集合
- **清空**：`IsClearable` 显示"清空"按钮
- **快捷选择**：`Shortcuts` 提供预置快捷入口（"现在" / "整点" / "上午 9 点" / 自定义）
- **触发方式**：点击输入框右侧 `PART_TriggerButton` 弹出 Popup，也可通过 `IsDropDownOpen=true` 代码触发
- **FormItem 集成**：`SelectedTime` 触发 `FormItem.Validate()`；`HasError` / `ErrorMessage` 双向驱动
- **主题动态切换**：所有画刷/尺寸/动画通过 `DynamicResource` 引用
- **国际化**：内置 `zh-CN` / `en-US` 两套本地化文件（AM/PM 文字），可通过 `Av.I18N` 扩展

### 视觉概览

```
┌─────────────────────────────────────┬──────┐
│ 14:30                     ⏰    ×    │ ▼    │   ← AvTextBox 区域 (PART_TextBox)
│                                     │      │   ← 触发按钮 (PART_TriggerButton)
└─────────────────────────────────────┴──────┘
        ↑ 点击触发按钮或输入框 → 打开 Popup
        ↓
   ┌─ Popup（PART_Popup，IsLightDismissOnPress=False）────┐
   │ ┌─ AvTimePanel ──────────────────────────────────┐  │
   │ │  ┌─────────┬─────────┬─────────┬─────────┐    │  │
   │ │  │   时    │   分    │   秒    │  AM/PM  │    │  │  ← 三/四列滚动选择器
   │ │  │   12    │   00    │   00    │   AM    │    │  │
   │ │  │   13    │   15    │   15    │   PM    │    │  │
   │ │  │  [14]   │  [30]   │  [45]   │         │    │  │  ← 选中项高亮
   │ │  │   15    │   45    │   60    │         │    │  │
   │ │  │   16    │    0    │    0    │         │    │  │
   │ │  └─────────┴─────────┴─────────┴─────────┘    │  │
   │ │  ─────────────────────────────────────────── │  │
   │ │  快捷:  [现在]  [整点]  [上午9点]             │  │  ← 快捷栏 (PART_Shortcuts)
   │ └────────────────────────────────────────────────┘  │
   └────────────────────────────────────────────────────┘
```

> **12 小时制视觉**：当 `Use12Hours=true` 时，第四列显示 AM/PM 选择器，输入框显示格式自动变为 `hh:mm tt` 或 `HH:mm`（根据 Format 设置）。

### 继承关系

`AvTimePicker` **不**继承自 `AvTextBox`（避免暴露 19 个文本输入属性导致 API 膨胀），而是以**组合（Composition）** 模式持有 `AvTextBox` 实例作为输入展示区（`PART_TextBox`）。

```csharp
public class AvTimePicker : TemplatedControl
{
    private AvTextBox? _textBox;        // 组合持有，非继承
    private AvTimePanel? _panel;        // 时间面板（Task C2.2）
    private Popup? _popup;              // 弹出层
    // ...
}
```

> **Why 组合优于继承**：与 `AvDatePicker` 同理 —— `AvTextBox` 持续演进，继承会让 `AvTimePicker` 跟着膨胀且破坏语义边界。组合模式让 `AvTextBox` 始终是"输入框实现细节"，`AvTimePicker` 对外只暴露时间语义属性。

### 范围与关系

- `AvTimePicker` 与 `AvDatePicker`（C1）/`AvDateTimePicker`（C3）共享时间选择基础设施
- `AvTimePicker` 内部 `AvTextBox` 实例强制 `IsReadOnly=true`（v1.0 禁止键盘直接编辑时间文本，必须通过面板选择；v1.1 计划支持键盘文本编辑）
- `AvTimePicker` 依赖 `Av.TextBox`（编译期）+ `Av.Theme` + `Av.Animation`
- `AvTimePicker` 暴露 `PART_TimePanel` 子控件，可单独作为 `AvTimePanel` 使用

---

## 2. 属性列表

`AvTimePicker` 自身定义 12 个时间语义相关属性 + 复用 `AvTextBox` 14+ 视觉属性。

### 2.1 时间语义属性（核心）

| 属性名 | 类型 | 默认值 | 来源 | 说明 |
|--------|------|--------|------|------|
| `SelectedTime` | `TimeSpan?` | `null` | **新增** | 当前选中时间，受控属性，双向绑定 |
| `Format` | `string` | `"HH:mm"` | **新增** | 显示/解析格式字符串（`HH:mm` / `HH:mm:ss` / `hh:mm tt` 等） |
| `MinuteStep` | `int` | `1` | **新增** | 分钟列步长（1/5/10/15/30） |
| `SecondStep` | `int` | `1` | **新增** | 秒列步长（1/5/10/15/30） |
| `Use12Hours` | `bool` | `false` | **新增** | 是否使用 12 小时制（显示 AM/PM 列） |
| `MinTime` | `TimeSpan?` | `null` | **新增** | 最小可选时间（包含），`null` 表示不设下界 |
| `MaxTime` | `TimeSpan?` | `null` | **新增** | 最大可选时间（包含），`null` 表示不设上界 |
| `DisabledTimes` | `IList<TimeSpan>?` | `null` | **新增** | 不可选时间集合；用于休息时间、已预约等场景 |
| `Placeholder` | `string?` | `null` | **新增** | 空值占位提示（代理至内部 `AvTextBox.Placeholder`） |
| `IsClearable` | `bool` | `false` | **新增** | 是否显示"清空"按钮（代理至内部 `AvTextBox.IsClearable`） |
| `IsDropDownOpen` | `bool` | `false` | **新增** | 弹出层是否打开（受控/非受控） |
| `Shortcuts` | `IList<TimePickerShortcut>?` | `null` | **新增** | 预置快捷入口集合 |

> v1.0 范围属性统计：`AvTimePicker` 新增 12 个时间语义属性 + 复用 `AvTextBox` 14+ 视觉属性 = **26+** 公共属性。

### 2.2 复用 AvTextBox 属性

| 属性名 | 类型 | 默认值 | 来源 | 说明 |
|--------|------|--------|------|------|
| `Size` | `TextBoxSize` | `MD` | 复用 | 输入框尺寸（XS/SM/MD/LG） |
| `Variant` | `TextBoxVariant` | `Outline` | 复用 | 输入框样式（Outline/Filled/Underline） |
| `IsEnabled` | `bool` | `true` | 复用 | 是否启用 |
| `IsReadOnly` | `bool` | `true` | 复用（强制） | 是否只读（v1.0 强制 true，禁止键盘编辑） |
| `HasError` | `bool` | `false` | 复用 | 是否显示错误态 |
| `ErrorMessage` | `string?` | `null` | 复用 | 错误提示信息 |
| `Background` | `IBrush?` | `null` | 复用 | 背景色（覆盖主题） |
| `Foreground` | `IBrush?` | `null` | 复用 | 前景色（覆盖主题） |
| `BorderBrush` | `IBrush?` | `null` | 复用 | 边框色（覆盖主题） |
| `BorderThickness` | `Thickness` | `default` | 复用 | 边框粗细 |
| `CornerRadius` | `CornerRadius` | `default` | 复用 | 圆角 |
| `Padding` | `Thickness` | `default` | 复用 | 内边距 |

> **强制 IsReadOnly**：v1.0 中 `AvTimePicker` 强制内部 `AvTextBox.IsReadOnly=true`，即使外部设置 `IsReadOnly=false` 也无效。v1.1 计划支持键盘编辑时间文本。

### 2.3 属性详细说明

#### `SelectedTime`

| 维度 | 说明 |
|------|------|
| 类型 | `TimeSpan?` |
| 默认 | `null`（未选择） |
| 受控 | 双向绑定（TwoWay） |
| 行为 | 用户在面板中选择时间后立即更新；外部设置时同步更新面板 |
| 触发事件 | `SelectedTimeChanged`（时间变更时触发） |
| 范围校验 | 超出 `MinTime` / `MaxTime` 范围时自动夹紧到边界 |

#### `Format`

| 维度 | 说明 |
|------|------|
| 类型 | `string` |
| 默认 | `"HH:mm"`（24 小时制，不含秒） |
| 格式字符 | 支持 .NET `DateTime.ToString` 时间相关格式字符（`HH` / `hh` / `mm` / `ss` / `tt` 等） |
| 常用格式 | `HH:mm` / `HH:mm:ss` / `hh:mm tt` / `hh:mm:ss tt` |
| 与 Use12Hours | `Use12Hours=true` 时，建议使用 `hh:mm tt` 或 `hh:mm:ss tt`；若使用 `HH:mm` 则强制显示 24 小时制 |
| 解析 | 解析时优先用 `DateTime.ParseExact(Format)`；失败回退到 `DateTime.Parse(DisplayText)` |

#### `MinuteStep` / `SecondStep`

| 维度 | 说明 |
|------|------|
| 类型 | `int` |
| 默认 | `1`（每分钟/秒都可选） |
| 常用值 | `1` / `5` / `10` / `15` / `30` |
| 行为 | 面板中分钟/秒列仅显示步长的整数倍值；用户选择后自动取最近的步长值 |
| 约束 | 必须 ≥ 1 且 ≤ 60；否则抛 `ArgumentOutOfRangeException` |
| 联动 | 设置 `MinuteStep=15` 时，`SelectedTime` 自动对齐到最近的 15 分钟（如 14:30 → 14:30，14:37 → 14:30） |

#### `Use12Hours`

| 维度 | 说明 |
|------|------|
| 类型 | `bool` |
| 默认 | `false`（24 小时制） |
| 行为 | `true` 时面板显示 AM/PM 第四列；`false` 时隐藏 |
| 显示格式 | 默认使用 `hh:mm tt`；若 `Format` 显式指定 `HH:mm` 则以 Format 为准 |
| 输入框 | 12 小时制下输入框显示 `02:30 PM` 而非 `14:30` |
| 值范围 | 12 小时制下 `SelectedTime` 仍使用 24 小时制存储（如 `14:30` 而非 `02:30 PM`） |

#### `MinTime` / `MaxTime`

| 维度 | 说明 |
|------|------|
| 类型 | `TimeSpan?` |
| 默认 | `null`（不限制） |
| 约束 | `MinTime > MaxTime` 时 `AvTimePicker` 抛 `ArgumentException`（在 setter 内校验） |
| 行为 | 小于 `MinTime` / 大于 `MaxTime` 的时间在面板中显示为不可选（半透明 + 不可点击） |
| 联动 | `SelectedTime` 落在范围外时自动夹紧到边界 |
| 触发事件 | 触界时触发 `MinTimeReached` / `MaxTimeReached` 路由事件 |

#### `DisabledTimes`

| 维度 | 说明 |
|------|------|
| 类型 | `IList<TimeSpan>?` |
| 默认 | `null`（不禁用任何时间） |
| 用途 | 休息时间、已预约时间、非工作时间等 |
| 性能 | 内部用 `HashSet<TimeSpan>` 索引，O(1) 查询 |
| 行为 | 命中集合的时间在面板中显示为不可选 |
| 变更监听 | 实现 `INotifyCollectionChanged` 时自动响应集合变更 |

#### `Shortcuts`

| 维度 | 说明 |
|------|------|
| 类型 | `IList<TimePickerShortcut>?` |
| 默认 | `null`（不显示快捷栏） |
| 内置 | `Now` / `NextHour`（下一个整点）/ `Morning9`（上午 9 点）/ `Afternoon2`（下午 2 点） |
| 行为 | 点击快捷项 → 设置 `SelectedTime` → 关闭 Popup |
| 位置 | 渲染在时间面板底部（PART_Shortcuts） |

### 2.4 受控 vs 非受控

`AvTimePicker` 同时支持受控与非受控模式：

- **受控**：外部通过 `TwoWay` 绑定 `SelectedTime`；用户选择时**先**更新内部值，关闭面板时**才**写回绑定源（通过 `TimeSelected` 事件）
- **非受控**：外部仅设初值；用户选择时直接修改

```xml
<!-- 受控：双向绑定 -->
<AvTimePicker SelectedTime="{Binding MeetingTime, Mode=TwoWay}"
              Use12Hours="True" />

<!-- 非受控：仅初值 -->
<AvTimePicker SelectedTime="14:30" MinuteStep="15" />
```

---

## 3. 枚举类型

`AvTimePicker` **新增 1 个枚举** + **复用 2 个 AvTextBox 枚举**。

### 3.1 `TimePickerShortcut`（新增）

| 值 | 计算方式 | 适用场景 |
|----|----------|----------|
| `Now` | `DateTime.Now.TimeOfDay` | 当前时间 |
| `NextHour` | 下一个整点（如 14:30 → 15:00） | 整点预约 |
| `PrevHour` | 上一个整点（如 14:30 → 14:00） | 整点回顾 |
| `Morning9` | `09:00:00` | 上班打卡 |
| `Afternoon2` | `14:00:00` | 下午上班 |
| `EndOfDay` | `23:59:59` | 一天结束 |
| `Custom` | 通过 `ITimePickerShortcutItem` 自定义 | 业务自定义 |

### 3.2 复用的枚举

| 枚举 | 行为 | 备注 |
|------|------|------|
| `TextBoxSize` | 与 AvTextBox 完全一致 | 高度/字号/内边距随 Size 缩放 |
| `TextBoxVariant` | 与 AvTextBox 完全一致 | Outline / Filled / Underline |

### 3.3 不定义的枚举

下列候选枚举在 v1.0 **不定义**，避免枚举膨胀：

| 候选枚举 | 说明 | 替代方案 |
|----------|------|----------|
| `TimePickerSize` | 独立尺寸枚举 | **复用** `TextBoxSize` |
| `TimePickerVariant` | 独立样式枚举 | **复用** `TextBoxVariant` |
| `TimePickerMode` | 时间选择模式（滚轮/输入） | v1.0 仅支持滚轮面板；v1.1 计划 |

---

## 4. 路由事件

`AvTimePicker` 暴露 **7 个业务事件** + **复用 AvTextBox 3 个事件**，**全部使用 Direct 策略**。

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `SelectedTimeChanged` | Direct | `TimeChangedEventArgs` | `SelectedTime` 变更时立即触发 |
| `TimeSelected` | Direct | `TimeChangedEventArgs` | 用户在面板中**确认**选择时触发（关闭面板或点快捷） |
| `DropDownOpened` | Direct | `RoutedEventArgs` | 弹出层打开时触发 |
| `DropDownClosed` | Direct | `RoutedEventArgs` | 弹出层关闭时触发 |
| `MinTimeReached` | Direct | `RoutedEventArgs` | `SelectedTime` 触达 `MinTime` 时触发 |
| `MaxTimeReached` | Direct | `RoutedEventArgs` | `SelectedTime` 触达 `MaxTime` 时触发 |
| `ParseError` | Direct | `ParseErrorEventArgs` | 文本解析失败时触发 |

### 4.1 事件参数类

#### `TimeChangedEventArgs`

```csharp
public class TimeChangedEventArgs : RoutedEventArgs
{
    public TimeSpan? OldTime { get; }       // 变更前的时间
    public TimeSpan? NewTime { get; }       // 变更后的时间
    public bool IsUserInitiated { get; }    // true: 用户触发; false: 代码或绑定触发
    public TimeChangeSource Source { get; } // 变更来源枚举
}

public enum TimeChangeSource
{
    Unknown,            // 代码或绑定设置
    UserClick,          // 鼠标点击时间项
    Scroll,             // 滚轮滚动选择
    Keyboard,           // 键盘上下键 + Enter
    Shortcut,           // 快捷栏（现在/整点/...）
    ClearButton,        // "清空"按钮
    MinReached,         // 触达 MinTime 触界
    MaxReached,         // 触达 MaxTime 触界
    ParserError,        // 解析失败时（NewTime = OldTime）
}
```

### 4.2 事件触发时机

| 触发动作 | `SelectedTimeChanged` | `TimeSelected` |
|----------|------------------------|----------------|
| 点击时间项 | ✅ (`Source=UserClick`) | ✅ |
| 滚轮滚动选择 | ✅ (`Source=Scroll`) | ✅ |
| 按 `↑↓` 移动 + Enter | ✅ (`Source=Keyboard`) | ✅ |
| 点击快捷栏 | ✅ (`Source=Shortcut`) | ✅ |
| 点击"清空"按钮 | ✅ (`Source=ClearButton`) | ✅ |
| 代码设置 `SelectedTime` | ✅ (`Source=Unknown`) | ❌ |

> **`TimeSelected` vs `SelectedTimeChanged`**：
> - `SelectedTimeChanged`：值变化时**立即**触发（粒度细）
> - `TimeSelected`：用户**确认**时触发（粒度粗，用于业务提交）

---

## 5. 主题资源令牌

所有令牌通过 `DynamicResource` 引用，由 `Av.Theme` 系统的 `TimePickerRule` 注入。

### 5.1 画刷令牌（Av.Brush.TimePicker.*）

| 资源 Key | 用途 |
|----------|------|
| **整体** | |
| `Av.Brush.TimePicker.Background` | 输入框背景色 |
| `Av.Brush.TimePicker.Background.Disabled` | 禁用态输入框背景色（实色灰面） |
| `Av.Brush.TimePicker.Border` | 外边框色 |
| `Av.Brush.TimePicker.Border.Focus` | 聚焦态边框色 |
| `Av.Brush.TimePicker.Border.Error` | 错误态边框色 |
| `Av.Brush.TimePicker.Foreground` | 文本颜色 |
| `Av.Brush.TimePicker.Placeholder` | 占位提示文本颜色 |
| **触发按钮** | |
| `Av.Brush.TimePicker.Trigger.Icon.Default` | 触发按钮图标默认色（时钟图标） |
| `Av.Brush.TimePicker.Trigger.Icon.Hover` | 触发按钮图标悬停色 |
| `Av.Brush.TimePicker.Trigger.Icon.Pressed` | 触发按钮图标按下色 |
| `Av.Brush.TimePicker.Trigger.Icon.Disabled` | 触发按钮图标禁用色 |
| `Av.Brush.TimePicker.Trigger.Background.Hover` | 触发按钮悬停背景 |
| **面板** | |
| `Av.Brush.TimePicker.Panel.Background` | 时间面板背景 |
| `Av.Brush.TimePicker.Panel.Border` | 时间面板边框 |
| `Av.Brush.TimePicker.Panel.Shadow` | 时间面板阴影色 |
| `Av.Brush.TimePicker.Panel.Column.Header.Foreground` | 列标题文字色（时/分/秒） |
| `Av.Brush.TimePicker.Panel.Item.Foreground` | 时间项默认文字色 |
| `Av.Brush.TimePicker.Panel.Item.Foreground.Muted` | 不可选时间文字色（半透明） |
| `Av.Brush.TimePicker.Panel.Item.Foreground.Selected` | 选中项文字色 |
| `Av.Brush.TimePicker.Panel.Item.Background.Hover` | 时间项悬停背景 |
| `Av.Brush.TimePicker.Panel.Item.Background.Selected` | 选中项背景 |
| `Av.Brush.TimePicker.Panel.Shortcut.Foreground` | 快捷按钮文字色 |
| `Av.Brush.TimePicker.Panel.Shortcut.Background.Hover` | 快捷按钮悬停背景 |

> **画刷合计**：输入框 6 + 触发按钮 5 + 面板 13 = **24 个画刷令牌**。

### 5.2 尺寸令牌（Av.Double.TimePicker.*）

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Double.TimePicker.TriggerButton.Width` | `34` | 触发按钮宽度 |
| `Av.Double.TimePicker.Panel.Width` | `240` | 面板默认宽度（MD 尺寸） |
| `Av.Double.TimePicker.Panel.Height` | `280` | 面板默认高度（MD 尺寸） |
| `Av.Double.TimePicker.Panel.Column.Width` | `60` | 每列宽度 |
| `Av.Double.TimePicker.Panel.Item.Height` | `32` | 每项高度 |
| `Av.Double.TimePicker.Panel.Item.Spacing` | `4` | 项间距 |

### 5.3 动画令牌（Av.Duration.TimePicker.*）

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Duration.TimePicker.Panel.Open` | `100ms` | 面板打开动画时长 |
| `Av.Duration.TimePicker.Panel.Close` | `100ms` | 面板关闭动画时长 |
| `Av.Duration.TimePicker.Item.Scroll` | `150ms` | 滚动吸附动画时长 |

### 5.4 圆角令牌（Av.Corner.TimePicker.*）

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Corner.TimePicker.Panel` | `8` | 面板圆角 |
| `Av.Corner.TimePicker.Item` | `4` | 时间项圆角 |

---

## 6. 模板结构

`AvTimePicker` 的 ControlTemplate 包含以下命名部件：

### 6.1 PART 常量定义

```csharp
public static class TimePickerPart
{
    public const string RootGrid = "PART_RootGrid";
    public const string TextBox = "PART_TextBox";
    public const string TriggerButton = "PART_TriggerButton";
    public const string Popup = "PART_Popup";
    public const string TimePanel = "PART_TimePanel";
    public const string ClearButton = "PART_ClearButton";
    public const string Shortcuts = "PART_Shortcuts";
}
```

### 6.2 模板结构图

```xml
<ControlTemplate x:Key="AvTimePickerTemplate" TargetType="AvTimePicker">
  <Border x:Name="PART_RootGrid"
          Background="{DynamicResource Av.Brush.TimePicker.Background}"
          BorderBrush="{DynamicResource Av.Brush.TimePicker.Border}"
          BorderThickness="{TemplateBinding BorderThickness}"
          CornerRadius="{TemplateBinding CornerRadius}">
    <Grid>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width="*" />
        <ColumnDefinition Width="Auto" />
      </Grid.ColumnDefinitions>

      <!-- 内部 AvTextBox（只读） -->
      <local:AvTextBox x:Name="PART_TextBox"
                       Grid.Column="0"
                       IsReadOnly="True"
                       Text="{TemplateBinding DisplayText, Mode=TwoWay}"
                       Placeholder="{TemplateBinding Placeholder}"
                       Size="{TemplateBinding Size}"
                       Variant="{TemplateBinding Variant}" />

      <!-- 触发按钮 -->
      <Button x:Name="PART_TriggerButton"
              Grid.Column="1"
              Width="{DynamicResource Av.Double.TimePicker.TriggerButton.Width}">
        <PathIcon Data="{StaticResource Av.Icon.Clock}" />
      </Button>
    </Grid>

    <!-- 弹出层 -->
    <Popup x:Name="PART_Popup"
           IsOpen="{TemplateBinding IsDropDownOpen, Mode=TwoWay}"
           Placement="BottomEdgeAlignedLeft"
           PlacementTarget="{Binding #PART_RootGrid}">
      <Border x:Name="PART_TimePanel"
              Background="{DynamicResource Av.Brush.TimePicker.Panel.Background}"
              BorderBrush="{DynamicResource Av.Brush.TimePicker.Panel.Border}"
              CornerRadius="{DynamicResource Av.Corner.TimePicker.Panel}">
        <!-- 三列滚动选择器：时/分/秒 -->
        <Grid>
          <Grid.ColumnDefinitions>
            <ColumnDefinition Width="{DynamicResource Av.Double.TimePicker.Panel.Column.Width}" />
            <ColumnDefinition Width="{DynamicResource Av.Double.TimePicker.Panel.Column.Width}" />
            <ColumnDefinition Width="{DynamicResource Av.Double.TimePicker.Panel.Column.Width}" />
            <!-- Use12Hours=true 时第四列 -->
          </Grid.ColumnDefinitions>

          <!-- 小时列 -->
          <ScrollViewer x:Name="PART_HourScroller" Grid.Column="0">
            <ItemsControl ItemsSource="{TemplateBinding HourItems}" />
          </ScrollViewer>

          <!-- 分钟列 -->
          <ScrollViewer x:Name="PART_MinuteScroller" Grid.Column="1">
            <ItemsControl ItemsSource="{TemplateBinding MinuteItems}" />
          </ScrollViewer>

          <!-- 秒列 -->
          <ScrollViewer x:Name="PART_SecondScroller" Grid.Column="2">
            <ItemsControl ItemsSource="{TemplateBinding SecondItems}" />
          </ScrollViewer>
        </Grid>
      </Border>
    </Popup>
  </Border>
</ControlTemplate>
```

---

## 7. 伪类映射

`AvTimePicker` 支持以下伪类：

| 伪类名 | 触发条件 |
|--------|----------|
| `:pointerover` | 鼠标悬停在输入框上 |
| `:focus` | 输入框获得焦点 |
| `:disabled` | `IsEnabled=false` |
| `:has-value` | `SelectedTime != null` |
| `:has-error` | `HasError=true` |
| `:drop-down-open` | `IsDropDownOpen=true` |
| `:size-xs` / `:size-sm` / `:size-md` / `:size-lg` | Size 属性映射 |
| `:variant-outline` / `:variant-filled` / `:variant-underline` | Variant 属性映射 |
| `:use-12-hours` | `Use12Hours=true` |
| `:show-seconds` | Format 包含 `ss` |

```csharp
protected override void UpdatePseudoClasses()
{
    PseudoClasses.Set(":pointerover", _isPointerOver);
    PseudoClasses.Set(":focus", _isFocused);
    PseudoClasses.Set(":disabled", !IsEnabled);
    PseudoClasses.Set(":has-value", SelectedTime != null);
    PseudoClasses.Set(":has-error", HasError);
    PseudoClasses.Set(":drop-down-open", IsDropDownOpen);
    PseudoClasses.Set(":use-12-hours", Use12Hours);
    PseudoClasses.Set(":show-seconds", Format.Contains("ss"));
}
```

---

## 8. 键盘交互

`AvTimePicker` 支持以下键盘操作：

### 8.1 输入框焦点状态

| 按键 | 行为 |
|------|------|
| `Enter` / `Space` | 打开弹出层 |
| `Esc` | 关闭弹出层 |
| `Tab` | 聚焦下一个控件 |
| `Shift+Tab` | 聚焦上一个控件 |

### 8.2 面板焦点状态

| 按键 | 行为 |
|------|------|
| `↑` | 上一项（时/分/秒，根据当前焦点列） |
| `↓` | 下一项 |
| `←` | 切换到前一列（秒→分→时） |
| `→` | 切换到后一列（时→分→秒） |
| `Enter` | 确认选择并关闭弹出层 |
| `Esc` | 取消选择并关闭弹出层 |
| `Home` | 跳到第一项 |
| `End` | 跳到最后一项 |

---

## 9. 焦点链

`AvTimePicker` 的焦点链：

1. `AvTimePicker` 本身（TabStop=true）
2. 点击后打开弹出层，焦点自动移至 `PART_TimePanel`
3. 面板内焦点可在三列之间通过 `←→` 切换
4. 按 `Esc` 或点击外部关闭弹出层，焦点返回 `AvTimePicker`

---

## 10. 主题 token

`AvTimePicker` 通过 `TimePickerRule` 接入主题系统：

```csharp
public class TimePickerRule : ISemanticRule
{
    public int Priority => 150; // 在 TextBoxRule 之后

    public void Apply(SemanticMapper mapper, PaletteMode mode)
    {
        var palette = mapper.Palette;

        // 输入框画刷
        mapper.Map("Av.Brush.TimePicker.Background", palette.Background);
        mapper.Map("Av.Brush.TimePicker.Border", palette.BorderColor);
        mapper.Map("Av.Brush.TimePicker.Foreground", palette.TextColor);
        // ... 其他画刷映射
    }
}
```

---

## 11. Size / Variant

`AvTimePicker` 复用 `AvTextBox` 的尺寸和样式定义：

| Size | 高度 | 字号 | 内边距 |
|------|------|------|--------|
| XS | 24 | 12 | 4 8 |
| SM | 28 | 13 | 6 10 |
| MD | 32 | 14 | 8 12 |
| LG | 40 | 16 | 10 16 |

| Variant | 描述 |
|---------|------|
| Outline | 边框样式（默认） |
| Filled | 填充背景，无边框 |
| Underline | 仅底部边框 |

---

## 12. IsClearable / Shortcuts

### 12.1 IsClearable

当 `IsClearable=true` 时：
- 输入框右侧显示清空按钮（`×`）
- 点击清空按钮 → `SelectedTime=null` → 触发 `SelectedTimeChanged`
- 清空按钮在 `SelectedTime=null` 时隐藏

### 12.2 Shortcuts

```xml
<AvTimePicker Shortcuts="Now, NextHour, Morning9">
  <!-- 底部显示三个快捷按钮 -->
</AvTimePicker>
```

---

## 13. AvTimePanel 面板控件

`AvTimePanel` 是 `AvTimePicker` 的核心子控件，提供三列滚动选择器。

### 13.1 结构

```
┌─────────────────────────────────────────────────────┐
│  时     │  分     │  秒     │  AM/PM  │            ← 列标题
├─────────────────────────────────────────────────────┤
│  00     │  00     │  00     │   AM    │            ← 滚动区域
│  01     │  05     │  05     │   PM    │
│ [02]    │ [15]    │ [30]    │         │            ← 选中项高亮
│  ...    │  ...    │  ...    │         │
│  23     │  55     │  55     │         │
└─────────────────────────────────────────────────────┘
```

### 13.2 行为

- **滚动吸附**：滚动结束后自动吸附到最近的有效项
- **居中高亮**：选中项始终居中显示
- **无限滚动**：可选，v1.0 不支持

---

## 14. 国际化

`AvTimePicker` 支持以下本地化字符串：

| Key | zh-CN | en-US |
|-----|-------|-------|
| `TimePicker.Hour` | 时 | Hour |
| `TimePicker.Minute` | 分 | Minute |
| `TimePicker.Second` | 秒 | Second |
| `TimePicker.AM` | 上午 | AM |
| `TimePicker.PM` | 下午 | PM |
| `TimePicker.Now` | 现在 | Now |
| `TimePicker.NextHour` | 整点 | Next Hour |

---

## 15. 无障碍（Accessibility）

- **键盘可达**：所有操作可通过键盘完成
- **焦点指示**：清晰的焦点环
- **高对比度**：支持 Windows 高对比度模式
- **屏幕阅读器**：支持 UIA / AutomationProperties

---

## 16. 与 FormItem 集成契约

`AvTimePicker` 与 `AvFormItem` 集成：

```xml
<AvFormItem Label="会议时间" Required="True">
  <AvTimePicker SelectedTime="{Binding MeetingTime, Mode=TwoWay}"
                Use12Hours="True" />
</AvFormItem>
```

- `Required` 校验失败时，`HasError=true`
- 错误信息通过 `ErrorMessage` 显示

---

## 17. 与 AvDatePicker 集成

`AvTimePicker` 可与 `AvDatePicker` 组合使用：

```xml
<StackPanel Orientation="Horizontal" Spacing="8">
  <AvDatePicker SelectedDate="{Binding MeetingDate, Mode=TwoWay}" />
  <AvTimePicker SelectedTime="{Binding MeetingTime, Mode=TwoWay}" />
</StackPanel>
```

或使用 `AvDateTimePicker`（C3）一次性选择日期+时间。

---

## 18. 单元测试矩阵

| 测试场景 | 测试方法 |
|----------|----------|
| 属性默认值 | `SelectedTime_defaultIsNull` |
| 双向绑定 | `SelectedTime_twoWayBinding` |
| 格式化 | `Format_HHmm_displaysCorrectly` |
| 12 小时制 | `Use12Hours_showsAmPmColumn` |
| 步长对齐 | `MinuteStep_15_alignsToNearest` |
| 范围限制 | `MinTimeMaxTime_clampsValue` |
| 禁用时间 | `DisabledTimes_disablesItems` |
| 事件触发 | `TimeSelected_firesOnUserClick` |
| 键盘操作 | `Keyboard_navigation_works` |
| 快捷选择 | `Shortcut_Now_setsCurrentTime` |

---

## 19. Demo 11 区规划

1. **基础用法**：默认设置，选择时间
2. **格式化**：`HH:mm` / `HH:mm:ss` / `hh:mm tt`
3. **12/24 小时制**：切换 Use12Hours
4. **步长设置**：MinuteStep=15, SecondStep=10
5. **范围限制**：MinTime="09:00" MaxTime="18:00"
6. **禁用时间**：DisabledTimes 集合
7. **尺寸变体**：XS/SM/MD/LG
8. **样式变体**：Outline/Filled/Underline
9. **状态**：禁用/只读/错误
10. **快捷选择**：Now/NextHour/Morning9
11. **FormItem 集成**：校验联动

---

## 20. 迁移指南

### 从 Avalonia CalendarDatePicker 迁移

```xml
<!-- 旧代码 -->
<CalendarDatePicker SelectedDate="{Binding Date}" />

<!-- 新代码 -->
<AvTimePicker SelectedTime="{Binding Time}" />
```

主要差异：
- `SelectedDate` → `SelectedTime`（`DateTime?` → `TimeSpan?`）
- 新增 `MinuteStep` / `SecondStep` / `Use12Hours`
- 新增 `Shortcuts` 快捷功能

---

## 21. 常见问题

### Q: 如何设置默认时间？

```xml
<AvTimePicker SelectedTime="09:00" />
```

### Q: 如何限制工作时间选择？

```xml
<AvTimePicker MinTime="09:00" MaxTime="18:00"
              MinuteStep="30" />
```

### Q: 如何隐藏秒列？

设置 `Format="HH:mm"`（默认），秒列自动隐藏。

---

## 22. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.0 | 2026-07-19 | 初始版本，支持基础时间选择、12/24 小时制、步长、范围限制、快捷选择 |

---

## 附录：与 DatePicker 对比

| 特性 | AvDatePicker | AvTimePicker |
|------|--------------|--------------|
| 值类型 | `DateTime?` | `TimeSpan?` |
| 默认格式 | `yyyy-MM-dd` | `HH:mm` |
| 面板类型 | 日历网格 | 三列滚动选择器 |
| 多视图 | Date/Week/Month/Year | 无 |
| 步长 | 无 | MinuteStep/SecondStep |
| 12/24 制 | 无 | Use12Hours |
| 快捷 | 今天/昨天/本周/... | 现在/整点/上午9点/... |