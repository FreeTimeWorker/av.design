# 声明式动画与过渡（Av.Animation）

> 何时看这份：要给**自建控件 / 自定义布局**加"按下 / 抬起 / 悬停"反馈动效，或换了主题之后动效没跟着变时。
> 涉及类型：无 XAML 控件——附加行为 `TransitionBehavior` / `ScaleTransitionBehavior`（命名空间 `Av.Animation.Behaviors`），静态入口 `AnimationBootstrap`（`Av.Animation`）、`IAnimationService`（`Av.Animation.Runtime.Service`）。

## 一、先划界：什么时候**不需要**写动画代码

| 你的需求 | 要不要写动画代码 | 说明 |
|---|---|---|
| 用现成 Av 组件（按钮/输入框/开关/勾选/滑块…） | **不用** | 组件主题里已挂好 `TransitionBehavior`（源码可见：`Av.Button`/`Av.CheckBox`/`Av.RadioButton`/`Av.TextBox`/`Av.NumberInput`/`Av.Slider`/`Av.Switch`），按下/悬停/水波纹全由 `Av.Transition.*` 令牌驱动，你只写 `<av:AvButton/>` |
| 一次性/循环播放的展示动画（呼吸、跑马灯、Demo 页） | 不用本册 | 这是 Avalonia 原生能力：`<Style.Animations>` + `<Animation>` + `<KeyFrame>`。它不读 `Av.Transition.*`、也不受运动缩放影响，适合纯展示 |
| 给自定义布局/自建控件加交互反馈过渡 | **用本册** | 附加行为（§二）或 `AnimationBootstrap.Service`（§四） |
| 只换明暗，希望动效跟着变 | 不用 | `AvDesignHost.SetThemeVariant(isDark)` 已代劳重引导（§五） |
| 自己用 `ThemeBuilder` 重建主题（含换主色） | 需要 | 必须自己重做动画重引导（§五） |

## 二、声明式：过渡附加行为

### 2.1 `TransitionBehavior`（推荐）

把指针交互映射到**具名过渡**，可以挂在任意 `Control` 上（包括布局容器），不改控件模板。

| 附加属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `IsEnabled` | `bool` | `false` | 置 `true` 才开始订阅指针事件；改值**立即生效** |
| `Scope` | `string?` | `null`（按 `"Button"` 推断） | 过渡名推断前缀 |
| `PressName` | `string?` | `null` → `{Scope}.Press` | 按下 |
| `ReleaseName` | `string?` | `null` → `{Scope}.Release` | 抬起 |
| `HoverEnterName` | `string?` | `null` → `{Scope}.Hover` | 指针进入 |
| `HoverLeaveName` | `string?` | `null` → `{Scope}.HoverLeave` | 指针离开 |
| `TargetName` | `string?` | `"PART_TransformHost"` | 在挂载控件的 NameScope 里找该 PART 作动画目标；**下一次指针事件才重新解析** |
| `TargetElement` | `Control?` | `null` | 直接指定目标，**优先于** `TargetName` |
| `ConflictPolicy` | `AnimationConflictPolicy` | `ReplaceSameKind` | 与在播动画冲突时的策略，下一次播放生效 |
| `RippleName` | `string?` | `null`（关） | 按下时额外播放的水波纹过渡；**不参与推断** |
| `WaveName` | `string?` | `null`（关） | 指针进入时额外播放的波形过渡；**不参与推断** |

关键行为（文档"备注"）：
- **省略名字就按 `{Scope}.{Press|Release|Hover|HoverLeave}` 推断**，所以只要主题里有同名过渡，最少只需写 `IsEnabled` + `Scope`。
- 动画目标解析顺序：`TargetElement` → `TargetName`（默认找 `PART_TransformHost`）→ 找不到、或控件没有 NameScope 时**回退到挂载控件本身**。
- 抬起时若没有匹配的 `Release` 过渡：退化为"从当前缩放值回弹到 1"的临时动画（内部过渡名 `__temp.Release`）。
- 行为监听的是**挂载控件的指针事件**；按下/抬起会经过祖先容器，所以把行为挂在父容器上时，子元素上的按下也会触发它（要精确到某个子元素，就把行为挂到那个子元素上）。

**示例**（可照抄；`MyCard.*` 过渡需存在于主题里，见 §三）：

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:av="https://av.design/ui">
  <Border Background="{DynamicResource Av.Brush.Surface.Container}"
          CornerRadius="8"
          av:TransitionBehavior.IsEnabled="True"
          av:TransitionBehavior.Scope="MyCard"
          av:TransitionBehavior.PressName="MyCard.Press"
          av:TransitionBehavior.ReleaseName="MyCard.Release"
          av:TransitionBehavior.HoverEnterName="MyCard.Hover"
          av:TransitionBehavior.HoverLeaveName="MyCard.HoverLeave"
          av:TransitionBehavior.TargetName="MyCardInner">
    <Border Name="MyCardInner" Padding="12">
      <TextBlock Text="自定义卡片" />
    </Border>
  </Border>
</UserControl>
```

### 2.2 `ScaleTransitionBehavior`（早期精简版，新代码不要用）

只有 3 个附加属性，**属性默认值都是 `null`**：`IsEnabled`（默认 `false`）、`PressTransitionName`、`ReleaseTransitionName`——后两者是**运行时回落**到 `"Button.Press"` / `"Button.Release"`（不是属性默认值；置回 `null` 即恢复回落行为）。抬起时若 `Play` 返回 `false`（过渡不存在），直接把 `RenderTransform` 上的 `ScaleTransform` 重置为 1。

只订阅按下/抬起，不做悬停、不解析目标 PART（动画直接作用在挂载控件自己）；同一控件上若 `TransitionBehavior.IsEnabled` 为 `true`，本行为会自动让位（否则一次点击会播两遍）。`TransitionBehavior` 已覆盖它的全部能力，本类仅为外部引用兼容保留。

### 2.3 附加属性要写的是"过渡名"，不是资源键

- 附加属性值走**字符串过渡名**（如 `Button.Press`）在注册表里查找，**区分大小写**（`button.press` 找不到）。可以绑定 VM 属性（`{Binding PressTransitionName}`）。
- 不要写 `{DynamicResource Av.Transition.Button.Press}`：该资源的值是 **DSL 文本**（`Scale:XS:Accelerate+...`），不是过渡名，命中不了 → `Play` 静默返回 `false`，界面上什么都看不到。
- 想换动效：改**令牌的值**（§三），或声明你自己的 `Av.Transition.MyScope.Press` 并在 XAML 里写名字 `MyScope.Press`。

## 三、令牌语义：`Av.Transition.<名称>`

主题里的过渡声明是一个字面量，落成资源键 `Av.Transition.<名称>`，值格式：

```
<名称> = Kind:Duration:Easing[:Delay][:Repeat]
```

| 段 | 含义 | 取值 |
|---|---|---|
| `Kind` | 动画种类 | `TransitionKind` 枚举名（**不区分大小写**）；写错 → 整行解析失败被丢弃 |
| `Duration` | 时长**令牌键**，不是毫秒 | 设计上按 `Av.Duration.{键}` 从资源取（内置：`Instant`=0、`XS`=80、`SM`=120、`MD`=180、`LG`=240、`XL`=320 ms；键已带 `Av.Duration.` 前缀时原样使用）。⚠ **现状下这层解析对运行器不生效**（见 §五"时长令牌"）：运行器用的是硬编码默认时长 |
| `Easing` | 缓动**曲线键** | 查 `AnimationBootstrap.EasingRegistry`：内置 `Linear`/`Accelerate`/`Decelerate`/`AccelerateDecelerate`/`Emphasized`/`Overshoot`（不区分大小写）+ 所有 `Av.Curve.*` 注册过的键；**没命中不报错，静默按线性播放** |
| `[:Delay]` | 步骤延迟（毫秒整数） | 可选 |
| `[:Repeat]` | 重复次数，`infinite` = 无限 | 可选 |

同一行里的组合符（`keys.toml` 用的就是这套）：
- `A+B` 并行（同一编组同时播）；`>` 链式（前一编组做完再下一编组，等价于 `(A)->(B)`）
- ⚠ **组合符的每个操作数都必须是完整的 `Kind:Duration:Easing` 片段**，不能写成"两个过渡名相加"——内置主题里的 `Page.Enter=FadeIn+TranslateY` 就是这么写错的（见 §3.2）。
- `@Resource.Key` 指定取值令牌（值从哪里来；可用 `expr(self.width * 0.5)` 这类表达式）
- `{0=1,0.5=0.92,1=0.94}` 关键帧；`#CurveKey` 整段曲线；`名称@group(delay=,stagger=,repeat=)` 编组属性

### 3.1 Kind 取值

**有适配器（真正能播）**：

| Kind | 效果 |
|---|---|
| `Scale` / `ScaleX` / `ScaleY` | 缩放（整体 / 单轴） |
| `Opacity` | 透明度（写 `Control.Opacity`） |
| `Color` | 颜色（`Border` 改 `Background`/`BorderBrush`；其他控件改资源键 `BackgroundBrush`/`ForegroundBrush`/`BorderBrush`/`GlyphForeground`） |
| `TranslateX` / `TranslateY` | 按轴平移（像素）——**没有整体平移适配器** |
| `Rotate` | 绕 Z 轴旋转（度） |
| `Margin` | 外边距（四通道，目标须为 `Control`） |
| `CornerRadius` | 圆角（四通道，**目标必须是 `Border`**，见 §六 坑 7） |
| `Elevation` | 高程（交给 `ElevationApplier`，见 §六 坑 6） |
| `Ripple` | 点按水波纹（纯视觉，值语义是进度） |
| `Pulsate` | 脉冲/呼吸（改 `Opacity`，配 `[:Repeat]` 无限循环） |

**枚举里有、但没有适配器**：`Translate`（整体平移）、`Delay`、`Repeat`、`Keyframe`、`Curve`、`Stagger`、`Group`。这些名字**能通过解析**（是合法枚举名），但运行时找不到适配器 → 该步骤被跳过并记一条 `Adapter` 类 **Info** 级问题（同一过渡里的其他步骤照常播）。它们表达的能力请用 `[:Delay]` / `[:Repeat]` / `{}` / `#CurveKey` / `@group(...)` 语法写。

**不在枚举里的 Kind → 整行被丢弃**：如 `ShadowDepth` / `Height` / `Width`，解析时记 `Unknown kind '...'`（Error）并丢掉整行（示例见 §六 坑 4）。

### 3.2 内置主题里已声明的过渡（`Av.Transition.*` 当前值）

| 名称 | 值 | 用途 |
|---|---|---|
| `FadeIn` / `FadeOut` | `Opacity:MD:Standard` / `Opacity:SM:Decelerate` | 通用淡入/淡出 |
| `ElevationChange` | `ShadowDepth:SM:Emphasized` | ⚠ **Kind 非法（无 `ShadowDepth`）→ 整行被丢弃，该过渡不存在**（这行在 `keys.toml` 里是**未注释**的） |
| `PressFeedback` | `Scale:XS:Accelerate` | 通用按下反馈 |
| `Button.Press` / `.Release` / `.Hover` / `.HoverLeave` | `Scale:XS:Accelerate+Elevation:XS:Accelerate` / `Scale:SM:Decelerate>Elevation:SM:Decelerate` / `Scale:SM:Standard+Elevation:SM:Standard+Color:SM:Linear` / `Scale:SM:Decelerate+Elevation:SM:Decelerate` | 按钮交互（组件主题已引用） |
| `Button.Ripple` / `Button.Wave` | `Ripple:MD:Linear` / `TranslateY:LG:Standard` | 水波纹 / 波形 |
| `Select.Open` / `.Close` / `.Option.Hover` | `Opacity:SM:Accelerate+TranslateY:SM:Accelerate` / `Opacity:XS:Decelerate` / `Color:XS:Linear` | 下拉 |
| `Tree.Expand` / `.Collapse` / `.Row.Hover` | `TranslateY:SM:Standard+Opacity:SM:Accelerate` / `Opacity:XS:Decelerate` / `Color:XS:Linear` | 树 |
| `DataGrid.Row.Hover` / `DataGrid.Sort` | `Color:XS:Linear` / `Rotate:SM:Standard` | 表格 |
| `Form.Error.Shake` / `Form.Item.Focus` | `TranslateX:XS:Emphasized` / `Color:XS:Accelerate` | 表单 |
| `Page.Enter` / `Page.Exit` | `FadeIn+TranslateY` / `FadeOut+TranslateY` | ⚠ **把两个过渡名相加，解析失败 → 两行都被丢弃，这两个过渡不存在**（`+` 的操作数必须是完整片段） |

要点：
- **上表只是 `keys.toml` 里的 22 条**；值以当前主题为准（同名键由 `tokens/button.toml` 先声明、`keys.toml` 的声明按 include 顺序覆盖）。取用请写名字，不要复制这些字面量。
- `tokens/*.toml` 里**另有 31 条**，其中 `Button.Hover`/`Button.Press`/`Button.Release` 3 条被 `keys.toml` 覆盖，**净增 28 条组件作用域过渡**（组件模板挂的就是这些名字）：`CheckBox.Hover|Check|Press`、`RadioButton.Hover|Check|Press`、`TextBox.Hover|HoverLeave|Focus|Blur`、`NumberInput.Stepper.Hover|HoverLeave|Pressed|Release`、`DatePicker.DropDown.Open|DropDown.Close|Day.Hover|Shortcut.Hover`、`DateRangePicker.DropDown.Open|DropDown.Close|Day.Hover|Shortcut.Hover`、`NavMenu.Expand|Collapse|Hover`、`TopMenu.Open|Close|Hover`。
- 主题里另有 **3 条 Kind 非法的真实行**（同样整行被丢弃）：`keys.toml` 的 `ElevationChange`（见上）与 `tokens/navmenu.toml` 的 `NavMenu.Expand=Height:MD:Decelerate`、`NavMenu.Collapse=Height:SM:Accelerate`。名字不存在 → `Play` 只静默返回 `false`。

### 3.3 取值令牌缺失时的兜底（决定"有没有效果"）

步骤没写 `@取值键` 时，适配器会**按时长键的末段推断**取值键（源码如此），例如：

| 时长键末段 | 推断出的取值键 |
|---|---|
| `Press` | `Av.Double.{Scope}.PressScale`（`Scale`）/ `…PressElevation` / `…PressRotate` / `…PressTranslateX\|Y` |
| `Hover` | `Av.Double.{Scope}.HoverScale` / `…HoverElevation` / `…HoverOpacity` / `…HoverTranslateX\|Y` |
| `Release` | `Av.Double.{Scope}.ReleaseScale` / `…ReleaseElevation` / `…ReleaseTranslateX\|Y` |
| 缩放单轴 | `Av.Double.{Scope}.PressScaleX` / `PressScaleY` |

**推断不到取值键（或键存在但资源缺失）时，终点值怎么取，各适配器不一样**——这决定"有没有效果"：

| Kind | 没有可用取值键时的终点值 |
|---|---|
| `Scale` / `Opacity` | 走 `FallbackPolicy`，默认 `1`（即看不出变化） |
| `ScaleX` / `ScaleY` | 写死 `1`（回原大小） |
| `TranslateX` / `TranslateY` / `Rotate` | 写死 `0`（回原位 / 转回正位）——**不参与兜底策略** |
| `Color` | 退化为起点色（看不出变化） |
| `Margin` / `CornerRadius` | 终点 = 起点（即不动），见 §六 坑 7 |
| `Elevation` | **不走 `FallbackPolicy`**：终点 = 起点（不动）；仅当取值键里含 `Press` 时临时取 `起点 + 2`（保证按下有一点反馈） |

除了 `Scale`/`Opacity` 之外，其余适配器都不参与兜底策略。给了键却找不到资源时都会记一条 `MissingResource` 警告。内置主题里 `Av.Double.Button.PressScale = 0.94` 是 `Av.Button` 组件资源提供的，你要给自己的 `Scope` 加动效就得自己提供同规律的 `Av.Double.MyScope.PressScale` 之类的资源（放在你控件的 `Resources` 里即可，取值是按控件资源链查找的）。

## 四、代码驱动：`AnimationBootstrap.Service`

`AnimationBootstrap.Service`（`IAnimationService`）在引导前是 `null` → 调用处一律用 `?.`。

| 成员 | 签名要点 | 说明 |
|---|---|---|
| `Play(object target, string transitionName, AnimationConflictPolicy policy = ReplaceSameKind)` | 返回 `bool` | **`false` = 没找到该过渡**（静默，不抛异常）；**`true` 只代表"过渡存在、请求已受理"，不代表动画真的开始了**——被忽略 / 排队的策略下运行器会静默不启动 |
| `Play(object target, TransitionDescriptor descriptor, AnimationConflictPolicy policy = ReplaceSameKind)` | `void` | 程序化一次性动画，跳过按名查找（`descriptor` 为 `null` 会在运行器里抛 `NullReferenceException`） |
| `Cancel(object target, TransitionKind? kind = null)` | `void` | `kind=null` 取消该目标全部动画；**只停推进，不回滚已写入的属性值** |
| `GetActive()` | `IReadOnlyList<ActiveAnimationInfo>` | 在播快照（含 `DescriptorName`/`Kind`/`Progress`/`Current`/`RemainingMs` 等），调试用；排队等待启动的不在其中 |
| `Shutdown()` | `void` | 应用退出时调 |

`AnimationConflictPolicy`（同目标已有动画时的处理，`Av.Animation.Runtime.Runner`）：

| 值 | 行为 |
|---|---|
| `ReplaceSameKind`（默认） | 只清掉"种类相同"的旧步骤，不同种类可并存 |
| `ReplaceAll` | 清掉该目标上全部在播动画 |
| `IgnoreIfRunning` | 已有动画时**静默忽略**本次播放（`Play` 仍返回 `true`，从返回值看不出没启动） |
| `QueueAfter` | 排队，等目标彻底空闲后启动；排队期间不在 `GetActive` 里，只能 `Cancel(target, null)` 移除（`Play` 同样返回 `true`） |
| `ReplaceSameProperty` | 按属性身份（如 `Opacity`、`Color.Background`）精确替换，比 SameKind 更细 |

最小调用（照抄即可）：

```csharp
using Av.Animation;
using Av.Animation.Runtime.Runner;   // AnimationConflictPolicy

// 播放 / 取消：target 通常是控件（或你指定的动画目标元素）
AnimationBootstrap.Service?.Play(myBorder, "Button.Press");                    // 名字区分大小写
AnimationBootstrap.Service?.Play(myBorder, "Button.Release", AnimationConflictPolicy.ReplaceAll);
AnimationBootstrap.Service?.Cancel(myBorder);                                   // 取消该目标全部动画

// 程序化一次性动画（不想改主题时）：需要 using Av.Animation.Core.Model;
var step = new TransitionStep(TransitionKind.Opacity, "MD", "Accelerate", null, 1, 0);
AnimationBootstrap.Service?.Play(myBorder, TransitionDescriptorFactory.Single("MyScope.FadeOut", step));
```

`AnimationOptions`（全部 `init`，一经传入不可改；**必须在（重新）初始化时传入才有效**，运行器持有初始化时那个实例）：

| 属性 | 默认 | 说明 |
|---|---|---|
| `DefaultConflictPolicy` | `ReplaceSameKind` | 仅当调用方传的策略恰为 `ReplaceSameKind` 时才被替换 |
| `BlendMode` | `AnimationBlendMode.LastWrite` | 同种类多步骤同帧的合并：`LastWrite` / `Max` / `Multiply` |
| `Blender` | `new DefaultAnimationBlender()` | 设 `null` 会在合并时抛 `NullReferenceException` |
| `OverrideDefaultDuration` | `null` | 非 `null` 时**所有**步骤都用这个时长（调试/演示用，令牌与状态推断全失效） |
| `EnableDiagnosticsWarnings` | `true` | 预留开关，当前实现未读取 |

```csharp
using Av.Animation.Runtime.Options;
AnimationBootstrap.ReinitializeFromKeys(keysPath, rd,
    options: new AnimationOptions { BlendMode = AnimationBlendMode.Max });
```

自定义缓动曲线（运行期随时可加；已在播的步骤不会改用新曲线）：

```csharp
using Av.Animation;
AnimationBootstrap.EasingRegistry?.AddOrReplace("MyEase", t => t * t * t);
// 之后 DSL 第三段或 #CurveKey 就可以写 MyEase
```

注：曲线要在**同一个注册表实例**上 `AddOrReplace`（运行器在构造时就按值持有了 `AnimationBootstrap.EasingRegistry`）；用 `ConfigureProviders(easingRegistry: 新实例)` 换实例不会影响已建好的运行器。

## 五、生命周期：什么时候必须（重新）引导

| 调用 | 触发时机 |
|---|---|
| `AvDesignHost.Configure()` | 应用启动一次。内部已做 `InitializeFromKeys(keysPath, rd)` + `InitializeFromResources(rd)`，**正常业务代码不需要自己调任何 Animation API** |
| `AvDesignHost.SetThemeVariant(isDark)` | 明暗切换。内部按新主题重建字典并重跑 `ReinitializeFromKeys` + `InitializeFromResources`，动效自动跟随 |
| `AnimationBootstrap.InitializeFromKeys(keysPath, rd)` | 正式初始化（未初始化时）；文件不存在抛 `FileNotFoundException`；**已初始化时直接返回**（不刷新！刷新要用 Reinitialize 版） |
| `AnimationBootstrap.ReinitializeFromKeys(keysPath, rd)` | 主题热重载/自建主题重建后刷新注册表（不检查是否已初始化） |
| `AnimationBootstrap.InitializeFromResources(resources = null)` | 资源缺省取 `Application.Current.Resources`；按资源里的 `Av.Transition.*` 重载过渡（已初始化则走 Reinitialize）、把**静态属性** `AnimationBootstrap.DurationProvider` 换成资源型实现、并订阅 `ThemeManager.ThemeChanged`。⚠ 它**不重建运行器**——见下方"时长令牌"一节 |
| `AnimationBootstrap.Initialize(lines)` | 【调试/测试】直接喂 DSL 行 |
| `AnimationBootstrap.Shutdown()` | 应用退出（停帧定时器、清空注册表、复位初始化状态）；Gallery 在 `desktop.Exit` 里调用 |

**自己重建主题时**（`ThemeBuilder.Build` + `ThemeManager.Instance.Apply`，见《自定义主题》指南）必须补这段，否则动效还是旧主题的：

```csharp
using Av.Animation;
if (Application.Current?.Resources is Avalonia.Controls.ResourceDictionary rd)
{
    if (!AnimationBootstrap.IsInitialized)
        AnimationBootstrap.InitializeFromKeys(AvDesignHost.ThemeKeysPath, rd);
    else
        AnimationBootstrap.ReinitializeFromKeys(AvDesignHost.ThemeKeysPath, rd);

    AnimationBootstrap.InitializeFromResources(rd);   // 按新资源重载过渡 + 订阅主题变更（注意：不重建运行器）
}
```

与 `ThemeManager` 的关系：`InitializeFromResources` 内部会订阅 `ThemeManager.Instance.ThemeChanged`（源码如此），之后 `ThemeManager.Apply(...)` 会自动按当前 `Application.Resources` 重载过渡；但**这个自动同步同样只重载过渡与静态属性，不重建运行器**（时长令牌本来就不影响运行器，见下节）。另外主题顺序也有要求：先 `Apply` 主题字典，再设 `RequestedThemeVariant`（否则颜色可能闪回旧主题）。

### 时长令牌 `Av.Duration.*` 目前不会影响运行器（"我改了时长为什么不生效"）

运行器是在首次初始化时**按值捕获**当时的 `DurationProvider`（`AnimationBootstrap.InternalInitialize` 里 `new AnimationRunner(_timeSource, EasingRegistry, DurationProvider, …)` 那一行），而 `InitializeFromResources` 只替换静态属性 `AnimationBootstrap.DurationProvider`、**不重建运行器**；标准链路 `AvDesignHost.ApplyTheme` 又是先 `InitializeFromKeys`（此时建运行器，拿到默认的 `DefaultDurationProvider`）后 `InitializeFromResources`。结果：**运行器实际用的是硬编码默认时长**——`Scale`：Press 80 / Release 110 / Hover 120 / 其余 120 ms；其他种类：Press 90 / Release 120 / 其余 130 ms。改主题里的 `Av.Duration.*` 不会改变动效快慢。

要让 `Av.Duration.*` 生效，只能在**首次初始化之前**替换（`ResourceDurationProvider` 是公开类型，构造参数是内部回退 provider）：

```csharp
using Av.Animation;
using Av.Animation.Runtime.ValueDurations;

AnimationBootstrap.ConfigureProviders(
    duration: new ResourceDurationProvider(new DefaultDurationProvider()));
AvDesignHost.Configure();   // 之后才建运行器 → 它读 Application.Current.Resources 里的 Av.Duration.*
```

同样的"按值捕获"适用于运行器持有的 `EasingRegistry`、`Options`（`OverrideDefaultDuration` / `BlendMode` / `DefaultConflictPolicy` 都从它读）。

## 六、坑（按"写错会怎样"排）

1. **过渡名写错/不存在**：`Play` 静默返回 `false`，界面毫无反应、也**不会抛异常**。查不到时先看名字大小写与 `AnimationBootstrap.Registry`（`TryGet` 区分大小写）。
2. **换主题不重新引导**：速览"自己重建主题该补哪段"看 §五。另外注意 **`Av.Duration.*` 令牌目前根本影响不到运行器**（运行器按值持有了默认时长提供者，`InitializeFromResources` 不重建运行器，详见 §五"时长令牌"）——所以"改时长没反应"不是重引导的问题。
3. **缓动键拼错不报错**：第三段未命中缓动注册表时**按线性播放**（只认内置 6 条 + `Av.Curve.*` 注册的键）。内置主题自己用到的 `Standard` 目前就不在注册表内——想要曲线感，请写内置键名（`Accelerate` / `Decelerate` / `AccelerateDecelerate` / `Emphasized` / `Overshoot` / `Linear`），或自己 `AddOrReplace` 注册同名曲线。
4. **Kind 写错 → 整行被丢弃**：不在 `TransitionKind` 里的名字（`ShadowDepth`、`Height`、`Width`…）会记一条 `Error` 级 `ParseIssue`（`Unknown kind '...'`）并丢掉整行，过渡直接不存在（连带落到坑 1）。内置主题里有 **3 条这样的真实行**：`keys.toml` 的 `ElevationChange=ShadowDepth:SM:Emphasized`（**未注释**，不是示例行）、`tokens/navmenu.toml` 的 `NavMenu.Expand=Height:MD:Decelerate` 与 `NavMenu.Collapse=Height:SM:Accelerate`；`tokens/button.toml` 里还有**注释掉**的 `ShadowDepth`/`Delay`/`Repeat` 示例行，照抄并取消注释同样会失败。
5. **取值令牌缺失**：终点按 §3.3 的表走（`Scale`/`Opacity` 兜底 `1`、平移/旋转写死 `0`、颜色退化为起点、`Margin`/`CornerRadius` 与 `Elevation` 停在起点），多数情况表现为"看不出动过"，并且都记一条 `MissingResource` 警告。要给自定义 `Scope` 加缩放，得提供 `Av.Double.{Scope}.PressScale` 之类的资源。
6. **`Elevation` 默认看不到阴影**：默认 `ElevationApplier` 只是把层级存进控件资源 `__ElevationLevel`，**不产生任何视觉变化**；要真阴影必须经 `AnimationBootstrap.ConfigureProviders(elevation: ...)` 替换实现（这一项**不受**"运行器按值捕获"影响，适配器每次是现读静态属性）。
7. **`CornerRadius` / `Margin` 是四通道适配器，写法有别**：
   - `CornerRadius` 目标**必须是 `Border`**（`Margin` 须为任意 `Control`）；
   - 取值：写 `@资源键` 时走向量解析——资源值必须是能被解析成向量的形态（`double[]` / `CornerRadius` / `Thickness` / 分隔字符串，分隔符优先级 `|` > `;` > `,`；**单个数字的字符串会按四值铺开**）；**单个 `double` 资源不行**（向量解析不接受裸 `double`）；`ExplicitTo` 也会按四角铺开（但 DSL 写不出 `ExplicitTo`，只能在代码里 `new TransitionStep(...)`）；
   - **标量关键帧对它无效**：`{0=4,1=12}` 不会驱动四通道插值（多通道适配器只在关键帧带 `Channels` 时才用它的末帧值，采样时也只认 `Channels`）→ 表现为完全不动。要动就写**多通道关键帧**：`{0=4|4|4|4,1=12|12|12|12}`（四角顺序 **左上\|右上\|右下\|左下**）；
   - 不写取值键、也不写关键帧时终点 = 起点（不动）。
8. **`Pulsate` 的低透明度取值是"scope 优先、Button 回落、最后 `0.4`"**：先取 `Av.Double.{Scope}.LoadingPulsateOpacityLow`（Scope 取时长键首段，键形如 `Xxx.State` 才推断）→ 再回落 `Av.Double.Button.LoadingPulsateOpacityLow` → 最后兜底 `0.4`（api 文档里"硬编码 Button 系列、不随 scope 变"的说法已过时）；起点固定 `ExplicitFrom ?? 1.0`，不读当前 `Opacity`。`Ripple` 的填充色取 `Av.Color.{Scope}.RippleFill`（缺省白色 35% 透明）。
9. **`Play` 不在本帧写值**：启动后从下一帧心跳（默认 16ms、UI 线程）开始推进；紧接着读属性会读到旧值。
10. **`AnimationOptions` 传晚了没用**：运行器持有初始化时传入的实例，初始化之后再 `ConfigureProviders(options: ...)` 不会改变已建好的运行器行为（要重引导才生效）。
11. **`IgnoreIfRunning` / `QueueAfter` 的静默性**：前者直接丢弃本次播放，后者的占位序列不在 `GetActive()` 里、只能 `Cancel(target, null)` 清掉（按种类取消命不中它）——这两种情况下 `Play` **都返回 `true`**（它只报"过渡存在、请求已受理"），所以**不要用 `Play` 的返回值判断动画是否真的开始了**。
12. **`Cancel` 不回滚属性值**：只停止推进，控件会停在取消那一刻的值上。

**怎么查为什么没动**：`AnimationBootstrap.Issues`（`ParseIssue`：`SourceFile`/`Line`/`Raw`/`Message`/`Severity`/`Category`，`Error` 会丢行、`Warning` 只记录）＋ `AnimationBootstrap.Service?.GetActive()`；可视诊断窗口见 `Av.Animation.Diagnostics.DiagnosticsWindow`（有 `Issues`/`Active` 集合，关闭时**必须** `Dispose()` 停掉刷新定时器）。

## 七、来源

- `Av.Design/documentation/api/Av.Animation.md`（`AnimationBootstrap`、`TransitionBehavior`、`ScaleTransitionBehavior`、`TransitionKind`、`IAnimationService`、`AnimationConflictPolicy`、`AnimationBlendMode`、`AnimationOptions`、各适配器的说明与兜底约定）
- `Av.Design/documentation/guides/theme-customization.md` 第三节（换主题后重新引导动画的官方写法）
- 源码核实（文档不足或与文档不一致处，均以此为准）：`Av.Animation/Behaviors/TransitionBehavior.cs`、`Behaviors/ScaleTransitionBehavior.cs`、`Core/Parser/TransitionParser.cs`、`AnimationBootstrap.cs`、`Runtime/Service/AnimationService.cs`、`Runtime/Runner/AnimationRunner.cs`、`Runtime/Adapters/*AnimationAdapter.cs`（含 `MultiChannelTargets.cs`）、`Runtime/Easing/EasingProvider.cs`、`Runtime/ValueDurations/ResourceDurationProvider.cs`、`Av.Design/AppHost.cs`
- 主题令牌真源：`Themes/keys.toml` 与 `Themes/tokens/*.toml`（过渡名、当前值、含无效 Kind 的行）
- 仓库测试（可复现的失败断言）：`Av.Animation.Tests/AnimationBootstrapKeysTests.cs`（`ElevationChange` 的 `Unknown kind 'ShadowDepth'`、`Page.Enter` 的 `Expect Kind:Duration:Easing`）
- `Gallery/App.axaml.cs`（`AnimationBootstrap.Shutdown` 的调用位置）、`Gallery/Views/AnimationDemo/`（原生 `<Style.Animations>` 展示动画示例，非本册用法）
