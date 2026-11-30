# Av.SelectTree 组件文档（G2.1 需求/契约 v0.2 定稿）

> 状态：**已评审定稿**（§18 决策 1–8 全部拍板）— 2026-09-05
> 关联：`Av.SelectTable.md`（共享外壳扩展点与筛选框架）· `组件开发后续计划.md` Phase G2
> v0.2 变更：§18 定稿——#2 命中 = 检索后**重建树数据**（不做行/文字级高亮）；#4 清空关键字**全折叠还原**（不做展开态快照）；#7 级联**半选父节点也上报**外壳 Tag；其余按倾向定稿。

---

## 1. 概述

Av.SelectTree = Select(外壳) + Tree(虚拟化) 组合的下拉树选择面板：把 Av.Tree 作为 `Select.DropDownContent` 挂载（复用 G1.2 让位扩展点），提供**树形结构下可检索的多选/单选选择器**。与 Av.SelectTable 的区别在于：结果本身带层级，筛选后必须**保持树形骨架可见**，且真实业务中树节点通常有拼音检索诉求（全拼/首拼命中）。

**核心特性（目标）：**

- 复用外壳：触发框回显、多选 Tag、点外关闭、清除、键盘开关——全部沿用 Select（零重复开发）
- 树形承载：Av.Tree 全量/扁平 Id-ParentId 数据 + G0.2 行虚拟化（千级节点进 Popup 不卡）
- 检索能力：默认**全拼/首拼/附带数据列**命中；规则可替换/扩展（个性化筛选服务）
- **命中保树**：命中结果向上找齐父链，树形形态常显
- 选择语义透传：单选（点行选中收起）/ 多选（勾选列或行切换，Tag 同步）；Av.Tree 选择模式（Independent/Cascading/Constrained）可透传
- 服务端形态（L1/L2，G2.3 后）：FilterText/条件组随查询下发——**懒加载树本身暂列非目标**（§15 诚实清单）

**命名空间规划：** `Av.SelectTree`（组件）＋ `Av.Search`（中文检索服务，见 §3.1 载体决策）
**非目标（v0.1）**：懒加载树检索、命中结果集服务端分页、拖拽调整列宽（弹层内意义低，透传关闭）

---

## 2. 组合架构（决策记录）

### 2.1 结构图

```mermaid
graph TB
    subgraph Shell["Select 外壳（下拉基座）"]
        T[触发框<br/>单选回显 / 多选 Tag+过滤框]
        P[Popup<br/>DropDownContent 让位宿主]
    end
    P --> Panel["AvSelectTree 面板（G2.2 骨架）"]
    Panel --> Tree["AvTree（虚拟化 v2）<br/>扁平 Id/ParentId + Av.Columns"]
    Panel --> Search["检索服务 AvSearch<br/>全拼/首拼/附带列派生 + 匹配"]
    Panel --> Keep["保树渲染器<br/>命中 → 祖先闭包 → 树形常显"]
    T -. "选中动作" .-> Panel
    Panel -. "SelectSingleItem/ToggleItemSelection" .-> Shell
    Panel -. "外壳输入 → ApplyFilter → 检索" .-> Search
```

### 2.2 数据流（谁拥有什么）

| 数据 | 属主 | 说明 |
|------|------|------|
| 选中状态机（SelectedItem(s)/Value(s)/Tag） | **Select 外壳** | 与 Av.SelectTable 完全一致 |
| 树数据源（ItemsSource 扁平 + Id/ParentId） | **面板**（数据路径直通 AvTree） | 全量形态 |
| 列定义（Columns）/ TreeCellBinding | **面板**（直通 AvTree） | 显示列；检索列白名单派生自它 |
| 检索派生数据（全拼/首拼/附带列文本） | **面板内部缓存**（AvSearch） | 不改用户数据对象 |
| 匹配/保树结果集 | **面板**（检索后驱动 Tree.ItemsSource） | 保树集合 = 命中 ∪ 祖先闭包 |
| 值映射（ValueMember/DisplayMember） | **Select 外壳** | 回显沿用反射约定 |

---

## 3. 检索能力框架

### 3.1 拼音/检索设施载体（§18#9 已试）

**决策：先试 TinyPinyin，本机已验证可取、可用**（2026-09-05，azure.cn 镜像，v1.1.0）：

| API | 输入 | 输出 | 用途 |
|-----|------|------|------|
| `PinyinHelper.GetPinyinInitials("农业质量管理系统")` | 任意串 | `NYZLGLXT` | **简拼（首字母）** |
| `PinyinHelper.GetPinyin("农","")` | 单字 | `NONG` | **全拼**（逐字拼接成"全拼串"） |

- 多音字：TinyPinyin 按默认读音取（非上下文消歧）——作为 v0.1 默认规则，歧义命中不足时靠 §18 决策点（自定义词典/分词）补
- 无 external 运行时依赖约束满足：仅编译期 PackageReference
- 派生成本：全量树节点 × 参与列 ≤ 每节点 O(列数×字长)；**懒派生 + 缓存**（首次检索才建索引，数据替换/列变更失效重建）

### 3.2 检索派生索引（默认行为）

按**参与检索列**（默认 = 树内容列 TreeCellBinding 所在列；可配 `SearchColumns` 白名单）对每个数据对象派生检索串：

| 派生项 | 来源 | 示例（列值 "农产品质量监管科"） |
|--------|------|------|
| 原文 | 列 Binding ToString | `农产品质量监管科` |
| 全拼串 | 逐字 GetPinyin 拼接 | `NONGCHANPINZHILIANGJIANGUANKE` |
| 简拼串 | GetPinyinInitials | `NCPZLJGK` |
| 附带数据列 | `AttachedSearchMembers` 声明 | 如编码 `QK-001`、别名等 |

**默认匹配规则**（不区分大小写；逐命中列 OR、多列之间 AND——用户可配）：

- 输入命中 原文子串 / 全拼串子串 / 简拼串子串 / 附带列子串 之一 → 该节点命中
- 输入全为 ASCII 字母时自动对 全拼/简拼 检索；含中文时按原文（含全拼串中文混排场景，G2.3 细化）

### 3.3 个性化筛选服务（扩展点）

默认规则之上允许注入自定义检索服务（§18 决策点 5 定形态，倾向接口）：

```csharp
/// <summary>可替换的树检索服务：派生 + 匹配由面板默认实现，提供方按需覆盖。</summary>
public interface IAvSelectTreeSearchProvider
{
    /// <summary>派生单数据对象的检索串集合（默认：原文/全拼/简拼 + AttachedSearchMembers）。</summary>
    IReadOnlyList<string> Derive(object data);
    /// <summary>判断命中（默认：子串 Contains）。提供方可用"附带列精确 + 内容列包含"等组合。</summary>
    bool IsMatch(object data, string keyword);
}
```

场景示例：按附带数据列（如机构编码）精确匹配 + 名称列拼音包含；"显示内容特定筛选"（仅某些列参与）。

---

## 4. 命中保树渲染（核心差异）

### 4.1 算法（§18#2 定稿：命中 = 重建树数据，非行级高亮）

```
输入：扁平节点集合 + 命中判定
1. HITS = { n : IsMatch(n, keyword) }            // 命中节点
2. ANC = { p : p ∈ ancestors(h), h ∈ HITS }       // 命中祖先闭包（沿 ParentId 逐级上溯到根）
3. VISIBLE = HITS ∪ ANC
4. Tree.ItemsSource = VISIBLE（扁平，Id/ParentId 语义不变）——整树数据重建
   —— 无命中 → 空态（EmptyText）；keyword 清空 → 还原全量 ItemsSource
```

- **命中表达 = 树本身**：检索后重建的树内容即命中集——命中行就是可见可点的树内容，**不做行级/文字级命中高亮、不做祖先弱化**（视觉全部常规，交互焦点在"筛出了什么"而非"哪行命中"）
- Av.Tree 原生把扁平数据按 Id/ParentId 转树：ANC 里无命中子节点会被裁剪——渲染结果 = 祖先链展开、命中叶节点挂在其下，**树形骨架完整可见**
- **展开策略（§18#4 定稿：全折叠还原）**：筛选生效时 `AutoExpandOnFilter` 强制展开命中路径；清空关键字 → 还原全量 ItemsSource 并按组件展开语义还原（`ExpandAll=true` 则全展；否则回到折叠/初始展开态）——**不做筛选前展开态快照**（实现最简，用户手动展开在筛选结束后不保留，测试锁定该语义）

### 4.2 命中反馈

- 命中反馈仅由"重建后的树内容"承载；无 `:match` 高亮伪类、无文字子串高亮令牌（v0.2 删除 §4.1 草案相关项）
- 键盘导航高亮（焦点行）独立保留（§11）

---

## 5. 属性契约

### 5.1 AvSelectTree 面板属性（本组件主体，G2.2 骨架先落数据/检索子集）

| 属性 | 类型 | 默认 | 语义 |
|------|------|------|------|
| **数据** | | | |
| `ItemsSource` | `IEnumerable?` | null | 扁平树数据（Id/ParentId，直通 AvTree） |
| `IdField` / `ParentIdField` | string | "Id" / "ParentId" | 直通 AvTree |
| `Columns` | IList&lt;BaseColumn&gt;? | null | 直通 AvTree（列系统） |
| `TreeCellBinding` | string? | null | 树形缩进列（内容列） |
| **选择** | | | |
| `IsMultiple` | bool | false | 多选（勾选列/行切换）；最终以外壳 `IsMultiSelect` 为准并 Warn |
| `SelectionMode` | TreeSelectionMode | Independent | 直通 AvTree（Independent/Cascading/Constrained）。**仅 Cascading 与单选外壳冲突**（见 §9） |
| `ConstrainedSelectionType` | ConstrainedSelectionType | MaxCount | 直通 AvTree（仅 Constrained 模式生效）：`LeafNodesOnly` = **禁用非叶节点**（只有末级可选）；`SpecificLevel` = 只有指定层级可选；`MaxCount` = 数量上限 |
| `MaxSelectionCount` | int | int.MaxValue | 直通 AvTree（仅 Constrained+MaxCount 生效） |
| `SelectableSpecificLevel` | int | 0 | 直通 AvTree（仅 Constrained+SpecificLevel 生效；0 = 根层） |
| `IsSelectableMember` | string? | null | 直通 AvTree：节点可选性数据成员名（数据对象布尔属性，支持一层路径）；`false` = 禁用该节点（见 §9.1） |
| `SelectablePredicate` | Func&lt;object, bool&gt;? | null | 直通 AvTree：节点可选性谓词（返回 false = 禁用），与 `IsSelectableMember` 同时配置时 AND |
| `SelectionBindingPath` | string | "IsSelected" | 勾选写回数据属性名 |
| **检索** | | | |
| `SearchColumns` | IList&lt;string&gt;? | null | 参与检索列白名单；null = 仅 TreeCellBinding 列 + AttachedSearchMembers |
| `AttachedSearchMembers` | IList&lt;string&gt;? | null | 附带检索数据列（编码/别名等，参与匹配但不显示） |
| `SearchProvider` | IAvSelectTreeSearchProvider? | null | 个性化检索服务（默认=§3.2/§3.3 默认规则） |
| `AutoExpandOnFilter` | bool | true | 筛选时强制展开命中路径（清空后按 §4.1 全折叠还原语义） |
| **视觉** | | | |
| `HeaderRowHeight` / `BodyRowHeight` | GridLength | 40/36 | 直通 AvTree |
| `ShowHeader` | bool? | null | 表头开关。null = **自动**：可见列数 ≥2（多列需列头语义；多选含勾选列保留表头全选入口）显示表头，单内容列隐藏（纯树形内容 = 传统下拉树形态）；显式 true/false 覆盖 |
| `EmptyText` | string | "无匹配数据" | 空态（含筛选无命中） |
| `MaxHeight` | double | 继承外壳 | 自身限高 |

### 5.2 外壳直接可用属性（同 Av.SelectTable §4.1，不重声明）

值/回显/弹层/多选 Tag/过滤输入/清除/命令 全部沿用 Select 外壳。

---

## 6. 事件与命令

| 名称 | 说明 |
|------|------|
| `SelectionChanged` | 复用外壳路由事件（监听外壳即可） |
| `RowClickCommand` / `ItemCheckStatusChangedCommand` / `AllItemCheckStatusChangedCommand` | 直通 AvTree（逃生口） |
| `SearchExecuted`（可选） | 检索执行完成（含命中数），服务端形态可换 Loader 结果事件 |

---

## 7. XAML 用法（目标形态）

```xml
<!-- 单列：编码树直筛（输入 "NCP" 或 "农产品" 均命中） -->
<av:Select DisplayMember="Name" ValueMember="Id">
  <av:Select.DropDownContent>
    <avs:AvSelectTree ItemsSource="{Binding OrgTree}" TreeCellBinding="Name"
                      IdField="Id" ParentField="ParentId"
                      ValueMember="Id" DisplayMember="Name"/>
  </av:Select.DropDownContent>
</av:Select>

<!-- 多列 + 附带数据列（编码参与匹配不显示） -->
<avs:AvSelectTree ItemsSource="{Binding FarmTree}" TreeCellBinding="Name"
                  SearchColumns="Name" AttachedSearchMembers="Code,ShortName"
                  IsMultiple="True"/>

<!-- 个性化检索：按编码精确 + 名称拼音包含 -->
<avs:AvSelectTree TreeCellBinding="Name">
  <avs:AvSelectTree.SearchProvider>
    <local:CodePinyinProvider/>
  </avs:AvSelectTree.SearchProvider>
</avs:AvSelectTree>
```

（命名空间 `xmlns:avs` 指向 Av.SelectTree 组件程序集——最终名 G2.2 定）

---

## 8. 交互序列图

### 8.1 全量树：打开 → 输入 → 保树展示 → 选中

```mermaid
sequenceDiagram
    participant U as 用户
    participant S as Select 外壳
    participant P as AvSelectTree
    participant I as AvTree(虚拟化)
    participant H as 检索索引(懒派生)
    U->>S: 点击触发框
    S->>P: OnDropDownOpening
    P->>I: ItemsSource=全量扁平集（按组件展开语义）
    U->>S: 输入 "NCP"
    S->>P: ApplyFilter("NCP")
    P->>H: 首次？全拼/简拼派生（按参与列）
    P->>P: HITS + 祖先闭包 = VISIBLE
    P->>I: ItemsSource=VISIBLE + 全展开（整树重建）
    I-->>U: 树形常显（命中即可见内容）
    U->>P: 点击命中行
    P->>S: SelectSingleItem(rowData)
    S->>U: 回显 + 收起（清空过滤还原全量 + 全折叠还原）
```

### 8.2 多选：勾选/行切换 + Tag 同步（同 Av.SelectTable §8.2，省略展开）

---

## 9. 选择语义桥接（复用外壳）

- **单选**：点命中行 → `SelectSingleItem(data)` → 外壳回显/收起/派发事件（DataGrid 无关——Tree 行点击同样只读路径）
- **多选（§18#3 已定：行点击同勾选）**：勾选列与行点击（非勾选列）**同效**——都切换该行数据 `IsSelected`（SelectionBindingPath）并调 `ToggleItemSelection` 让外壳 Tag/SelectedItems 同步
- **级联模式 + 外壳多选（§18#7 已定：半选也上报）**：外壳 SelectedItems = 全选父节点 ∪ 半选父节点 ∪ 全选子节点 的数据对象——面板从 Tree 节点勾选事实（数据 IsSelected / 半选态）收集上报；**外壳 Tag 无半选态**——全选父与半选父在 Tag 视觉一致（使用方知悉，§15 边界记录）
- 单选与 Cascading 冲突（单选不适用级联）→ 外壳单选时强制 Independent 并 Warn；**Constrained（禁用非叶 / 层级 / 数量上限）与单选不冲突**，照常透传（2026-09-19 修正：原判定把 Constrained 也一并改回 Independent，导致"单选 + 只能选末级"这一最常见形态失效）

### 9.1 选择约束与节点禁用（2026-09-19 补齐）

面板把以下能力**原样透传** Av.Tree（本组件零自研选择逻辑）：

| 诉求 | 配置 |
|------|------|
| **禁用非叶节点**（只允许选末级） | `SelectionMode="Constrained"` + `ConstrainedSelectionType="LeafNodesOnly"`（单选/多选皆可） |
| 只允许选某一层 | 上式 + `SelectableSpecificLevel="N"` |
| 多选数量上限 | 上式 + `MaxSelectionCount="N"` |
| **禁用特定节点**（停用机构/无权限） | `IsSelectableMember="CanSelect"`（数据字段）或 `SelectablePredicate`（运行时规则） |

统一语义（禁用节点不进入选择域）：点击不改变选中、多选勾选框置灰禁用、行文字按 `Av.Brush.Tree.Node.Disabled.Foreground` 置灰、全选与级联跳过；点击被禁用的**非叶**节点退化为展开/折叠（避免"点了没反应"）；但**已选中的禁用节点仍可取消**。详见 `Av.Tree.md` §6.3/§6.4。

---

## 10. 服务端形态（L1/L2，G2.3 后置）

- 对齐 Av.SelectTable §9.0 分级：**L1** 关键字 FilterText、**L2** 条件组 Conditions 随查询下发（同 §10 v0.2 契约类型）
- **全量树 + 服务端过滤**：面板把服务端返回的"命中 + 祖先"扁平集当全量数据再走 §4 保树渲染（服务端只需返回命中集，祖先闭包由客户端补——前提父链数据齐全）
- **懒加载树**：Av.Tree 无内建懒加载（现状文档属性集无 LoadOnDemand）→ 服务端保树需"逐层向上补查祖先链"协议，**v0.1 明确非目标**（§15），G2.2/G2.3 评估是否给 Av.Tree 补懒加载能力
- 滚动加载（触底翻页）对树无意义（树形保树结果集一次性渲染）——树形态下不做累积分页；数据量超阈值性能问题由虚拟化兜底 + §15 诚实清单

---

## 11. 键盘与焦点链

| 键 | 场景 | 行为 | 责任方 |
|----|------|------|--------|
| Alt+↓/F4/Enter | 触发框 | 开关面板 | 外壳 |
| 字符键 | 面板开、焦点在外壳输入 | 输入即检索（单列直筛=输入位筛选） | 外壳输入 → 面板检索 |
| ↓/↑ | 面板 | 命中行间移动 | **面板**（维护焦点行索引 → ScrollIntoView + 高亮；虚拟化行号=平铺索引） |
| ←/→ | 面板（未在检索输入） | 折叠/展开当前焦点节点 | **面板**（树语义） |
| Enter | 面板 | 选中当前焦点行 → 收起 | **面板** |
| Esc | 面板 | 收起 / 已展开时先收检索 | 外壳/面板 |
| Tab | 面板 | 确认当前高亮并移出 | 外壳/面板 |

> **实现状态（2026-09-06 收尾作结）**：责任方=面板的行（↓/↑/←/→/Enter/Tab）为**规划契约，v1 未实现**（Tree 无内建键盘语义）；责任方=外壳的行（Alt+↓/F4/Enter 开关、字符键输入即筛、Esc）已由 Select 落地。见 §15#10 与 §20 作结。

---

## 12. 主题令牌与模板（G2.3 落地）

- `Themes/tokens/selecttree.toml`（参考 selecttable.toml 约定；纸面纯色 + 状态色淡色型 §7.3）
- 令牌族：检索框（可复用户外）· 空态/加载态 ·（命中视觉 = 树常规内容，无专有高亮令牌——§18#2 定稿）
- 模板：面板 = 顶部检索输入区（可选，单列直筛时外壳输入即检索可不显示） + AvTree 宿主 + 空态/加载态；零 Rule（§主题约定命名推导）
- Tree 内容列缩进/展开图标沿用 Av.Tree 既有令牌（TreeIconSpacing 等）

---

## 13. 无障碍

外壳触发区沿用 Select 键盘契约；面板内焦点移动（↑↓←→/Enter）如上表；命中结果用 `AutomationProperties.HelpText` 报告"命中 N 项"（可选）。

---

## 14. FormItem 集成

外壳即 Form 的值宿主（同 Av.SelectTable §14），面板不参与。

---

## 15. 边界与已知限制（诚实清单）

1. **懒加载树检索 = 非目标（v0.1，§18#8 定稿）**：Av.Tree 无内建懒加载；服务端懒加载 + 保树需祖先补查协议，G2.2/2.3 评估是否先补 Tree 懒加载能力
2. **多音字不消歧（§18#6 定稿）**：TinyPinyin 默认读音；"重庆/chóngqìng" 类命中缺失需自定义词典——若真实数据出现再补扩展钩子
3. **命中排序**：默认按树遍历序（深度优先）保结构；不按"命中相关度"排序（v0.1 不引入打分）
4. **拼音派生只覆盖参与列（§18#1 定稿）**：默认仅内容列（TreeCellBinding）；其余列不参与除非进 SearchColumns/AttachedSearchMembers
5. **超大树**：全量 10w+ 节点懒派生首次有耗时；保树渲染集远小于全量（虚拟化窗口照常），风险可控但需基准
6. **级联半选父节点 Tag 歧义（§18#7 定稿：半选也上报）**：外壳 Tag 无半选态——半选父节点与全选父节点在 Tag 视觉一致；"Tag 点 × 取消"时半选父按节点整体移除（联动子项取消规则随 AvTree 级联语义，G2.3 细化）
7. 过滤期间用户手动展开/折叠：筛选态（AutoExpandOnFilter 展开）会覆盖手动操作；清空关键字后按 §18#4 全折叠还原语义回组件初始展开态（需用例锁定）
8. **筛选无行级高亮（§18#2 定稿）**：命中表达=重建后树内容本身；不提供 :match/文字高亮——Demo 靠"折叠-展开"感知命中路径
9. **单选打开不定位高亮当前值行（2026-09-06 收尾作结：v1 不做）**：Tree 平铺序/展开态对外不可见 + 无 ScrollIntoView 定位能力；重开面板仅回显 Tag/文本（与 SelectTable §18#5"不翻页寻找"精神一致）——真实业务需要行级定位时随 Tree 定位能力专项评估
10. **面板键盘导航/滚动定位未实现（§11 为规划契约，2026-09-06 收尾作结）**：Tree 无内建键盘语义；外壳侧（Alt+↓/F4/Enter 开关、字符键输入即筛、Esc 关）已由 Select 提供——面板内 ↓/↑/←/→/Enter/Tab 待 Tree 键盘能力专项
11. **禁用节点的"已选值"在树中不显勾选（2026-09-19 记录）**：开面板复勾走 `SelectDataItem`，与用户点击同一条 `CanSelectNode` 闸门——若外壳当前值对应的节点此刻被禁用（业务规则变化，如机构已停用），该节点在树中不显示勾选态（外壳 Tag/回显不受影响）。需要"禁用但仍展示勾选"时，属禁用语义的例外，需另立口径
12. **点击禁用行不触发 `RowClickCommand`（2026-09-19 决策）**：禁用行点击是"无选择语义"的动作（非叶退化为展开/折叠、叶无副作用），故不下发使用方命令；使用方若需感知"用户点了禁用节点"（如弹提示"该机构已停用"），当前无通道，需按需另加

---

## 16. 测试矩阵（G2.2 起补 Av.SelectTree.Tests）

| 面 | 用例 |
|----|------|
| 骨架/让位 | DropDownContent 挂载 Tree 面板；外壳=null 路径零变化回归（Select 已兜）；开合生命周期 |
| 检索派生 | 原文/全拼/首拼/附带列 命中（"农产品"/"NCP"/"NONGCHANPIN"/编码精确）；ASCII/中文分流；大小写 |
| 保树 | 深叶命中 → 全祖先链可见且可展开到命中叶；多命中跨枝；无命中空态；清空还原全量 + 全折叠还原（ExpandAll=false 初始态） |
| 命中语义 | 命中后树数据 = VISIBLE（重建断言，非原树子集视图）；无任何 :match/文字高亮残留类 |
| 个性化服务 | 注入 provider：附带列精确 + 名称包含；派生/匹配两接口独立覆盖 |
| 选择桥接 | 单选点行收起回显；多选行点击同勾选 ↔ 外壳 SelectedItems/Tag 同步；级联全选/半选父均上报；单选×Cascading Warn |
| 交互 | 输入即筛（外壳输入位）；键盘 ↓/↑/Enter 于命中集；虚拟化下滚动后命中行定位 |
| 主题 | 真实主题注入（ThemeBuilder + keys.toml）；令牌解析/缺失审计 |
| 虚拟化协同 | 大节点树滚动不退化全量渲染（复用 G0.2 窗口断言） |

---

## 17. Demo 规划（G2.3，v0.5 后实际形态）

- 区1 多列形态（名称+编码双列）→ `ShowHeader=null` 自动表头；拼音直筛（NCP/JIANCE/监管 命中保树）
- 区2 单列形态（仅名称）→ 自动隐藏表头（纯树形内容 = 传统下拉树观感）；附带列 Code 经 `AttachedSearchMembers` 参与匹配不显示
- 区3 级联多选 + Tag（半选父不上报诚实备注，§15#6）
- 区4 个性化 provider（编码精确 + 名称包含，CodeOrNameProvider）
- 区5 命中保树形态展示（ExpandAll=false + AutoExpandOnFilter 折叠-展开感知命中路径）
- 区6 令牌与诚实边界说明
- 路由/侧边栏接入（组件库 Demo 惯例，Routes.SelectTreeDemo）

> v0.4/v0.5 修订：默认表头语义迭代带动区列形态调整——v0.4 无表头定稿时区1/5 收敛单列；v0.5 `null=自动` 后区1 恢复双列演示自动表头、区2/5 单列演示无表头传统形态（轨迹见 §19）

---

## 18. 决策点（评审用，G2.2 动工前定）

| # | 问题 | 决策（2026-09-05 定稿） |
|---|------|------|
| 1 | 检索列默认范围 | **仅 TreeCellBinding 内容列**；SearchColumns/AttachedSearchMembers 显式扩展 |
| 2 | 命中反馈粒度 | **检索后重建树数据（ItemsSource=VISIBLE），不做行级/文字级命中高亮**；键盘焦点高亮独立保留 |
| 3 | 多选下行点击（非勾选列）语义 | **与勾选同效 toggle**（对齐表格/树多选直觉） |
| 4 | 过滤后还原策略 | **全折叠还原**（清空关键字 → 全量数据 + 组件初始展开语义；不做展开态快照） |
| 5 | 个性化服务接口形态 | **派生+匹配双接口**（IAvSelectTreeSearchProvider.Derive / IsMatch） |
| 6 | 多音字/自定义词典 | **v0.1 不处理**（默认读音；真实场景缺失再补词典钩子） |
| 7 | 级联半选父节点是否上报外壳 Tag | **半选也上报**（SelectedItems 含全选/半选父 + 全选子；Tag 无半选态歧义记录于 §15#6） |
| 8 | 是否给 Av.Tree 补懒加载（服务端树前置） | **不进 v0.1 范围**（懒加载树检索=非目标，G2.2/2.3 调研后再议） |

---

## 19. 版本历史

| 版本 | 日期 | 内容 |
|------|------|------|
| v0.1 | 2026-09-05 | G2.1 需求/契约初稿：组合架构（Select 扩展点 + AvTree 虚拟化 + 检索服务 + 保树渲染）、筛选分级 L0/L1/L2 对齐、拼音载体实测（TinyPinyin azure.cn 可取、API 采样）、派生/匹配/个性化服务契约、命中保树算法与还原策略、属性/事件/键盘/令牌/测试/Demo 规划、8 项决策点 |
| v0.2 | 2026-09-05 | **§18 评审定稿（1–8）**：#2 命中=重建树（去行/文字高亮与相关令牌）、#4 全折叠还原（去快照语义）、#7 半选父也上报外壳（Tag 无半选态歧义入诚实清单）；#1/#3/#5/#6/#8 按倾向定稿；正文 §4/§5.1/§8.1/§9/§12/§15/§16/§17 同步自洽 |
| v0.3 | 2026-09-05 | **G2.2/G2.3 落地**：`Av.SelectTree` 工程 + 面板（数据/列/视觉直通、检索保树 L0、选择桥接单选/多选/行点击同勾选）+ 默认检索服务（TinyPinyin 全拼/简拼/原文/附带列）+ selecttree.toml 令牌 + SelectTreeDemo 5 区 + 测试 20/20；**实测补充诚实项**：Tree 一次程序化选择会双发同态 ItemCheckStatusChanged（显式 + 勾选框刷新）→ 面板桥接须去重否则外壳 Toggle 自反抵消；§18#7 半选父上报依赖 Tree 三态支持未落地（Tree 无半选表达）；单选打开定位高亮、键盘导航/滚动定位未做（§11 待评估） |
| v0.4 | 2026-09-06 | **默认形态定稿 = 无表头**：`ShowHeader` 默认 true→**false**（§5.1 视觉直通 Tree.RenderHeader）——弹出层纯树形内容，接近传统下拉树；需要列头语义时显式置 true。同步：默认值测试断言、模板装配回归改走默认形态、Demo 区 1/区 5 收敛单列内容列（编码列移除，仅区 2 附带列演示编码参与匹配） |
| v0.5 | 2026-09-06 | **修正 v0.4 一刀切 → 表头自适应**：`ShowHeader` 改 `bool?`，默认 **null = 自动**——可见列数 ≥2（多列列头语义 + 多选勾选列保留表头全选入口）显示表头；单内容列隐藏（传统下拉树形态）；显式 true/false 覆盖（判定在勾选列托管后按 Columns.Count）。Demo 区 1 恢复双列演示自动表头、区 2/5 单列演示无表头传统形态；新增 `Auto_Header_Follows_Visible_Column_Count` 回归 |
| v0.6 | 2026-09-06 | **G1/G2 收尾作结**：§20 四项后续待办逐条落档——Tree 半选三态（另立 Av.Tree 状态模型升级专项，§18#7 语义保留待兑现）、单选定位高亮与面板键盘导航（v1 不做，入 §15#9/#10）、Tree 懒加载评估（作结=范围外，§15#1）；§11 键盘表降级为规划契约并加实现状态注记；Av.Tree.md §6.2 半选夸大描述同步诚实化（实现无三态） |
| v0.7 | 2026-09-19 | **选择约束与节点禁用收口（配套 Av.Tree 同批增强）**：① 面板新增直通属性 `ConstrainedSelectionType` / `MaxSelectionCount` / `SelectableSpecificLevel` / `IsSelectableMember` / `SelectablePredicate`（新增 §9.1 能力对照表）；② **修正冲突判定缺陷**——原 `cascadeConflict = !IsMultiSelect && SelectionMode != Independent` 把 Constrained 也强制改回 Independent，导致"单选 + 只能选末级（LeafNodesOnly）"失效，现收窄为仅 Cascading 冲突；③ 文档补 §15#11/#12 两条边界（禁用值的复勾口径、禁用行点击不下发命令）；测试 Av.SelectTree 27/27（新增 7 项：透传 / 默认值 / 单选保留 Constrained / Cascading 冲突 / 置灰+点击退化 / 未禁用叶仍可选） |

---

## 20. 下一步行动（G2.1 → G2.2/G2.3 → 后续）

- [x] §18 决策点（1–8）评审定稿（2026-09-05）
- [x] G2.2：Av.SelectTree 面板骨架（2026-09-05 完成：项目 + sln + 数据直通/检索保树子集/选择桥接 + Av.SelectTree.Tests 20/20，注记见组件开发后续计划.md Task G2.2）
- [x] G2.3：检索过滤完整 + 主题令牌 selecttree.toml + Demo 5 区 + 路由（2026-09-05 完成，注记见 Task G2.3）
- [x] v0.4/v0.5：表头默认形态两轮定稿——ShowHeader → `bool?` 默认 null=自动表头（2026-09-06，代码/契约/注记同步，见 §19 + 计划 Task G2.3 回填注记）
- [x] 收尾作结（2026-09-06，处置结论入 §15#9/#10、§11 注记、§19 v0.6）：
  - **Tree 半选三态 → §18#7 半选父上报 = 不做，另立 Av.Tree 状态模型升级专项**（Tree 无半选表达：级联向上仅全选/全不选，UpdateParentSelectionState 部分选中父保持当前态，2026-09-05 G2.3 实测确认）；§18#7"半选也上报"语义保留，待 Tree 状态模型升级（bool→bool?）后兑现
  - **单选打开定位高亮当前值行 = v1 不做**（Tree 无定位/ScrollIntoView 能力，入 §15#9）
  - **面板键盘导航/滚动定位（§11）= v1 不做**（Tree 无内建键盘语义，§11 降为规划契约并加实现状态注记，入 §15#10）
  - **Tree 懒加载评估（§15#1）= 作结 v1 范围外**（§18#8 已定非目标；真实业务需要懒加载树检索时另立 Tree 懒加载专项）
