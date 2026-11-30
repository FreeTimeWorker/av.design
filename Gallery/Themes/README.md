# Themes —— 自定义主题目录（本工程即示范）

把主题编辑器导出的 **`*.user.toml`** 放进本目录，应用启动时自动加载生效（见 `App.axaml.cs` 里那段按目录扫描的代码）。
本目录当前为空 = 用 `Av.Design` 包内置的默认主题。

## 试一下

1. 在本工程「主题编辑器」页调一个主题，点「保存 .user.toml」（默认落到 `%LOCALAPPDATA%\AvGallery\`）；
2. 把文件复制到本目录；
3. 重新 `dotnet run` —— 启动就是你的主题，顶栏切明暗时它也会被保留（`AvDesignHost.SetThemeVariant` 会带着覆盖重建）。

## 这就是你项目里该抄的做法

`av-app` 骨架模板（`dotnet new av-app`）已内置同样的一段代码 + csproj 复制规则，可以直接用。
业务项目的完整说明（目录约定、csproj 一行、启动一段、手写 TOML 格式、常见问题）见组件库包内
`documentation/guides/user-theme.md`。

> 与 `Services/ThemeService.cs` 的分工：`ThemeService` 负责**运行期**换主色 / 切明暗 / 主题实验台的即时构建；
> 本目录负责**定稿后**把主题固化进项目。两者都通过 `ThemeManager` 落到同一棵主题上，不冲突。
