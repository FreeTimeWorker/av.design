# Av.SelectTable（表格选择下拉）· 契约文档

> **文档状态**：需求评审 / 契约（G1.1，2026-09-05）· v0.3 = G1.2② 骨架落地 · **v0.4 = G1.3 服务端查询落地** · **v0.5 = G1.4 令牌 + Demo + 路由（均 2026-09-05）**
> **关联组件**：[Av.Select](./Av.Select.md)（外壳基座）· [Av.DataGrid](./Av.DataGrid.md)（面板）· [Av.Tree](./Av.Tree.md)（SelectTree 面板）
> **执行依据**：`组件开发后续计划.md` §7（实战经验回填）对本文档全部适用

---

## 1. 概述

`AvSelectTable` 解决"从**表格形态**的大数据集中选值"场景——普通 Select 的单列文本列表不足以表达多字段（编码 + 名称 + 分类 + 状态），表格选择让用户能按列浏览、跨列搜索后点行选中。

**定位**：一个**复合选择控件**，不是通用表格。用户拿到的最终形态是一个「下拉框」：
- 外壳 = **AvSelect**（升级为下拉基座后）：触发框显示文本、多选 Tag、清除、键盘、点外关闭
- 内容 = **表格面板**（DataGrid 虚拟化版 + 面板自身语义）：多列浏览、跨列过滤、行选中

本组件不带"行内编辑/排序/拖列"等编辑性能力——**只读选择语义**是核心边界（详见 §15）。

---

## 2. 组合架构（决策记录）

> 2026-09-05 评审定案（调研证据见后），替代"继承 AvSelect"与"全新外壳"两条被否路线：
> - **否"继承 AvSelect"**：Select 的下拉装配是 `OnApplyTemplate` 内 `NameScope.Find<ItemsControl>("PART_ItemsControl")` **强类型**取件，且整体 `catch (Exception) {}` 吞异常；过滤直接换 `_itemsControl.ItemsSource`；行点击链依赖"每行 DataContext = ItemsSource 平铺成员"反查。三者对 DataGrid/Tree 的行容器机制完全不成立，模板替换会静默半途失败。
> - **否"全新外壳"**：触发框 / 多选 Tag / 过滤输入 / 清除 / 点外关闭（`IsPointerOverThisControl`/`IsPointerInPopup`）是成熟资产，复制维护两份成本高于改造。

### 2.1 结构图

```mermaid
graph TB
    subgraph Shell["AvSelect（下拉基座，G1.2 扩展点改造）"]
        T[触发框 Border PART_MainBorder<br/>单选 TextBox / 多选 Tag 区 + 过滤输入]
        P[Popup PART_Popup<br/>IsOpen 双向绑 IsDropDownOpen]
        P --> C{列表区宿主}
        C -- 默认（DropDownContent=null）--> I[ItemsControl 列表<br/>既有路径零变化]
        C -- DropDownContent 设置 --> X[外部内容面板<br/>= AvSelectTable 面板控件]
    end
    X --> D[AvDataGrid 虚拟化版<br/>Columns 列系统 + 只读选择]
    X --> S[面板内搜索/加载态/空态/信息条]
    T -. 选中动作 .-> X
    X -. "行点击 → SelectSingleItem / ToggleItemSelection" .-> Shell
```

### 2.2 数据流（谁拥有什么）

| 数据 | 属主 | 说明 |
|------|------|------|
| 选中状态机（SelectedItem/Items/Value(s)） | **Select 外壳** | 面板不做选择状态管理，只上报"用户点了哪个数据对象" |
| 数据源（ItemsSource） | **面板控件** | 外壳的 `ItemsSource` 语义仍是"列表项"，表格场景数据归面板 |
| 列定义（Columns） | **面板控件** | 透传 Av.Columns POCO 列集合 |
| 值映射（ValueMember/DisplayMember） | **Select 外壳** | 回显文本与 SelectedValue 派生沿用 Select 反射约定 |
| 过滤关键字（FilterText） | **Select 外壳** | 外壳现有输入路径（单选主 TextBox / 多选过滤框）产出，经契约转发面板 |
| 过滤执行范围（列/服务端） | **面板控件** | 面板决定"跨哪些列 / 走服务端" |

---

## 3. 职责边界契约

### 3.1 Select 外壳扩展点（G1.2 随 Select 改造落地）

新增公开属性（AvSelect 上，注册于 Select.Properties.cs）：

| 属性 | 类型 | 默认 | 语义 |
|------|------|------|------|
| `DropDownContent` | `object?` | null | 外部内容宿主。null = 既有列表路径（零变化）；非 null = Popup 列表区让位给该内容。内容通常为实现"面板契约"的控件（AvSelectTable 等） |
| `DropDownContentTemplate` | `IDataTemplate?` | null | 可选包装模板（用于给内容套面板容器/宽度） |

**让位模式规则**（实现必须遵守）：
1. `OnApplyTemplate`：`PART_ItemsControl` 装配、`UpdateItemsControlItems/UpdateItemTemplate` 在 DropDownContent 非空时跳过；内容宿主放入 Popup 内原 ScrollViewer 位置（或模板内与列表区并列的 ContentPresenter，二选一由模板实现定），不破坏 `PART_PopupBorder` 的宽度/拉伸语义。
2. `ApplyFilter`：外壳 FilterText 变化不再替换内部 ItemsSource，改为**转发**给 DropDownContent 上的"面板契约"（见 §3.2）——通过内容实现接口或附加属性绑定。
3. 行点击/选中链：列表路径的 PointerPressed 反查逻辑在让位模式不触发；选中动作由面板主动调用外壳公共 API（`SelectSingleItem` / `ToggleItemSelection`）。外壳的 `SyncItemContainerState` 等容器同步在无容器时自然跳过（需判空保护）。
4. 外壳键盘/无障碍在让位模式下只保留"触发框 + 弹层开关"语义，**面板内导航由面板自己管**（§11）。
5. 兼容红线：DropDownContent=null 时 Select 全部既有行为与视觉**逐字节不变**——以 Av.Select.Tests 全绿为回归门槛。

### 3.2 面板契约（SelectTable / 未来 SelectTree 及任意面板共同实现）

用接口还是附加属性二选一（G1.2 定，倾向接口——显式、可测试）：

```csharp
/// <summary>实现此接口的面板可作为 Select.DropDownContent 挂载。</summary>
public interface IAvSelectDropDownPanel
{
    /// <summary>外壳输入过滤文本变化时调用（IsFilterEnabled 时）。</summary>
    void ApplyFilter(string? filterText);
    /// <summary>外壳即将打开面板（可做加载/定位/刷新）。</summary>
    void OnDropDownOpening();
    /// <summary>外壳关闭面板后（清理选中高亮等）。</summary>
    void OnDropDownClosed();
}
```

面板的"选了一个数据对象"通知 = **不自定义事件**，直接调用外壳公共 API（`Select.SelectSingleItem(item)` / `ToggleItemSelection(item)`），外壳负责选中集合/ValueMember 派生/回显/关闭弹层/命令。回调通过构造函数引用或附加属性注入均可（G1.2 定）。

---

## 4. 属性契约

### 4.1 外壳直接可用属性（从 AvSelect 继承使用，无需重声明）

值：`SelectedItem` / `SelectedItems` / `SelectedValue` / `SelectedValues` / `DisplayMember` / `ValueMember`
外壳：`IsDropDownOpen` / `DropDownWidth` / `MaxDropDownHeight` / `DropDownHorizontalAlignment` / `DropDownHorizontalOffset` / `DropDownVerticalOffset` / `IsClearEnabled`
多选：`IsMultiSelect` / Tag 视觉 5 键（TagBorder/Background/Foreground/Close/Close.Hover）
命令：`SelectionChangedCommand` / `SelectionChangedCommandParameter`
输入与过滤：`Placeholder` / `IsFilterEnabled` / `FilterText`（→ 面板 ApplyFilter）

### 4.2 AvSelectTable 面板控件属性（本组件主体）

| 属性 | 类型 | 默认 | 语义 |
|------|------|------|------|
| **数据** | | | |
| `ItemsSource` | `IEnumerable?` | null | 表格数据源（客户端模式全量；服务端模式=当前已加载结果集，由 loader 回填） |
| `Columns` | `IList<BaseColumn>?` | null（自动空列） | Av.Columns 列集合；只读列语义（`ReadOnlyTemplate` 优先），忽略编辑相关 |
| `AutoGenerateColumns` | `bool` | false | 为 true 时按数据项公共可读属性生成只读文本列（选择场景省事；实现按 DataGrid 是否已有同能力对齐） |
| **选择** | | | |
| `IsMultiple` | `bool` | false | 透传给 DataGrid（多选 = 勾选列出现）；但**单选/多选的最终行为由外壳 IsMultiSelect 定**——二者不一致时以外壳为准并 Warn |
| `SelectionBindingPath` | `string` | "IsSelected" | 勾选列写回数据对象的属性名（对齐 DataGrid SelectionColumn） |
| `SelectedRowVisual` | `bool` | true | 打开面板/选中变化时定位并高亮"当前值所在行"（解决 DataGrid 高亮跟 CurrentEditingRow 的脱钩，实现见 §8 注） |
| `SelectedRows`（只读） | `IReadOnlyList<object>` | 空 | 已选行快照：打开面板时按外壳当前值（单选 SelectedItem / 多选 SelectedItems）对齐，多选勾选即时同步，提交后为提交快照。元素是**原始行对象**，未显示的列（隐藏列）可读（v0.8，§18#13） |
| `SelectedRow`（只读） | `object?` | null | 单选便捷读：`SelectedRows` 恰好 1 项时返回该行，否则 null（v0.8） |
| **搜索** | | | |
| `FilterColumns` | `IList<string>?` | null | 客户端过滤参与的列绑定路径白名单；null 或空 = 所有非 Selection 列参与（未声明任何列时回退数据项公共标量属性，保证直筛可用）；**空语义 2026-09-05 定稿：与 null 同（全列），区别于早期草案"空=不过滤"——需要关过滤用外壳 IsFilterEnabled=false** |
| `FilterMode` | `SelectTableFilterMode` | Client | Client（本地跨列 Contains）/ Server（Loader 执行，见 §10） |
| `CaseSensitive` | `bool` | false | 客户端过滤大小写 |
| `DebounceMilliseconds` | `int` | 250 | 服务端模式过滤防抖 |
| **服务端（G1.3）** | | | |
| `ItemsLoader` | `Func<AvSelectTableQuery, CancellationToken, Task<AvSelectTableResult>>?` | null | 服务端查询委托（G1.3 已落地，§10） |
| `IsLoading` | `bool`（只读派生） | false | 加载中（面板显示加载态） |
| `LoadError` | `string?`（只读派生） | null | 最近一次加载错误 |
| **L2 条件筛选（G1.5）** | | | |
| `FilterFormContent` | `object?` | null | 面板**顶部插槽**内容（模板 Row0 常驻区，**使用方自建**，§18#7 定稿：面板不内置表单渲染器，**也不内置任何按钮**）。null = 不占位。筛选字段与「查询 / 确定」等按钮都放这里；按钮事件里调 `Query()` / `CommitSelection()`（v0.8 配方见 §21） |
| `Conditions` | `IReadOnlyList<AvSelectTableCondition>?` | null | L2 当前生效条件组（AND 语义）。**引用替换即触发**：Server 模式 → 取消在途/待发加载并按新条件重查页 0；Client 模式忽略（L2 由服务端求值，无本地求值器） |
| **提交（v0.8）** | | | |
| `SelectionSubmittedCommand` | `ICommand?` | null | 提交命令（参数 = `SelectTableSelectionSubmittedEventArgs`）；与 `SelectionSubmitted` 事件同源，MVVM 二选一（§18#13） |
| **视觉** | | | |
| `HeaderRowHeight` / `BodyRowHeight` | `GridLength` | 40 / 36 | 透传 DataGrid 行高（GridLength 语义；DataGrid.Base 默认样式同值，§7.3.1 教训：禁 double 直赋） |
| `EmptyText` | `string` | "无匹配数据" | 空态文本（无数据 / 过滤无结果共用；状态层文字 G1.4 已令牌化——Av.Brush.SelectTable.TextFg/ErrorText，组件实例不复用，保持轻量文本覆盖层） |
| 面板尺寸 | 见 **§4.4** | §4.4 | 显式外部尺寸约束（MaxWidth/MinWidth/MinHeight/MaxHeight + 外壳 DropDownWidth 双层防线） |

> `ShowHeader` 从骨架属性表**移除**（DataGrid 现状恒定渲染表头、无隐藏能力——面板透传无从谈起；**G1.4 评估未纳入范围**：窄面板确需隐藏表头时另立 DataGrid Task（补 ShowHeader），回归门槛 = Av.DataGrid.Tests）。

### 4.3 单选语义（本组件的关键差异，需与 DataGrid 现状桥接）

DataGrid 现状（调研事实）：单选点击行 → `SelectedItems` 清空+Add + `CurrentEditingRow=行`（进编辑态，`Editable=false` 只停模板仍写索引）+ **不写回数据 IsSelected**；行高亮只看 `CurrentEditingRow`。

**单选 = "单击行即选中"（与 Select 外壳同语义）**：面板收到 DataGrid 的行上报就写回外壳 + 收起弹层，同时经提交出口把整行数据交出去。多选则是"勾选即时生效 + 显式「确定」提交"（§18#13）：

1. **单击行** → DataGrid 把 `CurrentEditingRow` 移到该行（面板强 `Editable=false`，故表现为行高亮）+ 抛 `ItemCheckStatusChanged` → 面板先抛 `SelectionSubmitted`（携带整行对象，含隐藏列），再调 `SelectSingleItem(rowData)`（外壳写入选值 + **收起弹层** + 派生 SelectedValue/回显）。
2. **多选**：勾选即时写回外壳（Tag/`SelectedValues` 实时），提交由顶部插槽的「确定」按钮调 `CommitSelection()` 完成并收起弹层（这样"带搜索条件的下拉表格"可以边筛边选，不会被第一次勾选打断）。
3. **`CommitSelection()` 的候选行** = `DataGrid.CurrentEditingRow` 对应行（打开面板时它会被定位到外壳当前值，故"没换行直接确定" = 保持原值）；无高亮行时返回 `false` 且不收起弹层。
4. **面板不因点击行切换 DataGrid 编辑态**：面板持有 DataGrid 实例时强制 `Editable=false`；DataGrid 仍会写 `CurrentEditingRow`（该副作用自 v0.8 起被正面使用：它就是单选高亮机制，§18#2 免改策略继续成立）。
5. 高亮当前值行（`SelectedRowVisual=true`）：面板收到外壳 SelectedItem 变化 → 打开面板时把"外壳当前值所在行"设为 `CurrentEditingRow`（多选则按 `SelectionBindingPath` 反射置位数据对象的勾选态）。

### 4.4 面板显式尺寸约束（2026-09-05 用户新增需求，防界面展示失控）

**失控场景**：Select 列表路径的弹层高度由 `PART_ScrollViewer.MaxHeight=MaxDropDownHeight` 封顶；让位模式该 ScrollViewer 被换出，外部面板的高度/宽度完全由内容自持——表格列数多/列头长/行数大时，弹层可被内容撑到屏幕外（宽度），或整表展开无内滚（高度，行虚拟化失效）。尺寸约束因此是**面板自己的第一责任**，不是外壳的装饰属性。

**双层防线**：
1. **外壳层**：`Select.DropDownWidth`（Popup 边框宽，默认 NaN=随内容）；内容模式下列表 ScrollViewer 的 `MaxDropDownHeight` 封顶失效 → 高度约束完全下沉到面板层。
2. **面板层（本组件）**：直接使用 `Control` 继承的 `MinWidth/MaxWidth/MinHeight/MaxHeight`（Layoutable 家族，模板零绑定即参与测量——约束在 `CoreMeasure` 应用，面板 DesiredSize 被封顶后弹层随之收缩），外加代码层"外壳封顶联动"：

| 尺寸属性 | 默认（Base 样式） | 语义 |
|---------|-----------------|------|
| `MinWidth` | 240 | 防列数少时弹层过窄塌陷（列宽/表头不可用） |
| `MaxWidth` | 560 | **防宽度失控**：列多/列头长时弹层宽度封顶，超宽由 DataGrid 内部横向滚动承担 |
| `MinHeight` | 96 | 防无数据/空态时高度塌陷 |
| `MaxHeight` | 300 | **防高度失控**：整表高度封顶 + 行虚拟化/内滚生效前提；与外壳 `MaxDropDownHeight` 默认一致，打开面板时取 `min(外壳 MaxDropDownHeight, 本值)` 生效（外壳更小则跟随外壳） |

- 默认值经面板 **Base 样式 Setter** 提供（G1.4 已令牌化：`selecttable.toml` → `Av.Double.SelectTable.Panel.*`，DynamicResource 引用，见 §12.1；使用方以 Style Setter/本地值覆盖，两处同设见下）。
- 生效边界：外壳 DropDownWidth 是 Popup 边框宽（面板外层），面板 Max/Min 约束面板自身测量——二者取**小**自然生效（DropDownWidth < 面板 MaxWidth 时面板被外壳宽度撑不满即截断；反之面板封顶）。文档建议两处同设，避免"弹层比面板宽"的空隙视觉。

---

## 5. 枚举

| 枚举 | 值 | 说明 |
|------|------|------|
| `SelectTableFilterMode` | `Client` / `Server` | 过滤执行方。Client = 本地跨列 Contains；Server = `ItemsLoader` 执行（FilterText/分页参数随 Query 走） |
| `SelectTableLoadState`（可省） | `Idle` / `Loading` / `Loaded` / `Error` / `Empty` | 面板状态机（派生只读，模板据伪类/数据呈现） |

---

## 6. 事件与命令

| 名称 | 类型 | 触发 | 说明 |
|------|------|------|------|
| `SelectionChanged` | 复用外壳 Select 路由事件 | 外壳选中变化 | 使用方主要监听外壳事件即可 |
| `FilterTextChanged` | 面板转发（可选） | 外壳过滤文本变化 | 服务端模式下防抖后执行 Loader |
| `LoadFailed` | CLR 事件（G1.3 落地） | Loader 抛错/返回失败 | `SelectTableLoadFailedEventArgs.Message` |
| `LoadCompleted` | CLR 事件（G1.3 落地，可选） | Loader 成功 | `SelectTableLoadCompletedEventArgs`（TotalCount/IsAppend） |
| `SelectionSubmitted` | CLR 事件（v0.8 落地，§18#13） | **提交**（单选单击行 / 多选「确定」→ `CommitSelection()`） | `SelectTableSelectionSubmittedEventArgs`：`Rows`（整行对象集合，含隐藏列）/`Row`/`IsMultiSelect`/`Values`（ValueMember 派生）/`Value`/`DisplayText`。命令版 = `SelectionSubmittedCommand`（参数同名，MVVM 二选一） |
| `FilterFormSubmitted` | CLR 事件（v0.8 落地，§18#14） | 面板内按**回车**且存在筛选表单（插槽里的下拉正展开时不触发） | 无参。处理器里复用「查询」按钮逻辑（组装条件 → 赋 `Conditions` 或调 `Query()`）；**无订阅者时面板默认调 `Query()`**（按当前关键字 + 条件重查一次） |
| `RowClickCommand` / `ItemCheckStatusChangedCommand` | 透传 DataGrid | 行点击/勾选 | 面板不拦截（单选单击桥接、多选勾选桥接均在面板代码内完成，命令作为附加逃生口） |

> G1.3 事件按 DataGrid 组件惯例落地为 CLR 事件（非 RoutedEvent，XAML 代码后置订阅即可），参数类见 `SelectTable.Query.cs`；v0.8 的提交事件参数类见 `AvSelectTable.Commit.cs`。
> 决策点（原）：面板是否需要自己的 `SelectionConfirmed` 事件？—— **v0.8 定稿：需要，落地为 `SelectionSubmitted`**（§18#13，单选单击 / 多选确定都在这里出口）。

### 6.1 提交语义与出口（v0.8，§18#13）

| 场景 | 面板行为 | 出口 |
|------|---------|------|
| 单选单击行 | 写外壳 `SelectedItem`（收起弹层）+ 提交 | `SelectionSubmitted` / 命令 |
| 单选 `CommitSelection()`（表单「确定」按钮） | 提交当前高亮行（打开面板时会定位到外壳当前值，故"没换行直接确定"= 保持原值；无高亮 → 返回 `false` 不收起） | 同上 |
| 多选勾选切换 | 即时写外壳 `SelectedItems`（Tag 实时）+ 同步 `SelectedRows` | （不抛提交事件） |
| 多选 `CommitSelection()` | 提交全部已勾选行（含空集 = 清空语义）+ 收起弹层 | 同上 |
| `Query()` | Server：立即用当前关键字 + `Conditions` 重查页 0（取消在途/待发，不受防抖影响）；Client：按当前关键字重新过滤 | `LoadCompleted`/`LoadFailed` |

---

## 7. XAML 用法（目标形态）

```xml
<avs:AvSelect DropDownContent="{Binding TablePanel}"
              DisplayMember="Name"
              ValueMember="Id"
              SelectedValue="{Binding SelectedMaterialId}"
              IsFilterEnabled="True" />

<!-- 面板挂 DataContext：由 VM 提供 -->
<avs:AvSelectTable x:Name="TablePanel"
                   ItemsSource="{Binding Materials}"
                   Columns="{Binding MaterialColumns}" />
```

服务端模式（G1.3）：

```xml
<avs:AvSelectTable FilterMode="Server"
                   ItemsLoader="{Binding LoadMaterialsAsync}"
                   Columns="{Binding MaterialColumns}" />
```

```csharp
public async Task<AvSelectTableResult> LoadMaterialsAsync(AvSelectTableQuery q, CancellationToken ct)
    => await _service.Search(q.FilterText, q.PageIndex, q.PageSize, ct);
```

顶部插槽（v0.8，推荐形态，详见 §21；多选必配「确定」，单选可选）：

```xml
<avs:AvSelect DropDownContent="{Binding TablePanel}" DisplayMember="Name" ValueMember="Code">
  <avs:AvSelect.DropDownContent>
    <avs:AvSelectTable x:Name="TablePanel"
                       ItemsSource="{Binding Materials}"
                       IsMultiple="True"
                       SelectionSubmitted="OnRowsSubmitted">
      <avs:AvSelectTable.FilterFormContent>
        <!-- 顶部插槽：面板不内置按钮，查询/确定由使用方自建 -->
        <StackPanel Orientation="Horizontal" Spacing="8" Margin="8,4">
          <avs:AvButton Content="查询" Click="OnQueryClick"/>
          <avs:AvButton Content="确定" Click="OnCommitClick"/>
        </StackPanel>
      </avs:AvSelectTable.FilterFormContent>
    </avs:AvSelectTable>
  </avs:AvSelect.DropDownContent>
</avs:AvSelect>
```

---

## 8. 交互序列图

### 8.1 单选：打开 → 输入过滤 → 点行选中收起

```mermaid
sequenceDiagram
    participant U as 用户
    participant Shell as AvSelect(外壳)
    participant Panel as AvSelectTable(面板)
    participant Dg as AvDataGrid(虚拟化)

    U->>Shell: 点击触发框
    Shell->>Panel: OnDropDownOpening()
    Panel->>Dg: 定位当前值行 + 滚动可见 + 高亮
    Shell-->>U: IsDropDownOpen=true
    U->>Shell: 键入关键字
    Shell->>Panel: ApplyFilter(text)（防抖后）
    alt 客户端模式
        Panel->>Dg: 刷新 ItemsSource=本地过滤结果
    else 服务端模式
        Panel->>Panel: IsLoading=true
        Panel->>Loader: ItemsLoader(Query{FilterText,…})
        Loader-->>Panel: PageResult{Items,TotalCount}
        Panel->>Dg: 回填 ItemsSource
    end
    U->>Dg: 单击目标行
    Dg->>Dg: 移动 CurrentEditingRow（行高亮）
    Dg-->>Panel: ItemCheckStatusChanged
    Panel->>Panel: SelectionSubmitted（整行数据，含隐藏列）
    Panel->>Shell: SelectSingleItem(RowData)
    Shell->>Shell: 选中集合/ValueMember 派生/回显文本
    Shell-->>U: 收起面板（IsDropDownOpen=false）
    Shell-->>Panel: OnDropDownClosed()
```

### 8.2 多选：勾选列切换（Tag 同步）

```mermaid
sequenceDiagram
    participant U as 用户
    participant Dg as AvDataGrid(勾选列)
    participant Panel as AvSelectTable(面板)
    participant Shell as AvSelect(外壳)

    U->>Dg: 点击行勾选 CheckBox
    Dg->>Dg: 写回数据项 IsSelected + SelectedItems 镜像
    Dg-->>Panel: ItemCheckStatusChanged
    Panel->>Shell: ToggleItemSelection(RowData)（外壳自判并入/移除）
    Shell->>Shell: Tag 增删 + SelectedValues 镜像
    Panel->>Panel: SelectedRows 同步
    U->>Panel: 点顶部插槽「确定」→ CommitSelection()
    Panel->>Panel: SelectionSubmitted（全部已勾选整行）
    Panel->>Shell: IsDropDownOpen=false
```

### 8.3 外壳组件图（组合关系）

```mermaid
graph LR
    A[AvSelectTable 面板] -->|持有| B[AvDataGrid 虚拟化]
    A -->|持有| C[加载态/空态层]
    A -->|作为| D[AvSelect.DropDownContent]
    D -->|外壳| E[触发框 + Tag + 点外关闭]
```

---

## 9. 搜索与过滤

### 9.0 筛选能力分级（2026-09-05 需求补充）

| 级 | 形态 | 数据范围 | 输入面 | 落地 |
|----|------|---------|--------|------|
| L0 | 本地关键字跨列 Contains | 面板已取数据 | 外壳输入（单列 SelectTree 直筛同此） | 契约 §9 现方案（G1.2 面板实现） |
| L1 | 服务端关键字 | 服务端全量 | 外壳输入 → FilterText 下发 | §10（G1.3） |
| L2 | **可配置多字段条件筛选表单** | 服务端全量（无分页/分页两形态均**非本地已取数据**） | 面板内筛选表单区（名称/编码/分类/状态/日期区间等 AND 组） | G1.5 |

关键原则：**关键字筛选只是表格场景的小头，主流是字段级条件筛选**；L2 条件不下拉本地数据——`Query.Conditions` 随请求下发服务端，由服务端求值。L2 表单区由**使用方自建**内容注入面板 `FilterFormContent` 常驻区（**G1.5 定稿 §18#7**：面板不内置表单渲染器——表单所有权归使用方、样式/选项/校验全在其侧；面板只提供"区 + 通道"），条件组装后赋 `Conditions` 触发服务端重查，能力设计仍按"可外提为公共组件"约束。

---

### 9.1 本地关键字（L0）行为

| 场景 | 模式 | 行为 |
|------|------|------|
| 单选打开后键入 | Client | 外壳 TextBox 输入 → `ApplyFilter` → 跨列 Contains（`FilterColumns` 白名单或全部非 Selection 列；大小写按 `CaseSensitive`）；过滤结果替换面板数据源 |
| 多选 | Client | 外壳 PART_FilterTextBox 输入同上 |
| 打开面板 | — | 清空过滤恢复全量（对齐 Select 现状）；服务端模式则首屏 Loader(Page 1) |
| 服务端（L1） | Server | `FilterText` 变化 → `DebounceMilliseconds` 防抖 → Loader；面板显示加载态；结果回填；`FilterText` 也随 Query 下发（服务端过滤） |

客户端过滤对齐 Select 现状算法：大小写不敏感 `ToLowerInvariant().Contains`，只是把"单个 DisplayMember 字段"扩为"多列白名单"。**客户端过滤只匹配数据对象字符串化列的文本**（列 Binding 反射取属性 ToString），null 值项跳过不匹配。

---

## 10. 服务端查询契约 v0.2 草案（G1.3 落地）

选择器场景的推荐形态：**滚动触底自动加载下一页 + 累积追加**（与虚拟化天然协同，无分页 UI——§18#4 已定）。L1 关键字（`FilterText`）与 L2 条件组（`Conditions`）并存下发：

```csharp
/// <summary>查询操作符（L2 筛选表单常用集）。</summary>
public enum AvSelectTableFilterOperator
{
    Contains,      // 字符串包含（默认大小写不敏感）
    StartsWith,
    Equals,        // 精确等值
    NotEquals,
    GreaterThan,   // 数值/日期
    GreaterOrEqual,
    LessThan,
    LessOrEqual,
    Between,       // 区间（值=二元组，日期/数值）
    In,            // 多选枚举/集合（值=集合）
    IsNull, IsNotNull
}

/// <summary>Between 操作符的区间值（G1.5 定稿：取代 v0.2 草案"二元组"字面描述）。Lower/Upper 各自可为
/// 数值/日期/可比较类型；null 端 = 开区间（如 Lower=null 表示 ≤ Upper）。</summary>
public sealed record AvSelectTableRangeValue(object? Lower, object? Upper);

/// <summary>单条条件：字段路径 + 操作符 + 值。</summary>
public sealed class AvSelectTableCondition
{
    public required string Member { get; init; }      // 数据对象属性路径（对齐列 Binding）
    public required AvSelectTableFilterOperator Operator { get; init; }
    public object? Value { get; init; }               // In = IReadOnlyList<object> 集合；Between = AvSelectTableRangeValue
}

/// <summary>单次查询请求。</summary>
public sealed class AvSelectTableQuery
{
    public string? FilterText { get; init; }          // L1 关键字（跨列，服务端解析）
    public IReadOnlyList<AvSelectTableCondition> Conditions { get; init; } = []; // L2 条件组（AND 语义）
    public int PageIndex { get; init; }               // 0 基
    public int PageSize { get; init; } = 50;
    public string? SortMember { get; init; }          // 可选，对齐列头排序
    public bool SortAscending { get; init; }
}

/// <summary>单次查询结果。</summary>
public sealed class AvSelectTableResult
{
    public required IReadOnlyList<object> Items { get; init; }
    public int TotalCount { get; init; }              // 服务端总数（显示"共 N 条"，判断是否还有下一页）
}
```

- 面板内部维护 `_currentPage`；DataGrid 滚动接近底部（`ScrollChanged` 偏移 + 视口高度 ≥ Extent − 阈值）且 `已加载数 < TotalCount` 且非 Loading → `Loader(Query{PageIndex=_currentPage+1})` → Append 到 ItemsSource。
- 触底检测数据源（G1.3 落地）：DataGrid 内部 ScrollViewer 滚动经 **`DataGrid.ScrollChanged` 中继事件**转发绝对量（`DataGridScrollChangedEventArgs.OffsetY/ViewportHeight/ExtentHeight`——Avalonia `ScrollChangedEventArgs` 只带增量，触底判定需绝对量，由 DataGrid 现取）。
- 键盘 ↓ 触底 / ↑ 触顶不触发加载（防误翻页；骨架期面板无键盘导航，该项天然安全，面板键盘实现时保留该约束）。
- 已选值不在当前结果集（过滤后）时：`SelectedRowVisual` 只对可见项生效，不强制翻页寻找（§18#5 已定）。
- `ItemsLoader` 为 null 而 `FilterMode=Server` → 打开/过滤操作进入 Error 态并提示（G1.3 已落地）。
- **L1 关键字与 L2 条件同时生效语义（§18#10 已定稿）**：AND——`FilterText` 与 `Conditions` 同置 Query 下发，由服务端合并求值。
- **L2 条件下发通道与行为（G1.5 已落地）**：使用方自建表单经 `FilterFormContent` 注入面板常驻顶部区；条件赋 `Conditions`（引用替换）→ 取消在途/待发加载并按新条件重查页 0（显式按钮语义，面板不防抖）。面板下发前清理空条件（Member 空 / 值 null 或空白文本跳过，IsNull/IsNotNull 允许 null 值）；打开面板与关键字重查**保留**已赋条件组（表单状态归使用方，面板不清空）；滚动翻页沿用同一条件。`FilterMode=Client` 时 `Conditions` 被忽略（L2 无本地求值器——诚实边界）。

---

## 11. 键盘与焦点链

| 键 | 场景 | 行为 | 责任方 |
|----|------|------|--------|
| Alt+↓ / F4 / Enter | 触发框聚焦 | 开关面板 | 外壳（沿用 Select） |
| ↓ / ↑ | 面板聚焦 | 行级移动高亮（DataGrid 无键盘导航，面板补：维护焦点行索引 → 滚动 + 视觉高亮） | **面板** |
| Enter | 面板聚焦 | 选中当前高亮行 → SelectSingleItem → 收起 | **面板** |
| Esc | 面板聚焦 | 收起面板（外壳） | 外壳 |
| Tab | 面板聚焦 | 确认当前高亮并移出（行为对齐 Select 现状，G1.2 细化） | 外壳/面板协同 |
| 字符跳转 | 客户端过滤 | 沿用 Select 现有"键入即过滤" | 外壳 |

> 面板键盘导航是 G1.2 的新增实现点（DataGrid/Tree 无键盘语义，见调研缺口 6）。

---

## 12. 主题令牌与模板

### 12.1 令牌（`Themes/tokens/selecttable.toml`，**G1.4 已落地**）

| 组 | 键 | 值 / 推导 | 消费点 |
|----|----|----------|--------|
| 尺寸 | `Av.Double.SelectTable.Panel.MinWidth` / `.MaxWidth` / `.MinHeight` / `.MaxHeight` | 240 / 560 / 96 / 300 | §4.4 面板自持尺寸默认（Base 样式 Setter → DynamicResource） |
| 状态层文字（次要） | `Av.Brush.SelectTable.TextFg` | GenericComponentBrushRule：含 `TextFg` → Neutral 600/300 | 信息条「共 N 条」（PART_InfoText）/ 空态（PART_EmptyText）/ 加载态（PART_LoadingText） |
| 状态层文字（错误） | `Av.Brush.SelectTable.ErrorText` | 含 `Error` → Error 色阶 500/400 | 错误覆盖层（PART_ErrorText） |

**落地注（键名刻意避开 GenericComponentBrushRule 推导陷阱）**：推导优先级 = 状态色（路径含 `Info`/`Error`/`Warning`/`Success`…）→ 文本族（`Title`/`Foreground`=主文字、`TextFg`/`Label`=次要、`Description`/`Message`=弱化）→ 兜底。面板状态层语义是**次级说明文字 + 错误提示**，故统一走 `TextFg`/`ErrorText` 两个实际键；文档早期草案键 `Info.Foreground`（信息条）若照搬会被推导为 Info 强调色阶（蓝），故定稿弃用。

**复用优先落地**：面板内表格视觉全部走 DataGrid 既有令牌（`Av.Brush.DataGrid.*`/`Av.Double.DataGrid.*`）；面板纸面底复用外壳 Popup 的 Select.Dropdown 观感（面板 `Background=Transparent`，模板不画底）；加载/空态 = 轻量文本覆盖层（不复用 Empty/Loading 组件实例）。**零 Rule**：无 SelectTableRule，全部键经 GenericComponentBrushRule 命名约定自动推导（规则见 主题系统-通用组件规则.md）；ThemeKeyAuditor 启动审计随 keys.toml include 覆盖新键。

### 12.2 模板

`AvSelectTable` 模板（Generic.axaml + SelectTable.Base/Template/States.axaml）：

```
Border PART_Root（纸面底 + 圆角，Clip 面板边界）
└─ Grid Rows: Auto,*
   ├─ [可选] 搜索/信息条（服务端 TotalCount 展示）
   ├─ Grid Row1（*）
   │  ├─ AvDataGrid（虚拟化，列/行高透传）
   │  ├─ Loading 覆盖层（IsLoading 时显示）
   │  └─ Empty 覆盖层（无数据/过滤无结果）
```

视觉 headless 测试注意（§7.5.1）：必须 ThemeBuilder 注入 keys.toml 主题；DataGrid 主题挂载需先确认 G0.1 是否连带修复 Base.axaml 的 GridLength 注入缺陷（§7.3.1）——**建议 G0.1 顺手修复**，否则 SelectTable 视觉测试无法挂真实主题。

---

## 13. 无障碍

- 触发框沿用 Select 的焦点/朗读语义；面板展开后焦点移入面板首行（外壳 `FocusCalendarPanel` 式焦点链管理，G1.2 实现）。
- 勾选列 CheckBox 已有独立可聚焦控件语义（DataGrid）。
- 加载态/空态需非颜色唯一（配文本 + 图标，符合 §3.5 高对比度要求）。

---

## 14. FormItem 集成

外壳的选中值就是 FormItem 要的控件值——集成路径与 AvSelect 完全一致：
- 单选：取 `SelectedValue`（有 ValueMember）或 `SelectedItem`；FormItem 分派点按 AvSelect 现有分支处理（控件类型为 AvSelect 时已有，SelectTable 无新类型暴露）。
- 校验（Required）：null/空集合判定沿用 AvSelect。
- **SelectTable 对 FormItem 透明**（没有新的控件类型进 FormItem，除非单独裸用面板——不建议）。

**提交后拿整行数据（v0.8，§18#13）**：FormItem 只负责把它绑定的那一个字段写进模型（`BindingPath` ← 外壳 `SelectedValue`）。"选中行的显示值 / 隐藏列 → 其它表单项"需要自己接面板的提交出口：

```csharp
// 面板 SelectionSubmitted（或 SelectionSubmittedCommand）
private void OnPanelSelectionSubmitted(object? sender, SelectTableSelectionSubmittedEventArgs e)
{
    if (e.Row is MaterialOption row)
    {
        FormModel.MaterialCode = row.Code;                 // 表单值（FormItem 已自动写时可不重复）
        FormModel.MaterialDisplay = e.DisplayText;         // 显示值（DisplayFormatter 口径）
        FormModel.Spec = $"{row.Unit} / {row.Stock}";      // 隐藏列 → 其它表单项
    }
}
```

显示值本身走外壳 `Select.DisplayFormatter`（`Func<object?, string?>`，优先级 `DisplayFormatter` → `DisplayMember` → `ToString()`；返回 null/空串视为"未处理"回退），单选回显、多选 Tag、下拉项文本、提交参数的 `DisplayText` 全部同口径。

---

## 15. 边界与已知限制（诚实清单）

1. **只读选择语义**：不做编辑（DataGrid `Editable=false` 由面板强制）；无行内编辑/排序（`Column.IsSortable` 排序 UI 可留，逻辑由调用方接）；无拖列。
2. **DataGrid 副作用**：点击行仍会写 `CurrentEditingRow`（即使 Editable=false，仅停模板）。G1.2 若验证发现重渲染/视觉干扰，走 DataGrid 小改造（"选择模式：点行不切编辑行"），此改造属 G0.1 后 DataGrid 的增量，回归门槛 = Av.DataGrid.Tests。
3. **高亮脱钩**：DataGrid 单选高亮与选中集合脱钩（调研事实）——`SelectedRowVisual` 的面板桥接是实现责任，不做则"再次打开高亮当前值行"不成立（Demo 验收项）。
4. **无行虚拟化前勿大表**：G0.1 完成前，面板数据量 >500 行即卡（全量渲染）；G1.2 依赖 G0.1。
5. **Tree 面板（SelectTree）**：同外壳契约，但 Tree 多一层 Id/ParentId 平铺数据 + 级联选择语义，属性契约在 G2 文档单独评审，本文档只约束"面板契约"公共部分。
6. **DataGrid 主题挂载历史缺陷（已转正）**：Base.axaml 曾用 x:Double 动态资源直赋 GridLength 类型属性（§7.3.1）导致主题挂载崩溃；主题系统改造后已用 GridLength 兼容字面量，**2026-09-05 G1.2② 实测不再复现**（真实主题 + DataGrid 挂载下 SelectTable 骨架 14/14 全绿），`Theme_Generic_Axaml_Can_Be_Applied_Without_Exception` 保留为回归锚（注释转正）。
7. **单选保持"单击即选"**（v0.8）：点一行即写回外壳并收起弹层（与 Select 同语义），不存在"点了没选中"；需要"边筛选边多选、最后确认"的场景改用**多选**（勾选即时生效 + 自建「确定」按钮调 `CommitSelection()`）。
8. **多选"确定"的取消语义缺失**：勾选即时写回外壳（Tag 实时），所以点「确定」= 提交 + 收起，没有"取消回滚到打开时状态"的入口（用户未要求；要回滚需使用方自留快照）。Esc/点外关闭弹层时，已勾选内容保持（不回滚）。
9. **面板无内置按钮**：顶部插槽 `FilterFormContent` 只提供容器，查询/确定/重置按钮与文案全归使用方（§18#13 用户裁定）。
10. **DataGrid 侧两处已修（2026-09-19）**：① 命中元素解析取到勾选框模板 Border（默认行列 0）→"勾任意行都连带切换首行"；② 命中勾选框时按下路径与 CheckBox 自身各切换一次 →"勾选框点不动"。回归锚：`Av.DataGrid.Tests/DataGridRowHitResolutionTests`、`Av.SelectTable.Tests/MultiSelectCheckboxCrossRowTests`。
11. **只读单元格文字不再铺不透明底（2026-09-19 修）**：原先文本控件背景 = `BodyBackground` 会把选中行高亮整块盖住（"文字带白底"）。底色一律由单元格 Border 承载；自定义 `ReadOnlyTemplate` 时同样别给内容铺不透明底。
12. **回车提交筛选的作用范围**：只在**面板内部**（顶部插槽 + 表格区）按键才触发 `FilterFormSubmitted`；外壳那个关键字输入框里的回车不转发（关键字本身就是防抖自动查）。插槽里的下拉正展开时回车归下拉（选中该项），面板不抢。
13. **面板内操作不关弹层是外壳级的修复**：`Av.Select` 的失焦/指针关闭判定已按"含嵌套弹层"的可视归属判定（§18#14）。若使用方用的是旧包（≤0.3.0），在插槽里放下拉仍会出现"选一下筛选下拉，整个面板被关"。

---

## 16. 测试矩阵（G1.2 起补 Av.SelectTable.Tests）

| 组 | 用例（至少） |
|----|------|
| 外壳扩展点（Av.Select.Tests 增补） | DropDownContent=null 默认路径回归全绿；设置 DropDownContent 后列表装配/过滤/点击链让位；FilterText 转发面板；`DisplayFormatter` 优先级与回退（`SelectDisplayFormatterTests`，6 例） |
| 面板基础 | 属性默认值；Columns 渲染列数与表头文本；无数据空态；ShowHeader=false |
| 单选 | 单击行 → 写外壳 SelectedItem/Value 派生 + 收起 + 抛 `SelectionSubmitted`（整行/值/显示文本）；`CommitSelection()` 的同模式出口（无高亮行返回 false）（`SelectTableCommitTests`） |
| 多选 | 勾选列切换 → Tag 增删；SelectedItems/SelectedValues 镜像；数据 IsSelected 写回；`CommitSelection()` 提交全部已勾选 + 收起；空集提交 = 清空语义；真实鼠标点击不跨行连带（`MultiSelectCheckboxCrossRowTests`） |
| 过滤 | 跨列 Contains（FilterColumns 白名单/全列/null 过滤项跳过）；大小写开关；打开面板清空过滤 |
| 服务端（G1.3） | Loader 调用参数（FilterText/Page/PageSize）；防抖；滚动触底下一页 Append；TotalCount 上限停载；Loader 异常 → Error 态；`Query()` 主动重查（沿用当前关键字 + 条件）与缺 Loader 错误态 |
| DataGrid 命中解析（v0.8 修） | 点勾选框只切换该行（不连带首行）；点勾选列空白处仍切换；只读文本背景不盖行高亮（`DataGridRowHitResolutionTests`，3 例） |
| 顶部插槽交互（v0.8 §18#14） | 插槽里的下拉**展开/选中**都不关弹层（含"焦点移到面板外仍正常关闭"对照分支，防假绿）；聚焦插槽控件不关弹层；回车抛 `FilterFormSubmitted`；回车无订阅者时退化 `Query()`；插槽下拉展开时回车不提交；插槽右对齐的「确定」贴面板右缘（`SelectTableTopSlotTests`，6 例） |
| 键盘 | ↑↓ 移动高亮 / Enter 选中收起 / Esc 关闭（**表格键盘导航仍为规划项，v1 未实现**——DataGrid 无键盘语义）。**注**：有筛选表单时 Enter 已定义为"提交筛选"（§18#14），与"Enter 选中收起"的规划语义不冲突（后者属表格导航） |
| 虚拟化协作（依赖 G0.1） | 5000 行数据点行选中正确（可视窗口回收不破坏行数据映射） |

---

## 17. Demo 规划（G1.4）

> **G1.4 已实现（2026-09-05）**：`Gallery/Views/SelectTableDemo/`（SelectTableDemoView + ViewModel 双文件 + 行数据模型），7 区与下表一一对应；路由 `SelectTableDemo`（侧边栏「数据与表单」分类，Select 之后）；Design.csproj ProjectReference + App.axaml StyleInclude 接入。

1. 基础单选（对象数据源 + 显示/值成员 + 触发框回显 + **`DisplayFormatter` 自定义显示文本**：名称（编码·分类）；单击行即选中）
2. 多选（勾选列 + Tag 展示 + 计数 + **顶部插槽「确定」→ `CommitSelection()`**，按钮贴弹层右上角）
3. 客户端跨列过滤（FilterColumns 演示：名称列过滤 vs 多列）
4. 当前值行高亮 + 大表滚动（10000 行虚拟化演示）
5. 服务端模式模拟（假 Loader + 防抖 + 加载态 + 共 N 条信息条）+ **L2 条件筛选（G1.5：面板常驻自建表单 = 分类等值 + 库存区间 +「查询/重置」贴弹层右上角，v0.8 起「查询」= 条件变化则赋 `Conditions`、未变则调 `Query()` 主动重查；**回车 = 提交同一套筛选**（`FilterFormSubmitted` 复用查询路径）；`DisplayFormatter` = 「名称｜编码｜库存 N」；区 5 面板补「库存」列使筛选结果可见）**
6. 与 FormItem 集成（必选校验 + **提交后接住整行数据：显示值 → 「显示值」项、隐藏列（Unit/Stock）→ 「单位/库存」项，见 §14**；外壳 `DisplayFormatter` = 「名称（编码）」）
7. 主题切换 / Size 跟随（外壳尺寸）

---

## 18. 待决问题与决策点（评审用）

| # | 问题 | 候选 | 倾向 |
|---|------|------|------|
| 1 | 面板契约载体 | 接口 `IAvSelectDropDownPanel` vs 附加属性 | 接口（显式、可单测）——**已定 2026-09-05**：随 G1.2 扩展点落地于 Av.Select（ApplyFilter/OnDropDownOpening/OnDropDownClosed 三方法） |
| 2 | DataGrid 是否需要"选择模式"小改造（点行不写 CurrentEditingRow） | 需要（G1.2 验证后）/ 不需要（面板强 Editable=false 即可） | **已定 2026-09-05：先免改**（面板强 Editable=false + RowClickCommand 桥接；单选行高亮直接用 CurrentEditingRow——DataGrid 单选模式唯一现成高亮机制，免造轮子）；"点非勾选列把当前行移到点击行"列为 G1.2② 验证清单监控项，视觉噪音不可接受再补小改造 |
| 3 | 面板是否要"双击行确认"事件 | 要（追加 Confirmed 路由事件）/ 不要（单击即选，符合 Select 惯例） | 不要——**2026-09-05 按倾向定稿**（选择器单击即选，双击是编辑语义）；**2026-09-19 v0.8 一度改为延迟提交（双击确认），同日按用户反馈回退**：单选恢复单击即选，多选走「确定」按钮（§18#13） |
| 4 | 服务端模式滚动加载 vs UI 分页 | 滚动加载累积（推荐）/ 页脚分页 | **已定 2026-09-05：滚动加载**（虚拟化协同，无分页 UI；§10 契约 v0.2 已并入） |
| 5 | 过滤后已选值不可见时 | 不翻页寻找（推荐）/ 自动翻页定位 | 不翻页寻找——**2026-09-05 按倾向定稿**（Tag/回显仍保留已选值，面板只展示当前结果集，不做自动定位） |
| 6 | AutoGenerateColumns 是否需要 | 需要（省事）/ 不需要（列明确声明） | **已定 2026-09-05：需要**（反射公共可读属性生成只读文本列，骨架实现） |
| 7 | L2 筛选表单归属 | 面板内嵌区（先内嵌，成熟后外提）/ 独立公共组件 `AvFilterForm`（页内查询区与下拉面板共用）/ 使用方自建注入 | **G1.5 定稿 2026-09-05：使用方自建**——用户裁定（偏离原"先内嵌"倾向）：面板**不内置表单渲染器**，只提供常驻表单区（`FilterFormContent` 注入，模板 Row0，有内容才占位）+ 条件下发通道（`Conditions` 引用替换即重查页0）；表单所有权（字段控件/样式/选项/校验/按钮）全归使用方，契合下拉表格"每处表单形态不同"的现实；能力设计仍按"可外提为公共组件"约束，未来成熟可收敛为公共 AvFilterForm |
| 8 | 拼音检索数据准备接口（SelectTree G2） | 组件内存派生（按显示列全拼/简拼，不改数据对象）/ 数据源侧预置字段 | 组件内存派生 + 允许提供方注入（§18#9 载体定后细化为 `拼音检索服务`，G2.1 吸收） |
| 9 | 拼音设施载体 | 自研（词典子集）/ 引 TinyPinyin（参考项目已有先例，需确认内网镜像可用） | **已定 2026-09-05：TinyPinyin**（azure.cn 镜像实测可取 v1.1.0；API 采样：GetPinyinInitials→首拼 / GetPinyin→全拼单字，见 Av.SelectTree.md §3.1） |
| 10 | L1 关键字与 L2 条件同时生效语义 | AND（FilterText 并入条件组）/ 互斥（二选一） | **G1.5 定稿 2026-09-05：AND**——`FilterText` 与 `Conditions` 同置 Query 下发，服务端合并求值（§10 已并行为说明） |
| 11 | 面板显式尺寸约束载体与默认 | 纯外壳 DropDownWidth 管宽 / **面板自持（Layoutable 家族 + 外壳联动）** | **已定 2026-09-05（骨架随 G1.2② 落地）**：面板层用继承的 `MinWidth=240/MaxWidth=560/MinHeight=96/MaxHeight=300`（Base 样式默认，模板零绑定即可参与测量）防失控；打开时取 `min(外壳 MaxDropDownHeight, 面板 MaxHeight)` 生效；**令牌化 G1.4 已落地**（selecttable.toml → Av.Double.SelectTable.Panel.*，见 §12.1）；详见 §4.4 |
| 12 | 多选下行点击（非勾选列）语义——SelectTable 骨架 | 同 SelectTree 的"同勾选 toggle" / **仅勾选列切换（DataGrid 现状透传）** | **骨架定稿 2026-09-05**：表格多选 v0.1 仅勾选列切换（DataGrid 行为透传，行点击只移动当前行高亮）；与 SelectTree §18#3"行点击同勾选"不同源——表格场景勾选列是主入口。骨架落地后由 G1.2② 验证清单复核，噪音明显再补"行点击同勾选"（需 DataGrid 行级刷新能力，评估小改造） |
| 13 | 下拉表格"选了就关" / 有搜索条件时无法用 / 提交后要能接住整行数据（2026-09-19 用户反馈） | ① 单选保持单击即选 + 多选自建「确定」② 全面延迟提交（单选双击提交） | **2026-09-19 用户裁定（两轮）**：**单选 = 单击行即选中**（与 Select 同语义，不做延迟提交）；**多选 = 勾选即时写回 + 顶部插槽自建「确定」按钮调 `CommitSelection()` 提交并收起**（边筛边选不被首次勾选打断）。两模式都经 `SelectionSubmitted` / `SelectionSubmittedCommand` 交出**整行对象**（含隐藏列）+ ValueMember 值 + 显示文本，承载 FormItem 场景"回填表单值/显示值/其它表单项"（§14）。另新增 `Query()` 主动查询入口；**按钮绝不内置**（面板只提供顶部插槽 `FilterFormContent`，外部自建，配友好说明，见 §21）；同轮修掉三处 DataGrid 缺陷（勾选框命中解析误判首行、勾选框按下+释放双重切换、只读文本背景盖住行高亮） |
| 14 | 有查询的弹层里，查询相关操作把弹层关掉了 / 回车不能提交筛选 / 「确定」位置不定（2026-09-19 用户反馈第二轮） | ① 让使用方自己规避（别在插槽里放心跳关闭的控件）② **框架修根因 + 补齐查询交互约定** | **2026-09-19 用户裁定：②**——① 根因在 `Av.Select`（不是面板）：`IsFocusInDropDownContent` 只沿可视父链走到本弹层的 `Popup.Child`，而**插槽里的下拉（ComboBox/嵌套 Select）选完一项时焦点进了它自己的嵌套弹层（另一个 TopLevel）**，父链走不到 → 被判"外部失焦"→ 整个面板被关；改为按可视归属递归判定（含嵌套弹层），指针判定同口径（`Select.Helpers.IsInDropDownContent`）。② **回车 = 提交顶部插槽的筛选表单**：新增 `FilterFormSubmitted`（无订阅者时退化为 `Query()`），面板用**隧道路由**接 KeyDown（插槽里的下拉会在自己的 KeyDown 里吃掉回车、冒泡收不到），插槽里下拉展开时不触发（那时回车是"选中该项"）。③ **查询类按钮贴弹层右上角**：插槽根用 `Grid ColumnDefinitions="*,Auto"`，右列放「查询/重置」（多选再加「确定」）——面板**仍不内置按钮**，这是布局规范（§21.1）。④ 选择逻辑不变：单选单击行选中并收起，多选点「确定」收起 |

---

## 19. 版本历史

| 版本 | 日期 | 内容 |
|------|------|------|
| v0.1 | 2026-09-05 | 契约初稿（G1.1）：组合架构决策记录、外壳扩展点让位模式、面板属性/枚举/事件、交互序列图、过滤与服务端草案、边界清单、测试/Demo 规划 |
| v0.2 | 2026-09-05 | 评审定案：§18 #1–#6 定稿（接口载体/免改/#3 按倾向/#4 滚动加载/#5 按倾向/#6 自动列）；筛选能力分级 L0/L1/L2（§9.0）+ 服务端查询契约升级（§10：FilterText + Conditions 条件组）；新增 #7–#10 决策点（#9 TinyPinyin 同日实测定案）；G1.5（筛选表单）、G2 SelectTree 检索需求速记入计划文档；G2.1 `Av.SelectTree.md` v0.1 产出 |
| v0.3 | 2026-09-05 | **G1.2② 骨架落地**：新增 §4.4 显式尺寸约束（用户需求：防展示失控；Layoutable 家族 + 外壳 DropDownWidth/MaxDropDownHeight 联动，面板自持默认 240/560/96/300）；§18 #11/#12 定稿；`ShowHeader` 移除说明；FilterColumns 空语义定稿（空=全列）；Select.Host 回调注入（§18#1 落地的宿主通道）；§15#6 DataGrid 主题挂载缺陷转正记录 |
| v0.4 | 2026-09-05 | **G1.3 服务端查询落地**：§10 v0.2 契约模型实现（`AvSelectTableQuery/Result/Condition/FilterOperator` 于 `SelectTable.Query.cs`）；FilterMode=Server 全链路——打开首屏页0 / 关键字防抖（DebounceMilliseconds，线程池定时器回投 UI）/ 滚动触底累积追加（消费 **DataGrid.ScrollChanged 中继**带绝对量，TotalCount 上限停载）/ Loader 异常与缺失 → LoadError 错误态 + LoadFailed/LoadCompleted CLR 事件；模板升级：加载/错误覆盖层 + 顶部"共 N 条"信息条（PART_PanelHeader 区，G1.5 筛选表单复用） |
| v0.5 | 2026-09-05 | **G1.4 令牌 + Demo + 路由**：`selecttable.toml` 落地——§4.4 尺寸字面量与状态层视觉收编为 `Av.Double.SelectTable.Panel.*`（4）+ `Av.Brush.SelectTable.TextFg`/`ErrorText`（2），Base/Template 改 DynamicResource 引用，零 Rule（GenericComponentBrushRule 推导；键名避开 Info/Foreground 推导陷阱，见 §12.1 落地注）；Design 工程接入（csproj/App.axaml）+ SelectTableDemo 7 区（§17）+ 路由与侧边栏；回归 Av.SelectTable 21/21、Av.Select 50/50、Av.DataGrid 91/91、Av.Theme 89/89 全绿，Design.sln 0 错误 |
| v0.6 | 2026-09-05 | **G1.5 L2 条件筛选落地**：§18 #7/#10 定稿（使用方自建表单 / L1+L2 AND）；§10 契约补 `AvSelectTableRangeValue`（Between 区间值定型，替代"二元组"字面）；面板新增 `FilterFormContent`（常驻表单区，模板 Row0，有内容才占位）+ `Conditions`（引用替换 → Server 重查页 0；Client 忽略）；管线 LoadPageAsync 下发 `Conditions = EffectiveConditions()`（空条件清理：空 Member / 值 null 或空白文本跳过，IsNull/IsNotNull 例外）；打开/关键字重查/滚动翻页均保留条件组；Demo 区 5 升级自建筛选表单（分类等值 + 库存区间 + 应用/重置，VM Loader 模拟服务端 AND 求值）；Av.SelectTable.Tests **29/29**（新增 L2 条件 7 用例），Design 0 错误 0 警告 |
| v0.7 | 2026-09-06 | **G1 收尾作结**：§18#12 复核定稿 = 保持"多选仅勾选列切换"现状（与 SelectTree 行点击同勾选**有意不同源**，表格勾选列为主入口，DataGrid 行为透传）；§16 键盘矩阵（↑↓/Enter/Esc）与滚动定位标注为**规划项、v1 未实现**（DataGrid 无键盘语义，与 SelectTree §11 同源能力缺口）；SelectTableDemo 区 6 FormItem 横向布局问题维持暂缓（demo 布局问题，非组件缺陷）；§20 作结条目同步 |
| v0.8 | 2026-09-19 | **提交出口 + 顶部插槽配方 + DataGrid 三处缺陷修复（用户五条反馈）**：① Select 新增 `DisplayFormatter`（显示文本自定义，优先级 formatter > DisplayMember > ToString；列表项转换器同步支持第三值）② §18#13 定稿——**单选保持"单击行即选中"**（不做延迟提交，与 Select 同语义，单击即写回外壳 + 收起 + 走提交出口）；**多选勾选即时写回 + 顶部插槽「确定」按钮调 `CommitSelection()` 提交收起**（边筛边选不被首次勾选打断）；新增 `SelectionSubmitted` 事件 / `SelectionSubmittedCommand`（参数含**整行对象**/ValueMember 值/显示文本）、`SelectedRows`/`SelectedRow`、`Query()`（主动查询入口）；**按钮不内置**（面板只提供 `FilterFormContent` 顶部插槽，外部自建）③ FormItem 场景提交回填示例（§14）与顶部插槽「查询/确定」配方（§21）④ 修 DataGrid 三处缺陷：勾选框命中解析误判（勾任意行连带切首行）、勾选框按下+释放双重切换（点不动）、只读文本背景盖住选中行高亮（用户问题①）；三处均先以真实鼠标管线用例**复现失败**再修复⑤ Demo：区 1 加 `DisplayFormatter`、区 2 加顶部插槽「确定」、区 5「应用条件」改「查询」（条件变则赋值、未变则 `Query()`）、区 6 加"显示值/隐藏列 → 其它表单项"演示⑥ **同日第二轮反馈（§18#14）**：修 `Av.Select` 关闭判定根因（插槽里的下拉选完一项，焦点进了嵌套弹层被判外部失焦 → 整个面板被关；改为含嵌套弹层的可视归属判定，指针判定同口径）+ 新增回车提交筛选表单 `FilterFormSubmitted`（隧道接键、无订阅者退化 `Query()`）+ 查询类按钮贴弹层右上角（Demo 用 `Grid(*,Auto)` 落地）+ Demo 区 5/区 6 各加一条 formatter（「名称｜编码｜库存 N」/「名称（编码）」，文案写明口径便于对比）；回归 **Av.SelectTable 45/45、Av.Select 56/56、Av.DataGrid 111/111**（新增 `SelectTableTopSlotTests` 6 例：下拉展开/选中不关弹层〔含"焦点移到面板外仍正常关闭"对照分支〕、聚焦插槽控件不关弹层、回车抛事件、回车退化 Query、下拉展开时回车不提交、确定按钮贴右上角），Design.sln 0 错误 |

---

## 20. 下一步行动（G1.1 → G0.1 / G1.2）

- [x] G0.1：Av.DataGrid 行虚拟化（2026-09-05 完成，先行）
- [x] G0.2：Av.Tree 行虚拟化（2026-09-05 完成，同构照搬）
- [x] §18 决策点 1–6 定稿（2026-09-05）；#7–#10 新增待决
- [x] G1.2-①：Select DropDownContent 扩展点（2026-09-05 完成：DropDownContent/DropDownContentTemplate 属性 + IAvSelectDropDownPanel + 三处让位分支；Av.Select.Tests 50/50 全绿）
- [x] G1.2-②：AvSelectTable 面板控件骨架（2026-09-05 完成：`Av.SelectTable` 新工程 + `AvSelectTable` 面板（数据/列直通 + AutoGenerateColumns + 单选行点击/多选勾选桥接 + L0 跨列过滤 + 空态 + §4.4 尺寸约束）+ `Select.Host` 附加属性宿主注入（Av.Select）+ sln 注册（复合/测试）+ Av.SelectTable.Tests **14/14 全绿**（真实主题）；Av.Select 50/50、Av.DataGrid 90/90 回归全绿，Design.sln 0 错误）
- [x] G1.3：服务端查询契约落地（2026-09-05 完成：§10 契约模型 + 首屏/防抖/滚动触底累积加载/停载/错误态 + 模板状态层；Av.SelectTable.Tests **21/21 全绿**（新增服务端 7 用例），Av.Select 50/50、Av.DataGrid 91/91（新增 ScrollChanged 中继用例）回归全绿）
- [x] G1.4：令牌 + Demo + 路由（2026-09-05 完成：selecttable.toml 收编 §4.4 尺寸（4 Double）+ 面板状态层视觉（TextFg/ErrorText 两画刷），零 Rule；`SelectTableDemo` 7 区 + 路由/侧边栏；详见 §12.1/§17/§19 v0.5）
- [x] G1.5：可配置筛选表单（2026-09-05 完成：§18 #7/#10 定稿——**使用方自建表单**（FilterFormContent 常驻区 + Conditions 下发通道，面板不内置表单渲染器）/ L1+L2 **AND**；Between 区间值 `AvSelectTableRangeValue` 定型；打开保留条件、Client 忽略边界、空条件清理；Demo 区 5 升级；Av.SelectTable.Tests **29/29** 全绿；详见 §4.2/§9.0/§10/§19 v0.6）
- [x] G2.1：SelectTree 需求文档（2026-09-05：`Av.SelectTree.md` v0.1，含单列直筛/拼音派生/个性化服务/命中保树）
- [x] 收尾作结（2026-09-06，详见 §19 v0.7）：§18#12 复核 = 保持"仅勾选列切换"现状定稿；§16 键盘矩阵/滚动定位为规划项 v1 未实现（DataGrid 无键盘语义）；SelectTree 收尾作结见 Av.SelectTree.md §20（v0.6）
- [x] v0.8：提交出口 + 顶部插槽配方（2026-09-19 完成：§18#13 定稿——单选保持单击即选、多选勾选即时 + `CommitSelection()` 确定；`Query()`/`SelectionSubmitted`/`SelectedRows` + `Select.DisplayFormatter`；同轮修 DataGrid 三处缺陷〔先复现再修〕；Demo 四区升级；测试见 §19 v0.8）

---

## 21. 顶部插槽与「查询 / 确定」配方（v0.8 用户要求：面板不内置按钮，配友好说明）

面板只提供**一个顶部常驻插槽**（`FilterFormContent`，模板 Row0，无内容则不占位）与两个**公共入口**，按钮外观/文案/位置全归使用方。

### 21.1 两条公共入口

| 入口 | 何时调 | 做什么 |
|------|-------|-------|
| `Query()` | 「查询」「刷新」按钮（或回车） | `FilterMode=Server`：立即用**当前关键字 + 当前 `Conditions`** 重查页 0（先取消在途/待发请求，**不受 `DebounceMilliseconds` 影响**）；`FilterMode=Client`：按当前关键字重新本地过滤。缺 `ItemsLoader` 时进错误态（与打开面板一致） |
| `CommitSelection()` | 「确定」按钮（多选必配；单选可选） | 单选：提交当前高亮行（打开面板时会定位到外壳当前值，所以"没换行直接确定"= 保持原值）→ 写外壳 + 收起弹层 + 抛 `SelectionSubmitted`；**无高亮行返回 `false` 且不收起**（可在按钮上提示"请先选一行"）。多选：提交全部已勾选行（0 行 = 清空语义，同样抛事件）→ 收起弹层 |
| `FilterFormSubmitted` 事件 | 面板内**回车** | 与「查询」按钮**同一件事**：使用方在处理器里复用查询逻辑（推荐直接复用同一个方法）。无订阅者时面板自己调 `Query()`。插槽里的下拉展开时不触发（那时回车 = 选中该项） |

> 单选**单击行即已提交**（写回外壳 + 收起 + 抛事件），所以单选的「确定」按钮是**可选**的（表单场景里放一个更直观：打开后不换行直接确定 = 保持原值并收起）；**多选没有单击提交通道，必须自建「确定」**。

**按钮位置规范（用户 2026-09-19 裁定）**：查询类按钮**固定贴弹层右上角**——插槽根用 `Grid ColumnDefinitions="*,Auto"`，左列放筛选字段、右列放「查询」「重置」（多选再加「确定」，确定放最右）。面板**仍不内置按钮**（§18#13 用户原话：面板只提供顶部插槽，按钮外部自建），这是布局规范而非组件能力；插槽承载区（`PART_FilterFormHost`）默认横向铺满，右对齐可直接生效（回归：`SelectTableTopSlotTests.Slot_Commit_Button_Sits_At_Panel_Top_Right`）。

```xml
<avs:AvSelectTable.FilterFormContent>
  <Grid ColumnDefinitions="*,Auto" Margin="8,4">
    <WrapPanel Grid.Column="0" Orientation="Horizontal">
      <!-- 筛选字段（所有权归使用方） -->
    </WrapPanel>
    <StackPanel Grid.Column="1" Orientation="Horizontal" Spacing="8" VerticalAlignment="Top">
      <Button Content="查询"/><Button Content="重置"/>
      <Button Content="确定"/>   <!-- 多选：CommitSelection()；单选不需要 -->
    </StackPanel>
  </Grid>
</avs:AvSelectTable.FilterFormContent>
```

**面板内操作不关弹层（§18#14）**：插槽里不管放什么（下拉、日期、按钮、开关），操作都不应关闭弹层——根因已在 `Av.Select` 修掉（`IsFocusInDropDownContent` 改为含嵌套弹层的可视归属判定）。所以"有查询的弹层"可以放心在插槽里放下拉筛选控件；选中表格行仍照常按单选/多选语义处理（单选单击即选并收起、多选勾选即时生效）。

### 21.2 提交数据怎么用（FormItem 场景）

`SelectionSubmitted`（或 `SelectionSubmittedCommand`）参数 `SelectTableSelectionSubmittedEventArgs`：

| 成员 | 内容 |
|------|------|
| `Rows` / `Row` | **原始行对象**（多选 = N 项；单选 = 1 项；多选清空 = 空集合）。表格里没显示的列（隐藏列）也在对象上 |
| `Values` / `Value` | 按外壳 `ValueMember` 提取的值（未设 `ValueMember` = 行对象本身） |
| `DisplayText` | 外壳同口径显示文本（`DisplayFormatter` → `DisplayMember` → `ToString()`；多选以「、」连接）——直接喂给"显示值"表单项 |
| `IsMultiSelect` | 本次是单选还是多选提交 |

典型用法（三件事一次做完）：表单值 → `Value`/`Row.Code`（FormItem 绑 `SelectedValue` 时已自动写）；显示值 → `DisplayText`；给其它表单项赋值 → `Row` 上的隐藏列字段。

### 21.3 完整配方（服务端筛选 + 多选 + 确定）

见 §7 的 XAML 片段与下面的代码；Gallery 的 `SelectTableDemo` 区 5（服务端「查询」）与区 2（多选「确定」）是可直接运行的范例。

```csharp
// ---- 顶部插槽按钮：查询（回车走同一条路径） ----
private List<AvSelectTableCondition> _applied = new();

// 挂载（构造/OnLoaded）：回车 = 提交筛选表单 → 复用同一个 RunQuery
Panel.FilterFormSubmitted += (_, _) => RunQuery();

private void OnQueryClick(object? sender, RoutedEventArgs e) => RunQuery();

private void RunQuery()
{
    var conditions = BuildConditions();          // 从自己表单控件里读值组装
    if (SameConditions(_applied, conditions))
    {
        Panel.Query();                            // 条件没变：主动重查（刷新）
        return;
    }
    _applied = conditions;
    Panel.Conditions = conditions.Count == 0 ? null : conditions;  // 引用替换即重查页 0
}

// ---- 顶部插槽按钮：确定（多选） ----
private void OnCommitClick(object? sender, RoutedEventArgs e)
{
    if (!Panel.CommitSelection())
    {
        NotificationService.Warning("请先选择一行");   // 仅单选未点行时会出现
    }
}

// ---- 提交出口 ----
private void OnRowsSubmitted(object? sender, SelectTableSelectionSubmittedEventArgs e)
{
    if (e.Row is MaterialOption row)
    {
        FormModel.MaterialCode = row.Code;
        FormModel.MaterialDisplay = e.DisplayText;
        FormModel.SpecText = $"{row.Unit} / {row.Stock}";   // 隐藏列
    }
}
```

### 21.4 常见疑问

- **"单选为什么点一行就关掉了？"** → 单选就是"单击即选"（与 Select 同语义，§18#13）。若要"边筛边选、最后统一确认"，用**多选**模式（勾选即时生效 + 自建「确定」按钮调 `CommitSelection()`）——这也是"带搜索条件下的下拉表格"的推荐形态。
- **"在面板里选一下筛选下拉，整个弹层就关了？"** → 2026-09-19 已修（§18#14，根因在 `Av.Select` 的失焦判定没算嵌套弹层）。升级到含该修复的包即可；插件式的做法（把筛选表单放在弹层外面）以后不再需要。
- **"回车能查询吗？"** → 能：面板内按回车抛 `FilterFormSubmitted`，处理器里复用「查询」按钮的逻辑即可（无订阅者时面板自己调一次 `Query()`）。注意触发范围是**面板内部**（插槽 + 表格区）；外壳那个关键字输入框里的回车不在面板管辖内（关键字本身就是防抖自动查）。
- **"「确定」按钮放哪儿？"** → 贴弹层右上角（§21.1 布局规范）：插槽根用 `Grid(*,Auto)`，右列放「查询/重置/确定」。面板不内置按钮是 §18#13 的明确裁定。
- **"关键字输入还自动查吗？"** → 还查（防抖不变，向后兼容）。`Query()` 是**额外**的主动入口：适合"手动点查询才查"或"刷新当前结果"。若要完全关掉输入即查，把外壳 `IsFilterEnabled=false` 只留自建表单。
- **"多选点了确定还要不要取消？"** → 面板没有"取消回滚"（勾选即时写回外壳，见 §15#8）；要回滚就在打开面板时自留一份快照。
