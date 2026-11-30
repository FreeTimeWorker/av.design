# Av.Inspector 可视树调试（开发期）

> 何时看这份：要拿到界面上某个元素**真实渲染值**（屏幕矩形 / 尺寸 / 颜色 / 字号 / 伪类）而不是靠猜屏幕像素时。
> 涉及类型：`Av.Inspector.InspectorHost`（静态类），无 XAML 元素。

## 一、怎么启用

1. `App.axaml.cs` 的 `OnFrameworkInitializationCompleted` **末尾**加一行（窗口已创建之后才有效——它要遍历已存在的顶层窗口）：

```csharp
using Av.Inspector;   // InspectorHost

public override void OnFrameworkInitializationCompleted()
{
    AvDesignHost.Configure();
    // …创建 MainWindow 等…
    base.OnFrameworkInitializationCompleted();

    InspectorHost.StartIfRequested();   // 环境变量 AV_INSPECT_PORT 指定端口时才启动
}
```

2. 启动应用时带上端口：

```
set AV_INSPECT_PORT=9333 && start "" path\to\YourApp.exe
```

- `StartIfRequested()` 读环境变量 `AV_INSPECT_PORT`（能解析成整数才启动），**返回 `void`**；是否真起来了看 `InspectorHost.IsRunning` 与 `InspectorHost.Port`，控制台会打印 `[Av.Inspector] listening on http://localhost:{port}/`。
- 不设这个环境变量 = **零影响**：不建监听、不起后台线程、不打印。也可以显式 `InspectorHost.Start(9333)`（不依赖环境变量）。

### 为什么发布版不启动

它不是编译期开关——源码里没有 `#if DEBUG` 之类的裁剪，Gallery 也是无条件调这一行；唯一判据就是环境变量。发布版部署时没人设它 → 不监听。反过来也要注意：**给发布版设了这个变量，调试服务同样会起来**（只绑定 `http://localhost:{port}/`，不对局域网开放），所以不要在生产环境设它。

### 启停行为

- `Start` 幂等：已运行（`IsRunning`）时直接返回，**传入的端口被忽略**；要换端口必须先 `Stop()`。
- 启动失败不抛异常：端口被占用等只打印 `[Av.Inspector] failed to start on port N: ...`，`IsRunning` 保持 `false`、`Port` 不变。
- `Stop()` 后 `Port` 不重置（保留上次端口），可以再次 `Start`（同一端口也行）。

## 二、它暴露什么

| 信息 | 说明 |
|---|---|
| 可视树 | 每节点：`id`（遍历序号）、`type`（类型短名，如 `Border`/`AvNavMenu`）、`name`（`Control.Name`，模板内是 `PART_xxx`）、`classes`（含 `:伪类`）、`visible`、`hasBounds`、`bounds`、`children`（渲染顺序递归） |
| 屏幕矩形 | `bounds` = `{x,y,w,h}`，屏幕坐标、**逻辑像素**（含窗口位置偏移）；物理像素 = 逻辑像素 × `renderScaling`。`hasBounds=false` = 不可见或未参与布局（`IsVisible=false` 时没有 TransformedBounds） |
| 任意属性 | 按需查询（`props`），值为**渲染管线解析后的实际值**——`DynamicResource` 已解析成最终值，不是资源键名 |
| 窗口信息 | `title` / `position`（屏幕物理像素点 `{x,y}`）/ `renderScaling` / `clientSize`（逻辑像素 `{w,h}`）/ `root` |

## 三、查询方式

HTTP 端点，输出 JSON（camelCase 键；`Rect`→`{x,y,w,h}`、`Size`→`{w,h}`、`PixelPoint`→`{x,y}`）：

| 端点 | 说明 |
|---|---|
| `GET /info` | 窗口列表（含各窗口的 `root` 树） |
| `GET /tree[?props=a,b,c]` | 可视树。`props` 缺省不带属性，`props=*` 读全量属性（开销大）；返回的是**窗口列表**（每项含 `root`），不是单个对象——服务端注释写作"主窗口可视树"，以实现为准 |
| `GET /element?id=N[&props=...]` | 单节点属性。`props` 缺省为常用视觉属性集：`Background`/`Foreground`/`FontSize`/`FontWeight`/`Margin`/`Padding`/`BorderBrush`/`BorderThickness`/`CornerRadius`/`Opacity`/`MinWidth`/`MinHeight`（`props=*` 为全量） |

更省事的查法：本机 av-inspect skill 的客户端 `AvInspect.exe`（默认端口 9333，参数 `--port <n>`）：

```
AvInspect.exe info
AvInspect.exe tree --depth 8          # 一行一个元素：[id] 类型 #名字 类名  宽x高@x,y  属性=值
AvInspect.exe element 19 --props "*"
```

（行里 `(hidden)` = `IsVisible=false`；`(no-bounds)` = 可见但未布局；类名里的 `:selected`/`:pointerover` 就是伪类，判断选中/悬停/禁用态直接看这里。）

## 四、坑

- **`id` 只在同一次构建内有效**：每次 `/tree` 与 `/element` 都重建树、`id` 从 0 递增 → 界面一变就得重新取树；`/element` 查不到（不可见或未布局）返回 404。
- **弹出层查不到**：下拉面板、Popup 内容挂在 `PopupRoot`，不在主窗口可视树内——这类改用官方 DevTools（F12）。
- 窗口最小化时 `position` 会变成 -32000 之类的值 → 先恢复窗口再查。
- 属性查不到返回 `null`（可能只是"从未设置"，不等于样式没生效）。
- 树内层级很深（DataGrid/Tabs 内部层级多），服务端与客户端都已把 JSON 深度放宽到 1024；文本查询用 `--depth N` 限量。
- 端口被占用是静默失败（只有控制台一行打印 + `IsRunning=false`），别以为"启动了就能查"。

## 五、来源

- `Av.Design/documentation/api/Av.Inspector.md`
- 源码核实：`Av.Inspector/InspectorHost.cs`（端点、环境变量、启停语义、JSON 形状）
- `Gallery/App.axaml.cs`（调用位置）
- 本机 skill `av-inspect`（`AvInspect.exe` 命令与树文本行格式）
