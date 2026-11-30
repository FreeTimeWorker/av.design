# 自定义主题 / 换主色 / 主题编辑器

> 什么时候读这篇：`AvDesignHost.SetThemeVariant()` 的明暗切换**不够用**的时候——要换主色、要按业务改设计令牌、要做"主题编辑器"这类界面。

组件库的主题是 **TOML 设计令牌**驱动的：`keys.toml` 汇总各 `tokens/*.toml`，再由 10 档语义色阶生成整棵主题字典。这套令牌随包分发、运行期物化到磁盘，所以**不需要**你在项目里放任何 `.toml` 文件就能用；而当你确实要定制时，也是基于它来改。

> **已经在主题编辑器里调好了主题，只想知道怎么用到业务项目？** 直接读 [`user-theme.md`](user-theme.md)——导出 `*.user.toml` → 放进项目 `Themes/` → 启动一行 `AvDesignHost.UseUserTheme(...)`，明暗切换还会自动保留它。本篇讲的是底层机制与各种写法。

---

## 一、拿到底座的 keys.toml 路径

```csharp
using Av.Design;

string keysPath = AvDesignHost.ThemeKeysPath;    // %TEMP%\Av.Design\<包版本>\keys.toml
string themesDir = AvDesignHost.ThemesDirectory; // 同目录（tokens/*.toml 所在）
```

这两个属性会触发主题物化（幂等，同版本只写一次）。`AvDesignHost.Configure()` 内部走的就是同一个源，所以**路径与运行时实际生效的主题必然一致**。

---

## 二、按层级选做法

### 层级 1：只要明暗切换

```csharp
AvDesignHost.SetThemeVariant(isDark: true);
```

### 层级 2：换主色（保留整套令牌语义）

```csharp
using Av.Theme.Runtime;   // ThemeBuilder, ThemeManager

var result = ThemeBuilder.Build(new ThemeBuilder.Options
{
    Name    = "AppTheme",
    IsDark  = isDark,
    KeysTomlPath = AvDesignHost.ThemeKeysPath,  // 以包内置主题为底座
    PrimaryBase  = ThemeBuilder.FromHex("#1677FF"), // 只换主色基准
});
ThemeManager.Instance.Apply(result.Theme);
```

### 层级 3：改具体令牌（主题编辑器 / 业务自定义）

```csharp
using Av.Theme.Runtime;
using Av.Theme.Tokens;    // ThemeOverrides

var overrides = new ThemeOverrides(/* 你的覆盖集，可变会话状态 */);
var result = ThemeBuilder.Build(new ThemeBuilder.Options
{
    Name         = "AppTheme",
    IsDark       = isDark,
    KeysTomlPath = AvDesignHost.ThemeKeysPath,
    Overrides    = overrides,
});
ThemeManager.Instance.Apply(result.Theme);
```

`ThemeOverrides` 的具体形状见 `api/Av.Theme.md`。改完 `overrides` 重新调 `Build` + `Apply` 即可实时生效（这就是主题编辑器的核心循环：读令牌 → 改覆盖集 → 重建）。

> **覆盖集来自主题编辑器导出的 `*.user.toml` 文件？** 用宿主入口更省事：
> `AvDesignHost.UseUserTheme("Themes/MyTheme.user.toml")` —— 覆盖会被宿主记住，
> 之后 `SetThemeVariant()` 换明暗自动带上它重建，第三节那两条顺序/动画处理也不用自己写。
> 完整落地步骤见 [`user-theme.md`](user-theme.md)。

---

## 三、两个必须注意的点

**1. 顺序：先 `Apply` 主题字典，再设 `RequestedThemeVariant`。**

```csharp
ThemeManager.Instance.Apply(result.Theme);                       // 先让 flat 字典是新值
Application.Current!.RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
```

反过来的话，Avalonia 触发 `DynamicResource` 重解析时可能读到旧值，表现为"颜色闪回旧主题"。

**2. 动画要跟着重新引导。** 动画系统的时长/缓动也来自令牌，换了 keys 之后必须重同步，否则动效还是旧主题的：

```csharp
using Av.Animation;

if (Application.Current?.Resources is Avalonia.Controls.ResourceDictionary rd)
{
    if (!AnimationBootstrap.IsInitialized)
        AnimationBootstrap.InitializeFromKeys(keysPath, rd);
    else
        AnimationBootstrap.ReinitializeFromKeys(keysPath, rd);

    AnimationBootstrap.InitializeFromResources(rd);
}
```

（`AvDesignHost.Configure()` 已经做过一次；只有你自己重建主题时才需要重做。）

---

## 四、令牌命名约定

| 形态 | 例子 | 含义 |
|---|---|---|
| `Av.Color.<Semantic>.<Step>` | `Av.Color.Primary.500` | 语义色的某一档（50~900） |
| `Av.Brush.<Semantic>.<Step>` | `Av.Brush.Primary.500` | 画刷（供 `Background`/`Foreground` 用） |
| `Av.Brush.<组件>.<语义>` | `Av.Brush.Empty.Icon` | 组件专用色 |
| `Av.Double.<组件>.<语义>` | `Av.Double.ButtonIconGap.MD`、`Av.Double.NavMenu.Width` | 尺寸/间距类数值 |
| `Av.FontFamily.<语义>` | `Av.FontFamily.Base` | 字体族 |
| `Av.Transition.<名称>` | `Av.Transition.Button.Press` | 动画过渡声明（`Kind:Duration:Easing`） |

组件模板里一律用 `DynamicResource` 引用这些键——这也是为什么"换主题"能立即生效、而不用重建控件。

> **自定义控件想跟随主题**：也照这套命名（`Av.Brush.<你的组件>.<语义>`），并在 `keys.toml` 的 include 链里补上你的令牌文件即可参与统一换肤。

---

## 五、做主题编辑器的思路

可运行的完整实现见 `av-gallery` 示例工程（`ThemeEditor` 页面）：

1. 启动时 `AvDesignHost.Configure()`，拿到 `AvDesignHost.ThemeKeysPath`；
2. 用 `KeysTomlParser` 解析出令牌图（供 UI 列出可编辑项）；
3. 用户改动写进 `ThemeOverrides`，按上面的层级 3 重建并 `Apply`；
4. 需要持久化时，把覆盖集另存为 `*.user.toml`（`ThemeUserFile.Save`），下次启动 `ThemeUserFile.Load` 读回来再 `Build`；
5. 保存路径选 `%LOCALAPPDATA%\<你的应用>\` 之类**可写**位置——不要写应用安装目录（`Program Files` 只读会失败）。

> 主题物化目录在 `%TEMP%` 下，**不要**把用户的主题文件写进去：换包版本会整体重建该目录。

**编辑器产物怎么回到业务项目**（这是编辑器之外的另一半）：把 `*.user.toml` 放进项目 `Themes/` 目录 + 启动调
`AvDesignHost.UseUserTheme(...)` 即可，明暗切换自动保留；若不落文件而是运行期换主题，`UseUserTheme(路径)` 也可随时换。
完整说明（目录约定、csproj 复制、常见问题、手写格式）见 [`user-theme.md`](user-theme.md)。
