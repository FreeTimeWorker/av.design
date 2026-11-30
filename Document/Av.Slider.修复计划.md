# Av.Slider 修复计划（路径 A：以文档为准改代码）

> **文档版本**: v1.0.0
> **创建日期**: 2026-07-07
> **状态**: 待执行
> **依据**: [Av.Slider.md](./Av.Slider.md) + [组件开发后续计划.md](./组件开发后续计划.md) § Phase B · Task B6
> **目标**: 修复 Av.Slider / AvRangeSlider 当前"完全不可用"状态，使代码实现与 `Av.Slider.md` 文档 1:1 对齐

---

## 0. 问题诊断总结

对照 `Av.Slider.md` 文档与实际代码，发现以下致命问题导致控件不可用：

### 0.1 API 与文档不一致（8 处）
- `Min/Max` 类型：文档 `double`（默认 0/100），代码 `double?`（默认 null）
- `TickPlacement` 默认值：文档 `BottomRight`，代码 `None`
- `Variant` 枚举：文档 `Solid/Outline/Soft`，代码 `Outline/Filled/Borderless`
- `SliderSize` 枚举：文档 3 档（SM/MD/LG），代码 4 档（多出 XS）
- `SliderTickPlacement` 枚举：文档 `None/TopLeft/BottomRight/Outside/Inside`，代码 `None/TopLeft/BottomRight/Both/Overlap`
- `TickFrequency` 默认值：文档 `0`，代码 `1`
- `TooltipFormat` 默认值：文档 `null`，代码 `"G"`
- `Step <= 0` 未按文档 §10.3 抛 `ArgumentException`

### 0.2 模板结构缺陷（5 处致命）
- `PART_Track` 在 Canvas 中未显式定位 → `Width=0/Height=0` 不可见
- `Canvas` 在 `StackPanel` 内拿不到尺寸
- `if (!IsLoaded) return;` 阻断首次布局
- `Thumb` 模板硬编码 MD 尺寸，与代码端 `Width/Height` 设置冲突
- `PART_Tooltip` 默认 `IsVisible=False` 但样式又强制 `True`

### 0.3 交互逻辑缺陷（4 处）
- 未订阅 `OnPointerEnter/Leave` → `:pointerover` 伪类失效
- 未设置 `:pressed` 伪类
- 未设置 `:focus` 伪类
- `OnPointerWheelChanged` 违反文档 §21.1"无滚轮交互"约定

### 0.4 SliderRule 令牌映射缺陷（3 处）
- 未映射 `Av.Double.Slider.*` / `Av.Duration.Slider.*` / `Av.Corner.Slider.*`
- 缺失 `Tick` / `HeaderFg` / `ErrorFg` 三个文档外令牌
- `Variant` 枚举重命名后样式未适配

### 0.5 其他问题
- `AvRangeSlider` 静态构造重复注册 6 个属性
- Demo 未覆盖 `Variant` 属性
- `_committedValue` / `_committedValueCache` 双字段不同步

---

## 1. 修复阶段划分

按依赖关系分 5 个阶段，每阶段结束后 `dotnet build` 验证。

```
阶段 1（枚举/签名） ──→ 阶段 2（模板） ──→ 阶段 3（交互）
                                          │
                                          ↓
                            阶段 4（主题） ──→ 阶段 5（RangeSlider + Demo + 测试）
```

---

## 2. 阶段 1：枚举与 API 签名对齐文档

**目标**：让 `Av.Slider.md` §2/§3 的属性表与代码 1:1 对应，Demo 中所有 XAML 写法可用。

### 2.1 枚举重写（4 个文件）

| 文件 | 改动 |
|------|------|
| `Enums/SliderSize.cs` | 删除 `XS` 档，仅保留 `SM=0 / MD=1 / LG=2` |
| `Enums/SliderVariant.cs` | 改为 `Solid=0 / Outline=1 / Soft=2` |
| `Enums/SliderTickPlacement.cs` | 改为 `None=0 / TopLeft=1 / BottomRight=2 / Outside=3 / Inside=4` |
| `Enums/SliderValueChangeSource.cs` | 删除 `MouseWheel`（文档 §4.1 无此项），`Drag` 改为 `Pointer` |

### 2.2 属性签名对齐（`AvSlider.Properties.cs`）

| 属性 | 文档默认 | 当前代码 | 修复 |
|------|----------|----------|------|
| `Min` | `double` = `0` | `double?` = `null` | 改 `double`，默认 `0d` |
| `Max` | `double` = `100` | `double?` = `null` | 改 `double`，默认 `100d` |
| `TickPlacement` | `BottomRight` | `None` | 改 `BottomRight` |
| `TickFrequency` | `0` | `1` | 改 `0d` |
| `TooltipFormat` | `null` | `"G"` | 改 `string?`，默认 `null` |
| `Step` | `1`（`<=0` 抛异常） | `1` | setter 加 `if (value <= 0) throw new ArgumentException(...)` |

### 2.3 同步 `AvRangeSlider.Properties.cs`
- `Min/Max` 同步改为 `double` 非空
- 枚举类型跟随 2.1 变更
- `Step` setter 同步加校验

### 2.4 `ValueChanged` 事件 `IsUserInitiated` 字段
- 文档 §4.1 `SliderValueChangedEventArgs` 含 `IsUserInitiated` 字段
- 检查 `Events/SliderValueChangeEventArgs.cs` 补齐

**验证点**：`dotnet build Av.Slider/Av.Slider.csproj` 通过；枚举值与文档 §3 完全一致。

---

## 3. 阶段 2：模板结构重写（核心致命 bug）

**目标**：让控件在运行时**可见且能布局**。

### 3.1 重写 `Slider.Base.axaml` 模板

当前问题：
- `Canvas` 在 `StackPanel` 内拿不到尺寸
- `PART_Track` 未在 Canvas 中显式定位 → `Width=0/Height=0` 不可见
- `Thumb` 模板硬编码 MD 尺寸

修复方案：

```xml
<ControlTemplate TargetType="local:AvSlider">
  <Border x:Name="PART_Root" Background="{TemplateBinding Background}">
    <Grid MinHeight="32">
      <!-- Header（可选） -->
      <TextBlock x:Name="PART_Header" ... VerticalAlignment="Top"/>
      <!-- 轨道容器：用 Grid 而非 StackPanel，确保 Canvas 拿到尺寸 -->
      <Canvas x:Name="PART_TrackPanel"
              ClipToBounds="False"
              HorizontalAlignment="Stretch"
              VerticalAlignment="Center">
        <Border x:Name="PART_Track" .../>           <!-- 代码端设 Left/Top/Width/Height -->
        <Border x:Name="PART_TrackFill" .../>
        <Canvas x:Name="PART_TickBar" IsHitTestVisible="False"/>
        <Thumb x:Name="PART_Thumb" .../>             <!-- 代码端设 Left/Top/Width/Height -->
        <Border x:Name="PART_Tooltip" IsVisible="False" .../>
      </Canvas>
      <TextBlock x:Name="PART_ErrorMessage" .../>    <!-- 错误态 -->
    </Grid>
  </Border>
</ControlTemplate>
```

关键改动：
1. `StackPanel` → `Grid`（让 `Canvas` 能撑满）
2. `Canvas` 改 `VerticalAlignment=Center`（而非 Stretch，避免高度 0）
3. `Thumb` 内部模板尺寸改为 `Auto` + `MinWidth/MinHeight`，由代码端 `UpdateLayoutPositions` 统一设 `Width/Height`
4. `PART_Tooltip` 默认 `IsVisible=False`，仅由 `:dragging` 伪类控制显示

### 3.2 修复 `UpdateLayoutPositions`（`AvSlider.Interaction.cs`）

当前问题：
- `if (!IsLoaded) return;` 阻断首次布局
- 未设置 `PART_Track` 的位置和尺寸

修复：

```csharp
private void UpdateLayoutPositions()
{
    if (_partThumb is null || _partTrackPanel is null) return;
    // 移除 IsLoaded 检查，改为 Bounds 有效性检查
    var trackW = _partTrackPanel.Bounds.Width;
    var trackH = _partTrackPanel.Bounds.Height;
    if (trackW <= 0 || trackH <= 0) return;

    var thumbD = GetThumbDiameterBySize(Size);
    var trackThickness = GetTrackHeightBySize(Size);
    var ratio = ComputeRatio();

    // 新增：显式设置 PART_Track 的位置和尺寸
    if (_partTrack is not null)
    {
        if (Orientation == SliderOrientation.Horizontal)
        {
            Canvas.SetLeft(_partTrack, 0);
            Canvas.SetTop(_partTrack, (trackH - trackThickness) / 2);
            _partTrack.Width = trackW;
            _partTrack.Height = trackThickness;
        }
        else
        {
            Canvas.SetLeft(_partTrack, (trackW - trackThickness) / 2);
            Canvas.SetTop(_partTrack, 0);
            _partTrack.Width = trackThickness;
            _partTrack.Height = trackH;
        }
    }
    // ... 后续 TrackFill / Thumb / Tooltip 逻辑不变
}
```

### 3.3 修复 `OnApplyTemplate` 首次布局时机

```csharp
protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
{
    // ... 现有解绑/绑定逻辑 ...
    // 延迟到下一帧布局，确保 Bounds 已计算
    UpdateLayoutPositions();
    UpdateTooltipText();
    RefreshTickBar();
}
```

并在 `OnSizeChanged` 中确保调用（已有）。

### 3.4 `PART_Tooltip` 显示逻辑修复

`Slider.States.axaml:173-178` 删除 `:pointerover` 和 `:tooltip-visible` 两个 `IsVisible=True` 样式——仅保留 `:dragging` 控制 Tooltip 显示，与文档 §6.1 "拖拽时显示" 一致。

### 3.5 `Slider.States.axaml` 尺寸样式简化

删除 `:size-xs` 相关 4 个样式块（`ThumbOuter` + `ThumbHalo` + `PART_Track` 高度 + `MinHeight`）。

`PART_Track` 高度不再由样式控制，改由代码端 `UpdateLayoutPositions` 统一设（已在 3.2 实现）。删除 `Slider.States.axaml:46-57` 的 4 个 `:size-* /template/ Border#PART_Track` 样式。

**验证点**：运行 Demo 区 1，Slider 轨道可见、Thumb 在正确位置、拖拽可移动。

---

## 4. 阶段 3：交互逻辑补全

**目标**：让 `:pointerover` / `:pressed` / `:focus` 伪类正确响应。

### 4.1 补 `OnPointerEnter` / `OnPointerLeave`

`AvSlider.Interaction.cs` 添加：

```csharp
protected override void OnPointerEnter(PointerEventArgs e)
{
    base.OnPointerEnter(e);
    PseudoClasses.Set(":pointerover", true);
}

protected override void OnPointerLeave(PointerEventArgs e)
{
    base.OnPointerLeave(e);
    PseudoClasses.Set(":pointerover", false);
}
```

### 4.2 补 `:pressed` 伪类

在 `OnThumbDragStarted` 中：
```csharp
PseudoClasses.Set(":pressed", true);
```
在 `OnThumbDragCompleted` 中：
```csharp
PseudoClasses.Set(":pressed", false);
```

### 4.3 补 `:focus` 伪类

```csharp
protected override void OnGotFocus(GotFocusEventArgs e)
{
    base.OnGotFocus(e);
    PseudoClasses.Set(":focus", true);
}

protected override void OnLostFocus(RoutedEventArgs e)
{
    base.OnLostFocus(e);
    PseudoClasses.Set(":focus", false);
    CommitValue(SliderValueCommitSource.LostFocus, isUserInitiated: false);
}
```

替换现有的 `OnLostFocusHandler` + `AddHandler(LostFocusEvent, ...)` 机制。

### 4.4 修复 `OnKeyDown` 中 `Min/Max` 非空逻辑

`Min/Max` 改为 `double` 非空后：
```csharp
case Key.Home:
    SetValueCore(Min, SliderValueChangeSource.Keyboard);
    break;
case Key.End:
    SetValueCore(Max, SliderValueChangeSource.Keyboard);
    break;
```

删除 `Min is null` / `Max is null` 分支。

### 4.5 删除 `OnPointerWheelChanged`

文档 §21.1 明确"鼠标滚轮：无（无滚轮交互）"。删除 `Interaction.cs:464-476` 的 `OnPointerWheelChanged` 方法。同步删除 `SliderValueChangeSource.MouseWheel` 枚举值（阶段 2.1 已处理）。

### 4.6 `UpdatePseudoClasses` 中删除 `:tooltip-visible` 伪类设置

`AvSlider.cs:213` 删除 `PseudoClasses.Set(":tooltip-visible", IsTooltipVisible)`——Tooltip 显示仅由 `:dragging` 控制，`IsTooltipVisible` 属性改为在 `UpdateLayoutPositions` 中控制是否更新 Tooltip 文本/位置。

### 4.7 `SliderValueChangeSource.Drag` → `Pointer` 重命名

文档 §4.1 枚举值为 `Pointer`，当前代码为 `Drag`。`Interaction.cs:446` 的 `SetValueCore(snapped, SliderValueChangeSource.Drag)` 改为 `SliderValueChangeSource.Pointer`。

**验证点**：运行 Demo 区 6/7，键盘方向键可调值，Hover/Press 视觉反馈正常，焦点环显示。

---

## 5. 阶段 4：SliderRule + 主题令牌补全

**目标**：所有 `DynamicResource` 引用都能解析到值。

### 5.1 `SliderRule.cs` 补 `Double/Duration/Corner` 映射

当前 `TryMap` 只处理 `segments[1] == "Brush"`。新增分支：

```csharp
if (segments.Length >= 4 && segments[1] == "Double" && segments[2] == "Slider")
{
    var path = string.Join('.', segments.Skip(3));
    mapped = path switch
    {
        "TrackHeightSM" => new SemanticResource(key, "4"),
        "TrackHeightMD" => new SemanticResource(key, "6"),
        "TrackHeightLG" => new SemanticResource(key, "8"),
        "ThumbDiameterSM" => new SemanticResource(key, "14"),
        "ThumbDiameterMD" => new SemanticResource(key, "18"),
        "ThumbDiameterLG" => new SemanticResource(key, "22"),
        "TickLengthSM" => new SemanticResource(key, "6"),
        "TickLengthMD" => new SemanticResource(key, "8"),
        "TickLengthLG" => new SemanticResource(key, "10"),
        "TickThickness" => new SemanticResource(key, "2"),
        "HitAreaPadding" => new SemanticResource(key, "12"),
        _ => null!
    };
    return mapped is not null;
}
// 同理处理 Duration / Corner
```

### 5.2 补缺失画刷令牌

`Slider.States.axaml` / `Slider.Base.axaml` 引用了文档未定义的 3 个令牌：

| 引用位置 | 令牌名 | 修复方案 |
|----------|--------|----------|
| `Slider.States.axaml:99` | `Av.Brush.Slider.Tick` | 改为 `Av.Brush.Slider.TickMark`（文档已有） |
| `Slider.Base.axaml:50` | `Av.Brush.Slider.HeaderFg` | 文档新增令牌（见 5.3） |
| `Slider.Base.axaml:120` | `Av.Brush.Slider.ErrorFg` | 文档新增令牌（见 5.3） |

### 5.3 文档补 2 个令牌 + Rule 映射

在 `Av.Slider.md` §5.1 补：
- `Av.Brush.Slider.HeaderFg` — Header 文本色（Light: `palette:Neutral:700` / Dark: `palette:Neutral:300`）
- `Av.Brush.Slider.ErrorFg` — 错误提示文本色（Light: `palette:Error:600` / Dark: `palette:Error:400`）

在 `SliderRule.cs` 补这两个映射。
在 `slider.toml` states 数组补 `HeaderFg` / `ErrorFg`。
在 `Av.Theme/Themes/Semantic/Slider.axaml` 三个 ThemeDictionary 各补 2 个画刷。

### 5.4 `Variant` 枚举重命名后的样式适配

`Slider.States.axaml:73-92` 当前用 `:variant-outline` / `:variant-filled` / `:variant-borderless`。改为：

| 文档枚举值 | 伪类 | 样式行为 |
|-----------|------|----------|
| `Solid` | `:variant-solid` | 实心填充 TrackFill（默认） |
| `Outline` | `:variant-outline` | 描边 TrackBorder |
| `Soft` | `:variant-soft` | 半透明 TrackFillSoft |

**验证点**：切换 Light/Dark 主题，所有画刷/尺寸正确；无 `DynamicResource` 解析失败警告。

---

## 6. 阶段 5：AvRangeSlider 同步 + Demo 修复 + 测试

### 6.1 `AvRangeSlider` 修复

1. **静态构造去重**（`AvRangeSlider.cs:46-61`）：删除重复的 `Min/Max/MinRange/MaxRange/AllowOverlap/Step` 注册
2. `Min/Max` 改 `double` 非空
3. 枚举类型跟随阶段 1
4. `UpdateLayoutPositions` 同步修复（`PART_Track` 定位 + `IsLoaded` 移除）
5. 补 `OnPointerEnter/Leave` / `:pressed` / `:focus`
6. `RangeSlider.Base.axaml` / `RangeSlider.States.axaml` 同步阶段 2/4 修复

### 6.2 `RangeSlider.Base.axaml` 检查

确认 `PART_SelectedTrack` / `PART_LowerThumb` / `PART_UpperThumb` 在 Canvas 中有显式定位（同阶段 3.1 逻辑）。

### 6.3 Demo 修复（`SliderDemoView.axaml`）

1. 区 2 Size 4 档 → 3 档（删除 XS）
2. 补 `Variant` 演示区（`Solid` / `Outline` / `Soft` 三种）
3. 区 3 `TickPlacement=Outside` / `Inside` 替换 `Both` / `Overlap`
4. 确认所有 `Min/Max` 绑定兼容 `double` 类型

### 6.4 单元测试检查

- 更新枚举值引用（`SliderSize.XS` 删除、`SliderVariant.Solid` 等）
- 更新 `Min/Max` 测试用例（不再有 `null` 场景）
- 更新 `TickPlacement` 默认值断言

### 6.5 `Av.Slider.md` 文档微调

- §5.1 补 `HeaderFg` / `ErrorFg` 令牌
- §3.3 `SliderSize` 改为 3 档（删除 XS 说明）
- §7 伪类表删除 `:tooltip-visible`（改为内部实现细节）
- §4.1 `SliderValueChangeSource` 删除 `MouseWheel`

**验证点**：`dotnet build Design.sln` 0 错误 0 警告；`dotnet test` 全部通过；Demo 11 区全部交互正常。

---

## 7. 执行顺序与依赖

```
阶段 1（枚举/签名） ──→ 阶段 2（模板） ──→ 阶段 3（交互）
                                          │
                                          ↓
                            阶段 4（主题） ──→ 阶段 5（RangeSlider + Demo + 测试）
```

- 阶段 1 是基础，枚举值变了后续所有代码都受影响
- 阶段 2 和 3 可以部分并行（模板和交互逻辑耦合度低）
- 阶段 4 依赖阶段 1 的枚举改名
- 阶段 5 收尾

---

## 8. 涉及文件清单

### 8.1 Av.Slider 项目

| 文件 | 阶段 | 改动类型 |
|------|------|----------|
| `Enums/SliderSize.cs` | 1 | 删除 XS 档 |
| `Enums/SliderVariant.cs` | 1 | 重命名枚举值 |
| `Enums/SliderTickPlacement.cs` | 1 | 重命名枚举值 |
| `Enums/SliderValueChangeSource.cs` | 1 | 删除 MouseWheel，Drag→Pointer |
| `Controls/AvSlider.Properties.cs` | 1 | Min/Max 类型 + 默认值修正 |
| `Controls/AvSlider.cs` | 1/3 | 伪类逻辑调整 |
| `Controls/AvSlider.Interaction.cs` | 2/3 | 布局 + 交互逻辑修复 |
| `Controls/AvRangeSlider.cs` | 5 | 静态构造去重 + 伪类 |
| `Controls/AvRangeSlider.Properties.cs` | 5 | Min/Max 类型同步 |
| `Controls/AvRangeSlider.Interaction.cs` | 5 | 布局 + 交互同步 |
| `Themes/Slider.Base.axaml` | 2 | 模板重写 |
| `Themes/Slider.States.axaml` | 2/4 | 伪类样式适配 |
| `Themes/RangeSlider.Base.axaml` | 5 | 模板同步 |
| `Themes/RangeSlider.States.axaml` | 5 | 伪类同步 |

### 8.2 Av.Theme 项目

| 文件 | 阶段 | 改动类型 |
|------|------|----------|
| `Semantic/Rules/SliderRule.cs` | 4 | 补 Double/Duration/Corner + 2 画刷 |
| `Themes/Semantic/Slider.axaml` | 4 | 补 HeaderFg/ErrorFg 画刷 |

### 8.3 Design 主项目

| 文件 | 阶段 | 改动类型 |
|------|------|----------|
| `Themes/tokens/slider.toml` | 4 | 补 HeaderFg/ErrorFg states |
| `Views/SliderDemo/SliderDemoView.axaml` | 5 | 适配新枚举 + 补 Variant 区 |

### 8.4 文档

| 文件 | 阶段 | 改动类型 |
|------|------|----------|
| `Document/Av.Slider.md` | 4/5 | 补令牌 + 修正枚举表 |

---

## 9. 风险与注意事项

1. **`Min/Max` 改为非空会破坏现有绑定**：Demo 中 `Min="0" Max="100"` 写法不受影响，但 `Min="{Binding Foo}"` 若 `Foo` 为 `null` 会异常——需检查 Demo ViewModel。
2. **`Step=0` 抛异常可能影响设计时**：XAML 设计时 `Step` 默认 `1`，不触发；但若有 `Step="{Binding}"` 绑定到 `0` 的场景需注意。
3. **`SliderValueChangeSource.Drag` → `Pointer` 重命名**：若测试代码或外部代码引用了 `Drag` 值会编译失败——这是 breaking change，但当前仅限 Av.Slider 项目内部。
4. **`AvRangeSlider` 重复注册去除后**：事件不再触发两次，若有代码依赖"触发两次"的副作用会行为变化——概率极低。

---

## 10. 验收标准

### 10.1 编译验证
- `dotnet build Av.Slider/Av.Slider.csproj` 0 错误 0 警告
- `dotnet build Design.sln` 0 错误 0 警告

### 10.2 单元测试
- `dotnet test` 全部通过（若有测试项目）

### 10.3 运行时验证（Demo 11 区）
- 区 1 基础用法：Slider 可见、拖拽移动、双向绑定生效
- 区 2 Size：3 档尺寸正确显示
- 区 3 TickPlacement：5 种位置（None/TopLeft/BottomRight/Outside/Inside）正确渲染
- 区 4 SnapToTick：对齐生效
- 区 5 受控/非受控：ValueChanged 事件正常
- 区 6 键盘交互：←/→/Home/End/PgUp/PgDn 全部响应
- 区 7 TooltipFormat + Drag 事件：拖拽显示 Tooltip，格式正确
- 区 8 错误态：HasError 切换正常
- 区 9 禁用/只读：视觉态正确
- 区 10 垂直 Slider + RangeSlider：方向正确
- 区 11 RangeSlider 双 Thumb：MinRange/MaxRange 约束生效

### 10.4 主题验证
- Light/Dark 切换无残留硬编码色
- 无 `DynamicResource` 解析失败警告

### 10.5 文档一致性
- `Av.Slider.md` §2/§3 属性表与代码 1:1 对应
- §5 主题令牌与 `SliderRule` / `slider.toml` 完全一致

---

**文档结束**。确认本计划后即可按阶段执行。
