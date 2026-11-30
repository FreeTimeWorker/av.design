using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;
using Path = Avalonia.Controls.Shapes.Path;

namespace Av.Select.Tests;

/// <summary>
/// Select 下拉项选中视觉的「真实集成」复现测试（2026-09-05）。
/// 走完整链路——Select 打开下拉 → ItemsControl realized → 选中 → 断言项内 SelectItem.IsSelected
/// 驱动 accent 文字 + 右端勾 + 容器 :selected。参照 TopMenu popup 测试注入真实主题
/// （视觉类 headless 断言必须 ThemeBuilder + ThemeManager.Apply，仅 fallback 会失真）。
/// </summary>
[Collection("Avalonia")]
public class SelectSelectionVisualIntegrationTests
{
    private const string KeysTomlPath = @"D:\Avalonia_Project\Design\Design\Themes\keys.toml";

    private static void EnsureThemeLoaded()
    {
        var styles = (Avalonia.Styling.Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.Select/Themes/Generic.axaml"));
        Application.Current!.Styles.Add(styles);

        var theme = Av.Theme.Runtime.ThemeBuilder.Build(new Av.Theme.Runtime.ThemeBuilder.Options
        {
            Name = "select-selection-visual-integration",
            IsDark = false,
            KeysTomlPath = KeysTomlPath,
        }).Theme;
        Av.Theme.Runtime.ThemeManager.Instance.Apply(theme);
    }

    private static T? FindAncestor<T>(Avalonia.Visual v) where T : class
        => v.GetVisualAncestors().OfType<T>().FirstOrDefault();

    private static Window Mount(Select select)
    {
        EnsureThemeLoaded();
        var window = new Window { Width = 420, Height = 340 };
        window.Content = select;
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static IBrush? AccentBrush(Window w)
        => ResourceNodeExtensions.TryFindResource(w, "Av.Brush.Select.Accent", out var r) ? r as IBrush : null;

    [AvaloniaFact]
    public void DropDown_Opens_With_Realized_SelectItems()
    {
        var select = new Select { ItemsSource = new[] { "苹果", "香蕉", "樱桃" }, Width = 200, IsDropDownOpen = true };
        var window = Mount(select);
        try
        {
            var items = window.GetVisualDescendants().OfType<SelectItem>().ToList();
            Assert.NotEmpty(items); // 弹层内 SelectItem 已实现（若空=ItemsControl 未 realized 或模板未走 SelectItemTemplate）
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Single_Selected_Item_Shows_Accent_Text_And_Check()
    {
        var select = new Select { ItemsSource = new[] { "苹果", "香蕉", "樱桃" }, Width = 200, IsDropDownOpen = true };
        var window = Mount(select);
        try
        {
            var items = window.GetVisualDescendants().OfType<SelectItem>().ToList();
            Assert.NotEmpty(items);

            select.SelectedItem = "香蕉";
            Dispatcher.UIThread.RunJobs();

            var selected = items.Single(i => Equals(i.DataContext, "香蕉"));
            Assert.True(selected.IsSelected, "SelectItem.IsSelected 应随 SelectedItem 绑定置位");

            var container = FindAncestor<SelectItemContainer>(selected);
            Assert.NotNull(container);
            Assert.True(container!.IsSelected, "容器 :selected 应同步");

            // 文字转 accent 主题色
            var text = selected.GetVisualDescendants().OfType<TextBlock>()
                .FirstOrDefault(t => t.Text == "香蕉");
            Assert.NotNull(text);
            var fg = text!.Foreground as ISolidColorBrush;
            var accent = AccentBrush(window) as ISolidColorBrush;
            Assert.NotNull(fg);
            Assert.NotNull(accent);
            Assert.Equal(accent!.Color, fg!.Color);

            // 右端勾可见
            var check = selected.GetVisualDescendants().OfType<Path>()
                .FirstOrDefault(p => p.Name == "PART_CheckMark");
            Assert.NotNull(check);
            Assert.True(check!.IsVisible, "选中勾应可见");
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void MultiSelect_Selected_Item_Shows_Accent_Text_And_Check()
    {
        var select = new Select
        {
            IsMultiSelect = true,
            ItemsSource = new[] { "苹果", "香蕉", "樱桃" },
            Width = 200,
            IsDropDownOpen = true,
            IsFilterEnabled = false,
        };
        var window = Mount(select);
        try
        {
            var items = window.GetVisualDescendants().OfType<SelectItem>().ToList();
            Assert.NotEmpty(items);
            Assert.DoesNotContain(items.SelectMany(i => i.GetVisualDescendants().OfType<CheckBox>()), c => true); // 无复选框

            select.ToggleItemSelection("香蕉"); // 等价行点击的切换
            Dispatcher.UIThread.RunJobs();

            var selected = items.Single(i => Equals(i.DataContext, "香蕉"));
            Assert.True(selected.IsSelected, "多选已选项 IsSelected 应置位");
            Assert.True(selected.IsSelected && FindAncestor<SelectItemContainer>(selected)!.IsSelected);

            var check = selected.GetVisualDescendants().OfType<Path>()
                .FirstOrDefault(p => p.Name == "PART_CheckMark");
            Assert.NotNull(check);
            Assert.True(check!.IsVisible, "多选已选项也应显示右端勾");

            // 未选项无勾
            var unselected = items.First(i => Equals(i.DataContext, "苹果"));
            var uncheck = unselected.GetVisualDescendants().OfType<Path>()
                .FirstOrDefault(p => p.Name == "PART_CheckMark");
            Assert.NotNull(uncheck);
            Assert.False(uncheck!.IsVisible, "未选项勾应隐藏");
        }
        finally { window.Close(); }
    }
}
