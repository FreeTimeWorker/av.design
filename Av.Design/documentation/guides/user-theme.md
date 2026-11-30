# 把编辑好的主题用到你的项目（*.user.toml）

> 什么时候读这篇：你在 **`av-gallery` 的「主题编辑器」**里调好了主色 / 令牌 / 色阶，现在要**让业务项目也用上这套主题**。

主题编辑器导出的是一份**增量覆盖文件** `*.user.toml`——只记录你改了哪些东西。你的项目**不需要**拷贝任何 `tokens/*.toml`、**不需要**在项目里放整套主题，只要把这个小文件放进约定目录 + 两行启动代码。

---

## 一、三步落地

### 第 1 步：导出

在 `av-gallery`（`dotnet new av-gallery -o Gal` 生成）里打开左侧「主题编辑器」页 → 调主题 → 点顶栏 **「保存 .user.toml」**。
默认落点是 `%LOCALAPPDATA%\AvGallery\<主题名>.user.toml`，路径框可改成任意位置。

### 第 2 步：放进项目的 `Themes/` 目录

```
MyApp/
├── MyApp.csproj
├── App.axaml.cs
└── Themes/
    └── MyTheme.user.toml      ← 复制到这里
```

**为什么是 `Themes/`**：这是本库的约定目录（`av-app` 骨架模板已按此生成）。代码按 exe 所在目录找它，所以文件必须**跟随构建输出**，在 csproj 里加一条（`av-app` 生成的工程已经有）：

```xml
<ItemGroup>
  <None Update="Themes\**\*.user.toml" CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
```

> 目录里放多个 `*.user.toml` 时，取**文件名最小**的那个（按序号比较）。想同时保留多套主题就先只留一个。

### 第 3 步：启动时接一行

`App.axaml.cs` 的 `OnFrameworkInitializationCompleted` 里，紧跟在 `Configure()` 之后：

```csharp
AvDesignHost.Configure();

// 自定义主题：Themes/ 下的 *.user.toml 存在就应用（不存在则用包内置默认主题）
var themeDir = Path.Combine(AppContext.BaseDirectory, "Themes");
var userTheme = Directory.Exists(themeDir)
    ? Directory.EnumerateFiles(themeDir, "*.user.toml").OrderBy(f => f, StringComparer.Ordinal).FirstOrDefault()
    : null;
if (userTheme != null) AvDesignHost.UseUserTheme(userTheme);
```

不想按目录扫描、想写死文件名也可以：

```csharp
AvDesignHost.UseUserTheme(Path.Combine(AppContext.BaseDirectory, "Themes", "MyTheme.user.toml"));
```

> `UseUserTheme` 必须在 `Configure()` 之后调用（宿主此时已就绪）；文件不存在或 TOML 格式非法会**直接抛异常**，启动即暴露——这是刻意的，避免主题悄悄不生效却查不出原因。

---

## 二、明暗切换会自动保留自定义主题（这是重点）

`AvDesignHost` **记住**了当前用户主题。项目里切换明暗照旧：

```csharp
AvDesignHost.SetThemeVariant(isDark: true);   // 用户覆盖会在暗色下重新套用
```

不需要你自己重建主题，也不会被打回包内置默认主题。

相关的宿主 API（都在 `AvDesignHost` 上）：

| 成员 | 用途 |
|---|---|
| `UseUserTheme(path, isDark: null)` | 应用 `*.user.toml`；`isDark` 不传 = 沿用 `App.axaml` 声明的变体，显式传值则同时切变体 |
| `ClearUserTheme(isDark: null)` | 丢掉用户主题，回到包内置默认主题 |
| `UserThemePath` | 当前生效的用户主题文件绝对路径（未应用时为 `null`），排查"到底加载了没有" |
| `HasUserTheme` | 当前是否已应用用户主题覆盖 |

> **不要把 `*.user.toml` 塞进 `%TEMP%\Av.Design\<版本>`**（那是包内置主题的缓存目录，换包版本会被整体重建）。
> 也不需要动 `AvDesignHost.ThemesDirectory`——那是只读底座，你的文件放**自己项目**里。

---

## 三、文件里能写什么

格式由 `Av.Theme.Runtime.ThemeUserFile` 定义，**只写改动项**，三层可选：

```toml
[meta]
name = "我的主题"                # 主题名，会进 ThemeDefinition.Name

[base]                          # L1 角色基准色（7 个角色；其余档位按亮度曲线自动派生）
Primary = "#0FA968"             # Primary/Secondary/Neutral/Info/Success/Warning/Error
Warning = "#F59E0B"

[palette]                       # L2 色阶逐档覆盖（50~900；可选，做精细微调才用）
"Primary.600" = "#0B8A55"

[override]                      # L3 任意令牌逐键覆盖
"Av.Brush.Select.Background" = { from = "palette:Neutral:100", alpha = 0.9 }
"Av.Double.ButtonIconGap.MD"  = { from = "literal:6" }
```

- `[override]` 的 `from` 语法与主题令牌来源一致：`palette:Role:Step` / `color:Av.Color.*` / `brush:Av.Brush.*` / `oklch:L:C:H` / `literal:值`；`alpha` 取 0~1。
- 值越界、角色名写错、键名不带 `.` 都会在**加载时**报错（`FormatException`），不会静默生效一半。
- 手工写这份文件完全可以——编辑器只是生成它的可视化工具。

> 换主色其实用 `UseUserTheme` 就够了：不加任何 `[override]`，只写 `[base] Primary` 就是"整套主题跟着换主色"。

---

## 四、常见问题

**Q：改完主题文件没变化？**
① 确认文件在**输出目录**里（`bin\Debug\net10.0\Themes\`，而不是只在源码目录）——`CopyToOutputDirectory` 那行是否加了；② 目录里有多个 `*.user.toml` 时生效的是文件名最小的那个；③ 用 `AvDesignHost.UserThemePath` 打印实际加载路径。

**Q：启动报 `FileNotFoundException: 用户主题文件不存在`。**
路径是按 `AppContext.BaseDirectory`（exe 所在目录）拼的。单文件发布同样有效——`Themes\**\*.user.toml` 属于内容文件，会与 exe 一起被拷出。

**Q：报 `user.toml [base] contains unknown role 'xxx'`。**
角色名只能是 `Primary / Secondary / Neutral / Info / Success / Warning / Error`，区分大小写不敏感但拼写要对。

**Q：想要多套主题（例如浅色一套、深色一套）？**
目前是一份覆盖 + 明暗两条亮度曲线（`SetThemeVariant` 自动重建），不需要写两份文件。真要按业务场景切换多套，运行期调 `UseUserTheme(路径)` 换文件即可。

**Q：想在运行期做"换主题预览"？**
那就是编辑器自己的场景了：直接照 `av-gallery` 的 `Services/ThemeService.cs`（工作副本 + `ThemeBuilder.Compose` + `ThemeManager.Apply`），这里给的是**定稿后落地到项目**的路径。

---

## 五、不用宿主 API 的手工写法（了解即可）

需要完全自管主题生命周期的场景（多套主题并存、按页面切主题），可以自己走底层：

```csharp
using Av.Theme.Runtime;

var overrides = ThemeUserFile.Load(path);                  // 解析 *.user.toml
var result = ThemeBuilder.Build(new ThemeBuilder.Options
{
    Name         = overrides.Name,
    IsDark       = isDark,
    KeysTomlPath = AvDesignHost.ThemeKeysPath,             // 以内置主题为底座
    Overrides    = overrides,
});
ThemeManager.Instance.Apply(result.Theme);
Application.Current!.RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
// 动画也要重同步（AnimationBootstrap.ReinitializeFromKeys）……
```

代价：上面这些（含动画重同步）**每一次换明暗都得重做一遍**，而 `UseUserTheme` + `SetThemeVariant` 已经把这段收进库里。除非确有需要，否则用宿主 API。
