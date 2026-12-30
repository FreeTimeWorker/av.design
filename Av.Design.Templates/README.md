# Av.Design.Templates

`dotnet new` 模板包，含两个模板：

| 模板 | 短名称 | 用途 |
|---|---|---|
| Av.Design 桌面应用骨架 | `av-app` | **从零开始一个项目**：顶栏 + `AvNavMenu` 导航壳 + 两页示例，最小可运行 |
| Av.Design 组件库示例（完整画廊） | `av-gallery` | **当参考书读**：41 个组件演示页 + 主题编辑器 + 主题实验台，只引 NuGet 包、零项目引用，可直接运行/照抄/改造成业务页面 |

两者都只引用 `Av.Design` 单包，`App.axaml.cs` 里的引导都只有 `AvDesignHost.Configure()` 一行
（`av-app` 还示范了主题编辑器导出文件的两行接入，见下）。

## 一、配置包源（一次性）

模板包与组件库都发布在团队内网 BaGet 私服：`http://<内网BaGet主机>:9999/v3/index.json`。
该私服同时镜像上游依赖（Avalonia 等，已实测），**只需这一个源**。

它是 HTTP 源，需显式允许不安全连接（NuGet 6.8+）：

```xml
<configuration>
  <packageSources>
    <add key="AvBaGet"
         value="http://<内网BaGet主机>:9999/v3/index.json"
         allowInsecureConnections="true" protocolVersion="3" />
  </packageSources>
</configuration>
```

## 二、安装模板

```bat
dotnet new install Av.Design.Templates --force
```

> **`--force` 是必须的。** NuGet 默认不把 HTTP 源纳入搜索，按包 ID 安装会报
> 「无法安装 Av.Design.Templates，没有配置任何 NuGet 源或这些源无效」——加 `--force` 即可。
> 若私服改用 HTTPS，则可去掉 `--force`。

## 使用

### 从零开始一个应用

```bat
dotnet new av-app -o MyApp
cd MyApp
dotnet run
```

生成内容：顶栏（标题 + 深色模式开关）+ 左侧 `AvNavMenu` 导航 + 内容区两页示例
（`AvButton` 六变体/四尺寸/图标/Loading/Command 点击反馈；`AvForm` + 输入控件表单）。
`App.axaml.cs` 里已经写好唯一必写的引导行 `AvDesignHost.Configure()`。

指定组件库版本（默认取模板发布时的当前版本，可回退对齐既有项目）：

```bat
dotnet new av-app -o MyApp --AvDesignVersion 0.6.0
```

### 要一份完整示例当参考

```bat
dotnet new av-gallery -o MyGallery
cd MyGallery
dotnet run
```

生成 **41 个组件演示页 + 主题编辑器 + 主题实验台**的完整工程：想看某个组件怎么用，直接打开
`Views/<组件>Demo/`。它也演示了主题定制的**推荐做法**——不写包的缓存目录，而是把包内置主题复制到
`%LOCALAPPDATA%\<项目名>\theme-src` 作为工作副本再编辑（见工程内 `Services/ThemeService.cs` 与 `README.md`）。

> `av-gallery` 的输出目录名会成为命名空间与程序集名（默认 `MyGallery`）；工作副本目录也随之取名。

### 用主题编辑器改出主题，再应用到自己的项目

`av-gallery` 里的 **主题编辑器**页面调好后点「保存 .user.toml」导出增量覆盖文件，然后在自己的项目里三步落地
（`av-app` 骨架已把这套放好，可以直接对照）：

1. 把 `.user.toml` 放进项目下的 `Themes/` 目录，并在 csproj 里让它跟着输出：

```xml
<ItemGroup>
  <None Update="Themes\**\*.user.toml" CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
```

2. `App.axaml.cs` 里在 `AvDesignHost.Configure();` 之后接一行：

```csharp
var userTheme = Path.Combine(AppContext.BaseDirectory, "Themes", "MyTheme.user.toml");
if (File.Exists(userTheme)) AvDesignHost.UseUserTheme(userTheme);
```

3. 之后 `AvDesignHost.SetThemeVariant(isDark)` 切明暗时会自动带上这份覆盖，不会被打回默认主题。

完整说明（含目录约定、就地改主题文件、常见问题）见包内 `documentation/guides/user-theme.md`。

## 模板参数

| 参数 | 说明 |
|---|---|
| `-o` / `--output` | 输出目录（也是默认项目名/命名空间来源） |
| `-n` / `--name` | 项目名（决定命名空间与程序集名） |
| `--AvDesignVersion` | 引用的 `Av.Design` 包版本（**仅 `av-app` 支持**；`av-gallery` 固定取模板发布时的版本） |

## 环境要求

- **.NET 10**（`Av.Design` 只提供 `net10.0`）
- 能访问团队内网 BaGet 私服（组件库与该私服镜像的 Avalonia 等依赖都从这里还原）

## 卸载

```bat
dotnet new uninstall Av.Design.Templates
```
