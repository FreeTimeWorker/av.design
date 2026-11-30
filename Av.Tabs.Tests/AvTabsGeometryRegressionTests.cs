using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Shapes;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Tabs.Controls;
using Av.Tabs.Enums;
using Av.Tabs.Models;
using Av.Theme.Runtime;
using Xunit;

namespace Av.Tabs.Tests;

/// <summary>
/// AvTabs 位置布局与按钮图标居中的几何回归测试（2026-09-03）。
/// <para>1. Bottom/Right：模板 PART_Root 的 Row/ColumnDefinitions 静态为 Auto,*，Bottom 时 TabArea
/// 被位置样式移入 Row1（star）导致标签区被拉伸填满窗口（实测高 352/400，指示条与文字相隔整条空白）；
/// Right 同理列被拉伸。修复：代码按 Position 反转向/列（Bottom=[*,Auto]，Right=[*,Auto]），
/// 断言标签区不再 star 拉伸、项保持 40px 档高。</para>
/// <para>2. AddButton/CloseButton 图标：Shape（Stretch=None）渲染不做几何平移，Path 若设
/// HorizontalAlignment/VerticalAlignment=Center 会按几何 AABB 收缩槽位，内容相对按钮中心偏移
/// AABB.Position（实测「＋」偏右下 3px）。修复：Path 保持默认 Stretch 填满承载 Border。
/// 断言几何内容中心（Path 布局原点 + Data AABB 中心）≈ 按钮中心。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTabsGeometryRegressionTests
{
    private const string KeysTomlPath = @"D:\Avalonia_Project\Design\Design\Themes\keys.toml";

    private static ThemeDefinition? _themeDef;

    private static void EnsureThemeLoaded()
    {
        Application.Current!.Styles.Add(
            (Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.Tabs/Themes/Generic.axaml")));

        _themeDef ??= ThemeBuilder.Build(new ThemeBuilder.Options
        {
            Name = "tabs-geometry-test",
            IsDark = false,
            KeysTomlPath = KeysTomlPath,
        }).Theme;
        ThemeManager.Instance.Apply(_themeDef);
        Dispatcher.UIThread.RunJobs();
    }

    private static Window Mount(AvTabs tabs)
    {
        var window = new Window { Width = 500, Height = 400, Content = tabs };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static T PartOf<T>(AvTabs tabs, string name) where T : class
    {
        var field = typeof(AvTabs).GetField("_part" + name.Substring("PART_".Length),
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        return Assert.IsType<T>(field!.GetValue(tabs));
    }

    [AvaloniaFact]
    public void Bottom_And_Right_TabArea_Not_Stretched_By_Star_Axis()
    {
        EnsureThemeLoaded();

        // Bottom：TabArea 在窗口底部，高度≈项高（40 + 边框/留白），不得被 star 行拉满
        var bottom = new AvTabs
        {
            Position = TabsPosition.Bottom,
            Size = TabsSize.MD,
            SelectedIndex = 0,
            ItemsSource = new[] { "首页", "组件", "指南" },
        };
        var w1 = Mount(bottom);
        try
        {
            var tabArea = PartOf<Border>(bottom, TabsParts.TabArea);
            var item = Assert.IsType<AvTabItem>(bottom.ContainerFromIndex(0));
            Assert.InRange(tabArea.Bounds.Height, 30, 60);
            Assert.InRange(item.Bounds.Height, 30, 50);
            Assert.InRange(item.Bounds.Width, 70, 90);
        }
        finally
        {
            w1.Close();
        }

        // Right：TabArea 贴右缘，宽度≈项宽，不得被 star 列拉满
        var right = new AvTabs
        {
            Position = TabsPosition.Right,
            Size = TabsSize.MD,
            SelectedIndex = 0,
            ItemsSource = new[] { "首页", "组件", "指南" },
        };
        var w2 = Mount(right);
        try
        {
            var tabArea = PartOf<Border>(right, TabsParts.TabArea);
            var item = Assert.IsType<AvTabItem>(right.ContainerFromIndex(0));
            Assert.InRange(tabArea.Bounds.Width, 60, 120);
            Assert.InRange(item.Bounds.Width, 70, 90);
        }
        finally
        {
            w2.Close();
        }
    }

    [AvaloniaFact]
    public void Segment_Selected_Text_Uses_Dark_Primary_For_Capsule_Contrast()
    {
        EnsureThemeLoaded();

        var tabs = new AvTabs
        {
            Position = TabsPosition.Top,
            Variant = TabsVariant.Segment,
            Size = TabsSize.MD,
            SelectedIndex = 0,
            ItemsSource = new[] { "首页", "组件", "指南" },
        };
        var window = Mount(tabs);
        try
        {
            var item0 = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(0));
            var item1 = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(1));
            var text0 = GetVisualDescendants(item0).OfType<TextBlock>().First();
            var text1 = GetVisualDescendants(item1).OfType<TextBlock>().First();

            var found = Application.Current!.Resources.TryGetResource("Av.Brush.Primary.700", null, out var darkPrimaryObj);
            var darkPrimary = darkPrimaryObj as ISolidColorBrush;
            Assert.True(found, "Av.Brush.Primary.700 资源未注入（ThemeManager 主题未生效？）");
            Assert.NotNull(darkPrimary);

            var fg0 = Assert.IsType<SolidColorBrush>(text0.Foreground);
            var fg1 = Assert.IsType<SolidColorBrush>(text1.Foreground);

            // 选中文字 = 深档主色（白胶囊上保证对比），未选中保持 Item.Foreground 灰系
            Assert.Equal(darkPrimary.Color, fg0.Color);
            Assert.NotEqual(fg0.Color, fg1.Color);

            // 深档相对胶囊（近白）对比应明显强于原主色（亮度差）
            var capsuleBg = Assert.IsType<SolidColorBrush>(PartOf<Border>(tabs, TabsParts.InkBar).Background);
            double diff0 = Math.Abs(RelativeLuminance(fg0.Color) - RelativeLuminance(capsuleBg.Color));
            Assert.True(diff0 > 0.3, $"Segment 选中文字与胶囊背景亮度差仅 {diff0:F2}（应 >0.3）");
        }
        finally
        {
            window.Close();
        }
    }

    private static double RelativeLuminance(Color c)
    {
        double Linearize(byte v)
        {
            double s = v / 255.0;
            return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Linearize(c.R) + 0.7152 * Linearize(c.G) + 0.0722 * Linearize(c.B);
    }

    [AvaloniaFact]
    public void Bottom_InkBar_Touches_Item_Top_Without_Overlapping_Text()
    {
        EnsureThemeLoaded();

        var tabs = new AvTabs
        {
            Position = TabsPosition.Bottom,
            Size = TabsSize.MD,
            SelectedIndex = 0,
            ItemsSource = new[] { "首页", "组件", "指南" },
        };
        var window = Mount(tabs);
        try
        {
            var item = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(0));
            var ink = PartOf<Border>(tabs, TabsParts.InkBar);
            var presenter = PartOf<ItemsPresenter>(tabs, TabsParts.ItemsPresenter);
            var tt = Assert.IsType<TranslateTransform>(ink.RenderTransform);

            // Bottom 指示条贴标签区顶部（AntD 惯例：内容侧），不遮文字（文字垂直居中于 40px 项）
            Assert.True(ink.IsVisible);
            Assert.Equal(0, tt.Y, 1);
            Assert.Equal(item.Bounds.Width, ink.Width, 1);

            var text = GetVisualDescendants(item).OfType<TextBlock>().First();
            var textStartOnItem = text.TranslatePoint(new Point(0, 0), item)!.Value;
            Assert.True(textStartOnItem.Y > ink.Height + 4,
                $"Bottom 指示条应位于文字上方且不重叠：ink 高 {ink.Height}、文字起点 y={textStartOnItem.Y}");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void AddButton_Glyph_Centered_In_Button()
    {
        EnsureThemeLoaded();

        var tabs = new AvTabs
        {
            Size = TabsSize.MD,
            AddButton = true,
            ItemsSource = new[] { "首页", "组件", "指南" },
        };
        var window = Mount(tabs);
        try
        {
            var button = GetVisualDescendants(window).OfType<Button>().First(b => b.Name == TabsParts.AddButton);
            var bg = GetVisualDescendants(button).OfType<Border>().First(b => b.Name == "PART_AddButtonBg");
            var path = GetVisualDescendants(bg).OfType<Avalonia.Controls.Shapes.Path>().First();

            var bgCenter = bg.TranslatePoint(new Point(bg.Bounds.Width / 2, bg.Bounds.Height / 2), button)!.Value;
            var glyphCenter = GlyphCenterOn(path, button);
            var delta = glyphCenter - bgCenter;

            Assert.True(Math.Abs(delta.X) <= 0.5 && Math.Abs(delta.Y) <= 0.5,
                $"「＋」几何中心相对按钮中心偏移 ({delta.X:F1},{delta.Y:F1})（应 ≤0.5px）");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void CloseButton_Glyph_Centered_In_Button()
    {
        EnsureThemeLoaded();

        var tabs = new AvTabs
        {
            Size = TabsSize.MD,
            Closable = true,
            SelectedIndex = 0,
            ItemsSource = new[] { "首页", "组件", "指南" },
        };
        var window = Mount(tabs);
        try
        {
            var item = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(0));
            var button = GetVisualDescendants(item).OfType<Button>().First(b => b.Name == TabItemParts.CloseButton);
            var path = GetVisualDescendants(button).OfType<Avalonia.Controls.Shapes.Path>().First();

            var glyphCenter = GlyphCenterOn(path, button);
            var buttonCenter = new Point(button.Bounds.Width / 2, button.Bounds.Height / 2);
            var delta = glyphCenter - buttonCenter;

            Assert.True(Math.Abs(delta.X) <= 0.5 && Math.Abs(delta.Y) <= 0.5,
                $"「×」几何中心相对按钮中心偏移 ({delta.X:F1},{delta.Y:F1})（应 ≤0.5px）");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Path 几何内容中心（相对参照控件）：布局原点 + Data AABB 中心。</summary>
    private static Point GlyphCenterOn(Avalonia.Controls.Shapes.Path path, Visual reference)
    {
        var origin = path.TranslatePoint(new Point(0, 0), reference)
            ?? throw new InvalidOperationException("TranslatePoint 失败（未布局？）");
        var bounds = path.Data!.Bounds;
        return new Point(origin.X + bounds.X + bounds.Width / 2, origin.Y + bounds.Y + bounds.Height / 2);
    }

    private static System.Collections.Generic.IEnumerable<Visual> GetVisualDescendants(Visual root)
    {
        foreach (var child in root.GetVisualChildren())
        {
            yield return child;
            foreach (var grand in GetVisualDescendants(child))
            {
                yield return grand;
            }
        }
    }
}
