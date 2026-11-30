# 反馈类组件（弹窗 / 抽屉 / 轻提示 / 通知 / 气泡 / 警示 / 加载遮罩）

> 何时看这份：要给用户"弹点什么""提示点什么""转个圈"，并且要判断该用哪个组件、服务在哪里初始化时。
> 涉及组件（XAML 元素）：`AvDialog`、`AvMessageBox`、`AvDrawer`、`AvToastHost`、`AvToastItem`、`AvNotification`、`AvTooltipPopup`（主用法是附加属性 `AvTooltip.*`）、`AvAlert`、`AvResult`、`AvLoading`、`AvLoadingOverlay`
> 涉及服务（C# 静态类，不在 XAML 里）：`DialogService`、`DrawerService`、`ToastService`、`NotificationService`

本组的关键分野：

- **弹层类**（覆盖在界面之上的）：Dialog / Drawer / Toast / Notification —— 由**静态服务**创建与挂载，运行期挂到窗口的 Overlay 层，**必须先 Initialize**。
- **内联类**（参与页面布局的）：Alert / Result —— 直接写在 XAML 里，无服务、无初始化。
- **贴附类**（跟着控件走）：Tooltip（附加属性）、Loading 遮罩（附加属性）—— 直接挂在任意控件上，无服务。

---

## 一、怎么选（选型）

| 需求 | 用哪个 | 一句话 |
|---|---|---|
| 确认 / 提示 / 警告 / 错误消息（只要文字 + 按钮） | **`AvMessageBox`**（经 `DialogService`） | 预设图标 + 按钮组，`await` 直接拿 `DialogResult` / `bool` |
| 弹窗里放**自定义内容**（表单、明细、图表） | **`AvDialog`**（经 `DialogService.ShowAsync`） | `Content` 可放任意控件，按钮用 `DialogButton` 配 |
| 侧滑面板 / 表单抽屉 / 详情抽屉 / 筛选面板 | **`AvDrawer`**（经 `DrawerService`） | 从四边滑入，宽/高可配（`IsPush` 推挤当前未见实现，见 §四） |
| 几秒后自动消失的轻反馈（保存成功、复制成功） | **Toast 轻提示**（`ToastService.Success/Error/...`） | 不打断操作，6 个方位；堆叠上限 `MaxCount`（超出挤掉最旧一条，**不做去重**） |
| 需要用户处理、可停留很久的通知（后台任务完成、有新消息） | **`AvNotification`**（`NotificationService`） | 右上角堆叠卡片，`Duration = 0` 时永不自动关闭 |
| 控件旁的一句话解释（图标含义、字段说明） | **`AvTooltip`**（附加属性） | `av:AvTooltip.Content="…"` 一行搞定，12 方位 + 自动翻转 |
| 页面内的静态提示条（表单校验汇总、页面顶部公告） | **`AvAlert`** | 内联占位、不遮挡内容，4 种类型 + 可关闭 + 操作区 |
| 操作完成页 / 404 页 / 500 页 / 提交结果页 | **`AvResult`** | 居中大图标 + 标题 + 描述 + 操作区，整页或整块用 |
| 给任意控件（表格、卡片、表单、整页）叠加载态 | **`AvLoading` 的附加属性** `av:AvLoading.IsLoading` | 不改目标模板与布局，配 `av:AvLoading.Tip` 出文案 |
| 只要一个转圈图标（自己摆位置） | **`AvLoading` 控件** | `Size` / `StrokeWidth` / `StrokeBrush` / `IsSpinning` |

**一句话排除法**：反馈会**挡住**用户操作 → 走服务（Dialog/Drawer/Toast/Notification）；反馈**不挡**用户 → 走内联控件（Alert/Result/Loading/Tooltip）。

---

## 二、服务类组件的挂载契约（先读这节）

### 2.1 要不要在 XAML / App.axaml 里声明宿主？

**都不需要。** 四个服务的容器（`DialogOverlay` / `DrawerOverlay` / `AvToastHost` / Notification 的各方位面板）由服务在 `Initialize(topLevel)` 时自己创建，并挂到该窗口的 `OverlayLayer` 上。`App.axaml` 里除了早已有的 `xmlns:av` 与 `AvDesignHost.Configure()` 引导之外，**不要再写任何东西**。

### 2.2 初始化写在哪儿（照抄）

推荐写法 = **主窗口 `Opened` 里初始化一次**（Gallery 与 LandMonitorOcr 的真实写法）：

```csharp
// MainWindow.axaml.cs
using Avalonia.Controls;
using Av.Dialog.Services;
using Av.Drawer.Services;
using Av.Notification.Services;
using Av.Toast.Services;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Opened += OnOpened;            // 窗口打开后再初始化，容器才能拿到 OverlayLayer
    }

    private void OnOpened(object? sender, EventArgs e)
    {
        ToastService.Initialize(this);          // 参数是 TopLevel，窗口/任意 TopLevel 都行
        DialogService.Initialize(this);
        DrawerService.Initialize(this);
        NotificationService.Initialize(this);
    }
}
```

也可以在主窗口刚创建、还没显示时初始化（AgriSync 的写法）——服务会自己等窗口 `Opened` 再挂容器：

```csharp
// App.axaml.cs · OnFrameworkInitializationCompleted 内
desktop.MainWindow = new MainWindow { DataContext = new MainViewModel() };
DialogService.Initialize(desktop.MainWindow);   // 窗口尚未显示也可以，容器延后到 Opened 补挂
```

| 规则 | 说明 |
|---|---|
| 时机 | 窗口 `Opened`（或窗口已创建）；**不要**在窗口显示前调用后就不再管——虽然能延后补挂，但早于 `OverlayLayer` 存在的调用不会立即生效 |
| 次数 | 同一个 `TopLevel` 重复 `Initialize` 无副作用（内部直接 return） |
| 范围 | **单宿主**：服务同一时刻只绑定一个 `TopLevel`。换一个窗口再 `Initialize`，会先销毁旧宿主再重建——先前窗口的弹层不再出现（源码如此）。多窗口各弹各的，当前实现不支持 |
| 只管一个窗口 | 设 `App.axaml.cs` 里创建了第二个 `Window`，它没有弹层；要在它上面弹东西必须对它再 `Initialize`（且会顶掉主窗口的） |
| 用完 | 应用退出时**不强制**调 `Destroy()`；只有需要换宿主/显式释放时才调 |

### 2.3 没初始化就调用会怎样

| 服务 | 未初始化时调用 | 后果 |
|---|---|---|
| `ToastService.Show*` | 抛 `InvalidOperationException` | 消息：`"ToastService 未初始化。请先调用 ToastService.Initialize(topLevel)。"` |
| `DialogService.ShowAsync/ShowMessageAsync` | 抛 `InvalidOperationException` | 消息含 `"DialogService 未初始化。请先调用 DialogService.Initialize(topLevel)。"` |
| `DrawerService.ShowAsync` | 抛 `InvalidOperationException` | 消息含 `"DrawerService 未初始化。请先调用 DrawerService.Initialize(topLevel)。"` |
| `NotificationService.Show*` | 抛 `InvalidOperationException` | 消息含 `"NotificationService 未初始化。请先调用 NotificationService.Initialize(topLevel)。"` |
| 各服务的 `Clear()` | 静默返回（不抛） | 容易误判"清空了" |

**排查口诀**：界面里"点按钮没反应"或"抛未初始化异常"，第一件事查 `MainWindow.Opened` 里那四行在不在。

### 2.4 全局默认值（服务级，启动时设一次）

| 服务 | 可设字段 | 默认 |
|---|---|---|
| `DialogService` | `DefaultSize` / `DefaultCloseOnMask` / `DefaultCloseOnEscape` / `DefaultShowCloseButton` | `DialogSize.MD` / `true` / `true` / `true` |
| `DrawerService` | `DefaultPlacement` / `DefaultSize` / `DefaultCloseOnMask` / `DefaultCloseOnEscape` / `DefaultHasMask` / `DefaultShowCloseButton` | `Right` / `378` / `true` / `true` / `true` / `true` |
| `ToastService` | `DefaultDuration` / `DefaultPosition` / `DefaultClosable` / `DefaultShowIcon` / `DefaultShowProgress` / `DefaultSize` / `MaxCount` | `3000` / `Top` / `true` / `true` / `false` / `MD` / `5` |
| `NotificationService` | `DefaultDuration` | `4500`（`DefaultPlacement`、`DefaultShowClose` 文档标注**当前未生效**） |

> `ToastService.MaxCount` 在 `Initialize` 时被各 `AvToastHost` 捕获（源码如此）——**先设 `MaxCount` 再 `Initialize`**；初始化后再改对已建的 Host 无效。

---

## 三、AvDialog / AvMessageBox（`DialogService`）

**要点**：两者都是"内容控件 + 按钮集合 + 遮罩/ESC/焦点陷阱"的弹窗，正常业务**不直接声明它们**，而是调 `DialogService` 让服务创建并挂进 `DialogOverlay`。`AvMessageBox` 继承 `AvDialog`，只是多了一套"预设图标 + 预设按钮组"。

**`AvDialog` 关键属性**（经 `DialogOptions` 配置时同名对应）：

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Title` | `string` | — | 标题；`null` 时不渲染标题行 |
| `Content` | `object` | — | 继承自 `ContentControl`；服务侧由 `DialogOptions.Content` 传入 |
| `ShowCloseButton` | `bool` | `true` | 右上角关闭按钮 |
| `CloseOnMask` | `bool` | `true` | 点遮罩关闭 |
| `CloseOnEscape` | `bool` | `true` | ESC 关闭 |
| `Size` | `DialogSize` | `MD` | SM 320px / MD 480px / LG 640px / FullWidth 90%（最大 800px） |
| `Buttons` | `IList<DialogButton>` | — | 按钮集合，见下 |
| `DefaultButton` | `DialogResult?` | — | **回车**触发的按钮 |
| `CancelButton` | `DialogResult?` | `Cancel` | **ESC / 点遮罩**触发的按钮 |
| `IsOpen` / `DialogId` | `bool` / `string` | `false` / — | 由服务管理 |
| `HasTitle` / `HasButtons` | `bool`（只读） | — | 供模板/伪类用 |

**事件**（在服务路径下业务拿不到实例，见"坑"）：`Opened`、`Closed`（`DialogClosedEventArgs`：`DialogId`/`Result`/`CloseReason`）、`Closing`（`DialogClosingEventArgs`：`Result`、`Cancel`，**可取消关闭**）。

**枚举**：

| 枚举 | 值 → 含义 |
|---|---|
| `DialogSize` | `SM`=320px、`MD`=480px（默认）、`LG`=640px、`FullWidth`=90% 最大 800px |
| `MessageBoxType` | `Info`（蓝色图标）、`Warning`（橙色）、`Error`（红色）、`Question`（蓝色问号） |
| `MessageBoxButtons` | `OK`、`OKCancel`、`YesNo`、`YesNoCancel` |
| `DialogResult` | `None`=0、`OK`=1、`Cancel`=2、`Yes`=4、`No`=8、`Close`=16 |
| `DialogCloseReason` | `Button`、`CloseButton`、`Mask`、`Escape`、`Manual`、`Clear` |

**`MessageBoxButtons` → 返回值对应关系（业务判断看这张表）**

| 按钮组 | 界面按钮（左→右） | 用户点确定/是 | 用户点取消/否 | 点右上角 × | ESC / 点遮罩 |
|---|---|---|---|---|---|
| `OK` | 确定（主按钮） | `DialogResult.OK` | — | `DialogResult.Close` | `DialogResult.Cancel` |
| `OKCancel` | 取消、**确定** | `DialogResult.OK` | `DialogResult.Cancel` | `Close` | `Cancel` |
| `YesNo` | 否、**是** | `DialogResult.Yes` | `DialogResult.No` | `Close` | `Cancel` |
| `YesNoCancel` | 取消、否、**是** | `DialogResult.Yes` | `DialogResult.No` | `Close` | `Cancel` |

- 回车（`DefaultButton`）等价于点主按钮：`OK`/`OKCancel` → `OK`，`YesNo`/`YesNoCancel` → `Yes`。
- **业务判断只认 `Yes` / `OK`**：`Close`（点 ×）与 `Cancel`（ESC/遮罩）都是"没确认"。所以一次性确认场景直接用 `ConfirmAsync`（返回 `bool`）最省心。
- 用 `ShowMessageAsync` 拿 `DialogResult` 时，建议写 `if (result == DialogResult.Yes)` 而不是 `if (result != DialogResult.No)`。

**`DialogButton`（自定义按钮）**：`Text`（文本）、`Result`（点击后返回的 `DialogResult`）、`IsPrimary`（高亮主按钮）、`Command`（可选，点击时执行）、`CommandParameter`。构造可用位置参数：`new DialogButton("覆盖", DialogResult.Yes, isPrimary: true)`。

**`DialogService` 方法（签名照抄）**：

| 方法 | 返回 | 说明 |
|---|---|---|
| `ShowAsync(object content, string? title = null, DialogSize? size = null, bool? closeOnMask = null, bool? closeOnEscape = null)` | `Task<DialogResult>` | 自定义内容弹窗（简化重载） |
| `ShowAsync(DialogOptions options)` | `Task<DialogResult>` | 自定义内容弹窗（完整配置） |
| `ShowMessageAsync(string message, MessageBoxType type = MessageBoxType.Info, MessageBoxButtons buttons = MessageBoxButtons.OK, string? title = null)` | `Task<DialogResult>` | 消息弹窗（简化重载） |
| `ShowMessageAsync(MessageBoxOptions options)` | `Task<DialogResult>` | 消息弹窗（完整配置） |
| `AlertAsync(string message, string? title = null)` | `Task<DialogResult>` | 仅"确定"按钮（Info） |
| `ConfirmAsync(string message, string? title = null)` | `Task<bool>` | "是/否"（Question）；`Yes` → `true`，其余 → `false` |
| `WarnAsync(string message, string? title = null)` | `Task<DialogResult>` | 仅"确定"（Warning） |
| `ErrorAsync(string message, string? title = null)` | `Task<DialogResult>` | 仅"确定"（Error） |
| `Clear()` | `void` | 关闭对话框（见"坑"） |
| `Destroy()` | `void` | 释放遮罩层 |

**`DialogOptions` 字段**：`Content`、`Title`、`Size`、`CloseOnMask`、`CloseOnEscape`、`Buttons`、`DefaultButton`、`CancelButton`、`ShowCloseButton`（`?` 类型 = `null` 时用全局默认）。
**`MessageBoxOptions` 字段**：`Message`、`Type`（默认 `Info`）、`Buttons`（默认 `OK`）、`Title`（`null` → 用类型默认标题）、`Icon`（自定义图标覆盖类型图标）、`ShowIcon`、`Size`、`CloseOnMask`、`CloseOnEscape`。

**`DialogRef` / `DialogRef.Close`**：`DialogRef` 是文档列出的公开类型（`DialogId`、`Task<DialogResult>`、`Close(DialogResult)`），但**服务不把它交出来**——`ShowAsync` 只返回 `Task<DialogResult>`，其构造器不可访问（源码如此，实测未做）。所以业务代码的"程序化关闭"手段只有：①按钮（`DialogButton.Command` / `Result`）；②`DialogService.Clear()`。

**伪类**（api 文档未列"备注"，下表取自组件源码的伪类设置）：

- `AvDialog`：`:size-sm`、`:size-md`、`:size-lg`、`:size-fullwidth`、`:has-title`、`:no-title`、`:has-buttons`、`:no-buttons`、`:closable`、`:not-closable`
- `AvMessageBox`（含上表全部 +）：`:info`、`:warning`、`:error`、`:question`、`:has-icon`、`:not-has-icon`、`:buttons-ok`、`:buttons-okcancel`、`:buttons-yesno`、`:buttons-yesnocancel`
- `DialogOverlay`（内建遮罩，业务不用）：`:has-dialog`、`:mask-closable`

自定义外观时在样式里按伪类选（`xmlns:av` 已声明的前提下）：

```xml
<Style Selector="av|AvMessageBox:error /template/ Border#PART_Root">
  <Setter Property="Background" Value="{DynamicResource Av.Brush.Error.50}" />
</Style>
```

**示例 A：确认删除（`await` 结果，最常用的形态）**

```csharp
// ViewModel（using Av.Dialog.Services; using Av.Toast.Services;）
[RelayCommand]
private async Task DeleteAsync(PlotRow row)
{
    if (row is null) return;

    var confirmed = await DialogService.ConfirmAsync(
        $"删除后不可恢复，确定删除「{row.Code}」吗？", "删除确认");

    if (!confirmed) return;         // 点否 / ESC / 点遮罩 / 点 × 都是 false

    await _repo.DeleteAsync(row.Id);
    ToastService.Success("删除成功");
}
```

**示例 B：自定义内容 + 自定义按钮（自定义 `DialogResult` 分流）**

```csharp
[RelayCommand]
private async Task ResolveConflictAsync()
{
    var result = await DialogService.ShowAsync(new DialogOptions
    {
        Title = "检测到冲突数据",
        Content = "本地有 12 条记录与服务器不同。请选择处理方式：",
        Size = DialogSize.LG,
        CloseOnMask = false,                       // 必须明确选择
        Buttons = new List<DialogButton>
        {
            new("跳过", DialogResult.No),
            new("以本地覆盖", DialogResult.Yes, isPrimary: true),
            new("取消", DialogResult.Cancel),
        },
        DefaultButton = DialogResult.Yes,
        CancelButton = DialogResult.Cancel,
    });

    switch (result)
    {
        case DialogResult.Yes: await _repo.PushLocalAsync(); break;
        case DialogResult.No:  break;                       // 跳过
        default: return;                                    // Cancel / Close
    }
}
```

**坑**

1. **不要在 XAML 里自己堆 `AvDialog` + 遮罩**：遮罩、焦点陷阱、ESC、尺寸都靠 `DialogOverlay`，服务路径才有；自搭会丢失焦点陷阱与 ESC 关闭。
2. **重复弹窗**：双击按钮会连发两次 `ShowAsync`，弹出两个框、各自 `await`（服务不做去重）。用 `if (_isBusy) return;` 或按钮禁用/加载态守卫。
3. **`CloseOnMask = false` 是表单类弹窗的默认选择**：否则用户误点遮罩，填了一半的内容直接丢。
4. **`DialogService.Clear()` 只处理当前那一个对话框**（源码如此）：栈上堆了多个时不会被逐个关掉，且其 `await` 可能一直不返回。实践中避免堆叠对话框。
5. **`Closing` 可取消，但服务路径下拿不到对话框实例**（服务不返回 `AvDialog`/`DialogRef`）——"未保存就拦下关闭"这类需求，当前要靠业务侧状态判断，不能靠订阅 `Closing`。
6. 内容里放自定义控件时，`Content` 只做 `ContentPresenter` 呈现，**不会自动按 ViewModel 找 View**（除非你的应用装了 `ViewLocator`）——稳妥做法是直接给控件实例。

---

## 四、AvDrawer（`DrawerService`）

**要点**：从窗口四边滑入的面板，用来放表单/详情/筛选。属性少、用法直接；和 Dialog 一样由 `DrawerService` 创建并挂 `DrawerOverlay`。

**`AvDrawer` 关键属性**：

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Title` | `string` | — | 抽屉标题；`null` 不渲染标题行 |
| `Placement` | `DrawerPlacement` | `Right` | `Left`/`Right` 用宽度，`Top`/`Bottom` 用高度 |
| `Size` | `double` | `378` | 抽屉宽（Left/Right）或高（Top/Bottom） |
| `IsOpen` | `bool` | `false` | 由服务管理 |
| `ShowCloseButton` | `bool` | `true` | 右上角关闭按钮 |
| `CloseOnMask` | `bool` | `true` | 点遮罩关闭 |
| `CloseOnEscape` | `bool` | `true` | ESC 关闭 |
| `HasMask` | `bool` | `true` | 文档语义=是否显示遮罩；**源码里它只驱动 `:has-mask` 伪类**（遮罩面板由 `DrawerOverlay` 恒定创建并在打开时无条件显示，主题里没有消费该伪类的选择器）→ 设 `false` 目前**不改变外观**，见"坑" |
| `IsPush` | `bool` | `false` | 文档语义=推挤主内容；**源码里它只驱动 `:push` 伪类**，未见到推挤实现 → 目前与 `false` 表现一致，见"坑" |
| `DrawerId` / `HasTitle` | `string` / `bool`（只读） | — | 由服务/模板用 |

**事件**：`Opened`、`Closed`（`DrawerClosedEventArgs`：`DrawerId`、`CloseReason`）、`Closing`（`DrawerClosingEventArgs`：`Cancel`，可取消）。

**枚举**：

| 枚举 | 值 → 含义 |
|---|---|
| `DrawerPlacement` | `Left`、`Right`（默认）、`Top`、`Bottom` |
| `DrawerCloseReason` | `CloseButton`=0、`Mask`=1、`Escape`=2、`Manual`=3（`DrawerService.Close()`）、`Clear`=4 |

**`DrawerService` 方法**：

| 方法 | 返回 | 说明 |
|---|---|---|
| `ShowAsync(object content, string? title = null, DrawerPlacement? placement = null, double? size = null, bool? closeOnMask = null, bool? closeOnEscape = null)` | `Task` | 简化重载；`await` 会等到抽屉关闭才返回 |
| `ShowAsync(DrawerOptions options)` | `Task` | 完整配置 |
| `Close()` | `void` | **关闭当前抽屉**（程序化关闭入口之一；要一次性全关用 `Clear()`） |
| `Clear()` | `void` | 关闭所有抽屉 |
| `Destroy()` | `void` | 释放遮罩层 |

`ShowAsync` 返回的是"抽屉关闭"的 `Task`（`return drawerRef.Task`，源码如此）——**`await` 它会挂住到用户关掉抽屉**，所以别在"打开抽屉"的按钮里 `await` 后再做后续逻辑（除非你确实想等关闭）。要"打开后继续跑"，把 `ShowAsync` 当 fire-and-forget（`_ = DrawerService.ShowAsync(...)`）或明确 `await` 在命令末尾。

**`DrawerOptions` 字段**：`Content`、`Title`、`Placement`、`Size`、`CloseOnMask`、`CloseOnEscape`、`HasMask`、`IsPush`、`ShowCloseButton`（`null` = 用全局默认）。其中 **`HasMask` / `IsPush` 目前只被转写到控件上、只驱动伪类**，没有对应行为（见"坑"）。

**`DrawerRef`**：文档列出 `DrawerId` / `Task` / `Close()`；同样地，`ShowAsync` 只交回 `Task`，业务拿不到 `DrawerRef`（构造器不可访问）。程序化关闭用 `DrawerService.Close()`。

**伪类**（api 文档未列"备注"，下表取自组件源码）：

- `AvDrawer`：`:placement-left`、`:placement-right`、`:placement-top`、`:placement-bottom`、`:has-title`、`:no-title`、`:closable`、`:not-closable`、`:has-mask`、`:push`
- `DrawerOverlay`（内建遮罩）：`:has-drawer`、`:mask-closable`

**示例 C：编辑抽屉（含提交 loading）**

```csharp
// 页面 ViewModel
using Av.Drawer.Services;
using Av.Drawer.Models;
using DrawerPlacement = Av.Drawer.Enums.DrawerPlacement;

[RelayCommand]
private void OpenEdit(PlotRow row)
{
    var editor = new PlotEditView { DataContext = new PlotEditViewModel(row) };
    _ = DrawerService.ShowAsync(new DrawerOptions
    {
        Title = $"编辑地块 · {row.Code}",
        Content = editor,
        Placement = DrawerPlacement.Right,
        Size = 480,
        CloseOnMask = false,     // 表单：防误点丢输入
    });
}
```

```csharp
// 抽屉内容的 ViewModel（PlotEditViewModel）
[ObservableProperty] private bool _isSaving;

[RelayCommand(CanExecute = nameof(CanSave))]
private async Task SaveAsync()
{
    IsSaving = true;
    try
    {
        await _repo.SaveAsync(Model);
        DrawerService.Close();          // 先关抽屉（Manual 原因）
        ToastService.Success("保存成功");
    }
    catch (Exception ex)
    {
        ToastService.Error($"保存失败：{ex.Message}");
    }
    finally
    {
        IsSaving = false;
    }
}

private bool CanSave() => !IsSaving;
partial void OnIsSavingChanged(bool value) => SaveCommand.NotifyCanExecuteChanged();

[RelayCommand]
private void Cancel() => DrawerService.Close();      // 取消：直接关抽屉
```

抽屉内容根部叠加载遮罩（提交期间锁住表单）——见第九节的 `AvLoading.IsLoading` 附加属性：

```xml
<!-- PlotEditView.axaml（抽屉内容） -->
<Grid RowDefinitions="*,Auto"
      av:AvLoading.IsLoading="{Binding IsSaving}"
      av:AvLoading.Tip="正在保存…">
  <ScrollViewer Grid.Row="0"> <!-- 表单字段 --> </ScrollViewer>
  <StackPanel Grid.Row="1" Orientation="Horizontal" Spacing="12" HorizontalAlignment="Right">
    <av:AvButton Content="取消" Variant="Secondary" Command="{Binding CancelCommand}" />
    <av:AvButton Content="保存" Variant="Primary" Command="{Binding SaveCommand}" />
  </StackPanel>
</Grid>
```

**坑**

1. `Size` 语义随方位变：`Placement="Top"`/`"Bottom"` 时 `Size` 是**高度**（Demo 里顶部/底部抽屉用 200）。
2. **`IsPush` 目前没有推挤效果**：源码里 `IsPush` 只写 `:push` 伪类，抽屉仍由服务挂到窗口 `OverlayLayer`（覆盖式），主题里没有消费 `:push` 的选择器 → `IsPush = true` 与 `false` 表现一致（源码如此；api 文档写了"推挤主内容"，属**文档有描述、源码未见实现**）。想要"内容被压缩"只能自己调页面根容器的宽度/边距。
3. **`HasMask = false` 目前不会去掉遮罩**：遮罩面板由 `DrawerOverlay` 在打开抽屉时**无条件显示**（`_mask.IsVisible = true`），`HasMask` 只写 `:has-mask` 伪类且无人消费 → 设 `false` 后画面不变，背后的控件**照样点不到**（遮罩吃指针事件）（源码如此，实测未做）。
   - "点遮罩能否关闭"是另一件事，由 **`CloseOnMask`** 决定（服务把它写进遮罩的 `MaskClosable`）：`CloseOnMask = false` = 遮罩仍在但点了不关。
   - 所以当前想做到"无遮罩/背后可点"在公开 API 内做不到：遮罩外观属性 `DrawerOverlay.MaskBrush` 虽然是公开的，但服务路径下业务拿不到 overlay 实例。
4. 同一个窗口同时只应有一个抽屉（`Close()` 只关当前那一个）。
5. 抽屉里的表单若在关闭时未保存，**没有"确认放弃"拦截**——`Closing` 事件在服务路径下拿不到实例（同 Dialog 的坑 5）。需要时自己在内容里做脏检查。

---

## 五、Toast 轻提示（`ToastService`）

**要点**：短暂、不打断、自动消失的轻反馈。位置与堆叠由 `AvToastHost` 管，单条内容由 `AvToastItem` 渲染——**业务只调 `ToastService`**。悬停会把倒计时**暂停**（`IsPaused` / `Paused` / `Resumed`），鼠标离开继续。

**`ToastService` 方法**：

| 方法 | 返回 | 说明 |
|---|---|---|
| `Show(string message, ToastType type = ToastType.Info, int? duration = null, ToastPosition? position = null, ToastSize? size = null)` | `ToastRef` | 通用 |
| `Info / Success / Warning / Error(string message, int? duration = null, ToastPosition? position = null, ToastSize? size = null)` | `ToastRef` | 4 个语义快捷方法 |
| `Show(ToastOptions options)` | `ToastRef` | 完整配置（图标、进度条、可关闭、关闭回调） |
| `Clear()` / `Clear(ToastPosition position)` | `void` | 清空（全部 / 指定方位） |
| `Destroy()` | `void` | 释放所有 Host |

**`ToastOptions` 字段**：`Message`、`Type`（默认 `Info`）、`Duration`（毫秒；`null` 用全局默认）、`Position`、`Size`、`Icon`（自定义图标）、`ShowIcon`、`Closable`、`ShowProgress`（倒计时进度条）、`OnClose`（`Action<ToastCloseReason>`，关闭时回调原因）。

**`ToastRef`**（`Show` 的返回值，**能拿到**）：

| 成员 | 说明 |
|---|---|
| `Id` / `Type` / `IsClosed` | 标识、类型、是否已关闭 |
| `OnClose` | `Task<ToastCloseReason>`：`await` 到它关闭（自动/手动都算） |
| `Close(ToastCloseReason reason = ToastCloseReason.Manual)` | 手动关闭（典型：`toastRef.Close()`） |

`ToastRef` 的成员就这些——**不能改已弹出 Toast 的文字/类型**（要改就 `Close()` 后重发）。`DialogRef` / `DrawerRef` 同理，都没有"更新内容"的入口；`ToastRef` 还是四个服务里**唯一**能被业务拿到的 Ref。

**枚举**：

| 枚举 | 值 → 含义 |
|---|---|
| `ToastType` | `Info`（蓝）、`Success`（绿）、`Warning`（橙）、`Error`（红） |
| `ToastPosition` | `Top`（默认）、`TopLeft`、`TopRight`、`Bottom`、`BottomLeft`、`BottomRight` |
| `ToastSize` | `SM`、`MD`（默认）、`LG` |
| `ToastCloseReason` | `Timeout`（倒计时结束）、`Click`（点关闭按钮）、`Manual`（`ToastRef.Close()`）、`Overflow`（超出 `MaxCount` 被挤掉）、`Clear`（`Clear()`） |

**duration 语义（重要）**：`null` → 用 `DefaultDuration`（3000ms）；**`0` 或负数 → 不自动关闭**，必须用户点关闭或被 `Clear()`（Demo 用 `duration: 0` 演示"不会自动关闭"）。用 `duration: 0` 时记得同时 `Closable = true`，否则用户关不掉。

**`AvToastHost` / `AvToastItem` 元素**：由 `ToastService.Initialize` 自动创建（每个方位一个 Host）并挂到窗口 Overlay 层，**不要在 XAML 里声明它们**。两条理由（源码如此）：
1. 服务不会复用你手写的 Host——它只为 `Initialize` 时新建的 Host 服务；
2. 手写 Host 也**没有公开的入树入口**：`Items` 是只读 `DirectProperty`，把 `AvToastItem` 加进 `Items` 不会把控件加进视觉树（真正入树走内部的 `AddToast`，该方法不对消费方公开），因此**手写 `AvToastHost` 显示不出任何内容**——`AvToastItem` 也不要在 XAML 里单独用。

`AvToastHost` 的公开可调属性 `Position` / `MaxCount` / `Spacing` / `OffsetX` / `OffsetY` 只在服务创建 Host 时被写入；业务想改这些，用 `ToastService.DefaultPosition`（位置）与 `ToastService.MaxCount`（条数上限，须在 `Initialize` **之前**设）。

**伪类**（api 文档未列"备注"，下表取自组件源码）：

- `AvToastItem`：`:info`、`:success`、`:warning`、`:error`、`:size-sm`、`:size-md`、`:size-lg`、`:position-top`、`:position-topleft`、`:position-topright`、`:position-bottom`、`:position-bottomleft`、`:position-bottomright`、`:closable`、`:has-icon`、`:has-progress`、`:paused`
- `AvToastHost`：`:empty`

**示例 D：成功 / 失败 Toast**

```csharp
using Av.Toast.Services;
using Av.Toast.Enums;

// 最常用：一行
ToastService.Success("保存成功");
ToastService.Error("保存失败，请重试");
ToastService.Warning("该地块已被他人修改", duration: 5000);

// 需要"带进度条、等它消失后再继续"
private void ShowWithRef()
{
    var toast = ToastService.Show(new ToastOptions
    {
        Message = "正在校验数据…",
        Type = ToastType.Info,
        Duration = 5000,
        ShowProgress = true,
        OnClose = reason => _log.Info($"toast 关闭：{reason}"),
    });

    // 需要手动提前关掉时：toast.Close();
}
```

**示例 E：把长任务结果做成 Toast + 手动关闭**

```csharp
private ToastRef? _savingToast;

[RelayCommand]
private async Task SaveAsync()
{
    _savingToast = ToastService.Show(new ToastOptions
    {
        Message = "正在保存…",
        Type = ToastType.Info,
        Duration = 0,          // 不自动关
        Closable = true,
    });

    try
    {
        await _repo.SaveAsync();
        _savingToast?.Close();          // 先关"进行中"，再报结果
        ToastService.Success("保存成功");
    }
    catch (Exception ex)
    {
        _savingToast?.Close();
        ToastService.Error(ex.Message);
    }
}
```

**坑**

1. **未初始化就 `Show` 会抛异常**（见 2.3）。`Clear()` 则静默无副作用。
2. **`MaxCount`（默认 5）超出后最旧的一条被"挤出"**，关闭原因是 `Overflow`；批量循环弹 Toast 时会丢消息——循环场景改用 `AvNotification` 或汇总成一条。
3. **不要用 Toast 承载必须被看到的信息**：它自动消失、悬停才暂停。重要信息用 `AvNotification`（`Duration = 0`）。
4. `duration: 0` 且 `Closable = false` → 用户永远关不掉，只能代码 `Clear()`。
5. Toast 位置是"全局默认 + 单条覆盖"：`ToastService.DefaultPosition` 改了会影响之后所有 Toast；不要在业务代码里随手改全局字段。
6. `MaxCount` 必须在 `Initialize` **之前**设置才生效（见 2.4）。

---

## 六、AvNotification（`NotificationService`）

**要点**：右上角（默认）堆叠的**卡片式通知**：标题 + 正文（+ 关闭按钮）。用于"需要用户看一眼并处理"的消息，可以不自动消失。元素 `AvNotification` 也可以手动声明自行放置，但常规用法是服务。

**`NotificationService` 方法**：

| 方法 | 返回 | 说明 |
|---|---|---|
| `Initialize(TopLevel topLevel)` | `void` | 绑定宿主并为各方位建容器；同 TopLevel 重复调用直接返回，换宿主会先 `Destroy` 再重建（源码如此） |
| `Show(string? title, string? message, NotificationType type = NotificationType.Info, NotificationPlacement placement = NotificationPlacement.TopRight, int? duration = null)` | `void` | 快捷形式；`duration` 为 `null` 时取 `DefaultDuration` |
| `Show(NotificationOptions options)` | `void` | 完整配置；内部切到 UI 线程，**可以从后台线程调用** |
| `Info / Success / Warning / Error(string title, string? message = null)` | `void` | 4 个语义快捷方法（**第一个参数是标题**，第二个是正文） |
| `Clear()` | `void` | 立即清空（无关闭动画） |
| `Destroy()` | `void` | 解绑宿主并移除容器 |

**注意返回值是 `void`**：通知没有对应的 `NotificationRef`，拿不到句柄、不能"更新已弹出通知的内容"或"程序化关闭某一条"——要更新内容就自己建 `AvNotification` 实例并放进自己的容器。

**`NotificationOptions` 字段**：

| 属性 | 类型/默认 | 说明 |
|---|---|---|
| `Title` | `string` | 标题 |
| `Message` | `string` | 正文 |
| `Type` | `NotificationType`，默认 `Info` | 语义色 |
| `Placement` | `NotificationPlacement`，默认 `TopRight` | 出现方位 |
| `Duration` | `int`，默认 `4500` | 自动关闭延时（毫秒）；**`≤ 0` = 不自动关闭**，需用户点关闭 |
| `ShowClose` | `bool`，默认 `true` | 是否显示关闭按钮 |
| `Content`、`Closable`、`OnClose`、`OnClick` | — | **文档标注"当前未生效"**：设置后不产生任何效果（需要自定义内容或点击行为时，请自己实例化 `AvNotification` 放置与处理） |

**枚举**：

| 枚举 | 值 → 含义 |
|---|---|
| `NotificationType` | `Info`（默认）、`Success`、`Warning`、`Error` |
| `NotificationPlacement` | `TopRight`（默认）、`TopLeft`、`BottomRight`、`BottomLeft`、`Top`、`Bottom` |

**`AvNotification` 元素属性**：`Title`、`Message`、`Type`、`ShowClose`（默认 `true`）、`Duration`（默认 `4500`，仅记录/绑定用途，实际排程由服务负责）、`NotificationId`；方法 `Close()`（触发 `Closed`，**不会把自己从父容器移除**——服务挂的 `Closed` 处理器才做移除；手写实例需自己在 `Closed` 里移除）；事件 `Closed`。
**伪类**（文档"备注"）：`:type-info`、`:type-success`、`:type-warning`、`:type-error`。

**示例 F：异步任务结果通知（不自动关闭，等用户处理）**

```csharp
// 后台任务完成 → 通知（可从后台线程调）
private async Task RunExportAsync()
{
    try
    {
        var file = await _exporter.ExportAsync();
        NotificationService.Success("导出完成", $"文件已生成：{Path.GetFileName(file)}");
    }
    catch (Exception ex)
    {
        NotificationService.Show(new NotificationOptions
        {
            Title = "导出失败",
            Message = ex.Message,
            Type = NotificationType.Error,
            Placement = NotificationPlacement.TopRight,
            Duration = 0,          // 不自动消失，等用户点关闭
            ShowClose = true,
        });
    }
}
```

**坑**

1. `Success(title, message)` 的**第一个参数是标题**：写 `NotificationService.Success("保存成功")` 出来的是"标题=保存成功、无正文"；想一句话说明就写两个参数。
2. `Duration = 0` 才是不自动关闭；不传 `duration` 会用 `DefaultDuration`（4500ms）——"跑完 5 分钟的任务才弹出"没问题，但"希望用户一定看到"就得显式 `Duration = 0`。
3. `DefaultPlacement`、`DefaultShowClose` **文档标注未生效**；方位要在每次 `Show` 里显式给（或 `NotificationOptions.Placement`）。
4. `Content` / `OnClick` 未生效 → 想让用户点通知跳转，当前做不到（服务路径无回调）。
5. `Show` 返回 `void`：**不能**撤销/更新某条通知；误报只能 `Clear()` 全清。
6. 未初始化就 `Show` 抛 `InvalidOperationException`（容器挂在 OverlayLayer 上，窗口未就绪时会延迟到 `Opened` 再建）。

---

## 七、AvTooltip（附加属性）/ AvTooltipPopup

**要点**：给**任意 `Control`** 加悬浮提示。主用法是附加属性 `av:AvTooltip.Content`，控件内部会自己建 `Popup` + `AvTooltipPopup`，所以**不受父容器裁剪**（这是它和 Alert 最大的区别）。内容既可以是字符串（按文本渲染），也可以是任意控件（由 `ContentPresenter` 渲染）。

**附加属性完整清单**（都写在目标控件上，写法 `av:AvTooltip.Xxx="…"`）：

| 附加属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Content` | `object` | `null` | 提示内容；`null` = 隐藏并解绑提示。显示内容 = `Content ?? Tip` |
| `Tip` | `object` | `null` | 迁移别名（对齐 Avalonia 内置 `ToolTip.Tip`）；**仅当 `Content` 为 `null` 时生效** |
| `Placement` | `TooltipPlacement` | `Top` | 12 种方位；显示中修改会立即重定位 |
| `Trigger` | `TooltipTrigger` | `Hover` | `Hover`（悬停，受延迟约束）/ `Focus`（聚焦，立即显示/隐藏）/ `Manual`（只由 `IsOpen` 驱动） |
| `ShowDelay` | `int`（毫秒） | `300` | `0` 或负值 = 立即显示；仅 `Hover` 模式生效（`Focus` 模式本就立即显示） |
| `HideDelay` | `int`（毫秒） | `100` | `0` 或负值 = 立即隐藏；仅 `Hover` 模式 |
| `IsOpen` | `bool` | `false` | `Manual` 模式下 `true` 才显示；`Hover`/`Focus` 模式下写 `true` 被忽略；**任何模式下 `false` 都立即隐藏并取消待发计时器** |
| `ShowArrow` | `bool` | `true` | 是否画箭头；`false` 时气泡更贴近目标（不再为箭头留 2px） |
| `HorizontalOffset` | `double` | `0` | 水平偏移（正值向右），同时影响箭头水平位置 |
| `VerticalOffset` | `double` | `0` | 垂直偏移（正值向下） |
| `Size` | `TooltipSize` | `MD` | `SM`=内边距 4/字号 12、`MD`=6/13、`LG`=8/14 |
| `MaxWidth` | `double` | `300` | 超出换行；`NaN` = 不限制宽度 |

代码侧同名访问器（需要动态改提示时用）：`AvTooltip.SetContent(control, value)` / `GetContent`、`SetTip`、`SetPlacement`、`SetTrigger`、`SetIsOpen`、`SetShowDelay`、`SetHideDelay`、`SetShowArrow`、`SetHorizontalOffset`、`SetVerticalOffset`、`SetSize`、`SetMaxWidth`。其中 `SetContent(control, null)` = **隐藏并解绑**该控件的提示（停止监听宿主事件、取消延迟计时器）。

**枚举**：

| 枚举 | 值 |
|---|---|
| `TooltipPlacement`（12 种） | `Top`、`TopLeft`、`TopRight`、`Bottom`、`BottomLeft`、`BottomRight`、`Right`、`RightTop`、`RightBottom`、`Left`、`LeftTop`、`LeftBottom`（命名 = 方向 + 对齐；无后缀 = 该方向居中） |
| `TooltipTrigger` | `Hover`、`Focus`、`Manual` |
| `TooltipSize` | `SM`、`MD`（默认）、`LG` |

**贴边自动翻转**：弹出层会按窗口内真实可用空间判定实际方位——首选方位放不下、对侧放得下时翻到对侧（**对齐方式保持不变**）。翻转让 `AvTooltipPopup.ActualPlacement` 与首选 `Placement` 不同，并触发 `AvTooltipPopup.PlacementChanged`（`TooltipPlacementChangedEventArgs.OldPlacement/NewPlacement`）。判定条件不满足（无 `Target`、目标不在窗口里、自身未测量）时不翻转（测试即如此断言）。

**示例 G：一行加提示（含富内容）**

```xml
<StackPanel Orientation="Horizontal" Spacing="12">
  <!-- 纯文本 -->
  <av:AvButton Content="保存" av:AvTooltip.Content="Ctrl+S 保存当前表单" />

  <!-- 方位 + 尺寸 + 延迟 -->
  <av:AvButton Content="导出"
               av:AvTooltip.Content="导出为 xlsx"
               av:AvTooltip.Placement="BottomRight"
               av:AvTooltip.Size="SM"
               av:AvTooltip.ShowDelay="100" />

  <!-- 富内容：任意控件 -->
  <av:AvButton Content="帮助">
    <av:AvTooltip.Content>
      <StackPanel Spacing="4">
        <TextBlock Text="为什么是只读？" FontWeight="SemiBold" />
        <TextBlock Text="审批通过后不可修改，如需变更请发起变更申请。"
                   TextWrapping="Wrap" MaxWidth="220" />
      </StackPanel>
    </av:AvTooltip.Content>
  </av:AvButton>

  <!-- Focus 触发：适合键盘可达的表单 -->
  <av:AvTextBox Width="200" PlaceholderText="纳税人识别号"
                av:AvTooltip.Content="15 / 18 / 20 位"
                av:AvTooltip.Trigger="Focus"
                av:AvTooltip.Placement="Right" />
</StackPanel>
```

**Manual 模式**（自己控制开合，例如点击问号图标切换）：

```xml
<av:AvButton Content="?"
             av:AvTooltip.Content="这个字段用于……"
             av:AvTooltip.Trigger="Manual"
             av:AvTooltip.IsOpen="{Binding IsHelpOpen, Mode=TwoWay}"
             Command="{Binding ToggleHelpCommand}" />
```

```csharp
[ObservableProperty] private bool _isHelpOpen;
[RelayCommand] private void ToggleHelp() => IsHelpOpen = !IsHelpOpen;
```

**`AvTooltipPopup` 直接用的场景**：文档说明它可独立使用（设 `AvTooltipPopup.Target` + `AvTooltipPopup.IsOpen`），属性与附加属性一一对应（`Placement`/`ShowArrow`/`HorizontalOffset`/`VerticalOffset`/`Size`/`MaxWidth`/`IsOpen`/`Target`，只读 `ActualPlacement`），另有 `Opened`/`Closed`/`PlacementChanged` 事件。但它本身**不是 `Popup`**：要自己放它、自己定位目标。所以除非你在做自绘气泡的组件（测试里的用法是把它和目标控件一起放进容器，设 `Target` 后由它自定位），**日常一律用附加属性**。

**伪类**（在 `AvTooltipPopup` 上，取自组件源码）：`:size-sm`、`:size-md`、`:size-lg`、`:placement-top`、`:placement-bottom`、`:placement-left`、`:placement-right`、`:no-arrow`、`:visible`、`:hidden`。

**坑**

1. `Content` 与 `Tip` 同时写时**只有 `Content` 生效**（`Tip` 仅作迁移别名）。
2. 长文本必须靠 `MaxWidth` 换行：默认 300px，写超长单行会挤成很宽的一条。
3. `Hover` 模式的 `ShowDelay`/`HideDelay` 只影响悬停路径；`Focus` 模式是立即显示/隐藏，写延迟参数没用。
4. `IsOpen="True"` 在 `Hover`/`Focus` 模式**不会**强制显示（写 `false` 才会强制隐藏）——想程序化开合用 `Trigger="Manual"`。
5. 提示不该承载关键信息（移动端/触屏没有 hover）。触屏或键盘场景用 `Trigger="Focus"` 或改用 `AvAlert`/`FormItem` 的说明文字。

---

## 八、AvAlert / AvResult

**要点**：两个**内联**反馈控件，参与正常布局，不会盖住任何东西。

- `AvAlert`：页面内的提示条（表单校验汇总、页面顶部公告、保存成功）。可关闭、可带类型图标、可带右侧操作区。
- `AvResult`：整页/整块的操作结果呈现（提交完成、404、500）。**纯展示**，没有路由事件。

**`AvAlert` 属性**：

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Type` | `AlertType` | `Info` | 决定成套配色（背景/边框/图标/左强调条）与默认图标几何 |
| `Title` | `object` | `null` | 标题；`null` 时不渲染标题行（联动 `:has-title`） |
| `Description` | `object` | `null` | 正文，可换行、可放控件；`null` 时不渲染（联动 `:has-description`） |
| `Closable` | `bool` | **`false`** | 显示关闭按钮；点击 → `Close()` → 触发 `Closed` |
| `ShowIcon` | `bool` | `true` | 是否显示类型图标 |
| `Action` | `object` | `null` | 右侧操作区（按钮/链接文本）；`null` 时不渲染（联动 `:has-action`） |

**方法**：`Close()` —— 把自身 `IsVisible` 置 `false`（**内联空间塌陷**，布局自然回收）并触发 `Closed`；幂等（重复调用不重复触发）。重新显示：外部把 `IsVisible` 置回 `true` 即恢复。
**事件**：`Closed`（Bubble）。**注意**：外部直接设 `IsVisible = false` **不触发** `Closed`——它只表达"用户关闭意图"。

**`AvResult` 属性**：

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Status` | `ResultStatus` | `Success` | 决定默认大图标与配色（`:status-*` 伪类） |
| `Title` | `object` | `null` | 标题（SemiBold 24px 居中）；`null` 不渲染 |
| `Description` | `object` | `null` | 描述（14px 次级色，自动换行，最大宽度走令牌）；`null` 不渲染 |
| `Icon` | `Geometry` | `null` | 自定义大图标几何，**覆盖** `Status` 默认图标；非空时联动 `:has-custom-icon` |
| `Extra` | `object` | `null` | 操作区（按钮组等），居中在描述下方；`null` 不渲染 |
| `EffectiveIcon` | `Geometry`（只读） | — | `Icon ?? StatusDefaultGeometry(Status)`；颜色始终跟随 `Status` |

**枚举**：

| 枚举 | 值 → 含义 |
|---|---|
| `AlertType` | `Info`（蓝 / 主色）、`Success`（绿）、`Warning`（橙）、`Error`（红） |
| `ResultStatus` | `Success`=绿、`Info`=蓝、`Warning`=橙、`Error`=红、`NotFound404`=蓝 + 放大镜、`ServerError500`=红 + 惊叹号圆圈 |

**伪类**：
- `AvAlert`：`:type-info`、`:type-success`、`:type-warning`、`:type-error`、`:closable`、`:has-title`、`:has-description`、`:has-action`
- `AvResult`：`:status-success`、`:status-info`、`:status-warning`、`:status-error`、`:status-404`、`:status-500`、`:has-custom-icon`、`:has-title`、`:has-description`、`:has-extra`

**示例 H：表格上方的 Error 提示条（可关闭、含"重试"操作区）**

```xml
<StackPanel Spacing="12">
  <!-- 失败提示：HasLoadError 为 true 才显示；Mode=TwoWay 让"用户点 ×"回写 VM 状态 -->
  <av:AvAlert Type="Error"
              Title="数据加载失败"
              Description="{Binding LoadError}"
              Closable="True"
              IsVisible="{Binding HasLoadError, Mode=TwoWay}">
    <av:AvAlert.Action>
      <av:AvButton Content="重试" Variant="Text" Command="{Binding ReloadCommand}" />
    </av:AvAlert.Action>
  </av:AvAlert>

  <!-- 页面顶部公告：不可关闭、无操作区 -->
  <av:AvAlert Type="Warning"
              Title="系统将于 22:00 升级维护，请提前保存内容。"
              IsVisible="{Binding ShowMaintenanceNotice}" />

  <av:DataGrid ItemsSource="{Binding Rows}" />
</StackPanel>
```

```csharp
// ViewModel
[ObservableProperty] private bool _hasLoadError;
[ObservableProperty] private string? _loadError;

[RelayCommand]
private async Task LoadAsync()
{
    try
    {
        Rows = await _repo.QueryAsync();
        HasLoadError = false;
    }
    catch (Exception ex)
    {
        LoadError = ex.Message;
        HasLoadError = true;         // 显隐由宿主（VM）控制；用户点 × 会经 TwoWay 把它写回 false
    }
}

[RelayCommand]
private Task ReloadCommand() => LoadAsync();   // XAML 里 Action 的"重试"
```

**示例 I：`AvResult` 用在操作完成页**

```xml
<av:AvResult Status="Success"
             Title="提交成功"
             Description="您的申请已受理，我们将在 1 个工作日内完成审核。">
  <av:AvResult.Extra>
    <StackPanel Orientation="Horizontal" Spacing="12">
      <av:AvButton Content="返回首页" Variant="Secondary" Command="{Binding GoHomeCommand}" />
      <av:AvButton Content="查看详情" Variant="Primary" Command="{Binding ViewDetailCommand}" />
    </StackPanel>
  </av:AvResult.Extra>
</av:AvResult>

<!-- 失败页：内容已提交但服务器 500 -->
<av:AvResult Status="ServerError500" Title="服务器开小差了"
             Description="请稍后重试；如问题持续，请联系管理员。">
  <av:AvResult.Extra>
    <av:AvButton Content="重试" Variant="Primary" Command="{Binding RetryCommand}" />
  </av:AvResult.Extra>
</av:AvResult>
```

**坑**

1. `AvAlert.Closable` **默认 `false`**（与 Ant Design / Element Plus 一致）——想给关闭按钮必须显式 `Closable="True"`。
2. `Close()` 只是把 `IsVisible` 置 `false`；"关闭后还能再次出现"（例如再次报错）必须由宿主把 `IsVisible` 置回 `true`。示例 H 里正是靠 VM 的 `HasLoadError` 控制。
3. 用户点 × 后控件自己把 `IsVisible` 置 `false`，但**你的 VM 状态没变**——之后如果只是"同样地再报一次错"（VM 值仍为 `true`），绑定源值没变化就不会再推一次，提示条可能"该显示却不显示"。**照 Gallery 的写法用 `IsVisible="{Binding XxxVisible, Mode=TwoWay}"`** 让点 × 回写 VM（示例 H），或订阅 `Closed` 同步状态。
4. `AvAlert` 不能当 Toast 用：它在文档流里占位（打开/关闭会引起布局位移）；页面顶部的"一闪而过"用 Toast，长期公告才用 Alert。
5. `AvResult.Icon` 只接受 `Geometry`（不是控件），颜色恒随 `Status`；想换颜色就换 `Status`，别再想给 `Icon` 上色。

---

## 九、AvLoading（附加属性）/ AvLoadingOverlay

**要点**：`AvLoading` 既是独立转圈控件，也是**附加属性服务**——给任意 `Control` 叠一层加载遮罩，不改目标模板、不参与目标布局（挂 `AdornerLayer`）。目标尚未挂进可视树或暂时没有 `AdornerLayer` 时会挂起，挂树后自动补挂；目标离开可视树时自动卸载，**不会残留孤儿遮罩**。

**附加属性**（写在目标控件上，**只有两个**）：

| 附加属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `av:AvLoading.IsLoading` | `bool` | `false` | `true` = 在目标控件上叠遮罩；`false` = 卸载 |
| `av:AvLoading.Tip` | `string` | `null` | 遮罩提示文案（`null`/空白 = 只显示圆环）；遮罩显示中修改会立即刷新 |

代码侧对应 `AvLoading.SetIsLoading(control, bool)` / `GetIsLoading` / `SetTip(control, string?)` / `GetTip`。

**`AvLoading` 控件自身属性**：`Size`（转圈直径，默认 32；≤24 `:size-sm`、≤32 `:size-md`、>32 `:size-lg`）、`StrokeWidth`（默认 3）、`StrokeBrush`（`null` = 主题默认色）、`IsSpinning`（默认 `true`；`false` 停转并保留当前角度）。
**伪类**（文档"备注"）：`:size-sm`、`:size-md`、`:size-lg`、`:active`。

**`AvLoadingOverlay` 的适用场景**：它就是遮罩里那块内容（小号圆环 + 可选 `Tip` 文案，属性只有 `Tip`），**由 `AvLoading.IsLoading` 附加属性经 AdornerLayer 创建**，使用方一般不直接实例化。要改遮罩外观就针对它写样式（如 `Selector="av|AvLoadingOverlay"`）——不要自己去 new 一个塞进视觉树。
> 已知现状（主题源码注释如此，实测未做）：v1 的遮罩圆环是**内联静态 Arc，不旋转**（旋转动画待 `AvLoading` 伪类机制加固后接回）；遮罩底为透明（不压暗内容），并显式设了 `IsHitTestVisible=True`。

**示例 J：给表格叠加载遮罩（真实项目写法）**

```xml
<Grid RowDefinitions="Auto,*">
  <!-- 工具条 -->
  <StackPanel Grid.Row="0" Orientation="Horizontal" Spacing="12">
    <av:AvButton Content="查询" Variant="Primary" Command="{Binding QueryCommand}" />
  </StackPanel>

  <!-- 表格 + 遮罩：附加属性挂在包住表格的 Grid 上 -->
  <Grid Grid.Row="1"
        av:AvLoading.IsLoading="{Binding IsQuerying}"
        av:AvLoading.Tip="正在查询…">
    <av:DataGrid ItemsSource="{Binding Rows}" MinHeight="0" />
  </Grid>
</Grid>
```

```csharp
// ViewModel
[ObservableProperty] private bool _isQuerying;

[RelayCommand]
private async Task QueryAsync()
{
    if (IsQuerying) return;      // 防重复触发
    IsQuerying = true;
    try
    {
        Rows = await _repo.QueryAsync(_condition);
    }
    catch (Exception ex)
    {
        ToastService.Error($"查询失败：{ex.Message}");
    }
    finally
    {
        IsQuerying = false;
    }
}
```

**示例 K：整页 / 卡片 / 抽屉内容的加载态**

```xml
<!-- 整页：把附加属性挂到页面根容器（遮罩只覆盖目标的 bounds） -->
<Grid av:AvLoading.IsLoading="{Binding IsPageLoading}" av:AvLoading.Tip="加载中…">
  <!-- 页面内容 -->
</Grid>

<!-- 卡片局部 -->
<av:AvCard av:AvLoading.IsLoading="{Binding IsCardBusy}">
  <!-- ... -->
</av:AvCard>

<!-- 只要一个转圈图标（自己摆位置，不要遮罩） -->
<StackPanel Orientation="Horizontal" Spacing="10">
  <av:AvLoading Size="16" StrokeWidth="2" VerticalAlignment="Center" />
  <TextBlock Text="正在加载数据…" VerticalAlignment="Center" />
</StackPanel>
```

**坑**

1. **遮罩只覆盖目标控件的 bounds**：挂错目标（挂到表格某一列、挂到按钮上）就只能遮住那一小块。整页加载态挂页面根容器。
2. **遮罩会吃掉目标区域内的鼠标交互**（透明底 + `IsHitTestVisible=True`，源码/主题如此）——这通常正是你要的"防重复点击"，但别指望"边加载边点里面"。
3. 目标被移除/切页时遮罩自动卸载（不会残留）；但如果你自己 `new AvLoadingOverlay` 塞进树里，就没有这套生命周期。
4. `Size` 同时决定档位伪类（`:size-sm|md|lg`），改尺寸会切样式档位；定制字号/内边距时按这 3 个伪类写。
5. 遮罩是"叠一层"，**不改变目标可用性语义**：加载期间表单内部控件仍可能被键盘焦点操作（例如 Tab + Enter）。要彻底锁住，配合 `IsEnabled="{Binding !IsBusy}"`（或在 VM 的命令里守卫）。

---

## 十、组合套路（可照抄的四条业务链）

**1. 危险操作链：确认 → 执行 → 结果反馈**

```csharp
// 确认用 Dialog（await bool）；成功用 Toast（不打断）；失败用 Alert 留在页面上（可重试）
if (!await DialogService.ConfirmAsync($"确定删除「{row.Code}」？", "删除确认")) return;

try
{
    await _repo.DeleteAsync(row.Id);
    ToastService.Success("删除成功");
    await ReloadAsync();
}
catch (Exception ex)
{
    ErrorText = ex.Message;      // 绑定到表格上方的 <av:AvAlert Type="Error" Closable="True">
    HasError = true;
}
```

**2. 表单编辑链：抽屉 + 内容级遮罩 + Toast**

打开抽屉（`DrawerService.ShowAsync`，`CloseOnMask = false`）→ 抽屉内容根节点挂 `av:AvLoading.IsLoading="{Binding IsSaving}"` → 保存成功 `DrawerService.Close()` + `ToastService.Success(...)` → 保存失败 `ToastService.Error(...)` 且**不关抽屉**（用户可改后重试）。

**3. 长任务链：抽屉/弹窗内启动 → 通知结果**

任务在后台跑：先 `ToastService.Show("正在导出…", duration: 0)`（`message` 是必填第一个参数，`duration` 用命名实参）提示"已开始"，或 `ToastService.Show(new ToastOptions { Message = "正在导出…", Duration = 0 })`；结束时 `NotificationService.Success(title, message)`；失败用 `NotificationOptions { Duration = 0, Type = Error }` 让用户必须看到。任务期间页面上用 `av:AvLoading.IsLoading` + `Tip` 显示进度语义（"正在导出…"）。

**4. 权限/状态提示链：内联 Alert + 结果页**

页面顶部用 `AvAlert`（Info/Warning）长期公告（不可关闭），表单校验失败用 `AvAlert Type="Error"` + 多行 `Description` 汇总；提交完成或整块不可用时切 `AvResult`（`Success` / `NotFound404` / `ServerError500` + `Extra` 放"返回/重试"）。

---

## 十一、跨组件坑汇总

| 坑 | 症状 | 规避 |
|---|---|---|
| 服务未初始化 | 抛 `InvalidOperationException`（消息含 "未初始化"/"Initialize"） | 主窗口 `Opened` 里四行 `Initialize(this)` |
| 弹层被父容器裁剪 | 弹层显示不全、被 ScrollViewer 切掉 | 弹层类（Dialog/Drawer/Toast/Notification）由服务挂窗口 Overlay 层，天然不裁剪；**不要**把 `AvAlert` 当弹层用；Tooltip 走 Popup 也不裁剪 |
| 原生控件盖住弹层 | WebView2/原生嵌入控件之上看不到 Toast/Dialog | 已知限制（Toast 源码注明：Overlay 的 ZIndex 对原生控件无效），原生控件区域不要放弹层关键交互 |
| 重复弹窗 / 重复 Toast | 双击按钮弹出两个框、刷出一堆 Toast | 命令里 `if (IsBusy) return;` + 按钮禁用；Toast 靠 `MaxCount` 兜底（会丢旧消息，不是好方案） |
| Toast 生命周期 | 以为它一直在，结果 3 秒就没了 | `duration: 0` 才不会自动关；"必须被看到"的信息用 Notification（`Duration = 0`） |
| Notification 生命周期 | 以为会一直在，4.5 秒后消失 | 不传 `duration` 就是 `DefaultDuration = 4500`；要常驻显式 `Duration = 0` |
| `AvAlert` 关闭后不出现 | 再次报错但提示条不出来 | `Close()` 只把 `IsVisible` 置 false，VM 状态没变就不会再推一次；用 `IsVisible="{Binding XxxVisible, Mode=TwoWay}"` 或订阅 `Closed` 同步 |
| 多窗口无弹层 | 新开的 `Window` 上 Dialog/Toast 不出现 | 服务单宿主；新窗口要自己 `Initialize`（会顶掉原窗口的弹层）——当前实现不支持多窗口各自弹层 |
| 抽屉的 `HasMask` / `IsPush` 像"没反应" | 设 `HasMask = false` 遮罩还在、背后仍点不到；`IsPush = true` 也不推挤 | 文档有描述但源码只把它们写成 `:has-mask` / `:push` 伪类、无主题消费（源码如此）：当前靠 `CloseOnMask` 控制"点遮罩是否关闭"，别指望这两个属性 |
| 拿不到 `*Ref` | 想"关闭某个抽屉/对话框"找不到句柄 | 抽屉用 `DrawerService.Close()`；对话框用按钮或 `DialogService.Clear()`；Toast 有 `ToastRef`（唯一能拿到的） |

---

## 十二、来源

- `Av.Design/documentation/api/Av.Dialog.md`、`Av.Drawer.md`、`Av.Toast.md`、`Av.Notification.md`、`Av.Tooltip.md`、`Av.Alert.md`、`Av.Loading.md`（权威成员表 / 枚举 / 伪类 / 示例）
- `Av.Design/documentation/index.md`（约定与"加载遮罩/通知弹窗读哪里"）
- `.qwen/tmp/av-design-skill/references/00-type-inventory.md`（类型与命名空间核对）
- `Gallery/Views/Main/MainWindow.axaml.cs`（四个服务在 `Opened` 初始化）、`Gallery/App.axaml.cs`（`AvDesignHost.Configure()`）
- `LandMonitorOcr/LandMonitorOcr/Views/MainWindow.axaml.cs`（同上，带注释的落地写法）、`TaskPageView.axaml`（`av:AvLoading.IsLoading/Tip` 包住 DataGrid 的真实用法）、`RecordsPageView.axaml`
- `AgriSync/AgriSync/App.axaml.cs`（`DialogService.Initialize(desktop.MainWindow)` 的窗口显示前初始化写法）
- Gallery Demo：`DialogDemo/`、`DrawerDemo/`、`ToastDemo/`、`NotificationDemo/`、`TooltipDemo/`、`AlertDemo/`（含 `AlertDemoViewModel` 的 `IsVisible` + `Closed` 恢复模式）、`LoadingDemo/`（含 `AvLoading.SetIsLoading/SetTip` 代码用法）
- 组件源码（仅在文档未覆盖处兜底，如伪类清单、`Toast` duration ≤ 0 不自动关闭、`DrawerService.Close()` 语义、`ToastService.MaxCount` 在 `Initialize` 时被 Host 捕获、`AvToastHost.AddToast` 为内部方法故 `Items` 加项不入树、`AvDrawer.HasMask/IsPush` 只写伪类而无实现、`AvLoadingOverlay` 静态环与 `IsHitTestVisible`）：`Av.Dialog/**`、`Av.Drawer/**`、`Av.Toast/**`、`Av.Notification/**`、`Av.Tooltip/**`、`Av.Alert/**`、`Av.Loading/**`、`Av.Tooltip.Tests/AvTooltipPopupAutoFlipTests.cs`
