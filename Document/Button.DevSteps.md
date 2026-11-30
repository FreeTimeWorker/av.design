# AvButton 开发执行步骤 (AI-Oriented Execution Plan)
版本: 0.1
来源文档: Button.Plan.md (P0 基础实现)
目标: 在最短可行迭代内交付一个可用的 AvButton 基础控件 (无单测 / 无高级动画)，满足 Variant / Size / Loading / Disabled / Split / Expand 基础行为与主题动态资源引用。

---
## 0. 总览 (High-Level Phases)
1. Theme Tokens 与语义扩展
2. 新建 Av.Button 项目骨架
3. 依赖属性 & 控件类实现
4. 默认样式 + ControlTemplate + VisualState
5. 行为层: Loading / Split / Expand / 命令执行屏蔽
6. ElevationShadowBehavior (临时阴影映射)
7. Variant & Size 资源绑定策略实现
8. 手工功能验证 / 调试 Demo 页面
9. 文档补充 (示例 + 使用说明)

---
## 1. 约束与非目标
非本阶段: Ripple/复杂动画, 单元测试, 无障碍细节, 国际化文案, Shadow 语义资源化, Badge/Toggle/ARIA, Command CanExecute 自动 Disabled。

---
## 2. 目录与文件规划
- Av.Theme/
  - Themes/keys.toml (追加 tokens 段)
  - Semantic/Rules/ButtonRule.cs (可选新建)
  - Semantic/SemanticMapper.cs (注册规则)
- Av.Button/
  - Av.Button.csproj
  - Controls/AvButton.cs
  - Themes/Generic.xaml
  - Behaviors/ElevationShadowBehavior.cs
  - (可选) Demo: 在 Design.Desktop 或 Design/ 里添加示例 XAML 页面
- Document/
  - Button.Plan.md (原规划)
  - Button.DevSteps.md (本文件)

---
## 3. Token 增量 (keys.toml 追加片段)
追加块按原文档示例 (保持排序，与已有组之间空行):
- Button (scoped, states 列表)
- ButtonSize / ButtonPadding / ButtonIconGap
- Elevation (Button.*) / Opacity (Button.*) / Corner (Button)

验收: 重新运行 Theme 构建逻辑后能解析并在运行期通过 DynamicResource 访问 `Av.Brush.Button.*`, `Av.Number.ButtonSize.MD` 等。

---
## 4. 语义映射 ButtonRule (若实施)
Class: ButtonRule : ISemanticRule
输入: 资源键后缀 (Background / Background.Hover / ...)
输出: Palette 步骤 + 可选 Alpha。
注册顺序: 在 Select/DataGrid 之后、GenericBackgroundForegroundRule 之前。

核心映射表参考计划第 6 节。若暂不做规则: 直接在主题 .theme.toml 手写映射 (但不推荐)。

---
## 5. Av.Button 项目创建
TargetFrameworks = net8.0;net9.0
Package refs: (与其它控件项目保持一致) 引用 Av.Theme。
Nullable enable; LangVersion latest。

---
## 6. AvButton 依赖属性列表
枚举:
- ButtonVariant { Primary, Secondary, Text, Danger, Outline, Ghost }
- ButtonSize { XS, SM, MD, LG }
- IconPlacement { Left, Right, Only }

依赖属性 (CLR 包装):
- Variant (default=Primary)
- Size (default=MD)
- IsLoading (bool)
- IsSplit (bool)
- IsExpandable (bool)
- IsExpanded (bool)
- Glyph (string?)
- GlyphFontFamily (FontFamily?)
- GlyphFontSize (double?)
- GeometryIcon (Geometry?)
- ImageIcon (IImage?)
- IconPlacement (default=Left)
- Command (ICommand?) / CommandParameter (object?)
- SecondaryCommand / SecondaryCommandParameter
- ExpandContent (object?)
事件: Click (RoutedEvent)

内部辅助: bool CanExecuteMain => !IsLoading && IsEnabled。

---
## 7. 控件骨架实现步骤
Step 7.1: 新建类 AvButton : TemplatedControl (Avalonia)
Step 7.2: 注册依赖属性 & RoutedEvent
Step 7.3: OnApplyTemplate 获取部件：
- PART_Root (Border)
- PART_ClickSurface (IControl)
- PART_SplitTrigger (Button/ToggleButton)
- PART_LoaderOverlay (Panel)
- PART_ExpandPopup (Popup)
Step 7.4: 绑定事件 (PointerPressed / Released 或 Click) → 触发 Click + Command。
Step 7.5: Split/Expand 区域分别绑定 SecondaryCommand/IsExpanded 切换逻辑。

---
## 8. ControlTemplate 结构 (Generic.xaml)
Template Root: Border x:Name=PART_Root
Content Layout: Grid -> (ElevationHost, LayoutGrid, LoaderOverlay, Popup)
LayoutGrid Columns: MainContent (Star) + SplitTrigger (Auto, 仅 IsSplit/IsExpandable)
MainContent: Grid PART_ClickSurface 包含 StackPanel(H) → Icon / Content / (预留 Badge)
LoaderOverlay: Grid (ZIndex 高) Visibility = IsLoading? Visible:Collapsed 捕获输入；含 Spinner (简化: TextBlock "..." 占位)。
Popup PART_ExpandPopup: PlacementTarget=Root IsOpen={TemplateBinding IsExpanded} Content={TemplateBinding ExpandContent}

部件命名严格一致以便代码引用。

---
## 9. VisualStateGroups
CommonStates:
- Normal
- Hover
- Pressed
- Disabled
- Loading
- Focused
- Expanded
- Danger

实现方式: <VisualStateManager.VisualStateGroups> 内部 Storyboard 改变:
- Background / BorderBrush / Foreground (可通过 Setter TargetName+TemplateBinding 或基于 Border Brush 资源切换)
- Opacity (Loading overlay)
- Attached: ElevationShadowBehavior.ElevationLevel

优先顺序示例: Disabled > Loading > Pressed > Hover > Normal；Danger / Expanded 作为修饰态 (通过 PseudoClass / bool ToMultiBinding)。

---
## 10. Variant 策略
方式: 在控件类内根据 Variant 设置 PseudoClasses (e.g. ":variant-primary", ":variant-text", ...)。
在样式里针对伪类组合切换资源键：
Example:
```
<Style Selector="AvButton:variant-text">
  <Setter Property="Background" Value="{DynamicResource Av.Brush.Button.Background.Text}"/>
  <Setter Property="Foreground" Value="{DynamicResource Av.Brush.Button.Foreground}"/>
</Style>
```
Danger 也可由 Variant = Danger；或使用 VisualState Danger 仅在 Primary 风格下切换。简化起见：使用伪类。

---
## 11. Size 策略
添加伪类 :size-xs / :size-sm / :size-md / :size-lg。
样式扩展 (分离 Style 块) 绑定 Height / Padding / Icon 间距：
```
<Setter Property="Height" Value="{DynamicResource Av.Number.ButtonSize.MD}"/>
```
IconGap: 在 StackPanel.Spacing 或内部 Grid.ColumnSpacing。

---
## 12. Icon 选择逻辑
优先级: GeometryIcon > ImageIcon > Glyph。
模板中放 3 个控件：
- Path x:Name=PART_GeometryIcon Visibility=DataTrigger GeometryIcon!=null
- Image x:Name=PART_ImageIcon Visibility=...
- TextBlock x:Name=PART_Glyph Text={TemplateBinding Glyph}
加载时根据属性变化设置 Visibility (Style Triggers / DataTemplates)。若 IconPlacement=Only 则隐藏 ContentPresenter。

---
## 13. 命令执行控制
OnClick 主区:
if (!CanExecuteMain) return;
RaiseEvent(Click) → Execute Command (ICommand?.Execute)。
监听 Command.CanExecuteChanged (后续增强) 暂可忽略；Disabled 状态由 IsEnabled 外部控制 + IsLoading 内部阻断。
Split Trigger:
- Click → Execute SecondaryCommand。
- 若 SecondaryCommand 为空且 IsExpandable → 切换 IsExpanded。

---
## 14. Expand 行为
IsExpandable=true 显示右侧触发器 (可与 Split 共用按钮，优先 SecondaryCommand)。
Popup: StaysOpen=False (或手动管理)，关闭时同步 IsExpanded=false。
IsExpanded 改变触发 VisualState Expanded。

---
## 15. Loading 状态
IsLoading=true:
- 设置伪类 :loading
- LoaderOverlay Visibility=Visible; Opacity = Av.Number.Opacity.Button.Loading
- 阻止主/次命令执行
- 可选显示内置 ProgressRing (占位用简单旋转 Path)。

---
## 16. ElevationShadowBehavior
Behavior: 附加属性 ElevationLevel (int)。
内部静态字典 level→DropShadowEffect/BoxShadow。如: {0=None,1=Blur=4,2=Blur=6,3=Blur=8}。
OnChanged: 更新附加到目标边框 (PART_ElevationHost)。
故事板: 在 Hover/Pressed/Foucus VisualState 中使用 ObjectAnimationUsingKeyFrames 改 ElevationShadowBehavior.ElevationLevel。

---
## 17. 资源引用规范
所有色彩/尺寸使用 DynamicResource:
- Background / BorderBrush / Foreground = Av.Brush.Button.*
- Height = Av.Number.ButtonSize.X
- Padding = Av.Spacing.ButtonPadding.X
- Icon 间距 = Av.Spacing.ButtonIconGap.X
- CornerRadius = Av.Corner.Button
- LoadingOpacity = Av.Number.Opacity.Button.Loading
- DisabledOpacity = Av.Number.Opacity.Button.Disabled (用于 Text/Foreground 淡化)

---
## 18. 伪类 (PseudoClass) 列表
:variant-primary
:variant-secondary
:variant-text
:variant-danger
:variant-outline
:variant-ghost
:size-xs / :size-sm / :size-md / :size-lg
:loading
:expanded
:split (可选)

控件代码在 Variant / Size / IsLoading / IsExpanded / IsSplit 变化时更新 PseudoClasses。

---
## 19. 验收手工用例清单
1. Primary 按钮 Hover/Pressed 颜色&Elevation 变化正确
2. Variant 切换后无需替换 Style 且资源刷新
3. Disabled / IsLoading 时点击不触发 Click/Command
4. Size 四档高度与 Padding/Spacing 匹配 tokens
5. IconPlacement=Only 时内容隐藏，水平对齐居中
6. Split 模式：主区 & 次区分别触发不同命令
7. Expand 模式：点击展开，Popup 显示 ExpandContent，关闭恢复状态
8. Danger Variant 前景/背景符合规则
9. Dark/Light 主题切换时按钮即时刷新 Brush
10. Loading 覆盖半透明 & Spinner 显示，无交互

---
## 20. 实施顺序 (Task Breakdown Table)
| Seq | Task | Depends | Output | Acceptance |
|-----|------|---------|--------|------------|
| 1 | 修改 keys.toml 添加 tokens | - | tokens 增量 | 构建能解析 | 
| 2 | 新建 ButtonRule.cs & 注册 | 1 | 语义映射 | 运行期资源可取 | 
| 3 | 建 Av.Button 项目 | - | csproj | 构建成功 | 
| 4 | AvButton 基类 + 属性 | 3 | AvButton.cs | 编译 | 
| 5 | Generic.xaml 初版 (模板结构) | 4 | 基础模板 | 可实例化 | 
| 6 | VisualStates 普通/交互 | 5 | 状态切换 | Hover/Pressed 工作 | 
| 7 | Variant 伪类与样式扩展 | 6 | 样式规则 | 切换 Variant 生效 | 
| 8 | Size 伪类与资源绑定 | 6 | 尺寸样式 | 四尺寸正确 | 
| 9 | Icon 逻辑 & 可见性 | 5 | 三通道支持 | 各通道显示正确 | 
|10 | Loading 覆盖 & 阻断 | 5 | 覆盖层 | 点击被阻断 | 
|11 | Split & SecondaryCommand | 4 | 右侧触发器 | 各命令区分 | 
|12 | Expand Popup 行为 | 11 | Popup | 展开收起正常 | 
|13 | ElevationShadowBehavior | 6 | Behavior | Hover 阴影变化 | 
|14 | Danger / Outline / Text / Ghost 完整化 | 7 | 样式完善 | 视觉符合规划 | 
|15 | Demo XAML & 手测 | 10-14 | Demo 页面 | 验收通过 | 
|16 | 文档更新 (README 片段) | 15 | 文档 | 示例完整 | 

---
## 21. 最小可交付定义 (MVP Definition)
包含 Seq 1-13 + 至少 Primary / Text / Danger 三个 Variant + MD/SM 两种尺寸 + Loading + Split + Expand 基本可用。其它 Variant 尽快补齐。

---
## 22. 未来扩展挂钩
- 为 Ripple 预留 PART_ClickSurface 容器
- ElevationShadowBehavior 可未来由 Av.Shadow.* 动态资源替换
- Badge/Toggle: 预留 ContentPresenter PART_Badge (Collapsed)

---
## 23. 快速核对列表 (AI 自动检查提示)
- 文件是否存在: Controls/AvButton.cs, Themes/Generic.xaml
- 是否调用 PseudoClasses.Set 维护伪类同步
- Template 是否包含所有 PART_* 定义
- 是否引用 DynamicResource 而非 StaticResource
- 是否阻断 IsLoading 时命令
- 是否设置 CommandParameter 传递
- Expand Popup IsOpen 绑定 IsExpanded
- Split 触发器 Style 可复用主按钮样式 (减小风格差异)

---
## 24. 结束语
按步骤顺序执行可确保最小风险集成交付。后续增强按 Button.Plan.md 第 17 节推进。
