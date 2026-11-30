using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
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
/// AvTabItem 标签内容水平居中回归测试（2026-09-03 用户反馈：md/lg 无图标时文字不居中）。
/// <para>历史根因：模板 Grid Columns="Auto,*,Auto" 中 HeaderHost 直接置于 * 列，ContentPresenter
/// 被拉伸占满整列而文本靠左绘制——项 MinWidth 越大（SM 64 / MD 80 / LG 96）剩余空白越多，
/// 文字相对项中心越偏左（实测 SM -3px / MD -10px / LG -12px）。修复后图标 + 标签头作为内容组
/// 在 * 列水平居中、关闭按钮固定右列。</para>
/// <para>断言以「Header 实际字形（非布局矩形）的水平中心 ≈ 项的水平中心」为基准：TextBlock 被拉伸
/// 时其 Bounds 中心会掩盖靠左缺陷，故字形宽用同字体同文本的游离探针无约束测量求得。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTabsHeaderAlignmentTests
{
    private const string KeysTomlPath = @"D:\Avalonia_Project\Design\Design\Themes\keys.toml";

    // 每个 [AvaloniaFact] 重建 Application：样式与令牌每次注入，Styles 实例不能复用；
    // ThemeDefinition 是纯数据，跨用例缓存。
    private static ThemeDefinition? _themeDef;

    private static void EnsureThemeLoaded()
    {
        Application.Current!.Styles.Add(
            (Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.Tabs/Themes/Generic.axaml")));

        _themeDef ??= ThemeBuilder.Build(new ThemeBuilder.Options
        {
            Name = "tabs-align-test",
            IsDark = false,
            KeysTomlPath = KeysTomlPath,
        }).Theme;
        ThemeManager.Instance.Apply(_themeDef);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void No_Icon_Header_Text_Centered_In_Item_For_All_Sizes()
    {
        EnsureThemeLoaded();

        foreach (var size in new[] { TabsSize.SM, TabsSize.MD, TabsSize.LG })
        {
            var tabs = new AvTabs { Size = size, ItemsSource = new[] { "首页", "组件", "指南" } };
            var window = new Window { Width = 500, Height = 400, Content = tabs };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            try
            {
                var item = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(0));
                var offsetPx = HeaderTextCenterOffsetFromItemCenter(item);

                Assert.True(Math.Abs(offsetPx) <= 1.0,
                    $"{size} 无图标：Header 文字中心偏离项中心 {offsetPx:F1}px（应 ≤1px）");
            }
            finally
            {
                window.Close();
            }
        }
    }

    [AvaloniaFact]
    public void Md_Icon_And_Header_Group_Centered_In_Item()
    {
        EnsureThemeLoaded();

        var item = new AvTabItem
        {
            Header = "首页",
            Icon = new Avalonia.Controls.Shapes.Path
            {
                Data = StreamGeometry.Parse("M0,0 L16,0 L16,16 L0,16 Z"),
                Width = 16,
                Height = 16,
                Fill = Brushes.Red,
            },
        };
        var tabs = new AvTabs { Size = TabsSize.MD };
        tabs.Items.Add(item);

        var window = new Window { Width = 500, Height = 400, Content = tabs };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            var icon = FindDescendant<ContentControl>(item, TabItemParts.Icon)
                ?? throw new InvalidOperationException("未找到 PART_Icon（真实主题未应用？）");
            var headerHost = FindDescendant<ContentPresenter>(item, TabItemParts.HeaderHost)
                ?? throw new InvalidOperationException("未找到 PART_HeaderHost");
            var text = FindDescendant<TextBlock>(headerHost)
                ?? throw new InvalidOperationException("PART_HeaderHost 内未找到文本呈现");

            // 内容组 = 图标左缘 → 文字右缘；组中心应 ≈ 项中心（图标 + 文字成组居中，而非文字居中于剩余区）
            var iconLeftOnItem = icon.TranslatePoint(new Avalonia.Point(0, 0), item)
                ?? throw new InvalidOperationException("TranslatePoint 失败（未布局？）");
            var textStartOnItem = text.TranslatePoint(new Avalonia.Point(0, 0), item)
                ?? throw new InvalidOperationException("TranslatePoint 失败（未布局？）");
            var textRightOnItem = textStartOnItem.X + NaturalGlyphWidth(text);

            var groupCenterX = (iconLeftOnItem.X + textRightOnItem) / 2;
            var itemCenterX = item.Bounds.Width / 2;
            var offsetPx = groupCenterX - itemCenterX;

            Assert.True(Math.Abs(offsetPx) <= 1.5,
                $"md 有图标：内容组中心偏离项中心 {offsetPx:F1}px（应 ≤1.5px）");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// Header 字形中心相对项水平中心的偏移（正=偏右，负=偏左）。
    /// 注意：不能用 TextBlock.Bounds 中心——stretch 布局下 TextBlock 占据整列宽（Bounds 中心恰在列
    /// 中心），会掩盖"字形靠左"的缺陷。字形绘制起点即 TextBlock 原点，字形宽用同字体同文本的
    /// 游离探针无约束测量求得。
    /// </summary>
    private static double HeaderTextCenterOffsetFromItemCenter(AvTabItem item)
    {
        var headerHost = FindDescendant<ContentPresenter>(item, TabItemParts.HeaderHost)
            ?? throw new InvalidOperationException("未找到 PART_HeaderHost（真实主题未应用？）");
        var textBlock = FindDescendant<TextBlock>(headerHost)
            ?? throw new InvalidOperationException("PART_HeaderHost 内未找到文本呈现");

        var glyphStartOnItem = textBlock.TranslatePoint(new Avalonia.Point(0, 0), item)
            ?? throw new InvalidOperationException("TranslatePoint 失败（未布局？）");

        var glyphCenterOnItem = glyphStartOnItem.X + NaturalGlyphWidth(textBlock) / 2;
        var itemCenterX = item.Bounds.Width / 2;
        return glyphCenterOnItem - itemCenterX;
    }

    /// <summary>文本字形自然宽度：以同字体同文本的游离 TextBlock 无约束测量（避免 stretch 布局干扰）。</summary>
    private static double NaturalGlyphWidth(TextBlock textBlock)
    {
        var probe = new TextBlock
        {
            Text = textBlock.Text,
            FontSize = textBlock.FontSize,
            FontFamily = textBlock.FontFamily,
            FontStyle = textBlock.FontStyle,
            FontWeight = textBlock.FontWeight,
        };
        probe.Measure(Size.Infinity);
        return probe.DesiredSize.Width;
    }

    /// <summary>深度优先查找可视化后代中指定类型（可选按名称）的第一个元素。</summary>
    private static T? FindDescendant<T>(Visual root, string? name = null) where T : class
    {
        foreach (var child in root.GetVisualChildren())
        {
            if (child is T match && (name is null || (child as Control)?.Name == name))
            {
                return match;
            }
            if (FindDescendant<T>(child, name) is { } found)
            {
                return found;
            }
        }
        return null;
    }
}
