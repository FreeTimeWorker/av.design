using System.Collections.Generic;
using System.Text.Json.Serialization;
using Avalonia;

namespace Av.Inspector;

/// <summary>
/// 可视树节点（JSON 序列化目标，camelCase 输出）。
/// Bounds 为 TransformedBounds 的屏幕坐标（Avalonia 逻辑像素，含窗口位置偏移）。
/// HasBounds=false 表示元素不可见或未参与布局（IsVisible=false 时 TransformedBounds 为 null）。
/// </summary>
public sealed class InspectNode
{
    /// <summary>遍历序号（每次 /tree 重建时从 0 递增，/element 用同一棵重建树查找）。</summary>
    public int Id { get; set; }

    /// <summary>元素类型短名（<c>visual.GetType().Name</c>，如 <c>Border</c> / <c>TextBlock</c> / <c>AvNavMenu</c>，不含命名空间）。JSON 键 <c>type</c>。</summary>
    public required string Type { get; set; }

    /// <summary>Control.Name（模板内为 PART_xxx）。</summary>
    public string? Name { get; set; }

    /// <summary>Classes 集合（含 :pseudo 伪类与普通类，如 [":selected", "topmenu-item"]）。</summary>
    public List<string>? Classes { get; set; }

    /// <summary>IsVisible 当前值（含继承性）。</summary>
    public bool Visible { get; set; }

    /// <summary>TransformedBounds 是否有效（false = 不可见/未布局）。</summary>
    public bool HasBounds { get; set; }

    /// <summary>屏幕坐标矩形（x/y 为左上角，w/h 为宽高，逻辑像素）。</summary>
    public Rect? Bounds { get; set; }

    /// <summary>按需查询的属性（/tree?props= 或 /element?props= 时填充；值为渲染管线解析后的实际值）。</summary>
    public Dictionary<string, object?>? Props { get; set; }

    /// <summary>
    /// 可视子节点（按可视树的渲染顺序递归排列）。只读集合、恒非 null（叶子节点为空集合）；
    /// JSON 键 <c>children</c>，嵌套深度上限由序列化选项放开到 1024（默认 64 会被 DataGrid/Tabs 之类的深层模板误判为循环引用）。
    /// </summary>
    public List<InspectNode> Children { get; } = new();
}

/// <summary>窗口信息（/info 与 /tree 顶层）。</summary>
public sealed class WindowInfo
{
    /// <summary>窗口标题（<c>Window.Title</c>；标题为 null 时输出空字符串，不会输出 null）。JSON 键 <c>title</c>。</summary>
    public required string Title { get; set; }

    /// <summary>窗口位置（屏幕像素点）。</summary>
    public PixelPoint Position { get; set; }

    /// <summary>DPI 缩放因子（截图标注换算用：截图像素 = 逻辑像素 × RenderScaling）。</summary>
    public double RenderScaling { get; set; }

    /// <summary>客户区尺寸（逻辑像素，不含系统标题栏与边框；即 <c>Window.ClientSize</c>，JSON 输出 <c>{"w","h"}</c>）。</summary>
    public Size ClientSize { get; set; }

    /// <summary>
    /// 该窗口的可视树根节点（由 <c>InspectTreeBuilder.BuildAll</c> 生成）。构建时恒被赋值，因此正常流程下非 null；
    /// 类型可空只是为"未构建/手工构造 WindowInfo"留余地。JSON 键 <c>root</c>。
    /// </summary>
    public InspectNode? Root { get; set; }
}

/// <summary>Rect → {"x","y","w","h"}（避免默认序列化冗余输出 position/size）。</summary>
public sealed class RectJsonConverter : JsonConverter<Rect>
{
    /// <summary>不支持反序列化：本转换器只用于输出，任何输入形状都直接抛 <see cref="System.NotSupportedException"/>（调用方不要指望能读回 Rect）。</summary>
    public override Rect Read(ref System.Text.Json.Utf8JsonReader reader, System.Type typeToConvert, System.Text.Json.JsonSerializerOptions options)
        => throw new System.NotSupportedException();

    /// <summary>把 <see cref="Rect"/> 写成对象 <c>{"x": double, "y": double, "w": double, "h": double}</c>（逻辑像素，x/y 为左上角），
    /// 而不是默认序列化那样连带产出 position / size 等派生成员。</summary>
    public override void Write(System.Text.Json.Utf8JsonWriter writer, Rect value, System.Text.Json.JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteNumber("x", value.X);
        writer.WriteNumber("y", value.Y);
        writer.WriteNumber("w", value.Width);
        writer.WriteNumber("h", value.Height);
        writer.WriteEndObject();
    }
}

/// <summary>PixelPoint → {"x","y"}。</summary>
public sealed class PixelPointJsonConverter : JsonConverter<PixelPoint>
{
    /// <summary>不支持反序列化：本转换器只用于输出，任何输入形状都直接抛 <see cref="System.NotSupportedException"/>。</summary>
    public override PixelPoint Read(ref System.Text.Json.Utf8JsonReader reader, System.Type typeToConvert, System.Text.Json.JsonSerializerOptions options)
        => throw new System.NotSupportedException();

    /// <summary>把 <see cref="PixelPoint"/> 写成对象 <c>{"x": int, "y": int}</c>（屏幕物理像素整数、小写键名），供截图坐标换算直接消费。</summary>
    public override void Write(System.Text.Json.Utf8JsonWriter writer, PixelPoint value, System.Text.Json.JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteNumber("x", value.X);
        writer.WriteNumber("y", value.Y);
        writer.WriteEndObject();
    }
}

/// <summary>Size → {"w","h"}。</summary>
public sealed class SizeJsonConverter : JsonConverter<Size>
{
    /// <summary>不支持反序列化：本转换器只用于输出，任何输入形状都直接抛 <see cref="System.NotSupportedException"/>。</summary>
    public override Size Read(ref System.Text.Json.Utf8JsonReader reader, System.Type typeToConvert, System.Text.Json.JsonSerializerOptions options)
        => throw new System.NotSupportedException();

    /// <summary>把 <see cref="Size"/> 写成对象 <c>{"w": double, "h": double}</c>（逻辑像素、短键名），而非默认序列化的 <c>width</c>/<c>height</c>。</summary>
    public override void Write(System.Text.Json.Utf8JsonWriter writer, Size value, System.Text.Json.JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteNumber("w", value.Width);
        writer.WriteNumber("h", value.Height);
        writer.WriteEndObject();
    }
}
