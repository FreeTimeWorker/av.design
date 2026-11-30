# 状态、占位与布局装饰

> 何时看这份：要在界面上表达"进行中 / 加载中 / 没数据 / 状态标记"，或需要分隔线与统一间距时。
> 涉及组件：`AvProgress`、`AvSkeleton`、`AvEmpty`、`AvTag`、`AvBadge`、`AvAvatar`、`AvDivider`、`AvSpace`

命名空间统一 `xmlns:av="https://av.design/ui"`（引导与主题见 `01-setup-and-conventions.md`）。

## 一、怎么选（选型）

| 需求 | 用哪个 | 一句话 |
|---|---|---|
| 已知百分比的进度（上传、导入、校验通过率） | `AvProgress` | `Value`/`Max` 驱动，线性或环形，四种语义色 |
| "忙，但不知道进行到哪" | `AvLoading` / `AvLoadingOverlay`（加载指示器，见对应分册） | `AvProgress` **没有**不确定态，别绕 |
| 列表 / 详情首屏加载，想少抖动 | `AvSkeleton` | 灰块占位，`IsLoading` 绑业务加载标志 |
| 查不到数据 / 加载失败 / 无权限 | `AvEmpty` | 图标 + 描述 + 引导操作三件套 |
| 状态、分类、筛选条件等文字标记 | `AvTag` | 文字胶囊，三变体 + 任意色 + 可关闭 |
| 图标 / 按钮上的未读数、红点 | `AvBadge` | 包裹宿主，或 `AvBadge.OnHost` 附加属性 |
| 用户 / 组织头像 | `AvAvatar` | 图片 / 首字（同名同色）/ 图标 |
| 内容分区、表单分段标题 | `AvDivider` | 一条线，可带文字与位置 |
| 多元素统一间距、换行、分隔符 | `AvSpace` | 间距四档 + `Wrap` + `Split` |

### `AvTag` / `AvBadge` / `AvAvatar` 三者别用错

| | 形态 | 装什么 | 关键开关 |
|---|---|---|---|
| `AvTag` | 独立胶囊，自己占位 | "已完成"、"测试环境" | `Variant`、`Color`、`Size`、`IsClosable` |
| `AvBadge` | 贴在别的控件右上角（可包裹） | 数字、`99+`、红点 | `Value`、`Max`、`Dot`、`Offset` |
| `AvAvatar` | 独立方 / 圆块，自己占位 | 图片、首字、图标 | `Source`、`Icon`、`Text`、`Shape`、`Size` |

- 平铺在布局里的状态标记 → `AvTag`；叠在其它控件角上 → `AvBadge`。
- `AvBadge` 只适合小角标（尺寸由令牌固定），放不下长文本；长文本用 `AvTag`。
- `AvAvatar.Text` 只显示**首字符**，不是用来放姓名文本的。

### `AvDivider` / `AvSpace` / `StackPanel` 分工

| 需求 | 用哪个 |
|---|---|
| 需要一条**可见的线** | `AvDivider` |
| 只要间距，不要线 | `AvSpace`（`Size` 四档）或原生 `StackPanel` 的 `Spacing` |
| 元素之间要分隔符（竖线、斜杠、图标） | `AvSpace Split` |
| 一行放不下要自动换行 | `AvSpace Wrap="True"` |
| 两三个元素固定纵排，不换行也不要分隔符 | `StackPanel`（少一层容器，更直接） |

## 二、`AvProgress`

**要点**：确定型进度反馈。两种形态（`Line` / `Circle`）、三档尺寸、四种语义色；百分比由 `Value / Max` 归一化并钳制到 0~100。**没有不确定进度态**（无 `IsIndeterminate` 之类成员，要转圈请用 `AvLoading`）。

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Value` | `double` | `0` | 当前值 |
| `Max` | `double` | `100` | 最大值；`Max ≤ 0` 时百分比按 0（不会除零报错） |
| `Type` | `ProgressType` | `Line` | 形态：线性 / 环形 |
| `Size` | `ProgressSize` | `MD` | 档位：线性=轨道高（6/8/12），环形=直径（60/80/120） |
| `Status` | `ProgressStatus` | `Active` | 语义色（进行中 / 成功 / 警告 / 错误） |
| `ShowText` | `bool` | `true` | 是否显示进度文本 |
| `Format` | `string` | `"{0:F0}%"` | 文本格式串：`{0}`=百分比数字、`{1}`=当前值、`{2}`=最大值 |
| `StrokeWidth` | `double` | `6` | **只作用于环形**（圆环线宽） |
| `Percent` | `double` | 只读 | 归一化后的 0~100 百分比 |
| `PercentText` | `string` | 只读 | 按 `Format` 生成的显示文本 |

**枚举**

- `ProgressType`：`Line`（线性）/ `Circle`（环形，卡片、仪表场景）。**只有这两种**，没有仪表盘 / 分段条等其它形态。
- `ProgressSize`：`SM` / `MD` / `LG`。
- `ProgressStatus`：`Active`（进行中，主色）/ `Success`（已完成、通过）/ `Warning`（部分失败、需关注）/ `Error`（失败）。

**伪类**：`:type-line`、`:type-circle`、`:size-sm|md|lg`、`:status-active|success|warning|error`。

**示例**

```xml
<StackPanel Spacing="12">
  <!-- 线性：需要父容器给出可用宽度（或显式 Width） -->
  <av:AvProgress Value="{Binding Uploaded}" Max="{Binding Total}"/>

  <!-- 环形：直径由 Size 档位决定，百分比显示在圆心 -->
  <av:AvProgress Type="Circle" Size="LG" Value="72" Max="100"/>

  <!-- 语义状态 -->
  <av:AvProgress Value="100" Max="100" Status="Success"/>
  <av:AvProgress Value="100" Max="100" Status="Error" ShowText="False"/>

  <!-- 自定义文本：格式串以 { 开头时必须写 {}{...} 转义，否则被当成标记扩展 -->
  <av:AvProgress Value="3" Max="10" Format="{}{1}/{2}（{0:F1}%）"/>
</StackPanel>
```

VM 侧：`Uploaded`（`double`）、`Total`（`double`）。进度推进只改业务值，组件自己重算百分比。

**坑**

- **无不确定进度**：只有确定型。要"加载中转圈"用 `AvLoading`；用定时器递增 `Value` 模拟是下策。
- 线形**不会自动撑满窗口**：它的宽度 = 父容器给的可用宽度，放进纵向 `StackPanel` / `Grid` 单元格会横拉，放进横向 `StackPanel` 就只剩内容宽度 → 需要时显式给 `Width`。
- 线形的**粗细由 `Size` 档位决定**，`StrokeWidth` 改不动它（那份属性只喂环形）；要更粗改 `Size`。
- `Format` 为非法串（如缺右括号）时**静默回退**成默认 `"{0:F0}%"`，不抛异常 —— 显示不对时先怀疑格式串。
- `Warning` 状态只换**填充色**，进度文本仍是默认文字色（成功 / 失败才有对应的文本色），不要以为是样式没生效。
- 环形的百分比文本画在圆内中心，与圆环重叠是设计意图；`ShowText="False"` 才隐藏。
- 组件未内置无障碍名称，需要读屏播报时自行设 `AutomationProperties.Name`。

**常用令牌**：`Av.Brush.Progress.TrackBg` / `TrackFill` / `TrackFillSuccess|Warning|Error`、`CircleTrackBg` / `CircleTrackFill*`、`TextFg` / `TextFgSuccess|Error`；`Av.Double.Progress.TrackHeight*`、`CircleDiameter*`；`Av.Corner.Progress.Track`。

## 三、`AvSkeleton`

**要点**：一块静态灰色占位（可圆形），用 `IsLoading` 控制自身显隐；它**不接管真实内容**，也不做"骨架 ↔ 内容"自动切换 —— 真实内容的显隐由你自己控制。

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `IsLoading` | `bool` | `true` | 为 `true` 时显示骨架；绑定业务加载标志 |
| `IsCircle` | `bool` | `false` | 圆形占位（头像 / 图标位） |
| `IsAnimated` | `bool` | `true` | 亮色 / 暗色两档灰底切换（见坑） |
| `Rows` | `int` | `1` | 占位行数 —— **当前主题未使用，无渲染效果**（源码核实） |

**伪类**：`:loading`、`:circle`、`:animated`。

**示例**

```xml
<!-- 多行文本骨架：一行一个控件 -->
<StackPanel Spacing="8">
  <av:AvSkeleton Width="200" Height="20"/>
  <av:AvSkeleton Width="160" Height="16"/>
  <av:AvSkeleton Width="120" Height="16"/>
</StackPanel>

<!-- 头像位骨架：宽高相同才是正圆 -->
<av:AvSkeleton IsCircle="True" Width="48" Height="48"/>

<!-- 加载完成与真实内容互换：骨架自己藏起来，真实内容自己藏起来 -->
<av:AvSkeleton IsLoading="{Binding IsBusy}" Width="200" Height="20"/>
<StackPanel IsVisible="{Binding !IsBusy}" Spacing="4">
  <TextBlock Text="{Binding Title}" FontSize="16"/>
  <TextBlock Text="{Binding Summary}" FontSize="13"/>
</StackPanel>
```

VM 侧：`IsBusy`（`bool`）。

**坑**

- `Rows` **没有视觉效果**：模板只有单块占位，`Rows` 既无变更处理也不参与模板（源码核实，未做运行时截图验证）。要 N 行就摆 N 个 `AvSkeleton`，行距用父容器 `Spacing`。
- `IsLoading="False"` 时控件整体 `IsVisible=false`（同时 `Opacity=0`），**不占位、不留高度** → 想避免布局跳动，就让骨架与真实内容尺寸接近，并提前把容器高度定下来。
- 不给 `Width`/`Height` 时最小 20×8，且在纵向 `StackPanel` 里会横向拉满 —— 模拟"长短行"必须显式给 `Width`。
- `IsAnimated` 只是"换一档灰色底"（`Av.Brush.Skeleton.Bg` ↔ `BgAnimated`），是**静态变色**，不是平滑扫光动画（源码核实）；关掉动画得到静止灰块。
- 它没有内容槽，也**不承接子元素**。骨架 + 真实内容要并列写两份并按标志切换 `IsVisible`。

**常用令牌**：`Av.Brush.Skeleton.Bg`、`Av.Brush.Skeleton.BgAnimated`、`Av.Corner.Skeleton`。

## 四、`AvEmpty`

**要点**：空状态占位（ContentControl）。`Icon` 是对象槽（emoji 字形 / `Geometry` / 任意控件），`Description` 是图标下方一行提示，`Content` 槽放引导操作（按钮等）。图标 / 描述颜色走令牌，自动跟随明暗主题。

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Description` | `string?` | `null` | 描述文字；为空时切到 `:no-description` |
| `Icon` | `object?` | `null` | 图标：字形字符串（模板按 48 号呈现）、`Geometry` 或任意控件 |
| `Content` | `object?` | `null`（继承 `ContentControl`） | 引导操作区（按钮组 / 富文本说明），XAML 里可直接写子元素 |

**伪类**：`:has-description`、`:no-description`。

**示例**

```xml
<!-- 最简：图标 + 描述 -->
<av:AvEmpty Description="暂无数据" Icon="📭"/>

<!-- 图标自管尺寸/颜色（推荐用 Path 或 TextBlock 精确控制） -->
<av:AvEmpty Description="暂无搜索结果">
  <av:AvEmpty.Icon>
    <Path Data="M15.5 14h-.79l-.28-.27C15.41 12.59 16 11.11 16 9.5 16 5.91 13.09 3 9.5 3S3 5.91 3 9.5 5.91 16 9.5 16c1.61 0 3.09-.59 4.23-1.57l.27.28v.79l5 4.99L20.49 19l-4.99-5z"
          Width="48" Height="48" Stretch="Uniform"
          Fill="{DynamicResource Av.Brush.Empty.Icon}"/>
  </av:AvEmpty.Icon>
</av:AvEmpty>

<!-- 多行描述：Description 里嵌换行符 -->
<av:AvEmpty Description="第一行：暂无订单记录&#10;第二行：完成下单后展示明细"/>

<!-- 长文案 / 富文本 + 引导操作：都放进内容槽 -->
<av:AvEmpty>
  <av:AvEmpty.Icon>
    <TextBlock Text="🗂️" FontSize="48" HorizontalAlignment="Center"/>
  </av:AvEmpty.Icon>
  <StackPanel MaxWidth="420" Spacing="8">
    <TextBlock Text="暂无项目数据" FontSize="14" FontWeight="SemiBold"
               TextAlignment="Center" HorizontalAlignment="Center"/>
    <TextBlock Text="这是一段较长的空状态说明，放在内容槽里可自动换行。"
               FontSize="13" TextWrapping="Wrap" TextAlignment="Center"
               Foreground="{DynamicResource Av.Brush.Empty.Description}"/>
    <av:AvSpace Size="SM" HorizontalAlignment="Center">
      <av:AvButton Content="刷新" Command="{Binding RefreshCommand}"/>
      <av:AvButton Content="新建" Command="{Binding CreateCommand}" Variant="Primary"/>
    </av:AvSpace>
  </StackPanel>
</av:AvEmpty>
```

**坑**

- `Description` 是**纯文本单行**渲染，不自动换行；要换行用 `&#10;`，要富文本 / 自动换行就把内容放进 `Content` 槽（`TextBlock TextWrapping="Wrap"`）。
- `Description` 为空**不会收紧间距**：图标与内容槽之间仍有一个固定间隔（`:no-description` 只切伪类，主题未隐藏该行）→ 只给图标又想紧凑，就自己包一层布局。
- 只给 `Icon` 不给 `Description` 时不会报错，但读屏用户拿不到任何信息 —— 空状态至少要有一句文字。
- 组件默认 `HorizontalAlignment`/`VerticalAlignment` 都是 `Center`：**它不会撑满容器**，在受限宽度（如 280 宽的卡片）里也能保持居中；反过来，若你希望它拉满父容器，要显式覆盖对齐。
- 图标区的 48 号字 / 描述 14 号字 / 内部 16 间距是模板字面量，**没有令牌化**（源码核实）→ 想让空状态整体缩放（如移动端）只能自己传 `TextBlock`/`Path` 控制尺寸。
- 组件 `Focusable=false`，键盘不落焦：Tab / 方向键 / Enter 都不响应；键盘交互全在内容槽里的实际控件上。
- 传字符串图标（如 `Icon="📭"`）由模板统一按 48 号呈现；要别的尺寸就传 `TextBlock` / `Path`。

**常用令牌**：`Av.Brush.Empty.Icon`、`Av.Brush.Empty.Description`。

## 五、`AvTag`

**要点**：轻量内容标记（状态 / 分类 / 筛选）。`Variant` 决定底色与边框的组合方式，`Color` 是覆盖色（给了就按变体合成彩色外观），`IsClosable` 提供可聚焦关闭按钮 + `Closed` 路由事件。

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Content` | `object?` | `null` | 标签内容（文本或任意内容）；为 `null` 时是空胶囊（仍占位） |
| `Variant` | `TagVariant` | `Solid` | 视觉变体：`Solid` / `Outline` / `Soft` |
| `Color` | `IBrush?` | `null` | 覆盖色。`null` → 主题默认外观；非 `null` → 按变体合成 |
| `Size` | `TagSize` | `MD` | 档位：`XS` / `SM` / `MD` / `LG` |
| `IsClosable` | `bool` | `false` | 显示关闭按钮（可 Tab 聚焦，Enter / Space / 点击触发 `Closed`） |

**事件**：`Closed`（`EventHandler<RoutedEventArgs>`，Bubble）。

**枚举**

`TagVariant`（默认 `Solid`）：

| 取值 | 外观 | 语义 | 怎么选 |
|---|---|---|---|
| `Solid` | 实底 | 主题默认主色实底 + 白字；给 `Color` 时底色 = `Color`，文字按亮度自动切白 / 深 | 需要"最重"的强调（当前步骤、重要标记） |
| `Outline` | 描边 | 透明底 + 边框与同色文字 | 次要标记、只读属性、可点击筛选（未选中态） |
| `Soft` | 淡底 | `Color` 以 12% 透明度合成底色、40% 做描边、文字用 `Color` 原样 | **表格状态列首选**：不抢眼但颜色可辨 |

`TagSize`（默认 `MD`）：

| 取值 | 高度 | 字号 | 水平内边距 |
|---|---|---|---|
| `XS` | 18 | 11 | 6 |
| `SM` | 22 | 12 | 8 |
| `MD` | 26 | 13 | 10 |
| `LG` | 32 | 15 | 12 |

**伪类**：`:size-xs|sm|md|lg`、`:variant-solid|outline|soft`、`:closable`、`:has-color`。

**示例**

```xml
<!-- 默认：Solid 主色实底 -->
<av:AvTag Content="进行中"/>

<!-- 状态色标签：Soft + 语义色（表格状态列的标准写法） -->
<av:AvTag Content="已完成" Variant="Soft" Color="{DynamicResource Av.Brush.Success.500}"/>
<av:AvTag Content="待审核" Variant="Soft" Color="{DynamicResource Av.Brush.Warning.500}"/>
<av:AvTag Content="已驳回" Variant="Soft" Color="{DynamicResource Av.Brush.Error.500}"/>
<av:AvTag Content="草稿"   Variant="Outline" Color="{DynamicResource Av.Brush.Neutral.500}"/>

<!-- 尺寸 -->
<av:AvTag Content="XS" Size="XS"/>
<av:AvTag Content="LG" Size="LG"/>

<!-- 可关闭（默认会把自己从界面上移除，见坑） -->
<av:AvTag Content="可删除" IsClosable="True" Closed="OnTagClosed"/>

<!-- 复杂内容：用显式元素语法 -->
<av:AvTag>
  <av:AvTag.Content>
    <StackPanel Orientation="Horizontal" Spacing="4">
      <TextBlock Text="★" FontSize="11"/>
      <TextBlock Text="收藏" FontSize="13"/>
    </StackPanel>
  </av:AvTag.Content>
</av:AvTag>
```

关闭事件（接管移除时机时照抄）：

```csharp
using Avalonia.Interactivity;

private void OnTagClosed(object? sender, RoutedEventArgs e)
{
    e.Handled = true;                 // 接管：不做自动移除，自己改数据源
    if (sender is AvTag tag && tag.DataContext is TagItemVm item)
    {
        ViewModel.Tags.Remove(item);  // 数据源与界面一起收敛
    }
}
```

VM 侧：`Tags`（`ObservableCollection<TagItemVm>`）、`RefreshCommand` / `CreateCommand`（`ICommand`）。

**坑**

- `Color` 是**任意画刷覆盖**，没有语义枚举：状态色要自己给 `Av.Brush.<Primary|Success|Warning|Error|Neutral>.500`。库内**没有独立 `Info` 调色板**（`Av.Brush.Info.*` 不存在）→ 信息色要么用 `Primary`，要么写字面值如 `Color="#13C2C2"`。
- `Color` 传**非纯色画刷**（渐变等）时，`Soft` 无法做透明度合成 → 退化成实底观感。要淡底就传纯色 / 主题色。
- `Closed` 的**默认行为是自动移除**：控件会尝试把自己从逻辑父级（`Panel` / `ContentControl` / `ContentPresenter`）摘掉，摘不掉就 `IsVisible=false`。数据源驱动的列表里，这种移除**只改界面不改数据源** → 一定 `e.Handled = true` 自己处理，否则界面与数据不一致。
- 标签主体 `Focusable=false`，不进 Tab 链；只有 `IsClosable="True"` 时的关闭按钮可聚焦。别把"可点标签"做成 `AvTag` + 点击事件，那要套 `AvButton`。
- 标签不会自己换行 / 不提供间距：一排标签用 `AvSpace`（`Wrap="True"`）或 `WrapPanel` 排版。

**常用令牌**：`Av.Brush.Tag.Solid.Fill` / `Solid.Check` / `Background` / `Border` / `Foreground` / `Close.Icon`；`Av.Double.Tag.Height*` / `FontSize*` / `PaddingH*` / `Gap*` / `Close.Icon*`；`Av.Corner.Tag.Corner`；`Av.Thickness.Tag.Border`。

## 六、`AvBadge`

**要点**：角标 —— 数字、`99+` 或纯红点，贴在宿主右上角。两种用法：**包裹用法**（`AvBadge` 包住内容，徽标叠在内容右上角）与 **`OnHost` 附加属性用法**（把徽标挂到任意已有控件的右上角，不改宿主视觉树、不影响宿主布局）。

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Value` | `object?` | `null` | 徽标内容；数值且 `> Max` → 显示 `"{Max}+"`；`null` / 空串 → 隐藏（数字 `0` 正常显示） |
| `Max` | `int` | `99` | 数值上限；`Max < 1` 按 1 处理 |
| `Dot` | `bool` | `false` | 纯圆点模式（忽略 `Value` / `Max`），直径由令牌决定 |
| `Color` | `IBrush?` | `null` | 底色覆盖；`null` → 主题主色底 + 白字（**默认不是红色**） |
| `Offset` | `Point` | `(0,0)` | 相对宿主右上角锚点的偏移（正 X 右、正 Y 下）；默认半身外溢 |
| `DisplayText` | `string` | 只读 | 派生显示文本 |
| `IsEmpty` | `bool` | 只读 | 是否空态（空态时徽标本体隐藏） |

**`OnHost` 附加属性**（挂在**宿主**上，值即徽标内容）：

| 附加属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `AvBadge.OnHost` | `object?` | `null` | 启用开关 + 徽标内容；设 `null` 卸载徽标 |
| `AvBadge.HostMax` | `int` | `99` | 等价 `Max` |
| `AvBadge.HostDot` | `bool` | `false` | 等价 `Dot` |
| `AvBadge.HostColor` | `IBrush?` | `null` | 等价 `Color` |
| `AvBadge.HostOffset` | `Point` | `(0,0)` | 等价 `Offset` |

**伪类**：`:dot`、`:has-value`、`:has-color`。

**显示规则**（`Max` 默认 99）

| `Value` | 显示 |
|---|---|
| `5` | `5` |
| `0` | `0`（`0` 不是空态） |
| `105`（`Max=99`） | `99+` |
| `105`（`Max=10`） | `10+` |
| `1`（`Max=0`） | `1+`（`Max < 1` 按 1 处理） |
| `"1.5"` | `1.5`（小数原样，仅超限才截断） |
| `-5` | `-5`（负数不参与截断） |
| `null` / `""` | 隐藏 |
| 任意 + `Dot="True"` | 纯圆点 |

**示例**

```xml
<!-- ① 包裹用法 -->
<av:AvBadge Value="{Binding CartCount}" Max="99" VerticalAlignment="Center">
  <av:AvButton Content="购物车"/>
</av:AvBadge>

<!-- 红色角标 / 纯红点 -->
<av:AvBadge Value="{Binding Unread}" Color="{DynamicResource Av.Brush.Error.500}" VerticalAlignment="Center">
  <av:AvButton Content="消息"/>
</av:AvBadge>
<av:AvBadge Value="5" Dot="True" Color="{DynamicResource Av.Brush.Error.500}" VerticalAlignment="Center">
  <av:AvButton Content="通知"/>
</av:AvBadge>

<!-- ② OnHost 用法：徽标挂到宿主右上角，不动宿主布局 -->
<av:AvButton Content="消息"
             av:AvBadge.OnHost="{Binding Unread}"
             av:AvBadge.HostMax="99"
             av:AvBadge.HostColor="{DynamicResource Av.Brush.Error.500}"/>

<TextBlock Text="通知中心" FontSize="16" FontWeight="SemiBold"
           av:AvBadge.OnHost="{Binding Unread}"
           av:AvBadge.HostDot="{Binding OnlyDot}"/>

<!-- 微调位置：X 正向右、Y 正向下 -->
<av:AvButton Content="设置" av:AvBadge.OnHost="3" av:AvBadge.HostOffset="4,-2"/>
```

VM 侧：`CartCount`（`int`）、`Unread`（`object?`，可为 `int` / `null`）、`OnlyDot`（`bool`）。

**坑**

- **默认底色是主题主色，不是红**：Ant Design 的"红徽标"在这里要显式给 `Color`（惯例是 `Av.Brush.Error.500`）。
- 包裹用法里，`AvBadge` 的 `Content` 是被标记的东西；`Value` 才是角标数字 —— 别把数字写进内容。
- `OnHost` 模式的配置只能走 `Host*` 附加属性。证据：`Max` / `Dot` / `Color` / `Offset` 是 `AvBadge` 的**实例属性**（`AvaloniaProperty.Register`），而 `HostMax` / `HostDot` / `HostColor` / `HostOffset` 是 `RegisterAttached`；附加出来的徽标是新建的独立实例，其属性值只在创建 / 更新时从 `Host*` 读取。所以在宿主那一行写 `Max="5"` 这类属性：宿主没有同名属性时**编译不过**（如 `TextBlock`、`AvButton`），宿主恰好有同名属性时也只是改了宿主自己的属性，对徽标毫无影响。
- `OnHost` 的宿主必须是 `Control`；宿主还没进可视树时挂载会延后到挂载之后自动补挂（不用自己找时机），宿主移出可视树会卸载、回到树上自动挂回。
- **命中测试分模式**（源码核实，两处证据不同）：
  - `OnHost` 附加模式：徽标实例 `IsHitTestVisible=false` + `Focusable=false`（`AvBadge.Attached.cs` 的 `CreateBadge`）→ 点徽标 = 点宿主，徽标本身不响应点击。
  - 包裹模式：**没有**关掉命中测试（`AvBadge.cs` 构造只设 `Focusable=false`）→ `AvBadge` 作为普通控件参与命中测试，被包裹的内容（如里面的 `AvButton`）照常可点。（半身外溢部分的命中行为未核实，别据此判断边界外的点击去向。）
- 徽标**不是交互控件**：`Focusable=false`（两种模式都是）、`Value` 是复杂对象时只按 `ToString()` 显示，不支持内容模板 —— 要自定义内容就用包裹用法。
- 挂载 / 卸载**无动画**（瞬时出现 / 消失）。
- `Value` 为 `null` 或空串时徽标整体隐藏（不会留个空圈），所以"未读数清零就自动消失"是天然行为，不用自己加 `IsVisible` 判断。

**常用令牌**：`Av.Brush.Badge.Fill` / `Check` / `Dot.Fill` / `Border`；`Av.Double.Badge.Height` / `FontSize` / `Dot.Size` / `PaddingX`；`Av.Corner.Badge.Corner`。

## 七、`AvAvatar`

**要点**：头像。三种内容模式，优先级 **`Source`（图片） > `Icon`（几何图标） > `Text`（首字）**，同时给多个只有最高优先级的生效。`Shape` 决定圆 / 方，`Size` 联动手径、字号与图标尺寸。

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Source` | `IImage?` | `null` | 图片头像（`UniformToFill` 填满并按形状裁剪），优先级最高 |
| `Icon` | `Geometry?` | `null` | 图标头像（`Source` 为 `null` 时生效），填充色走 `Av.Brush.Avatar.Icon` |
| `Text` | `object?` | `null` | 文字头像；取 `Text.ToString()` 的**首字符**，底色按文本哈希取内置 9 色板 |
| `Size` | `AvatarSize` | `MD` | 档位：`XS`(24) / `SM`(32) / `MD`(40) / `LG`(48) |
| `Shape` | `AvatarShape` | `Circle` | 形状：`Circle`（正圆）/ `Square`（圆角方形） |
| `Color` | `IBrush?` | `null` | 底色覆盖；文字色按亮度自动判定 |

**伪类**：`:size-xs|sm|md|lg`、`:shape-circle|shape-square`、`:has-source`、`:has-icon`、`:has-text`、`:has-color`。

**示例**

```xml
<UserControl.Resources>
  <StreamGeometry x:Key="IconUser">M12,4 A4,4 0 1 1 8,8 A4,4 0 0 1 12,4 M12,14 C15.3,14 20,15.7 20,19 L20,20 L4,20 L4,19 C4,15.7 8.7,14 12,14</StreamGeometry>
</UserControl.Resources>

<StackPanel Orientation="Horizontal" Spacing="12">
  <!-- 图片（VM: public IImage? UserPhoto { get; }） -->
  <av:AvAvatar Source="{Binding UserPhoto}" Size="LG"/>
  <av:AvAvatar Source="/Assets/avatar.png" Shape="Square"/>

  <!-- 首字：显示"张"，底色按"张三"哈希取色（同名同色） -->
  <av:AvAvatar Text="张三"/>
  <av:AvAvatar Text="李四" Shape="Square" Size="SM"/>

  <!-- 固定底色（覆盖哈希色板；文字色自动适配） -->
  <av:AvAvatar Text="王五" Color="#0958D9"/>
  <av:AvAvatar Text="赵六" Color="{DynamicResource Av.Brush.Primary.500}"/>

  <!-- 图标头像 -->
  <av:AvAvatar Icon="{StaticResource IconUser}" Size="LG"/>
</StackPanel>
```

**坑**

- 优先级固定：给了 `Source` 时 `Icon` / `Text` 被忽略（不会叠字，也不会回退）→ "图片加载失败自动回退到首字"**不是组件行为**，要自己判断后改绑 `Text`。
- `Text` 只取**首个 UTF-16 code unit**："张三" → "张"；双字节 emoji 会被截半 → emoji 头像请用 `Icon`。
- `Text` 的底色是确定性哈希色板（内置 9 色，同名同色、跨进程稳定），且**不随明暗主题切换**；需要随主题变化的底色就给 `Color` 传主题色令牌，或干脆统一用 `Av.Brush` 主色。
- `Color` 只覆盖底色；文字色由亮度自动决定（亮底深字 / 暗底白字），**没有单独指定文字色的属性**。
- `Shape="Square"` 的圆角来自 `Av.Corner.Avatar.Corner`（默认 6），不能逐实例改圆角（要改走令牌，影响全局）。
- 图片是 `UniformToFill`：比例不符时**裁掉边缘**而不是拉伸变形 —— 人脸居中的人像图效果最好。
- 纯展示控件（`Focusable=false`）：没有点击、上传、裁剪行为；要"点头像进个人页"就外面套 `AvButton`（或挂 `PointerPressed`）。

**常用令牌**：`Av.Brush.Avatar.Background` / `Check` / `Foreground` / `Icon`；`Av.Double.Avatar.Size*` / `FontSize*` / `IconSize*`；`Av.Corner.Avatar.Corner`。

## 八、`AvDivider`

**要点**：分割线（`TemplatedControl`）。`Content` 为 `null` 时是一条贯穿线（与 `ContentPosition` 无关）；非 `null`（含空串）时进入"内容模式"——线被切成两段，切法由 `ContentPosition` 决定：`Left` / `Right` 是"固定短线段（`Av.Double.Divider.Content.ShortLength`，默认 24）+ 内容 + 占满剩余的长线段"，`Center`（默认）是**两侧等分**（各占剩余空间的一半，没有短线段）。`Orientation="Vertical"` 用于工具栏 / 内联文本分隔。

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Orientation` | `DividerOrientation` | `Horizontal` | `Horizontal` / `Vertical` |
| `Content` | `object?` | `null` | `null` → 单条贯穿线；非 `null` → 内容模式（文字或任意控件） |
| `ContentPosition` | `DividerContentPosition` | `Center` | `Left` / `Center` / `Right`；`Center` = 两侧等分，`Left`/`Right` = 一侧固定短线段（默认 24）；`Vertical` 时 `Left`↔上、`Right`↔下 |
| `Variant` | `DividerVariant` | `Solid` | `Solid` / `Dashed` / `Dotted`（只改虚线呈现，不影响布局，三种线型同色） |

**伪类**：`:orientation-horizontal|vertical`、`:position-left|center|right`、`:variant-solid|dashed|dotted`、`:has-content`。

**示例**

```xml
<!-- 单条贯穿线（上下留白由父容器 Spacing / Margin 给） -->
<av:AvDivider/>

<!-- 表单分段标题 -->
<av:AvDivider Content="基础信息"/>
<av:AvDivider Content="必填项" ContentPosition="Left"/>
<av:AvDivider Content="可选（虚线）" Variant="Dashed"/>

<!-- 工具栏竖线：横向 StackPanel 内默认纵向 Stretch，与按钮同高 -->
<StackPanel Orientation="Horizontal" Spacing="8">
  <av:AvButton Content="保存" Variant="Primary"/>
  <av:AvDivider Orientation="Vertical"/>
  <av:AvButton Content="取消" Variant="Text"/>
</StackPanel>

<!-- 内联文本分隔（父容器 Auto 高度时靠 MinHeight=16 保底） -->
<StackPanel Orientation="Horizontal" Spacing="8">
  <TextBlock Text="左侧" FontSize="12"/>
  <av:AvDivider Orientation="Vertical"/>
  <TextBlock Text="右侧" FontSize="12"/>
</StackPanel>

<!-- 内容放任意控件 -->
<av:AvDivider>
  <av:AvDivider.Content>
    <TextBlock Text="更多操作"/>
  </av:AvDivider.Content>
</av:AvDivider>
```

**坑**

- **`Content=""` 也算内容模式**（会出现两段线 + 中间间隔），要单条贯穿线就让 `Content` 保持不写（`null`）。
- 组件**自己不带外边距**：横向分割线的可见高度就是线本体，放在密排容器里会紧贴相邻元素 → 上下留白用父容器 `Spacing`/`Margin`。
- 竖线的"高"来自父容器：父容器是 `Stretch`（横向 `StackPanel` / 工具栏）时与最高子项同高；父容器是 Auto（内联文本）时只有最小高度 16 保底，不会塌陷成 0。
- `Variant` 只改虚线样式，**不改颜色**：三种线型共用同一条线色令牌。
- 虚线 / 点线的疏密**不可配**（`2,2` / `0.1,2` 是结构参数，不在令牌流里）。
- 内容区的颜色 / 字号只作用于**字符串内容**；放自定义控件时外观由控件自己的样式说了算。
- 纯视觉控件：`Focusable=false` 不进 Tab 链，线段也不进读屏；`Content` 是字符串时会作为无障碍名称。分割线纯静态、无动画。

**常用令牌**：`Av.Brush.Divider.Line.Bg`、`Av.Brush.Divider.Content.Foreground`；`Av.Double.Divider.Content.FontSize` / `Content.ShortLength` / `Vertical.MinHeight`；`Av.Thickness.Divider.Line` / `Divider.Content.Margin`。

## 九、`AvSpace`

**要点**：间距布局组件（`ItemsControl`）。为多个子元素提供统一间距（四档）、可选换行与元素间分隔符；同时支持声明式子元素与 `ItemsSource` + `ItemTemplate` 两种数据入口。

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Size` | `SpaceSize` | `MD` | 间距档位：`XS`(4) / `SM`(8) / `MD`(16) / `LG`(24) |
| `Direction` | `SpaceDirection` | `Horizontal` | 排列方向：`Horizontal` / `Vertical`（`Split` 在元素右侧 / 下方） |
| `Wrap` | `bool` | `false` | 是否换行；行间距 = 行内间距 = 当前档位值 |
| `Split` | `object?` | `null` | 元素之间的分隔符（`"\|"`、图标、任意对象）；**末项不显示** |
| `ItemsSource` / `ItemTemplate` | 继承自 `ItemsControl` | — | 数据驱动入口 |

**伪类**：`:direction-horizontal|vertical`、`:size-xs|sm|md|lg`、`:wrap`、`:has-split`。

**示例**

```xml
<!-- 按钮组：统一间距 -->
<av:AvSpace Size="MD">
  <av:AvButton Content="保存" Variant="Primary"/>
  <av:AvButton Content="取消"/>
  <av:AvButton Content="重置"/>
</av:AvSpace>

<!-- 带分隔符（末项自动不显示） -->
<av:AvSpace Size="SM" Split="|">
  <av:AvButton Content="保存" Variant="Primary"/>
  <av:AvButton Content="取消"/>
  <av:AvButton Content="重置"/>
</av:AvSpace>

<!-- 窄容器自动换行 -->
<av:AvSpace Wrap="True" Size="MD" MaxWidth="340" HorizontalAlignment="Left">
  <av:AvButton Content="新建"/>
  <av:AvButton Content="保存"/>
  <av:AvButton Content="另存为"/>
  <av:AvButton Content="打印"/>
</av:AvSpace>

<!-- 纵向排列（HorizontalAlignment 是给 AvSpace 自身的，避免占满整行） -->
<av:AvSpace Direction="Vertical" Size="SM" HorizontalAlignment="Left">
  <av:AvButton Content="保存草稿" Variant="Text"/>
  <av:AvButton Content="提交审核" Variant="Primary"/>
</av:AvSpace>

<!-- 数据驱动（VM: ObservableCollection<ActionVm> Actions，ActionVm 有 Name / Command） -->
<av:AvSpace ItemsSource="{Binding Actions}" Split="|" Size="MD">
  <av:AvSpace.ItemTemplate>
    <DataTemplate x:DataType="vm:ActionVm">
      <av:AvButton Content="{Binding Name}" Command="{Binding Command}"/>
    </DataTemplate>
  </av:AvSpace.ItemTemplate>
</av:AvSpace>
```

### `AvSpace` 与 `StackPanel` 的分工

| | `StackPanel` | `AvSpace` |
|---|---|---|
| 间距 | `Spacing`（任意值，但不受主题控制） | 四档**令牌化**间距（可在主题里统一覆盖） |
| 换行 | 不支持 | `Wrap="True"`（行间 = 行内） |
| 分隔符 | 自己插元素、自己判断末项 | `Split` 自动注入 + 末项自动隐藏 |
| 数据绑定 | 手写 | `ItemsSource` + `ItemTemplate` |
| 该选它的场景 | 三两个元素、纯方向排列、间距要精确任意值 | 间距要随主题统一调整、要换行、要分隔符、要绑集合 |

**坑**

- `Split` 传 **`Control` 实例**（如 `Path`）受 Avalonia **单父限制**：同一个实例只能有一个父级 → 元素超过 2 个（会产生多个间隙）时后续间隙会异常 / 空白。只有"元素 ≤ 2、只产生 1 个间隙"时安全；多元素的分隔符用 `string`（推荐），或自己在 `ItemTemplate` 里实现。
- **只有四档间距**，没有任意值属性：两档之间用近似档 + 子元素 `Margin` 微调；真要精确就改令牌（影响全局）。
- 换行需要**可用宽度**：`Wrap="True"` 放进无限宽容器（如横向 `ScrollViewer`）不会换行 → 给 `MaxWidth` 或固定宽度。
- 行间距不能单独调（恒等于行内间距）；要区分行间 / 行内，改用 `WrapPanel` + 子元素 `Margin`。
- 交叉轴对齐（**文档与源码不一致，不要依赖**）：`api/Av.Divider.md` 的 `AvSpacePanel` 说明称"交叉轴对齐取子元素自身默认对齐（Horizontal → `VerticalAlignment=Center`；Vertical → `HorizontalAlignment=Left`）"，但源码里**没有对应实现** —— `AvSpacePanel.ArrangeOverride` 只是把整行的交叉轴尺寸交给子元素（横向给 `ch = lineCrossExtent`、纵向给 `cw = lineCrossExtent`），面板自身不设任何对齐，主题里也没有 Alignment Setter。**结论：需要精确对齐就在子元素上显式写 `VerticalAlignment` / `HorizontalAlignment`，别指望自动居中 / 左对齐。**（该条待实测确认）
- 在纵向 `StackPanel` 里 `AvSpace` 会横向占满（自带的对齐是 Stretch）→ 想让按钮组紧凑左靠，给 `AvSpace` 设 `HorizontalAlignment="Left"`。
- 集合增删会重建条目容器，被移除的聚焦元素不会恢复焦点（走框架默认行为）。

**常用令牌**：`Av.Brush.Space.Split.TextFg`；`Av.Double.Space.SizeXS|SizeSM|SizeMD|SizeLG`、`Av.Double.Space.Split.Gap`。

## 十、组合套路

**1）列表 / 详情三态**（骨架 → 空态 → 数据），用 `Grid` 叠层 + 互斥布尔：

```xml
<Grid RowDefinitions="Auto,*">
  <av:AvDivider Content="项目列表" ContentPosition="Left" Grid.Row="0"/>

  <Grid Grid.Row="1">
    <StackPanel IsVisible="{Binding IsBusy}" Spacing="8" Margin="0,12,0,0">
      <av:AvSkeleton Width="240" Height="20"/>
      <av:AvSkeleton Width="180" Height="16"/>
    </StackPanel>

    <av:AvEmpty IsVisible="{Binding IsEmpty}" Description="暂无项目数据">
      <av:AvEmpty.Icon>
        <TextBlock Text="📦" FontSize="48" HorizontalAlignment="Center"/>
      </av:AvEmpty.Icon>
      <av:AvButton Content="新建项目" Variant="Primary" Command="{Binding CreateCommand}"/>
    </av:AvEmpty>

    <av:DataGrid IsVisible="{Binding HasData}" ItemsSource="{Binding Items}"/>
  </Grid>
</Grid>
```

VM 侧：`IsBusy` / `IsEmpty` / `HasData`（三个互斥 `bool`，或一个状态枚举 + 转换器）。

**2）卡片头**：头像 + 标题 + 状态标签 + 未读角标

```xml
<av:AvCard>
  <av:AvSpace Size="SM">
    <av:AvAvatar Text="{Binding OwnerName}" Size="SM"/>
    <TextBlock Text="{Binding Title}" FontWeight="SemiBold" VerticalAlignment="Center"/>
    <av:AvTag Content="{Binding StatusText}" Variant="Soft"
              Color="{DynamicResource Av.Brush.Success.500}"/>
    <TextBlock Text="消息" VerticalAlignment="Center"
               av:AvBadge.OnHost="{Binding Unread}"
               av:AvBadge.HostColor="{DynamicResource Av.Brush.Error.500}"/>
  </av:AvSpace>
</av:AvCard>
```

**3）表格状态列**：`AvTag Variant="Soft"` + 语义色（文案与画刷由 VM 或转换器按状态给出）。

**4）表单分段 + 底部操作**：

```xml
<StackPanel Spacing="16">
  <av:AvDivider Content="基础信息" ContentPosition="Left"/>
  <av:FormItem Label="名称" IsRequired="True" BindingPath="Name"> … </av:FormItem>

  <av:AvDivider Content="联系信息" ContentPosition="Left"/>
  <av:FormItem Label="电话" BindingPath="Phone"> … </av:FormItem>

  <av:AvDivider/>
  <av:AvSpace Size="SM" HorizontalAlignment="Right">
    <av:AvButton Content="取消" Variant="Text" Command="{Binding CancelCommand}"/>
    <av:AvButton Content="提交" Variant="Primary" Command="{Binding SubmitCommand}"/>
  </av:AvSpace>
</StackPanel>
```

**5）工具栏**：优先 `AvSpace Size="SM" Split="|"`（自动处理末项），需要"单个竖线"时用 `AvDivider Orientation="Vertical"`。

## 十一、来源

- `Av.Design/documentation/api/Av.Progress.md`、`Av.Skeleton.md`、`Av.Empty.md`、`Av.Marker.md`、`Av.Divider.md`（`Av.Space` 的 API 文档也在 `Av.Divider.md` 内，元素名 `AvSpace` 注册在 `Av.Space.Controls` 属正常）
- `Gallery/Views/ProgressDemo/`、`SkeletonDemo/`、`EmptyDemo/`、`MarkerDemo/`、`DividerDemo/`、`SpaceDemo/`
- 组件源码与主题（用于核实默认值、伪类完整清单、模板行为与下文标注的"源码核实"项）：`Av.Progress/**`、`Av.Skeleton/**`、`Av.Empty/**`、`Av.Marker/**`、`Av.Divider/**`（含 `AvSpace`）、`Themes/tokens/{progress,skeleton,empty,tag,badge,avatar,divider,space}.toml`
- 仓库设计文档 `Document/Av.{Progress,Skeleton,Empty,Marker,Divider,Space}.md` 的"常见问题 / 已知限制"节（相关条目已用组件源码或主题文件二次核实）

标注说明：凡写"（源码核实）"的行为，结论来自组件源码 / 主题文件而非 `documentation/api/*.md`，且**未做运行时截图验证**。
