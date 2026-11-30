using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Threading;

namespace Av.Inspector;

/// <summary>
/// Av.Inspector 注入宿主：应用内 HTTP 服务，暴露可视树与任意属性（渲染解析后的实际值）。
/// 启用方式：应用启动时调用 <see cref="StartIfRequested"/>（环境变量 AV_INSPECT_PORT 指定端口）；
/// 或显式 <see cref="Start(int)"/>。
///
/// 端点：
///   GET /info                 → 窗口列表（标题/位置/RenderScaling/客户区尺寸）
///   GET /tree[?props=a,b,c]   → 主窗口可视树（props=* 读全量属性；缺省不带属性）
///   GET /element?id=N[&amp;props] → 单个节点属性（props 缺省为常用视觉属性集）
/// </summary>
public static class InspectorHost
{
    /// <summary>
    /// HTTP 可视树服务是否已成功监听。仅当 <c>HttpListener.Start()</c> 成功后才为 true；
    /// 端口被占用等启动失败会被 <see cref="Start(int)"/> 内部吞掉（只向控制台打印），此处保持 false。
    /// </summary>
    public static bool IsRunning { get; private set; }

    /// <summary>
    /// 当前监听端口；从未成功启动过时为 0。<see cref="Start(int)"/> 在已运行状态下直接返回（不覆盖），
    /// <see cref="Stop"/> 也不重置该值——停止后它仍保留上次端口。
    /// </summary>
    public static int Port { get; private set; }

    /// <summary>常用视觉属性（/element 缺省 props）。</summary>
    public static readonly string[] DefaultProps =
    {
        "Background", "Foreground", "FontSize", "FontWeight", "Margin", "Padding",
        "BorderBrush", "BorderThickness", "CornerRadius", "Opacity", "MinWidth", "MinHeight",
    };

    private static HttpListener? _listener;
    private static CancellationTokenSource? _cts;

    /// <summary>环境变量 AV_INSPECT_PORT 指定端口时启动服务。应用 OnFrameworkInitializationCompleted 末尾调用。</summary>
    public static void StartIfRequested()
    {
        var env = Environment.GetEnvironmentVariable("AV_INSPECT_PORT");
        if (!string.IsNullOrEmpty(env) && int.TryParse(env, out var port))
        {
            Start(port);
        }
    }

    /// <summary>
    /// 启动监听 <c>http://localhost:{port}/</c> 并在后台线程循环接受请求（每个请求在 UI 线程读取可视树）。
    /// 幂等：已运行（<see cref="IsRunning"/>）时直接返回，传入的 port 被忽略——要换端口必须先 <see cref="Stop"/>。
    /// 失败不抛异常：端口被占用、前缀注册失败等异常被捕获后打印 <c>[Av.Inspector] failed to start on port N: ...</c>，
    /// <see cref="IsRunning"/> 保持 false、<see cref="Port"/> 不变。停止后可再次调用重新启动。
    /// </summary>
    public static void Start(int port)
    {
        if (IsRunning)
        {
            return;
        }
        try
        {
            var listener = new HttpListener();
            listener.Prefixes.Add($"http://localhost:{port}/");
            listener.Start();
            _listener = listener;
            _cts = new CancellationTokenSource();
            Port = port;
            IsRunning = true;
            Console.WriteLine($"[Av.Inspector] listening on http://localhost:{port}/  (AV_INSPECT_PORT)");
            _ = Task.Run(() => ListenLoopAsync(listener, _cts.Token));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Av.Inspector] failed to start on port {port}: {ex.Message}");
        }
    }

    /// <summary>
    /// 停止服务并释放监听器（取消接受循环 + <c>Stop()/Close()</c>），<see cref="IsRunning"/> 置 false。
    /// 未运行时为无操作；不重置 <see cref="Port"/>（保留上次端口）；调用后可以再次 <see cref="Start(int)"/>（同一端口亦可）。
    /// </summary>
    public static void Stop()
    {
        if (!IsRunning)
        {
            return;
        }
        _cts?.Cancel();
        _listener?.Stop();
        _listener?.Close();
        _listener = null;
        _cts = null;
        IsRunning = false;
    }

    private static async Task ListenLoopAsync(HttpListener listener, CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            HttpListenerContext ctx;
            try
            {
                ctx = await listener.GetContextAsync().ConfigureAwait(false);
            }
            catch (Exception)
            {
                break; // listener 已停止
            }
            _ = Task.Run(() => HandleRequest(ctx), token);
        }
    }

    private static void HandleRequest(HttpListenerContext ctx)
    {
        try
        {
            var path = ctx.Request.Url?.AbsolutePath ?? "/";
            var query = ctx.Request.QueryString;
            object? payload = null;
            int status = 200;

            switch (path)
            {
                case "/info":
                    payload = OnUi(BuildInfo);
                    break;

                case "/tree":
                {
                    var props = ParseProps(query["props"]);
                    payload = OnUi(() => InspectTreeBuilder.BuildAll(props));
                    break;
                }

                case "/element":
                {
                    if (int.TryParse(query["id"], out var id))
                    {
                        var props = ParseProps(query["props"]) ?? DefaultProps;
                        payload = OnUi(() =>
                        {
                            var windows = InspectTreeBuilder.BuildAll(props);
                            var info = windows.FirstOrDefault();
                            var node = info?.Root != null ? InspectTreeBuilder.FindById(info, id) : null;
                            if (node == null)
                            {
                                return null;
                            }
                            if (props.Length == 1 && props[0] == "*")
                            {
                                var obj = InspectTreeBuilder.FindObject(id);
                                return obj == null
                                    ? node
                                    : new InspectNode { Id = node.Id, Type = node.Type, Name = node.Name, Classes = node.Classes, Visible = node.Visible, HasBounds = node.HasBounds, Bounds = node.Bounds, Props = PropertyReader.ReadAll(obj) };
                            }
                            return node;
                        });
                        if (payload == null)
                        {
                            status = 404;
                            payload = new { error = $"element {id} not found (invisible or not laid out)" };
                        }
                    }
                    else
                    {
                        status = 400;
                        payload = new { error = "missing id" };
                    }
                    break;
                }

                default:
                    status = 404;
                    payload = new { error = "unknown endpoint", endpoints = new[] { "/info", "/tree", "/element?id=N" } };
                    break;
            }

            var json = JsonSerializer.Serialize(payload, JsonOptions);
            var bytes = Encoding.UTF8.GetBytes(json);
            ctx.Response.StatusCode = status;
            ctx.Response.ContentType = "application/json; charset=utf-8";
            ctx.Response.ContentLength64 = bytes.Length;
            ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
        }
        catch (Exception ex)
        {
            try
            {
                ctx.Response.StatusCode = 500;
                var msg = ex.Message.Length > 500 ? ex.Message[..500] : ex.Message;
                var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { error = $"{ex.GetType().Name}: {msg}" }, JsonOptions));
                ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
            }
            catch
            {
                // 忽略写响应失败
            }
        }
        finally
        {
            try
            {
                ctx.Response.Close();
            }
            catch
            {
                // 忽略关闭失败
            }
        }
    }

    private static List<WindowInfo> BuildInfo()
    {
        return InspectTreeBuilder.BuildAll(null);
    }

    private static string[]? ParseProps(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }
        var parts = raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.Length == 0 ? null : parts;
    }

    private static T OnUi<T>(Func<T> f)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            return f();
        }
        return Dispatcher.UIThread.InvokeAsync(f, DispatcherPriority.Background).GetAwaiter().GetResult();
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        // 可视树嵌套可能远超默认 64 层（DataGrid/Tabs 等控件内部层级深），会被误判为循环引用
        MaxDepth = 1024,
        // 部分布局属性是 Infinity/NaN（如 Width=Auto 场景），允许按名称序列化
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // 中文标题直接输出，不转义
        Converters =
        {
            new RectJsonConverter(),
            new PixelPointJsonConverter(),
            new SizeJsonConverter(),
        },
    };
}
