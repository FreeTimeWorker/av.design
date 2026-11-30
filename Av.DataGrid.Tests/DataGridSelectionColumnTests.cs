using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using Av.Columns;
using Xunit;

namespace Av.DataGrid.Tests;

/// <summary>
/// DataGrid EnsureSelectionColumn 逻辑测试（IsMultiple=true 时自动在 Columns[0] 插入 SelectionColumn）。
/// 该逻辑位于 OnApplyTemplate 中，headless 下通过程序化 FuncControlTemplate + Window.Show() 触发。
/// 规格：Document/Av.DataGrid.md §3.3 / §5.2；以代码行为为准（Av.DataGrid/DataGrid.cs: EnsureSelectionColumn）。
/// </summary>
[Collection("Avalonia")]
public class DataGridSelectionColumnTests
{
    /// <summary>
    /// 程序化最小模板（与 DataGrid.Template.axaml 结构一致：HeaderGrid + PART_ScrollViewer + MainGrid）。
    /// 说明：DataGrid 官方主题（Generic.axaml）在 headless 下应用时会抛 InvalidCastException
    /// （DataGrid.Base.axaml 用 x:Double 动态资源设置 GridLength 属性），详见 Theme_Generic_Axaml_* 测试。
    /// </summary>
    private static readonly FuncControlTemplate<DataGrid> Template = CreateTemplate();

    private static FuncControlTemplate<DataGrid> CreateTemplate()
    {
        return new FuncControlTemplate<DataGrid>((_, scope) =>
        {
            var root = new Grid { RowDefinitions = RowDefinitions.Parse("Auto,*") };
            var headerGrid = new Grid { Name = "HeaderGrid" };
            Grid.SetRow(headerGrid, 0);
            var mainGrid = new Grid { Name = "MainGrid", MinHeight = 20 };
            var scrollViewer = new ScrollViewer { Name = "PART_ScrollViewer", Content = mainGrid };
            Grid.SetRow(scrollViewer, 1);
            root.Children.Add(headerGrid);
            root.Children.Add(scrollViewer);
            scope.Register("HeaderGrid", headerGrid);
            scope.Register("MainGrid", mainGrid);
            scope.Register("PART_ScrollViewer", scrollViewer);
            return root;
        });
    }

    /// <summary>挂载 DataGrid 到 headless Window，触发 OnApplyTemplate（EnsureSelectionColumn 生效）。</summary>
    private static void Mount(DataGrid dg)
    {
        dg.Template = Template;
        var window = new Window { Content = dg };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
        }
        catch (Exception ex)
        {
            try { window.Close(); } catch { /* 忽略 */ }
            Assert.Fail($"window.Show() 失败: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
        }
    }

    [AvaloniaFact]
    public void Template_Is_Applied_After_Mount()
    {
        var dg = new DataGrid();
        Mount(dg);
        Assert.NotNull(dg.Template);
    }

    [AvaloniaFact]
    public void IsMultiple_True_Inserts_SelectionColumn_At_First_Position()
    {
        var dg = new DataGrid { IsMultiple = true };
        Mount(dg);

        Assert.NotNull(dg.Template);
        Assert.NotEmpty(dg.Columns!);
        Assert.IsType<SelectionColumn>(dg.Columns![0]);

        var sel = (SelectionColumn)dg.Columns![0];
        Assert.Equal(string.Empty, sel.Header);
        Assert.Equal(dg.SelectionColumnWidth, sel.Width);
        Assert.Equal(HorizontalAlignment.Center, sel.HorizontalAlignment);
        Assert.Equal("IsSelected", sel.BindingPath);
        Assert.False(sel.CanUserReorder);
    }

    [AvaloniaFact]
    public void IsMultiple_False_Does_Not_Insert_SelectionColumn()
    {
        var dg = new DataGrid { IsMultiple = false };
        dg.Columns!.Add(new Column { Header = "名称", Binding = "Name" });
        Mount(dg);

        Assert.Empty(dg.Columns.OfType<SelectionColumn>());
        Assert.Single(dg.Columns);
    }

    [AvaloniaFact]
    public void Existing_SelectionColumn_Is_Not_Duplicated()
    {
        var dg = new DataGrid { IsMultiple = true };
        dg.Columns!.Add(new SelectionColumn());
        dg.Columns.Add(new Column { Header = "名称", Binding = "Name" });
        Mount(dg);

        Assert.Single(dg.Columns.OfType<SelectionColumn>());
        Assert.Equal(2, dg.Columns.Count);
    }

    [AvaloniaFact]
    public void SelectionColumn_Not_At_Index0_Is_Not_Relocated()
    {
        // 以代码为准：只要 Columns 中存在 SelectionColumn 就不再插入（DataGrid.cs: EnsureSelectionColumn）
        var dg = new DataGrid { IsMultiple = true };
        dg.Columns!.Add(new Column { Header = "名称", Binding = "Name" });
        dg.Columns.Add(new SelectionColumn());
        Mount(dg);

        Assert.Single(dg.Columns.OfType<SelectionColumn>());
        Assert.Equal(2, dg.Columns.Count);
        Assert.IsType<Column>(dg.Columns[0]);
        Assert.IsType<SelectionColumn>(dg.Columns[1]);
    }

    [AvaloniaFact]
    public void Inserted_SelectionColumn_Width_Reflects_SelectionColumnWidth_Property()
    {
        var dg = new DataGrid { IsMultiple = true, SelectionColumnWidth = new GridLength(48, GridUnitType.Pixel) };
        Mount(dg);

        var sel = Assert.IsType<SelectionColumn>(dg.Columns![0]);
        Assert.Equal(new GridLength(48, GridUnitType.Pixel), sel.Width);
    }

    // ---------- 组件主题挂载回归（曾为失败态用例，G1.2② 实测转正） ----------

    /// <summary>
    /// 回归锚：DataGrid 官方主题（avares://Av.DataGrid/Themes/Generic.axaml）应可无异常应用。
    /// 历史缺陷：DataGrid.Base.axaml 曾用 x:Double 动态资源（Av.Double.DataGrid.HeaderRowHeight/
    /// BodyRowHeight）设置 GridLength 类型属性 → 应用主题即 InvalidCastException（记录于组件测试问题发现报告 #3）。
    /// 主题系统改造后 Base.axaml 已改用 GridLength 兼容字面量（Value="40"/"36"），缺陷不再复现
    /// （2026-09-05 G1.2② 实测：AvSelectTable 骨架在真实主题 + DataGrid 挂载下 14/14 全绿）。
    /// </summary>
    [AvaloniaFact]
    public void Theme_Generic_Axaml_Can_Be_Applied_Without_Exception()
    {
        var styles = (IStyle)AvaloniaXamlLoader.Load(new Uri("avares://Av.DataGrid/Themes/Generic.axaml"));
        var dg = new DataGrid();
        var window = new Window { Content = dg };
        window.Styles.Add(styles);
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
        }
        catch (Exception ex)
        {
            try { window.Close(); } catch { /* 忽略 */ }
            Assert.Fail($"主题挂载回归：DataGrid.Generic.axaml 应用时抛出 {ex.GetType().Name}: {ex.Message}。" +
                        "（历史根因为 Base.axaml 用 double 直赋 GridLength 类型属性，见上注释）");
        }
        Assert.NotNull(dg.Template);
    }
}
