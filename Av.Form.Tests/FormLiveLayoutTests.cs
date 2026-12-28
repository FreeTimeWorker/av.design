using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.FormItem.Controls;
using Av.FormItem.Enums;
using Xunit;

namespace Av.Form.Tests;

/// <summary>
/// Form 运行期布局行为测试：
/// ① Columns 固定列语义（ResponsiveColumns 仅显式提供时接管，二者互斥）；
/// ② Form → FormItem 继承属性运行期实时变更（此前一次继承写入后 Form 再改即失效，需切页重建才生效）。
/// <para>挂载方式参考 Av.Alert.Tests：把组件主题载入 Application.Current.Styles 后 Window.Show + RunJobs。</para>
/// </summary>
[Collection("Avalonia")]
public class FormLiveLayoutTests
{
    private static void EnsureThemes()
    {
        var app = Application.Current!;
        app.Styles.Add((Avalonia.Styling.Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.Form/Themes/Generic.axaml")));
        app.Styles.Add((Avalonia.Styling.Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.FormItem/Themes/Generic.axaml")));
    }

    private static Av.FormItem.Controls.FormItem NewItem(string label) => new()
    {
        Label = label,
        Content = new global::Avalonia.Controls.TextBox { Width = 120 },
    };

    private static Window Show(Av.Form.Controls.Form form, double width = 1500, double height = 800)
    {
        var window = new Window { Width = width, Height = height, Content = form };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static Grid ItemsContainer(Av.Form.Controls.Form form)
        => form.GetVisualDescendants().OfType<Grid>().First(g => g.Name == "PART_ItemsContainer");

    #region Columns 固定列语义

    [AvaloniaFact]
    public void Fixed_Columns_Drive_Layout_At_Wide_Width()
    {
        EnsureThemes();
        var items = new[] { NewItem("A"), NewItem("B"), NewItem("C"), NewItem("D"), NewItem("E") };
        var form = new Av.Form.Controls.Form { Columns = 3 };
        foreach (var item in items) form.Items.Add(item);

        Show(form, width: 1500);
        Assert.True(form.Bounds.Width > 0);

        // 固定列模式：列数 = Columns（不随 1500px 宽度的断点变化）
        Assert.Equal(3, form.CurrentColumns);
        var container = ItemsContainer(form);
        Assert.Equal(3, container.ColumnDefinitions.Count);

        // 5 项按 3 列栅格：A(0,0) B(0,1) C(0,2) D(1,0) E(1,1)
        Assert.Equal(0, Grid.GetRow(items[2]));
        Assert.Equal(2, Grid.GetColumn(items[2]));
        Assert.Equal(1, Grid.GetRow(items[3]));
        Assert.Equal(0, Grid.GetColumn(items[3]));
    }

    [AvaloniaFact]
    public void Changing_Columns_After_Show_Rearranges_Live()
    {
        EnsureThemes();
        var items = new[] { NewItem("A"), NewItem("B"), NewItem("C"), NewItem("D") };
        var form = new Av.Form.Controls.Form { Columns = 3 };
        foreach (var item in items) form.Items.Add(item);

        Show(form, width: 1500);
        Assert.Equal(3, form.CurrentColumns);

        // 运行期 3 → 4：立即重排
        form.Columns = 4;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(4, form.CurrentColumns);
        Assert.Equal(4, ItemsContainer(form).ColumnDefinitions.Count);
        Assert.Equal(0, Grid.GetRow(items[3]));
        Assert.Equal(3, Grid.GetColumn(items[3]));

        // 运行期 4 → 2：再次重排
        form.Columns = 2;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(2, form.CurrentColumns);
        Assert.Equal(2, ItemsContainer(form).ColumnDefinitions.Count);
        Assert.Equal(1, Grid.GetRow(items[3]));
        Assert.Equal(1, Grid.GetColumn(items[3]));
    }

    [AvaloniaFact]
    public void Responsive_Layout_Applies_On_First_Bounds_And_Reveals_Immediately()
    {
        EnsureThemes();
        var items = new[] { NewItem("A"), NewItem("B"), NewItem("C"), NewItem("D") };
        var form = new Av.Form.Controls.Form { Columns = 1, ResponsiveColumns = "XL=4" };
        foreach (var item in items) form.Items.Add(item);

        Show(form, width: 1500);

        // 首次拿到有效宽度时同步按 XL=4 布局，不依赖固定时长隐藏/防抖
        Assert.Equal(4, form.CurrentColumns);
        var container = ItemsContainer(form);
        Assert.Equal(4, container.ColumnDefinitions.Count);
        Assert.Equal(4, container.Children.Count);
        Assert.True(container.IsVisible);
        Assert.Equal(1, container.Opacity);
        Assert.Equal(3, Grid.GetColumn(items[3]));
    }

    [AvaloniaFact]
    public void Changing_Columns_Reuses_Container_Children()
    {
        EnsureThemes();
        var items = new[] { NewItem("A"), NewItem("B"), NewItem("C"), NewItem("D") };
        var form = new Av.Form.Controls.Form { Columns = 2 };
        foreach (var item in items) form.Items.Add(item);

        Show(form, width: 1200);
        var container = ItemsContainer(form);
        var childrenBefore = container.Children.ToArray();

        form.Columns = 4;
        Dispatcher.UIThread.RunJobs();

        // 重排只更新位置，不 Remove/Add 子控件，避免整表闪烁
        Assert.Equal(childrenBefore, container.Children.ToArray());
    }

    [AvaloniaFact]
    public void Explicit_ResponsiveColumns_Wins_Then_Falls_Back_To_Fixed_Columns_When_Cleared()
    {
        EnsureThemes();
        var form = new Av.Form.Controls.Form { Columns = 2, ResponsiveColumns = "XL=6" };
        form.Items.Add(NewItem("A"));
        form.Items.Add(NewItem("B"));

        Show(form, width: 1500);
        Assert.True(form.Bounds.Width > 0);

        // 显式 ResponsiveColumns → 响应式接管（XL 断点 6 列），Columns 被忽略
        form.ResponsiveColumns = "XL=6";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(6, form.CurrentColumns);
        Assert.Equal(6, ItemsContainer(form).ColumnDefinitions.Count);

        // 同一断点下改配置 → 按新配置重排
        form.ResponsiveColumns = "XL=3";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(3, form.CurrentColumns);

        // 清空 ResponsiveColumns → 退回 Columns 固定列
        form.ResponsiveColumns = string.Empty;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(2, form.CurrentColumns);
        Assert.Equal(2, ItemsContainer(form).ColumnDefinitions.Count);
    }

    #endregion

    #region Form → FormItem 实时继承

    [AvaloniaFact]
    public void Inherited_Properties_Update_Live_After_Show()
    {
        EnsureThemes();
        var items = new[] { NewItem("A"), NewItem("B") };
        var form = new Av.Form.Controls.Form { Columns = 1 };
        foreach (var item in items) form.Items.Add(item);

        Show(form, width: 900, height: 700);

        // 首次推送
        form.LabelWidth = new GridLength(200);
        Dispatcher.UIThread.RunJobs();
        Assert.All(items, i => Assert.Equal(new GridLength(200), i.LabelWidth));

        // 再次变更仍能实时覆盖（此前 IsSet 粘性导致第二次起全部失效）
        form.LabelWidth = new GridLength(120);
        Dispatcher.UIThread.RunJobs();
        Assert.All(items, i => Assert.Equal(new GridLength(120), i.LabelWidth));

        // 布局模式 / 校验时机 / 对齐方式同理
        form.LayoutMode = FormItemLayoutMode.Vertical;
        Dispatcher.UIThread.RunJobs();
        Assert.All(items, i => Assert.Equal(FormItemLayoutMode.Vertical, i.LayoutMode));

        form.ValidationTiming = ValidationTiming.OnBlur;
        form.LabelHorizontalAlignment = HorizontalAlignment.Right;
        form.LabelVerticalAlignment = VerticalAlignment.Top;
        form.ContentHorizontalAlignment = HorizontalAlignment.Center;
        form.ContentVerticalAlignment = VerticalAlignment.Bottom;
        Dispatcher.UIThread.RunJobs();
        Assert.All(items, i =>
        {
            Assert.Equal(ValidationTiming.OnBlur, i.ValidationTiming);
            Assert.Equal(HorizontalAlignment.Right, i.LabelHorizontalAlignment);
            Assert.Equal(VerticalAlignment.Top, i.LabelVerticalAlignment);
            Assert.Equal(HorizontalAlignment.Center, i.ContentHorizontalAlignment);
            Assert.Equal(VerticalAlignment.Bottom, i.ContentVerticalAlignment);
        });
    }

    [AvaloniaFact]
    public void User_Explicit_Value_Is_Not_Overridden_By_Form()
    {
        EnsureThemes();
        var userSet = NewItem("用户显式宽度");
        userSet.LabelWidth = new GridLength(300);
        var inherited = NewItem("继承宽度");
        var form = new Av.Form.Controls.Form { Columns = 1, LabelWidth = new GridLength(200) };
        form.Items.Add(userSet);
        form.Items.Add(inherited);

        Show(form, width: 900, height: 700);

        // 显式本地值应先于 Form 继承生效（FormItem 显式 LabelWidth 优先）
        Assert.Equal(new GridLength(200), form.LabelWidth);
        Assert.Equal(new GridLength(300), userSet.LabelWidth);
        Assert.Equal(new GridLength(200), inherited.LabelWidth);

        // Form 再改，显式值仍不被覆盖
        form.LabelWidth = new GridLength(100);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(new GridLength(300), userSet.LabelWidth);
        Assert.Equal(new GridLength(100), inherited.LabelWidth);
    }

    #endregion

    #region LabelWidth 绑定（demo VM 以 GridLength 表达标签宽度）

    private sealed class LabelWidthModel
    {
        public GridLength LabelWidth { get; set; } = new(150);
    }

    [AvaloniaFact]
    public void LabelWidth_Binding_From_GridLength_Model_Applies()
    {
        EnsureThemes();
        var form = new Av.Form.Controls.Form { Columns = 1 };
        var model = new LabelWidthModel();
        form.DataContext = model;
        form.Bind(Av.Form.Controls.Form.LabelWidthProperty,
            new Binding(nameof(LabelWidthModel.LabelWidth)) { Mode = BindingMode.OneWay });

        Show(form, width: 900, height: 500);

        // demo 的 LabelWidth 全局控制以 GridLength 绑定到 Form.LabelWidth(GridLength)
        // （实测 double→GridLength 无运行期转换，VM 必须用 GridLength 表达）
        Assert.Equal(new GridLength(150), form.LabelWidth);
    }

    #endregion
}
