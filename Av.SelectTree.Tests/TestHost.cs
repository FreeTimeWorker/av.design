using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Avalonia.VisualTree;
using TreeControl = Av.Tree.Tree;

namespace Av.SelectTree.Tests;

/// <summary>
/// SelectTree 测试宿主：真实主题注入（ThemeBuilder + Select/Tree/SelectTree 三组件 Generic）+ 树/覆盖层查找。
/// 视觉类断言必须真实主题（同 Av.Select.Tests 经验回填 §7.5.1）。
/// </summary>
internal static class TestHost
{
    public const string KeysTomlPath = @"D:\Avalonia_Project\Design\Design\Themes\keys.toml";

    /// <summary>主题注入：面板依赖 Select/Tree 两组件主题（SelectTree 模板内部承载 Tree，
    /// Tree 模板/默认样式由 Av.Tree.Generic 提供）——三者全挂 + 真实 keys 主题。</summary>
    public static void EnsureThemeLoaded()
    {
        foreach (var uri in new[]
        {
            "avares://Av.Select/Themes/Generic.axaml",
            "avares://Av.Tree/Themes/Generic.axaml",
            "avares://Av.SelectTree/Themes/Generic.axaml",
        })
        {
            var styles = (Avalonia.Styling.Styles)AvaloniaXamlLoader.Load(new Uri(uri));
            Application.Current!.Styles.Add(styles);
        }

        var theme = Av.Theme.Runtime.ThemeBuilder.Build(new Av.Theme.Runtime.ThemeBuilder.Options
        {
            Name = "selecttree-panel-tests",
            IsDark = false,
            KeysTomlPath = KeysTomlPath,
        }).Theme;
        Av.Theme.Runtime.ThemeManager.Instance.Apply(theme);
    }

    public static Window Mount(Control content, int width = 640, int height = 520)
    {
        EnsureThemeLoaded();
        var window = new Window { Width = width, Height = height };
        window.Content = content;
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    public static T WaitDescendant<T>(Visual root, string? name = null, int maxTries = 80) where T : Control
    {
        for (int i = 0; i < maxTries; i++)
        {
            var found = Descendant<T>(root, name);
            if (found != null) return found;
            Dispatcher.UIThread.RunJobs();
        }
        throw new Xunit.Sdk.XunitException(
            $"等待超时：未出现 {typeof(T).Name}{(name == null ? "" : $"（{name}）")}（模板未应用或弹层未上树）");
    }

    public static T? Descendant<T>(Visual root, string? name = null) where T : Control
        => root.GetVisualDescendants().OfType<T>().FirstOrDefault(c => name == null || c.Name == name);

    /// <summary>面板模板内的 Tree（视觉子树查找，弹层内亦可用）。</summary>
    public static TreeControl TreeOf(Visual root) => WaitDescendant<TreeControl>(root, "PART_Tree");

    public static TextBlock? EmptyTextOf(Visual root) => Descendant<TextBlock>(root, "PART_EmptyText");

    public static void WaitUntil(Func<bool> condition, string message, int maxTries = 80)
    {
        for (int i = 0; i < maxTries; i++)
        {
            if (condition()) return;
            Dispatcher.UIThread.RunJobs();
        }
        throw new Xunit.Sdk.XunitException($"等待超时：{message}");
    }

    /// <summary>向目标控件合成一次左键按下（驱动面板内 Tree 的行点击路径：PointerPressed 冒泡到 MainGrid）。</summary>
    public static void PressLeft(Control target, Control rootControl)
    {
        var args = new PointerPressedEventArgs(
            source: target,
            pointer: Mouse,
            rootVisual: rootControl,
            rootVisualPosition: new Point(5, 5),
            timestamp: 0,
            properties: LeftPress,
            modifiers: KeyModifiers.None,
            clickCount: 1);
        target.RaiseEvent(args);
        Dispatcher.UIThread.RunJobs();
    }

    private static readonly IPointer Mouse = new Pointer(1, PointerType.Mouse, isPrimary: true);

    private static readonly PointerPointProperties LeftPress =
        new(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);
}

/// <summary>SelectTree 测试数据：扁平 Id/ParentId 机构树（Id 字符串，避免 int 装箱歧义）。</summary>
internal sealed class OrgNode
{
    public string Id { get; set; } = "";
    public string ParentId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public bool IsSelected { get; set; }
}

internal static class OrgSamples
{
    /// <summary>6 节点两枝：R1 农业农村局（C1 农产品质量安全监管科 → GC1 质量检测中心；C2 农资监管科），
    /// R2 市场监督管理局（C3 执法稽查大队）。</summary>
    public static OrgNode[] All() => new[]
    {
        new OrgNode { Id = "R1", Name = "市农业农村局", Code = "ORG-01" },
        new OrgNode { Id = "C1", ParentId = "R1", Name = "农产品质量安全监管科", Code = "QK-001" },
        new OrgNode { Id = "GC1", ParentId = "C1", Name = "质量检测中心", Code = "JC-001" },
        new OrgNode { Id = "C2", ParentId = "R1", Name = "农资监管科", Code = "NZ-002" },
        new OrgNode { Id = "R2", Name = "市市场监督管理局", Code = "ORG-02" },
        new OrgNode { Id = "C3", ParentId = "R2", Name = "执法稽查大队", Code = "ZF-001" },
    };
}
