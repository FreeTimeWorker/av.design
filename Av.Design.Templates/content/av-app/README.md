# AvApp

基于 **Av.Design** 组件库单包（`Av.Design`）的 Avalonia 桌面应用骨架，已接好组件样式、默认主题与浅色/深色切换。

## 运行

```bat
dotnet run
```

启动后可见：顶栏（标题 + 深色模式开关）、左侧 `AvNavMenu` 导航、右侧内容区（两个示例页：组件速览 / 表单示例）。

> **环境要求**：`.NET 10`（`Av.Design` 只提供 `net10.0`）。
> 还原只需团队内网 BaGet 私服一个源——组件库与该私服镜像的 Avalonia 等依赖都从这里取（地址与配置样例见团队内部文档）。

## 骨架约定（这三条是本模板的全部要点）

1. **引导只写一行**：`App.axaml.cs` 里 `AvDesignHost.Configure()` —— 它合并全部组件样式、应用随包内置的默认主题、初始化动画。不要去手写 `<StyleInclude>` 或在项目里放 `.toml` 主题文件。
2. **命名空间统一**：XAML 里 `xmlns:av="https://av.design/ui"`，`Av.Design` 下所有组件都在这一个命名空间下。
3. **壳层与组件分层**：`App.axaml` 里的 `CardBackground` / `ShellSidebar` / `ShellBorder` 与字体基线是**应用外壳自己**的颜色，组件外观完全由 Av 主题令牌驱动——改组件外观请走主题（`AvDesignHost` / 主题令牌），不要在外壳里覆盖组件样式。

## 常见改动

| 想做什么 | 改哪里 |
|---|---|
| 加一个导航菜单项 | `ViewModels/MainWindowViewModel.cs` 的 `MenuItems` 列表（`new NavMenuItem("key", "标题")`） |
| 加一个页面 | 新建 `Views/XxxView.axaml`（`x:Class="AvApp.Views.XxxView"`，根元素 `UserControl`）+ 可选 VM，然后在 `MainWindowViewModel.OnSelectedKeyChanged` 的 `switch` 里登记 |
| 关掉示例页 | 从 `MenuItems` 与 `switch` 里删掉对应分支（`Views/HomeView*`、`Views/FormView*`、对应 VM） |
| 改深色默认值 | `App.axaml` 的 `RequestedThemeVariant`；运行期切换走 `AvDesignHost.SetThemeVariant(bool)` |
| 换主题/调色 | 走主题令牌体系，不要逐控件改样式（参见组件库主题文档） |

## 组件用法速查

`Views/HomeView.axaml` 里把 `AvButton` 的六变体、四尺寸、图标三通道、Loading、`Command` 点击反馈都列全了，可直接对照抄改；`Views/FormView.axaml` 是 `AvForm` + `AvFormItem` + `AvTextBox` / `AvNumberInput` / `AvSelect` / `AvSwitch` 的组合用法。

其余组件（`AvDataGrid` / `AvTree` / `AvTabs` / `AvDialog` / `AvDrawer` / `AvToast` 等）用法见组件库文档与示例应用。

## 升级组件库

```bat
dotnet add package Av.Design
```

每次发布都会 bump 版本号，升级通常**不需要**改 XAML 或主题文件。遇到
`XamlLoadException: No precompiled XAML found for avares://Av.X/Themes/Generic.axaml`
时先执行 `dotnet restore --force`（同版本号重打包的缓存问题），仍报错再联系维护者。
