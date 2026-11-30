// ApiDocGen —— 组件库 API 文档生成器 / 文档完整性检查
//
// 用途：
//   1) 从"已生成 XML 文档注释的程序集"产出可供人和 AI 阅读的 Markdown API 参考
//      （AI 读这份文件即可知道有哪些类型、成员、签名与语义，不必反编译）。
//   2) --report-missing 列出"公开成员但没有 XML 摘要"的清单，用于把文档补齐做到零缺口。
//
// 用法：
//   dotnet run --project tools/ApiDocGen -- <binDir> <outDir>
//   dotnet run --project tools/ApiDocGen -- <binDir> <outDir> --report-missing
//
// binDir 传组件库 hub 的输出目录（Av.Design/bin/<Config>/net10.0），其中同时含
// 全部组件 dll 与其同名 .xml。

using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

if (args.Length < 2)
{
    Console.Error.WriteLine("用法: ApiDocGen <binDir> <outDir> [--report-missing]");
    return 2;
}

var binDir = Path.GetFullPath(args[0]);
var outDir = Path.GetFullPath(args[1]);
var reportMissing = args.Any(a => a.Equals("--report-missing", StringComparison.OrdinalIgnoreCase));

if (!Directory.Exists(binDir))
{
    Console.Error.WriteLine($"找不到程序集目录: {binDir}");
    return 2;
}

// 组件 dll 的依赖（Avalonia 等）不在该目录——库项目不把包依赖落到自己的 bin。
// 先经 hub 的 deps.json 从 NuGet 包缓存解析，回退到同目录探测。
var depsJson = Directory.GetFiles(binDir, "*.deps.json").FirstOrDefault();
var dependencyResolver = depsJson is null ? null : new AssemblyDependencyResolver(depsJson);

AssemblyLoadContext.Default.Resolving += (ctx, name) =>
{
    var resolved = dependencyResolver?.ResolveAssemblyToPath(name);
    if (resolved is not null && File.Exists(resolved))
    {
        return ctx.LoadFromAssemblyPath(resolved);
    }

    var candidate = Path.Combine(binDir, name.Name + ".dll");
    return File.Exists(candidate) ? ctx.LoadFromAssemblyPath(candidate) : null;
};

var assemblies = Directory.GetFiles(binDir, "Av.*.dll")
    .Where(p => !Path.GetFileName(p).Contains(".Tests", StringComparison.OrdinalIgnoreCase))
    .OrderBy(p => Path.GetFileName(p), StringComparer.OrdinalIgnoreCase)
    .ToList();

if (assemblies.Count == 0)
{
    Console.Error.WriteLine($"目录中没有 Av.*.dll: {binDir}");
    return 2;
}

Directory.CreateDirectory(outDir);

var indexRows = new List<string>();
var missingTotal = 0;
var memberTotal = 0;
var documentedTotal = 0;

foreach (var dllPath in assemblies)
{
    var xmlPath = Path.ChangeExtension(dllPath, ".xml");
    var docs = File.Exists(xmlPath) ? LoadDocs(xmlPath) : new DocMap();

    Assembly asm;
    try
    {
        asm = Assembly.LoadFrom(dllPath);
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"[跳过] {Path.GetFileName(dllPath)}: 载入失败 {ex.Message}");
        continue;
    }

    Type[] types;
    try
    {
        types = asm.GetExportedTypes();
    }
    catch (ReflectionTypeLoadException ex)
    {
        types = ex.Types.Where(t => t is not null).Cast<Type>().ToArray();
    }

    var sb = new StringBuilder();
    var assemblyName = asm.GetName().Name ?? Path.GetFileNameWithoutExtension(dllPath);
    var typeCount = 0;
    var asmMissing = new List<string>();

    sb.AppendLine($"# {assemblyName}");
    sb.AppendLine();

    foreach (var type in types
                 .Where(t => t is not null && !t.IsSpecialName && !IsCompilerGenerated(t))
                 .OrderBy(t => t.FullName, StringComparer.Ordinal))
    {
        // 枚举成员值也参与统计与输出
        typeCount++;
        var typeKey = DocMapKey("T:" + Normalize(type.FullName ?? type.Name));
        var typeDoc = docs.Find(typeKey, 0);

        sb.AppendLine($"## `{Display(type)}`");
        sb.AppendLine();
        sb.AppendLine($"> {TypeKind(type)}{DescribeBase(type)}");
        sb.AppendLine();

        AppendDocBody(sb, typeDoc);

        if (type.IsEnum)
        {
            AppendEnumMembers(sb, type, docs, asmMissing, ref memberTotal, ref documentedTotal);
        }
        else
        {
            AppendProperties(sb, type, docs, asmMissing, ref memberTotal, ref documentedTotal);
            AppendEvents(sb, type, docs, asmMissing, ref memberTotal, ref documentedTotal);
            AppendMethods(sb, type, docs, asmMissing, ref memberTotal, ref documentedTotal);
            AppendFields(sb, type, docs, asmMissing, ref memberTotal, ref documentedTotal);
        }

        sb.AppendLine();
    }

    var fileName = assemblyName + ".md";
    File.WriteAllText(Path.Combine(outDir, fileName), sb.ToString(), new UTF8Encoding(false));

    indexRows.Add($"| `{assemblyName}` | {typeCount} | {docs.Count} | [{fileName}]({fileName}) |");
    missingTotal += asmMissing.Count;

    if (asmMissing.Count > 0)
    {
        Console.WriteLine($"[missing-docs] {assemblyName}: {asmMissing.Count}");
        asmMissing.ForEach(m => Console.WriteLine($"    {m}"));
    }
}

// 索引
var index = new StringBuilder();
index.AppendLine("# API 索引（自动生成，勿手改）");
index.AppendLine();
index.AppendLine($"共 {assemblies.Count} 个程序集。由 `tools/ApiDocGen` 从各组件的 XML 文档注释生成。");
index.AppendLine();
index.AppendLine("| 程序集 | 公开类型 | 文档条目 | 文件 |");
index.AppendLine("|---|---|---|---|");
indexRows.ForEach(r => index.AppendLine(r));
index.AppendLine();
File.WriteAllText(Path.Combine(outDir, "_index.md"), index.ToString(), new UTF8Encoding(false));

Console.WriteLine();
Console.WriteLine($"[summary] assemblies={assemblies.Count} out={outDir}");
Console.WriteLine($"[summary] public-members={memberTotal} documented={documentedTotal} missing={missingTotal}");

if (reportMissing && missingTotal > 0)
{
    Console.WriteLine();
    Console.WriteLine("[hint] 补齐上述成员摘要后，可用编译期门禁阻止回退：");
    Console.WriteLine("  dotnet build Av.Design/Av.Design.csproj -c Release -p:EnforceDocComments=true");
    return 1;
}

return 0;

// ─────────────────────────── 输出辅助 ───────────────────────────

static void AppendDocBody(StringBuilder sb, XElement? doc)
{
    var summary = Text(doc, "summary");
    if (summary.Length > 0)
    {
        sb.AppendLine(summary);
        sb.AppendLine();
    }

    var remarks = Text(doc, "remarks");
    if (remarks.Length > 0)
    {
        sb.AppendLine("**备注**");
        sb.AppendLine();
        sb.AppendLine(remarks);
        sb.AppendLine();
    }

    var example = Text(doc, "example");
    if (example.Length > 0)
    {
        sb.AppendLine("**示例**");
        sb.AppendLine();
        sb.AppendLine(example);
        sb.AppendLine();
    }
}

static void AppendEnumMembers(StringBuilder sb, Type type, DocMap docs, List<string> missing, ref int total, ref int documented)
{
    var rows = new List<string>();
    foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
    {
        if (field.IsSpecialName) continue;
        total++;
        var doc = docs.Find(DocMapKey("F:" + Normalize(type.FullName) + "." + field.Name), 0);
        if (doc is null) missing.Add($"{type.FullName}.{field.Name}"); else documented++;
        var value = field.GetRawConstantValue();
        rows.Add($"| `{field.Name}` | {value} | {Cell(Text(doc, "summary"))} |");
    }

    if (rows.Count == 0) return;
    sb.AppendLine("| 枚举值 | 数值 | 说明 |");
    sb.AppendLine("|---|---|---|");
    rows.ForEach(r => sb.AppendLine(r));
    sb.AppendLine();
}

static void AppendProperties(StringBuilder sb, Type type, DocMap docs, List<string> missing, ref int total, ref int documented)
{
    var tn = Normalize(type.FullName);
    var rows = new List<string>();
    foreach (var p in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
    {
        if (p.IsSpecialName) continue;
        if (p.GetIndexParameters().Length > 0) continue;
        total++;
        // 文档常写在依赖属性字段上（或反之），两侧互相回退，避免同一语义重复写两遍
        var doc = docs.Find(DocMapKey($"P:{tn}.{p.Name}"), 0)
                  ?? docs.Find(DocMapKey($"F:{tn}.{p.Name}Property"), 0);
        if (doc is null) missing.Add($"{type.FullName}.{p.Name}"); else documented++;
        var accessors = $"{(p.CanRead ? "get" : "")}{(p.CanWrite ? "; set" : "")}";
        rows.Add($"| `{p.Name}` | `{Pretty(p.PropertyType)}` | {accessors} | {Cell(Text(doc, "summary"))} |");
    }

    if (rows.Count == 0) return;
    sb.AppendLine("| 属性 | 类型 | 访问 | 说明 |");
    sb.AppendLine("|---|---|---|---|");
    rows.ForEach(r => sb.AppendLine(r));
    sb.AppendLine();
}

static void AppendEvents(StringBuilder sb, Type type, DocMap docs, List<string> missing, ref int total, ref int documented)
{
    var tn = Normalize(type.FullName);
    var rows = new List<string>();
    foreach (var e in type.GetEvents(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
    {
        total++;
        var doc = docs.Find(DocMapKey($"E:{tn}.{e.Name}"), 0)
                  ?? docs.Find(DocMapKey($"F:{tn}.{e.Name}Event"), 0);
        if (doc is null) missing.Add($"{type.FullName}.{e.Name}"); else documented++;
        rows.Add($"| `{e.Name}` | `{Pretty(e.EventHandlerType!)}` | {Cell(Text(doc, "summary"))} |");
    }

    if (rows.Count == 0) return;
    sb.AppendLine("| 事件 | 类型 | 说明 |");
    sb.AppendLine("|---|---|---|");
    rows.ForEach(r => sb.AppendLine(r));
    sb.AppendLine();
}

static void AppendMethods(StringBuilder sb, Type type, DocMap docs, List<string> missing, ref int total, ref int documented)
{
    var rows = new List<string>();
    foreach (var m in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
    {
        if (m.IsSpecialName) continue;
        if (IsObjectOverride(m)) continue;
        // 编译器合成、且源码里没有可挂 /// 的位置（record 的 Equals(T)/Deconstruct/<Clone>$、委托的 Invoke 族）：
        // 计入缺口会让"补齐到 0"成为不可达目标，故直接跳过（也不计入总数）。
        if (IsSynthesizedNoSourceDeclaration(m)) continue;
        total++;
        var doc = docs.Find(DocMapKey("M:" + Normalize(type.FullName) + "." + m.Name), m.GetParameters().Length);
        if (doc is null) missing.Add($"{type.FullName}.{m.Name}({m.GetParameters().Length} 参)"); else documented++;

        var ps = string.Join(", ", m.GetParameters().Select(p => $"{Pretty(p.ParameterType)} {p.Name}"));
        rows.Add($"| `{m.Name}({ps})` | `{Pretty(m.ReturnType)}` | {Cell(Text(doc, "summary"))} |");
    }

    if (rows.Count == 0) return;
    sb.AppendLine("| 方法 | 返回 | 说明 |");
    sb.AppendLine("|---|---|---|");
    rows.ForEach(r => sb.AppendLine(r));
    sb.AppendLine();
}

static void AppendFields(StringBuilder sb, Type type, DocMap docs, List<string> missing, ref int total, ref int documented)
{
    var tn = Normalize(type.FullName);
    var rows = new List<string>();
    var dpFields = new List<string>();
    foreach (var f in type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
    {
        if (f.IsSpecialName) continue;
        total++;
        var isDependencyPropertyField = f.IsStatic && f.Name.EndsWith("Property", StringComparison.Ordinal);
        var isEventField = f.IsStatic && f.Name.EndsWith("Event", StringComparison.Ordinal);
        var doc = docs.Find(DocMapKey($"F:{tn}.{f.Name}"), 0)
                  ?? (isDependencyPropertyField
                      ? docs.Find(DocMapKey($"P:{tn}.{f.Name[..^"Property".Length]}"), 0)
                      : null)
                  ?? (isEventField
                      ? docs.Find(DocMapKey($"E:{tn}.{f.Name[..^"Event".Length]}"), 0)
                      : null);
        if (doc is null) missing.Add($"{type.FullName}.{f.Name}"); else documented++;

        // 依赖属性字段（XxxProperty）数量多且与同名属性一一对应，压缩成一行
        if (isDependencyPropertyField)
        {
            dpFields.Add(f.Name);
            continue;
        }

        rows.Add($"| `{f.Name}` | `{Pretty(f.FieldType)}` | {Cell(Text(doc, "summary"))} |");
    }

    if (dpFields.Count > 0)
    {
        sb.AppendLine($"**依赖属性字段**（{dpFields.Count} 个，均与同名属性一一对应）：{string.Join("、", dpFields.Select(n => $"`{n}`"))}");
        sb.AppendLine();
    }

    if (rows.Count == 0) return;
    sb.AppendLine("| 字段 | 类型 | 说明 |");
    sb.AppendLine("|---|---|---|");
    rows.ForEach(r => sb.AppendLine(r));
    sb.AppendLine();
}

// ─────────────────────────── 文档读取 ───────────────────────────

static DocMap LoadDocs(string xmlPath)
{
    var map = new DocMap();
    try
    {
        var doc = XDocument.Load(xmlPath);
        foreach (var member in doc.Descendants("member"))
        {
            var name = member.Attribute("name")?.Value;
            if (string.IsNullOrEmpty(name)) continue;
            map.Add(DocMapKey(name), member);
        }
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"[警告] 解析 {Path.GetFileName(xmlPath)} 失败: {ex.Message}");
    }
    return map;
}

/// <summary>把编译器文档 ID 归一化成"不带参数表、不带泛型元数"的键，反射侧用同一套规则即可对齐。</summary>
static string DocMapKey(string docId)
{
    var kind = docId.Length >= 2 && docId[1] == ':' ? docId[..2] : "";
    var rest = docId[kind.Length..];
    if (kind != "T:")
    {
        var paren = rest.IndexOf('(');
        if (paren >= 0) rest = rest[..paren];
    }
    return kind + StripArity(rest);
}

static string StripArity(string name)
{
    // 去掉结尾的 `1 / ``1 这类泛型元数标记（类型与方法统一处理）
    var i = name.Length;
    while (i > 0 && char.IsDigit(name[i - 1])) i--;
    while (i > 0 && name[i - 1] == '`') i--;
    return i == name.Length ? name : name[..i];
}

/// <summary>反射的嵌套类型用 '+'，文档 ID 用 '.'，统一成 '.'。</summary>
static string Normalize(string? name) => (name ?? "").Replace('+', '.');

static string Text(XElement? member, string elementName)
{
    var el = member?.Element(elementName);
    if (el is null) return "";

    var codeBlocks = new List<string>();
    var raw = string.Concat(el.Nodes().Select(n => RenderNode(n, codeBlocks)));

    // XML 源里的缩进与换行不是文档语义：先压成单空格，再把显式段落标记（<para>/<list>/<br>）还原成空行
    var flat = Regex.Replace(raw, @"\s+", " ").Trim();
    flat = Regex.Replace(flat, @"\u0001+", "\n\n");
    for (var i = 0; i < codeBlocks.Count; i++)
    {
        flat = flat.Replace($"\u0002{i}\u0002", "\n```\n" + codeBlocks[i].Trim('\n', '\r') + "\n```\n");
    }

    return flat.Trim();
}

static string RenderNode(XNode node, List<string> codeBlocks) => node switch
{
    XText t => t.Value,
    XElement e => RenderElement(e, codeBlocks),
    _ => "",
};

static string RenderElement(XElement e, List<string> codeBlocks) => e.Name.LocalName switch
{
    "see" => e.Attribute("cref")?.Value is { } cref
        ? ShortenCref(StripCrefPrefix(cref))
        : e.Attribute("langword")?.Value ?? e.Value,
    "paramref" or "typeparamref" => e.Attribute("name")?.Value ?? "",
    "c" => $"`{e.Value.Trim()}`",
    "code" => AddCodeBlock(e.Value, codeBlocks),
    "para" or "list" => "\u0001" + string.Join("\u0001", e.Nodes().Select(n => RenderNode(n, codeBlocks))) + "\u0001",
    "item" => string.Join(" ", e.Nodes().Select(n => RenderNode(n, codeBlocks))),
    "br" => "\u0001",
    _ => e.Value,
};

static string AddCodeBlock(string code, List<string> codeBlocks)
{
    codeBlocks.Add(code);
    return $"\u0002{codeBlocks.Count - 1}\u0002";
}

/// <summary>把 Av.Button.Controls.AvButton 这类全名压成 AvButton——同一份组件文档内不会歧义。</summary>
static string ShortenCref(string name)
{
    var m = Regex.Match(name,
        @"^Av\.[A-Za-z0-9]+\.(?:Controls|Enums|Events|Models|Services|Extensions|Search|Tokens|Runtime|Core|Coloring|Palettes|Semantic|Serialization|Contrast|Behaviors|Adapters|Easing|Options|Runner|Registry|Parser|Diagnostics|ValueDurations|Themes)\.");
    return m.Success ? name[m.Length..] : name;
}

static string StripCrefPrefix(string cref)
{
    var i = cref.IndexOf(':');
    return i == 1 ? cref[2..] : cref;
}

static string Cell(string s) => s.Replace("\r", " ").Replace("\n", " ").Replace("|", "\\|").Trim();

static string TypeKind(Type t)
{
    if (t.IsEnum) return "枚举";
    if (t.IsInterface) return "接口";
    if (t.IsValueType) return "结构";
    if (typeof(MulticastDelegate).IsAssignableFrom(t.BaseType)) return "委托";
    if (t.GetMethod("<Clone>$", BindingFlags.Public | BindingFlags.Instance) is not null) return "记录（record）";
    return "类";
}

static string DescribeBase(Type t)
{
    if (t.IsEnum || t.IsValueType) return "";
    if (t.BaseType is { } b && b != typeof(object) && b != typeof(ValueType))
    {
        var extra = t.IsAbstract && t.IsSealed ? "（静态类）" : "";
        return $" · 继承自 `{Display(b)}`{extra}";
    }
    return t.IsAbstract && t.IsSealed ? " · 静态类" : "";
}

static bool IsObjectOverride(MethodInfo m)
{
    var b = m.GetBaseDefinition();
    return b.DeclaringType == typeof(object);
}

/// <summary>
/// 编译器合成、且**源码里无法声明**（因此无法用 /// 注释）的成员：
/// record 的 <c>Equals(T)</c> / <c>Deconstruct</c> / <c>&lt;Clone&gt;$</c>，以及委托类型的
/// <c>Invoke</c> / <c>BeginInvoke</c> / <c>EndInvoke</c>——委托上的注释不会传播给这三个方法。
/// </summary>
static bool IsSynthesizedNoSourceDeclaration(MethodInfo m)
{
    if (m.GetCustomAttribute<System.Runtime.CompilerServices.CompilerGeneratedAttribute>() is not null) return true;
    if (m.Name.Contains('<')) return true; // <Clone>$ 这类名字不是合法 C# 标识符
    if (m.Name is "Invoke" or "BeginInvoke" or "EndInvoke"
        && m.DeclaringType is { } dt
        && dt.BaseType is { } bt
        && typeof(MulticastDelegate).IsAssignableFrom(bt))
    {
        return true;
    }

    return false;
}

static bool IsCompilerGenerated(Type t) =>
    t.GetCustomAttribute<System.Runtime.CompilerServices.CompilerGeneratedAttribute>() is not null;

static string Display(Type t)
{
    var full = Normalize(t.FullName) ?? t.Name;
    if (!t.IsGenericType) return full;
    var tick = full.IndexOf('`');
    return tick >= 0 ? full[..tick] + "`" + t.GetGenericArguments().Length : full;
}

/// <summary>文档里展示用的短类型名：基元用 C# 关键字，其余去掉命名空间。</summary>
static string Pretty(Type t)
{
    if (t.IsByRef) return Pretty(t.GetElementType()!) + "&";
    if (t.IsArray) return Pretty(t.GetElementType()!) + "[]";
    var u = Nullable.GetUnderlyingType(t);
    if (u is not null) return Pretty(u) + "?";

    var keyword = t.FullName switch
    {
        "System.Boolean" => "bool",
        "System.Byte" => "byte",
        "System.SByte" => "sbyte",
        "System.Char" => "char",
        "System.Decimal" => "decimal",
        "System.Double" => "double",
        "System.Single" => "float",
        "System.Int16" => "short",
        "System.Int32" => "int",
        "System.Int64" => "long",
        "System.UInt16" => "ushort",
        "System.UInt32" => "uint",
        "System.UInt64" => "ulong",
        "System.Object" => "object",
        "System.String" => "string",
        "System.Void" => "void",
        _ => null,
    };
    if (keyword is not null) return keyword;

    if (t.IsGenericType)
    {
        var name = t.Name;
        var tick = name.IndexOf('`');
        if (tick >= 0) name = name[..tick];
        return name + "<" + string.Join(", ", t.GetGenericArguments().Select(Pretty)) + ">";
    }

    return t.Name;
}

// ─────────────────────────── 数据结构 ───────────────────────────

internal sealed class DocMap
{
    private readonly Dictionary<string, XElement> _byKey = new(StringComparer.Ordinal);
    private readonly Dictionary<string, XElement> _byKeyAndArity = new(StringComparer.Ordinal);

    public int Count => _byKey.Count;

    public void Add(string key, XElement element)
    {
        _byKey[key] = element;
        var arity = ArityOf(element.Attribute("name")?.Value ?? "");
        _byKeyAndArity[key + "#" + arity] = element;
    }

    public XElement? Find(string key, int parameterCount)
    {
        if (_byKeyAndArity.TryGetValue(key + "#" + parameterCount, out var exact)) return exact;
        return _byKey.TryGetValue(key, out var loose) ? loose : null;
    }

    private static int ArityOf(string docId)
    {
        var open = docId.IndexOf('(');
        if (open < 0) return 0;
        var close = docId.LastIndexOf(')');
        if (close <= open + 1) return 0;
        var inner = docId[(open + 1)..close];
        var count = 1;
        var depth = 0;
        foreach (var c in inner)
        {
            if (c is '{' or '[') depth++;
            else if (c is '}' or ']') depth--;
            else if (c == ',' && depth == 0) count++;
        }
        return count;
    }
}
