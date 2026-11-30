# Av.Button 组件实现规划 (Draft)

版本: 0.1
目标阶段: P0 基础组件首实现 (不含单元测试)

---
## 1. 目标 (Goals)
提供一个统一、语义驱动、可主题化、可扩展的 Button 控件 (TemplateControl 基类)，实现一个控件覆盖常见按钮形态：主按钮 / 次按钮 / 文本 / 危险 / 描边 / 幽灵 (可后续)，并支持尺寸变体、图标(字体/几何/图片)、加载态、禁用态、可分裂(Split)主/次操作、可展开(Expand)触发展开面板场景（如“高级查询”）。

---
## 2. 范围 (Scope)
本规划覆盖：
- 新建 Av.Button 项目 (或后续合并到统一控件包)；
- 主题 Token / 语义资源键补充 (keys.toml & Av.Theme Semantic 映射)；
- Button 控件公共 API 与模板结构；
- 视觉状态与资源引用规范；
- Shadow / Elevation / Opacity 相关资源键定义与临时映射策略；
- 不包含：单元测试、动画高级微交互(Ripple)、可访问性文档、国际化文本。

---
## 3. 依赖 & 对其他库的改动计划
### 3.1 Av.Theme 需要的增量
1. 扩充 `Themes/keys.toml`：新增 Button、ButtonSize、ButtonPadding、ButtonIconGap、Elevation、Opacity、Corner 分组。
2. 增加 Button 专用语义映射规则 (可选)：`ButtonRule` (若通用映射不足)。规则优先级放在 Select/DataGrid 之后、GenericBackgroundForegroundRule 之前。
3. 若继续使用现有通用规则，也可直接通过 tokens + palettes + 映射表达式写入 `.theme.toml`（但自动生成更优）。
4. 扩展 `SemanticMapper`：
   - 新增 `ButtonRule`：根据 `Av.Brush.Button.*` 后缀 (Background / Hover / Pressed / Disabled / Danger / Text.* / Border.* / Foreground.*) 映射到对应 palette 步骤 + 可选 alpha。
5. keys.toml 中 Elevation / Opacity / Corner / Spacing / Number 等 literal tokens 由现有 `KeysTomlParser` + `ThemeManager` literal 处理逻辑直接生效，无需额外代码。
6. (可选) Shadow/Elevation: 先只输出数值，后续 Phase 中实现 `ElevationShadowProvider` 将 Av.Number.Elevation.Button.* → ShadowEffect / DropShadow。

### 3.2 新建项目 Av.Button
- `Av.Button/Av.Button.csproj` 目标 `net8.0;net9.0`，引用 `Av.Theme`。
- 导出公共控件 `AvButton`。

---
## 4. 资源键命名 (Resource Keys)
遵循：`Av.(Category).(Scope?).(Name).(State...)`

颜色/画刷 (Brush)：
- Av.Brush.Button.Background
- Av.Brush.Button.Background.Hover
- Av.Brush.Button.Background.Pressed
- Av.Brush.Button.Background.Disabled
- Av.Brush.Button.Background.Text (文本按钮底色=透明/浅色)
- Av.Brush.Button.Background.Text.Hover
- Av.Brush.Button.Background.Danger
- Av.Brush.Button.Background.Danger.Hover
- Av.Brush.Button.Border / .Border.Hover / .Border.Pressed / .Border.Disabled
- Av.Brush.Button.Border.Danger
- Av.Brush.Button.Foreground / .Foreground.Hover / .Foreground.Disabled / .Foreground.Danger

尺寸/间距/圆角/透明度/高度：
- Av.Number.ButtonSize.XS|SM|MD|LG (高度/最小高度)
- Av.Spacing.ButtonPadding.XS|SM|MD|LG
- Av.Spacing.ButtonIconGap.XS|SM|MD|LG
- Av.Corner.Button
- Av.Number.Elevation.Button.Base / Hover / Pressed / Focus
- Av.Number.Opacity.Button.Disabled / Loading

可选：
- Av.Number.Button.MinWidth (若需要统一最小宽)
- Av.Spacing.Button.ContentGap (文本与副元素间距，若与 IconGap 分离)

---
## 5. keys.toml 增量 (示例片段)
```toml
[[tokens]]
name = "Button"
scoped = true
states = [
  "Background","Background.Hover","Background.Pressed",
  "Background.Disabled","Background.Text","Background.Text.Hover",
  "Background.Danger","Background.Danger.Hover",
  "Border","Border.Hover","Border.Pressed","Border.Disabled","Border.Danger",
  "Foreground","Foreground.Hover","Foreground.Disabled","Foreground.Danger"
]

[[tokens]]
name = "ButtonSize"
kind = "number"
values = ["XS=24","SM=28","MD=32","LG=40"]

[[tokens]]
name = "ButtonPadding"
kind = "spacing"
values = ["XS=4","SM=6","MD=8","LG=12"]

[[tokens]]
name = "ButtonIconGap"
kind = "spacing"
values = ["XS=2","SM=4","MD=6","LG=8"]

[[tokens]]
name = "Elevation"
kind = "number"
values = ["Button.Base=2","Button.Hover=3","Button.Pressed=1","Button.Focus=3"]

[[tokens]]
name = "Opacity"
kind = "number"
values = ["Button.Disabled=0.45","Button.Loading=0.65"]

[[tokens]]
name = "Corner"
kind = "radius"
values = ["Button=6"]
```

---
## 6. 语义映射规则 (ButtonRule 逻辑建议)
| Key 后缀 | Light 模式 | Dark 模式 | 说明 |
|----------|------------|-----------|------|
| Background | Primary:500 | Primary:500 | 主按钮底色 |
| Background.Hover | Primary:600 | Primary:400/600(视对比) | Hover 强化或略提亮/变暗 |
| Background.Pressed | Primary:700 | Primary:500 | 更深一级 |
| Background.Disabled | Neutral:300 (alpha=Opacity.Button.Disabled) | Neutral:600 (alpha=Opacity.Button.Disabled) | 低对比 |
| Background.Text | Neutral:0 (透明) | 透明 | 文本按钮无底色 |
| Background.Text.Hover | Primary:100 (alpha=0.6) | Primary:700 (alpha=0.35) | 浅色蒙层 |
| Background.Danger | Error:500 | Error:500 | 危险按钮底色 |
| Background.Danger.Hover | Error:600 | Error:400/600 | 危险 hover |
| Border | Primary:500 | Primary:400 | Primary/Outline 共享 |
| Border.Hover | Primary:600 | Primary:300 | |
| Border.Pressed | Primary:700 | Primary:500 | |
| Border.Disabled | Neutral:300 (alpha=0.5) | Neutral:600 (alpha=0.5) | |
| Foreground | Text.Inverse 或 Neutral:900 | Neutral:50 | 根据背景自动对比 |
| Foreground.Hover | 同 Foreground | 同 Foreground | 一般不变 |
| Foreground.Disabled | Neutral:400 (alpha=Opacity.Button.Disabled) | Neutral:500 (alpha=Opacity.Button.Disabled) | |
| Foreground.Danger | Text.Inverse | Text.Inverse | 危险前景 |

Text Variant：使用 `Background.Text*` + Foreground = Primary:600 (Light) / Primary:200 (Dark)。
Outline Variant：背景 Transparent；边框引用 Border.*；Foreground = Primary:600 / Primary:300。
Ghost Variant：背景 Transparent；Hover 使用 Primary:100 alpha；无边框 (Border=Transparent)。

---
## 7. 控件公共 API (依赖属性)
```csharp
public enum ButtonVariant { Primary, Secondary, Text, Danger, Outline, Ghost }
public enum ButtonSize { XS, SM, MD, LG }
public enum IconPlacement { Left, Right, Only }

class AvButton : TemplateControl
{
    public ButtonVariant Variant { get; set; }
    public ButtonSize Size { get; set; }
    public bool IsLoading { get; set; }
    public bool IsSplit { get; set; } // 显示右侧分裂触发器
    public bool IsExpandable { get; set; }
    public bool IsExpanded { get; set; }

    // 图标输入通道
    public string? Glyph { get; set; }
    public FontFamily? GlyphFontFamily { get; set; }
    public double? GlyphFontSize { get; set; }
    public Geometry? GeometryIcon { get; set; }
    public IImage? ImageIcon { get; set; }
    public IconPlacement IconPlacement { get; set; }

    // Main command
    public ICommand? Command { get; set; }
    public object? CommandParameter { get; set; }

    // Split / Expand commands
    public ICommand? SecondaryCommand { get; set; }
    public object? SecondaryCommandParameter { get; set; }

    // Flyout / Expand content
    public object? ExpandContent { get; set; }

    public event EventHandler<RoutedEventArgs>? Click; // 主区点击
}
```

行为约束：
- Disabled 或 IsLoading 时阻止 Click & Command。
- Split 模式：主区触发主命令；右侧箭头触发 SecondaryCommand 或打开菜单。
- Expand 模式：点击右侧区域切换 IsExpanded 并展示 ExpandContent (Popup/AdornerHost)。

---
## 8. ControlTemplate 结构 (建议)
```
Border PART_Root
  Grid (Z 分层)
    Border PART_ElevationHost (可放阴影/背景装饰)
    Grid PART_Layout (列: 内容 + [分裂按钮])
      Grid PART_ClickSurface
        StackPanel Orientation=Horizontal
          ContentPresenter PART_Icon
          ContentPresenter PART_Content
          ContentPresenter PART_Badge (预留)
      ToggleButton / Button PART_SplitTrigger (IsSplit)
    Grid PART_LoaderOverlay (IsLoading: Visible 捕获输入)
    Popup PART_ExpandPopup (IsExpandable)
```

---
## 9. 视觉状态 (Visual States)
组: CommonStates
- Normal
- Hover
- Pressed
- Disabled
- Loading
- Focused
- Expanded (IsExpanded)
- Danger (Variant == Danger)

样式变化：
- 背景/边框/前景 → 动态资源引用；在 Hover/Pressed 切换 Storyboard (Opacity / Brush 更替)；
- Elevation → 根据状态切换 Av.Number.Elevation.Button.* 数值 (附加属性刷新 Shadow)。

---
## 10. 动态资源绑定示例 (XAML Style 片段概念)
```
<Setter Property="Height" Value="{DynamicResource Av.Number.ButtonSize.MD}"/>
<Setter Property="Padding" Value="{DynamicResource Av.Spacing.ButtonPadding.MD}"/>
<Setter Property="CornerRadius" Value="{DynamicResource Av.Corner.Button}"/>
<Setter Property="Background" Value="{DynamicResource Av.Brush.Button.Background}"/>
<Setter Property="BorderBrush" Value="{DynamicResource Av.Brush.Button.Border}"/>
<Setter Property="Foreground" Value="{DynamicResource Av.Brush.Button.Foreground}"/>
```
尺寸变化通过触发器：根据 `Size` 切换到对应 DynamicResource 键（或使用 `TemplateBinding Size` -> MultiBinding 转 ResourceKey 字符串）。

---
## 11. Elevation / Shadow 处理策略
短期：
- 仅输出数值资源 `Av.Number.Elevation.Button.*`。
- 提供 `ElevationShadowBehavior` (附加行为) 在 `AttachedProperty ElevationLevel` 变化时，将数值映射到统一的阴影效果 (预设数组)。
- Button 模板中在 Hover/Pressed 状态故事板里设置 `ElevationShadowBehavior.ElevationLevel`。

长远：
- Av.Theme Phase 9 实现 `ShadowRule` 与 `Av.Shadow.*` 直接发射阴影对象，Button 引用 `DynamicResource`。

---
## 12. Loading 状态
- PART_LoaderOverlay：`Opacity = {DynamicResource Av.Number.Opacity.Button.Loading}` 之上再加 Spinner。
- Spinner 可以引用通用资源键 (后续定义 Av.Brush.Progress.Indicator)。
- IsLoading 时：`IsHitTestVisible=false`（或内部命令阻断）。

---
## 13. Split / Expand 行为
Split：
- PART_SplitTrigger (宽度固定，样式引用按钮同体系资源)；
- 可显示向下箭头 Glyph；
- 点击后弹出 ContextMenu / Flyout (外部可绑定 ItemsControl)。

Expand：
- 点击右侧区域 toggle `IsExpanded`；
- 使用 Popup 展示 `ExpandContent` (DataTemplate 支持)；
- VisualState Expanded 切换背景/边框 (可使用 Pressed 或 Hover 变体)。

---
## 14. Variant 与资源前缀策略
内部建立映射表：
```
VariantConfig = {
  Primary: { Background=Av.Brush.Button.Background, ... },
  Secondary: { Background=Neutral:200→语义键可通过覆写 theme 文件实现 },
  Text: { Background=Av.Brush.Button.Background.Text, Hover=... },
  Danger: { Background=Av.Brush.Button.Background.Danger, Foreground=... },
  Outline: { Background=Transparent, Border=Av.Brush.Button.Border, ... },
  Ghost: { Background=Transparent, Hover=Av.Brush.Button.Background.Text.Hover, Border=Transparent }
}
```
真实引用仍是统一资源键；Variant 仅决定运行时应用哪组键(或附加伪类)；这样外部主题可统一覆盖不需再定义多套键名。

---
## 15. 性能与主题切换
- 所有颜色/间距/尺寸/阴影等级/透明度引用 DynamicResource → 主题切换自动刷新；
- 控件内部不缓存 Brush；
- 减少状态切换时创建对象 (仅切换资源引用或简单 DoubleAnimation)。

---
## 16. 实施步骤 (顺序)
1. 修改 `Themes/keys.toml` 增量 tokens。
2. Av.Theme: 新增 `Semantic/Rules/ButtonRule.cs` (或直接使用现有规则 + 手工映射，推荐新规则)；更新 `SemanticMapper` 注册顺序。
3. 运行 ThemeBuilder (手工) 生成测试主题 (无需提交生成文件可只保留 keys 增量)。
4. 新建项目 `Av.Button` & 依赖引用 `Av.Theme`。
5. 定义 `AvButton` 类及依赖属性；内部事件 Click 逻辑 + 命令执行屏蔽。
6. 添加 Generic.xaml / Themes 程序集资源字典；编写默认 `Style` + `ControlTemplate` + VisualStateGroups。
7. 添加 ElevationShadowBehavior (简单映射：Level→预设阴影)。
8. 实现 Loading 覆盖、Split、Expand 基本功能。
9. 手动验证：主题切换、Variant、Size、Loading、Disabled、Split/Expand 行为。
10. 文档：在本清单或 README 中加入使用示例。

---
## 17. 未来增强 (Out-of-Scope)
- Ripple / Press Scale 动画
- ARIA / 可访问性 (助ive Tech) 支持补充
- 键盘导航增强 (分裂按钮子区聚焦策略)
- 图标缓存 / IconSource 提取
- 统一 Shadow 资源 (Av.Shadow.Button.*) 及自动发射
- Command CanExecute 自动映射 Disabled (目前手动 + 监听 CanExecuteChanged 可后续补)
- Badge / 计数角标
- Toggle (可切换选中) 模式

---
## 18. 使用示例 (草案)
```xaml
<btn:AvButton Content="提交" Variant="Primary" Size="MD" Command="{Binding SubmitCommand}" />
<btn:AvButton Glyph="&#xE710;" Variant="Text" Size="SM" />
<btn:AvButton GeometryIcon="{StaticResource Icon.Search}" Content="查询" IsSplit="True" />
<btn:AvButton Variant="Danger" IsLoading="True" Content="删除" />
```

---
## 19. 验收要点
- Hover/Pressed 过渡 500ms 内完成且无闪烁
- Loading/Disabled 阻止命令执行
- Light/Dark 切换 Brush/Foreground 即时刷新
- Variant 切换不需要替换 Style
- 尺寸改变高度/内边距/图标间距正确

(完)
