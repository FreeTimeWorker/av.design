# Themes —— 自定义主题放这里

把主题编辑器导出的 **`*.user.toml`** 放进本目录，应用启动时会自动加载并生效（`App.axaml.cs` 里那段
按目录扫描的代码）。目录里放多个文件时，取**文件名最小**的那个（按序号比较）。

## 文件从哪来

`av-gallery` 工程里的**「主题编辑器」**页面：挑主色 / 改逐键令牌 / 微调色阶，满意后点「保存 .user.toml」。
默认落点在 `%LOCALAPPDATA%\AvGallery\`，把它复制到本目录即可。

也可以手写，格式（只写改动项）：

```toml
[meta]
name = "我的主题"

[base]                      # L1：角色基准色（其余档位自动派生）
Primary = "#0FA968"

[palette]                   # L2：色阶逐档覆盖（可选）
"Primary.600" = "#0B8A55"

[override]                  # L3：任意令牌逐键覆盖（来源语法同主题令牌）
"Av.Brush.Select.Background" = { from = "palette:Neutral:100", alpha = 0.9 }
```

## 为什么要复制到输出目录

`App.axaml.cs` 按 `AppContext.BaseDirectory` 定位本目录（即 exe 旁边），所以本目录下的
`*.user.toml` 通过项目文件里的这一行跟随构建输出：

```xml
<ItemGroup>
  <None Update="Themes\**\*.user.toml" CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
```

改完主题文件**重新构建**（或直接覆盖输出目录里的那份）即可看到效果，无需改任何 C# 代码。

## 想在运行中改主题

- 明暗切换：`AvDesignHost.SetThemeVariant(isDark: true)` —— 用户主题会被保留并重建；
- 换一份主题文件：`AvDesignHost.UseUserTheme(路径)`（可传 `isDark:` 指定变体）；
- 回到内置默认主题：`AvDesignHost.ClearUserTheme()`。

完整说明见组件库包内 `documentation/guides/user-theme.md`。
