# Av.Animation 系统文档

## 1. 概述

Av.Animation 是为 Avalonia UI 框架设计的声明式过渡动画系统。该系统采用基于 TOML 的 DSL（领域特定语言）来定义动画，配合运行时引擎执行动画。系统与 Theme 系统松耦合，从 keys.toml 文件中读取动画 token。

### 核心设计理念

- **声明式配置**: 通过 TOML 文件或内联 DSL 字符串定义动画，无需编写 imperative 动画代码
- **Token 驱动**: 动画的持续时间、缓动曲线、颜色等值通过 token 引用，与 Theme 系统共享配置
- **适配器架构**: 每种动画类型有对应的适配器，扩展新动画类型只需实现 `IAnimationAdapter` 接口
- **冲突策略**: 提供多种动画冲突处理策略，支持替换、排队、并行等场景
- **零侵入行为**: 通过附加属性（Attached Properties）将动画行为附加到任意控件上

## 2. 核心架构

动画系统的数据流管道包含以下阶段：

```
┌─────────────────┐     ┌──────────────────────┐     ┌──────────────────┐
│  KeysTomlParser │────>│ AnimationResource    │────>│ TransitionParser │
│  (TOML 解析)    │     │ Builder              │     │ (DSL 解析)       │
│                 │     │ (资源字典注入)        │     │                  │
└─────────────────┘     └──────────────────────┘     └────────┬─────────┘
                                                               │
                                                               ▼
┌─────────────────┐     ┌──────────────────────┐     ┌──────────────────┐
│  Animation      │<────│  AnimationRunner     │<────│ InMemory         │
│  Service        │     │  (动画执行引擎)       │     │ Transition       │
│  (公开 API)     │     │                      │     │ Registry         │
└─────────────────┘     └──────────┬───────────┘     └──────────────────┘
                                   │
                                   ▼
                      ┌─────────────────────────┐
                      │  AnimationAdapters       │
                      │  (类型适配层 ×11)        │
                      └─────────────────────────┘
```

### 各阶段职责

| 阶段 | 组件 | 职责 |
|------|------|------|
| 1. TOML 解析 | `KeysTomlParser` | 解析 TOML 格式的 token 文件，支持 `#include` 指令展开 |
| 2. 资源注入 | `AnimationResourceBuilder` | 将动画相关 token 发射到 `ResourceDictionary`，注册曲线到 EasingRegistry |
| 3. DSL 解析 | `TransitionParser` | 将 DSL 字符串解析为 `TransitionDescriptor` 对象树 |
| 4. 注册表 | `InMemoryTransitionRegistry` | 按名称存储和管理所有动画描述符，支持按前缀查找 |
| 5. 服务层 | `AnimationService` | 对外提供 Play/Cancel/GetActive 等 API |
| 6. 执行引擎 | `AnimationRunner` | 基于 `CompositionTimeSource` 驱动动画帧更新 |
| 7. 适配层 | `IAnimationAdapter` × 11 | 每种动画类型对应一个适配器，负责读写目标属性 |

## 3. 动画类型

`TransitionKind` 枚举定义了系统支持的所有动画类型：

| 类型 | 说明 | 通道数 | 适配器 |
|------|------|--------|--------|
| `Scale` | 统一缩放动画 | 单通道 | ScaleAnimationAdapter |
| `ScaleX` | X 轴独立缩放 | 单通道 | ScaleXYAnimationAdapter |
| `ScaleY` | Y 轴独立缩放 | 单通道 | ScaleXYAnimationAdapter |
| `Opacity` | 透明度淡入淡出 | 单通道 | OpacityAnimationAdapter |
| `Elevation` | 阴影深度变化 | 单通道 | ElevationAnimationAdapter |
| `Translate` | 位置偏移（通用） | 单通道 | TranslateAnimationAdapter |
| `TranslateX` | X 轴位置偏移 | 单通道 | TranslateAnimationAdapter |
| `TranslateY` | Y 轴位置偏移 | 单通道 | TranslateAnimationAdapter |
| `Rotate` | 旋转动画 | 单通道 | RotateAnimationAdapter |
| `Margin` | 外边距动画 | 4 通道 (Top, Right, Bottom, Left) | MarginAnimationAdapter |
| `CornerRadius` | 圆角半径动画 | 4 通道 (TopLeft, TopRight, BottomRight, BottomLeft) | CornerRadiusAnimationAdapter |
| `Color` | 颜色插值动画 | 4 通道 (R, G, B, A) | ColorAnimationAdapter |
| `Ripple` | Material 涟漪效果 | 特殊 | RippleAnimationAdapter |
| `Pulsate` | 呼吸脉冲效果 | 特殊 | PulsateAnimationAdapter |

扩展占位枚举（后续阶段实现）：`Delay`, `Repeat`, `Keyframe`, `Curve`, `Stagger`, `Group`

## 4. 核心模型

所有核心模型定义在 `TransitionModels.cs` 中，均为 C# record 类型：

### TransitionDescriptor

动画序列的描述符，是动画系统的顶层模型。

```csharp
public sealed record TransitionDescriptor(
    string Name,                          // 动画名称，用于注册和查找
    IReadOnlyList<TransitionStepGroup> Groups  // 动画组序列（组间串行执行）
);
```

### TransitionStepGroup

包含一组并行执行的动画步骤。

```csharp
public sealed record TransitionStepGroup(
    IReadOnlyList<TransitionStep> Steps,      // 并行执行的步骤
    int? GroupDelayMs = null,                 // 组级延迟（毫秒）
    int? GroupRepeat = null,                  // 组级重复次数（-1 表示无限）
    int? GroupStaggerStride = null            // 组级交错间隔（毫秒/项）
);
```

### TransitionStep

单个动画步骤，描述一个属性的动画变化。

```csharp
public sealed record TransitionStep(
    TransitionKind Kind,                    // 动画类型
    string DurationKey,                     // 持续时间 token 键名
    string EasingKey,                       // 缓动曲线 token 键名
    string? ValueKey = null,                // 值 token 键名（如颜色资源）
    double? ExplicitFrom = null,            // 显式起始值
    double? ExplicitTo = null,              // 显式结束值
    IReadOnlyList<TransitionKeyframe>? Keyframes = null,  // 关键帧列表
    int? DelayMs = null,                    // 步骤延迟（毫秒）
    int? RepeatCount = null,               // 重复次数（-1 = Infinite）
    int? StaggerIndex = null,              // 交错索引
    string? CurveKey = null,               // 自定义曲线键（覆盖 EasingKey）
    double[]? Channels = null              // 多通道数据
);
```

### TransitionKeyframe

关键帧定义，用于描述动画中间状态。

```csharp
public sealed record TransitionKeyframe(
    double Progress,     // 进度位置 (0.0 ~ 1.0)
    double Value,        // 主通道值
    double[]? Channels,  // 多通道值数组
    string? CurveKey     // 关键帧级曲线覆盖
);
```

### TransitionDescriptorFactory

工厂方法，快速创建单步骤描述符：

```csharp
public static TransitionDescriptor Single(string name, TransitionStep step)
    => new(name, new[] { new TransitionStepGroup(new[] { step }) });
```

### AnimationConflictPolicy

当同一目标上同时存在多个动画时的处理策略：

| 策略 | 说明 |
|------|------|
| `ReplaceSameKind` | 仅替换同种类型的动画（默认策略） |
| `ReplaceAll` | 替换目标上的所有动画 |
| `ReplaceSameProperty` | 仅替换相同属性 ID 的动画 |
| `IgnoreIfRunning` | 如果目标有动画在运行，则忽略新动画 |
| `QueueAfter` | 将新动画排入队列，等待当前动画完成 |

## 5. TransitionBehavior（附加属性行为）

`TransitionBehavior` 是 Avalonia 附加属性集合，用于将控件的伪状态（按下、释放、悬停进入、悬停离开）映射到动画名称。

### 附加属性列表

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `IsEnabled` | `bool` | `false` | 启用/禁用该控件上的过渡行为 |
| `Scope` | `string?` | `null` | 作用域前缀，推断动画名称时使用（如 `"Button"` → `"Button.Press"`） |
| `PressName` | `string?` | `null` | 按下时播放的动画名称，未设置则从 Scope 推断 |
| `ReleaseName` | `string?` | `null` | 释放时播放的动画名称 |
| `HoverEnterName` | `string?` | `null` | 鼠标悬停进入时播放的动画名称 |
| `HoverLeaveName` | `string?` | `null` | 鼠标悬停离开时播放的动画名称 |
| `TargetName` | `string?` | `"PART_TransformHost"` | 目标元素在模板中的名称 |
| `TargetElement` | `Control?` | `null` | 直接指定目标元素（优先级高于 TargetName） |
| `ConflictPolicy` | `AnimationConflictPolicy` | `ReplaceSameKind` | 动画冲突处理策略 |
| `RippleName` | `string?` | `null` | 按下时同时播放的涟漪动画名称 |
| `WaveName` | `string?` | `null` | 悬停进入时同时播放的波纹动画名称 |

### 事件处理流程

1. **PointerPressed**: 播放 `PressName`（或推断 `{Scope}.Press`）+ `RippleName`
2. **PointerReleased**: 播放 `ReleaseName`（或推断 `{Scope}.Release`）；若找不到对应动画，则自动构建临时回弹动画
3. **PointerEntered**: 播放 `HoverEnterName`（或推断 `{Scope}.Hover`）+ `WaveName`
4. **PointerExited**: 播放 `HoverLeaveName`（或推断 `{Scope}.HoverLeave`）

### 目标元素解析

`ResolveTarget()` 方法的解析顺序：
1. 优先使用 `TargetElement`（直接指定的控件引用）
2. 其次使用 `TargetName` 通过 `FindControl` 在模板中查找
3. 最后回退到控件自身

### AXAML 使用示例

```xml
<Button
    tb:TransitionBehavior.IsEnabled="True"
    tb:TransitionBehavior.Scope="Button"
    tb:TransitionBehavior.PressName="Button.Press"
    tb:TransitionBehavior.ReleaseName="Button.Release"
    tb:TransitionBehavior.HoverEnterName="Button.Hover"
    tb:TransitionBehavior.HoverLeaveName="Button.HoverLeave"
    tb:TransitionBehavior.RippleName="Button.Ripple"
    tb:TransitionBehavior.ConflictPolicy="ReplaceSameKind">
    Click Me
</Button>
```

### ScaleTransitionBehavior

一个简化版的缩放行为，仅处理 Press/Release 两个状态。独立的实现（非 TransitionBehavior 子类），提供 `PressTransitionName` 和 `ReleaseTransitionName` 两个附加属性。当 Release 动画播放失败时，直接重置 ScaleTransform 到 1.0。

## 6. Easing 缓动系统

### 内置缓动函数

`DefaultEasingProvider` 预注册了 6 种标准缓动函数：

| 名称 | 数学公式 | 效果描述 |
|------|----------|----------|
| `Linear` | `f(t) = t` | 线性匀速 |
| `Accelerate` | `f(t) = t²` | 加速曲线（从慢到快） |
| `Decelerate` | `f(t) = 1 - (1-t)²` | 减速曲线（从快到慢） |
| `AccelerateDecelerate` | `f(t) = 0.5 - cos(t·π)/2` | 先加速后减速（S 形曲线） |
| `Emphasized` | `f(t) = (t-1)³ + 1` | 强调曲线（接近结束时快速推进） |
| `Overshoot` | `f(t) = t·t·((s+1)·t + s) + 1, s=1.70158` | 过冲曲线（轻微回弹效果） |

### 自定义曲线

系统支持两种自定义曲线类型：

#### 贝塞尔曲线（Bezier）

```
Bezier(p1x, p1y, p2x, p2y)
```

使用 Newton-Raphson 迭代法（5 次迭代，精度 1e-6）求解三次贝塞尔曲线的 y 值。

#### 弹簧曲线（Spring）

```
Spring(mass=1, damp=0.5, stiff=180)
```

根据阻尼比 ξ（damping）分类处理：
- **ξ ≥ 1（过阻尼）**: 指数衰减趋近目标值
- **ξ < 1（欠阻尼）**: 阻尼振荡，产生弹性回弹效果

曲线定义在 TOML 中的示例：
```toml
Av.Curve.SpringMedium = "Spring(mass=1,damp=0.5,stiff=180)"
Av.Curve.Standard = "Bezier(0.42,0,0.58,1)"
```

### 运行时注册

曲线解析后自动注册到 `AnimationBootstrap.EasingRegistry`，DSL 中通过 `#CurveKey` 语法引用：
```
Button.Custom=Scale:Button.Press:#SpringMedium
```

## 7. 动画适配器

### IAnimationAdapter 接口

```csharp
public interface IAnimationAdapter {
    bool CanHandle(TransitionKind kind, object target);
    double Capture(object target);
    void Apply(object target, double value);
    (double from, double to) ResolveRange(object target, TransitionStep step, IServiceProvider services);
    bool SupportsMultiChannel { get; }
    int ChannelCount(object target, TransitionStep step);
    double[] CaptureChannels(object target, TransitionStep step);
    void ApplyChannels(object target, double[] values);
    // 多通道起止值（起点一般来自 CaptureChannels）；默认实现返回"起止同值"（不动），
    // 只有能自行解析目标通道值的适配器（颜色 / 外边距 / 圆角）才重写
    (double[] from, double[] to) ResolveChannelRange(object target, TransitionStep step, IServiceProvider services);
}
```

> **多通道步骤不要求带关键帧**：运行器建步骤时用 `ResolveChannelRange` 解算起止通道值。
> 目标通道值的来源按优先级为：步骤的 `Channels`（显式通道数组，C# 侧使用）→ `ValueKey` 资源向量
> （`double[]` / `Thickness` / `CornerRadius` / `"1|2|3|4"` 这类分隔字符串，单值按四通道同值铺开）→
> `ExplicitTo` 标量（铺满四通道）→ 取不到则保持起点值（不动，并按需记一条 MissingResource 警告）。
> 步骤自带关键帧时，末帧的 `Channels` 仍会覆盖解析出的终点。

### 适配器清单（共 11 个）

| # | 适配器 | 支持的 TransitionKind | 多通道 | 说明 |
|---|--------|----------------------|--------|------|
| 1 | `ScaleAnimationAdapter` | Scale | 否 | 统一缩放，操作 ScaleTransform |
| 2 | `ScaleXYAnimationAdapter` | ScaleX, ScaleY | 否 | 独立轴缩放 |
| 3 | `OpacityAnimationAdapter` | Opacity | 否 | 透明度淡入淡出 |
| 4 | `ElevationAnimationAdapter` | Elevation | 否 | 阴影深度变化 |
| 5 | `TranslateAnimationAdapter` | Translate, TranslateX, TranslateY | 否 | 位置偏移 |
| 6 | `RotateAnimationAdapter` | Rotate | 否 | 旋转动画 |
| 7 | `MarginAnimationAdapter` | Margin | 是 | 4 通道外边距 |
| 8 | `CornerRadiusAnimationAdapter` | CornerRadius | 是 | 4 通道圆角 |
| 9 | `ColorAnimationAdapter` | Color | 是 | 4 通道 RGBA 颜色插值 |
| 10 | `RippleAnimationAdapter` | Ripple | 否 | Material 涟漪效果（适配器内部处理视觉效果） |
| 11 | `PulsateAnimationAdapter` | Pulsate | 否 | 呼吸脉冲效果（适配器内部处理视觉效果） |

## 8. 初始化与引导

### 初始化方式

#### 方式一：手动 DSL 初始化

```csharp
AnimationBootstrap.Initialize(new[] {
    "Button.Press=Scale:Button.Press:Accelerate",
    "Button.Release=Scale:Button.Release:Decelerate",
});
```

#### 方式二：从 keys.toml 文件初始化

```csharp
AnimationBootstrap.InitializeFromKeys(
    keysTomlPath: "Assets/Theme/keys.toml",
    targetResources: application.Resources,
    configureEasings: registry => {
        // 可选：注册自定义缓动函数
        registry.AddOrReplace("MyEasing", t => t * t);
    },
    options: new AnimationOptions { /* 配置选项 */ }
);
```

### 初始化流程

1. **文件展开**: `ExpandIncludes()` 递归解析 `#include "file.toml"` 指令，防止循环引用
2. **TOML 解析**: `KeysTomlParser.Parse()` 将合并后的 TOML 文本解析为 `TokenGraph`
3. **资源注入**: `AnimationResourceBuilder.Emit()` 将动画 token 写入 `ResourceDictionary`，解析并注册自定义曲线
4. **提取 Transition 行**: 遍历 `LiteralValues`，提取 `Av.Transition.*` 键值对转换为 DSL 行
5. **DSL 解析**: `TransitionParser.ParseLines()` 将 DSL 行解析为 `TransitionDescriptor` 列表
6. **注册表加载**: `InMemoryTransitionRegistry.Load()` 加载所有描述符
7. **注入默认动画**: 注入基础按钮动画（Press, Release, Hover, HoverLeave, Ripple, Wave）
8. **注入扩展动画**: 注入所有扩展类型按钮动画（ScaleX/Y, Fade, Shift, Nudge, Rotate, Margin, CornerRadius, Color, Pulsate）
9. **创建运行时**: 实例化 `CompositionTimeSource` 和 `AnimationRunner`，注册全部 11 个适配器
10. **创建服务**: 实例化 `AnimationService` 对外暴露

### 热重载

```csharp
AnimationBootstrap.EnableAutoReload(
    directory: "Assets/Theme",
    searchPattern: "*.toml",
    debounceMs: 300
);
```

监听指定目录下 `.toml` 文件的变更、创建、删除、重命名事件。使用防抖计时器避免频繁重载，仅当文件列表实际变化时才执行重新初始化。

### 可配置组件

通过 `ConfigureProviders()` 替换默认实现：

```csharp
AnimationBootstrap.ConfigureProviders(
    duration: new CustomDurationProvider(),
    value: new CustomValueResolver(),
    elevation: new CustomElevationApplier(),
    easingRegistry: new CustomEasingRegistry(),
    fallback: new CustomFallbackPolicy(),
    expression: new CustomExpressionResolver(),
    options: new AnimationOptions()
);
```

### 关闭清理

```csharp
AnimationBootstrap.Shutdown();
```

释放 `FileSystemWatcher`、`Timer`、`CompositionTimeSource`，清理注册表和服务引用。

## 9. TOML 配置格式

### Token 类型一览

| 前缀 | 类型 | 示例值 | 说明 |
|------|------|--------|------|
| `Av.Duration.*` | 持续时间 | `100`, `0:0:0.1` | 毫秒整数或 TimeSpan |
| `Av.Easing.*` | 缓动函数 | `Accelerate`, `Bezier(0.4,0,0.6,1)` | 引用内置或自定义曲线 |
| `Av.Transition.*` | 动画定义 | `Scale:Button.Press:Accelerate` | DSL 格式的动画描述 |
| `Av.Delay.*` | 延迟时间 | `200` | 毫秒整数 |
| `Av.Repeat.*` | 重复次数 | `3`, `Infinite` | 整数或 "Infinite" |
| `Av.Keyframe.*` | 关键帧 | `0=1,0.5=0.5,1=0` | `{progress=value}` 格式 |
| `Av.Curve.*` | 自定义曲线 | `Bezier(0.42,0,0.58,1)`, `Spring(mass=1,damp=0.5,stiff=180)` | Bezier 或 Spring 定义 |
| `Av.Stagger.*` | 交错间隔 | `50` | 每项延迟毫秒数 |
| `Av.Group.*` | 组定义 | `Button.Press,Button.Release` | 逗号分隔的动画名称列表 |

### TOML 文件示例

```toml
# 持续时间
Av.Duration.Button.Press = "100"
Av.Duration.Button.Release = "150"
Av.Duration.Button.Hover = "200"
Av.Duration.Button.HoverLeave = "150"

# 缓动函数
Av.Easing.Button.Press = "Accelerate"
Av.Easing.Button.Release = "Decelerate"
Av.Easing.Button.Hover = "AccelerateDecelerate"

# 自定义曲线
Av.Curve.Standard = "Bezier(0.42,0,0.58,1)"
Av.Curve.SpringMedium = "Spring(mass=1,damp=0.5,stiff=180)"

# 动画定义
Av.Transition.Button.Press = "Scale:Button.Press:Accelerate"
Av.Transition.Button.Release = "Scale:Button.Release:Decelerate"
Av.Transition.Button.Hover = "Scale:Button.Hover:AccelerateDecelerate"

# 延迟与重复
Av.Delay.Button.Pulse = "300"
Av.Repeat.Button.Infinite = "Infinite"

# 交错
Av.Stagger.GridItem = "50"
```

### #include 指令

```toml
#include "base.toml"
#include "button-tokens.toml"

# 当前文件自定义
Av.Duration.CustomButton.Press = "80"
Av.Transition.CustomButton.Press = "Scale:CustomButton.Press:Accelerate"
```

## 10. 内置按钮过渡动画

### 基础动画（6 个）

| 名称 | 描述 | 结构 |
|------|------|------|
| `Button.Press` | 按下效果 | Scale + Elevation 并行 |
| `Button.Release` | 释放回弹 | Scale 链式 → Elevation 下降 |
| `Button.Hover` | 悬停进入 | Scale + Elevation + Color 并行 |
| `Button.HoverLeave` | 悬停离开 | Scale + Elevation 还原 |
| `Button.Ripple` | 涟漪效果 | 单个 Ripple 步骤 |
| `Button.Wave` | 波纹弹跳 | TranslateY 关键帧弹跳（Spring 曲线） |

### 扩展动画（17 个）

| 名称 | 类型 | 描述 |
|------|------|------|
| `Button.PressScaleX` | ScaleX | 按下时 X 轴缩放 |
| `Button.PressScaleY` | ScaleY | 按下时 Y 轴缩放 |
| `Button.HoverScaleX` | ScaleX | 悬停时 X 轴缩放 |
| `Button.HoverScaleY` | ScaleY | 悬停时 Y 轴缩放 |
| `Button.HoverOpacity` | Opacity | 悬停时透明度变化 |
| `Button.FadeIn` | Opacity | 淡入（0→1） |
| `Button.FadeOut` | Opacity | 淡出（1→0） |
| `Button.HoverElevation` | Elevation | 悬停时阴影加深 |
| `Button.PressElevation` | Elevation | 按下时阴影变化 |
| `Button.ShiftRight` | TranslateX | 右移 8px |
| `Button.ShiftLeft` | TranslateX | 左移 8px |
| `Button.NudgeUp` | TranslateY | 上移 4px |
| `Button.NudgeDown` | TranslateY | 下移 4px |
| `Button.RotateIn` | Rotate | 旋转进入（0°→10°） |
| `Button.RotateOut` | Rotate | 旋转退出（10°→0°） |
| `Button.HoverMargin` | Margin | 悬停时外边距变化（4 通道关键帧） |
| `Button.HoverCornerRadius` | CornerRadius | 悬停时圆角变化（4 通道关键帧） |
| `Button.HoverBackground` | Color | 悬停时背景色变化 |
| `Button.PressBackground` | Color | 按下时背景色变化 |
| `Button.AttentionPulsate` | Pulsate | 无限循环呼吸脉冲 |
| `Button.AttentionRipple` | Ripple | 涟漪提醒效果 |

**注入策略**: 所有内置动画使用 `AddIfMissing` 策略，即仅在注册表中不存在同名动画时才注入，确保主题定义的 token 不会被覆盖。

## 11. Service API

### IAnimationService 接口

```csharp
public interface IAnimationService {
    bool Play(object target, string transitionName, AnimationConflictPolicy policy = AnimationConflictPolicy.ReplaceSameKind);
    void Play(object target, TransitionDescriptor descriptor, AnimationConflictPolicy policy = AnimationConflictPolicy.ReplaceSameKind);
    void Cancel(object target, TransitionKind? kind = null);
    IReadOnlyList<ActiveAnimationInfo> GetActive();
    void Shutdown();
}
```

### 方法说明

#### Play(target, transitionName)

通过名称播放已注册的动画。返回 `true` 表示找到并启动动画，`false` 表示未找到。

```csharp
// 通过 AnimationBootstrap.Service 访问
bool started = AnimationBootstrap.Service?.Play(myButton, "Button.Press") ?? false;
```

#### Play(target, descriptor)

直接播放一个 `TransitionDescriptor` 对象，适用于运行时动态构建的动画。

```csharp
var step = new TransitionStep(TransitionKind.Scale, "Button.Press", "Accelerate", null, 1.0, 0.92);
var descriptor = TransitionDescriptorFactory.Single("DynamicScale", step);
AnimationBootstrap.Service?.Play(myButton, descriptor);
```

#### Cancel(target, kind)

取消目标上的动画。指定 `kind` 仅取消对应类型的动画，不指定则取消所有动画。

```csharp
// 取消所有动画
AnimationBootstrap.Service?.Cancel(myButton);

// 仅取消 Scale 动画
AnimationBootstrap.Service?.Cancel(myButton, TransitionKind.Scale);
```

#### GetActive()

获取当前所有正在运行的动画信息列表。

```csharp
var activeAnimations = AnimationBootstrap.Service?.GetActive();
foreach (var info in activeAnimations)
{
    Debug.WriteLine($"{info.DescriptorName} | {info.Kind} | Progress: {info.Progress:P2}");
}
```

`ActiveAnimationInfo` 记录包含：动画名称、步骤信息、类型、起止值、当前值、进度、剩余毫秒、延迟剩余、重复次数、交错索引、属性 ID。

## 12. DSL 语法

### 基础语法：`Name=Kind:Duration:Easing`

```
FadeIn=Opacity:Button.Press:Linear
```

定义名为 `FadeIn` 的动画，类型为 `Opacity`，持续时间为 `Button.Press` token 的值，使用 `Linear` 缓动。

### 带显式起止值

```
Button.FadeIn=Opacity:Button.Press:AccelerateDecelerate
```

起止值可在代码中通过 `TransitionStep.ExplicitFrom/ExplicitTo` 设置。

### 并行语法：`Name=[Step1,Step2,...]`

```
Button.Combo=[Scale:Button.Press:Accelerate,Elevation:Button.Press:Accelerate]
```

多个步骤同时执行。

### 链式语法：`Name=(Group1)->(Group2)->...`

```
Button.Release=(Scale:Button.Release:Decelerate)->(Elevation:Button.Release:Decelerate)
```

组间串行执行，组内并行执行。

### 关键帧语法：`Kind:Duration:Easing{progress=value,...}`

```
Button.Flash=Opacity:Button.Press:Linear{0=1,0.5=0,1=1}
```

定义关键帧点：0% 时值为 1（完全不透明），50% 时值为 0（完全透明），100% 时值为 1。

### 多通道关键帧：`{progress=val1|val2|val3|val4}`

```
MarginAnim=Margin:Button.Hover:Linear{0=4|8|4|8,1=12|16|12|16}
```

4 个通道分别对应 Top | Right | Bottom | Left。

### 颜色关键帧

```
ColorAnim=Color:Button.Hover:Linear{0=#FF0000,1=#0000FF}
```

支持 `#RGB`、`#RRGGBB`、`#AARRGGBB`、`rgb(r,g,b,a)` 格式。

### ValueKey 引用：`Kind:Duration:Easing@ValueKey`

```
Button.HoverBg=Color:Button.Hover:Linear@Av.Color.Button.HoverBackground
```

通过 `@` 引用资源字典中的颜色值。

### 自定义曲线覆盖：`#CurveKey`

```
Button.Bounce=Scale:Button.Press:Linear#SpringMedium
```

使用 `#` 后缀覆盖默认缓动函数，使用自定义曲线。

### 完整扩展语法

```
Kind:Duration:Easing:Delay:Repeat@ValueKey{keyframes}#CurveKey
```

```
Button.Complex=Scale:Button.Press:Accelerate:100:3@Av.Value.Scale#BezierCustom{0=1,0.5=0.92,1=1}
```

- 延迟 100ms 后开始
- 重复 3 次
- 引用 `Av.Value.Scale` 值
- 使用自定义贝塞尔曲线
- 包含关键帧

### 组级属性前缀：`Name@group(delay=N,stagger=N,repeat=N)= [...]`

```
StaggeredList@group(delay=100,stagger=50,repeat=2)=[Scale:Button.Press:Accelerate,Opacity:Button.Press:Linear]
```

- 整个组延迟 100ms 开始
- 组内每项交错 50ms
- 整个组重复 2 次

## 13. 使用示例

### 示例一：在 AXAML 中使用 TransitionBehavior

```xml
<Button
    x:Name="MyButton"
    Content="Click Me"
    tb:TransitionBehavior.IsEnabled="True"
    tb:TransitionBehavior.Scope="Button"
    tb:TransitionBehavior.TargetName="PART_TransformHost"
    tb:TransitionBehavior.ConflictPolicy="ReplaceSameKind">
    <Button.RenderTransform>
        <ScaleTransform ScaleX="1" ScaleY="1" CenterX="0.5" CenterY="0.5"/>
    </Button.RenderTransform>
</Button>
```

### 示例二：编程方式播放动画

```csharp
// 通过名称播放
AnimationBootstrap.Service?.Play(myControl, "Button.Press");

// 动态创建动画
var step = new TransitionStep(
    kind: TransitionKind.Scale,
    durationKey: "Button.Press",
    easingKey: "AccelerateDecelerate",
    explicitFrom: 1.0,
    explicitTo: 0.92
);
var descriptor = TransitionDescriptorFactory.Single("CustomScale", step);
AnimationBootstrap.Service?.Play(myControl, descriptor);

// 取消特定类型动画
AnimationBootstrap.Service?.Cancel(myControl, TransitionKind.Scale);
```

### 示例三：在 Application 启动时初始化

```csharp
public override void OnFrameworkInitializationCompleted()
{
    // 初始化动画系统
    AnimationBootstrap.InitializeFromKeys(
        keysTomlPath: Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Theme", "keys.toml"),
        targetResources: this.Resources
    );

    // 可选：启用热重载（开发环境）
    #if DEBUG
    AnimationBootstrap.EnableAutoReload(
        directory: Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Theme"),
        searchPattern: "*.toml"
    );
    #endif

    base.OnFrameworkInitializationCompleted();
}
```

### 示例四：组合动画

```csharp
// 创建并行组
var pressGroup = new TransitionStepGroup(new[]
{
    new TransitionStep(TransitionKind.Scale, "Button.Press", "Accelerate", null, 1.0, 0.95),
    new TransitionStep(TransitionKind.Elevation, "Button.Press", "Accelerate"),
    new TransitionStep(TransitionKind.Color, "Button.Press", "Linear", "Av.Color.Button.PressBackground")
});

// 创建链式动画
var releaseGroups = new[]
{
    new TransitionStepGroup(new[]
    {
        new TransitionStep(TransitionKind.Scale, "Button.Release", "Decelerate", null, 0.95, 1.0)
    }),
    new TransitionStepGroup(new[]
    {
        new TransitionStep(TransitionKind.Elevation, "Button.Release", "Decelerate")
    })
};

var comboDescriptor = new TransitionDescriptor("CustomCombo", releaseGroups);
AnimationBootstrap.Service?.Play(targetControl, comboDescriptor);
```

### 示例五：自定义缓动函数

```csharp
AnimationBootstrap.Initialize(new string[0], configureEasings: registry =>
{
    // 弹性缓动
    registry.AddOrReplace("Elastic", t =>
    {
        if (t == 0 || t == 1) return t;
        return Math.Pow(2, -10 * t) * Math.Sin((t - 0.075) * (2 * Math.PI) / 0.3) + 1;
    });

    // 步进式缓动
    registry.AddOrReplace("Step", t => Math.Floor(t * 5) / 5);
});
```

### 示例六：获取运行中动画的诊断信息

```csharp
var active = AnimationBootstrap.Service?.GetActive();
foreach (var info in active ?? Array.Empty<ActiveAnimationInfo>())
{
    Console.WriteLine($"[{info.DescriptorName}] {info.Kind} " +
        $"From={info.From:F2} -> To={info.To:F2} " +
        $"Current={info.Current:F2} Progress={info.Progress:P1} " +
        $"Remaining={info.RemainingMs:F0}ms " +
        $"Repeats={info.RepeatsLeft} " +
        $"Property={info.PropertyId}");
}
```
