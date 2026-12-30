# AvGallery —— Av.Design 组件库示例

**41 个组件演示页 + 主题编辑器 + 主题实验台**的完整可运行工程，作为 `Av.Design` 组件库的**用法参考**：

> **在线体验（Web 版，不含主题编辑器 / 主题实验台）**：<https://freetimeworker.github.io/av.design/>

- 仓库内构建直接引用 `Av.Design` 项目源码（由 `av-gallery` 模板生成的项目则引用 `Av.Design` NuGet 单包，零项目引用——这正是同事在业务项目里的形态）；
- 每个组件一个页面，把该组件的主要属性、变体、交互都摆出来，可以**直接照抄或改造成业务页面**；
- 主题相关页面演示如何基于包内置主题做**换主色 / 改令牌 / 实时预览**。

## 运行

```bat
dotnet run
```

> **环境要求**：`.NET 10`（`Av.Design` 只提供 `net10.0`）。
> 仓库内构建从仓库项目直接编译 `Av.Design`；由模板生成的项目还原需能访问 `Av.Design` 所在源（团队内网 BaGet；它同时镜像 Avalonia 等上游依赖）。

## 展示页约定

- 页面基座样式在 `Styles/DemoStyles.axaml`：根容器 `ScrollViewer.demoScroll` + `StackPanel.demoPage`（内容区最大 1120 居中），说明 / 标题 / 卡片统一用 `demoSubtitle`、`demoSectionTitle`、`demoCard` 等样式类，颜色走 `Av.Brush.*` 语义令牌，明暗主题自动跟随；
- 每个演示页末尾的 `DemoFooter` 显示「使用示例」代码（可复制）、反射 + XML 文档生成的 API 属性表，以及跳转主题编辑器并预选该组件的「调整外观」按钮；
- 侧栏支持组件搜索（`Ctrl+K` 聚焦、`Esc` 清空），分类图标使用 `Av.Theme.Icons` 几何图标；
- 演示页截图基线（41 页 × 明暗）由 `tools/GalleryShots`（Avalonia Headless）采集：`bash scripts/capture-gallery.sh` 刷新基线，`bash scripts/capture-gallery.sh --check` 与基线比对并检查深色模式下的浅色残留。

## 这个工程演示了什么

### 1. 接入只写一行

`App.axaml.cs`：

```csharp
AvDesignHost.Configure();   // 并入全部组件样式 + 应用包内置默认主题 + 初始化动画（base 之前）
```

**不需要**手写 `<StyleInclude>`，**不需要**在工程里放任何 `.toml` 主题文件。`App.axaml` 里也不再登记组件样式。

### 2. 命名空间只有一个

XAML 里 `xmlns:av="https://av.design/ui"`，39 个组件都在这个命名空间下：

```xml
<av:AvButton Content="提交" Variant="Primary"/>
<av:Form><av:FormItem Label="姓名"><av:AvTextBox/></av:FormItem></av:Form>
```

### 3. 主题定制走"工作副本"

`Services/ThemeService.cs` 是**推荐做法**的范例：

- 包的**主题缓存**在 `%TEMP%\Av.Design\<包版本>`（由 `AvDesignHost.ThemeKeysPath` 暴露），**不要往里写**——换个包版本就整体重建；
- 本工程把包内置主题整树复制到 **`%LOCALAPPDATA%\AvGallery\theme-src`** 作为工作副本，所有构建、`#include` 展开、编辑都在副本上进行；
- 换主色/换明暗：`AvDesignHost.SetThemeVariant(isDark)`；自定义令牌：`ThemeBuilder.Build(new Options { KeysTomlPath = 工作副本的 keys.toml, Overrides = ... })` 后 `ThemeManager.Instance.Apply(theme)`。

更完整的说明见组件库包内的 `documentation/guides/theme-customization.md`。

### 4. 编辑器调好的主题怎么用到你自己的项目

「主题编辑器」页点 **「保存 .user.toml」** 导出的是一份**增量覆盖文件**，落到业务项目只要三步：

1. 把文件复制到项目的 **`Themes/`** 目录（本工程的 `Themes/` 就是示范，只是当前为空）；
2. csproj 里让它跟随输出：`<None Update="Themes\**\*.user.toml" CopyToOutputDirectory="PreserveNewest" />`；
3. `App.axaml.cs` 里 `Configure()` 之后接一段（编辑器页「复制接入代码」按钮可直接拷走）：

```csharp
var themeDir = Path.Combine(AppContext.BaseDirectory, "Themes");
var userTheme = Directory.Exists(themeDir)
    ? Directory.EnumerateFiles(themeDir, "*.user.toml").OrderBy(f => f, StringComparer.Ordinal).FirstOrDefault()
    : null;
if (userTheme != null) AvDesignHost.UseUserTheme(userTheme);
```

之后 `AvDesignHost.SetThemeVariant(isDark)` 切明暗会**自动带上**这份覆盖（宿主记住了它），不会被打回默认主题。
完整说明（目录约定、手写 TOML 格式、常见问题、多套主题）见包内 `documentation/guides/user-theme.md`。

### 5. 两个容易踩的时序点

- **先 `Apply` 主题字典，再设 `RequestedThemeVariant`**，否则 Avalonia 重解析 `DynamicResource` 时可能读到旧值（表现为颜色闪回旧主题）；
- **换主题后动画要重新引导**（`AnimationBootstrap.ReinitializeFromKeys(keys, resources)`），否则动效还是旧主题的时长/缓动。

`App.axaml` 里显式写了 `RequestedThemeVariant="Light"`：`Configure()` 按它判定初始明暗，用 `Default`"跟随系统"会出现 Av 主题浅色、而 FluentTheme 已转深色的观感不一致。

## 目录导航

| 路径 | 内容 |
|---|---|
| `Views/<组件>Demo/` | 各组件演示页（41 个） |
| `Views/ThemeEditor/` | 主题编辑器：预设卡、换主色、逐键覆盖、色阶微调、撤销/重做、存取 `*.user.toml`、复制接入代码 |
| `Views/ThemeDemo/` | 主题实验台：直接编辑 keys.toml / include 文件并实时构建预览 |
| `Themes/` | 自定义主题落点：放 `*.user.toml` 即随启动生效（示范"编辑器产物 → 业务项目"，当前为空） |
| `Views/Main/`、`Views/Shared/` | 导航壳（`AvNavMenu` + 内容区） |
| `RouteConfig/`、`Services/NavigationService.cs` | 路由注册与切页 |
| `Services/ThemeService.cs` | 主题服务（工作副本机制的核心） |

## 想从零开始一个自己的应用

用配套的应用骨架模板（更小、更快）：

```bat
dotnet new av-app -o MyApp
```

本工程更适合**当参考书读**：想看某个组件怎么用，直接打开对应 `Views/<组件>Demo/` 页面。
