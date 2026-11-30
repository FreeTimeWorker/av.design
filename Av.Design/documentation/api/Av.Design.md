# Av.Design

## `Av.Design.AvDesignHost`

> 类 · 静态类

Av 组件库单包消费入口：一行引导 —— 合并全部组件样式 + 应用默认主题 + 初始化动画/主题变体跟踪。 使用方在 App 初始化完成后调用一次： 
```
AvDesignHost.Configure();
```


要用主题编辑器导出的自定义主题，再接一行 

Av.Design.AvDesignHost.UseUserTheme(System.String,System.Nullable{System.Boolean})

（宿主会记住该覆盖， 

Av.Design.AvDesignHost.SetThemeVariant(System.Boolean)

 切明暗时自动带上）：


```
AvDesignHost.UseUserTheme(Path.Combine(AppContext.BaseDirectory, "Themes", "MyTheme.user.toml"));
```

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `IsConfigured` | `bool` | get; set | 已引导完成（幂等保护，绑定具体 Application——测试环境每用例新建 App 时需重新引导）。 |
| `UserThemePath` | `string` | get; set | 当前生效的用户主题文件（`*.user.toml`）路径——由 Av.Design.AvDesignHost.UseUserTheme(System.String,System.Nullable{System.Boolean}) 设置， Av.Design.AvDesignHost.ClearUserTheme(System.Nullable{System.Boolean}) 清空；未应用用户主题时为 `null`。 |
| `HasUserTheme` | `bool` | get | 当前是否已应用用户主题覆盖（Av.Design.AvDesignHost.UseUserTheme(System.String,System.Nullable{System.Boolean}) 成功后为 true）。 |
| `ThemeKeysPath` | `string` | get | 内置默认主题的 keys.toml 物化路径（`%TEMP%\Av.Design\<包版本>\keys.toml`）。 需要自定义主题 / 换主色 / 做主题编辑器时，把它传给 `ThemeBuilder.Options.KeysTomlPath`，即可以包的默认主题为基底构建自己的主题。 首次访问会触发物化（幂等，同版本只写一次）。 |
| `ThemesDirectory` | `string` | get | 内置默认主题所在目录（keys.toml 与 tokens/*.toml）。自定义主题要保留 `#include` 相对引用时， 以本目录为基准解析相对路径。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Configure()` | `void` | 引导入口：以当前 Application 为宿主。等价于 Configure(Application.Current)。 |
| `Configure(Application app)` | `void` | 引导入口：合并组件样式 + 应用默认主题 + 初始化动画/主题变体跟踪。 对同一 Application 幂等；换新 Application（如测试环境每用例新建 App）会重新完整引导。 |
| `SetThemeVariant(bool isDark)` | `void` | 切换明暗主题：重建主题字典（颜色按 IsDark 重新生成）+ 设置请求变体 + 重同步动画。 已应用用户主题时，用户覆盖会在新变体下重新套用（Av.Design.AvDesignHost.UseUserTheme(System.String,System.Nullable{System.Boolean})）。 |
| `UseUserTheme(string userThemePath, bool? isDark)` | `void` | 应用主题编辑器导出的用户主题覆盖文件（`*.user.toml`）：以内置主题为底座 + 文件里的覆盖集构建主题。   与手工调   `ThemeBuilder.Build`   的差别：宿主**记住**这份覆盖，之后   Av.Design.AvDesignHost.SetThemeVariant(System.Boolean)   切明暗会自动带上它重建——不会被悄悄打回默认主题。  需先调用   Av.Design.AvDesignHost.Configure  。文件不存在/格式非法直接抛异常（启动即暴露，不静默降级）。 |
| `ClearUserTheme(bool? isDark)` | `void` | 移除用户主题，回到内置默认主题（Av.Design.AvDesignHost.SetThemeVariant(System.Boolean) 不再带用户覆盖）。 |

| 字段 | 类型 | 说明 |
|---|---|---|
| `ComponentStyles` | `IReadOnlyList<string>` | 组件样式清单（avares://…/Themes/Generic.axaml）——新增组件后在此登记。 |
| `DefaultThemeName` | `string` | 默认主题名。 |


