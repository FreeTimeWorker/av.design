# Av.Animation

## `Av.Animation.AnimationBootstrap`

> 类 · 静态类

动画系统引导入口（静态）：把主题里 `Av.Transition.*` 的声明解析成过渡描述符并注册， 同时创建 Av.Animation.AnimationBootstrap.Service 供播放。应用侧通常由 `AvDesignHost.Configure()` 代劳，无需直接调用。

**备注**

分层导航

（想知道"该改哪里"时按此定位）：

声明过渡：主题 TOML 里的 `Av.Transition.<名称> = Kind:Duration:Easing` 字面量，不需要写代码。

播放 / 取消： Av.Animation.AnimationBootstrap.Service （见 Service.IAnimationService ）。

在 XAML 里挂交互： TransitionBehavior 。

扩展机制： Av.Animation.AnimationBootstrap.ConfigureProviders(Av.Animation.Runtime.ValueDurations.IDurationProvider,Av.Animation.Runtime.ValueDurations.IValueResolver,Av.Animation.Runtime.Adapters.IElevationApplier,Av.Animation.Runtime.Easing.IEasingRegistry,Av.Animation.Runtime.ValueDurations.IFallbackPolicy,Av.Animation.Runtime.ValueDurations.IExpressionValueResolver,Av.Animation.Runtime.Options.AnimationOptions) 可替换时长 / 取值 / 高程 / 缓动 / 兜底 / 表达式六类提供者； 新增动画种类需实现 Adapters.IAnimationAdapter 。

初始化有两条路径：

Av.Animation.AnimationBootstrap.InitializeFromKeys(System.String,Avalonia.Controls.ResourceDictionary,System.Action{Av.Animation.Runtime.Easing.IEasingRegistry},Av.Animation.Runtime.Options.AnimationOptions)

（从 keys.toml 构建，正式路径）与 

Av.Animation.AnimationBootstrap.Initialize(System.Collections.Generic.IEnumerable{System.String},System.Action{Av.Animation.Runtime.Easing.IEasingRegistry},Av.Animation.Runtime.Options.AnimationOptions)

（直接喂 DSL 行，调试/测试用）。两者在已初始化时都会直接返回； 需要重新加载请用 

Av.Animation.AnimationBootstrap.Reinitialize(System.Collections.Generic.IEnumerable{System.String},System.Action{Av.Animation.Runtime.Easing.IEasingRegistry},Av.Animation.Runtime.Options.AnimationOptions)

 / 

Av.Animation.AnimationBootstrap.ReinitializeFromKeys(System.String,Avalonia.Controls.ResourceDictionary,System.Action{Av.Animation.Runtime.Easing.IEasingRegistry},Av.Animation.Runtime.Options.AnimationOptions)

。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Service` | `IAnimationService` | get; set | 动画播放服务；未初始化时为 `null`。过渡描述符缺失时 `Play` 静默返回 `false` 而非抛异常。 |
| `Registry` | `ITransitionRegistry` | get; set | 过渡注册表（按名查找描述符）；未初始化时为 `null`。 |
| `Parser` | `TransitionParser` | get; set | DSL 解析器（含最近一次解析的问题清单 Av.Animation.AnimationBootstrap.Issues）；未初始化时为 `null`。 |
| `DurationProvider` | `IDurationProvider` | get; set | 时长提供者：把时长令牌键解析为毫秒数。可经 Av.Animation.AnimationBootstrap.ConfigureProviders(Av.Animation.Runtime.ValueDurations.IDurationProvider,Av.Animation.Runtime.ValueDurations.IValueResolver,Av.Animation.Runtime.Adapters.IElevationApplier,Av.Animation.Runtime.Easing.IEasingRegistry,Av.Animation.Runtime.ValueDurations.IFallbackPolicy,Av.Animation.Runtime.ValueDurations.IExpressionValueResolver,Av.Animation.Runtime.Options.AnimationOptions) 替换。 |
| `ValueResolver` | `IValueResolver` | get; set | 取值提供者：把取值令牌键解析为数值。可经 Av.Animation.AnimationBootstrap.ConfigureProviders(Av.Animation.Runtime.ValueDurations.IDurationProvider,Av.Animation.Runtime.ValueDurations.IValueResolver,Av.Animation.Runtime.Adapters.IElevationApplier,Av.Animation.Runtime.Easing.IEasingRegistry,Av.Animation.Runtime.ValueDurations.IFallbackPolicy,Av.Animation.Runtime.ValueDurations.IExpressionValueResolver,Av.Animation.Runtime.Options.AnimationOptions) 替换。 |
| `ElevationApplier` | `IElevationApplier` | get; set | 高程应用者：把高程值落到阴影。可经 Av.Animation.AnimationBootstrap.ConfigureProviders(Av.Animation.Runtime.ValueDurations.IDurationProvider,Av.Animation.Runtime.ValueDurations.IValueResolver,Av.Animation.Runtime.Adapters.IElevationApplier,Av.Animation.Runtime.Easing.IEasingRegistry,Av.Animation.Runtime.ValueDurations.IFallbackPolicy,Av.Animation.Runtime.ValueDurations.IExpressionValueResolver,Av.Animation.Runtime.Options.AnimationOptions) 替换。 |
| `EasingRegistry` | `IEasingRegistry` | get; set | 缓动注册表：可用 `AddOrReplace` 注册自定义曲线。 |
| `FallbackPolicy` | `IFallbackPolicy` | get; set | 兜底策略：资源缺失时的取值回退规则。 |
| `ExpressionResolver` | `IExpressionValueResolver` | get; set | 表达式取值解析器：处理取值令牌中的表达式。 |
| `Options` | `AnimationOptions` | get; set | 运行时选项（冲突策略、混合模式、运动缩放等）。 |
| `IsInitialized` | `bool` | get | 是否已完成初始化。 |
| `Issues` | `IReadOnlyList<ParseIssue>` | get | 最近一次解析发现的问题（错误 / 警告 / 缺失资源等）。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `InitializeFromResources(ResourceDictionary resources, AnimationOptions options)` | `void` | 从 Application.Current.Resources 读取 Av.Transition.* 资源进行初始化。 主题切换后调用此方法可让动画系统自动使用新主题的运动配置。 |
| `SetMotionScale(double scale)` | `void` | 设置动画运动缩放 (0=禁用, 1=正常)。同步更新 ThemeManager 和内部 DurationProvider。 |
| `Initialize(IEnumerable<string> transitionLines, Action<IEasingRegistry> configureEasings, AnimationOptions options)` | `void` | 【调试 / 测试用】直接用 DSL 行初始化（每行形如 `Button.Press=Scale:Button.Press:Linear`）。 已初始化时直接返回；正式路径请用 Av.Animation.AnimationBootstrap.InitializeFromKeys(System.String,Avalonia.Controls.ResourceDictionary,System.Action{Av.Animation.Runtime.Easing.IEasingRegistry},Av.Animation.Runtime.Options.AnimationOptions)。 |
| `InitializeFromKeys(string keysTomlPath, ResourceDictionary targetResources, Action<IEasingRegistry> configureEasings, AnimationOptions options)` | `void` | 正式初始化路径：从 keys.toml（含 `#include` 展开）构建过渡与动画资源后初始化。 文件不存在抛 System.IO.FileNotFoundException；已初始化时直接返回。 |
| `ReinitializeFromKeys(string keysTomlPath, ResourceDictionary targetResources, Action<IEasingRegistry> reconfigureEasings, AnimationOptions options)` | `void` | 重新从 keys.toml 构建并覆盖注册表（不检查是否已初始化）。主题热重载 / 主题切换后用它刷新。 |
| `Reinitialize(IEnumerable<string> transitionLines, Action<IEasingRegistry> reconfigureEasings, AnimationOptions options)` | `void` | 用 DSL 行重新加载注册表（不检查是否已初始化）。 |
| `ConfigureProviders(IDurationProvider duration, IValueResolver value, IElevationApplier elevation, IEasingRegistry easingRegistry, IFallbackPolicy fallback, IExpressionValueResolver expression, AnimationOptions options)` | `void` | 替换扩展点提供者：传 `null` 的参数保持原值不变。 |
| `EnableAutoReload(string directory, string searchPattern, int debounceMs)` | `void` | 开启 DSL 文件热重载：监视目录下匹配文件的增改删，去抖后重新加载。目录不存在时直接返回。 |
| `Shutdown()` | `void` | 关闭动画系统：取消主题变更订阅、释放文件监视与去抖计时器、停止服务与时间源， 并清空注册表/解析器、复位初始化状态（应用退出时调用）。 |


## `Av.Animation.AnimationResourceBuilder`

> 类 · 静态类

动画资源构建器：将 TokenGraph 中的动画类字面量令牌（Duration/Easing/Transition 等）发射到指定的资源字典。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Emit(TokenGraph graph, ResourceDictionary dict)` | `void` | Emit into a provided ResourceDictionary. |


## `Av.Animation.Behaviors.ScaleTransitionBehavior`

> 类 · 继承自 `Avalonia.AvaloniaObject`

缩放过渡行为（早期精简版）：只订阅指针按下 / 抬起，按固定名播放过渡，不做悬停、不解析目标 PART（动画直接作用在挂载控件本身）。 TransitionBehavior 已覆盖其能力（并支持悬停、目标 PART、水波纹等），本类在当前代码库中无内部使用，保留供外部引用兼容。

**备注**

同一控件上若同时启用了 TransitionBehavior，本行为会自动让位（两个行为都订阅了指针事件， 否则一次点击会播两遍）；单独使用本行为时行为不变（只响应按下/抬起，不响应悬停）。

| 方法 | 返回 | 说明 |
|---|---|---|
| `GetIsEnabled(Control c)` | `bool` | 读取 ScaleTransitionBehavior.IsEnabledProperty 附加属性值；未设置时为 `false`。 |
| `SetIsEnabled(Control c, bool v)` | `void` | 写入 ScaleTransitionBehavior.IsEnabledProperty 附加属性值。立即生效：置 `true` 时订阅指针按下（Tunnel）与抬起（Tunnel\|Bubble），置 `false` 时移除订阅。 |
| `GetPressTransitionName(Control c)` | `string` | 读取 ScaleTransitionBehavior.PressTransitionNameProperty 附加属性值；为 `null` 时按下回落到 `"Button.Press"`。 |
| `SetPressTransitionName(Control c, string v)` | `void` | 写入 ScaleTransitionBehavior.PressTransitionNameProperty 附加属性值（置 `null` 恢复默认 `"Button.Press"`）。 |
| `GetReleaseTransitionName(Control c)` | `string` | 读取 ScaleTransitionBehavior.ReleaseTransitionNameProperty 附加属性值；为 `null` 时抬起回落到 `"Button.Release"`。 |
| `SetReleaseTransitionName(Control c, string v)` | `void` | 写入 ScaleTransitionBehavior.ReleaseTransitionNameProperty 附加属性值（置 `null` 恢复默认 `"Button.Release"`）。 |

**依赖属性字段**（3 个，均与同名属性一一对应）：`IsEnabledProperty`、`PressTransitionNameProperty`、`ReleaseTransitionNameProperty`


## `Av.Animation.Behaviors.TransitionBehavior`

> 类 · 继承自 `Avalonia.AvaloniaObject`

过渡行为：把指针交互（按下 / 抬起 / 悬停进出）映射到具名过渡，作为附加属性挂在任意 Avalonia.Controls.Control 上即可生效，无需改动控件自身的模板或代码。

**备注**

各过渡名可以省略：省略时按 `{Scope}.{Press|Release|Hover|HoverLeave}` 推断（TransitionBehavior.ScopeProperty 默认 `Button`）。 动画作用目标默认是 TransitionBehavior.TargetNameProperty 指定的 PART（默认 `PART_TransformHost`）， 找不到或控件没有 NameScope 时回退到挂载控件本身；也可用 TransitionBehavior.TargetElementProperty 显式指定。 抬起时若没有匹配的 Release 过渡，会退化为"从当前缩放值回弹到 1"的临时动画。

**示例**

```
            <av:AvButton av:TransitionBehavior.IsEnabled="True"
                          av:TransitionBehavior.Scope="Button"
                          av:TransitionBehavior.PressName="Button.Press"
                          av:TransitionBehavior.ReleaseName="Button.Release"
                          av:TransitionBehavior.HoverEnterName="Button.Hover"
                          av:TransitionBehavior.HoverLeaveName="Button.HoverLeave" />
            
```

| 方法 | 返回 | 说明 |
|---|---|---|
| `GetIsEnabled(Control c)` | `bool` | 读取 TransitionBehavior.IsEnabledProperty 附加属性值；未设置时为 `false`（即默认不接管指针事件）。 |
| `SetIsEnabled(Control c, bool v)` | `void` | 写入 TransitionBehavior.IsEnabledProperty 附加属性值。立即生效：置 `true` 时订阅指针事件（按下走 Tunnel、抬起走 Tunnel\|Bubble、进入/离开走 Direct），置 `false` 时移除这些订阅。 |
| `GetScope(Control c)` | `string` | 读取 TransitionBehavior.ScopeProperty 附加属性值；未设置时为 `null`（运行时按 `"Button"` 推断过渡名）。 |
| `SetScope(Control c, string v)` | `void` | 写入 TransitionBehavior.ScopeProperty 附加属性值。各过渡名在下一次指针事件时重新推断，因此运行期改动无需重新订阅。 |
| `GetPressName(Control c)` | `string` | 读取 TransitionBehavior.PressNameProperty 附加属性值；为 `null` 时按下事件按 `{Scope}.Press` 推断。 |
| `SetPressName(Control c, string v)` | `void` | 写入 TransitionBehavior.PressNameProperty 附加属性值（置 `null` 恢复按 `{Scope}.Press` 推断）。 |
| `GetReleaseName(Control c)` | `string` | 读取 TransitionBehavior.ReleaseNameProperty 附加属性值；为 `null` 时抬起事件按 `{Scope}.Release` 推断。 |
| `SetReleaseName(Control c, string v)` | `void` | 写入 TransitionBehavior.ReleaseNameProperty 附加属性值（置 `null` 恢复按 `{Scope}.Release` 推断）。 |
| `GetHoverEnterName(Control c)` | `string` | 读取 TransitionBehavior.HoverEnterNameProperty 附加属性值；为 `null` 时指针进入按 `{Scope}.Hover` 推断。 |
| `SetHoverEnterName(Control c, string v)` | `void` | 写入 TransitionBehavior.HoverEnterNameProperty 附加属性值（置 `null` 恢复按 `{Scope}.Hover` 推断）。 |
| `GetHoverLeaveName(Control c)` | `string` | 读取 TransitionBehavior.HoverLeaveNameProperty 附加属性值；为 `null` 时指针离开按 `{Scope}.HoverLeave` 推断。 |
| `SetHoverLeaveName(Control c, string v)` | `void` | 写入 TransitionBehavior.HoverLeaveNameProperty 附加属性值（置 `null` 恢复按 `{Scope}.HoverLeave` 推断）。 |
| `GetTargetName(Control c)` | `string` | 读取 TransitionBehavior.TargetNameProperty 附加属性值；未设置时为 `"PART_TransformHost"`（在挂载控件的 NameScope 里找这个 PART 作为动画目标）。 |
| `SetTargetName(Control c, string v)` | `void` | 写入 TransitionBehavior.TargetNameProperty 附加属性值。下一次指针事件才重新解析目标；置空字符串或 `null` 时目标回退为挂载控件本身。 |
| `GetTargetElement(Control c)` | `Control` | 读取 TransitionBehavior.TargetElementProperty 附加属性值；未设置时为 `null`（此时才去按 TransitionBehavior.TargetNameProperty 解析 PART）。 |
| `SetTargetElement(Control c, Control v)` | `void` | 写入 TransitionBehavior.TargetElementProperty 附加属性值。非 `null` 时优先于TransitionBehavior.TargetNameProperty（不再查找 PART）。 |
| `GetConflictPolicy(Control c)` | `AnimationConflictPolicy` | 读取 TransitionBehavior.ConflictPolicyProperty 附加属性值；未设置时为 Runner.AnimationConflictPolicy.ReplaceSameKind。 |
| `SetConflictPolicy(Control c, AnimationConflictPolicy v)` | `void` | 写入 TransitionBehavior.ConflictPolicyProperty 附加属性值（下一次播放动画时生效；已在播的动画不受影响）。 |
| `GetRippleName(Control c)` | `string` | 读取 TransitionBehavior.RippleNameProperty 附加属性值；为 `null` 时按下不播放水波纹（该名不参与推断）。 |
| `SetRippleName(Control c, string v)` | `void` | 写入 TransitionBehavior.RippleNameProperty 附加属性值；置为 `null` 即关闭按下水波纹。 |
| `GetWaveName(Control c)` | `string` | 读取 TransitionBehavior.WaveNameProperty 附加属性值；为 `null` 时指针进入不播放波形过渡（该名不参与推断）。 |
| `SetWaveName(Control c, string v)` | `void` | 写入 TransitionBehavior.WaveNameProperty 附加属性值；置为 `null` 即关闭进入波形。 |

**依赖属性字段**（11 个，均与同名属性一一对应）：`IsEnabledProperty`、`ScopeProperty`、`PressNameProperty`、`ReleaseNameProperty`、`HoverEnterNameProperty`、`HoverLeaveNameProperty`、`TargetNameProperty`、`TargetElementProperty`、`ConflictPolicyProperty`、`RippleNameProperty`、`WaveNameProperty`


## `Av.Animation.Core.Diagnostics.IDiagnosticsSource`

> 接口

诊断问题来源：任何能提供一份问题清单的组件（解析器、运行器等）都可实现它， 使诊断窗口 / 测试能统一拉取问题而不必知道具体实现类型。

**备注**

当前仓库内既没有实现者也没有消费者——`TransitionParser` 虽有同名 `Issues` 属性但并未声明实现本接口， 诊断窗口直接读 `AnimationBootstrap.Issues` 与 `IAnimationService.GetActive`。本接口属预留扩展点。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Issues` | `IReadOnlyList<ParseIssue>` | get | 当前累计的问题清单（解析期 + 运行期，追加顺序）。只读视图，随新问题追加而变化；实现不得返回 `null`，无问题时返回空列表。 |


## `Av.Animation.Core.Model.TransitionDescriptor`

> 记录（record）

一个具名过渡的完整描述：若干并行编组构成一次过渡。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Name` | `string` | get; set | 过渡名（播放时用它查找，如 `Button.Press`）。 |
| `Groups` | `IReadOnlyList<TransitionStepGroup>` | get; set | 并行编组序列（组间按顺序播放）。 |


## `Av.Animation.Core.Model.TransitionDescriptorFactory`

> 类 · 静态类

构造 Model.TransitionDescriptor 的便捷工厂。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Single(string name, TransitionStep step)` | `TransitionDescriptor` | 用单个步骤构造一个只含一个编组的过渡描述。 |


## `Av.Animation.Core.Model.TransitionKeyframe`

> 记录（record）

关键帧：在 Progress（0~1）处取 Value，可带各通道值与曲线键。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Progress` | `double` | get; set | 时间轴位置（0~1）。 |
| `Value` | `double` | get; set | 该位置的目标值。 |
| `Channels` | `double[]` | get; set | 多通道值（如颜色的 RGBA 分量）；单值动画为 `null`。 |
| `CurveKey` | `string` | get; set | 该关键帧之后使用的缓动曲线键；`null` 表示沿用步骤的 Model.TransitionStep.EasingKey。 |


## `Av.Animation.Core.Model.TransitionKind`

> 枚举

动画种类（对目标属性/视觉通道的一次过渡）。每种可播放的种类都有对应的适配器实现。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Scale` | 0 | 整体缩放。 |
| `ScaleX` | 1 | X 轴缩放。 |
| `ScaleY` | 2 | Y 轴缩放。 |
| `Elevation` | 3 | 高程（阴影抬升）。 |
| `Opacity` | 4 | 透明度。 |
| `Color` | 5 | 颜色。 |
| `Translate` | 6 | 整体平移。 |
| `TranslateX` | 7 | X 轴平移。 |
| `TranslateY` | 8 | Y 轴平移。 |
| `Rotate` | 9 | 旋转。 |
| `Margin` | 10 | 外边距。 |
| `CornerRadius` | 11 | 圆角。 |
| `Ripple` | 12 | 水波纹（点按反馈）。 |
| `Pulsate` | 13 | 脉冲（呼吸/加载态）。 |
| `Delay` | 14 | 【占位未实现】延迟。 |
| `Repeat` | 15 | 【占位未实现】重复。 |
| `Keyframe` | 16 | 【占位未实现】关键帧（关键帧本身用 Model.TransitionStep.Keyframes 表达）。 |
| `Curve` | 17 | 【占位未实现】缓动曲线。 |
| `Stagger` | 18 | 【占位未实现】错峰（错峰用 Model.TransitionStep.StaggerIndex 表达）。 |
| `Group` | 19 | 【占位未实现】编组（并行编组用 Model.TransitionStepGroup 表达）。 |


## `Av.Animation.Core.Model.TransitionStep`

> 记录（record）

一个动画步骤：对单个属性/种类的一次过渡。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Kind` | `TransitionKind` | get; set | 动画种类。 |
| `DurationKey` | `string` | get; set | 时长令牌键（如 `Av.Duration.Button.Press`）。 |
| `EasingKey` | `string` | get; set | 缓动曲线键。 |
| `ValueKey` | `string` | get; set | 取值来源令牌键；`null` 时用 ExplicitFrom/ExplicitTo。 |
| `ExplicitFrom` | `double?` | get; set | 显式起始值（覆盖取值令牌）。 |
| `ExplicitTo` | `double?` | get; set | 显式结束值（覆盖取值令牌）。 |
| `Keyframes` | `IReadOnlyList<TransitionKeyframe>` | get; set | 关键帧序列；非空时按关键帧取值。 |
| `DelayMs` | `int?` | get; set | 本步骤延迟（毫秒）。 |
| `RepeatCount` | `int?` | get; set | 重复次数；`-1` 表示无限循环。 |
| `StaggerIndex` | `int?` | get; set | 错峰序号（同一编组内按此序号依次错开启动）。 |
| `CurveKey` | `string` | get; set | 整段使用的曲线键（关键帧未单独指定时生效）。 |
| `Channels` | `double[]` | get; set | 多通道目标值（如颜色分量）。 |


## `Av.Animation.Core.Model.TransitionStepGroup`

> 记录（record）

并行编组：组内多个步骤同时（或按错峰）播放。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Steps` | `IReadOnlyList<TransitionStep>` | get; set | 组内步骤。 |
| `GroupDelayMs` | `int?` | get; set | 整组延迟（毫秒）。 |
| `GroupRepeat` | `int?` | get; set | 整组重复次数；`-1` 表示无限循环。 |
| `GroupStaggerStride` | `int?` | get; set | 错峰步进（毫秒），配合步骤的 Model.TransitionStep.StaggerIndex 使用。 |


## `Av.Animation.Core.Parser.IssueCategory`

> 枚举

问题归类：便于诊断窗口按来源过滤，快速判断"该去改哪里"。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Parse` | 0 | DSL 语法解析失败（缺 `'='` 分隔符、链式组未加括号、关键帧格式非法、未知动画种类等）。 |
| `Runtime` | 1 | 运行时异常：解析某一行时抛出异常被捕获后记录（Parser.ParseIssue.Raw 为整行原文）。 |
| `MissingResource` | 2 | 取值（或时长）资源键在控件资源链中找不到，已改用兜底值继续播放。 |
| `Adapter` | 3 | 找不到能处理该动画种类的适配器，该步骤被跳过（同一过渡中的其他步骤照常播放）。 |
| `Expression` | 4 | 取值令牌里的 `expr(...)` 表达式求值失败。 |


## `Av.Animation.Core.Parser.IssueSeverity`

> 枚举

问题严重级别：决定解析/运行期对问题的处置——Parser.IssueSeverity.Error 会丢弃出问题的行或步骤，其余只记录、不影响播放。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Info` | 0 | 提示：不影响可用性，仅说明"发生了某事"（如某动画种类找不到适配器而跳过该步骤、水波纹宿主不可用）。 |
| `Warning` | 1 | 警告：仍继续执行，但结果可能与预期不符（如取值资源键缺失而改用兜底值、`expr(...)` 表达式求值失败）。 |
| `Error` | 2 | 错误：出问题的行/步骤不可用——解析失败的行不会生成描述符；运行期出现本级别问题时由调用方决定是否中断。 |


## `Av.Animation.Core.Parser.ParseIssue`

> 记录（record）

一条诊断问题（解析期或运行期），经 Parser.TransitionParser.AddIssue(Av.Animation.Core.Parser.ParseIssue) 汇总后由诊断窗口展示。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `SourceFile` | `string` | get; set | 来源标识。初始化/热重载路径为 `"inline"` / `"reinit"`，运行期上报为 `"runtime"` / `"runner"` / `"ripple"` 等；不是真实文件路径，不要据此读文件。 |
| `Line` | `int?` | get; set | 源行号（从 `1` 开始）；运行期上报的问题为 `null`。 |
| `Raw` | `string` | get; set | 原始文本片段：解析错误时是整行原文，资源/表达式类问题上是被引用的资源键或表达式原文。 |
| `Message` | `string` | get; set | 面向人的说明文字（英文，如 `"Missing '=' separator"`），诊断窗口直接展示。 |
| `Severity` | `IssueSeverity` | get; set | 严重级别，决定丢弃出问题的内容还是继续执行。 |
| `Category` | `IssueCategory` | get; set | 归类标签；省略时按解析类问题（Parser.IssueCategory.Parse）处理。 |


## `Av.Animation.Core.Parser.TransitionParser`

> 类

Parser supporting: - Simple: Name=Kind:Duration:Easing - Parallel: Name=[K1:Dur:Ease,K2:Dur:Ease] - Chain: Name=(K1:Dur:Ease)->(K2:Dur:Ease)->(...) - Mixed inside chain group (parentheses) multiple steps separated by comma (forward compatible) - ValueKey syntax (Kind:Dur:Easing@Resource.Key) - Keyframe placeholder syntax Kind:Dur:Easing{0=1,0.5=0.92,1=0.94} - Extended syntax: Kind:Duration:Easing:Delay:Repeat@ValueKey{kf}#CurveKey - Group attributes prefix: Name@group(delay=..,stagger=..,repeat=..)= [...] - Multi-channel keyframes:0=1|2|3|4 - Color keyframes (#RRGGBB/#AARRGGBB/rgb()) basic pass-through (stored as Channels with RGBA normalized0-1)

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Issues` | `IReadOnlyList<ParseIssue>` | get | 累计的问题清单（解析期 + 运行期）。只读视图，底层是同一个 `List`，后追加的问题立刻可见。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `AddIssue(ParseIssue issue)` | `void` | 追加一条诊断问题（供适配器 / 运行器在运行期上报）。直接 Append：不判重、不排序、无条数上限。 |
| `ParseLine(string line, string sourceFile, int lineNumber)` | `TransitionDescriptor` | 解析一行 DSL，得到一个过渡描述；空行与以 `'#'` 开头的注释行返回 `null` 且不记问题。 |
| `ParseLines(IEnumerable<string> lines, string sourceFile)` | `IReadOnlyList<TransitionDescriptor>` | 批量解析多行 DSL（初始化与热重载的入口），返回成功解析出的描述符列表——失败的行被跳过而不中断整批。 |


## `Av.Animation.Core.Registry.ITransitionRegistry`

> 接口

过渡描述符注册表：按名（或名前缀）查找可播放的过渡。 `IAnimationService.Play(target, transitionName, policy)` 只通过本接口按名取描述符， 因此替换实现即可改变"过渡从哪里来"（如从数据库/远程配置加载）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `All` | `IReadOnlyList<TransitionDescriptor>` | get | 全部已注册的过渡（实现定义的顺序；内置实现为注册/加载顺序）。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `TryGet(string name, TransitionDescriptor& descriptor)` | `bool` | 按名查找过渡描述。未命中返回 `false`（此时 descriptor 为 `null`）——调用方（如 `AnimationService.Play`）据此静默放弃播放，不抛异常。 |
| `GetByScope(string scopePrefix)` | `IReadOnlyList<TransitionDescriptor>` | 取名字以指定前缀开头的全部过渡（`StartsWith` 比较，区分大小写）。用于按控件系列（如 `"Button."`）批量取用或诊断枚举。无匹配时返回空列表。 |


## `Av.Animation.Core.Registry.InMemoryTransitionRegistry`

> 类

默认的内存注册表：字典（按名快速查找）+ 列表（保序枚举）双份存储，写入时同步维护两者。 非线程安全——只在初始化 / 热重载 / UI 线程上改动。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `All` | `IReadOnlyList<TransitionDescriptor>` | get | 全部已注册过渡，按注册/加载顺序。返回的是内部列表的只读视图：外部无法增删，但后续 Registry.InMemoryTransitionRegistry.Load(System.Collections.Generic.IEnumerable{Av.Animation.Core.Model.TransitionDescriptor}) / Registry.InMemoryTransitionRegistry.AddOrReplace(Av.Animation.Core.Model.TransitionDescriptor) 的结果会立即反映出来。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Load(IEnumerable<TransitionDescriptor> descriptors)` | `void` | 整体重建注册表：先清空，再按传入顺序载入。字典按 `Name` 保留最后一次定义，列表则逐个追加（同名会重复出现）。 |
| `AddOrReplace(TransitionDescriptor descriptor)` | `void` | 注册或替换一条过渡：同名已存在时原地替换（保留它在列表中的位置，不会挪到末尾），否则追加到列表末尾。字典始终指向最后一次写入的描述符。 |
| `TryGet(string name, TransitionDescriptor& descriptor)` | `bool` | 按名查找：字典查找，区分大小写（`Button.Press` 与 `button.press` 不是同一条）。未命中返回 `false` 且 descriptor 为 `null`。 |
| `GetByScope(string scopePrefix)` | `IReadOnlyList<TransitionDescriptor>` | 取名字以 scopePrefix 开头的全部过渡（`StartsWith`，区分大小写），返回新列表；数据来自列表而非字典，因此 Registry.InMemoryTransitionRegistry.Load(System.Collections.Generic.IEnumerable{Av.Animation.Core.Model.TransitionDescriptor}) 引入的同名重复项会各出现一次。 |


## `Av.Animation.Diagnostics.DiagnosticsWindow`

> 类 · 继承自 `Avalonia.Controls.Window`

动画诊断窗口（纯代码构建）：列出解析器问题与当前在播动画，并支持手动刷新与清空问题列表。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Issues` | `ObservableCollection<ParseIssue>` | get | 窗口展示的诊断问题集合（直接绑定内部 ListBox）。构造时与点 "Refresh" 时从 `AnimationBootstrap.Issues` 重新填充； 点 "Clear Issues" 只清空本集合，不会清除解析器里累计的问题清单。 |
| `Active` | `ObservableCollection<string>` | get | 当前在播动画的文本快照（每 300ms 刷新），每项形如 `描述名 [种类] 进度 起值->止值 Cur:当前值`。 仅用于人眼诊断：没初始化或没有动画时为空集合。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Dispose()` | `void` | 停止 300ms 的自动刷新定时器。窗口关闭时必须调用，否则定时器会一直持有本窗口（表现为泄漏）。 不取消任何动画，也不清空 DiagnosticsWindow.Issues / DiagnosticsWindow.Active；重复调用是幂等的。 |


## `Av.Animation.Runtime.Adapters.ColorAnimationAdapter`

> 类

颜色适配器（Model.TransitionKind.Color）：4 通道 RGBA，通道值归一化到 0~1（0=R、1=G、2=B、3=A）。 多通道路径把通道值拼成颜色写入；单通道路径把值当 0~1 进度，在 `ResolveRange` 记下的 From/To 之间逐字节插值。 写入目标由"属性名"决定：`Border` 直接设 `Background`/`BorderBrush` 属性，其他控件改写资源键 `BackgroundBrush`/`ForegroundBrush`/`BorderBrush`/`GlyphForeground`。

**备注**

终值来源（按优先级）：步骤的 `Channels`（显式 RGBA）→ `ValueKey` 资源色 （经 `AnimationBootstrap.ValueResolver.TryGetColor`，支持 `Color` / 纯色画刷 / 颜色字符串）→ 无 `ValueKey` 时按 `DurationKey` 拆出的 scope/state 依次探测 `Av.Color.{scope}.{state}Background|Foreground|BorderBrush|Glyph`。都取不到时终值退化为起点色（即不变色）， 且只在"显式给了 ValueKey"时记一条 MissingResource 警告。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `SupportsMultiChannel` | `bool` | get | 恒为 `true`：R/G/B/A 必须同步插值，否则会出现中间串色。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `CanHandle(TransitionKind kind, object target)` | `bool` | 仅处理 Model.TransitionKind.Color 且目标为 `Control`。 |
| `ChannelCount(object target, TransitionStep step)` | `int` | 固定返回 4（R、G、B、A，各归一化到 0~1）。 |
| `Capture(object target)` | `double` | 恒返回 `0`：单通道语义在本适配器里被"进度"占用（见 `Apply`），真正的颜色起点由 `CaptureChannels` 提供。 |
| `CaptureChannels(object target, TransitionStep step)` | `double[]` | 抓取目标当前颜色并拆成 `[R/255, G/255, B/255, A/255]`。属性名由 `step.ValueKey` 后缀推断（Background/Foreground/BorderBrush/Glyph，缺省 Background）； 无 `ValueKey` 时按 `DurationKey` 拆出的 scope/state 探测 `Av.Color.*` 资源来反推属性。 目标不是 `Control` 时返回 `[0,0,0,1]`（黑色不透明）；是对应属性上没有纯色画刷时该值为透明（`[0,0,0,0]`）。 |
| `Apply(object target, double value)` | `void` | 单通道回退：把 `value` 夹到 0~1 当进度，取出 `ResolveRange` 写进控件资源 `__color_anim_state_ColorAnimationAdapter` 的 (From, To, Property) 三元组做逐字节 ARGB 线性插值后写回属性。 没有状态记录时什么都不做；目标不是 `Control` 时同理。 |
| `ApplyChannels(object target, double[] values)` | `void` | 多通道路径：直接用通道值构造颜色（`R=values[0]`、`G=values[1]`、`B=values[2]`、`A=values[3]`，各乘 255 取整，通道值已被运行器插值好）并写回属性； 属性名优先取状态记录里的那个，没有状态记录时回退 `"Background"`。数组长度不足 4 或目标不是 `Control` 时静默忽略。 |
| `ResolveChannelRange(object target, TransitionStep step, IServiceProvider services)` | `ValueTuple<double[], double[]>` | 解算本次过渡的起止颜色通道：起点 = 目标当前颜色，终点 = 解析出的目标色（见类型备注的取值优先级）。 同时把 `(From, To, Property)` 记进控件资源 `__color_anim_state_ColorAnimationAdapter`，供单通道 `Apply` 复用。 目标不是 `Control` 时返回 `([0,0,0,1], [0,0,0,1])`。 |
| `ResolveRange(object target, TransitionStep step, IServiceProvider services)` | `ValueTuple<double, double>` | 返回的不是真实颜色区间，而是进度区间 `(0, 1)`——颜色插值走多通道路径，单通道只承载进度。 本方法的主要作用是把状态写进控件资源`__color_anim_state_ColorAnimationAdapter`（From=当前颜色、To=解析出的目标色、Property=推断出的属性名）， 供单通道 `Apply` 与 `ApplyChannels` 复用；起止颜色的解析规则见 Adapters.ColorAnimationAdapter.ResolveChannelRange(System.Object,Av.Animation.Core.Model.TransitionStep,System.IServiceProvider)。 给出 ValueKey 却找不到颜色资源时记一条 MissingResource 警告（终值退化为起点色）。目标不是 `Control` 时直接返回 `(0,1)`。 |


## `Av.Animation.Runtime.Adapters.CornerRadiusAnimationAdapter`

> 类

圆角适配器（Model.TransitionKind.CornerRadius）：目标必须是 `Border`（其他控件不适用），4 通道、单位像素， 通道顺序 TopLeft、TopRight、BottomRight、BottomLeft（与 `CornerRadius` 构造函数一致，注意四角顺序是"顺时针"而不是常见的左上/右上/左下/右下）。 只走多通道路径：`Apply` 是空实现（圆角没有单通道语义）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `SupportsMultiChannel` | `bool` | get | 恒为 `true`：四角一次写入，必须走通道插值。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `CanHandle(TransitionKind kind, object target)` | `bool` | 仅处理 Model.TransitionKind.CornerRadius 且目标为 `Border`（不是任意 Control）；落点为 `Border.CornerRadius`。 |
| `ChannelCount(object target, TransitionStep step)` | `int` | 固定返回 4（TopLeft、TopRight、BottomRight、BottomLeft）。 |
| `Capture(object target)` | `double` | 返回左上角圆角半径（像素）作为单通道代表值；目标不是 `Border` 时为 `0`。完整四值请看 `CaptureChannels`。 |
| `CaptureChannels(object target, TransitionStep step)` | `double[]` | 返回 `[TopLeft, TopRight, BottomRight, BottomLeft]`（像素）；目标不是 `Border` 时返回四个 `0`。 |
| `Apply(object target, double value)` | `void` | 空实现：圆角没有单通道语义，请走 `ApplyChannels`。 |
| `ApplyChannels(object target, double[] values)` | `void` | 用 `values[0..3]` 构造 `CornerRadius`（左上、右上、右下、左下）写入 `Border.CornerRadius`；目标不是 `Border` 或数组长度不足 4 时静默忽略。 |
| `ResolveChannelRange(object target, TransitionStep step, IServiceProvider services)` | `ValueTuple<double[], double[]>` | 起点 = 当前四角半径；终点按 `Channels`（显式四通道）→ `ValueKey`（资源向量，见 `IValueResolver.TryGetVector`： `double[]` / `CornerRadius` / `Thickness` / 分隔字符串，单值按四角同值铺开）→ `ExplicitTo`（标量，四角同值）依次解析； 都没有时终点 = 起点（即不动）。给了取值令牌却解析不到（含长度不符）时记一条 MissingResource 警告，不影响播放。 |
| `ResolveRange(object target, TransitionStep step, IServiceProvider services)` | `ValueTuple<double, double>` | 返回 `(左上, 左上)`——即当前左上角半径，不做任何资源解析（圆角的取值令牌只在多通道路径解析）。 运行器不会用本方法的返回值驱动插值（它只喂给 `GetActive` 诊断快照的 From/To），真正的写值走 `ApplyChannels`。 |


## `Av.Animation.Runtime.Adapters.DefaultElevationApplier`

> 类

默认高程应用者：把层级存进 `Control.Resources["__ElevationLevel"]`，不产生任何视觉变化， 仅保证同一控件上的高程动画有可读写的状态。需要真实阴影请经 `AnimationBootstrap.ConfigureProviders` 替换为自定义实现。

| 方法 | 返回 | 说明 |
|---|---|---|
| `SetLevel(Control control, double level)` | `void` | 把层级写入控件资源键 `"__ElevationLevel"`（覆盖旧值）。用资源字典而非附加属性，因此不参与样式与绑定。 |
| `GetLevel(Control control)` | `double` | 读取控件资源键 `"__ElevationLevel"`；缺失或值不是 `double`（如被其他实现存成了别的类型）时返回 `0`。 |


## `Av.Animation.Runtime.Adapters.ElevationAnimationAdapter`

> 类

高程（阴影层级）适配器（Model.TransitionKind.Elevation）：不直接操作视觉属性，而是把值交给 `AnimationBootstrap.ElevationApplier` 落地。 值是无量纲的"层级"，是否真的能看到阴影取决于替换的应用者实现（默认实现不渲染，见 Adapters.DefaultElevationApplier）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `SupportsMultiChannel` | `bool` | get | 恒为 `false`：高程是单一标量。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `CanHandle(TransitionKind kind, object target)` | `bool` | 仅处理 Model.TransitionKind.Elevation 且目标为 `Control`。 |
| `ChannelCount(object target, TransitionStep step)` | `int` | 固定返回 1。 |
| `CaptureChannels(object target, TransitionStep step)` | `double[]` | 返回长度为 1 的数组，唯一元素即 `Capture` 的结果（当前层级）。 |
| `ApplyChannels(object target, double[] values)` | `void` | 取 `values[0]` 转给单通道 `Apply`；空数组时什么都不做。 |
| `Capture(object target)` | `double` | 从 `ElevationApplier.GetLevel` 取当前层级；目标不是 `Control` 时返回兜底值 `FallbackPolicy.GetDefault(Elevation)`（=0）。 |
| `Apply(object target, double value)` | `void` | 调 `ElevationApplier.SetLevel` 写入层级（默认实现只是记在控件资源里）；目标不是 `Control` 时静默忽略。值不做钳制、也不做整数吸附。 |
| `ResolveRange(object target, TransitionStep step, IServiceProvider services)` | `ValueTuple<double, double>` | 起点取当前层级；终点按优先级解算：`step.ValueKey` 为 `expr(...)` 时求值（失败记 Expression 警告），否则当资源键； 未给 ValueKey 时按 `DurationKey` 末段推断 `Av.Double.{scope}.{Press\|Hover\|Release}Elevation`（scope 取首段）。 找不到资源时记 MissingResource 警告，并且若键里含 "Press" 则临时把终值兜底为 from + 2（保证按下有反馈），其余情况终值 = 起点（即不动）。 |


## `Av.Animation.Runtime.Adapters.IAnimationAdapter`

> 接口

动画适配器：把一种 Model.TransitionKind 的抽象进度落到目标对象的具体属性上 （透明度、变换、画刷、边距……）。扩展者新增动画种类时实现本接口，并把实例加入 `AnimationBootstrap` 的适配器列表即可被运行器采用。 每个步骤由 `AnimationRunner` 按注册顺序取第一个 Adapters.IAnimationAdapter.CanHandle(Av.Animation.Core.Model.TransitionKind,System.Object) 成立的适配器，故实现不应无条件返回 `true`。

**备注**

单通道路径

（

Adapters.IAnimationAdapter.SupportsMultiChannel

 为 

`false`

，或步骤没有通道数据）： 由 

Adapters.IAnimationAdapter.ResolveRange(System.Object,Av.Animation.Core.Model.TransitionStep,System.IServiceProvider)

 内部先调 

Adapters.IAnimationAdapter.Capture(System.Object)

 取起点并解算终点，运行器再逐帧调 

Adapters.IAnimationAdapter.Apply(System.Object,System.Double)

 写值。

多通道路径

（

Adapters.IAnimationAdapter.SupportsMultiChannel

 为 

`true`

）：运行器先问 

Adapters.IAnimationAdapter.ChannelCount(System.Object,Av.Animation.Core.Model.TransitionStep)

， 再调 

Adapters.IAnimationAdapter.ResolveChannelRange(System.Object,Av.Animation.Core.Model.TransitionStep,System.IServiceProvider)

 取各通道起止值（起点来自 

Adapters.IAnimationAdapter.CaptureChannels(System.Object,Av.Animation.Core.Model.TransitionStep)

），逐帧调 

Adapters.IAnimationAdapter.ApplyChannels(System.Object,System.Double[])

 一次性写入全部通道。 此时 

Adapters.IAnimationAdapter.Capture(System.Object)

/

Adapters.IAnimationAdapter.Apply(System.Object,System.Double)

仍须可用

（关键帧与冲突合并等路径会走单通道），通常实现为"第 0 通道代理"。

契约

：所有成员都在 UI 线程同步调用（由约 16ms 的帧定时器驱动），实现无需自行加锁； 但必须

幂等

（同一进度重复写值不得产生叠加效果）且

不得抛异常

——运行器不捕获异常，抛出会直接冒泡到 UI 线程帧回调。 需要报告问题请用 

`AnimationBootstrap.Parser?.AddIssue(...)`

，不要抛。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `SupportsMultiChannel` | `bool` | get | 是否启用多通道并行插值。为 `false` 时运行器只走 Adapters.IAnimationAdapter.Apply(System.Object,System.Double)，不会调用 Adapters.IAnimationAdapter.CaptureChannels(System.Object,Av.Animation.Core.Model.TransitionStep)/Adapters.IAnimationAdapter.ApplyChannels(System.Object,System.Double[])（两者仍须实现为第 0 通道的转发，以应对关键帧路径）。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `CanHandle(TransitionKind kind, object target)` | `bool` | 能否处理该种类与目标组合。目标类型不符时应返回 `false`（而非强转失败）；返回 `true` 即由本适配器独占该步骤。 |
| `Capture(object target)` | `double` | 读取目标当前值作为动画起点（单通道语义）。目标类型不符时返回该属性的中性值（透明度与缩放 `1`、角度与平移与高程 `0`），不得抛异常。 返回值只作为 `from` 使用，不会被回传给 Adapters.IAnimationAdapter.Apply(System.Object,System.Double)。 |
| `Apply(object target, double value)` | `void` | 把当前帧插值结果 `value` 写入目标（单通道语义）。每帧调用一次；实现应"按值赋值"而非累加，以保证幂等。 |
| `ResolveRange(object target, TransitionStep step, IServiceProvider services)` | `ValueTuple<double, double>` | 解算本次过渡的起止值并返回 `(from, to)`。起点一般来自 Adapters.IAnimationAdapter.Capture(System.Object)；终点按步骤的取值令牌（`ValueKey`，支持 `expr(...)` 表达式）或状态推断出的资源键解析，取不到时用 `AnimationBootstrap.FallbackPolicy` 的兜底值并向解析器记一条 `MissingResource` 警告。 仅当步骤同时给了 `ExplicitFrom` 与 `ExplicitTo` 时，运行器才会跳过本方法。 |
| `ChannelCount(object target, TransitionStep step)` | `int` | 本次步骤要插值的通道数（颜色为 4：R/G/B/A；外边距与圆角为 4）。仅在 Adapters.IAnimationAdapter.SupportsMultiChannel 为 `true` 时被调用，返回长度须与 Adapters.IAnimationAdapter.CaptureChannels(System.Object,Av.Animation.Core.Model.TransitionStep) 的输出一致。 |
| `CaptureChannels(object target, TransitionStep step)` | `double[]` | 抓取目标当前的各通道值作为起点。仅在 Adapters.IAnimationAdapter.SupportsMultiChannel 为 `true` 时被调用；运行器把它当作起点多次读取（终点由 Adapters.IAnimationAdapter.ResolveChannelRange(System.Object,Av.Animation.Core.Model.TransitionStep,System.IServiceProvider) 解算，步骤自带关键帧时再被末帧覆盖），因此实现不要返回 null，也不要在返回后继续改写同一数组。 |
| `ApplyChannels(object target, double[] values)` | `void` | 一次性写入全部通道值（运行器已完成插值）。数组长度不足或目标类型不符时应静默忽略，不得抛出。 |
| `ResolveChannelRange(object target, TransitionStep step, IServiceProvider services)` | `ValueTuple<double[], double[]>` | 解算多通道插值的起止值 `(from, to)`（多通道路径专用）。起点一般取自 Adapters.IAnimationAdapter.CaptureChannels(System.Object,Av.Animation.Core.Model.TransitionStep)， 终点由实现自行解析（步骤的 Model.TransitionStep.Channels 显式通道值、Model.TransitionStep.ValueKey 资源向量， 或按 Model.TransitionStep.DurationKey 推断的资源键）；步骤自带关键帧时运行器仍会用末帧覆盖 `to`。 |


## `Av.Animation.Runtime.Adapters.IElevationApplier`

> 接口

高程应用者：把"高程层级"落到具体视觉（阴影 / 描边 / 发光等）。替换 `AnimationBootstrap.ElevationApplier` 即可让高程动画产生真实效果； 默认实现只把值原样记在控件资源里，本身不渲染任何东西。

| 方法 | 返回 | 说明 |
|---|---|---|
| `SetLevel(Control control, double level)` | `void` | 记录 / 应用目标控件的高程层级。适配器每帧调用一次（UI 线程），实现应幂等且不得抛异常；层级是无量纲值（不是像素），可以为负。 |
| `GetLevel(Control control)` | `double` | 读取控件当前高程层级，作为下一次高程动画的起点。从未设置过时返回 `0`；不得抛异常。 |


## `Av.Animation.Runtime.Adapters.MarginAnimationAdapter`

> 类

外边距适配器（Model.TransitionKind.Margin）：4 通道、单位像素，通道顺序为 Left、Top、Right、Bottom（即 `Thickness(左, 上, 右, 下)` 的构造顺序）。 只走多通道路径：`Apply` 是空实现（外边距没有单通道语义）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `SupportsMultiChannel` | `bool` | get | 恒为 `true`：四个方向一次写入，必须走通道插值。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `CanHandle(TransitionKind kind, object target)` | `bool` | 仅处理 Model.TransitionKind.Margin 且目标为 `Control`；落点为 `Control.Margin`。 |
| `ChannelCount(object target, TransitionStep step)` | `int` | 固定返回 4（Left、Top、Right、Bottom）。 |
| `Capture(object target)` | `double` | 返回左外边距（像素）作为单通道代表值；目标不是 `Control` 时为 `0`。完整四值请看 `CaptureChannels`。 |
| `CaptureChannels(object target, TransitionStep step)` | `double[]` | 返回 `[Left, Top, Right, Bottom]`（像素）；目标不是 `Control` 时返回四个 `0`。 |
| `Apply(object target, double value)` | `void` | 空实现：外边距没有单通道语义，请走 `ApplyChannels`。 |
| `ApplyChannels(object target, double[] values)` | `void` | 用 `values[0..3]` 构造 `Thickness`（左、上、右、下）写入 `Control.Margin`；目标不是 `Control` 或数组长度不足 4 时静默忽略。 |
| `ResolveChannelRange(object target, TransitionStep step, IServiceProvider services)` | `ValueTuple<double[], double[]>` | 起点 = 当前外边距四值；终点按 `Channels`（显式四通道）→ `ValueKey`（资源向量，见 `IValueResolver.TryGetVector`： `double[]` / `Thickness` / `CornerRadius` / 分隔字符串，单值按四边同值铺开）→ `ExplicitTo`（标量，四边同值）依次解析； 都没有时终点 = 起点（即不动）。给了取值令牌却解析不到（含长度不符）时记一条 MissingResource 警告，不影响播放。 |
| `ResolveRange(object target, TransitionStep step, IServiceProvider services)` | `ValueTuple<double, double>` | 返回 `(左, 左)`——即当前外边距的左值，不做任何资源解析（外边距的取值令牌只在多通道路径解析）。 运行器不会用本方法的返回值驱动插值（它只喂给 `GetActive` 诊断快照的 From/To），真正的写值走 `ApplyChannels`。 |


## `Av.Animation.Runtime.Adapters.OpacityAnimationAdapter`

> 类

透明度适配器：把进度写成 `Control.Opacity`。值语义是 0~1 的绝对透明度（0 全透明、1 不透明），实现不做钳制。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `SupportsMultiChannel` | `bool` | get | 恒为 `false`：透明度是单一标量，无需多通道。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `CanHandle(TransitionKind kind, object target)` | `bool` | 仅处理 Model.TransitionKind.Opacity 且目标为 `Control`；落点为 `Control.Opacity`。 |
| `ChannelCount(object target, TransitionStep step)` | `int` | 固定返回 1（透明度只有一个通道）。 |
| `CaptureChannels(object target, TransitionStep step)` | `double[]` | 返回长度为 1 的数组，唯一元素即 `Capture` 的结果，供运行器的通道路径读取。 |
| `ApplyChannels(object target, double[] values)` | `void` | 取 `values[0]` 转给单通道 `Apply`；空数组时什么都不做。 |
| `Capture(object target)` | `double` | 读取当前 `Control.Opacity` 作为起点；目标不是 `Control` 时返回 `1`（不透明，即无效果的中性值）。 |
| `Apply(object target, double value)` | `void` | 直接赋值 `Control.Opacity`；目标不是 `Control` 时静默忽略。值不做钳制，越界值会原样写入属性。 |
| `ResolveRange(object target, TransitionStep step, IServiceProvider services)` | `ValueTuple<double, double>` | 起点取当前透明度；终点按优先级解算：`step.ValueKey` 形如 `expr(...)` 时求值（失败记 Expression 警告），否则把它当资源键； 未给 ValueKey 时按 `DurationKey` 推断——末段为 `Hover` 则用资源键 `Av.Double.{scope}.HoverOpacity`（scope 取 DurationKey 首段）。 都没命中时使用兜底值 `FallbackPolicy.GetDefault(Opacity)`（=1），并在"给了键却找不到资源"时记一条 MissingResource 警告。 |


## `Av.Animation.Runtime.Adapters.PulsateAnimationAdapter`

> 类

脉冲（呼吸 / 加载态）适配器（Model.TransitionKind.Pulsate）：直接改 `Control.Opacity`，在"低透明度 ↔ 高透明度"之间来回， 配合步骤的 `RepeatCount = -1`（无限）即可做出循环呼吸效果。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `SupportsMultiChannel` | `bool` | get | 恒为 `false`：只有一个透明度标量。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `CanHandle(TransitionKind kind, object target)` | `bool` | 仅处理 Model.TransitionKind.Pulsate 且目标为 `Control`。 |
| `ChannelCount(object target, TransitionStep step)` | `int` | 固定返回 1。 |
| `CaptureChannels(object target, TransitionStep step)` | `double[]` | 返回长度为 1 的数组，唯一元素即 `Capture` 的结果（当前透明度）。 |
| `ApplyChannels(object target, double[] values)` | `void` | 取 `values[0]` 转给单通道 `Apply`；空数组时什么都不做。 |
| `Capture(object target)` | `double` | 返回当前 `Control.Opacity`；目标不是 `Control` 时为 `1`。 注意：`ResolveRange` 并不使用本值作为起点（脉冲的起点默认取 1.0），它只在运行器需要统一口径时被调用。 |
| `ResolveRange(object target, TransitionStep step, IServiceProvider services)` | `ValueTuple<double, double>` | 起点 = `step.ExplicitFrom ?? 1.0`（不读当前透明度）；终点 = `step.ExplicitTo ??` 低透明度资源值。 低透明度资源键按 `DurationKey` 首段（键形如 `{scope}.{state}` 时）推断为 `Av.Double.{scope}.LoadingPulsateOpacityLow`， 取不到时回落到 `Av.Double.Button.LoadingPulsateOpacityLow`，仍取不到则兜底 `0.4`。目标不是 `Control` 时返回 `(1,1)`。 |
| `Apply(object target, double value)` | `void` | 直接赋值 `Control.Opacity`；值为 `NaN` 时忽略本帧（避免把属性写坏）；目标不是 `Control` 时静默忽略。值不做钳制。 |


## `Av.Animation.Runtime.Adapters.RippleAnimationAdapter`

> 类

水波纹适配器（Model.TransitionKind.Ripple）：把值当 0~1 进度（不是属性值），在目标控件内容之上叠一个 `Canvas` 和一个 `Ellipse`， 随进度放大并淡出，进度到 1 时移除椭圆。填充色取资源 `Av.Color.{Scope}.RippleFill`（Scope 来自 `TransitionBehavior.Scope`，缺省 `"Button"`），取不到时用白色 0.35 透明。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `SupportsMultiChannel` | `bool` | get | 恒为 `false`：水波纹没有可插值的属性通道，只用单一进度驱动视觉效果。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `CanHandle(TransitionKind kind, object target)` | `bool` | 仅处理 Model.TransitionKind.Ripple 且目标为 `Control`。 |
| `ChannelCount(object target, TransitionStep step)` | `int` | 固定返回 1（进度通道）。 |
| `CaptureChannels(object target, TransitionStep step)` | `double[]` | 返回长度为 1 的数组，唯一元素即 `Capture` 的结果（恒为 `0`）。 |
| `ApplyChannels(object target, double[] values)` | `void` | 取 `values[0]` 转给单通道 `Apply`；空数组时什么都不做。 |
| `Capture(object target)` | `double` | 恒返回 `0`——水波纹没有"当前值"，它是纯视觉特效，值语义是进度。 |
| `ResolveRange(object target, TransitionStep step, IServiceProvider services)` | `ValueTuple<double, double>` | 恒返回 `(0, 1)`：值语义是进度而非属性区间，因此不做任何资源解析。 |
| `Apply(object target, double value)` | `void` | 把 `value` 当进度（夹到 0~1）绘制一帧波纹：复用宿主中 Tag 为 `"__ripple_elem"` 的 `Ellipse`，半径 = max(控件宽, 高) × 进度、在 Canvas 中居中，不透明度 = 填充色不透明度 × (1 − 进度)，进度 ≥ 1 时把椭圆移出宿主。 |


## `Av.Animation.Runtime.Adapters.RotateAnimationAdapter`

> 类

绕 Z 轴旋转适配器（Model.TransitionKind.Rotate）：值单位为度（正数顺时针，标准数学正方向由渲染坐标系决定），写到 RenderTransform 上的 `RotateTransform.Angle`；找不到时会自动创建（已有其他变换会被包进 `TransformGroup` 保留）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `SupportsMultiChannel` | `bool` | get | 恒为 `false`：旋转是单一标量（Z 轴角度）。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `CanHandle(TransitionKind kind, object target)` | `bool` | 仅处理 Model.TransitionKind.Rotate 且目标为 `Control`。 |
| `ChannelCount(object target, TransitionStep step)` | `int` | 固定返回 1。 |
| `CaptureChannels(object target, TransitionStep step)` | `double[]` | 返回长度为 1 的数组，唯一元素即 `Capture` 的结果（当前角度）。 |
| `ApplyChannels(object target, double[] values)` | `void` | 取 `values[0]` 转给单通道 `Apply`；空数组时什么都不做。 |
| `Capture(object target)` | `double` | 返回当前旋转角度（度）；目标不是 `Control` 或没有旋转变换时返回 `0`。 |
| `Apply(object target, double value)` | `void` | 把角度（度）写入 `RotateTransform.Angle`；找不到旋转变换时会自动创建；目标不是 `Control` 时静默忽略。值不做钳制，可取负值或超过 360。 |
| `ResolveRange(object target, TransitionStep step, IServiceProvider services)` | `ValueTuple<double, double>` | 起点取当前角度（度）；终点按优先级解算：`step.ValueKey` 为 `expr(...)` 时求值（失败记 Expression 警告），否则当资源键； 未给 ValueKey 时按 `DurationKey` 末段推断 `Av.Double.{scope}.{Press\|Hover\|Release}Rotate`（scope 取首段）。 本适配器不参与兜底策略，终值默认为 `0`（转回正位）；给了键却找不到资源时记 MissingResource 警告。 |


## `Av.Animation.Runtime.Adapters.ScaleAnimationAdapter`

> 类

整体缩放适配器：把同一个值同时写到 RenderTransform 上的 `ScaleTransform.ScaleX` 与 `ScaleY`。1 = 原始大小；找不到缩放变换时会自动创建（已有的其他变换会被包进 `TransformGroup` 保留）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `SupportsMultiChannel` | `bool` | get | 恒为 `false`：X/Y 由同一个标量驱动，无需多通道。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `CanHandle(TransitionKind kind, object target)` | `bool` | 仅处理 Model.TransitionKind.Scale 且目标为 `Control`（即真正的"整体缩放"；单轴请用 Model.TransitionKind.ScaleX / Model.TransitionKind.ScaleY 对应的适配器）。 |
| `ChannelCount(object target, TransitionStep step)` | `int` | 固定返回 1。 |
| `CaptureChannels(object target, TransitionStep step)` | `double[]` | 返回长度为 1 的数组，唯一元素即 `Capture` 的结果（当前 ScaleX）。 |
| `ApplyChannels(object target, double[] values)` | `void` | 取 `values[0]` 转给单通道 `Apply`（X、Y 同时被设置）；空数组时什么都不做。 |
| `Capture(object target)` | `double` | 读取当前缩放值：先找 RenderTransform 上的 `ScaleTransform`，是 `TransformGroup` 时取其中第一个缩放变换，返回其 `ScaleX`；找不到（或目标不是 `Control`）返回 `1`。只读 X 轴，Y 轴被视作与 X 相同。 |
| `Apply(object target, double value)` | `void` | 把 `value` 同时写到 `ScaleX` 与 `ScaleY`。副作用：目标没有缩放变换时会新建一个并挂到 `RenderTransform`（已有其他变换则新建 `TransformGroup` 包住原变换再追加）；目标不是 `Control` 时静默忽略。值不做钳制，0 或负值会原样写入（负值即镜像翻转）。 |
| `ResolveRange(object target, TransitionStep step, IServiceProvider services)` | `ValueTuple<double, double>` | 起点取当前缩放值（无变换时为 1）；终点按优先级解算：`step.ValueKey` 为 `expr(...)` 时求值（失败记 Expression 警告），否则当资源键； 未给 ValueKey 时按 `DurationKey` 末段推断——`Press`/`Hover`/`Release` 分别对应 `Av.Double.{scope}.{PressScale\|HoverScale\|ReleaseScale}`（scope 取首段）。 都没命中时使用兜底值 `FallbackPolicy.GetDefault(Scale)`（=1，回到原始大小）；给了键却找不到资源时记 MissingResource 警告。 |


## `Av.Animation.Runtime.Adapters.ScaleXYAnimationAdapter`

> 类

单轴缩放适配器（Model.TransitionKind.ScaleX / Model.TransitionKind.ScaleY）：每个步骤只改一个轴。 轴向直接取自步骤种类（运行器经 Adapters.IStepAwareAnimationAdapter.ApplyWithStep(System.Object,System.Double,Av.Animation.Core.Model.TransitionStep) 把步骤传进来）， 不再把"当前轴"记在控件资源上——同一控件上并发的 X/Y 步骤因此不会互相覆盖。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `SupportsMultiChannel` | `bool` | get | 恒为 `false`：X/Y 是"先后独立"而非同一帧内的同步多通道插值。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `CanHandle(TransitionKind kind, object target)` | `bool` | 处理 Model.TransitionKind.ScaleX 与 Model.TransitionKind.ScaleY（目标须为 `Control`）。 |
| `ChannelCount(object target, TransitionStep step)` | `int` | 固定返回 1（一次只动一个轴）。 |
| `CaptureChannels(object target, TransitionStep step)` | `double[]` | 返回长度为 1 的数组，唯一元素即 `Capture` 的结果（当前 ScaleX，仅作代表值）。 |
| `ApplyChannels(object target, double[] values)` | `void` | 取 `values[0]` 转给单通道 `Apply`（两个轴一起赋值）；空数组时什么都不做。 |
| `Capture(object target)` | `double` | 返回当前 `ScaleX` 作为代表值（找不到 `ScaleTransform` 或目标不是 `Control` 时为 `1`）。Y 轴的真实起点由 `ResolveRange` 按轴单独读取。 |
| `Apply(object target, double value)` | `void` | 无步骤上下文时的回退：两个轴同时赋同一个值（等价于整体缩放）。运行器不会走这里—— 它优先调 Adapters.ScaleXYAnimationAdapter.ApplyWithStep(System.Object,System.Double,Av.Animation.Core.Model.TransitionStep)。找不到缩放变换时会自动创建；目标不是 `Control` 时静默忽略。 |
| `ApplyWithStep(object target, double value, TransitionStep step)` | `void` | 按 step 的种类只写对应轴（Model.TransitionKind.ScaleY → `ScaleY`，其余按 X 处理）； 找不到缩放变换时会自动创建；目标不是 `Control` 时静默忽略。值不做钳制。 |
| `ResolveRange(object target, TransitionStep step, IServiceProvider services)` | `ValueTuple<double, double>` | 起点按轴取当前值（ScaleY 步骤取 `ScaleY`，否则取 `ScaleX`）；终点按优先级解算：`step.ValueKey` 为 `expr(...)` 时求值（失败记 Expression 警告），否则当资源键； 未给 ValueKey 时按 `DurationKey` 末段与轴推断 `Av.Double.{scope}.{Press\|Hover\|Release}Scale{X\|Y}`（scope 取首段）。 本适配器不参与兜底策略，终值默认为 `1`（回到原始大小）；给了键却找不到资源时记 MissingResource 警告。 目标不是 `Control` 时直接返回 `(1,1)`。 |


## `Av.Animation.Runtime.Adapters.TranslateAnimationAdapter`

> 类

平移适配器（Model.TransitionKind.TranslateX / Model.TransitionKind.TranslateY）：值单位为像素，写到 RenderTransform 上的 `TranslateTransform.X/Y`；找不到时会自动创建。 轴向直接取自步骤种类（运行器经 Adapters.IStepAwareAnimationAdapter.ApplyWithStep(System.Object,System.Double,Av.Animation.Core.Model.TransitionStep) 把步骤传进来）， 不再把"当前轴"记在控件资源上——同一控件上并发的 X/Y 步骤因此不会互相覆盖。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `SupportsMultiChannel` | `bool` | get | 恒为 `false`：X/Y 按轴分别处理，不是同一帧内的同步多通道插值。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `CanHandle(TransitionKind kind, object target)` | `bool` | 处理 Model.TransitionKind.TranslateX 与 Model.TransitionKind.TranslateY（目标须为 `Control`）；不处理整体平移 Model.TransitionKind.Translate。 |
| `ChannelCount(object target, TransitionStep step)` | `int` | 固定返回 1（一次只动一个轴）。 |
| `CaptureChannels(object target, TransitionStep step)` | `double[]` | 返回长度为 1 的数组，唯一元素即 `Capture` 的结果（当前 X，仅作代表值）。 |
| `ApplyChannels(object target, double[] values)` | `void` | 取 `values[0]` 转给单通道 `Apply`（两个轴一起赋值）；空数组时什么都不做。 |
| `Capture(object target)` | `double` | 返回当前 `TranslateTransform.X` 作为代表值（目标不是 `Control` 或无平移变换时为 `0`）。Y 轴的真实起点由 `ResolveRange` 按轴单独读取。 |
| `Apply(object target, double value)` | `void` | 无步骤上下文时的回退：两个轴同时赋同一个值。运行器不会走这里——它优先调 Adapters.TranslateAnimationAdapter.ApplyWithStep(System.Object,System.Double,Av.Animation.Core.Model.TransitionStep)。 找不到平移变换时会自动创建（已有其他变换则包进 `TransformGroup`）；目标不是 `Control` 时静默忽略。 |
| `ApplyWithStep(object target, double value, TransitionStep step)` | `void` | 按 step 的种类只写对应轴（Model.TransitionKind.TranslateY → `Y`，其余按 X 处理）； 找不到平移变换时会自动创建；目标不是 `Control` 时静默忽略。值单位为像素，不做钳制。 |
| `ResolveRange(object target, TransitionStep step, IServiceProvider services)` | `ValueTuple<double, double>` | 起点按轴取当前偏移（TranslateY 步骤取 `Y`，否则取 `X`，单位像素）；终点按优先级解算：`step.ValueKey` 为 `expr(...)` 时求值（失败记 Expression 警告），否则当资源键； 未给 ValueKey 时按 `DurationKey` 末段与轴推断 `Av.Double.{scope}.{Press\|Hover\|Release}Translate{X\|Y}`（scope 取首段）。 本适配器不参与兜底策略，终值默认为 `0`（回到原位）；给了键却找不到资源时记 MissingResource 警告。 目标不是 `Control` 时直接返回 `(0,0)`。 |


## `Av.Animation.Runtime.Easing.DefaultEasingProvider`

> 类

默认缓动提供者：内置 6 条曲线——`Linear`、`Accelerate`（t²）、`Decelerate`、`AccelerateDecelerate`、`Emphasized`、`Overshoot`（回弹，会返回大于 1 的值）。 字典不区分大小写；实现非线程安全，请在初始化 / UI 线程上注册自定义曲线。

| 方法 | 返回 | 说明 |
|---|---|---|
| `TryGet(string key, EasingFunc& func)` | `bool` | 字典查找（不区分大小写）：内置 6 条曲线 + 所有经 Easing.DefaultEasingProvider.AddOrReplace(System.String,Av.Animation.Runtime.Easing.EasingFunc) 注册的键。未命中返回 `false` 且 func 为 `null`。 |
| `AddOrReplace(string key, EasingFunc func)` | `void` | 写入或覆盖指定键的曲线函数（覆盖是静默的）；键同样不区分大小写。`func` 为 `null` 时不做检查——运行到该曲线会抛 `NullReferenceException`，请传有效委托。 |


## `Av.Animation.Runtime.Easing.EasingFunc`

> 委托 · 继承自 `System.MulticastDelegate`

缓动函数：输入归一化进度（0 = 起点，1 = 终点），返回归一化后的进度。 允许返回超出 [0,1] 的值（如 `Overshoot` 回弹曲线），调用方不应假设返回值落在区间内。


## `Av.Animation.Runtime.Easing.IEasingProvider`

> 接口

缓动曲线查找表：把曲线键（如 `AccelerateDecelerate`）映射到缓动函数。 运行器建步骤时调用一次（`step.CurveKey ?? step.EasingKey`）；未注册的键会退化为线性 `t => t`，不报错。

| 方法 | 返回 | 说明 |
|---|---|---|
| `TryGet(string key, EasingFunc& func)` | `bool` | 按曲线键取缓动函数。返回 `false` 表示该键未注册（此时 func 为 `null`），调用方须容忍而不应抛异常。 键的比较方式由实现决定（默认实现不区分大小写）。 |


## `Av.Animation.Runtime.Easing.IEasingRegistry`

> 接口

可写的缓动注册表：扩展者用它注册自定义曲线（弹簧、回弹等）。`AnimationBootstrap.EasingRegistry` 即本接口， 可在初始化回调 `configureEasings` 里注册，也可在运行期追加。

| 方法 | 返回 | 说明 |
|---|---|---|
| `AddOrReplace(string key, EasingFunc func)` | `void` | 注册或覆盖一条曲线：同名键静默覆盖，不报错、不判重。运行中的步骤不会改用新曲线——曲线在建步骤时就已绑定。 |


## `Av.Animation.Runtime.Options.AnimationBlendMode`

> 枚举

同一目标上多个同种类步骤在同一帧都产出值时的合并方式（由 Options.IAnimationBlender 实现）。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `LastWrite` | 0 | 取最后启动的步骤的值，忽略先启动者。默认值——行为最接近"后写的动画覆盖前一个"。 |
| `Max` | 1 | 取所有候选值中的最大值（如多个阴影/缩放同时生效时取最强的那个）。 |
| `Multiply` | 2 | 把所有候选值连乘（适合透明度、缩放等乘性通道；注意结果是乘积累而不是与属性当前值相乘，且单值序列等于原值）。 |


## `Av.Animation.Runtime.Options.AnimationOptions`

> 类

动画系统的运行时选项（全部 `init` 只读，构造后不可变）。经 `AnimationBootstrap.ConfigureProviders` 或初始化方法的 `options` 参数整体替换； 替换发生在初始化之前才有效——运行器持有的是初始化时传入的实例。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `DefaultConflictPolicy` | `AnimationConflictPolicy` | get; set | 未显式指定冲突策略时的默认策略。默认 Runner.AnimationConflictPolicy.ReplaceSameKind。 注意生效条件：只有当调用方传入的 policy 恰好是 `ReplaceSameKind`（含默认参数）时，运行器才会用本值替换它；传了其他策略则以调用方为准。 |
| `EnableDiagnosticsWarnings` | `bool` | get; set | 是否输出诊断警告。默认 `true`。当前实现尚未读取本属性——设为 `false` 不会减少任何警告，属预留开关。 |
| `BlendMode` | `AnimationBlendMode` | get; set | 同种类多步骤的合并模式。默认 Options.AnimationBlendMode.LastWrite（后启动者胜）。 |
| `Blender` | `IAnimationBlender` | get; set | 合并器实例，默认 `new DefaultAnimationBlender()`。设为 `null` 会让多步骤合并时抛 `NullReferenceException`。 |
| `OverrideDefaultDuration` | `TimeSpan?` | get; set | 强制覆盖所有步骤的时长。默认 `null`（按时长令牌键正常解析）；非 `null` 时每一个步骤都用这个时长，时长令牌与状态推断全部失效（调试/演示用）。 |


## `Av.Animation.Runtime.Options.DefaultAnimationBlender`

> 类

默认合并器：按 `mode`（实际来自 Options.AnimationOptions.BlendMode）选择取末值 / 最大值 / 连乘；忽略 `kind`。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Blend(TransitionKind kind, IReadOnlyList<double> values, AnimationBlendMode mode)` | `double` | 执行合并。空列表返回 `0`；Options.AnimationBlendMode.Max 逐项比大，Options.AnimationBlendMode.Multiply 从 `1` 起连乘；其余（含 Options.AnimationBlendMode.LastWrite）取列表末元素。 |


## `Av.Animation.Runtime.Options.IAnimationBlender`

> 接口

同种类多步骤的值合并器：运行器每帧对"同一目标 + 同一动画种类"的多个步骤调用一次， 用返回值作为最终写入属性的值。替换 Options.AnimationOptions.Blender 即可自定义合并规则（如按 kind 特化）。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Blend(TransitionKind kind, IReadOnlyList<double> values, AnimationBlendMode mode)` | `double` | 把同一帧内多个同种类步骤的值合并成一个。列表按步骤启动时间升序排列，可能只有 1 个元素（此时通常原样返回），也可能是空列表（返回 `0`）。 实现不得修改传入列表、不得抛异常；多通道步骤的通道值不经本方法（运行器固定取最后一个步骤的通道）。 |


## `Av.Animation.Runtime.Runner.ActiveAnimationInfo`

> 记录（record）

一个在播步骤的只读快照（由 `AnimationRunner.GetActive` 生成，供诊断窗口与测试观察动画状态）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `DescriptorName` | `string` | get; set | 过渡名（描述符的 `Name`）；程序化临时播放的过渡是 `"__temp.Release"` 之类的内部名。 |
| `StepInfo` | `string` | get; set | 步骤的补充描述。当前实现固定填 Kind 的字符串名（与 Kind 同源），保留给将来更细的步骤描述。 |
| `Kind` | `TransitionKind` | get; set | 该步骤的动画种类。 |
| `From` | `double` | get; set | 单通道起点值。多通道步骤（颜色 / 圆角 / 外边距）这里不是真实通道数据，只是适配器解算出的标量起点（颜色恒为 0）。 |
| `To` | `double` | get; set | 单通道终点值；多通道步骤同样不代表真实通道数据。 |
| `Current` | `double` | get; set | 最近一帧实际写入属性的值（多个同种类步骤合并后的结果）。多通道步骤记录的是合并后的标量，不代表各通道真值。 |
| `Progress` | `double` | get; set | 归一化时间进度 `0~1`：延迟等待期间恒为 `0`，超过时长夹到 `1`。未施加缓动——缓动后的结果看 Current。 |
| `RemainingMs` | `double` | get; set | 剩余毫秒，按 `时长 × (1 − Progress)` 估算（延迟期也计入），不是精确倒计时。 |
| `DelayRemainingMs` | `int?` | get; set | 距该步骤真正开始还需等待的毫秒（组延迟 + 错峰序号 × 错峰步进 + 步骤延迟，减去已过去时间）；已经过完延迟期时为 `null`。 |
| `RepeatsLeft` | `int` | get; set | 剩余重复次数；`-1` 表示无限循环。值为 `1` 表示"当前这轮是最后一轮"（本轮完成时递减到 0 并移除步骤）。 |
| `StaggerIndex` | `int?` | get; set | 错峰序号（来自步骤定义）；未设置时为 `null`，参与计算"延迟补偿 = 序号 × 编组错峰步进"。 |
| `PropertyId` | `string` | get; set | 属性身份标识（如 `Scale.X`、`Opacity`、`Color.Background`），Runner.AnimationConflictPolicy.ReplaceSameProperty 按它匹配冲突；构造时可省略（为 `null`）。 |


## `Av.Animation.Runtime.Runner.AnimationConflictPolicy`

> 枚举

动画冲突策略：当同一目标上已经有动画在播时，新动画如何与旧的共存。由 `Play` 的 `policy` 参数决定（默认 Runner.AnimationConflictPolicy.ReplaceSameKind）。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `ReplaceSameKind` | 0 | 默认。播放前从同目标的所有序列中移除种类相同的步骤（如新动画含 Scale 就清掉旧的 Scale 步骤）；某个序列被清空则整条移除。不同种类可并存。 |
| `ReplaceAll` | 1 | 移除同目标上的全部在播动画（整条序列），新动画独占该目标。 |
| `IgnoreIfRunning` | 2 | 目标上已有任何在播动画时，本次播放被静默忽略——既不排队也不报错、`Play` 无返回值可查。 |
| `QueueAfter` | 3 | 目标已有动画时把本次播放记为占位序列排队，等该目标彻底空闲（不再有任何在播序列）后由帧回调启动；排队期间它不出现在 `GetActive` 列表里， 只有 `Cancel(target, null)`（取消全部）能把它移除——按种类取消不会命中空占位序列。 |
| `ReplaceSameProperty` | 4 | 按"属性身份"（如 `Color.Background`、`Scale.X`、`Opacity`）精确移除同属性的旧步骤，比 Runner.AnimationConflictPolicy.ReplaceSameKind 更细粒度——同一种类的不同属性可以并存。 |


## `Av.Animation.Runtime.Runner.AnimationRunner`

> 类

动画运行器：持有所有"在播序列"，订阅时间源的帧心跳推进进度，并逐帧把值通过适配器写进目标。 通常由 `AnimationBootstrap` 创建后被 `AnimationService` 包着对外提供服务，扩展者一般不必直接实例化（单元测试可直接构造并配合假时间源）。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Play(object target, TransitionDescriptor descriptor, IServiceProvider services, AnimationConflictPolicy policy)` | `void` | 启动一次过渡播放：立即返回，不在本帧写任何属性值——序列从下一帧的心跳开始推进。 |
| `Shutdown()` | `void` | 清空所有在播序列，并调用时间源的 `Shutdown`（默认实现会停掉 16ms 帧定时器）。 |
| `Cancel(object target, TransitionKind? kind)` | `void` | 取消目标上的动画：kind 为 `null` 时移除该目标的整条序列；否则只从该目标的各序列里移除该种类的步骤。 |
| `GetActive()` | `IReadOnlyList<ActiveAnimationInfo>` | 取当前在播步骤的快照（调试 / 诊断用）：每次调用都新建列表，可安全长期持有；不会改动任何动画状态。 |


## `Av.Animation.Runtime.Runner.CompositionTimeSource`

> 类

默认时间源：用一个 16ms、`DispatcherPriority.Render` 的 `DispatcherTimer` 驱动帧心跳，因此动画运行在 UI 线程上（可直接写控件属性）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Now` | `TimeSpan` | get | 当前时间戳，取自 `Environment.TickCount64`（进程启动起算的毫秒数，不是墙上时钟）。单调递增且不受系统时间调整影响。 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `Tick` | `Action` | 帧心跳：由内部定时器每 16ms 在 UI 线程触发一次。构造时定时器即已启动，与是否有人订阅无关。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Shutdown()` | `void` | 停止帧定时器。停止后 Runner.CompositionTimeSource.Now 仍然可用（只是不再推进动画），且不会清空 Runner.CompositionTimeSource.Tick 的订阅者；重复调用是幂等的。 |


## `Av.Animation.Runtime.Runner.ITimeSource`

> 接口

时间源：给动画运行器提供"当前时间"与"帧心跳"。抽象它是为了让测试能以手动推进的假时间驱动动画，而不是等真实时钟。

**备注**

实现须保证 Runner.ITimeSource.Now 单调不减（运行器用它算进度，回退会导致进度倒退）；Runner.ITimeSource.Tick 的触发线程即动画写值线程， 默认实现为 UI 线程——换实现时请自行保证回调内的属性写入是安全的。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Now` | `TimeSpan` | get | 当前时间戳，单位毫秒（以 `TimeSpan` 承载）。只要求相对大小有意义（运行器只做减法），不要求是墙上时钟。 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `Tick` | `Action` | 帧心跳（约每帧一次）。运行器在构造时订阅它推进所有在播动画；订阅者不得在回调里抛异常——异常会冒泡到触发线程。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Shutdown()` | `void` | 停止计时并释放资源；调用后不应再触发 Runner.ITimeSource.Tick。由运行器 / 引导入口在退出时调用，重复调用应安全。 |


## `Av.Animation.Runtime.Service.AnimationService`

> 类

Service.IAnimationService 的默认实现：把注册表查找与运行器播放拼在一起，实例由 `AnimationBootstrap` 创建并暴露为 `AnimationBootstrap.Service`。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Play(object target, string transitionName, AnimationConflictPolicy policy)` | `bool` | 按描述直接播放（跳过按名查找，用于程序化构造的一次性动画，如 `TransitionBehavior` 抬起时的临时回弹）。 |
| `Play(object target, TransitionDescriptor descriptor, AnimationConflictPolicy policy)` | `void` | 按描述直接播放（跳过按名查找，用于程序化构造的一次性动画，如 `TransitionBehavior` 抬起时的临时回弹）。 |
| `Cancel(object target, TransitionKind? kind)` | `void` | 取消目标上的动画：kind 为 `null`（默认）时移除该目标的全部动画，否则只取消该种类的步骤。仅停止推进，不回滚属性值。 |
| `GetActive()` | `IReadOnlyList<ActiveAnimationInfo>` | 当前在播动画快照（转发运行器）；每次调用新建列表，可安全持有。排队等待启动的动画不在其中。 |
| `Shutdown()` | `void` | 停止服务：转发到运行器的 `Shutdown`（清空序列并停掉帧时间源）。调用后本实例不再推进任何动画，应由应用退出流程调用一次。 |


## `Av.Animation.Runtime.Service.IAnimationService`

> 接口

动画播放服务：按过渡名或描述在目标对象上播放/取消动画。 通常不自行实例化——应用引导后取 Av.Animation.AnimationBootstrap.Service 使用。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Play(object target, string transitionName, AnimationConflictPolicy policy)` | `bool` | 直接按描述播放（跳过按名查找，用于程序化构造的一次性动画）。 |
| `Play(object target, TransitionDescriptor descriptor, AnimationConflictPolicy policy)` | `void` | 直接按描述播放（跳过按名查找，用于程序化构造的一次性动画）。 |
| `Cancel(object target, TransitionKind? kind)` | `void` | 取消目标上的动画。kind 为 `null` 时取消该目标上全部动画。 |
| `GetActive()` | `IReadOnlyList<ActiveAnimationInfo>` | 当前正在播放的动画快照（调试/诊断用）。 |
| `Shutdown()` | `void` | 停止服务并释放资源（应用退出时调用）。 |


## `Av.Animation.Runtime.ValueDurations.DefaultDurationProvider`

> 类

默认时长提供者：不查任何资源，纯按"状态 + 种类"返回硬编码毫秒数，是无主题资源时的最后兜底。 正式路径上会被 `ResourceDurationProvider` 包一层（先查资源、再落到本实现）。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Get(string key, TransitionKind? kind, string stateHint)` | `TimeSpan` | 返回硬编码时长。stateHint 为空时按 key 末段推断状态（Press/Release/Hover）。 取值——Scale：Press 80ms、Release 110ms、Hover 120ms、其余 120ms；其他种类：Press 90ms、Release 120ms、Hover 与其余 130ms。key 与 kind 除种类分支外不再参与计算。 |


## `Av.Animation.Runtime.ValueDurations.DefaultExpressionValueResolver`

> 类

默认表达式求值器：一个极简四则运算解析器，只支持数字字面量、`self.width`/`self.height`/`parent.width`/`parent.height` 四个变量（大小写不敏感）、以及 `+ - * /` 二元运算（`*`、`/` 优先于 `+`、`-`，同级从左到右）；不支持括号与函数。

| 方法 | 返回 | 说明 |
|---|---|---|
| `TryEvaluate(Control control, string expression, double& value)` | `bool` | 求值上述子集表达式。以下情况一律返回 `false`（value 为 `0`）：表达式为空白、包含未知变量或未知记号、 运算符位置非法、control 的 `Bounds` 宽或高 ≤ 0（布局尚未完成时取不到尺寸）。除数为 0 时按结果 `0` 处理而不报错。 |


## `Av.Animation.Runtime.ValueDurations.DefaultFallbackPolicy`

> 类

默认兜底策略：Model.TransitionKind.Scale 与 Model.TransitionKind.Opacity 返回 `1`（回到"无效果"）， Model.TransitionKind.Elevation 与其他种类一律返回 `0`。`state` 参数被完全忽略（保留给自定义策略）。

| 方法 | 返回 | 说明 |
|---|---|---|
| `GetDefault(TransitionKind kind, string state)` | `double` | 按种类返回兜底值：Scale → `1`、Opacity → `1`、Elevation → `0`、其余（含未实现种类）→ `0`。 |


## `Av.Animation.Runtime.ValueDurations.DefaultValueResolver`

> 类

默认取值解析器：用 `control.TryFindResource` 沿资源链查找，并容忍"值被写成字符串"的宽松写法。 不做缓存——每帧的 `ResolveRange` 只在建步骤时调用一次，因此开销可接受。

| 方法 | 返回 | 说明 |
|---|---|---|
| `TryGetDouble(Control control, string resourceKey, double& value)` | `bool` | 查找 double：接受 `double` 本身，或能被不变文化（`InvariantCulture`）浮点解析的字符串。资源缺失或其他类型一律返回 `false`（value 为 `0`）。 |
| `TryGetColor(Control control, string resourceKey, Color& color)` | `bool` | 查找颜色：接受 `Color`、纯色画刷（`ISolidColorBrush`），以及字符串 `#RGB`/`#RRGGBB`/`#AARRGGBB`/`rgb(r,g,b[,a])`。 字符串分量按 0~255 数值解析（越界夹到区间内，不可解析按 0）；alpha 支持 0~1 或 0~255 两种写法（大于 1 视为 0~255，并按 255 折算）。不支持 % 百分比写法。 渐变等非纯色画刷、以及其余类型返回 `false`（color 为透明）。 |
| `TryGetVector(Control control, string resourceKey, double[]& values)` | `bool` | 查找向量：接受 `double[]` 本身、`Thickness`（左/上/右/下）、`CornerRadius`（左上/右上/右下/左下，与 Avalonia.CornerRadius 构造顺序一致）， 或字符串（分隔符优先级 `\|` > `;` > `,`；都不含则按单个数字处理，返回长度为 1 的数组）。 任一分量不能按不变文化解析为数字时整体失败并返回 `false`（values 为空数组）；空字符串、其余类型同样返回 `false`。 |


## `Av.Animation.Runtime.ValueDurations.IDurationProvider`

> 接口

时长提供者：把过渡步骤的"时长令牌键"解析成实际播放时长。替换 `AnimationBootstrap.DurationProvider` 即可让时长来自任意配置源（默认实现会优先读主题资源）。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Get(string key, TransitionKind? kind, string stateHint)` | `TimeSpan` | 解析某个步骤的播放时长。返回 `TimeSpan.Zero` 表示"立即完成"（运行器把非正时长的步骤进度直接当作 1）；实现不得返回负值，也不得抛异常。 |


## `Av.Animation.Runtime.ValueDurations.IExpressionValueResolver`

> 接口

取值表达式求值器：处理取值令牌里 `expr(...)` 形式的表达式（如 `expr(self.width * 0.5)`）， 让终点值能依赖运行时的布局尺寸。替换 `AnimationBootstrap.ExpressionResolver` 即可支持更完整的表达式语法。

| 方法 | 返回 | 说明 |
|---|---|---|
| `TryEvaluate(Control control, string expression, double& value)` | `bool` | 求值表达式串（调用方已剥掉 `expr(` 与 `)` 外壳）。返回 `false` 表示无法求值（此时 value 为 `0`）， 调用方会退回到"按资源键解析"的路径并记一条 Expression 警告；实现不得抛异常（语法错误应表现为返回 `false`）。 |


## `Av.Animation.Runtime.ValueDurations.IFallbackPolicy`

> 接口

兜底策略：当取值资源缺失、无法表达"这个属性恢复到什么值"时，用来给出一个安全的默认目标值。 只在适配器支持兜底的种类上生效（Scale / Opacity / Elevation；平移、旋转、颜色等适配器自己写死默认值）。

| 方法 | 返回 | 说明 |
|---|---|---|
| `GetDefault(TransitionKind kind, string state)` | `double` | 返回该动画种类的兜底目标值（属性语义单位：透明度与缩放为倍率、高程为层级）。state 是状态提示（如 `"Press"`/`"Hover"`，可为 `null`）；实现不得抛异常。 |


## `Av.Animation.Runtime.ValueDurations.IValueResolver`

> 接口

取值解析器：把步骤的"取值令牌键"从控件资源链里解析成数值 / 颜色 / 向量。适配器的 `ResolveRange` 主要靠它取终点值。 替换 `AnimationBootstrap.ValueResolver` 即可改变值从哪里来（数据库、远程配置等）。

| 方法 | 返回 | 说明 |
|---|---|---|
| `TryGetDouble(Control control, string resourceKey, double& value)` | `bool` | 取一个 `double` 值（如 `Av.Double.Button.PressScale`）。返回 `false` 表示资源不存在或类型不可转换（此时 value 为 `0`）； 调用方通常据此改走兜底值并记一条 MissingResource 警告。实现不得抛异常。 |
| `TryGetColor(Control control, string resourceKey, Color& color)` | `bool` | 取一个颜色值（大小写按实现而定，如 `Av.Color.Button.HoverBackground`）。返回 `false` 时 color 为 `Colors.Transparent`；实现不得抛异常。 |
| `TryGetVector(Control control, string resourceKey, double[]& values)` | `bool` | 取一个多值向量（如 rgba 或四边距）。返回 `false` 时 values 为空数组；任一分量解析失败即整体失败（不做部分填充）。实现不得抛异常。 |


## `Av.Animation.Runtime.ValueDurations.ResourceDurationProvider`

> 类

从 Application.Current.Resources 读取 Av.Duration.* 资源的 DurationProvider。 支持 MotionScale 缩放：当 Reduced Motion 模式下自动缩短持续时间。

| 方法 | 返回 | 说明 |
|---|---|---|
| `SetMotionScale(double scale)` | `void` | 设置运动缩放因子 (0=禁用动画, 1=正常)。 |
| `Get(string key, TransitionKind? kind, string stateHint)` | `TimeSpan` | 先按 `Av.Duration.{key}` 从 `Application.Current.Resources` 取时长（key 已带 `Av.Duration.` 前缀时原样使用）， 接受 `TimeSpan` / `int` 与 `double`（按毫秒）/ 可解析为整数的字符串（毫秒）/ 可解析为 `TimeSpan` 的字符串。 命中后与未命中回退到内部 provider 后，都按 `MotionScale` 缩放：仅当缩放因子 < 1 时按比例缩短（因子 0 即"零时长"，运行器会立即完成该步骤），大于 1 不会延长。 |


