# Av.Tree 组件文档

## 1. 概述

Av.Tree 是一个基于 Avalonia UI 的树形表格组件，继承自 `TemplatedControl`。该组件将扁平数据源自动转换为树形层级结构，同时提供类似 DataGrid 的列式布局能力。

**核心特性：**

- 扁平数据（Id/ParentId）自动转换为树形层级结构
- 基于列的布局系统，与 DataGrid 列体系兼容
- 可指定任意列显示树形缩进结构
- 节点展开/折叠，支持可见级联控制
- 行内编辑功能（通过 `CurrentEditingRow` 控制）
- 列拖拽调整宽度、固定表头与滚动同步
- 列排序（UI 层面）
- 三种选择模式：独立选择、级联选择、受限选择
- 全量样式通过 `DynamicResource` 驱动，支持主题切换
- 内置 TreeHelper 工具类，提供预设主题和选择配置

**命名空间：** `Av.Tree`
**程序集：** `Av.Tree`

---

## 2. 属性列表

### 2.1 数据相关属性

| 属性名 | 类型 | 默认值 | 绑定模式 | 说明 |
|--------|------|--------|----------|------|
| `ItemsSource` | `IEnumerable?` | null | TwoWay | 扁平数据源，组件自动按 Id/ParentId 转换为树形结构 |
| `Columns` | `ObservableCollection<BaseColumn>?` | null | OneWay | 列定义集合 |
| `IdField` | `string` | `"Id"` | OneWay | 数据主键字段名 |
| `ParentIdField` | `string` | `"ParentId"` | OneWay | 数据父节点 ID 字段名 |
| `SelectedItems` | `ObservableCollection<object>?` | null | TwoWay | 已选中项集合 |

### 2.2 树形相关属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `ExpandAll` | `bool` | `true` | 初始化时是否展开所有节点 |
| `IndentWidth` | `double` | `20` | 树形缩进宽度（像素） |
| `TreeCellBinding` | `string?` | null | 显示树形结构的列字段绑定名 |
| `TreeIconSize` | `double` | `16` | 展开/折叠图标尺寸 |
| `TreeIconBrush` | `IBrush?` | null | 展开/折叠图标颜色 |
| `TreeIconHoverBrush` | `IBrush?` | null | 展开/折叠图标悬停颜色 |
| `Editable` | `bool` | `true` | 是否允许行内编辑 |
| `CurrentEditingRow` | `int` | `-1` | 当前编辑行索引，-1 表示无编辑行 |

### 2.3 表头样式属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `RenderHeader` | `bool` | `true` | 是否渲染表头 |
| `HeaderFontSize` | `double?` | `14` | 表头字体大小 |
| `HeaderFontFamily` | `FontFamily?` | `Default` | 表头字体族 |
| `HeaderFontWeight` | `FontWeight?` | `SemiBold` | 表头字重 |
| `HeaderFontStyle` | `FontStyle?` | `Normal` | 表头字体样式 |
| `HeaderForeground` | `IBrush?` | null | 表头前景色 |
| `HeaderBackground` | `IBrush?` | null | 表头背景色 |
| `HeaderBorderBrush` | `IBrush?` | null | 表头边框颜色 |
| `HeaderHorizontalAlignment` | `HorizontalAlignment` | `Center` | 表头水平对齐方式 |
| `HeaderVerticalAlignment` | `VerticalAlignment` | `Center` | 表头垂直对齐方式 |
| `HeaderRowHeight` | `GridLength` | `40` | 表头行高（像素） |

### 2.4 主体样式属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `BodyFontSize` | `double?` | `14` | 主体字体大小 |
| `BodyFontFamily` | `FontFamily?` | `Default` | 主体字体族 |
| `BodyFontWeight` | `FontWeight?` | `Normal` | 主体字重 |
| `BodyFontStyle` | `FontStyle?` | `Normal` | 主体字体样式 |
| `BodyForeground` | `IBrush?` | null | 主体前景色 |
| `BodyBackground` | `IBrush?` | null | 主体背景色 |
| `CellBorderBrush` | `IBrush?` | null | 单元格边框颜色 |
| `BodyRowHeight` | `GridLength` | `36` | 主体行高（像素） |
| `SelectedRowBackground` | `IBrush?` | null | 选中行背景色 |
| `NodeDisabledForeground` | `IBrush?` | null | **禁用节点的行文字画刷**（null = 回退 `BodyForeground`；主题键 `Av.Brush.Tree.Node.Disabled.Foreground`，见 §6.4） |

### 2.5 选择相关属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `SelectionMode` | `TreeSelectionMode` | `Independent` | 选择模式 |
| `ConstrainedSelectionType` | `ConstrainedSelectionType` | `MaxCount` | 受限选择类型 |
| `MaxSelectionCount` | `int` | `int.MaxValue` | 最大选择数量 |
| `SelectableSpecificLevel` | `int` | `0` | 可选择的特定层级（从 0 开始） |
| `IsSelectableMember` | `string?` | null | **节点可选性数据成员名**（数据对象上的布尔属性，支持一层路径如 `"Org.CanSelect"`；`false` = 该节点被禁用，见 §6.4） |
| `SelectablePredicate` | `Func<object, bool>?` | null | **节点可选性谓词**（返回 `false` = 禁用；与 `IsSelectableMember` 同时配置时 AND，见 §6.4） |
| `IsMultiple` | `bool` | `false` | 是否允许多选 |
| `SelectionColumnWidth` | `GridLength` | `32` | 选择列宽度 |

### 2.6 排序相关属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `SortIconBrush` | `IBrush?` | null | 排序图标颜色 |
| `ActiveSortIconBrush` | `IBrush?` | null | 激活排序图标颜色 |
| `SortIconSize` | `double` | `12` | 排序图标尺寸 |

### 2.7 命令与事件

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `RowClickCommand` | `ICommand?` | 行点击命令 |
| `ItemCheckStatusChangedCommand` | `ICommand?` | 单项选中状态变化命令 |
| `AllItemCheckStatusChangedCommand` | `ICommand?` | 全选状态变化命令 |
| `ItemCheckStatusChanged` | 事件 | 单项选中状态变化事件 |
| `AllItemCheckStatusChanged` | 事件 | 全选状态变化事件 |

---

## 3. 枚举类型

### 3.1 TreeSelectionMode

选择模式枚举，定义树节点的选择行为。

| 值 | 说明 |
|----|------|
| `Independent` | **独立模式**：每个节点的选中状态独立，互不影响 |
| `Cascading` | **级联模式**：选中父节点自动选中所有子节点；取消子节点时父节点随子集状态更新——**仅全选/全不选两态**（半选三态未实现，见 §6.2） |
| `Constrained` | **受限模式**：选择行为受约束条件限制，由 `ConstrainedSelectionType` 和 `MaxSelectionCount` 等属性共同控制 |

### 3.2 ConstrainedSelectionType

受限选择类型枚举，仅在 `SelectionMode` 为 `Constrained` 时生效。

| 值 | 说明 |
|----|------|
| `MaxCount` | 限制最大选择数量，超过 `MaxSelectionCount` 后无法继续选择 |
| `LeafNodesOnly` | 仅叶子节点可选，非叶子节点不参与选择 |
| `SpecificLevel` | 仅指定层级的节点可选，由 `SelectableSpecificLevel` 属性指定层级索引 |

### 3.3 SortDirection

排序方向枚举。

| 值 | 说明 |
|----|------|
| `Ascending` | 升序 |
| `Descending` | 降序 |

---

## 4. TreeNode 模型

`TreeNode` 是 Av.Tree 内部的树节点模型，每个节点封装一条原��数据并提供树形结构所需的元数据。

### 4.1 属性

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `Data` | `object?` | 被封装的原始数据对象 |
| `Id` | `object?` | 节点唯一标识，从原始数据的 `IdField` 字段获取 |
| `ParentId` | `object?` | 父节点标识，从原始数据的 `ParentIdField` 字段获取 |
| `Parent` | `TreeNode?` | 父节点引用，根节点为 null |
| `Children` | `ObservableCollection<TreeNode>` | 子节点集合 |
| `Level` | `int` | 节点层级深度，根节点为 0 |
| `IsExpanded` | `bool` | 是否展开，变更时触发子节点可见性级联更新 |
| `IsVisible` | `bool` | 是否可见，受父节点展开状态影响 |
| `IsSelected` | `bool` | 是否被选中 |

### 4.2 计算属性

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `HasChildren` | `bool` | 是否包含子节点 |
| `IsLeaf` | `bool` | 是否为叶子节点（无子节点） |
| `IsRoot` | `bool` | 是否为根节点（无父节点） |

### 4.3 方法

| 方法名 | 返回值 | 说明 |
|--------|--------|------|
| `ToggleExpanded()` | `void` | 切换展开/折叠状态 |
| `ExpandAll()` | `void` | 展开当前节点及其所有后代 |
| `CollapseAll()` | `void` | 折叠当前节点及其所有后代 |
| `GetVisibleDescendants()` | `IEnumerable<TreeNode>` | 获取当前节点下所有可见后代节点 |
| `GetPath()` | `IEnumerable<TreeNode>` | 获取从根节点到当前节点的路径 |

---

## 5. 列类型

Av.Tree 的列系统与 DataGrid 兼容，支持以下列类型。

### 5.1 BaseColumn

列的基类，定义列的基本属性。

### 5.2 Column

通用数据列，用于绑定和显示数据字段的值。继承自 `BaseColumn`。

### 5.3 SelectionColumn

选择列，在行首渲染复选框列，用于多选操作。列宽由 `SelectionColumnWidth` 属性控制（默认 32px）。

### 5.4 ColumnHeaderExtend

表头扩展装饰器，用于在表头单元格中添加额外的 UI 元素（如图标、提示等）。

### 5.5 SortCommandParameter

排序命令参数对象，承载列排序相关的参数信息，配合表头排序图标使用。

---

## 6. 选择模式详解

### 6.1 Independent（独立模式）

每个树节点的选中状态完全独立。选中或取消某个节点不会影响其父节点或子节点的状态。

**适用场景：** 用户需要对树中任意节点进行独立的选择操作，无需维护层级关系。

**配置方式：**
```xaml
<Tree SelectionMode="Independent" />
```

或使用 TreeHelper：
```csharp
TreeHelper.ConfigureIndependentSelection(tree);
```

### 6.2 Cascading（级联模式）

选中状态在父子节点之间级联传播：

- **向下级联**：选中父节点自动选中所有子孙节点，取消父节点自动取消所有子孙节点
- **向上传播**（仅全选/全不选两态）：选中子节点时，父节点根据子节点状态自动更新：
  - 所有子节点选中 → 父节点选中
  - 部分子节点选中 → 父节点保持当前状态（不置半选）
  - 所有子节点取消 → 父节点取消
  - **半选三态（父节点 Indeterminate）未实现**：状态模型当前仅 bool（TreeNode.IsSelected / 勾选框赋值 / ItemCheckStatusChanged 参数均无 null 态）——本文档曾宣称"父进入半选（Indeterminate）状态"，与实现不符，2026-09-06 收尾修正；三态属规划能力，待状态模型升级（关联 SelectTree §18#7 与 Av.SelectTree.md §20 作结）

**适用场景：** 需要维护层级选择关系的场景，如权限管理、文件夹选择等。

**配置方式：**
```xaml
<Tree SelectionMode="Cascading" />
```

或使用 TreeHelper：
```csharp
TreeHelper.ConfigureCascadingSelection(tree);
```

### 6.3 Constrained（受限模式）

在级联选择的基础上增加约束条件，由 `ConstrainedSelectionType` 决定约束类型。

#### MaxCount（最大数量限制）

限制用户最多可选 `MaxSelectionCount` 个节点。超出限制后无法继续选择新节点。

```xaml
<Tree
    SelectionMode="Constrained"
    ConstrainedSelectionType="MaxCount"
    MaxSelectionCount="5" />
```

或使用 TreeHelper：
```csharp
TreeHelper.ConfigureMaxCountConstraint(tree, maxCount: 5);
```

#### LeafNodesOnly（仅叶子节点可选）

只有叶子节点可以被选中，非叶子节点不参与选择交互。

```xaml
<Tree
    SelectionMode="Constrained"
    ConstrainedSelectionType="LeafNodesOnly" />
```

或使用 TreeHelper：
```csharp
TreeHelper.ConfigureLeafNodesOnlyConstraint(tree);
```

行为细节（2026-09-19 补齐）：非叶节点在**节点级**即判定为不可选——多选勾选框置灰禁用、单选与多选的行点击都不改变选中、行文字按 `NodeDisabledForeground` 置灰；**非叶节点点击退化为展开/折叠**（展开三角本就独立于行点击，两者都可用）；`SelectAll` 与级联选中一并跳过禁用节点。

> 单选与受限模式不冲突：`SelectionMode="Constrained"` 在单选（`IsMultiple=False`）下照常生效——这是"只能选末级"的常见形态。

#### SpecificLevel（指定层级可选）

只有指定层级的节点可以被选中，层级索引由 `SelectableSpecificLevel` 指定（从 0 开始计数）。

```xaml
<Tree
    SelectionMode="Constrained"
    ConstrainedSelectionType="SpecificLevel"
    SelectableSpecificLevel="2" />
```

或使用 TreeHelper：
```csharp
TreeHelper.ConfigureSpecificLevelConstraint(tree, level: 2);
```

#### 单选配置

TreeHelper 提供快捷方法配置单选模式：

```csharp
TreeHelper.ConfigureSingleSelection(tree);
```

### 6.4 节点级禁用（数据级不可选，2026-09-19 新增）

内置三种约束是**结构级**规则（层级 / 是否叶子 / 数量）；按业务禁用**具体节点**（停用机构、无权限节点、已归档品类…）走两个**数据级**属性：

| 属性 | 形态 | 适用 |
|------|------|------|
| `IsSelectableMember` | 数据对象上的布尔属性名（支持一层路径 `"Org.CanSelect"`） | 数据里本就有可用性字段；零代码、可数据驱动。成员缺失 / 非布尔值 = 不做判定（宽容） |
| `SelectablePredicate` | `Func<object, bool>`（返回 `false` = 禁用） | 运行时规则算出来的可用性（按当前登录人权限、按日期…），不必往 DTO 上塞 UI 字段 |

两者同时配置时为 **AND**（都通过才可选）。也可只用一个。

```xaml
<!-- 数据字段驱动 -->
<Tree ItemsSource="{Binding OrgTree}" IsSelectableMember="CanSelect" />

<!-- 规则驱动：停用机构不可选 -->
<Tree ItemsSource="{Binding OrgTree}" SelectablePredicate="{Binding IsOrgSelectable}" />
```

**判定入口**（两个公开方法，语义不同，勿混用）：

| 方法 | 含哪些判定 | 用途 |
|------|-----------|------|
| `IsNodeSelectable(TreeNode)` | 数据级禁用 + 结构级（LeafNodesOnly / SpecificLevel）；**不含** MaxCount 计数与"已选中放行" | 勾选框可用性、禁用行置灰、点击拦截、全选/级联的参与域 |
| `CanSelectNode(TreeNode)` | 已选中放行 → `IsNodeSelectable` → MaxCount 计数 | 本次选择是否执行 |

**不变量（禁用节点不进入"选择域"）**：

- 不被点击选中（单选 / 多选行点击与勾选框路径均拒绝，勾选框会回滚为原状态）、程序化 `SelectNode`/`SelectDataItem` 亦拒绝且不发事件/命令；
- 不被 `SelectAll` 与级联选中；级联向上聚合时**不参与**"可选子节点是否全选"的判定（禁用子节点不会把父节点永久卡在未选中）；
- 但**已选中的禁用节点总是可以取消选择**（与内置约束一致，避免值被锁死）；
- 视觉：行文字按 `NodeDisabledForeground`（主题键 `Av.Brush.Tree.Node.Disabled.Foreground`）置灰；多选额外把勾选框置为不可用。展开/折叠图标不受影响；
- 点击被禁用的**非叶**节点 → 退化为展开/折叠（避免"点了没反应"），叶节点点击无副作用。该次点击不触发 `RowClickCommand`。

> 边界：禁用节点的**后代不受牵连**（父被禁用不断其子树可选性）。面板类封装（如 `Av.SelectTree`）用 `IsSelectableMember` + `SelectablePredicate` 直接透传本能力。

---

## 7. 数据源转换

Av.Tree 将扁平数据列表自动转换为树形层级结构。数据对象需包含 `Id` 和 `ParentId` 字段（可通过 `IdField` 和 `ParentIdField` 属性自定义字段名）。

### 转换规则

1. 遍历 `ItemsSource` 中的每条数据
2. 读取每条数据的 `IdField` 和 `ParentIdField` 字段值
3. `ParentId` 为空或与 `Id` 相等的节点视为根节点
4. 根据 `ParentId` 将节点挂载到对应的父节点下
5. 为每个 `TreeNode` 计算 `Level`、`HasChildren`、`IsLeaf` 等属性

### 数据示例

```csharp
// 扁平数据
var items = new List<object>
{
    new { Id = 1, ParentId = (int?)null, Name = "根节点1" },
    new { Id = 2, ParentId = 1, Name = "子节点1-1" },
    new { Id = 3, ParentId = 1, Name = "子节点1-2" },
    new { Id = 4, ParentId = 2, Name = "子节点1-1-1" },
};
tree.ItemsSource = items;
```

组件内部自动构建如下层级结构：

```
根节点1 (Level 0)
├── 子节点1-1 (Level 1)
│   └── 子节点1-1-1 (Level 3)
└── 子节点1-2 (Level 2)
```

### 自定义字段名

```xaml
<Tree
    IdField="NodeId"
    ParentIdField="NodeParentId"
    ItemsSource="{Binding MyItems}" />
```

---

## 8. 模板结构

Av.Tree 的控制模板采用以下结构，可通过 `ControlTemplate` 自定义。

```
Border (外层容器, CornerRadius=4)
└── Grid (IsSharedSizeScope=True, 2 行)
    ├── Grid#HeaderGrid (Row 0, RenderHeader=true 时可见)
    │   └── 表头行内容
    └── ScrollViewer#PART_ScrollViewer (Row 1, 星号高度)
        └── Grid#MainGrid
            └── 树形数据行内容
```

### 模板部件

| 部件名称 | 类型 | 必需 | 说明 |
|----------|------|------|------|
| `PART_ScrollViewer` | `ScrollViewer` | 是 | 内容滚动容器，承载树形数据主体区域 |

### 命名元素

| 元素名称 | 说明 |
|----------|------|
| `HeaderGrid` | 表头区域，受 `RenderHeader` 属性控制可见性 |
| `MainGrid` | 主体数据区域，承载所有树形数据行 |

---

## 9. TreeHelper 工具方法

`TreeHelper` 提供一组静态方法，用于快速配置组件样式和选择行为。

### 9.1 预设样式

| 方法 | 说明 |
|------|------|
| `ApplyDefaultStyle(tree)` | 应用默认样式 |
| `ApplyCompactStyle(tree)` | 应用紧凑样式（减小行高和间距） |
| `ApplySpacedStyle(tree)` | 应用宽松样式（增大行高和间距） |
| `ApplyLargeStyle(tree)` | 应用大尺寸样式（增大字体和行高） |

### 9.2 主题配置

| 方法 | 说明 |
|------|------|
| `ApplyCustomColorTheme(tree, primaryColor, backgroundColor, ...)` | 应用自定义配色主题 |
| `ApplyDarkTheme(tree)` | 应用深色主题 |
| `ApplyLightTheme(tree)` | 应用浅色主题 |
| `ResetToDefaultStyle(tree)` | 重置为默认样式 |

### 9.3 选择模式配置

| 方法 | 说明 |
|------|------|
| `ConfigureIndependentSelection(tree)` | 配置独立选择模式 |
| `ConfigureCascadingSelection(tree)` | 配置级联选择模式 |
| `ConfigureMaxCountConstraint(tree, maxCount)` | 配置最大数量限制 |
| `ConfigureLeafNodesOnlyConstraint(tree)` | 配置仅叶子节点可选 |
| `ConfigureSpecificLevelConstraint(tree, level)` | 配置指定层级可选 |
| `ConfigureSingleSelection(tree)` | 配置单选模式 |

### 9.4 使用示例

```csharp
// 应用深色主题 + 级联选择
TreeHelper.ApplyDarkTheme(tree);
TreeHelper.ConfigureCascadingSelection(tree);

// 应用紧凑样式 + 限制最多选 3 项
TreeHelper.ApplyCompactStyle(tree);
TreeHelper.ConfigureMaxCountConstraint(tree, 3);
```

---

## 10. 使用示例

### 10.1 基础树形表格

```xaml
<av:Tree
    x:Name="MyTree"
    ItemsSource="{Binding FlatData}"
    TreeCellBinding="Name"
    ExpandAll="True"
    IdField="Id"
    ParentIdField="ParentId" />
```

### 10.2 带自定义列的树形表格

```xaml
<av:Tree
    ItemsSource="{Binding FlatData}"
    TreeCellBinding="Name"
    ExpandAll="True">
    <av:Tree.Columns>
        <av:Column Header="名称" Binding="{Binding Name}" Width="200" />
        <av:Column Header="描述" Binding="{Binding Description}" Width="300" />
        <av:Column Header="状态" Binding="{Binding Status}" Width="100" />
    </av:Tree.Columns>
</av:Tree>
```

### 10.3 级联选择

```xaml
<av:Tree
    ItemsSource="{Binding FlatData}"
    TreeCellBinding="Name"
    SelectionMode="Cascading"
    SelectedItems="{Binding SelectedNodes}">
    <av:Tree.Columns>
        <av:SelectionColumn />
        <av:Column Header="名称" Binding="{Binding Name}" Width="*" />
    </av:Tree.Columns>
</av:Tree>
```

### 10.4 受限选择（最大数量限制）

```xaml
<av:Tree
    ItemsSource="{Binding FlatData}"
    TreeCellBinding="Name"
    SelectionMode="Constrained"
    ConstrainedSelectionType="MaxCount"
    MaxSelectionCount="5"
    SelectedItems="{Binding SelectedNodes}"
    ItemCheckStatusChangedCommand="{Binding ItemCheckCommand}">
    <av:Tree.Columns>
        <av:SelectionColumn />
        <av:Column Header="名称" Binding="{Binding Name}" Width="*" />
    </av:Tree.Columns>
</av:Tree>
```

### 10.5 行内编辑

```xaml
<av:Tree
    ItemsSource="{Binding FlatData}"
    TreeCellBinding="Name"
    Editable="True"
    CurrentEditingRow="{Binding EditingRowIndex}"
    RowClickCommand="{Binding RowClickCommand}">
    <av:Tree.Columns>
        <av:Column Header="名称" Binding="{Binding Name}" Width="200" />
        <av:Column Header="值" Binding="{Binding Value}" Width="150" />
    </av:Tree.Columns>
</av:Tree>
```

### 10.6 自定义主题与样式

```xaml
<av:Tree
    ItemsSource="{Binding FlatData}"
    TreeCellBinding="Name"
    ExpandAll="False"
    IndentWidth="24"
    TreeIconSize="18"
    HeaderRowHeight="44"
    BodyRowHeight="40"
    HeaderFontSize="15"
    BodyFontSize="13"
    HeaderBackground="{DynamicResource HeaderBackgroundBrush}"
    HeaderForeground="{DynamicResource HeaderForegroundBrush}"
    BodyBackground="{DynamicResource BodyBackgroundBrush}"
    BodyForeground="{DynamicResource BodyForegroundBrush}"
    SelectedRowBackground="{DynamicResource SelectedRowBackgroundBrush}"
    CellBorderBrush="{DynamicResource CellBorderBrush}"
    TreeIconBrush="{DynamicResource TreeIconBrush}"
    TreeIconHoverBrush="{DynamicResource TreeIconHoverBrush}">
    <av:Tree.Columns>
        <av:Column Header="名称" Binding="{Binding Name}" Width="*" />
    </av:Tree.Columns>
</av:Tree>
```

---

## 11. 资源令牌

Av.Tree 使用 `DynamicResource` 引用样式资源，以下为实现中使用的资源键。

### 11.1 几何图形资源

| 资源键 | 说明 |
|--------|------|
| `ExpandGeometry` | 展开图标（向右三角形/chevron） |
| `CollapseGeometry` | 折叠图标（向下三角形/chevron） |
| `SortAscendingGeometry` | 升序排序图标（向上三角形） |
| `SortDescendingGeometry` | 降序排序图标（向下三角形） |

### 11.2 颜色与画刷资源

| 资源键 | 说明 |
|--------|------|
| `TreeIconBrush` | 树形展开/折叠图标颜色 |
| `TreeIconHoverBrush` | 树形展开/折叠图标悬停颜色 |
| `HeaderBackgroundBrush` | 表头背景色 |
| `HeaderForegroundBrush` | 表头前景色 |
| `HeaderBorderBrush` | 表头边框颜色 |
| `BodyBackgroundBrush` | 主体背景色 |
| `BodyForegroundBrush` | 主体前景色 |
| `CellBorderBrush` | 单元格边框颜色 |
| `SelectedRowBackgroundBrush` | 选中行背景色 |
| `SortIconBrush` | 排序图标颜色 |
| `ActiveSortIconBrush` | 激活排序图标颜色 |

### 11.3 模板与样式资源

| 资源键 | 说明 |
|--------|------|
| `TreeControlTemplate` | Tree 默认控制模板 |
| `TreeCellStyle` | 树形单元格默认样式 |
| `TreeHeaderStyle` | 表头单元格默认样式 |
| `TreeViewItemContainerStyle` | 树节点容器样式 |

---

*文档版本: 1.0 | 组件版本: Av.Tree*
