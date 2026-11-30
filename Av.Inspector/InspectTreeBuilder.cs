using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.VisualTree;

namespace Av.Inspector;

/// <summary>
/// 可视树构建：在 UI 线程递归遍历可视子级，输出 InspectNode。
/// Bounds 取 TransformedBounds（屏幕坐标，逻辑像素）。
/// </summary>
public static class InspectTreeBuilder
{
    private static int _nextId;
    private static readonly Dictionary<int, AvaloniaObject> ObjectsById = new();

    /// <summary>构建当前应用所有顶层窗口的信息（含树）。须在 UI 线程调用。</summary>
    public static List<WindowInfo> BuildAll(string[]? props)
    {
        _nextId = 0;
        ObjectsById.Clear();
        var result = new List<WindowInfo>();
        foreach (var window in EnumerateWindows())
        {
            var info = new WindowInfo
            {
                Title = window.Title ?? "",
                Position = window.Position,
                RenderScaling = window.RenderScaling,
                ClientSize = window.ClientSize,
                Root = BuildNode(window, props),
            };
            result.Add(info);
        }
        return result;
    }

    /// <summary>按 id 查找节点（须先 BuildAll）。</summary>
    public static InspectNode? FindById(WindowInfo window, int id)
    {
        if (window.Root == null) return null;
        var stack = new Stack<InspectNode>();
        stack.Push(window.Root);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            if (node.Id == id) return node;
            for (int i = node.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(node.Children[i]);
            }
        }
        return null;
    }

    /// <summary>按 id 查找底层可视对象（全量属性查询用，须先 BuildAll）。</summary>
    public static AvaloniaObject? FindObject(int id)
        => ObjectsById.TryGetValue(id, out var o) ? o : null;

    private static IEnumerable<Window> EnumerateWindows()
    {
        var app = Application.Current;
        if (app == null) return Enumerable.Empty<Window>();
        // Avalonia 12：Application.Windows 已移除，改走 ClassicDesktopStyleApplicationLifetime.Windows
        var lifetime = app.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
        if (lifetime == null) return Enumerable.Empty<Window>();
        return lifetime.Windows.Where(w => w.IsVisible).ToList();
    }

    private static InspectNode BuildNode(Visual visual, string[]? props)
    {
        var node = new InspectNode
        {
            Id = _nextId++,
            Type = visual.GetType().Name,
            Name = (visual as Control)?.Name,
            Classes = visual.Classes.Count > 0 ? visual.Classes.ToList() : null,
            Visible = visual.IsVisible,
        };
        if (visual is AvaloniaObject ao)
        {
            ObjectsById[node.Id] = ao;
        }

        var screen = GetScreenBounds(visual);
        if (screen.HasValue)
        {
            node.HasBounds = true;
            node.Bounds = screen.Value;
        }
        if (props != null && props.Length > 0 && visual is AvaloniaObject ao2)
        {
            var dict = new Dictionary<string, object?>();
            foreach (var name in props)
            {
                dict[name] = PropertyReader.Read(ao2, name);
            }
            node.Props = dict;
        }

        foreach (var child in visual.GetVisualChildren())
        {
            node.Children.Add(BuildNode(child, props));
        }
        return node;
    }

    /// <summary>
    /// 屏幕坐标矩形（逻辑像素）：PointToScreen 取两个对角点，除以 RenderScaling 还原逻辑单位。
    /// 不可见/未挂树/布局未完成 → null。
    /// </summary>
    private static Rect? GetScreenBounds(Visual visual)
    {
        if (!visual.IsVisible)
        {
            return null;
        }
        try
        {
            var size = visual.Bounds.Size;
            if (size.Width < 0 || size.Height < 0)
            {
                return null;
            }
            var topLeft = visual.PointToScreen(new Point(0, 0));
            var bottomRight = visual.PointToScreen(new Point(size.Width, size.Height));
            var scaling = TopLevel.GetTopLevel(visual)?.RenderScaling ?? 1.0;
            return new Rect(
                topLeft.X / scaling,
                topLeft.Y / scaling,
                (bottomRight.X - topLeft.X) / scaling,
                (bottomRight.Y - topLeft.Y) / scaling);
        }
        catch
        {
            return null;
        }
    }
}
