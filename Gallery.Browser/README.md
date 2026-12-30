# AvGallery.Browser — 组件库 Web 示例（Avalonia Browser / WASM）

独立的精简浏览器宿主工程，用于把 Av.Design 组件库的演示页面发布为静态网站。桌面 Gallery（`Gallery/`）保持原样，不参与本工程的构建。

## 和桌面 Gallery 的关系

- 通过链接编译复用 `Gallery/` 下的页面（`Views/`）、ViewModel、`Styles/`、`Assets/` 与 `AppShellView`，程序集名固定为 `AvGallery`，因此所有 `avares://AvGallery/...` 与 `x:Class` 路径保持一致。
- 浏览器端替代实现（不编译桌面原文件）：
  - `App.axaml(.cs)`：单视图启动，初始化 Overlay、路由与主题；`PrimaryFont` 指向随包字体。
  - `Services/BrowserThemeBootstrap.cs`：WASM 无本地文件系统，直接从 `Av.Design` 嵌入资源读取 `Themes/**/*.toml`，在内存中展开 `#include` 后构建主题（不调用依赖临时目录的 `AvDesignHost.Configure()`）。
  - `Services/ThemeService.cs`：与桌面同名公开成员，主题构建走内存。
  - `RouteConfig/RouteRegistry.cs`、`Views/Shared/AppShellViewModel.cs`：剔除依赖桌面窗口/文件系统的 `ThemeEditor`、`ThemeDemo`，其余 41 个演示页全部保留。
  - `Controls/DemoFooter.axaml.cs`：隐藏「调整外观」入口；API 表从嵌入的 XML 文档资源读取。
- 中文字体：`Assets/Fonts/NotoSansCJKsc-{Regular,Medium,Bold}.otf` 是按仓库源码用到的字符裁剪后的 Noto Sans CJK SC 子集（约 2.2 MB），构建时作为 `AvaloniaResource` 打包，页面通过 `avares://AvGallery/Assets/Fonts#Noto Sans CJK SC` 引用；Medium 用于对齐桌面端 `FontWeight="Medium"` 的字重。
- 裁剪：`AvGallery` 与全部 `Av.*` 程序集设为 `TrimmerRootAssembly`，避免 WASM 链接器裁掉 `ViewLocator` 动态创建的类型以及 `AvDesignHost` 按 URI 加载的预编译 XAML。

## 本地运行

需要 .NET 10 SDK（仓库根目录的 `global.json` 已把 SDK 锁定在 10.0.x；用 .NET 11 SDK 构建会跳过 SkiaSharp 原生链接，浏览器启动时报 `SkiaSharp.SKImageInfo` 初始化失败），并安装 wasm-tools 工作负载（只需一次）：

```bash
dotnet workload install wasm-tools
```

发布为静态站点：

```bash
dotnet publish Gallery.Browser/AvGallery.Browser.csproj -c Release -o dist --nologo
python3 -m http.server 8080 -d dist/wwwroot
```

浏览器打开 <http://localhost:8080/>。站点内全部使用相对路径，可部署在任意子路径（例如 GitHub Pages 的 `https://<user>.github.io/<repo>/`）。

发布后可确认 SkiaSharp 原生库已链进运行时（无输出即异常）：

```bash
grep -a -q "sk_colortype_get_default_8888" dist/wwwroot/_framework/dotnet.native.*.wasm && echo OK
```

## 部署到 GitHub Pages

仓库已提供 `.github/workflows/pages.yml`：推送到默认分支 `main` 后自动安装 `wasm-tools`、发布并上传 `dist/wwwroot` 到 GitHub Pages（`github-pages` 环境只允许默认分支部署）。

当前线上地址：<https://freetimeworker.github.io/av.design/>。

首次使用需在 GitHub 仓库 **Settings → Pages → Build and deployment → Source** 选择 **GitHub Actions**（工作流里的 `configure-pages` 也尝试自动开启）。

## 更新中文字体子集

如果演示页面新增了仓库源码中未出现过的汉字，可重新裁剪字体（需要 `fonttools`）：

```bash
# 收集仓库文本中的字符到 /tmp/fonttext.txt 后：
pyftsubset /usr/share/fonts/noto-cjk/NotoSansCJK-Regular.ttc --font-number=2 \
  --text-file=/tmp/fonttext.txt \
  --output-file=Gallery.Browser/Assets/Fonts/NotoSansCJKsc-Regular.otf \
  --layout-features='*' --name-IDs='*' --notdef-outline --recommended-glyphs
# Medium / Bold 同理（NotoSansCJK-Medium.ttc、NotoSansCJK-Bold.ttc 均取 --font-number=2）
```
