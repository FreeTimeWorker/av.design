# 导航类控件

> 何时看这份：要搭"壳（全局导航）+ 内容区"，或要做页内多视图、层级位置、流程进度、列表分页时。
> 涉及组件：`AvNavMenu`＋`AvNavMenuItem`、`AvTopMenu`＋`AvTopMenuItem`、`AvTabs`＋`AvTabItem`、`AvBreadcrumb`＋`AvBreadcrumbItem`、`AvSteps`＋`AvStepItem`、`AvPagination`
> XAML 命名空间统一为 `xmlns:av="https://av.design/ui"`；只有 `AvSteps.Steps` 需要把**数据模型** `StepItem` 直接写进 XAML（那要另开 `xmlns:stepsmodels="clr-namespace:Av.Steps.Models;assembly=Av.Steps"`）。其余导航控件的数据都来自 `ItemsSource` 绑定，模型不出现在 XAML 里。

## 一、怎么选（选型）

| 需求 | 用哪个 | 一句话 |
|---|---|---|
| 左侧主导航、多级菜单、可折叠成图标条 | `AvNavMenu` | 纵向侧边栏；Inline 点击展开 / Vertical 悬停飞出两种模式，数据是层级模型 |
| 顶部横向导航、一级项 + 下拉子菜单 | `AvTopMenu` | 横向菜单栏；一级项悬停/点击弹出面板，子菜单多级级联 |
| 同一区域切换多个视图（页签） | `AvTabs` | 页内多视图；可关闭、可动态增删、四向标签位 |
| 告诉用户"我在哪一层" | `AvBreadcrumb` | 层级位置；可点击回溯上层，过长自动折叠 |
| 展示多步流程进度 / 向导 | `AvSteps` | 流程进度；状态推导（Wait/Process/Finish/Error）+ Navigation 变体可点击跳步 |
| 长列表分页 | `AvPagination` | 纯展示型分页器，**不持有数据**，只报事件 |

**"壳 + 内容区"推荐搭法**：外层 `Grid ColumnDefinitions="Auto,*"`（或 `RowDefinitions="Auto,*"` 放顶栏），左列/顶行放导航控件，右列/下行放内容区。

```xml
<!-- 侧边导航壳：导航列用 Auto，让折叠后内容区自动撑满；不要给 AvNavMenu 外套 ScrollViewer -->
<Grid ColumnDefinitions="Auto,*">
  <Border Grid.Column="0" Width="{Binding SidebarWidth}">
    <av:AvNavMenu ItemsSource="{Binding MenuItems}"
                  SelectedKey="{Binding SelectedKey, Mode=TwoWay}"
                  OpenKeys="{Binding OpenKeys}"
                  IsCollapsed="{Binding IsNavCollapsed, Mode=TwoWay}"/>
  </Border>
  <Border Grid.Column="1">
    <ContentControl Content="{Binding CurrentContent}"/>
  </Border>
</Grid>
```

配合要点：
- 路由/页面切换由**业务侧自己的服务**完成（没有内置路由）。两种常见接线：`SelectionChanged` 里读 `e.SelectedItem?.Tag`（推荐把路由串放进 `Tag`），或每个 `NavMenuItem.Command` 直接执行命令。
- `AvNavMenu` 自带纵向 `ScrollViewer`（表头/折叠开关固定，菜单区滚动）。**再外套一层 `ScrollViewer` 会出现双滚动条并给菜单一个更窄的视口导致水平裁切。**
- 折叠态想让内容区跟着撑开，导航列必须是 `Auto`（或列宽绑定到折叠状态），否则只看到"控件自己变窄、还占着固定列"的空白。
- 顶栏做标题栏时，`AvTopMenu` 的 `ThemeMode` 用于让菜单表面与顶栏底色一致（见第三节）。

## 二、AvNavMenu（侧边多级导航）

**要点**：`<av:AvNavMenu>` 接收**层级数据源** `IEnumerable<IHierarchicalMenuItem>`，自己递归构建 `AvNavMenuItem` 容器——`AvNavMenuItem` 由控件创建，业务代码不要声明它。选中靠字符串 `Key`（`SelectedKey`），展开靠 Key 集合（`OpenKeys`）。

### 2.1 数据形态：层级数据 vs 扁平数据

| 形态 | 类型 | 用途 |
|---|---|---|
| 层级数据（推荐） | `IHierarchicalMenuItem` 接口 / `NavMenuItem` 默认实现 | 直接给 `ItemsSource`，`Children` 递归表达层级 |
| 扁平化视图 | `FlatMenuItem` | 由 `MenuFlattener.Flatten(...)` 生成，**只读**；业务侧一般不需要，用于反查/键盘导航/同步 |
| 扁平化服务 | `MenuFlattener`（静态类） | `Flatten(items, openKeys)` 按展开集合展平为可见项；`FlattenAll(items)` 全量展平；`FindByKey(flat, key)`；`FindNode(items, key)`；`ResolveAncestorKeys(items, selectedKey)` |

`IHierarchicalMenuItem` 成员（自己实现该接口时**建议同时实现** `INotifyPropertyChanged` 与 `INotifyCollectionChanged`，否则属性/子项变更不会实时刷新 UI）：

| 成员 | 类型 | 说明 |
|---|---|---|
| `Key` | `string` | 唯一标识；菜单内不可重复，**重复 Key 被 `MenuFlattener` 当环处理：以首个为准、其余丢弃** |
| `Title` | `string` | 标题；null/空不渲染文本 |
| `Icon` | `object` | 图标数据，默认分派：`Geometry`→`Path`、`string`→**字体图标字形文本**（不是图标名/IconKey）、`IImage`→`Image`，其他类型不渲染 |
| `Children` | `IReadOnlyList<IHierarchicalMenuItem>` | 子级；null 或空 = 叶子 |
| `IsDisabled` | `bool` | 禁用：不可选中、不可聚焦、不执行命令 |
| `IsVisible` | `bool` | false 时该项**及整棵子树**不渲染、不进扁平列表 |
| `Command` / `CommandParameter` | `ICommand` / `object` | 激活时执行；`CanExecute=false` 不执行；`Command=null` 静默跳过 |
| `Tag` | `object` | 任意附加数据（路由串 / VM 引用），组件不解释、原样透传 |
| 扩展方法 | `HasChildren()` / `IsLeaf()` | `IHierarchicalMenuItemExtensions` 提供 |

`NavMenuItem` 构造（assembly `Av.NavMenu`，namespace `Av.NavMenu.Models`）：

```csharp
new NavMenuItem("nav-1")                                  // Key 必填
new NavMenuItem("nav-1", "仪表盘")                          // Key + 标题
new NavMenuItem("nav-1", "仪表盘", new[] { child1, child2 })  // Key + 标题 + 子级（第三参是 IEnumerable，不是 params）
```

### 2.2 选中与展开

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `ItemsSource` | `IEnumerable<IHierarchicalMenuItem>` | null | 层级根集合 |
| `SelectedKey` | `string` | null | 选中项 Key，**默认双向绑定**；指向不存在的键时回退为 null |
| `OpenKeys` | `IEnumerable<string>` | null | 展开节点 Key 集合，**默认双向绑定**；用户展开/折叠会写回绑定源（写回值是 `List<string>` 快照） |
| `AutoExpandParent` | `bool` | `true` | 选中深层节点时自动把祖先 Key 并入 `OpenKeys` |
| `SelectedItem` | `IHierarchicalMenuItem` | null | 只读派生：由 `SelectedKey` 反查到的原始数据项 |
| `HasItems` | `bool` | false | 只读派生：数据源非空且含至少一个可见项 |

| 事件 | 参数 | 触发时机 |
|---|---|---|
| `SelectionChanged` | `NavMenuSelectionChangedEventArgs` | 选中项变化后（含初始化/取消选中为 null 的场景） |
| `OpenKeysChanged` | `NavMenuOpenKeysChangedEventArgs` | 展开集合变化后；带 `AddedKeys` / `RemovedKeys`（整集合替换时按 diff 计算） |
| `SubMenuExpanded` / `SubMenuCollapsed` | `NavMenuSubMenuEventArgs`（`Key`、`Item`） | 某父项子菜单展开/折叠后 |
| `MenuCollapsedChanged` | `RoutedEventArgs` | `IsCollapsed` 切换后 |

`NavMenuSelectionChangedEventArgs`：`OldKey`、`NewKey`、`SelectedItem`、`Source`。
`NavMenuSelectionSource`（区分"谁改的"，用于避免回环）：`User`=鼠标点击、`Keyboard`=键盘 Enter/Space、`Programmatic`=程序化赋值 `SelectedKey`/`OpenKeys`。

推荐的事件→路由模式（`Tag` 携带路由，选中后导航）：

```csharp
// XAML: SelectionChanged="OnMenuSelectionChanged"
private void OnMenuSelectionChanged(object? sender, NavMenuSelectionChangedEventArgs e)
{
    if (e.Source == NavMenuSelectionSource.Programmatic) return;   // 按需跳过回环
    if (e.SelectedItem?.Tag is string route) MyNav.NavigateTo(route);
}
```

```csharp
// VM 侧形状
public IReadOnlyList<IHierarchicalMenuItem> MenuItems { get; } = new List<IHierarchicalMenuItem>
{
    new NavMenuItem("nav-2", "系统设置", new[]
    {
        new NavMenuItem("nav-2-1", "个人资料"),
        new NavMenuItem("nav-2-2", "安全中心", new[] { new NavMenuItem("nav-2-2-1", "密码策略") }) { Icon = "◆" },
    }) { Icon = "⚙" },
};
public string? SelectedKey { get; set; }              // 双向
public IEnumerable<string>? OpenKeys { get; set; }    // 双向（初始 new HashSet<string> { "nav-2" } 即预展开）
public bool IsNavCollapsed { get; set; }
```

### 2.3 模式、折叠、宽度与图标

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Mode` | `NavMenuMode` | `Inline` | `Inline`=点击父项内联展开（Height 动画）；`Vertical`=悬停父项飞出 Popup |
| `IsCollapsed` | `bool` | `false` | 折叠为图标条；**默认双向绑定** |
| `CollapsedWidth` | `double` | `64` | 折叠态宽度 |
| `ShowCollapseToggle` | `bool` | `true` | 是否显示底部折叠/展开开关按钮 |
| `IndentWidth` | `double` | `20` | 每层缩进像素（第 N 层左缩进 = IndentWidth × N） |
| `ItemHeight` | `double?` | null | 行高；null 跟随令牌（默认 40） |
| `IconSize` | `double?` | null | 图标尺寸；null 跟随令牌（默认 16） |
| `Header` | `object` | null | 头部内容槽（Logo/标题/用户信息），非空即显示 |
| `ItemTemplate` | `IDataTemplate` | null | 自定义整项渲染；**DataContext = 该 `IHierarchicalMenuItem`**；启用后自动隐藏图标与箭头 |
| `IconTemplate` | `IDataTemplate` | null | 自定义图标渲染；**DataContext = `IHierarchicalMenuItem.Icon`** |
| `FallbackToTextIcon` | `bool` | `true` | 无图标项在折叠态用**标题首字符**充当放大图标（否则折叠后整列空白） |
| `ThemeMode` | `NavigationThemeMode` | `Auto` | `Auto`=跟随全局；`Light`/`Dark`=只强制菜单自身表面 |

`NavigationThemeMode`：`Auto`(0) / `Light`(1) / `Dark`(2)。

### 2.4 伪类

| 元素 | 伪类 |
|---|---|
| `AvNavMenu` | `:mode-inline`、`:mode-vertical`、`:collapsed`、`:has-header`、`:has-items`、`:show-collapse-toggle`、`:theme-light`、`:theme-dark` |
| `AvNavMenuItem` | `:selected`、`:has-children`、`:leaf`、`:open`、`:disabled`、`:collapsed`、`:mode-inline`、`:mode-vertical`；`:pointerover`/`:focus` 由基类（`InputElement`）提供，**`:pressed` 由本组件自己驱动**（指针按下/抬起/丢失捕获时显式设置） |

### 2.5 示例

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:av="https://av.design/ui"
             xmlns:vm="using:MyApp.ViewModels"
             x:DataType="vm:ShellViewModel">

  <Grid ColumnDefinitions="Auto,*">
    <!-- 侧栏：Width 由 VM 给出（折叠/展开切换），不要再套 ScrollViewer -->
    <Border Grid.Column="0" Width="{Binding SidebarWidth}">
      <av:AvNavMenu ItemsSource="{Binding MenuItems}"
                    SelectedKey="{Binding SelectedKey, Mode=TwoWay}"
                    OpenKeys="{Binding OpenKeys}"
                    IsCollapsed="{Binding IsNavCollapsed, Mode=TwoWay}"
                    Mode="Inline"
                    Header="Av.Design"
                    SelectionChanged="OnMenuSelectionChanged"/>
    </Border>

    <!-- 内容区：换成你自己的页面切换机制 -->
    <ContentControl Grid.Column="1" Content="{Binding CurrentContent}"/>
  </Grid>
</UserControl>
```

（`xmlns:vm` 指向你自己的 ViewModel 命名空间，下同；用 `x:DataType` 是为了编译期绑定校验，去掉它也能跑。）

自定义图标（`Icon` 是 Geometry 时用 `IconTemplate` 接管渲染；DataContext 是 Icon 对象本身）：

```xml
<av:AvNavMenu ItemsSource="{Binding IconMenuItems}">
  <av:AvNavMenu.IconTemplate>
    <DataTemplate>
      <Path Data="{Binding}" Stretch="Uniform" Width="16" Height="16"/>
    </DataTemplate>
  </av:AvNavMenu.IconTemplate>
</av:AvNavMenu>
```

### 2.6 坑

- **显式设 `Width` 会关掉折叠自动切宽**：只要 `Width` 被显式赋值（XAML 属性或绑定），折叠时不再自动切到 `CollapsedWidth`——要自己把宽度绑到折叠状态（如上面的 `SidebarWidth`）。
- **`OpenKeys` / `SelectedKey` 是双向的**：单侧 `{Binding X}` 就会写回 VM，VM 属性必须有 setter；写回值是可枚举集合，VM 侧声明 `IEnumerable<string>` 最稳（Gallery 页面用的是 `IReadOnlySet<string>`，二者都见于现有代码）。
- **`Key` 必须全局唯一**：重复 Key 会被静默丢弃（以首个为准），表现为"某些项点了没反应/选不中"。
- **运行时改 `NavMenuItem.Key` 不会迁移状态**：既有 `SelectedKey`/`OpenKeys` 会失配，改 Key 等于换了个项。
- **Inline 模式下点击"有子级的父项"只切换展开/折叠，不选中、不执行命令**；`Vertical` 模式或折叠态下父项若带命令则"打开飞出面板 + 选中 + 执行命令"。叶子项才是常规"点击即选中 + 执行命令"。
- **重复点击已选中项不再触发 `SelectionChanged`**（命令仍会执行一次）；需要每次点击都响应就挂 `Command`，不要依赖选中事件。
- **禁用项不可被选中**：用户点击被拒，程序化把 `SelectedKey` 写成禁用项 Key 也会回滚到原值且不上抛事件。（注意：包内 `api/Av.NavMenu.md` 与 `NavMenuItem.IsDisabled` 注释仍写着"不拦程序化选中"，与同一版本源码的 `RollbackDisabledSelection` 实现不一致——以实现为准。）
- `AutoExpandParent=false` 时程序化选中一个被折叠的项会被**拒绝**（保持原值并仅 Debug 警告），且 `SelectedItem` 会被清空。
- `AvNavMenuItem` 的 `IconTemplate`/`ItemTemplate` **必须经由 `AvNavMenu` 设置**，容器由控件创建，业务侧不参与。
- 折叠态标题恒不显示，只有图标；所以折叠场景务必给每项配 `Icon`（或保持 `FallbackToTextIcon=true`）。

## 三、AvTopMenu（顶部横向导航）

**要点**：`<av:AvTopMenu>` 与 `AvNavMenu` **共用同一套数据模型与扁平化服务**（`IHierarchicalMenuItem`、`MenuFlattener`、`NavMenuItem` 都在 `Av.NavMenu` 程序集里，事件参数也复用 `Av.NavMenu.Events`）。一级项水平排列，带子级的一级项通过 Popup 弹出面板，子菜单可多级级联。`AvTopMenuItem` 由控件创建，业务代码不要声明。

### 3.1 关键属性

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `ItemsSource` | `IEnumerable<IHierarchicalMenuItem>` | null | 层级根集合（只有根会横排） |
| `SelectedKey` | `string` | null | 选中项 Key，**默认双向绑定** |
| `OpenKeys` | `IEnumerable<string>` | null | 弹出链 Key 集合（**单一链**：根 → 最深层路径），默认双向绑定 |
| `Trigger` | `TopMenuTrigger` | `Hover` | `Hover`=悬停展开（延迟）、`Click`=点击展开/点击外部关闭（Light Dismiss） |
| `AutoExpandParent` | `bool` | `true` | 程序化选中深层节点时自动打开祖先弹出链 |
| `ThemeMode` | `NavigationThemeMode` | `Auto` | 同 `AvNavMenu`（类型复用） |
| `SelectedItem` / `HasItems` | `IHierarchicalMenuItem` / `bool` | null / false | 只读派生 |

`TopMenuTrigger`：`Hover`(0) / `Click`(1)。

| 事件 | 参数 |
|---|---|
| `SelectionChanged` | `NavMenuSelectionChangedEventArgs` |
| `OpenKeysChanged` | `NavMenuOpenKeysChangedEventArgs` |
| `SubMenuOpened` / `SubMenuClosed` | `NavMenuSubMenuEventArgs`（`Key`、`Item`） |

### 3.2 选中态与点击语义

- 点击**叶子**一级项/子项 → 选中 + 执行命令 + 收起弹出链。
- 点击**有子级的父项** → 只切换弹出面板（`Hover` 模式靠悬停、`Click` 模式靠点击），**不选中、不执行命令**。
- 键盘：`←/→` 换一级项（跳过禁用）、`↓/Enter` 进入面板、`Esc` 收起回焦点到父级锚点、`Home/End` 首末项。
- 禁用/隐藏项语义与 `AvNavMenu` 完全一致（含上面 2.6 的禁用回滚行为）。

### 3.3 伪类

| 元素 | 伪类 |
|---|---|
| `AvTopMenu` | `:trigger-hover`、`:trigger-click`、`:theme-light`、`:theme-dark`、`:has-items` |
| `AvTopMenuItem` | `:root`（一级项）、`:sub`（弹出面板内子项）、`:selected`、`:has-children`、`:leaf`、`:open`、`:disabled`；`:pointerover`/`:focus` 由基类提供，**`:pressed` 由本组件自己驱动**（与 `AvNavMenuItem` 同） |

### 3.4 示例（放在窗口/页面顶栏）

```xml
<Grid RowDefinitions="Auto,*">
  <!-- 顶栏：菜单栏塞进一条 Border，宽度交给布局；ThemeMode 可单独强制菜单明暗（Auto=跟随全局） -->
  <Border Grid.Row="0">
    <Grid ColumnDefinitions="Auto,*,Auto">
      <TextBlock Grid.Column="0" Text="Av.Design" VerticalAlignment="Center" Margin="12,0"/>
      <av:AvTopMenu Grid.Column="1"
                    ItemsSource="{Binding TopItems}"
                    SelectedKey="{Binding SelectedKey, Mode=TwoWay}"
                    Trigger="Hover"
                    ThemeMode="Auto"
                    HorizontalAlignment="Left"/>
      <ContentControl Grid.Column="2" Content="{Binding TopRightContent}" VerticalAlignment="Center"/>
    </Grid>
  </Border>

  <ContentControl Grid.Row="1" Content="{Binding CurrentContent}"/>
</Grid>
```

```csharp
// VM 侧形状：与 AvNavMenu 同一套数据模型
public IReadOnlyList<IHierarchicalMenuItem> TopItems { get; } = new List<IHierarchicalMenuItem>
{
    new NavMenuItem("t-1", "首页") { Icon = "◉", Tag = "/home" },
    new NavMenuItem("t-2", "产品", new[]
    {
        new NavMenuItem("t-2-1", "产品列表") { Tag = "/product/list" },
        new NavMenuItem("t-2-2", "产品分类", new[] { new NavMenuItem("t-2-2-1", "电子产品") }) { Icon = "◆" },
    }) { Icon = "▣" },
};
public string? SelectedKey { get; set; }
public IEnumerable<string>? OpenKeys { get; set; }
```

### 3.5 坑

- `OpenKeys` 对 TopMenu 是**单一弹出链**（根→最深层），不要往里塞"多条分支"的集合，语义不符。
- 顶层菜单只渲染根节点：把子项当一级项用（扁平列表）不会横排成菜单，要放进 `Children`。
- `Hover` 模式下点击父项不是"选中"，若指望点一下父项就跳页，得给父项换成叶子结构或改用 `Click` + 给叶子挂命令。
- 菜单栏根部件带 `ClipToBounds=True`：一级项悬停/选中时溢出的内容不会画出菜单栏之外（文档如此）；子菜单是独立的 Popup，不受这条裁切影响。
- 与 `AvNavMenu` 一样：`AvTopMenuItem` 由控件创建，不要声明、不要试图绕过 `ItemsSource` 手写项。

## 四、AvTabs（标签页 / 页内多视图）

**要点**：`<av:AvTabs>` 继承 `ItemsControl`。两种用法：(a) `ItemsSource` 数据驱动（元素是 `string` 或任意对象，对象需配 `HeaderPath`）；(b) XAML 里直接声明 `<av:AvTabItem Header="..." >内容</av:AvTabItem>`（直接声明的 `AvTabItem` 会被当作容器复用，其 `Header`/`Icon`/`IsClosable`/`IsDisabled` 生效）。

### 4.1 关键属性

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `ItemsSource` | `IEnumerable` | null | 数据源；`string` → Header=Content=字符串；对象 → Header=`HeaderPath` 反射值（缺属性回退 `ToString()`）、Content=对象本身；`null` 项不生成可见容器 |
| `HeaderPath` | `string` | null | 对象数据源的 Header 属性名 |
| `SelectedIndex` | `int` | `-1` | 当前选中索引，**默认双向绑定**；`-1`=无选中（内容区空） |
| `SelectedItem` | `object` | null | 派生：`SelectedIndex >= 0 ? Items[i] : null`；可双向绑定 |
| `Position` | `TabsPosition` | `Top` | 标签位置，四向 |
| `Variant` | `TabsVariant` | `Line` | 视觉变体 |
| `Size` | `TabsSize` | `MD` | 尺寸档位 |
| `Closable` | `bool` | `false` | 全局开启 × 按钮；**有效可关闭 = `Closable && 项.IsClosable && !项.IsDisabled`** |
| `AddButton` | `bool` | `false` | 显示 `+` 按钮；**组件不自动添加标签** |
| `LazyLoad` | `bool` | `false` | 内容首次选中才实例化，之后切走切回不重建 |
| `IsScrollable` | `bool` | `false` | 标签区横向滚动，选中项自动滚入可视区 |

| 事件 | 参数 | 说明 |
|---|---|---|
| `SelectionChanged` | `SelectionChangedEventArgs` | 含 `AddedItems` / `RemovedItems` |
| `TabClosed` | `TabClosedEventArgs`（`Tab`、`Index`、`Cancel`） | 关闭前触发，**`e.Cancel = true` 保留标签** |
| `AddRequested` | `RoutedEventArgs` | 点击 `+`；由业务侧自行追加标签 |

`AvTabItem`（容器，可直接在 XAML 声明）：`Header`(object)、`Icon`(object，null 时隐藏图标区)、`IsClosable`(bool，默认 `true`)、`IsDisabled`(bool，默认 `false`)、`IsSelected`(bool，只读)。

### 4.2 枚举

- `TabsPosition`：`Top`(0 默认，指示条在下) / `Right`(1，纵向，指示条在左) / `Bottom`(2，指示条在上) / `Left`(3，纵向，指示条在右)。
- `TabsVariant`：`Line`(0 默认，主色指示条 + 滑动) / `Card`(1，独立卡片选中态) / `Segment`(2，灰轨道 + 白胶囊滑动)。
- `TabsSize`：`SM`(0) / `MD`(1 默认) / `LG`(2)。

### 4.3 伪类

| 元素 | 伪类 |
|---|---|
| `AvTabs` | `:position-top`、`:position-right`、`:position-bottom`、`:position-left`、`:variant-line`、`:variant-card`、`:variant-segment`、`:size-sm`、`:size-md`、`:size-lg` |
| `AvTabItem` | `:selected`、`:closable`（**有效**可关闭，非单纯 `IsClosable`）、`:variant-line`/`:variant-card`/`:variant-segment`、`:size-sm`/`:size-md`/`:size-lg`、`:disabled` |

### 4.4 示例：数据驱动 + 可关闭 + 动态增删

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:av="https://av.design/ui"
             xmlns:vm="using:MyApp.ViewModels"
             x:DataType="vm:TabsViewModel">

  <!-- 数据驱动：HeaderPath 取对象属性；Closable 全局开；AddButton 只发事件 -->
  <av:AvTabs x:Name="MainTabs"
             ItemsSource="{Binding Documents}"
             HeaderPath="Title"
             SelectedIndex="{Binding SelectedIndex, Mode=TwoWay}"
             Closable="True"
             AddButton="True"
             LazyLoad="True"
             Variant="Line"
             Position="Top"
             TabClosed="OnTabClosed"
             AddRequested="OnAddRequested"/>
</UserControl>
```

```csharp
// VM 侧形状：ItemsSource 必须是可变集合（ObservableCollection）才能动态增删
public ObservableCollection<Document> Documents { get; } = new() { new("页1"), new("页2") };
public int SelectedIndex { get; set; }          // 双向绑定
public sealed record Document(string Title);    // HeaderPath="Title" 取这个属性

// code-behind：动态增删（组件只报事件，改数据是业务侧的事）
private void OnAddRequested(object? sender, RoutedEventArgs e)
{
    var vm = (TabsViewModel)DataContext!;
    vm.Documents.Add(new Document($"页{vm.Documents.Count + 1}"));
}

private void OnTabClosed(object? sender, TabClosedEventArgs e)
{
    // 例：第一页不可关（更规范的做法是给它 IsClosable=false，见下方声明式示例）
    if (e.Tab?.Header?.ToString() == "页1") { e.Cancel = true; return; }
    ((TabsViewModel)DataContext!).Documents.RemoveAt(e.Index);
}
```

关闭后的相邻选中规则（不用自己算）：只关闭**当前选中项**时才切换选中——**优先右侧相邻，其次左侧**；关完最后一张 `SelectedIndex = -1`；关闭非选中项保持当前选中不动。

XAML 声明式（无 `ItemsSource`）：

```xml
<av:AvTabs SelectedIndex="0" Closable="True">
  <av:AvTabItem Header="首页">
    <av:AvTabItem.Icon><TextBlock Text="🏠"/></av:AvTabItem.Icon>
    <StackPanel><TextBlock Text="首页内容"/></StackPanel>
  </av:AvTabItem>
  <av:AvTabItem Header="锁定页" IsDisabled="True">
    <TextBlock Text="禁用页内容"/>
  </av:AvTabItem>
  <av:AvTabItem Header="不可关闭" IsClosable="False">
    <TextBlock Text="该标签无 × 按钮"/>
  </av:AvTabItem>
</av:AvTabs>
```

### 4.5 坑

- **`SelectedIndex` 越界不会报错，会被钳制**：项集合变化后若 `SelectedIndex >= Items.Count` 会被改成 `Count-1`、`< -1` 会被改成 `-1`、项清空则回到 `-1`（控件在项集变化时自行钳制）。所以"XAML 里先写 `SelectedIndex` 再填数据"这个顺序在项变更后会被自动纠正，别依赖越界值本身有语义。
- **只读数据源关不掉**：`Closable` 只负责显示 ×；关闭动作会尝试从 `ItemsSource`（若是支持 `RemoveAt` 的 `IList`）移除，只读集合（如 `ReadOnlyCollection`）无法移除时组件只能**把容器隐藏**兜底——数据还在，下次回收又会回来。要可关闭就用 `ObservableCollection<T>`。
- `Closable=true` 时 `IsDisabled` 项也**没有 ×**（有效可关闭 = `Closable && IsClosable && !IsDisabled`）；"禁用但仍可关"做不到，要区别对待请用项级 `IsClosable`。
- `LazyLoad` 只影响**内容实例化时机**，不管数据加载；"服务端按需取内容"要自己接 `SelectionChanged`。
- `IsScrollable=true` 才横向滚动；标签多而不开它会被压缩/裁切。
- `AddRequested` 之后组件什么都不做（不自动加标签、不自动选中新标签），全由业务侧处理。
- `HeaderPath` 只对**对象**项生效；`string` 项直接当 Header 与 Content 用。
- "XAML 先写 `SelectedIndex`、容器后生成"是支持的：控件在容器准备阶段补挂选中项内容，两种书写顺序都能正确显示。

## 五、AvBreadcrumb（面包屑 / 层级位置）

**要点**：`<av:AvBreadcrumb>` 继承 `ItemsControl`，自动渲染"项 + 分隔符"序列。三种数据源：`string`、内置模型 `BreadcrumbItem`、任意对象 + 路径映射（`TextPath` 等）。`AvBreadcrumbItem` 是**容器**（由控件生成），消费方正常不声明它。

### 5.1 数据模型 vs 容器

| 类型 | 命名空间 | 用途 |
|---|---|---|
| `BreadcrumbItem`（模型，纯数据） | `Av.Breadcrumb.Models`（assembly `Av.Breadcrumb`） | 声明式数据源：`Text` / `Icon` / `Command` / `CommandParameter` / `IsCurrent` / `IsDisabled` |
| `AvBreadcrumbItem`（容器控件） | `Av.Breadcrumb.Controls` | 由 `AvBreadcrumb` 生成，承载文本/图标/命令/当前页/禁用状态；其 `Text`、`Icon`、`Command`、`CommandParameter`、`IsCurrent`、`IsDisabled`、`IsLast`、`IsEllipsis`、`Separator`、`SeparatorTemplate` 均由控件注入 |
| 路径映射（替代模型） | — | 自定义类型 + `TextPath`/`IconPath`/`CommandPath`/`CommandParameterPath`/`IsCurrentPath`/`IsDisabledPath`，路径不区分大小写 |

### 5.2 关键属性

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Separator` | `object` | `"/"` | 分隔符内容；`string` 时按纯文本渲染 |
| `SeparatorTemplate` | `IDataTemplate` | null | 分隔符模板（`null` 且 `Separator` 为 `string` 时按文本） |
| `MaxVisible` | `int` | `0` | 最多可见项数；`0`=不折叠；`< 3` 且触发折叠时按 3 钳制（折叠至少需"首 + 省略号 + 尾"3 槽） |
| `IsClickable` | `bool` | `true` | 全局开关；false 时所有项不可点、不接收焦点 |
| `LastItemIsLink` | `bool` | `false` | 最后一项是否可点；`false` 时最后一项视为当前页，**即使有 `Command` 也不触发** |
| `EllipsisText` | `string` | `"…"` | 折叠省略号文本 |
| `CollapseBehavior` | `BreadcrumbCollapseBehavior` | `ExpandAll` | `ExpandAll`(0) 点击省略号展开全部；`Dropdown`(1) 预留，**当前行为与 ExpandAll 一致（不报错不警告）** |
| `IsExpanded` | `bool` | false | 只读派生：折叠是否已展开 |
| `HasMore` | `bool` | false | 只读派生：是否存在被折叠的项 |
| 路径映射 | `TextPath`/`IconPath`/`CommandPath`/`CommandParameterPath`/`IsCurrentPath`/`IsDisabledPath` | null | 对象数据源用；`CommandPath` 读到非 `ICommand` 时该项不可点 |

| 事件 | 参数 | 触发 / 不触发 |
|---|---|---|
| `ItemClicked` | `BreadcrumbItemClickedEventArgs`（`Item`=**原始数据项**，非容器；`Index`=**展开后全量索引**，非可见索引） | 可点击项被鼠标/Enter/Space 触发。**不触发**：最后一项（`LastItemIsLink=false` 或 `IsCurrent=true`）、`IsDisabled=true` 项、`IsClickable=false` |
| `EllipsisClicked` | `RoutedEventArgs` | 点击折叠省略号；随后按 `CollapseBehavior` 处理（`ExpandAll`：`IsExpanded = true`） |

折叠渲染序列：`MaxVisible > 0 && 项数 > MaxVisible` 才折叠，折叠后 = **首项 + 省略号 + 末尾 `effectiveMax - 2` 项**（总槽位 = `MaxVisible`）。

### 5.3 伪类

| 元素 | 伪类 |
|---|---|
| `AvBreadcrumb` | `:has-more`、`:collapsed`（`HasMore && !IsExpanded`）、`:expanded`、`:behavior-expandall`、`:behavior-dropdown` |
| `AvBreadcrumbItem` | `:current`、`:link`（**有效**可点击，综合 `IsClickable`/`IsDisabled`/`IsCurrent`/`IsLast`）、`:last`、`:ellipsis`、`:disabled`（由 `IsEnabled=false` 内置触发）、`:pointerover` |

### 5.4 示例

```xml
<!-- 1) 最简单：字符串数组；最后一项为当前页（默认不可点） -->
<av:AvBreadcrumb ItemsSource="{Binding BasicItems}"/>

<!-- 2) 对象 + 路径映射；中间项可禁用 -->
<av:AvBreadcrumb ItemsSource="{Binding PathItems}"
                 TextPath="Name"
                 CommandPath="Command"
                 CommandParameterPath="Id"
                 IsDisabledPath="IsDisabled"
                 ItemClicked="OnItemClicked"/>

<!-- 3) 自定义分隔符模板 + 折叠 -->
<av:AvBreadcrumb ItemsSource="{Binding Items}" MaxVisible="3">
  <av:AvBreadcrumb.SeparatorTemplate>
    <DataTemplate>
      <Path Data="M 0 0 L 4 4 L 0 8" StrokeThickness="1.5" StrokeLineCap="Round"/>
    </DataTemplate>
  </av:AvBreadcrumb.SeparatorTemplate>
</av:AvBreadcrumb>
```

```csharp
// VM 侧形状（用内置模型；也可换成自定义类型 + 路径映射）
using Av.Breadcrumb.Models;

public BreadcrumbItem[] Items { get; } =
{
    new() { Text = "首页", Command = NavigateCommand, CommandParameter = "/home" },
    new() { Text = "产品中心" },
    new() { Text = "笔记本电脑" },
    new() { Text = "当前页" },   // LastItemIsLink=false 时自然不可点
};
public ICommand NavigateCommand { get; }   // 例：RelayCommand<object?>
```

```csharp
// 事件侧：Item 是原始数据项，Index 是全量索引
private void OnItemClicked(object? sender, BreadcrumbItemClickedEventArgs e)
    => Log($"点击 {e.Item}（全量索引 {e.Index}）");
```

### 5.5 坑

- **`MaxVisible` 改变或 `ItemsSource` 重新赋值会重置 `IsExpanded`**（回到折叠态）；点击省略号展开是一次性的，要"永远展开"就别设 `MaxVisible`。
- `IsExpanded` 是**只读**派生属性，不能双向绑定，也不能程序化收起；只能通过"改 `MaxVisible` / 重设 `ItemsSource`"复位（现有 Demo 就是这么做的）。
- `LastItemIsLink=false`（默认）时最后一项**即使绑了 `Command` 也不会执行**，也无 `ItemClicked`——想要最后一项可点必须显式置 `true`，且该页 `IsCurrent=false`。
- `CollapseBehavior=Dropdown` 目前**没有下拉**，退化为展开全部。
- `ItemClicked` 的 `Index` 是**全量索引**：折叠时可见项与数据项索引不对齐，别用它反查可见位置。
- 省略号不是数据项：它不会触发 `ItemClicked`，只触发 `EllipsisClicked`。
- 用 `string[]` 数据源时所有中间项都可点但**没有命令**：想导航就挂 `ItemClicked`，或改用模型/路径映射给项级 `Command`。
- 自定义对象做数据源时忘配 `TextPath` 会显示 `ToString()`（类型名），是常见的"显示错"来源。

## 六、AvSteps（流程进度 / 向导）

**要点**：`<av:AvSteps>` 是步骤条主控件，负责**状态推导**与条目生成。两种数据源：`ItemsSource`（业务对象 + `TitlePath`/`DescriptionPath`）或 `Steps`（`IList<StepItem>`，支持 XAML 集合语法）。`StepItem` 是**纯数据模型**，`AvStepItem` 是**容器控件**（由 `AvSteps` 生成，业务代码不要声明）。

### 6.1 关键属性

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `ItemsSource` | `IEnumerable<object>` | null | 业务对象集合；非空时**优先于** `Steps` |
| `Steps` | `IList<StepItem>` | 空 | 直接承载 `StepItem`，支持 XAML 集合语法；赋 null = 清空 |
| `Current` | `int` | `0` | 当前步索引（0 基）；推导时钳制到 `[0, Count-1]`，无步骤时为 `-1` |
| `Status` | `StepsStatus` | `Process` | 全局状态，**只作用于当前步** |
| `Variant` | `StepsVariant` | `Default` | 视觉变体 |
| `Direction` | `StepsDirection` | `Horizontal` | 布局方向 |
| `LabelPlacement` | `StepsLabelPlacement` | `Horizontal` | 标签（标题/描述）相对圆圈的位置 |
| `Size` | `StepsSize` | `MD` | 尺寸档位 |
| `IsClickable` | `bool` | `false` | true 时步骤可点击跳转（条目可聚焦、整段可点）；实际动作顺序见下方 `StepClicked` |
| `StepCommand` | `ICommand` | null | 参数 = 被点击步的 `StepItem`（null 时不调用） |
| `TitlePath` / `DescriptionPath` | `string` | null | `ItemsSource` 模式下取标题/描述的属性名（反射；缺属性或取空 → 空字符串，不抛异常） |
| `EffectiveSteps` | `IReadOnlyList<StepItem>` | — | 只读派生：状态推导后的最终步骤列表 |
| `EffectiveCurrent` | `int` | — | 只读派生：钳制后的当前索引 |

`StepItem`（模型，namespace `Av.Steps.Models`，assembly `Av.Steps`）：`Title`、`Description`、`Icon`（非空时**替代**默认序号/对勾/错误图标；Dot 变体除外）、`Status`（`StepsStatus?`，**有值即覆盖该步状态、忽略位置**；`null` 跟随全局推导）、`IsDisabled`、`Data`（`ItemsSource` 模式下由控件注入的原始业务对象；声明式用法恒为 null）、`EffectiveStatus`/`Index`/`IsLast`（推导后回写）。

| 事件 | 参数 | 说明 |
|---|---|---|
| `StepClicked` | `StepClickedEventArgs`（`Index`、`Item`=推导后 `StepItem`、`Data`=`Item.Data`） | **仅 `IsClickable=true` 且该步未禁用时触发**。点击时严格按序：**① `StepClicked` 事件 → ② 更新 `Current`（连带同步触发 `CurrentChanged`）→ ③ 调 `StepCommand`** |
| `CurrentChanged` | `CurrentChangedEventArgs`（`OldValue`、`NewValue` 已钳制） | `Current` 变化后（用户点击跳转或代码赋值都会触发） |

### 6.2 枚举

- `StepsStatus`：`Wait`(0 中性色圈) / `Process`(1 主色圈 + 序号) / `Finish`(2 主色圈 + 对勾，连线变主色) / `Error`(3 错误色圈 + 错误图标，标题变红)。
- `StepsVariant`：`Default`(0 圆圈+序号/图标+直线连线) / `Navigation`(1 箭头形分段，整段可点击) / `Dot`(2 小圆点，不显示序号/图标)。
- `StepsDirection`：`Horizontal`(0) / `Vertical`(1)。
- `StepsLabelPlacement`：`Horizontal`(0 标题在圈右) / `Vertical`(1 标题在圈下)。
- `StepsSize`：`SM`(0 圈 24/字号 12) / `MD`(1 圈 32/字号 14) / `LG`(2 圈 40/字号 16)。

### 6.3 伪类

| 元素 | 伪类 |
|---|---|
| `AvSteps` | `:direction-horizontal`、`:direction-vertical`、`:variant-default`、`:variant-navigation`、`:variant-dot`、`:size-sm`、`:size-md`、`:size-lg`、`:label-horizontal`、`:label-vertical` |
| `AvStepItem` | `:status-wait`、`:status-process`、`:status-finish`、`:status-error`、`:clickable`、`:disabled`、`:last`、`:has-custom-icon`、`:direction-horizontal`/`:direction-vertical`、`:label-horizontal`/`:label-vertical`、`:variant-dot`、`:variant-navigation`、`:size-sm`/`:size-md`/`:size-lg` |

### 6.4 示例

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:av="https://av.design/ui"
             xmlns:vm="using:MyApp.ViewModels"
             xmlns:stepsmodels="clr-namespace:Av.Steps.Models;assembly=Av.Steps"
             x:DataType="vm:WizardViewModel">

  <!-- 声明式：Steps 集合 + 元素名 StepItem（注意不是 AvStepItem） -->
  <av:AvSteps Current="{Binding Current, Mode=TwoWay}" IsClickable="True">
    <av:AvSteps.Steps>
      <stepsmodels:StepItem Title="填写信息" Description="第一步：基础资料"/>
      <stepsmodels:StepItem Title="确认内容" Description="第二步：核对内容"/>
      <stepsmodels:StepItem Title="支付方式" IsDisabled="True"/>
      <stepsmodels:StepItem Title="提交完成"/>
    </av:AvSteps.Steps>
  </av:AvSteps>

  <!-- ItemsSource 模式：TitlePath/DescriptionPath 映射 + 点击命令 -->
  <av:AvSteps ItemsSource="{Binding OrderSteps}"
              TitlePath="Name"
              DescriptionPath="Detail"
              Variant="Navigation"
              IsClickable="True"
              StepCommand="{Binding LogStepCommand}"/>

  <av:AvSteps Direction="Vertical" Current="1" LabelPlacement="Vertical">
    <av:AvSteps.Steps>
      <stepsmodels:StepItem Title="步骤一" Description="长描述会自动换行。"/>
      <stepsmodels:StepItem Title="步骤二"/>
    </av:AvSteps.Steps>
  </av:AvSteps>
</UserControl>
```

```csharp
// VM 侧形状
public int Current { get; set; }                                   // 双向绑定目标
public ObservableCollection<OrderStep> OrderSteps { get; } = new(); // ItemsSource 模式

[RelayCommand]                                        // CommunityToolkit.Mvvm；参数类型即 StepItem
private void LogStep(StepItem item)
    => ClickLog = $"Index={item.Index}，Data={(item.Data as OrderStep)?.Name}";
```

### 6.5 坑

- **`Status` 只作用于当前步**：想整条流程"前面全 Finish、当前 Process、后面 Wait"不需要逐项设置，推导会自动处理；反过来，想给**非当前步**单独上色只能设 `StepItem.Status`（有值即覆盖，且忽略位置）。
- `Steps` 与 `ItemsSource` 同时给时 `ItemsSource` 胜出；从 `ItemsSource` 切回声明式时别忘了清 `ItemsSource`。
- `IsClickable=false`（默认）时**点击什么都不发生**（连 `StepClicked` 都没有）——要"点步骤跳转"必须显式打开；且 `IsClickable=true` 时点击会**由控件自己更新 `Current`**（顺序：`StepClicked` → `Current` → `StepCommand`），你别在命令里再算一遍互斥逻辑。事件参数没有 `Cancel`（`StepClickedEventArgs` 只有 `Index`/`Item`/`Data`），所以**不能靠事件拦下这次跳转**——要禁止某步被点，就提前把该步 `IsDisabled=true`。
- `StepCommand` 的参数是 `StepItem`（不是业务对象）；业务对象要自己从 `item.Data` 取。
- 禁用的单步在 `IsClickable=true` 下不可点、不聚焦，但**不拦程序化 `Current` 赋值**（`Current` 直接钳制到范围）。
- `StepItem.Icon` 会**替代**序号/对勾/错误图标（Dot 变体除外），给了图标就看不到"第几步"的数字。
- **`ItemsSource` 模式的 v1 限制**：由业务对象映射出来的 `StepItem` **不支持逐项 `Status` / `Icon` / `IsDisabled` 覆盖**（映射时被固定为 `Status=null`、`IsDisabled=false`、`Icon=null`）。要逐项控制这三项，改用声明式 `Steps` 集合（或给业务对象换成含这些语义的模型并在 XAML 侧手工建 `StepItem`）。
- `TitlePath`/`DescriptionPath` 是**反射 + `ToString()`** 取值：属性不存在、值为 null 或反射抛异常都静默变成空字符串（不报错），所以"标题没显示"通常是路径名写错而不是崩溃。
- 不要声明 `AvStepItem`：它是容器控件，其 `Index`/`Status`/`IsLast` 等由父级注入，手写会得到错乱状态。

## 七、AvPagination（列表分页）

**要点**：**纯展示型分页器**。只持 `TotalCount` / `PageSize` / `PageIndex` 三个数，**不持有数据、不理解查询、不自己取数**。数据怎么来完全由你决定：本地切片或服务端查询。与 DataGrid 解耦，也可配 Tree / Card 列表 / `AvSelectTable` 服务端分页。

> 一句话记住用法：**分页控件不给数据，只报事件；数据由你查。**

### 7.1 关键属性

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `TotalCount` | `int` | `0` | 总条数；负值按 0 处理，`PageCount = Ceiling(TotalCount / PageSize)` |
| `PageSize` | `int` | `10` | 每页条数；`<= 0` 按 1 处理（不抛异常） |
| `PageIndex` | `int` | `1` | 当前页（**1 基**），**默认双向绑定**；写入越界自动钳制到 `[1, max(PageCount,1)]` |
| `MaxVisiblePages` | `int` | `7` | 页号窗口按钮数上限（含首末页与省略号槽位）；`< 5` 按 5 处理 |
| `PageSizeOptions` | `IList<int>` | `{10,20,50,100}` | 每页条数下拉候选（实例级独立列表） |
| `ShowTotal` | `bool` | `true` | 显示"共 N 条" |
| `ShowSizeChanger` | `bool` | `true` | 显示每页条数下拉 |
| `ShowQuickJumper` | `bool` | `false` | 显示"跳至 N 页"输入 |
| `IsDisabled` | `bool` | `false` | 整体禁用（内部按钮/下拉全不可点、不触发事件）；查询在途时挂起交互的推荐手段 |
| `Size` | `PaginationSize` | `MD` | 尺寸档位 |
| `PageChangedCommand` | `ICommand` | null | 命令通道，参数 = `PaginationChangedEventArgs`（与事件互不排斥） |
| `PageCount` / `HasPrevPage` / `HasNextPage` | `int` / `bool` / `bool` | — | 只读派生 |
| `VisiblePages` | `IReadOnlyList<PaginationEntry>` | — | 只读派生：当前页号窗口条目（页号 + 省略号） |

| 事件 / 字段 | 说明 |
|---|---|
| `PageChanged`（`EventHandler<PaginationChangedEventArgs>`） | 分页变化；**只在页码/每页条数真实变化时触发**（点当前页、越界的前/后页都不触发） |

### 7.2 枚举与条目模型

- `PaginationSize`：`SM`(0 紧凑 24px，工具栏/嵌入式) / `MD`(1 默认 32px) / `LG`(2 宽松 40px，触屏/移动)。
- `PaginationEntryKind`：`Page`(0 可点击页号，`PaginationEntry.PageIndex` 有效，1 基) / `Ellipsis`(1 **省略号——不可点击，仅视觉折叠**，`PageIndex` 为 0)。`PaginationEntry` 是结构体，有 `Kind`、`PageIndex`、`IsEllipsis`、静态 `Page(int)` / `Ellipsis`。
- `PaginationChangeReason`（**一次变化只发一个事件，用它区分来源**）：`Page`(0 点页号) / `Prev`(1) / `Next`(2) / `Jump`(3 快速跳页提交) / `PageSize`(4 切换每页条数，**可能同时改变页码**)。
- `PaginationChangedEventArgs`：`OldPageIndex`、`NewPageIndex`（**1 基，已钳制**）、`OldPageSize`、`NewPageSize`、`Reason`、`PageIndexChanged`、`PageSizeChanged`。它继承 `RoutedEventArgs`，可直接当命令参数。

### 7.3 伪类与样式类

| 元素 | 伪类 |
|---|---|
| `AvPagination` | `:disabled`、`:first-page`（无上一页）、`:last-page`（无下一页）、`:empty`（`PageCount == 0`）、`:size-sm`、`:size-md`、`:size-lg` |

页号按钮与省略号**不是模板里写死的元素**，而是由控件按当前页号窗口动态生成（复用池），并带上样式类：页号按钮 `Button.pagination-item`（当前页额外带 `active` 类），省略号 `TextBlock.pagination-ellipsis`。自定义当前页/省略号外观用 `Selector="Button.pagination-item.active"` 这类选择器；只读的 `VisiblePages` 暴露同一份页号窗口数据（`PaginationEntry.Kind`/`PageIndex`）供你自绘。

### 7.4 示例：两种集成模式

> 下面 VM 片段用最朴素的手写属性（组件库本体不依赖 CommunityToolkit.Mvvm）。你若用 `[ObservableProperty]`，换成语义等价的生成属性即可，形状不变。

```xml
<!-- 模式 A：本地切片（数据全在内存） -->
<Grid RowDefinitions="*,Auto">
  <av:DataGrid Grid.Row="0" ItemsSource="{Binding PagedRows}"/>
  <av:AvPagination Grid.Row="1"
                   TotalCount="{Binding AllRows.Count}"
                   PageIndex="{Binding PageIndex, Mode=TwoWay}"
                   PageSize="{Binding PageSize, Mode=TwoWay}"
                   HorizontalAlignment="Right"/>
</Grid>
```

```csharp
// 模式 A 的 VM：TotalCount 绑全量数量，自己按 PageIndex/PageSize 切片给表格
public ObservableCollection<Row> AllRows { get; } = new();
public ObservableCollection<Row> PagedRows { get; } = new();

private int _pageIndex = 1;
public int PageIndex
{
    get => _pageIndex;
    set { if (SetProperty(ref _pageIndex, value)) Refresh(); }
}

private int _pageSize = 10;
public int PageSize
{
    get => _pageSize;
    set { if (SetProperty(ref _pageSize, value)) Refresh(); }
}

private void Refresh()
{
    PagedRows.Clear();
    foreach (var r in AllRows.Skip((PageIndex - 1) * PageSize).Take(PageSize)) PagedRows.Add(r);
}
```

```xml
<!-- 模式 B：服务端查询（命令是唯一入口；查询在途用 IsDisabled 挂起交互） -->
<Grid RowDefinitions="*,Auto">
  <av:DataGrid Grid.Row="0" ItemsSource="{Binding ServerRows}"/>
  <av:AvPagination Grid.Row="1"
                   TotalCount="{Binding ServerTotalCount}"
                   PageIndex="{Binding ServerPageIndex, Mode=TwoWay}"
                   PageSize="{Binding ServerPageSize, Mode=TwoWay}"
                   IsDisabled="{Binding IsQuerying}"
                   PageChangedCommand="{Binding ReloadPageCommand}"
                   HorizontalAlignment="Right"/>
</Grid>
```

```csharp
// 模式 B 的 VM：只处理"要我查哪一页"，回填数据 + 回写 PageIndex/PageSize
// 需要的绑定成员：ServerRows（结果）、ServerPageIndex / ServerPageSize（双向）、
//                ServerTotalCount（服务端总量，普通属性即可）、IsQuerying（查询在途 → IsDisabled）

[RelayCommand]
private async Task ReloadPage(PaginationChangedEventArgs e)
{
    IsQuerying = true;
    try
    {
        var page = await Api.QueryAsync(e.NewPageIndex, e.NewPageSize);   // 你自己的查询
        ServerRows.Clear();
        foreach (var r in page.Items) ServerRows.Add(r);
        ServerPageIndex = e.NewPageIndex;    // 服务端可能钳制过页码 → 回写
        ServerPageSize = e.NewPageSize;
        // TotalCount 同理回写到绑定源
    }
    finally { IsQuerying = false; }
}
```

### 7.5 坑

- **别指望它过滤数据**：`TotalCount` 是你告诉它的，切片/查询是你做的；只改 `PageIndex` 不会让表格换内容（除非你监听事件去查）。
- **`PageIndex` 是 1 基**：和 `Skip((PageIndex - 1) * PageSize)` 配对；自己写的集合索引是 0 基，混用会出现"第一页空/少一条"。
- **`PageChanged` 只在真实变化时触发**：点当前页号、点已禁用的前/后页都不会触发，别把它当"点击就刷新"的钩子。
- **`PageSize` 默认 10、`PageSizeOptions` 默认 `{10,20,50,100}`**；换候选要同时保证当前 `PageSize` 在候选里，否则下拉选中项与 `PageSize` 视觉不一致。
- 切 `PageSize` 时页码可能被同时钳制（Reason=`PageSize`，且 `PageIndexChanged` 可能为 true），务必用 `e.NewPageIndex` / `e.NewPageSize` 而不是自己算。
- 边界两种情况不一样：**空数据**（`TotalCount=0` → `PageCount=0`）时页号区是 **0 项**（`VisiblePages` 为空，只剩"共 0 条"与前/后页按钮，二者都禁用）；**单页**（`PageCount=1`）时页号区是 **1 项**（就一个"1"，无省略号）。两种情况都不用自己 hide 控件。
- 服务端分页时**必须回写** `PageIndex`/`PageSize`：服务端钳制过的页码不回写，控件与真实数据就错位了。

## 八、组合套路

1. **壳**：`AvNavMenu`（左侧）+ `AvTopMenu`（可选顶栏）+ `AvBreadcrumb`（内容区顶部）+ 内容区。三者通过同一个路由串联动：NavMenu/TopMenu 选中项 `Tag` 携带路由，Breadcrumb 的中间项 `Command`/`ItemClicked` 回溯。
2. **列表页**：`AvDataGrid`（或 Tree/Card 列表）+ `AvPagination` 放同一 `Grid` 的 `*,Auto` 两行；`TotalCount` 绑全量数量（本地切片）或服务端返回总量（服务端查询）。
3. **流程页**：`AvSteps` 放顶部做进度指示（`Current` 与 `AvTabs.SelectedIndex` 双向联动时用 `CurrentChanged` 单向驱动 `SelectedIndex`，避免互相触发）；`AvTabs` 或 `ContentControl` 放当前步内容。
4. **编辑器多文档**：`AvTabs` + `Closable` + `AddButton` + `LazyLoad`；点击 `+` 自己造文档并加入 `ObservableCollection`，关闭时通过 `TabClosed` 做"未保存提示"（`e.Cancel = true` 拦下）。
5. **主题一致性**：导航控件表面可用 `ThemeMode="Light|Dark"` 单独强制（例如深色顶栏 + 浅色内容区），其余控件跟随全局 `AvDesignHost.SetThemeVariant`。

## 九、来源

- `Av.Design/documentation/api/Av.NavMenu.md`、`Av.TopMenu.md`、`Av.Tabs.md`、`Av.Breadcrumb.md`、`Av.Steps.md`、`Av.Pagination.md`
- Gallery 示例：`Gallery/Views/NavMenuDemo/`、`TopMenuDemo/`、`TabsDemo/`、`BreadcrumbDemo/`、`StepsDemo/`、`PaginationDemo/`；导航壳真实结构 `Gallery/Views/Shared/AppShellView.axaml`、`Gallery/Views/Main/MainWindow.axaml`
- 默认值/伪类/边界行为核实：`Av.NavMenu/Controls/AvNavMenu*.cs`、`Av.NavMenu/Models/NavMenuItem.cs`、`Av.TopMenu/Controls/AvTopMenu*.cs`、`Av.Tabs/Controls/AvTabs*.cs`、`Av.Breadcrumb/Controls/*.cs`、`Av.Steps/Controls/*.cs`、`Av.Pagination/Controls/*.cs`
- 类型总清单：`.qwen/tmp/av-design-skill/references/00-type-inventory.md`
