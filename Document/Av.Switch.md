# Av.Switch 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-07-06
> **状态**: 规划中（Task B4.1 - 文档先行）
> **相关任务**: `组件开发后续计划.md` § Phase B · 组件 B4 · Task B4.1 ~ B4.2
> **参考蓝本**: [Av.CheckBox.md](./Av.CheckBox.md) / [Av.RadioButton.md](./Av.RadioButton.md) / [Av.TextBox.md](./Av.TextBox.md)

---

## 1. 概述

`Av.Switch` 程序集提供单一控件：

- **`AvSwitch`**：开关控件，继承自 Avalonia 的 `ToggleButton`（`ThreeState` 默认关闭，`IsChecked` 为 `bool?` 三态），命名空间 `Av.Switch.Controls`。

组件提供 3 种尺寸（SM / MD / LG）、开 / 关 / 加载中 / 错误四种主要视觉状态、`OnLabel` / `OffLabel` 短文本与 `CheckedContent` / `UncheckedContent` 富内容双层覆盖、滑块（Thumb）水平偏移动画 + 轨道色过渡、加载中态 Spinner 旋转 + 交互锁定、hover / pressed / disabled / focus 视觉态、错误态边框与提示。组件与 `AvFormItem` 集成，支持表单校验错误态传导；所有样式均通过 `DynamicResource` 引用，支持主题动态切换。

> **与 AvCheckBox 的关键差异**（详见 §18.5）：
> 1. 视觉为**滑块（Track + Thumb）** 而非勾选框（Box + Check），无 SVG 勾图 / 半选横线
> 2. 动画以 **`TranslateX` 滑块位移 + `Color` 轨道过渡** 为主轴（`CubicEaseInOut 200ms`），非 Scale
> 3. 多了 `IsLoading`（Spinner + 交互锁定）、`OnLabel` / `OffLabel`（轨道内嵌短文本）、`HasError`（错误态边框 + 提示）
> 4. 错误态**有专属画刷链**（`Border.Error` + `Foreground.Error`）与 CheckBox 仅 1 键不同
> 5. 加载中态下 `IsEnabled` 视为 false（不可点击），但 `IsEnabled` 属性本身不变 —— 由 `IsLoading` 单独控制

> **与 Av.ToggleButton 基类差异**（详见 §18.5）：
> AvSwitch 不重写 `OnChecked` / `OnUnchecked` 虚方法实现自定义逻辑（已弃用，统一走 `IsCheckedChanged` 事件）；不暴露基类 `Command` / `CommandParameter`（仅暴露 `ToggleCommand` 替代）；不订阅 `PointerPressed` 双击合并 —— 滑块交互以单击为唯一触发。

---

## 2. AvSwitch 属性列表

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `IsChecked` | `bool?` | `false` | 三态开关：`true` 开 / `false` 关 / `null` 中间态（半开）。**实际类型为 `bool?`**，继承自 `ToggleButton`，支持双向绑定 |
| `Size` | `SwitchSize` | `MD` | 尺寸变体：`SM`（24×14）/ `MD`（36×20）/ `LG`（48×28） |
| `CheckedContent` | `object?` | `null` | 开态内容槽（Thumb 内或 Track 末端，可放图标 / 文字 / 任意控件），优先级高于 `OnLabel` |
| `UncheckedContent` | `object?` | `null` | 关态内容槽，同上 |
| `OnLabel` | `string?` | `null` | 开态短文本（显示在 Track 末端，紧贴 Thumb 对侧）；与 `CheckedContent` 同时设置时，`CheckedContent` 优先 |
| `OffLabel` | `string?` | `null` | 关态短文本，同上 |
| `IsLoading` | `bool` | `false` | 是否处于加载中态；`true` 时锁定交互、显示 Spinner、Thumb 透明度 0.5 |
| `LoadingState` | `SwitchLoadingState` | `None` | 加载细分状态：`None` / `Loading`（Spinner）/ `Success`（对勾 + 主色）/ `Error`（叉号 + 错误色）。`IsLoading=true` 时强制覆盖为 `Loading`；`IsLoading=false` 时由业务手动设置 |
| `HasError` | `bool` | `false` | 是否处于错误态，触发 `:error` 伪类，供 FormItem 联动 |
| `ErrorMessage` | `string?` | `null` | 错误提示信息（不在自身内展示，由外层 FormItem / Tooltip 消费） |
| `Label` | `string?` | `null` | 开关右侧文字标签（等价于 `Content`，为语义清晰单独暴露） |
| `Content` | `object?` (继承) | `null` | 开关右侧内容槽，可放置任意控件；若 `Label` 与 `Content` 同时存在，以 `Content` 为准 |
| `LabelPlacement` | `SwitchLabelPlacement` | `Right` | 标签位置：`Left` / `Right` |
| `LabelSpacing` | `double` | `-1` | 开关与标签之间的间距；`-1` 表示使用尺寸令牌默认值 |
| `ToggleCommand` | `ICommand?` | `null` | 切换时执行的命令；与 `IsChecked` 双绑可二选一（绑定 IsChecked 时命令不重复触发） |
| `ToggleCommandParameter` | `object?` | `null` | 命令参数，切换时一并传入 |
| `IsEnabled` | `bool` (继承) | `true` | 是否可交互；`false` 触发 `:disabled` 伪类，禁用点击 / 键盘 |
| `IsTabStop` | `bool` (继承) | `true` | 是否可被 Tab 聚焦 |
| `Foreground` | `IBrush?` (继承) | `Av.Brush.Switch.Foreground` | 标签 / 文本颜色 |
| `Background` | `IBrush?` (继承) | `Av.Brush.Switch.Track.Off` | 轨道背景色（默认 Off 态，模板内还区分 On / Off / Hover） |
| `BorderBrush` | `IBrush?` (继承) | `Av.Brush.Switch.Border` | 轨道边框色 |

### 只读派生属性（DirectProperty）

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `IsOn` | `bool` | `IsChecked == true` 的便捷布尔；半选态返回 `false` |
| `HasFocus` | `bool` | 是否拥有键盘焦点 |
| `EffectiveIsEnabled` | `bool` | `IsEnabled && !IsLoading`，外部用于判断"此刻是否真可点击" |

---

## 3. 公共属性详解

### 3.1 `IsChecked`（三态开关值）

继承自 `ToggleButton`，实际类型为 `bool?`。本组件默认 `IsThreeState=false`，即用户点击循环 `false → true → false`；半选态 `null` 仅由外部通过数据绑定 / 代码设置（如"部分选项已选"），用户无法点击直接进入。

- **绑定方向**：双向
- **触发事件**：`Checked` / `Unchecked` / `Indeterminate`（由基类按新值分别触发）；任意变化统一触发 `IsCheckedChanged`（Direct，含 OldValue / NewValue）
- **与 `IsLoading` 协同**：`IsLoading=true` 时用户点击不会改变 `IsChecked`，但外部数据绑定仍然有效（异步完成回调可置为 true / false）

```xml
<avsw:AvSwitch Label="启用通知" IsChecked="{Binding NotificationsEnabled, Mode=TwoWay}" />
```

### 3.2 `Size`（尺寸变体）

枚举类型，默认 `MD`。三档尺寸对应不同 Track 宽×高 + Thumb 直径 + 字号 + 间距（详见 §11 视觉规格）。改变 `Size` 会同步更新：

- `PART_Track` 的 `Width` / `Height`（通过尺寸令牌）
- `PART_Thumb` 的 `Width` / `Height`
- 字号 / 标签间距等所有尺寸相关属性
- 触发 `:size-sm` / `:size-md` / `:size-lg` 伪类

### 3.3 `CheckedContent` / `UncheckedContent`（开 / 关内容槽）

`object?` 类型，可放置任意 Avalonia 控件。当 `CheckedContent` 非空时，模板将 `CheckedContent` 渲染在 **Thumb 内**（Thumb 中央）；为空但 `OnLabel` 非空时，渲染 `OnLabel` 文本（位于 Track 末端，Thumb 移动后露出的位置）。

**优先级**：`CheckedContent` > `OnLabel` > 无；`UncheckedContent` > `OffLabel` > 无。

> **Why**：富内容场景（如"✓"图标、状态徽标）通过 `CheckedContent` 注入；普通文字通过 `OnLabel` / `OffLabel` 快捷通道；两者并存由优先级裁决，避免调用方困惑。

### 3.4 `OnLabel` / `OffLabel`（开 / 关短文本）

`string?` 快捷通道。显示位置：**Track 末端**，紧贴 Thumb 对侧。`OnLabel` 仅在 `IsChecked=true` 时显示，`OffLabel` 仅在 `IsChecked=false` 时显示。半选态（`IsChecked=null`）两者均隐藏。

```xml
<avsw:AvSwitch OnLabel="ON" OffLabel="OFF" Size="MD" />
```

### 3.5 `IsLoading` / `LoadingState`（加载中态）

`IsLoading=true` 时：

1. `EffectiveIsEnabled` 强制为 `false`，屏蔽点击 / 键盘交互
2. Thumb 透明度降至 `0.5`（通过 `Av.Double.Switch.Thumb.DisabledOpacity` 令牌）
3. 显示 Spinner（旋转环），颜色取 `Av.Brush.Switch.LoadingRing`
4. 轨道背景保持 Off 态（不显示对勾）

`LoadingState` 提供更细分的视觉：业务完成异步操作后可置为 `Success`（显示 ✓ + 主色）或 `Error`（显示 ✕ + 错误色），配合 `HasError` 联动。`IsLoading=true` 时 `LoadingState` 被强制覆盖为 `Loading`（不接受外部值），`IsLoading=false` 时由外部控制。

### 3.6 `HasError` / `ErrorMessage`（错误态）

与 CheckBox 一致：`HasError=true` 触发 `:error` 伪类，模板将 Track 边框 / 前景切换到 `Border.Error` / `Foreground.Error` 派生色；`ErrorMessage` 不在自身内展示，由外层 FormItem / Tooltip 消费。详见 §12 键盘交互 与 §16 FormItem 集成。

### 3.7 `Label` / `Content` / `LabelPlacement` / `LabelSpacing`（标签）

与 CheckBox / RadioButton 完全一致的行为契约：

- `Label` 优先；若同时设置 `Content`，以 `Content` 为准
- `LabelPlacement` 决定标签在开关的左 / 右侧
- `LabelSpacing=-1` 时使用尺寸令牌默认值

详见 §7.2 SwitchLabelPlacement 枚举 与 §8.1 尺寸令牌（间距令牌）。

### 3.8 `ToggleCommand` / `ToggleCommandParameter`（命令绑定）

`ICommand?`，切换时执行。**与 `IsChecked` 双绑的互斥规则**：

- 仅设置 `ToggleCommand`（无 `IsChecked` 绑定）：点击 → 执行命令 → 业务自行更新 `IsChecked`
- 仅设置 `IsChecked` 绑定（无 `ToggleCommand`）：点击 → 直接切换 `IsChecked` → 触发 `IsCheckedChanged`
- 两者并存：点击 → 先切换 `IsChecked`（触发事件 / 更新数据源），**不重复**执行命令（避免循环）

> **与基类 ToggleButton.Command 的差异**：基类 `Command` 在每次 `IsChecked` 变化时执行（含数据绑定触发的变化），容易产生循环；`ToggleCommand` **仅在用户主动点击时执行**，是更安全的"用户意图"通道。

### 3.9 `IsEnabled`（继承）

`false` 时整体不透明度 `0.45`，禁用点击 / 键盘 / 焦点，与 `IsLoading` 是 OR 关系（任一为 true 即不可交互）。

---

## 4. 派生属性详解

### 4.1 `IsOn`

```csharp
public bool IsOn => IsChecked == true;
```

半选态（`IsChecked=null`）返回 `false`。供业务逻辑判断"开关是否真正处于开态"，避免每次写 `IsChecked == true`。

### 4.2 `EffectiveIsEnabled`

```csharp
public bool EffectiveIsEnabled => IsEnabled && !IsLoading;
```

外部判断"此刻是否真可点击"。XAML 模板中 `IsEnabled` 伪类仅反映 `IsEnabled` 属性，**不**反映 `IsLoading`；加载中态的"不可点击"由模板内的 `:state-loading` 伪类独立处理。

> **Why**：`IsEnabled` 是 Avalonia 内置属性，会自动触发 `:disabled` 伪类并屏蔽交互。若让 `IsLoading=true` 时修改 `IsEnabled`，外部数据绑定会冲突；故拆分为两个独立属性 + 模板内两个伪类协同。

### 4.3 `HasFocus`

继承自 `ToggleButton` 标准实现。模板内 `:focus` 伪类触发 `PART_FocusRing` 显示。

---

## 5. 路由事件表

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `Checked` | Bubble | `RoutedEventArgs` | `IsChecked` 变更为 `true` 时触发（继承自 `ToggleButton`） |
| `Unchecked` | Bubble | `RoutedEventArgs` | `IsChecked` 变更为 `false` 时触发 |
| `Indeterminate` | Bubble | `RoutedEventArgs` | `IsChecked` 变更为 `null` 时触发（半选态） |
| `IsCheckedChanged` | Direct | `SwitchIsCheckedChangedEventArgs` | 任意态变更后触发，附带 OldValue / NewValue / Source（**推荐替代 OnChecked / OnUnchecked**） |
| `IsLoadingChanged` | Direct | `SwitchLoadingChangedEventArgs` | `IsLoading` 变化时触发，附带 OldValue / NewValue / OldState / NewState |
| `Click` | Bubble | `RoutedEventArgs` | 用户点击后触发（Space / Enter 键激活也触发，继承自 `Button`） |
| `Toggle` | Bubble | `RoutedEventArgs` | 切换动作发生（含用户点击、键盘），**不**含 `IsLoading=true` 时的被屏蔽点击 |

### SwitchIsCheckedChangedEventArgs 数据

| 字段 | 类型 | 说明 |
|------|------|------|
| `OldValue` | `bool?` | 旧的三态值 |
| `NewValue` | `bool?` | 新的三态值 |
| `Source` | `AvSwitch` | 触发源控件（方便事件转发场景） |
| `IsUserInitiated` | `bool` | 是否为用户主动操作（点击 / 键盘），`false` 表示数据绑定或代码触发 |

### SwitchLoadingChangedEventArgs 数据

| 字段 | 类型 | 说明 |
|------|------|------|
| `OldValue` | `bool` | 旧的 `IsLoading` |
| `NewValue` | `bool` | 新的 `IsLoading` |
| `OldState` | `SwitchLoadingState` | 旧的 `LoadingState` |
| `NewState` | `SwitchLoadingState` | 新的 `LoadingState` |

---

## 6. 事件详解

### 6.1 监听状态变化（推荐方式）

```csharp
// ViewModel
private void OnSwitchChanged(object? sender, SwitchIsCheckedChangedEventArgs e)
{
    if (e.IsUserInitiated)
    {
        // 用户主动切换：执行业务
        _service.UpdateNotification(e.NewValue == true);
    }
    // 数据绑定触发的变化不重复执行业务
}
```

```xml
<avsw:AvSwitch IsCheckedChanged="OnSwitchChanged" IsChecked="{Binding Enabled}" />
```

### 6.2 加载中态联动

```csharp
// ViewModel
[RelayCommand]
private async Task SaveAsync()
{
    IsLoading = true;
    try
    {
        await _service.SaveAsync();
        IsLoading = false;
        LoadingState = SwitchLoadingState.Success;
    }
    catch
    {
        IsLoading = false;
        LoadingState = SwitchLoadingState.Error;
        HasError = true;
    }
}
```

### 6.3 已弃用：OnChecked / OnUnchecked

`ToggleButton` 基类提供 `OnChecked` / `OnUnchecked` / `OnIndeterminate` 虚方法供子类重写，**本组件明确不重写**，并推荐用户改用 `IsCheckedChanged` 事件：

- 事件订阅 / 解绑更灵活，支持 XAML 与代码双声明
- 避免继承链深时的虚方法重写耦合
- 统一携带 OldValue / NewValue / Source / IsUserInitiated 元数据

详见 §17 已知限制。

---

## 7. 枚举类型

### 7.1 SwitchSize — 尺寸

| 值 | Track 宽×高 | Thumb 直径 | 字号 | 标签间距 | 说明 |
|----|------------|-----------|------|----------|------|
| `SM` | 24 × 14 | 12 | 12 | 6 | 密集场景（工具栏、单元格、设置项列表） |
| `MD` | 36 × 20 | 16 | 14 | 8 | **默认尺寸**，常规表单、卡片 |
| `LG` | 48 × 28 | 22 | 15 | 10 | 醒目场景（设置页主开关、引导页） |

> **Note**：Thumb 直径 = `TrackHeight - 2`（上下各 1px 间隙）。Thumb 位移 = `TrackWidth - ThumbDiameter`，SM=12 / MD=20 / LG=26。

### 7.2 SwitchLabelPlacement — 标签位置

| 值 | 说明 |
|----|------|
| `Right` | 标签在开关右侧（默认，中文 / 英文左对齐场景） |
| `Left` | 标签在开关左侧（右对齐表单、设置项列表左对齐） |

### 7.3 SwitchLoadingState — 加载细分状态

| 值 | 说明 |
|----|------|
| `None` | 非加载态（默认） |
| `Loading` | 加载中：Spinner 旋转环 + Thumb 透明度 0.5 |
| `Success` | 加载成功：✓ 图标 + 主色背景，停留 ~1.2s 后自动恢复 Off 态 |
| `Error` | 加载失败：✕ 图标 + 错误色背景，停留 ~1.2s 后自动恢复 Off 态；可同时设 `HasError=true` |

> **与 IsLoading 的关系**：`IsLoading=true` 强制 `LoadingState=Loading`；`IsLoading=false` 时 `LoadingState` 保留外部设置。`Success` / `Error` 短暂停留由控件内部计时器驱动，外部可通过设置 `LoadingState=None` 立即清除。

---

## 8. 主题资源（资源令牌）

以下为组件使用的全部资源令牌，均可在主题资源字典中覆盖。

### 8.1 尺寸令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Double.Switch.Track.SM.Width` | `24` | SM 尺寸 Track 宽 |
| `Av.Double.Switch.Track.SM.Height` | `14` | SM 尺寸 Track 高 |
| `Av.Double.Switch.Track.MD.Width` | `36` | MD 尺寸 Track 宽 |
| `Av.Double.Switch.Track.MD.Height` | `20` | MD 尺寸 Track 高 |
| `Av.Double.Switch.Track.LG.Width` | `48` | LG 尺寸 Track 宽 |
| `Av.Double.Switch.Track.LG.Height` | `28` | LG 尺寸 Track 高 |
| `Av.Double.Switch.Thumb.SM.Size` | `12` | SM 尺寸 Thumb 直径 |
| `Av.Double.Switch.Thumb.MD.Size` | `16` | MD 尺寸 Thumb 直径 |
| `Av.Double.Switch.Thumb.LG.Size` | `22` | LG 尺寸 Thumb 直径 |
| `Av.Double.SwitchFontSize.SM` | `12` | SM 尺寸标签字号 |
| `Av.Double.SwitchFontSize.MD` | `14` | MD 尺寸标签字号 |
| `Av.Double.SwitchFontSize.LG` | `15` | LG 尺寸标签字号 |
| `Av.Double.SwitchLabelGap.SM` | `6` | SM 尺寸开关与标签间距 |
| `Av.Double.SwitchLabelGap.MD` | `8` | MD 尺寸开关与标签间距 |
| `Av.Double.SwitchLabelGap.LG` | `10` | LG 尺寸开关与标签间距 |

### 8.2 外观令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Corner.Switch.Track` | `9999` | Track 圆角（默认胶囊形） |
| `Av.Corner.Switch.Thumb` | `9999` | Thumb 圆角（默认正圆） |
| `Av.Thickness.Switch.Border` | `1` | Track 边框粗细（Off 态可见，On 态隐藏） |
| `Av.Thickness.Switch.Border.Focus` | `2` | Focus 环粗细 |
| `Av.Thickness.Switch.Border.Error` | `1.5` | 错误态边框粗细 |
| `Av.Double.Switch.LoadingRing.Stroke` | `2` | Loading 旋转环笔画粗细 |
| `Av.Double.Switch.LoadingRing.Radius` | `8` | Loading 旋转环半径 |
| `Av.Double.Switch.Thumb.DisabledOpacity` | `0.5` | 加载中态 Thumb 不透明度 |
| `Av.Duration.Switch.StatusFlash` | `0:0:1.200` (1200ms) | Success / Error 图标停留时长 |

### 8.3 不透明度令牌

> 禁用态不设整体不透明度：由 `Track.Disabled` / `Border.Disabled` / `Thumb.Disabled` / `Foreground.Disabled`
> 实色画刷表达（取值口径见 `DisabledTone`）。仅加载态仍保留 `Av.Double.Switch.Thumb.DisabledOpacity`。

### 8.4 动画时长令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Duration.Switch.Slide` | `0:0:0.200` (200ms) | Thumb 水平位移时长 |
| `Av.Duration.Switch.Color` | `0:0:0.180` (180ms) | Track 背景 / 边框色过渡时长 |
| `Av.Duration.Switch.Hover` | `0:0:0.100` (100ms) | 悬停色过渡时长 |
| `Av.Duration.Switch.Press` | `0:0:0.060` (60ms) | 按下缩放时长 |
| `Av.Duration.Switch.LoadingSpin` | `0:0:1.000` (1000ms) | Loading 旋转环一圈时长 |
| `Av.Easing.Switch.Slide` | `CubicEaseInOut` | Thumb 位移缓动函数 |

### 8.5 主题画刷令牌

以下画刷通过 `DynamicResource` 引用，由主题系统（ThemeManager + SwitchRule）注入：

| 资源 Key | 用途 |
|----------|------|
| `Av.Brush.Switch.Track.Off` | Off 态 Track 背景色（默认浅灰） |
| `Av.Brush.Switch.Track.Off.Hover` | Off 态悬停 Track 背景色 |
| `Av.Brush.Switch.Track.On` | On 态 Track 背景色（**默认 palette:Primary:500 实心**） |
| `Av.Brush.Switch.Track.On.Hover` | On 态悬停 Track 背景色 |
| `Av.Brush.Switch.Track.Disabled` | 禁用态 Track 背景色 |
| `Av.Brush.Switch.Thumb` | Thumb 填充色（**默认 palette:Surface，白色圆形**） |
| `Av.Brush.Switch.Thumb.Hover` | Thumb 悬停态填充色 |
| `Av.Brush.Switch.Thumb.Pressed` | Thumb 按下态填充色 |
| `Av.Brush.Switch.Thumb.Disabled` | 禁用态 Thumb 填充色 |
| `Av.Brush.Switch.Border` | 默认 Track 边框色（Off 态可见，On 态隐藏） |
| `Av.Brush.Switch.Border.Hover` | 悬停 Track 边框色 |
| `Av.Brush.Switch.Border.Disabled` | 禁用 Track 边框色 |
| `Av.Brush.Switch.Border.Error` | 错误态 Track 边框色（**默认 palette:Error:500**） |
| `Av.Brush.Switch.LoadingRing` | Loading 旋转环颜色（**默认 palette:Primary:500**） |
| `Av.Brush.Switch.SuccessIcon` | 加载成功图标颜色（**默认 palette:Primary:500**） |
| `Av.Brush.Switch.ErrorIcon` | 加载失败图标颜色（**默认 palette:Error:500**） |
| `Av.Brush.Switch.Foreground` | 标签 / `OnLabel` / `OffLabel` 文本颜色 |
| `Av.Brush.Switch.Foreground.Disabled` | 禁用标签文本颜色 |
| `Av.Brush.Switch.Foreground.Error` | 错误态标签文本颜色 |
| `Av.Brush.Switch.Focus` | 焦点环颜色（**默认 palette:Primary:200 半透明**） |

> **与 AvCheckBox 画刷链的关键差异**：
> 1. CheckBox 用 `Background.Checked`（主色填充 Box）；Switch 用 **`Track.On`**（主色填充 Track）+ **`Thumb`**（白色 Surface）双层组合
> 2. Switch 多出 `LoadingRing` / `SuccessIcon` / `ErrorIcon` 三键（加载态专用）
> 3. Switch 错误态多出 `Foreground.Error` 键（CheckBox 也有但语义略不同 —— Switch 错误态会同时改变 Track 边框 + 标签色）

---

## 9. 模板结构

模板定义在 `Switch.Template.axaml`：

| 模板部分 | 控件类型 | 名称 | 说明 |
|----------|----------|------|------|
| 根容器 | `Grid` | `PART_Root` | 承载 Track 与 Label，`LabelPlacement` 决定列顺序 |
| Track 容器 | `Border` | `PART_Track` | 胶囊形背景 + 边框，承载 On / Off / Hover / Disabled / Error 色过渡动画 |
| Loading 旋转环 | `Arc` | `PART_LoadingRing` | `IsLoading=true` 时可见，360° 旋转 |
| Success / Error 图标 | `Path` | `PART_StatusIcon` | `LoadingState=Success / Error` 时可见 |
| OnLabel / OffLabel | `TextBlock` | `PART_OnLabel` / `PART_OffLabel` | 短文本，开 / 关态分别显示 |
| CheckedContent / UncheckedContent | `ContentPresenter` | `PART_CheckedContent` / `PART_UncheckedContent` | 富内容槽 |
| Thumb | `Ellipse` | `PART_Thumb` | 圆形滑块，承载 `TranslateX` 位移动画；含 ContentPresenter 子层用于展示 CheckedContent / UncheckedContent |
| Thumb 内图标 | `ContentPresenter` | `PART_ThumbContent` | Thumb 居中内容 |
| 焦点环 | `Border` | `PART_FocusRing` | `:focus` 伪类下显示，外环描边 |
| 标签容器 | `ContentPresenter` | `PART_Label` | 标签内容，绑定 `Label` 或 `Content` |

### 模板层级（简化）

```
Grid (PART_Root)
├── Border (PART_Track)
│   ├── Arc (PART_LoadingRing)         ← :state-loading 可见
│   ├── Path (PART_StatusIcon)         ← :state-success / :state-error 可见
│   ├── TextBlock (PART_OnLabel)       ← IsChecked=true 可见
│   ├── TextBlock (PART_OffLabel)      ← IsChecked=false 可见
│   ├── ContentPresenter (PART_UncheckedContent)
│   ├── Ellipse (PART_Thumb)           ← TranslateX 0 ↔ TrackWidth-ThumbSize
│   │   └── ContentPresenter (PART_ThumbContent)  ← CheckedContent 渲染
│   │   └── ContentPresenter (PART_CheckedContent)
│   └── Border (PART_FocusRing)        ← :focus 可见
└── ContentPresenter (PART_Label)
```

> **Why Ellipse 而非 Border**：Thumb 默认正圆，`Ellipse` 自动适应宽 = 高 = 直径；`Border` 需手动设 CornerRadius=9999 才能等效。

---

## 10. 伪类映射

| 伪类 | 说明 | 来源 |
|------|------|------|
| `:size-sm` / `:size-md` / `:size-lg` | 尺寸变体 | `Size` 属性 |
| `:label-left` / `:label-right` | 标签位置 | `LabelPlacement` 属性 |
| `:checked` | 已选中 | `IsChecked=true`（Avalonia 内置） |
| `:unchecked` | 未选中 | `IsChecked=false` |
| `:indeterminate` | 半选 | `IsChecked=null`（Avalonia 内置） |
| `:state-loading` | 加载中 | `IsLoading=true` |
| `:state-success` | 加载成功 | `LoadingState=Success` |
| `:state-error` | 加载失败 | `LoadingState=Error` |
| `:pointerover` | 悬停 | Avalonia 内置 |
| `:pressed` | 按下 | Avalonia 内置 |
| `:focus` / `:focus-within` | 聚焦 | Avalonia 内置 |
| `:disabled` | 禁用 | `IsEnabled=false`（Avalonia 内置） |
| `:error` | 错误态 | `HasError=true` |

### 伪类组合示例

- `:checked:hover`：选中态 + 悬停（Track 用 `On.Hover`）
- `:checked:error`：选中态 + 错误（Track 用 `On` 但边框用 `Border.Error`）
- `:state-loading:disabled`：加载中 + 禁用（实际罕见，两者都为 true 时取 `:disabled` 视觉）

---

## 11. 视觉规格

### 11.1 尺寸表

| 尺寸 | Track 宽×高 | Thumb 直径 | Thumb 位移 | 整体高度（含 Label） |
|------|------------|-----------|-----------|---------------------|
| `SM` | 24 × 14 | 12 | 0 → 12 | ~14 |
| `MD` | 36 × 20 | 16 | 0 → 20 | ~20 |
| `LG` | 48 × 28 | 22 | 0 → 26 | ~28 |

> **计算**：Thumb 直径 = `TrackHeight - 2`（上下各 1px 间隙）。Thumb 位移 = `TrackWidth - ThumbDiameter`，SM=12 / MD=20 / LG=26。

### 11.2 状态过渡

- **Off → On**：
  - Track 背景色 `Track.Off` → `Track.On`（180ms `CubicEaseInOut`）
  - Track 边框色 `Border` → 透明（On 态无边框，180ms）
  - Thumb 水平位移 0 → TrackWidth - ThumbDiameter（200ms `CubicEaseInOut`，**与 CheckBox 的 Scale 0→1 不同**）
  - OnLabel 从透明淡入（100ms 延迟至位移 50% 时开始）
  - OffLabel 淡出（100ms）
- **On → Off**：上述反向
- **Hover**：Track 背景色过渡到 `*.Hover`（100ms）
- **Pressed**：Thumb `Scale 0.94`（60ms 内），松开后回弹
- **Disabled**：Track / 边框 / 圆钮 / 标签前景全部换成实色禁用画刷（不叠整体透明度）
- **Error**：Track 边框色改为 `Border.Error`（180ms），标签色改为 `Foreground.Error`
- **Loading**：Thumb 透明度 `0.5`（瞬时），Spinner 旋转（1s 线性循环）

### 11.3 颜色规格（默认主题）

| 元素 | Off 态 | On 态 | Hover | Disabled | Error |
|------|--------|-------|-------|----------|-------|
| Track 背景 | `#E5E7EB` (Gray 200) | `palette:Primary:500` | Off/On × 0.92 | `#E5E7EB × 0.45` | Track 背景不变，边框变 `palette:Error:500` |
| Track 边框 | `#D1D5DB` (Gray 300) | 透明 | `#9CA3AF` | `#D1D5DB × 0.45` | `palette:Error:500` |
| Thumb 填充 | `#FFFFFF` | `#FFFFFF` | `#F9FAFB` | `#FFFFFF × 0.45` | `#FFFFFF` |
| Label 文字 | `palette:Foreground:Primary` | 同左 | 同左 | × 0.55 | `palette:Error:500` |

---

## 12. 键盘交互

| 按键 | 行为 |
|------|------|
| `Space` | 切换选中态（`IsLoading=true` 时无效） |
| `Enter` | 同 `Space`（若未被外层 Dialog / Form 拦截） |
| `→` | 循环 `false → true → null`（仅 `IsThreeState=true` 时有效，否则 `→` 仅 `false ↔ true`） |
| `←` | 循环 `true → false → null`（仅 `IsThreeState=true` 时有效，否则 `←` 仅 `true ↔ false`） |
| `Tab` | 移动焦点到下一个控件 |
| `Shift+Tab` | 移动焦点到上一个控件 |

> **与 AvCheckBox 差异**：CheckBox 的 `Space` 在 `IsThreeState=true` 时循环三态；Switch 默认 `IsThreeState=false`，`→` / `←` 方向键仅在 `IsThreeState=true` 时支持三态循环 —— 这是因为 Switch 的核心交互是"开 / 关"二态，方向键三态循环容易与 ToggleButton 的方向键行为冲突。

---

## 13. 无障碍（Accessibility）

- **AutomationProperties.Name**：默认取 `Label`（或 `Content` 文本）；空则由外层 `AvFormItem.Label` 提供
- **AutomationProperties.Role**：`Switch`（UIA / AT-SPI 标准角色）
- **AutomationProperties.ToggleState**：直接映射 `IsChecked`：`On` / `Off` / `Indeterminate`
- **键盘可达**：所有交互均可通过 Space / Tab 完成；`IsThreeState=true` 时支持方向键
- **错误状态**：`:error` 伪类同时改变 Track 边框 + Thumb 描边 + 标签色，**不仅依赖颜色**
- **加载状态**：`:state-loading` 触发后控件 `EffectiveIsEnabled=false`，屏幕阅读器播报"忙"（Busy）
- **对比度**：默认 Thumb vs Track 对比度 ≥ 3:1（WCAG AA Non-text Contrast）；Label vs 背景 ≥ 4.5:1
- **减弱动效**：`ThemeManager.MotionScale == 0` 时禁用 Thumb 位移与色过渡动画，On / Off 直接切换

---

## 14. 加载态详解

### 14.1 行为契约

`IsLoading=true` 时：

1. **交互锁定**：`EffectiveIsEnabled=false`，点击 / 键盘 / 命令均被屏蔽
2. **视觉锁定**：Thumb 透明度 `0.5`（通过 `Thumb.DisabledOpacity` 令牌控制）
3. **Spinner 显示**：`PART_LoadingRing` 旋转，颜色取 `Av.Brush.Switch.LoadingRing`，1s 一圈
4. **保留 IsChecked 视觉**：Track 背景保持 Off / On 态（不被覆盖），用户可感知"开关在某个态等待异步完成"
5. **业务异步完成后**：
   - 成功：置 `IsLoading=false` → `LoadingState=Success`（显示 ✓ + 主色）→ 1.2s 后自动转回 `None`（或由外部置 `None` 立即清除）
   - 失败：置 `IsLoading=false` → `LoadingState=Error`（显示 ✕ + 错误色）→ 1.2s 后自动转回 `None`；同时 `HasError=true`

### 14.2 Success / Error 自动清除计时

- 由控件内部 `DispatcherTimer` 驱动，默认 1200ms（`Av.Duration.Switch.StatusFlash`）
- 自动转回 `LoadingState=None` 但**不**自动修改 `IsChecked`，业务需自行决定是否回滚
- 外部在计时结束前设置 `LoadingState=None` 可立即清除
- 自动清除**不**清除 `HasError`，需业务自行 `HasError=false`

### 14.3 加载中态与 FormItem 集成

- `IsLoading=true` 期间，`AvFormItem` 应跳过对该控件的校验（防"未保存即提示错误"）
- `LoadingState=Error` 配合 `HasError=true` 时，FormItem 会将本次错误纳入 `ValidationErrors`

```csharp
// ViewModel
[RelayCommand]
private async Task ToggleAsync()
{
    HasError = false;
    IsLoading = true;
    try
    {
        await _api.SetEnabledAsync(!IsChecked);
        IsChecked = !IsChecked;  // 业务成功才更新
        IsLoading = false;
    }
    catch
    {
        IsLoading = false;
        LoadingState = SwitchLoadingState.Error;
        HasError = true;
        ErrorMessage = "保存失败，请重试";
    }
}
```

```xml
<avform:AvFormItem Label="推送通知" ValidationErrors="{Binding NotificationErrors}">
  <avsw:AvSwitch Label="启用推送"
                 IsChecked="{Binding NotificationsEnabled}"
                 IsLoading="{Binding IsToggling}"
                 LoadingState="{Binding ToggleState}"
                 HasError="{Binding HasToggleError}"
                 ErrorMessage="{Binding ToggleErrorMessage}" />
</avform:AvFormItem>
```

---

## 15. 数据源支持

### 15.1 直接绑定 bool

最简单场景（VM 暴露 `bool` 属性）：

```xml
<avsw:AvSwitch IsChecked="{Binding IsEnabled}" Label="启用" />
```

```csharp
// ViewModel
[ObservableProperty]
private bool _isEnabled;
```

### 15.2 三态绑定（bool?）

半选态表示"部分选中"：

```xml
<avsw:AvSwitch IsChecked="{Binding SelectAllState}" IsThreeState="True" />
```

```csharp
[ObservableProperty]
private bool? _selectAllState;

partial void OnSelectAllStateChanged(bool? value)
{
    if (value == true) SelectAll();
    else if (value == false) DeselectAll();
    // null：保持部分选中
}
```

### 15.3 命令绑定（ToggleCommand）

无 `IsChecked` 绑定时，命令驱动切换：

```xml
<avsw:AvSwitch Label="暗黑模式"
               ToggleCommand="{Binding ToggleDarkModeCommand}"
               ToggleCommandParameter="auto" />
```

```csharp
[RelayCommand]
private void ToggleDarkMode(string mode)
{
    ThemeManager.SetMode(mode);
    // 业务自行通过其它渠道更新 IsChecked
}
```

### 15.4 IsChecked + ToggleCommand 互斥模式（推荐）

- 同时绑定 `IsChecked`（数据源单一真源）和 `ToggleCommand`（用户意图）
- 点击 → 控件先切换 `IsChecked`（更新数据源）→ 业务响应数据源变化执行异步
- 异步完成前业务可置 `IsLoading=true`；失败时回滚 `IsChecked` 旧值
- **不**重复触发 `ToggleCommand`（避免无限循环）

```xml
<avsw:AvSwitch IsChecked="{Binding FeatureEnabled}"
               IsLoading="{Binding IsTogglingFeature}" />
```

```csharp
[ObservableProperty]
private bool _featureEnabled;
[ObservableProperty]
private bool _isTogglingFeature;

partial void OnFeatureEnabledChanged(bool value)
{
    if (_suppressToggle) return;  // 防递归
    IsTogglingFeature = true;
    try
    {
        _ = _service.UpdateFeatureAsync(value);
    }
    catch
    {
        _suppressToggle = true;
        FeatureEnabled = !value;  // 回滚
        _suppressToggle = false;
    }
    finally
    {
        IsTogglingFeature = false;
    }
}
```

> **推荐**：业务简单时用 §15.1 / §15.4 模式，避免引入 ToggleCommand 增加复杂度；ToggleCommand 适合"开关本身只是触发器，状态由其它源决定"场景（如暗黑模式、视图模式）。

---

## 16. FormItem 集成契约

`AvFormItem` 通过下列约定与内嵌 `AvSwitch` 联动：

1. **值获取**：取 `IsChecked`（`bool?`），半选态视为 `null`
2. **绑定注入**：FormItem 自动根据字段类型选择目标属性（`bool` → `IsChecked`，`bool?` → `IsChecked`），无需手动绑定
3. **必填校验**：`IsRequired=true` 时 `IsChecked != true` 视为未通过（半选 `null` 与未选 `false` 均不通过）
4. **错误消息传递**：`AvFormItem.ValidationErrors` 首条错误 → 子控件 `ErrorMessage`；`HasError` 置为 `true`
5. **尺寸继承**：`AvFormItem.Size` 变更时，若子控件 `Size` 未显式设置则同步变更
6. **禁用继承**：`AvFormItem.IsEnabled=false` 时，子控件强制禁用
7. **加载态豁免**：`IsLoading=true` 期间，FormItem 跳过对该控件的"必填未填"校验（防"未保存即提示"）
8. **回滚支持**：业务回滚 `IsChecked` 旧值时，FormItem 不重新触发校验（避免回滚过程中错误状态闪烁）

```xml
<avform:AvFormItem Label="启用通知" IsRequired="True" ValidationErrors="{Binding NotificationErrors}">
  <avsw:AvSwitch Label="接收推送通知" IsChecked="{Binding NotificationsEnabled}" />
</avform:AvFormItem>
```

---

## 17. 已知限制与后续增强

### 17.1 当前不支持

- **已弃用入口**：不重写 `ToggleButton.OnChecked` / `OnUnchecked` 虚方法，统一走 `IsCheckedChanged` 事件；调用方若曾依赖 `protected override void OnChecked()`，需迁移为 `IsCheckedChanged += ...`
- **双击合并**：不订阅 `PointerPressed` 双击合并，单击与双击等效（双击会触发两次切换）
- **拖拽切换**：不支持"按住 Thumb 拖动到目标位置再松开"的交互
- **Thumb 按住变色**：Pressed 仅 `Scale 0.94`，不附带色变化（避免 Track 与 Thumb 视觉混淆）
- **虚拟化**：本组件面向表单场景，无虚拟化需求；如需大量 Switch 列表（如设置项），由 `AvSettingsList` / `AvTree` 容器负责

### 17.2 后续增强候选

- `SwitchOnContentPlacement`（`Thumb` / `Track`）控制 CheckedContent 渲染位置
- `SwitchLoadingIcon` 抽象 —— 业务自定义 Spinner 形状（圆形 / 方形 / 自定义 Geometry）
- `SwitchRippleEffect`（按下波纹） —— Material Design 风格
- `SwitchGroup` 容器（互斥的多开关组合，对应单选按钮组在开关场景的等价物）
- `SwitchStep`（`Normal` / `Step`） —— 三档（Off / Auto / On）开关
- 与 `AvTooltip` 集成：Disabled 状态下显示禁用原因

---

## 18. 完整 API 速查表

### 18.1 命名空间与类型

| 类型 | 全限定名 |
|------|---------|
| 控件 | `Av.Switch.Controls.AvSwitch` |
| 枚举 | `Av.Switch.Enums.SwitchSize` |
| 枚举 | `Av.Switch.Enums.SwitchLabelPlacement` |
| 枚举 | `Av.Switch.Enums.SwitchLoadingState` |
| 事件参数 | `Av.Switch.Events.SwitchIsCheckedChangedEventArgs` |
| 事件参数 | `Av.Switch.Events.SwitchLoadingChangedEventArgs` |

### 18.2 StyledProperty 一览

| 属性 | 类型 | 默认值 | 伪类触发 |
|------|------|--------|---------|
| `Size` | `SwitchSize` | `MD` | `:size-md` |
| `CheckedContent` | `object?` | `null` | — |
| `UncheckedContent` | `object?` | `null` | — |
| `OnLabel` | `string?` | `null` | — |
| `OffLabel` | `string?` | `null` | — |
| `IsLoading` | `bool` | `false` | `:state-loading` |
| `LoadingState` | `SwitchLoadingState` | `None` | `:state-success` / `:state-error` |
| `HasError` | `bool` | `false` | `:error` |
| `ErrorMessage` | `string?` | `null` | — |
| `Label` | `string?` | `null` | — |
| `LabelPlacement` | `SwitchLabelPlacement` | `Right` | `:label-right` |
| `LabelSpacing` | `double` | `-1` | — |
| `ToggleCommand` | `ICommand?` | `null` | — |
| `ToggleCommandParameter` | `object?` | `null` | — |

### 18.3 继承属性（来自 ToggleButton / Button / TemplatedControl）

| 属性 | 类型 | 备注 |
|------|------|------|
| `IsChecked` | `bool?` | 主开关值，**三态** |
| `IsThreeState` | `bool` | 默认 `false` |
| `Command` | `ICommand?` | 基类命令（**慎用**，推荐 ToggleCommand） |
| `CommandParameter` | `object?` | 基类命令参数 |
| `IsEnabled` | `bool` | 默认 `true` |
| `IsTabStop` | `bool` | 默认 `true` |
| `Foreground` | `IBrush?` | 标签 / 文本颜色 |
| `Background` | `IBrush?` | 轨道背景 |
| `BorderBrush` | `IBrush?` | 轨道边框 |
| `BorderThickness` | `Thickness` | 边框粗细 |

### 18.4 DirectProperty 一览

| 属性 | 类型 | 依赖 |
|------|------|------|
| `IsOn` | `bool` | `IsChecked` |
| `HasFocus` | `bool` | Avalonia 内置 |
| `EffectiveIsEnabled` | `bool` | `IsEnabled` + `IsLoading` |

### 18.5 关键差异小结（与 AvCheckBox / AvRadioButton / Av.ToggleButton）

| 维度 | AvCheckBox | AvRadioButton | **AvSwitch** | Av.ToggleButton（基类） |
|------|-----------|---------------|--------------|------------------------|
| 视觉 | Box + Check | Outer + Inner | **Track + Thumb** | 任意 |
| 核心动画 | Scale 0→1 | Scale 0→1 | **TranslateX 0→Max** | 任意 |
| 缓动 | Av.Easing.Standard | Av.Easing.Standard | **CubicEaseInOut** | 任意 |
| 动画时长 | 140ms | 140ms | **200ms** | 任意 |
| 三态 | ✅ IsThreeState | ❌ 仅二态 | **✅ IsThreeState** | ✅ IsThreeState |
| On/Off 文本 | ❌ | ❌ | **✅ OnLabel / OffLabel** | ❌ |
| 富内容槽 | ❌ Content = Label | ❌ Content = Label | **✅ CheckedContent / UncheckedContent** | Content |
| 加载态 | ❌ | ❌ | **✅ IsLoading + LoadingState** | ❌ |
| 错误态 | ✅ HasError | ✅ HasError | **✅ HasError** | ❌ |
| Command | ✅ Command | ✅ Command | **✅ ToggleCommand（仅用户主动触发）** | ✅ Command |
| 圆角 | 3 | 9999 | **9999（Track） / 9999（Thumb）** | 任意 |
| 伪类数 | 11 | 9 | **13** | 5 |
| 画刷键数 | 17 | 23 | **20** | — |
| FormItem 集成 | ✅ | ✅ | **✅** | — |
| ToggleButton.OnChecked 重写 | ✅ | ❌ | **❌（走 IsCheckedChanged）** | ✅ |

### 18.6 默认值速查（初始化清单）

```csharp
var sw = new AvSwitch
{
    Size = SwitchSize.MD,                 // MD
    IsChecked = false,                    // false
    IsThreeState = false,                 // false
    CheckedContent = null,
    UncheckedContent = null,
    OnLabel = null,
    OffLabel = null,
    IsLoading = false,                    // false
    LoadingState = SwitchLoadingState.None,
    HasError = false,                     // false
    ErrorMessage = null,
    Label = null,
    LabelPlacement = SwitchLabelPlacement.Right,
    LabelSpacing = -1,                    // 走令牌默认
    ToggleCommand = null,
    ToggleCommandParameter = null,
    IsEnabled = true,                     // true
    IsTabStop = true,                     // true
};
// 派生属性：IsOn=false, HasFocus=false, EffectiveIsEnabled=true
```

---

**文档结束**。后续 Task B4.2 将按此文档实现控件骨架、模板、主题与 Demo，本文档为需求单一来源。
