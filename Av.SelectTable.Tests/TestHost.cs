using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Avalonia.VisualTree;
using System.Reflection;

namespace Av.SelectTable.Tests;

/// <summary>
/// SelectTable 测试宿主：真实主题注入（ThemeBuilder + 三组件 Generic）+ 弹层/面板等待 + 桥接事件反射触发。
/// 视觉类断言必须真实主题（同 Av.Select.Tests 经验回填）；弹层内容上树有异步时序，需轮询。
/// </summary>
internal static class TestHost
{
    public const string KeysTomlPath = @"D:\Avalonia_Project\Design\Design\Themes\keys.toml";

    /// <summary>主题注入：面板依赖 Select/DataGrid 两组件主题（SelectTable 模板内部承载 DataGrid，
    /// 其模板/默认样式由 Av.DataGrid.Generic 提供）——三者全挂 + 真实 keys 主题。</summary>
    public static void EnsureThemeLoaded()
    {
        foreach (var uri in new[]
        {
            "avares://Av.Select/Themes/Generic.axaml",
            "avares://Av.DataGrid/Themes/Generic.axaml",
            "avares://Av.SelectTable/Themes/Generic.axaml",
        })
        {
            var styles = (Avalonia.Styling.Styles)AvaloniaXamlLoader.Load(new Uri(uri));
            Application.Current!.Styles.Add(styles);
        }

        var theme = Av.Theme.Runtime.ThemeBuilder.Build(new Av.Theme.Runtime.ThemeBuilder.Options
        {
            Name = "selecttable-panel-tests",
            IsDark = false,
            KeysTomlPath = KeysTomlPath,
        }).Theme;
        Av.Theme.Runtime.ThemeManager.Instance.Apply(theme);
    }

    public static Window Mount(Control content, int width = 640, int height = 480)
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

    /// <summary>面板模板内的 DataGrid（视觉子树查找，弹层内亦可用）。</summary>
    public static Av.DataGrid.DataGrid DataGridOf(Visual root)
        => WaitDescendant<Av.DataGrid.DataGrid>(root, "PART_DataGrid");

    /// <summary>轮询等待异步状态达成（DataGrid 列托管/勾选态等跨帧生效）。</summary>
    public static void WaitUntil(Func<bool> condition, string message, int maxTries = 80)
    {
        for (int i = 0; i < maxTries; i++)
        {
            if (condition()) return;
            Dispatcher.UIThread.RunJobs();
        }
        throw new Xunit.Sdk.XunitException($"等待超时：{message}");
    }

    /// <summary>桥接事件触发：DataGrid 的 OnItemCheckStatusChanged 为 protected，面板内实例不可子类化——
    /// 反射触发等价于"用户点了行/勾选列"后的 DataGrid 上报（DataGrid 自身写数据/镜像行为由 Av.DataGrid.Tests 覆盖）。</summary>
    public static void RaiseItemCheckStatusChanged(Av.DataGrid.DataGrid grid, object rowData, bool isChecked)
    {
        typeof(Av.DataGrid.DataGrid)
            .GetMethod("OnItemCheckStatusChanged", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(grid, new[] { rowData, isChecked });
    }
}

/// <summary>选择面板测试数据（含 IsSelected——自动列生成时应被排除）。</summary>
internal sealed class Material
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public bool IsSelected { get; set; }

    public static Material[] Samples() => new[]
    {
        new Material { Code = "QC-001", Name = "尿素", Category = "氮肥" },
        new Material { Code = "QC-002", Name = "复合肥", Category = "氮肥" },
        new Material { Code = "QK-101", Name = "磷酸二氢钾", Category = "磷钾肥" },
        new Material { Code = "ST-007", Name = "生物菌剂", Category = "生物肥" },
    };
}
