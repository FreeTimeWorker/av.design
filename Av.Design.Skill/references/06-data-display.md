# 数据展示：列系统、DataGrid、Tree、AvCard

> 何时看这份：要写表格 / 树 / 卡片列表；或要搞清"列怎么声明、勾选怎么拿结果、排序谁来排、列宽怎么算"时。
> 涉及组件：`Column`、`BaseColumn`、`SelectionColumn`、`ColumnHeaderExtend`、`SortDirection`、`SortCommandParameter`（Av.Columns）；`DataGrid`（**无 Av 前缀**）；`Tree`、`TreeNode`（**无 Av 前缀**）；`AvCard`。

统一命名空间（全部只需这一个）：

```xml
xmlns:av="https://av.design/ui"
```

## 一、怎么选（选型）

| 需求 | 用哪个 | 一句话 |
|---|---|---|
| 二维数据列表（多列、可排序、可勾选、可能要编辑） | `<av:DataGrid>` | 列由 `Columns` 声明，行数据是**扁平集合**；表格的一切能力（排序/多选/编辑/复制）都挂在它身上 |
| 层级数据（父子多级、组织树、分类树、勾选级联） | `<av:Tree>` | 数据仍是**扁平集合 + `Id`/`ParentId`**（不是嵌套对象），组件自己建树；列系统与 DataGrid 相同 |
| 卡片 / 统计块 / 列表容器 | `<av:AvCard>` | 一个带 Header / Extra / Content / Footer 四区的容器，不是数据控件 |
| 下拉里嵌表格（选人、选物料） | `<av:AvSelectTable>` | 见 04 分册（选择器族） |
| 只想要一个勾选列 | `<av:SelectionColumn>` | DataGrid 与 Tree 的多选列；多选开启时**不写也会自动补一列** |

选型口径（实用版）：**要一列一列对齐、要横向比对 → DataGrid；数据天然有父子关系、要看层级 → Tree。** 二者不是"简单表 / 复杂表"的关系，Tree 的列能力比 DataGrid 少（详见第四节末尾的差异表）。

## 二、列系统（`Column` / `SelectionColumn` / `ColumnHeaderExtend`）

**要点**：列的定义由 `Av.Columns` 命名空间提供，**`DataGrid` 与 `Tree` 共用同一套列系统**（两者的 `Columns` 都是 `ObservableCollection<BaseColumn>`）。列的 `Binding` 是"行对象上的属性名"，组件用反射取值并渲染；列的模板、对齐、宽度、排序命令全部挂在列对象上，**不是**每个控件各一套。

### 2.1 `BaseColumn`（所有列的基类）

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Header` | `string` | `null` | 列头文本。为空时表头显示 `列1`、`列2`…（按索引生成） |
| `Binding` | `string` | — | **只在 `Column` 上**（见 2.2） |
| `Width` | `GridLength?` | `1*` | 列宽。默认等分剩余宽度 |
| `MinWidth` | `double?` | `null` | 拖动列宽的**下限限制**（实际下限还受"可编辑 80 / 否 60"和表头文字宽度约束，源码如此） |
| `ActualWidth` | `double?` | `null` | 拖动后的实际宽度，**优先级高于 `Width`** |
| `HorizontalAlignment` | `HorizontalAlignment` | `Left` | 单元格内容水平对齐（模板列也会被宿主应用到模板根控件） |
| `VerticalAlignment` | `VerticalAlignment` | `Center` | 单元格内容垂直对齐 |
| `IsReadOnly` | `bool` | `false` | 该列只读：编辑行里这一格仍用 `ReadOnlyTemplate` 呈现 |
| `ReadOnlyTemplate` | `IDataTemplate` | `null` | 非编辑态单元格模板。为 `null` 时走宿主默认渲染（只读文本） |
| `EditTemplate` | `IDataTemplate` | `null` | 编辑态单元格模板。为 `null` 时宿主默认给一个 `AvTextBox` 双向绑定 `Binding` |
| `IsSortable` | `bool` | `false` | 是否显示排序箭头（**只加 UI，不排序数据**） |
| `SortDirection` | `SortDirection?` | `null` | 当前排序方向，**仅决定箭头是否高亮** |
| `SortCommand` | `ICommand` | `null` | 点排序箭头时执行；参数是 `SortCommandParameter` |
| `Extends` | `ObservableCollection<ColumnHeaderExtend>` | 空 | 表头扩展内容集合（列头 8 个槽位）。标了 `[Content]`，所以在 XAML 里可直接作为该列的子元素写 |
| `DisplayIndex` | `int` | `-1` | 列显示索引；`-1` = 按 `Columns` 集合顺序 |
| `CanUserReorder` | `bool` | `true`（`SelectionColumn` 覆盖为 `false`） | 该列是否允许拖拽重排（真正生效还要控件级 `CanUserReorderColumns=True`） |

`BaseColumn` 的意义：它是 `Columns` 的元素类型，且允许你自定义列类型（重写 `GetReadOnlyTemplate()` / `GetEditTemplate()` 按数据动态给模板、重写 `CanUserReorder`）。**但注意**：排序箭头与表头扩展区在源码里只对 `Column` 生效（`if (col is Column …)`），自定义 `BaseColumn` 子类拿不到这两项能力。

### 2.2 `Column`（数据列）

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Binding` | `string` | `null` | 行对象上的绑定路径（文档示例含 `Detail.City`；**默认渲染实际只支持单层属性名，见坑**） |

### 2.3 `SelectionColumn`（复选框选择列）

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `BindingPath` | `string` | `"IsSelected"` | **行对象上**表示选中状态的 bool 属性名（仅 DataGrid 走这条链路，见坑） |
| `HorizontalAlignment` | `HorizontalAlignment` | `Center` | 固定默认居中 |
| `CanUserReorder` | `bool` | `false`（重写） | 选择列不参与拖拽重排 |

用法：**多选场景建议直接写一列**，位置由你决定（通常第一列、`Width="40"`）：

```xml
<av:DataGrid.Columns>
  <av:SelectionColumn Width="40" />
  <av:Column Header="订单号" Binding="OrderNo" Width="160" />
</av:DataGrid.Columns>
```

- 两个控件都会**自动补列**：`IsMultiple=True` 而你没写 `SelectionColumn` 时，组件会在首位插入一列（宽度取 `SelectionColumnWidth`）。
- 差异：**`DataGrid` 会反向托管**——`IsMultiple=False` 时把你写的 `SelectionColumn` 从 `Columns` 移除并暂存（保留你设的 `Width`/`BindingPath`），重新 `IsMultiple=True` 时恢复原位；**`Tree` 只补不删**（且只在模板应用阶段补一次，见 Tree 的坑）。
- 行内复选框固定 20×20 居中；列宽优先用 `Column.Width`，没写（或写成 `*`/`Auto`）时回退到控件的 `SelectionColumnWidth`（DataGrid 默认 40，Tree 默认 32）。

### 2.4 `ColumnHeaderExtend` + `ColumnHeaderExtendPosition`（表头扩展区）

在列头指定槽位里放任意控件（筛选入口、更多菜单、自定义排序图标…）：

| 成员 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Content` | `Control` | `null` | 放置的内容控件（标了 `[Content]`，XAML 里直接当子元素写） |
| `Position` | `ColumnHeaderExtendPosition` | `Right` | 槽位（默认右侧） |

`ColumnHeaderExtendPosition` 8 个值：`Left`(0) / `Right`(1) / `Top`(2) / `Bottom`(3) / `LeftTop`(4) / `RightTop`(5) / `LeftBottom`(6) / `RightBottom`(7)。

```xml
<av:Column Header="状态" Binding="StatusText" Width="*">
  <av:ColumnHeaderExtend Position="Right">
    <av:AvButton Content="⚙" Size="XS" Variant="Text" />
  </av:ColumnHeaderExtend>
</av:Column>
```

### 2.5 排序：`SortCommand` / `SortCommandParameter` / `SortDirection`

**这是组件里最容易误解的一处**：组件**不排序数据源**，它只提供箭头 UI 并把"用户点了哪个方向"告诉你。

| 类型 | 成员 | 说明 |
|---|---|---|
| `SortDirection`（枚举） | `Ascending`(0) / `Descending`(1) | 排序方向 |
| `SortCommandParameter`（类） | `Column` : `BaseColumn`；`Direction` : `SortDirection` | 点排序箭头时作为 `CommandParameter` 传入 |

协作方式（源码为据）：列头在 `IsSortable=True` 时渲染**一对上下箭头按钮**，上箭头用 `Direction=Ascending`、下箭头用 `Direction=Descending` 去执行同一个 `SortCommand`；`SortDirection` 只用来给对应箭头打高亮（`↑` 高亮 = 该列 `SortDirection=Ascending`）。所以：

1. 自己在 `SortCommand` 里排序（`ItemsSource` 是 `ObservableCollection` 时可就地重排或替换集合）；
2. 把 `SortCommandParameter.Column.SortDirection` 设成 `Direction` 表示"当前选中方向"；
3. `DataGrid` 侧改完 `SortDirection` 要调一次 `RefreshHeader()` 才会重画表头（表头不会因 `SortDirection` 变化自动重画）；`Tree` 没有等价的公开刷新方法。

VM 侧的排序命令（`Orders` / `OrderGrid` 见第三节的完整示例）：

```csharp
using Av.Columns;                       // Column / BaseColumn / SortCommandParameter / SortDirection

[RelayCommand]
private void Sort(SortCommandParameter? p)
{
    if (p is null) return;

    var binding = (p.Column as Column)?.Binding;
    if (string.IsNullOrEmpty(binding)) return;

    // 1) 真正排序（示例：按属性名反射取值 + 升降序）
    var sorted = p.Direction == SortDirection.Ascending
        ? Orders.OrderBy(o => GetValue(o, binding)).ToList()
        : Orders.OrderByDescending(o => GetValue(o, binding)).ToList();
    Orders.Clear();
    foreach (var o in sorted) Orders.Add(o);

    // 2) 单列排序：清掉其它列高亮，把本次方向挂到被点列上
    foreach (var col in OrderGrid.Columns) col.SortDirection = null;
    p.Column.SortDirection = p.Direction;

    // 3) 让箭头高亮立即生效（OrderGrid 是 XAML 里 x:Name 的 DataGrid 引用）
    OrderGrid.RefreshHeader();
}

private static object? GetValue(object row, string property)
    => row.GetType().GetProperty(property)?.GetValue(row);
```

### 坑（列系统）

- **`Binding` 的默认渲染只支持单层属性名**。默认只读/只读编辑控件都是 `item.GetType().GetProperty(Binding)`，属性名**大小写敏感**、也不认 `a.b` 路径；写成 `Detail.City` 会渲染成空白。要用嵌套路径，就给该列写 `ReadOnlyTemplate`（里面用 `{Binding Detail.City}`）。文档示例里的 `Detail.City` 属于"绑定路径"，配套模板才成立。
- **列没有"隐藏"和"冻结"这两个能力**。`BaseColumn` 上没有 `IsVisible`，也没有任何冻结列属性：要隐藏列只能从 `Columns` 集合里增删（`DataGrid` 会自动重渲染），或者模板返回空；横向滚动时表头随表体一起滚（表头是用负 margin 跟偏移同步的），当前不支持固定首列。
- **表头扩展区的内容尺寸被宿主写死 24×24**（`Content.Width/Height = 24`，并按槽位设对齐与 4px margin）。所以扩展区适合放 24px 以内的图标按钮/徽标；放带文字的按钮会被压窄裁切。
- **列宽拖动会写回 `Width` 与 `ActualWidth`**（像素）。之后该列不再是 `*`/`Auto` 语义；`MinWidth` 只是拖动下限。
- **`Width="Auto"` 是"表头重渲染时按内容实测一次"**：源码会遍历表头文字与全部行的该列文本算出像素宽度，写回 `ActualWidth`/`Width`（并置为像素）。也就是说 Auto 不是持续自适应——数据变化后要重新自适应得再次把 `Width` 设回 `Auto` 并触发表头重渲染（源码如此，实测未做）。
- **全部列都用默认 `1*` 时不会出现横向滚动条**（所有列总是等分控件宽度）。要横向滚动，给列写像素宽度或 `Auto`；要"不挤压"就配 `MinWidth`。

## 三、`DataGrid`

**要点**：`DataGrid` 是**自绘**的表格（表头 + 表体两个 `Grid`，行/列高亮直接写在单元格 Border 上），不是 Avalonia 内置 `DataGrid` 的包装。行数据必须是扁平集合；列必须声明（不声明就只剩空白）；编辑粒度是"**行**"：点击某格后 `CurrentEditingRow` 那一行的**所有可编辑列**都换成编辑控件，只有被点的那一格拿焦点。

### 关键属性

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `ItemsSource` | `IEnumerable` | `null` | 行数据集合。集合实现了 `INotifyCollectionChanged` 时增删会自动重渲染；元素实现了 `INotifyPropertyChanged` 时属性变化会定向刷新该行 |
| `Columns` | `ObservableCollection<BaseColumn>` | 空 | 列集合（增删自动重渲染） |
| `IsMultiple` | `bool` | `false` | 多选。开启时自动保证有 `SelectionColumn`；关闭时把该列移除暂存 |
| `SelectedItems` | `ObservableCollection<object>` | `null` | 选中行集合（单选 1 条、多选多条）；元素是 `ItemsSource` 的原始数据对象 |
| `SelectionColumnWidth` | `GridLength` | `40` 像素 | 多选列宽（列自身没写宽度时生效） |
| `ItemCheckStatusChangedCommand` | `ICommand` | `null` | 勾选变化命令；**参数 = 行数据对象**（不含布尔） |
| `AllItemCheckStatusChangedCommand` | `ICommand` | `null` | 全选/取消全选命令；**参数 = `bool`** |
| `RowClickCommand` | `ICommand` | `null` | 行点击命令；参数是匿名对象（`RowData` + `Column`，见坑） |
| `LastClickedRowIndex` / `CurrentClickedRowIndex` | `int` | `-1` | 上一次 / 当前点击的行索引（源码为 `private set`，只读） |
| `Editable` | `bool` | **`true`** | 是否可编辑。`true` 时点击单元格进入**编辑行**（整行换编辑控件）；`false` 时点击只选中/只读复制 |
| `CurrentEditingRow` | `int` | `-1` | 当前编辑行索引（无论单选多选，同时只会有一行） |
| `IsTextSelectable` | `bool` | **`true`** | 只读单元格文本可拖选 + Ctrl+C。开启时默认只读格用 `SelectableTextBlock`；**模板列里的纯文本 `TextBlock` 也会被升级**为可选中（带 `Inline` 的富文本跳过，其它控件不碰） |
| `CornerRadius` | `CornerRadius` | 属性注册默认 `new CornerRadius(4)`；主题样式给 `Av.Corner.MD` | 控件圆角（边框由主题设 `BorderThickness=1` + 主题画刷） |
| `HeaderRowHeight` / `BodyRowHeight` | `GridLength` | `40` / `36` 像素 | 表头 / 表体行高。运行时改值实时生效（改行定义，不重建行） |
| `HeaderFontSize` / `HeaderFontFamily` / `HeaderFontWeight` / `HeaderFontStyle` | `double?` / `FontFamily?` / `FontWeight?` / `FontStyle?` | `null`（回退控件字体，字重回退 `SemiBold`） | 表头文字样式（`null` = 未显式设置，按回退链取生效值） |
| `HeaderForeground` / `HeaderBackground` / `HeaderBorderBrush` | `IBrush?` | `null` | `HeaderBackground` 是"设了就覆盖主题"；其余 null 时走回退/主题 |
| `HeaderHorizontalAlignment` / `HeaderVerticalAlignment` | `HorizontalAlignment` / `VerticalAlignment` | `Center` / `Center` | 表头单元格对齐 |
| `BodyFontSize` / `BodyFontFamily` / `BodyFontWeight` / `BodyFontStyle` / `BodyForeground` / `BodyBackground` | `double?` / `FontFamily?` / `FontWeight?` / `FontStyle?` / `IBrush?` / `IBrush?` | `null` | 表体区文字/底色（`BodyFontFamily` 与 `BodyFontSize` 变化会连带重算表头列宽） |
| `CellBorderBrush` | `IBrush?` | `null` | 单元格边框（null 时回退控件 `BorderBrush`，再回退主题） |
| `SelectedRowBackground` | `IBrush?` | 属性默认 `null`；**主题样式给了 `Av.Brush.DataGrid.Row.Selected`** | 当前点击/编辑行的底色（判据见坑） |
| `SortIconBrush` / `ActiveSortIconBrush` / `SortIconSize` | `IBrush?` / `IBrush?` / `double` | 属性默认 `null` / `null` / `12`；主题给了对应令牌 | 排序箭头颜色与大小（`ActiveSortIconBrush` 为 null 时回退 `HeaderForeground`） |
| `CanUserReorderColumns` | `bool` | `false` | 控件级"允许拖拽重排列"开关（列级 `CanUserReorder` 还要为 true；最后一列不参与） |

> **本表"类型"列的读法**：字面量 `double?` / `FontFamily?` / `FontWeight?` / `FontStyle?` 是**依赖属性（DP）的类型**——`null` 表示"未显式设置"，此时按回退链取生效值。但对应的 **CLR 包装属性是非空的** `double` / `FontFamily` / `FontWeight` / `FontStyle`，getter 返回的是**回退后的生效值**（例如读 `HeaderFontSize` 永远拿不到 `null`，读到的是显式值或控件 `FontSize` 或 `14`；`HeaderFontWeight` 最终回退 `SemiBold`），所以从 C# 读这些属性判断"用户有没有设过"是判断不出来的（要判断请读 `GetValue(XxxProperty)`）。画刷类（`HeaderForeground`/`HeaderBackground`/`HeaderBorderBrush`/`BodyForeground`/`BodyBackground`/`CellBorderBrush`/`SelectedRowBackground`/`SortIconBrush`/`ActiveSortIconBrush`）的 DP 与 CLR 包装**都是可空 `IBrush?`**。`Tree` 的同名属性与此完全一致。

### 事件

| 事件 | 参数类型 | 说明 |
|---|---|---|
| `ItemCheckStatusChanged` | `ItemCheckStatusChangedEventArgs`（`RowData` : `object`；`IsChecked` : `bool`） | 单行勾选变化。触发时机：点多选列勾选框、**单选模式下点任意单元格选中行（只以 `true` 触发）**。程序化批量刷新（全选/脏行同步）期间被抑制；触发时 `SelectedItems` 与数据项的 `IsSelected` 已同步完 |
| `AllItemCheckStatusChanged` | `AllItemCheckStatusChangedEventArgs`（`IsChecked` : `bool`） | 表头全选勾选框切换，或调用了 `SetAllChecked(bool)`。只表达"这次全选/取消全选"，不带行数据 |
| `ScrollChanged` | `Av.DataGrid.DataGrid.DataGridScrollChangedEventArgs`（`OffsetY` / `ViewportHeight` / `ExtentHeight`） | 滚动中继（绝对量，供无限滚动/触底加载）。触底判断：`OffsetY + ViewportHeight >= ExtentHeight`；布局未完成时 `ViewportHeight` 可能是 0 |

### 方法

| 方法 | 说明 |
|---|---|
| `SetAllChecked(bool isChecked)` | 批量设置全部数据项勾选态。单次遍历完成 `SelectedItems` 镜像 + 数据写回 + 行勾选刷新 + 表头同步，只触发一次 `AllItemCheckStatusChanged`。**工具栏"全选"按钮请走它**，不要逐行改数据 |
| `RefreshHeader()` | 重画表头。列 `Header` 在运行时被改过（例如 `DataContext` 就绪后才补表头）、或改了 `SortDirection` 想刷新箭头高亮时调用 |

### 伪类 / 可用选择器

文档没有给 `DataGrid` 的伪类清单；主题样式里实际存在的是（源码为据）：

| 选择器 | 作用 |
|---|---|
| `DataGrid:pointerover` | 控件边框 → `Av.Brush.DataGrid.Border.Hover` |
| `DataGrid:focus` | 控件边框 → `Av.Brush.DataGrid.Border.Focus` |
| `DataGrid:disabled` | 背景/边框/前景 + 表头/表体禁用色 |
| `DataGrid[Editable=False]` | 只读态表体底色（主题预留，当前仅设 `BodyBackground`） |
| `DataGrid[IsMultiple=True]` | 主题预留（空规则） |
| `Button.SortButton`（含 `:pointerover` / `:pressed`） | 排序箭头按钮外观（源码在创建按钮时赋了该类，能稳定命中） |
| `Border.ColumnResizeHandle` | 列宽拖动手柄（宽 6、`SizeWestEast` 光标；源码赋值，能稳定命中） |

**没有**行级/单元格级伪类：行底色是渲染时直接写 Border 背景的（见坑）。

### 示例：声明式列 + 绑定集合的完整表格页

XAML：

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:av="https://av.design/ui"
             xmlns:vm="clr-namespace:MyApp.Views.OrderList"
             x:Class="MyApp.Views.OrderList.OrderListView"
             x:DataType="vm:OrderListViewModel">

  <Grid RowDefinitions="Auto,*" Margin="16" RowSpacing="12">

    <!-- 工具栏：全选/取消全选走 SetAllChecked，不要逐行改数据 -->
    <StackPanel Orientation="Horizontal" Spacing="8">
      <av:AvButton Content="全选"     Size="SM" Command="{Binding SelectAllCommand}" />
      <av:AvButton Content="取消全选" Size="SM" Variant="Secondary" Command="{Binding UnselectAllCommand}" />
      <TextBlock VerticalAlignment="Center" Text="{Binding SelectionInfo}" />
    </StackPanel>

    <av:DataGrid x:Name="OrderGrid"
                 Grid.Row="1"
                 ItemsSource="{Binding Orders}"
                 SelectedItems="{Binding SelectedOrders}"
                 IsMultiple="True"
                 Editable="False"
                 IsTextSelectable="True"
                 CanUserReorderColumns="True"
                 SelectedRowBackground="#E6F7FF"
                 HeaderRowHeight="40"
                 BodyRowHeight="36"
                 SelectionColumnWidth="40"
                 RowClickCommand="{Binding RowClickCommand}"
                 ItemCheckStatusChangedCommand="{Binding RowCheckChangedCommand}"
                 AllItemCheckStatusChangedCommand="{Binding AllCheckChangedCommand}"
                 ScrollChanged="OnGridScrollChanged"
                 MinHeight="260">
      <av:DataGrid.Columns>
        <av:SelectionColumn Width="40" />

        <av:Column Header="订单号" Binding="OrderNo" Width="160"
                   IsSortable="True" SortCommand="{Binding SortCommand}" />

        <av:Column Header="客户" Binding="Customer" Width="140"
                   IsSortable="True" SortCommand="{Binding SortCommand}" />

        <av:Column Header="金额" Binding="Amount" Width="120"
                   HorizontalAlignment="Right" MinWidth="90">
          <av:Column.ReadOnlyTemplate>
            <DataTemplate x:DataType="vm:OrderRow">
              <TextBlock Text="{Binding Amount, StringFormat='¥ {0:N2}'}"
                         HorizontalAlignment="Right" VerticalAlignment="Center" />
            </DataTemplate>
          </av:Column.ReadOnlyTemplate>
        </av:Column>

        <!-- 编辑列：ReadOnlyTemplate 管展示、EditTemplate 管编辑；IsReadOnly=True 则永远只读 -->
        <av:Column Header="备注" Binding="Remark" Width="*">
          <av:Column.ReadOnlyTemplate>
            <DataTemplate x:DataType="vm:OrderRow">
              <TextBlock Text="{Binding Remark}" VerticalAlignment="Center" />
            </DataTemplate>
          </av:Column.ReadOnlyTemplate>
          <av:Column.EditTemplate>
            <DataTemplate x:DataType="vm:OrderRow">
              <av:AvTextBox Text="{Binding Remark, Mode=TwoWay}"
                            HorizontalAlignment="Stretch" VerticalAlignment="Stretch" />
            </DataTemplate>
          </av:Column.EditTemplate>
        </av:Column>

        <av:Column Header="状态" Binding="StatusText" Width="120">
          <av:ColumnHeaderExtend Position="Right">
            <av:AvButton Content="⚙" Size="XS" Variant="Text" />
          </av:ColumnHeaderExtend>
        </av:Column>
      </av:DataGrid.Columns>
    </av:DataGrid>
  </Grid>
</UserControl>
```

View 代码（滚动触底 + 排序刷新箭头；VM 侧需要拿到 DataGrid 引用才能调 `SetAllChecked`/`RefreshHeader`）：

```csharp
using Av.Columns;

public partial class OrderListView : UserControl
{
    public OrderListView()
    {
        InitializeComponent();
        // 把表格引用交给 VM，或在 code-behind 里直接用 OrderGrid.SetAllChecked(...)
        if (DataContext is OrderListViewModel vm) vm.OrderGrid = OrderGrid;
    }

    private void OnGridScrollChanged(object? sender, Av.DataGrid.DataGrid.DataGridScrollChangedEventArgs e)
    {
        if (e.ExtentHeight <= 0) return;                     // 内容还没撑出视口，不判底
        if (e.OffsetY + e.ViewportHeight >= e.ExtentHeight - 40)
            (DataContext as OrderListViewModel)?.LoadMore(); // VM 侧自己实现"追加下一页"
    }
}
```

ViewModel（用 CommunityToolkit.Mvvm 写法；换你项目的 MVVM 框架等价实现即可）：

```csharp
public partial class OrderListViewModel : ObservableObject
{
    public ObservableCollection<OrderRow> Orders { get; } = new();

    // 选中集合必须预置非 null 实例：组件会往这个实例里增删以保住你的绑定
    [ObservableProperty] private ObservableCollection<object> _selectedOrders = new();

    [ObservableProperty] private string _selectionInfo = "未选中";

    // 全选 / 取消全选：需要控件引用才能调 SetAllChecked（View 侧 x:Name="OrderGrid"，在构造函数里赋进来）
    public ICommand SelectAllCommand   => new RelayCommand(() => OrderGrid?.SetAllChecked(true));
    public ICommand UnselectAllCommand => new RelayCommand(() => OrderGrid?.SetAllChecked(false));

    // 由 View 侧赋值（或在 code-behind 里直接调 OrderGrid.SetAllChecked(...)）
    public Av.DataGrid.DataGrid? OrderGrid { get; set; }

    [RelayCommand] private void RowClick(object? p) { /* p 是匿名对象，见坑 */ }

    // 勾选变化：参数是行数据对象；状态从数据对象的 IsSelected 读
    [RelayCommand] private void RowCheckChanged(object? row) => UpdateSelectionInfo();

    // 全选变化：参数是 bool
    [RelayCommand] private void AllCheckChanged(object? isChecked) => UpdateSelectionInfo();

    private void UpdateSelectionInfo()
        => SelectionInfo = $"已选中 {Orders.Count(o => o.IsSelected)} / {Orders.Count}";
}

public partial class OrderRow : ObservableObject
{
    public string OrderNo { get; set; } = "";
    public string Customer { get; set; } = "";
    public decimal Amount { get; set; }
    public string Remark { get; set; } = "";
    public string StatusText { get; set; } = "";

    // 多选的数据真相：必须是一个可读写的 public bool 属性，名字与 SelectionColumn.BindingPath 对应
    [ObservableProperty] private bool _isSelected;
}
```

> 绑定对象说明：`ItemsSource` 绑 `ObservableCollection<OrderRow>`（增删自动重渲染）；`SelectedItems` 绑一个**已存在的** `ObservableCollection<object>`（`ObservableCollection<object>` 而非 `ObservableCollection<OrderRow>`）；勾选真相在 `OrderRow.IsSelected`（可用 `SelectionColumn.BindingPath="Checked"` 改成别的名字）；四个命令分别是 `SortCommand`（列上，参数 `SortCommandParameter`）、`RowClickCommand`（匿名对象参数）、`ItemCheckStatusChangedCommand`（行数据）、`AllItemCheckStatusChangedCommand`（`bool`）。

### 无限滚动 / 分页加载

用 `ScrollChanged` 中继做触底加载（`AvSelectTable` 内部就是这么接的）：

```csharp
private bool _loading;

private void OnGridScrollChanged(object? sender, Av.DataGrid.DataGrid.DataGridScrollChangedEventArgs e)
{
    if (_loading || !_hasMore) return;
    if (e.ExtentHeight <= 0) return;                     // 未撑出视口前不判底
    if (e.OffsetY + e.ViewportHeight < e.ExtentHeight - 40) return;

    _loading = true;
    _ = LoadNextPageAsync();                             // 追加到 ObservableCollection 尾部即可
}
```

分页（每页替换整批数据）用 `<av:AvPagination>` + 重新赋 `ItemsSource` 的集合内容；两者都行，但**不要**同时用"滚动追加 + 分页替换"，行号会错乱。

### 空数据

`DataGrid` **没有**内置空状态占位（源码中未见空态渲染分支）：`ItemsSource` 为空时只剩表头与空白表体。自己叠一个（在 VM 上算一个 `IsEmpty` 即可）：

```xml
<Grid Grid.Row="1">
  <av:DataGrid x:Name="OrderGrid" IsVisible="{Binding !IsEmpty}" ... />
  <av:AvEmpty IsVisible="{Binding IsEmpty}" Description="暂无订单数据" VerticalAlignment="Center" />
</Grid>
```

### 坑（DataGrid）

- **行底色高亮的判据是"当前点击/编辑行"，不是 `SelectedItems`**：渲染时底色写在 `row == CurrentEditingRow` 的那些行上（`SelectedRowBackground` 为 `null` 时兜底 `LightBlue`）。主题默认已提供 `SelectedRowBackground` 令牌，所以点击行默认就有底色；**你显式把它设成 `null` 才会完全不高亮**。（虚拟化路径下还额外要求 `Editable=true`。）反过来说：多选场景里"勾了但没点过"的行不会有底色，勾选态只体现在勾选框上——要整行底色跟随勾选，得自己在 `ItemCheckStatusChanged` 里改数据 + 用模板列渲染，或接受"只有当前行高亮"。
- **勾选真相在数据对象的 bool 属性上**（默认名 `IsSelected`，可用 `SelectionColumn.BindingPath` 改）。`SelectedItems` 只是镜像，且组件尽量**保留你的集合实例**只做增删；但如果你把它绑成 `null`，组件会自己 `new` 一个，你的绑定会失联。**VM 侧务必预置非 null 实例。** 预选若干行：绑定前把对应数据对象的 `IsSelected` 置 `true` 即可（组件按数据重建镜像与勾选框）。
- **`ItemCheckStatusChangedCommand` 只拿到行数据对象，不带 `IsChecked`**。需要布尔状态就订阅 `ItemCheckStatusChanged` 事件（`e.IsChecked`），或读数据对象被同步过后的 `IsSelected`（命令执行前已完成回写）。
- **`RowClickCommand` 的参数是匿名对象**：组件 `Execute(new { RowData, Column })`，VM 里没有对应命名类型可强转，只能反射/`dynamic` 取值。示例：

  ```csharp
  [RelayCommand]
  private void RowClick(object? p)
  {
      if (p is null) return;
      var t = p.GetType();
      var row = t.GetProperty("RowData")?.GetValue(p);      // 原始行数据对象
      var col = t.GetProperty("Column")?.GetValue(p);       // BaseColumn（Header 在上面）
  }
  ```

  另外 `CanExecute` 是用 `null` 调用的，别在 `CanExecute` 里依赖参数。
- **单选模式下换行选中，只会为新行触发一次 `IsChecked=true`**，被取消的旧行**不会**触发 `false`。要做"已选行集合"请以 `SelectedItems` 为准。
- **只读复制**：`IsTextSelectable=true`（默认）时，默认只读格用 `SelectableTextBlock`（可拖选 + Ctrl+C）；模板列里的纯文本 `TextBlock` 也会被自动升级（富文本、其它控件不动）。**升级只发生在"点下去也不会变编辑框"的格子上**（`Editable=False` 或列 `IsReadOnly=True`）。反过来，如果你在模板列里放的是 `TextBlock` 之外的控件（如 `AvTag`），它不会获得复制能力。关掉 `IsTextSelectable` 则一律退回普通 `TextBlock`。
- **编辑模板里的控件高度**（单元格填充契约，DataGrid 专属；Tree 没有这一段，见第四节坑）：宿主会把编辑模板的**根控件**设为 `Stretch` + 1px margin，并显式解除 `AvTextBox` / `AvNumberInput` 的固定高度，让外壳随 `BodyRowHeight` 撑满。所以：编辑模板的根**别用 `StackPanel`**（高度不会传递，控件会按自身高度居中，视觉上"没撑满"）；直接放控件，或用 `Grid`/`Border` 作根，并在控件上写 `HorizontalAlignment="Stretch" VerticalAlignment="Stretch"`。
- **`Width="Auto"` 的列会遍历全部行测文本宽度**（表头重渲染时）。大表上大量 Auto 列会明显变慢；`BodyRowHeight` 不是像素值时会退化为全量布局。
- **行虚拟化**：数据行数 ≥ 80 且 `BodyRowHeight` 是像素值时才启用（可视窗口 + 6 行缓冲，行定义仍全量建立）。`BodyRowHeight="Auto"` 会让大表退回全量渲染，万行级以上会卡。
- **虚拟化下改 `SelectedRowBackground` 想高亮**要注意虚拟化路径要求 `Editable=true`（源码如此）。
- **表内文本复制只到单元格级**：组件不提供"整行复制/复制为 CSV"，只读格是文本选择复制。
- **`Editable` 默认是 `true`**：只想去读数据展示，记得显式 `Editable="False"`，否则点击单元格会进入编辑行（整行变编辑控件）。
- **`HeaderHorizontalAlignment` 效果有限**：表头单元格内容是一个整体居中的容器（文字 + 排序箭头一起居中），改对齐对纯文本表头观感影响不大（源码如此，实测未做）。

## 四、`Tree`

**要点**：`Tree` 与 `DataGrid` 是**同一套渲染骨架 + 同一套列系统**（表头 Grid + 表体 Grid、共享列宽、同样的排序箭头/扩展区/行虚拟化），差别在于它把扁平的 `ItemsSource` 按 `IdField`/`ParentIdField` **建成一棵 `TreeNode` 树**，在"树形单元格"里画缩进 + 展开/折叠图标，并额外具备树形选择语义（独立 / 级联 / 受限）。

### 关键属性（只列与 DataGrid 不同的部分；未列出的与 DataGrid 同名同义）

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `ItemsSource` | `IEnumerable` | `null` | **扁平**集合，元素必须有 `IdField`/`ParentIdField` 指定的属性。`ParentId` 为空 = 根节点 |
| `IdField` / `ParentIdField` | `string` | `"Id"` / `"ParentId"` | 建立父子关系用的属性名（改值会重建树结构） |
| `ExpandAll` | `bool` | `true` | 是否默认展开全部节点（改值会重排平铺集合） |
| `RenderHeader` | `bool` | `true` | 是否渲染表头。`False` = 只有树体（表头行的全选勾选框也随之消失） |
| `TreeCellBinding` | `string` | `null` | 指定哪一列的 `Binding` 承载缩进 + 展开图标（值要和列的 `Binding` 一致，忽略大小写）；为空时自动取**第一个非 `SelectionColumn`** 的列 |
| `IndentWidth` | `double` | 属性默认 `10`，**主题样式给 `20`** | 每层级缩进像素 |
| `TreeIconSize` | `double` | `16` | 展开/折叠图标大小 |
| `TreeIconSpacingLeft` / `TreeIconSpacingRight` | `double` | 属性默认 `4` / `8`；主题按令牌（`Av.Double.Tree.Icon.*`）给值 | 图标与缩进之间 / 与文字之间的间距 |
| `TreeIconBrush` / `TreeIconHoverBrush` | `IBrush` | 属性默认 `null`；主题给了 `Av.Brush.Tree.ExpandIcon(.Hover)` | 展开/折叠图标颜色 / 悬停颜色 |
| `SelectionMode` | `TreeSelectionMode` | `Independent` | 选择模式（见下表） |
| `ConstrainedSelectionType` | `ConstrainedSelectionType` | `MaxCount` | 受限模式下的约束类型 |
| `MaxSelectionCount` | `int` | `int.MaxValue` | 最大可选数量（`Constrained` + `MaxCount` 时生效） |
| `SelectableSpecificLevel` | `int` | `0` | 只允许选择的层级（`Constrained` + `SpecificLevel` 时生效，根节点为 0） |
| `IsSelectableMember` | `string` | `null` | **禁用特定节点**（数据字段形态）：数据对象上的布尔属性名（支持一层路径 `"Org.CanSelect"`）；`false` = 该节点不可选。成员缺失/非布尔值 = 不做判定 |
| `SelectablePredicate` | `Func<object, bool>` | `null` | **禁用特定节点**（规则形态）：返回 `false` = 不可选；与 `IsSelectableMember` 同时配置时 AND |
| `NodeDisabledForeground` | `IBrush` | `null`（回退 `BodyForeground`；主题给 `Av.Brush.Tree.Node.Disabled.Foreground`） | 禁用节点的行文字画刷（置灰） |
| `IsMultiple` | `bool` | `false` | 多选（勾选框列） |
| `SelectedItems` | `ObservableCollection<object>` | `null` | 选中项集合（元素是数据对象，不是 `TreeNode`） |
| `SelectionColumnWidth` | `GridLength` | `32` 像素 | 多选列宽 |
| `Editable` | `bool` | `true` | 与 DataGrid 同义（点击进入"编辑行"）。只做展示请写 `Editable="False"` |
| 其它 | — | — | `Columns`、`RowClickCommand`、`Header*`/`Body*`/`CellBorderBrush`/`SelectedRowBackground`、`ItemCheckStatusChangedCommand`、`AllItemCheckStatusChangedCommand`、`CanUserReorderColumns`、`SortIcon*` 与 DataGrid 同名同义 |

### `TreeNode`（树节点包装类）

组件把你的数据项包成 `TreeNode`，**选择状态存在包装对象上**：

| 成员 | 类型 | 说明 |
|---|---|---|
| `Data` | `object` | 原始数据对象 |
| `Id` / `ParentId` | `object` | 由 `IdField` / `ParentIdField` 反射取得 |
| `Parent` | `TreeNode` | 父节点引用（根节点为 null） |
| `Children` | `ObservableCollection<TreeNode>` | 子节点集合 |
| `Level` | `int` | 层级，根节点为 0 |
| `IsExpanded` / `IsVisible` / `IsSelected` | `bool` | 展开 / 可见（受父展开影响）/ 选中。这三个属性变化会发 `PropertyChanged`（其余属性不会） |
| `HasChildren` / `IsLeaf` / `IsRoot` | `bool` | 派生判断 |
| 方法 | — | `ToggleExpanded()`、`ExpandAll()`、`CollapseAll()`、`GetVisibleDescendants()`、`GetPath()` |

### 选择模式与约束

| `TreeSelectionMode` | 说明 |
|---|---|
| `Independent`(0) | 每个节点选择完全独立（默认） |
| `Cascading`(1) | 级联：选中父 → 全部后代选中；取消父 → 全部后代取消；当**所有**子节点都选中时父节点自动选中，**一个都没选中**时父节点自动取消；**部分子节点选中时父节点保持原状态** |
| `Constrained`(2) | 受限：按 `ConstrainedSelectionType` 过滤 |

| `ConstrainedSelectionType` | 说明 |
|---|---|
| `MaxCount`(0) | 最多可选 `MaxSelectionCount` 个（已选中的永远可以取消） |
| `LeafNodesOnly`(1) | 只能选叶子节点 |
| `SpecificLevel`(2) | 只能选 `SelectableSpecificLevel` 层的节点 |

被约束拦下的勾选会被**回滚为原值**，并且**不触发** `ItemCheckStatusChanged`；在受限模式下不可选的勾选框会直接 `IsEnabled=false`（例如已达 `MaxSelectionCount` 时其它节点就点不动了）。

#### 节点级禁用（数据级不可选：禁用非叶 / 禁用特定节点）

`LeafNodesOnly`（只能选末级）与 `SpecificLevel` 是**结构级**规则；按业务禁用**具体节点**走两个**数据级**属性：`IsSelectableMember`（数据里本就有可用性字段）与 `SelectablePredicate`（运行时规则算出来，如停用机构、无权限）。

```xml
<!-- 只能选末级：上级行置灰、点击上级只展开/折叠 -->
<av:Tree ItemsSource="{Binding OrgTree}" TreeCellBinding="Name"
         SelectionMode="Constrained" ConstrainedSelectionType="LeafNodesOnly" />

<!-- 禁用特定节点：数据字段形式 -->
<av:Tree ItemsSource="{Binding OrgTree}" TreeCellBinding="Name" IsSelectableMember="CanSelect" />

<!-- 禁用特定节点：规则形式（VM 暴露 Func<object,bool>） -->
<av:Tree ItemsSource="{Binding OrgTree}" TreeCellBinding="Name" SelectablePredicate="{Binding IsOrgSelectable}" />
```

统一语义（禁用节点不进入"选择域"）：

- 点击不改变选中（单选/多选行点击与勾选框路径都拒绝；程序化 `SelectNode`/`SelectDataItem` 也拒绝且不发事件/命令）、勾选框置灰禁用、行文字按 `NodeDisabledForeground` 置灰（展开/折叠图标不受影响）；
- 不被表头全选与级联选中；级联向上聚合时**不参与**"可选子节点是否全选"的判定；
- 但**已选中的禁用节点仍可取消选择**（避免值被锁死）；
- 点击被禁用的**非叶**节点 → 退化为展开/折叠（避免"点了没反应"），叶节点点击无副作用；该次点击**不触发** `RowClickCommand`；
- 禁用**不牵连子树**（父被禁用，子级照样可选，除非子级自己也被禁用）。

判定方法有两个，语义不同：`IsNodeSelectable(node)` = 结构与数据级可选性（不含数量约束与"已选中放行"，用于置灰/拦截/全选参与域）；`CanSelectNode(node)` = 本次选择是否执行（含"已选中放行"与 `MaxCount` 计数）。

### 事件与方法

| 事件 / 方法 | 说明 |
|---|---|
| `ItemCheckStatusChanged`（`ItemCheckStatusChangedEventArgs`：`RowData` / `IsChecked`） | 单节点勾选变化（点勾选框、单选模式点行、以及程序化 `SelectNode`/`SelectDataItem`）。级联模式下 `IsChecked` 是**用户操作的目标状态**，被联动同步的父/子节点**不会**逐个再发事件 |
| `AllItemCheckStatusChanged`（`IsChecked`） | 仅在点表头全选勾选框时触发（`Independent`/`Cascading` 全选；`Constrained` 时按约束过滤后可选的节点）；程序化改选择集合**不触发** |
| `ToggleNodeExpansion(TreeNode)` | 切换节点展开/折叠（内部会重排平铺集合 + 重渲染） |
| `SelectNode(TreeNode, bool)` / `SelectDataItem(object, bool)` | 程序化选中/取消（受 `CanSelectNode` 约束；会触发事件与命令） |
| `CanSelectNode(TreeNode)` | 该节点当前是否可选（受模式与约束影响；含"已选中放行"与 `MaxCount` 计数） |
| `IsNodeSelectable(TreeNode)` | 结构与数据级可选性（不含数量约束与"已选中放行"）——置灰/拦截/全选参与域用的是它 |
| `ClearAllSelection()` | 清空全部选择 |
| `HandleNodeSelectionChanged(TreeNode, bool)` | 走一次选择逻辑（**public 方法，列在 api 文档的方法表里**；日常用它更方便的是 `SelectNode`/`SelectDataItem`，本方法需要你自己拿到 `TreeNode`） |
| — | 注意：`Tree` **没有** `RefreshHeader()` / `SetAllChecked(bool)`（与 DataGrid 不同） |

`TreeHelper`（静态类）提供一组"一步到位"的配置方法，等价于设上面那些属性 + 样式：
`ConfigureIndependentSelection(tree, isMultiple)`、`ConfigureCascadingSelection(tree, isMultiple)`、`ConfigureMaxCountConstraint(tree, maxCount)`、`ConfigureLeafNodesOnlyConstraint(tree)`、`ConfigureSpecificLevelConstraint(tree, level)`、`ConfigureSingleSelection(tree)`、`ApplyDefaultStyle/ApplyCompactStyle/ApplySpacedStyle/ApplyLargeStyle/ApplyDarkTheme/ApplyLightTheme/ApplyCustomColorTheme/ResetToDefaultStyle`。
**建议优先在 XAML 里设属性**（可读、可绑定），`TreeHelper` 适合代码里一次性建树的场景。

### 伪类 / 可用选择器

文档没有给 `Tree` 的伪类清单。下面按**可用性分三组**：`A` 是组件真正会切换的伪类（可以稳定写进 `<Style Selector="…">`）；`B` 是代码确实赋过类、能命中的主题选择器；`C` 是主题里存在但**当前不接线**的元素样式类（源码没有给元素挂这些类，运行时永不命中）——列出 C 是为了解释"改了没效果"，**不要当成契约**。

**A. 组件伪类（生效）**

| 选择器 | 作用 |
|---|---|
| `Tree:pointerover` | 控件边框 → `Av.Brush.Tree.Border.Hover` |
| `Tree:focus-within` | 控件边框 → `Av.Brush.Tree.Border.Focus` |
| `Tree:disabled` | `Opacity=0.6` + 禁用前景 |

**B. 主题里确实挂类、且真正命中的（代码赋过 `Classes`）**

| 选择器 | 作用 |
|---|---|
| `Button.SortButton`（`:pointerover` / `:pressed`） | 排序箭头按钮（源码给排序按钮挂了该 `Classes`；悬停/按下底色来自 `Av.Brush.Tree.ColumnHeader.Hover/Pressed`） |
| `Border.ColumnResizeHandle`（`:pointerover`） | 列宽拖动手柄（源码挂了该 `Classes`；宽 6、`SizeWestEast` 光标） |

**C. 主题里存在但当前不命中（Tree 未给任何元素挂这些类——源码全文件只有 `SortButton` / `ColumnResizeHandle` 两处 `Classes` 赋值）**

| 主题里的选择器 | 现状 |
|---|---|
| `Border.TreeRowBorder`（`.Selected` / `.Editing` / `:pointerover`） | 行悬停/选中/编辑底色——**改了不会有任何视觉效果**（组件从未挂 `TreeRowBorder`/`Selected`/`Editing` 类） |
| `Path.TreeIcon`（`.Active`） | 展开/折叠图标颜色——同上（图标没挂类）；要改图标颜色请用控件的 `TreeIconBrush` / `TreeIconHoverBrush` 属性 |
| `Path.SortIcon`（`.Active`） | 排序图标颜色——同上；请用 `SortIconBrush` / `ActiveSortIconBrush` |
| `Border.ColumnHeader`（`:pointerover` / `:pressed`） | 列头底色——同上（列头没挂类） |
| `TextBox.TreeCellEditor` | 编辑态输入框——同上 |
| `StackPanel.TreeNodeIndent` | 缩进容器——同上（缩进量请用 `IndentWidth` 属性） |
| `Button.TreeToggleButton`（`:pointerover` / `:pressed`） | 展开/折叠按钮——同上 |
| `CheckBox.TreeSelectionCheckBox`（`:pointerover`） | 选择框——同上 |

**结论**：Tree 的行/图标/列头/编辑框外观当前只有一条路可走——**用控件属性**（`SelectedRowBackground`、`TreeIconBrush`/`TreeIconHoverBrush`、`HeaderBackground`/`HeaderForeground`/`HeaderBorderBrush`、`BodyBackground`/`BodyForeground`、`CellBorderBrush`、`BodyRowHeight`）或换主题令牌；`C` 类选择器要等组件补挂类之后才会生效。

### 示例：树 + 级联勾选页

XAML：

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:av="https://av.design/ui"
             xmlns:vm="clr-namespace:MyApp.Views.OrgTree"
             x:Class="MyApp.Views.OrgTree.OrgTreeView"
             x:DataType="vm:OrgTreeViewModel">

  <Grid RowDefinitions="Auto,*" Margin="16" RowSpacing="12">

    <StackPanel Orientation="Horizontal" Spacing="12">
      <TextBlock Text="选择模式：Cascading（级联）· 多选" VerticalAlignment="Center" />
      <TextBlock VerticalAlignment="Center" Text="{Binding SelectionInfo}" />
    </StackPanel>

    <av:Tree Grid.Row="1"
             ItemsSource="{Binding Nodes}"
             IdField="Id"
             ParentIdField="ParentId"
             SelectedItems="{Binding SelectedNodes}"
             SelectionMode="Cascading"
             IsMultiple="True"
             ExpandAll="True"
             Editable="False"
             TreeCellBinding="Name"
             IndentWidth="12"
             HeaderRowHeight="40"
             BodyRowHeight="36"
             SelectedRowBackground="#E6F7FF"
             ItemCheckStatusChangedCommand="{Binding NodeCheckChangedCommand}"
             ItemCheckStatusChanged="OnNodeCheckChanged"
             MinHeight="320">
      <av:Tree.Columns>
        <av:SelectionColumn Width="32" />
        <av:Column Header="名称" Binding="Name" Width="260" />
        <av:Column Header="编码" Binding="Code" Width="140" HorizontalAlignment="Center" />
        <av:Column Header="说明" Binding="Description" Width="*" />
      </av:Tree.Columns>
    </av:Tree>
  </Grid>
</UserControl>
```

View 代码（需要 `IsChecked` 时用事件，`e` 的类型来自 `Av.Tree`）：

```csharp
using Av.Tree;

public partial class OrgTreeView : UserControl
{
    public OrgTreeView() => InitializeComponent();

    private void OnNodeCheckChanged(object? sender, ItemCheckStatusChangedEventArgs e)
    {
        // e.RowData = 原始数据对象；e.IsChecked = 本次变化后的状态
        // 注意：级联模式下被联动同步的其它节点不会逐个回调这里
    }
}
```

ViewModel / 数据模型：

```csharp
public partial class OrgTreeViewModel : ObservableObject
{
    // 扁平集合：父子关系只靠 Id / ParentId，根节点的 ParentId 为 null
    public ObservableCollection<OrgNode> Nodes { get; } = new()
    {
        new OrgNode { Id = 1, ParentId = null, Name = "集团总部", Code = "HQ" },
        new OrgNode { Id = 2, ParentId = 1,    Name = "研发中心", Code = "R&D" },
        new OrgNode { Id = 3, ParentId = 2,    Name = "平台组",   Code = "PLT" },
        new OrgNode { Id = 4, ParentId = 1,    Name = "财务中心", Code = "FIN" },
    };

    // 必须预置非 null 实例（与 DataGrid 同理）
    [ObservableProperty] private ObservableCollection<object> _selectedNodes = new();

    [ObservableProperty] private string _selectionInfo = "未选中";

    [RelayCommand] private void NodeCheckChanged(object? row) => UpdateInfo();

    private void UpdateInfo()
        => SelectionInfo = $"已选中 {SelectedNodes.Count} 个节点";
}

public class OrgNode
{
    public int Id { get; set; }
    public int? ParentId { get; set; }      // 根节点为 null
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public string Description { get; set; } = "";
}
```

> 绑定对象说明：`ItemsSource` 是**扁平** `ObservableCollection<OrgNode>`（不是嵌套 Children 结构，也不要自己递归）；`IdField`/`ParentIdField` 要和模型的属性名对上；`SelectedItems` 绑 `ObservableCollection<object>`（预置实例）；`TreeCellBinding` 要和承载树形的那一列的 `Binding` 字符串一致。程序化预选节点用 `Tree.SelectDataItem(node, true)`（不要指望改模型的某个属性就能预选，见坑）。

### 与 `DataGrid` 的差异（什么时候该用树）

| 维度 | `DataGrid` | `Tree` |
|---|---|---|
| 数据形态 | 扁平集合 | 扁平集合 + `Id`/`ParentId`，组件建树 |
| 行数/显示行 | 与 `ItemsSource` 一一对应 | 平铺后的**可见**节点（受 `ExpandAll` / 展开态影响） |
| 选择 | 单选（点行，只发 `true`）/ 多选（勾选框） | `Independent` / `Cascading` / `Constrained` 三种模式 + 三种约束 |
| 勾选结果 | 真相在数据对象的 bool 属性（`BindingPath`），`SelectedItems` 是镜像 | 真相在 `TreeNode.IsSelected`，**不回写数据对象**；`SelectedItems` 由可见节点推导 |
| 三态 / 半选 | 无（表头全选只有选中/未选中） | 无（部分子节点选中时父节点保持原状态，没有半选态） |
| 编辑 | `Editable=True` 时点击进编辑行，**默认编辑器是 `AvTextBox`**（双向绑定 `Binding`；自定义 `EditTemplate` 里的 `AvTextBox`/`AvNumberInput` 会被宿主解除固定高度以撑满行高） | 编辑语义/双向绑定一致（同样按行进入编辑态、列 `IsReadOnly` 仍走只读模板），但**默认编辑器是 Avalonia 原生 `TextBox`**（`Av.Tree` 未引用 `Av.TextBox`），且没有"解除固定高度"那一段（见坑） |
| 文本复制 | 默认只读格 + 纯文本模板列可拖选/复制 | 无此能力（内部用普通 `TextBlock`） |
| 全选入口 | 表头勾选框 + `SetAllChecked(bool)` | 仅表头勾选框（无 `SetAllChecked`） |
| 表头刷新 | `RefreshHeader()` | 无公开方法 |
| 排序 | 同左（都不排序数据源） | 同左 |
| 行虚拟化 | ≥ 80 行且行高为像素 | 同左（阈值 80、缓冲 6 行），另：展开/折叠会重建窗口 |

判断口径：**要层级语义/勾选级联/父子联动 → Tree；只是"一列里显示有缩进的文本" 或需要行内复制、需要 `SetAllChecked` 批量操作 → DataGrid。**

### 坑（Tree）

- **`Tree` 不回写数据对象的 `IsSelected`**（源码为据，实测未做）。勾选状态在 `TreeNode` 上，数据对象保持你自己的原样。要结果就读 `Tree.SelectedItems`、或订阅 `ItemCheckStatusChanged`，或自己处理命令参数。注意 `Gallery/Views/TreeDemo/TreeDemoViewModel.cs` 里那种 `Nodes.Where(n => n.IsSelected)` 统计写法**不可靠**，别照抄（Gallery 是作者工作台，不代表组件行为）。
- **`SelectedItems` 由"当前可见（已展开）节点"推导**：折叠子树里的选中项不会出现在 `SelectedItems` 里。级联选中一个折叠的父节点后，若需要完整的选中集合，请自行遍历数据/用事件累积（源码如此，实测未做）。
- **没有半选（三态）**。级联模式下"部分子节点选中"时父节点保持原状态、视觉上也看不出"部分选中"。如果业务必须表达半选，得自己在数据上加标记并走模板列渲染。
- **禁用节点（`IsSelectableMember` / `SelectablePredicate`）的两条口径**：① 点击禁用行**不触发** `RowClickCommand`（禁用行点击是"无选择语义"的动作，非叶退化为展开/折叠）；② 程序化选中一个禁用节点同样被拒（`SelectNode`/`SelectDataItem` 静默不做并回滚勾选框），所以"预置一个已停用节点的选中态"要另想办法（除非该节点已处于选中态——已选中的禁用节点放行取消）。
- **`ItemsSource` 集合增删不会自动刷新树**：`Tree` 不订阅 `INotifyCollectionChanged`（只订阅 `ItemsSource` 属性变化）。增删节点后请重新赋一个新的集合实例（或重设 `IdField`/`ParentIdField` 触发重建）。
- **运行时切 `IsMultiple` 不会自动重渲染**：多选列只在 `OnApplyTemplate` 阶段按当时的 `IsMultiple` 补上，源码里没有该属性的变更处理。**建议在 XAML 里静态设定 `IsMultiple`。**
- **`Editable` 默认 `true`**：只展示的树要写 `Editable="False"`，否则点击节点会进"编辑行"（整行换编辑控件，观感很怪）。
- **`TreeCellBinding` 写错就静默没有树形结构**：它必须能匹配到某个 `Column` 的 `Binding`（忽略大小写）；匹配不到时返回 -1，缩进/展开图标直接不出现。别把 `TreeCellBinding` 写成显示文本而不是绑定名。
- **只读文本不可复制**：`Tree` 没有 `IsTextSelectable`，模板列里的 `TextBlock` 也不会被升级。要在树里复制文本，得自己在模板里放 `SelectableTextBlock`。
- **展开/折叠会重建可视窗口**：大树的"展开全部"是一次性的重活（平铺集合重排 + 重渲染），千级以上节点慎用 `ExpandAll="True"`。
- **自定义编辑模板的"撑满行高"在 Tree 上没有保障**：`DataGrid` 会对编辑模板里的 `AvTextBox`/`AvNumberInput` 显式解除固定高度，`Tree` 只做 `Stretch` + 1px margin（源码如此），所以固定高度的 Av 表单控件在树里会保持自身高度、不随 `BodyRowHeight` 撑满。要在树里撑满，自己给控件设 `Height="NaN"`/`VerticalAlignment="Stretch"`，或干脆固定行高。
- 其余与 DataGrid 相同的坑（`RowClickCommand` 匿名参数、行高亮判据是"当前点击/编辑行"而非勾选集合、编辑模板根控件别用 `StackPanel`、全用 `1*` 无横向滚动、表头扩展区尺寸被写死 24×24）同样适用。`Tree.RowClickCommand` 的参数比 DataGrid 多一个字段：`new { RowData, Column, TreeNode }`。

## 五、`AvCard`

**要点**：`AvCard` 是 `ContentControl`，四个插槽各放东西：`Header`（头部，可折叠/可聚焦）、`Extra`（右上角操作区，**不属于折叠点击区**）、`Content`（主体，折叠只作用于它）、`Footer`（底部，上分隔线之下）。它**不是数据控件**：列表卡片请配 `ItemsControl`/`WrapPanel` 自己排版。

### 关键属性

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Header` | `object` | `null` | 头部内容。字符串/控件/数据对象都行；非空影响 `:has-header`、`:has-chrome` |
| `HeaderTemplate` | `IDataTemplate` | `null` | `Header` 是数据对象时用它呈现 |
| `Extra` | `object` | `null` | 右上角操作区（编辑/更多按钮组）。**点它不会折叠卡片**；非空影响 `:has-extra`、`:has-chrome` |
| `ExtraTemplate` | `IDataTemplate` | `null` | 操作区模板 |
| `Footer` | `object` | `null` | 底部内容（常驻，折叠时仍可见）；非空影响 `:has-footer` |
| `FooterTemplate` | `IDataTemplate` | `null` | 底部模板 |
| `IsCollapsible` | `bool` | `false` | 头部可折叠：显示箭头、头部可点击/可聚焦（键盘 Enter/Space）。`false` 时头部不聚焦、点击无效 |
| `IsCollapsed` | `bool`（TwoWay 可绑） | `false` | 受控折叠态，**仅 `IsCollapsible=true` 时生效**；变化即触发 `Collapsed` / `Expanded` |
| `IsBordered` | `bool` | `true` | 是否 1px 描边（只影响描边，不影响背景与阴影） |
| `Hoverable` | `bool` | `false` | 悬停是否抬升阴影（`:pointerover` 切到更高层级阴影） |
| `Size` | `CardSize` | `CardSize.MD` | 尺寸档位，联动内边距 / 头部字号 / 圆角 |

| `CardSize` | 内边距 | 头部字号 | 圆角 |
|---|---|---|---|
| `XS`(0) | 8 | 12 | 4 |
| `SM`(1) | 12 | 14 | 6 |
| `MD`(2)（默认） | 16 | 16 | 8 |
| `LG`(3) | 20 | 18 | 12 |

### 事件

| 事件 | 参数 | 说明 |
|---|---|---|
| `Collapsed` | `RoutedEventArgs`（Bubble） | `IsCollapsed` 由 `false → true`（且 `IsCollapsible=true`）后触发 |
| `Expanded` | `RoutedEventArgs`（Bubble） | `IsCollapsed` 由 `true → false` 后触发 |

`AvCard` **没有** `Click` 事件，也没有 `Command`：所谓"可点击卡片"用 `Hoverable="True"` +（内容里的按钮 / 自己的 `PointerPressed`）实现，别找 `Command` 属性。

### 伪类（13 个，文档明确）

| 伪类 | 含义 |
|---|---|
| `:size-xs` / `:size-sm` / `:size-md` / `:size-lg` | 当前尺寸档位（驱动内边距 / 头部字号 / 圆角） |
| `:bordered` / `:borderless` | `IsBordered` 为真 / 为假 |
| `:hoverable` | `Hoverable=true`（配 `:pointerover` 才抬阴影） |
| `:collapsible` | `IsCollapsible=true`（显示箭头、头部点击区、最小高度） |
| `:collapsed` | `IsCollapsible && IsCollapsed`（主体 `Height=0`、内边距 0） |
| `:has-header` / `:has-extra` / `:has-footer` | 对应插槽内容非空（区域可见性由它驱动） |
| `:has-chrome` | 头部行整体可见：`Header` 非空 **或** `Extra` 非空 **或** `IsCollapsible` |
| （框架侧）`:pointerover` / `:focus-visible` | 悬停阴影、键盘焦点环 |
| （框架侧）`:disabled` | 标准禁用态 |

主题已经用这些伪类把档位、区域可见性、焦点环都驱动好了，**通常不需要自己写样式**。要覆写时按 `/template/` + 公开的部件常量类 `CardParts`（`Root` / `Header` / `CollapseIcon` / `HeaderPresenter` / `Extra` / `FocusRing` / `Content` / `ContentPresenter` / `Footer` / `FooterPresenter` / `HeaderClickArea`）定位。

### 示例：列表卡片（`ItemsControl` + `AvCard`）

```xml
<StackPanel Spacing="12" Margin="16">

  <!-- 单张：Header + Extra + Content + Footer 四区 -->
  <av:AvCard Header="订单详情" IsCollapsible="True" Hoverable="True" Size="MD">
    <av:AvCard.Extra>
      <StackPanel Orientation="Horizontal" Spacing="8">
        <av:AvButton Content="编辑" Size="SM" Variant="Text" />
      </StackPanel>
    </av:AvCard.Extra>
    <TextBlock Text="主体内容：点击「编辑」不会折叠卡片，点左侧头部才会折叠。" TextWrapping="Wrap" />
    <av:AvCard.Footer>
      <TextBlock Text="创建于 2026-09-17" FontSize="12" />
    </av:AvCard.Footer>
  </av:AvCard>

  <!-- 列表：卡片栅格（ItemsControl + 卡片模板） -->
  <ItemsControl ItemsSource="{Binding Orders}">
    <ItemsControl.ItemsPanel>
      <ItemsPanelTemplate>
        <WrapPanel Orientation="Horizontal" />
      </ItemsPanelTemplate>
    </ItemsControl.ItemsPanel>
    <ItemsControl.ItemTemplate>
      <DataTemplate x:DataType="vm:OrderCard">
        <av:AvCard Width="284" Margin="0,0,12,12"
                   Header="{Binding OrderNo}"
                   Hoverable="True">
          <StackPanel Spacing="6">
            <TextBlock Text="{Binding Customer}" />
            <TextBlock Text="{Binding Amount, StringFormat='¥ {0:N2}'}" FontSize="20" FontWeight="Bold" />
          </StackPanel>
          <av:AvCard.Footer>
            <TextBlock Text="{Binding Status}" FontSize="12" />
          </av:AvCard.Footer>
        </av:AvCard>
      </DataTemplate>
    </ItemsControl.ItemTemplate>
  </ItemsControl>
</StackPanel>
```

> 绑定对象说明：`ItemsSource` 绑任意集合（`ObservableCollection<OrderCard>` 最省心）；卡片本体不消费数据，`Header`/`Footer`/`Extra` 都支持直接绑数据对象（配 `HeaderTemplate`/`FooterTemplate`/`ExtraTemplate` 用 `DataTemplate` 呈现），也可以直接塞控件（如上面的 `av:AvCard.Footer` + `StackPanel`）。受控折叠绑 `IsCollapsed="{Binding PanelCollapsed, Mode=TwoWay}"`，VM 侧一个 `bool` 属性即可双向驱动。

### 坑（AvCard）

- **`IsCollapsed` 只有 `IsCollapsible=true` 时才生效**：只设 `IsCollapsed="True"` 而没开 `IsCollapsible`，卡片不会折叠。
- **`Header` 为空、`Extra` 也为空且 `IsCollapsible=false` 时整个头部行不显示**（`:has-chrome` 为假）——这不是样式没生效。
- **`Extra` 与头部点击区是分开的命中区域**：`Extra` 里的按钮点击不会冒泡成折叠。
- **卡片没有点击命令**：需要"整卡可点"就自己在内容里放按钮，或用 `PointerPressed` 事件 + `Hoverable="True"` 给出可点的视觉暗示。
- **`Size` 只联动内边距 / 头部字号 / 圆角**，不改内容字号；正文排版字号自己写。
- **折叠动画会写/清本地值**（源码如此）：折叠方向会保留 `Height=0` 的本地值，展开方向动画结束后清除本地值交还 `:size-*` 样式。所以**不要在卡片模板外部去改主体的 `Height`/`Padding`**，会被折叠态覆盖或打架。
- 卡片列表别再套一层 `ScrollViewer` + 卡片自身 `Height`：`WrapPanel` + 固定 `Width` 表现最稳（高度交给内容）。

## 六、组合套路

| 场景 | 组合 |
|---|---|
| 列表页（搜索 + 表格 + 分页） | `AvCard` 包工具栏（`AvTextBox` + `AvButton`）→ `DataGrid`（`IsMultiple=True`）→ `AvPagination`；全选/批量删除走工具栏按钮 + `SetAllChecked(bool)` + `SelectedItems` |
| 大数据量列表 | `DataGrid` 固定像素 `BodyRowHeight`（≥80 行自动启用行虚拟化）+ `ScrollChanged` 触底追加；**别**给大量列写 `Auto` 宽度 |
| 左树右表（组织 → 成员） | 左 `Tree`（`IsMultiple=False`，`ItemCheckStatusChanged`/行点击命令驱动选择）→ 右 `DataGrid`；树的选择结果从 `SelectedItems` 或 `RowClickCommand` 的 `RowData` 取 |
| 树形权限勾选 | `Tree` + `SelectionMode="Cascading"` + `IsMultiple="True"` + `SelectedItems`；保存时以 `SelectedItems` 为准（注意折叠节点不计入，必要时用事件累积） |
| 表单里做"选一个"的只读展示 | 用 `AvCard` 或只读 `DataGrid`（`Editable="False"` + `IsTextSelectable="True"`），不要用可编辑表格当明细展示 |
| 空状态 | `av:AvEmpty` 与表格叠放，靠 VM 的 `IsEmpty` 切可见性（两个控件都没有内置空态） |

## 七、来源

- `Av.Design/documentation/api/Av.Columns.md`、`Av.DataGrid.md`、`Av.Tree.md`、`Av.Card.md`（成员、默认值、事件、枚举、Card 伪类）
- Gallery 示例（写法已按本 skill 规范改写为 `xmlns:av="https://av.design/ui"`）：`Gallery/Views/DataGridDemo/`、`Gallery/Views/TreeDemo/`、`Gallery/Views/TreeTestPage/`、`Gallery/Views/CardDemo/`
- 源码兜底核实（默认值与运行时行为，正文中标注"源码为据/源码如此"处）：`Av.Columns/*.cs`、`Av.DataGrid/DataGrid.cs`、`Av.DataGrid/DataGrid.Properties.cs`、`Av.Tree/Tree.cs`、`Av.Tree/Tree.Properties.cs`、`Av.Tree/Tree.Selection.cs`、`Av.Tree/TreeNode.cs`、`Av.Card/Controls/AvCard.cs`
- 无伪类的两个控件其选择器清单取自主题并核对了"类是否真被挂上"：`Av.DataGrid/Themes/DataGrid.States.axaml`、`DataGrid.Helpers.axaml`（两个类选择器均在 `DataGrid.cs` 赋值，命中）、`Av.Tree/Themes/Tree.States.axaml`、`Generic.axaml`（只有 `Button.SortButton` / `Border.ColumnResizeHandle` 在 `Tree.cs` 赋了类；`TreeRowBorder` 等其余类选择器未接线）
- 触底加载的真实消费范例：`Av.SelectTable/AvSelectTable.Server.cs`
