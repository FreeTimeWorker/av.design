# Av.Inspector

## `Av.Inspector.InspectNode`

> 类

可视树节点（JSON 序列化目标，camelCase 输出）。 Bounds 为 TransformedBounds 的屏幕坐标（Avalonia 逻辑像素，含窗口位置偏移）。 HasBounds=false 表示元素不可见或未参与布局（IsVisible=false 时 TransformedBounds 为 null）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Id` | `int` | get; set | 遍历序号（每次 /tree 重建时从 0 递增，/element 用同一棵重建树查找）。 |
| `Type` | `string` | get; set | 元素类型短名（`visual.GetType().Name`，如 `Border` / `TextBlock` / `AvNavMenu`，不含命名空间）。JSON 键 `type`。 |
| `Name` | `string` | get; set | Control.Name（模板内为 PART_xxx）。 |
| `Classes` | `List<string>` | get; set | Classes 集合（含 :pseudo 伪类与普通类，如 [":selected", "topmenu-item"]）。 |
| `Visible` | `bool` | get; set | IsVisible 当前值（含继承性）。 |
| `HasBounds` | `bool` | get; set | TransformedBounds 是否有效（false = 不可见/未布局）。 |
| `Bounds` | `Rect?` | get; set | 屏幕坐标矩形（x/y 为左上角，w/h 为宽高，逻辑像素）。 |
| `Props` | `Dictionary<string, object>` | get; set | 按需查询的属性（/tree?props= 或 /element?props= 时填充；值为渲染管线解析后的实际值）。 |
| `Children` | `List<InspectNode>` | get | 可视子节点（按可视树的渲染顺序递归排列）。只读集合、恒非 null（叶子节点为空集合）； JSON 键 `children`，嵌套深度上限由序列化选项放开到 1024（默认 64 会被 DataGrid/Tabs 之类的深层模板误判为循环引用）。 |


## `Av.Inspector.InspectTreeBuilder`

> 类 · 静态类

可视树构建：在 UI 线程递归遍历可视子级，输出 InspectNode。 Bounds 取 TransformedBounds（屏幕坐标，逻辑像素）。

| 方法 | 返回 | 说明 |
|---|---|---|
| `BuildAll(string[] props)` | `List<WindowInfo>` | 构建当前应用所有顶层窗口的信息（含树）。须在 UI 线程调用。 |
| `FindById(WindowInfo window, int id)` | `InspectNode` | 按 id 查找节点（须先 BuildAll）。 |
| `FindObject(int id)` | `AvaloniaObject` | 按 id 查找底层可视对象（全量属性查询用，须先 BuildAll）。 |


## `Av.Inspector.InspectorHost`

> 类 · 静态类

Av.Inspector 注入宿主：应用内 HTTP 服务，暴露可视树与任意属性（渲染解析后的实际值）。 启用方式：应用启动时调用 Av.Inspector.InspectorHost.StartIfRequested（环境变量 AV_INSPECT_PORT 指定端口）； 或显式 Av.Inspector.InspectorHost.Start(System.Int32)。 端点： GET /info → 窗口列表（标题/位置/RenderScaling/客户区尺寸） GET /tree[?props=a,b,c] → 主窗口可视树（props=* 读全量属性；缺省不带属性） GET /element?id=N[&props] → 单个节点属性（props 缺省为常用视觉属性集）

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `IsRunning` | `bool` | get; set | HTTP 可视树服务是否已成功监听。仅当 `HttpListener.Start()` 成功后才为 true； 端口被占用等启动失败会被 Av.Inspector.InspectorHost.Start(System.Int32) 内部吞掉（只向控制台打印），此处保持 false。 |
| `Port` | `int` | get; set | 当前监听端口；从未成功启动过时为 0。Av.Inspector.InspectorHost.Start(System.Int32) 在已运行状态下直接返回（不覆盖）， Av.Inspector.InspectorHost.Stop 也不重置该值——停止后它仍保留上次端口。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `StartIfRequested()` | `void` | 环境变量 AV_INSPECT_PORT 指定端口时启动服务。应用 OnFrameworkInitializationCompleted 末尾调用。 |
| `Start(int port)` | `void` | 启动监听 `http://localhost:{port}/` 并在后台线程循环接受请求（每个请求在 UI 线程读取可视树）。 幂等：已运行（Av.Inspector.InspectorHost.IsRunning）时直接返回，传入的 port 被忽略——要换端口必须先 Av.Inspector.InspectorHost.Stop。 失败不抛异常：端口被占用、前缀注册失败等异常被捕获后打印 `[Av.Inspector] failed to start on port N: ...`， Av.Inspector.InspectorHost.IsRunning 保持 false、Av.Inspector.InspectorHost.Port 不变。停止后可再次调用重新启动。 |
| `Stop()` | `void` | 停止服务并释放监听器（取消接受循环 + `Stop()/Close()`），Av.Inspector.InspectorHost.IsRunning 置 false。 未运行时为无操作；不重置 Av.Inspector.InspectorHost.Port（保留上次端口）；调用后可以再次 Av.Inspector.InspectorHost.Start(System.Int32)（同一端口亦可）。 |

| 字段 | 类型 | 说明 |
|---|---|---|
| `DefaultProps` | `string[]` | 常用视觉属性（/element 缺省 props）。 |


## `Av.Inspector.PixelPointJsonConverter`

> 类 · 继承自 `System.Text.Json.Serialization.JsonConverter`1`

PixelPoint → {"x","y"}。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Read(Utf8JsonReader& reader, Type typeToConvert, JsonSerializerOptions options)` | `PixelPoint` | 不支持反序列化：本转换器只用于输出，任何输入形状都直接抛 System.NotSupportedException。 |
| `Write(Utf8JsonWriter writer, PixelPoint value, JsonSerializerOptions options)` | `void` | 把 Avalonia.PixelPoint 写成对象 `{"x": int, "y": int}`（屏幕物理像素整数、小写键名），供截图坐标换算直接消费。 |


## `Av.Inspector.PropertyReader`

> 类 · 静态类

任意属性读取：按名字在 AvaloniaPropertyRegistry 中匹配（含继承链上的 direct/styled/attached 属性）， 返回渲染管线解析后的当前值（DynamicResource 已解析为实际值，而非资源键）。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Read(AvaloniaObject o, string name)` | `object` | 找不到属性时返回 null。 |
| `ReadAll(AvaloniaObject o)` | `Dictionary<string, object>` | 读取该对象上的全部已注册属性（/tree?props=* 用，开销较大）。 |


## `Av.Inspector.RectJsonConverter`

> 类 · 继承自 `System.Text.Json.Serialization.JsonConverter`1`

Rect → {"x","y","w","h"}（避免默认序列化冗余输出 position/size）。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Read(Utf8JsonReader& reader, Type typeToConvert, JsonSerializerOptions options)` | `Rect` | 不支持反序列化：本转换器只用于输出，任何输入形状都直接抛 System.NotSupportedException（调用方不要指望能读回 Rect）。 |
| `Write(Utf8JsonWriter writer, Rect value, JsonSerializerOptions options)` | `void` | 把 Avalonia.Rect 写成对象 `{"x": double, "y": double, "w": double, "h": double}`（逻辑像素，x/y 为左上角）， 而不是默认序列化那样连带产出 position / size 等派生成员。 |


## `Av.Inspector.SizeJsonConverter`

> 类 · 继承自 `System.Text.Json.Serialization.JsonConverter`1`

Size → {"w","h"}。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Read(Utf8JsonReader& reader, Type typeToConvert, JsonSerializerOptions options)` | `Size` | 不支持反序列化：本转换器只用于输出，任何输入形状都直接抛 System.NotSupportedException。 |
| `Write(Utf8JsonWriter writer, Size value, JsonSerializerOptions options)` | `void` | 把 Avalonia.Size 写成对象 `{"w": double, "h": double}`（逻辑像素、短键名），而非默认序列化的 `width`/`height`。 |


## `Av.Inspector.WindowInfo`

> 类

窗口信息（/info 与 /tree 顶层）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Title` | `string` | get; set | 窗口标题（`Window.Title`；标题为 null 时输出空字符串，不会输出 null）。JSON 键 `title`。 |
| `Position` | `PixelPoint` | get; set | 窗口位置（屏幕像素点）。 |
| `RenderScaling` | `double` | get; set | DPI 缩放因子（截图标注换算用：截图像素 = 逻辑像素 × RenderScaling）。 |
| `ClientSize` | `Size` | get; set | 客户区尺寸（逻辑像素，不含系统标题栏与边框；即 `Window.ClientSize`，JSON 输出 `{"w","h"}`）。 |
| `Root` | `InspectNode` | get; set | 该窗口的可视树根节点（由 `InspectTreeBuilder.BuildAll` 生成）。构建时恒被赋值，因此正常流程下非 null； 类型可空只是为"未构建/手工构造 WindowInfo"留余地。JSON 键 `root`。 |


