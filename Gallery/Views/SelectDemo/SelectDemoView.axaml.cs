using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Av.Select;
using System.Threading.Tasks;
using Avalonia.Controls.Templates;

namespace AvGallery.Views.SelectDemo;

public partial class SelectDemoView : UserControl
{
    public SelectDemoView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        // 控件现在有了合理的默认样式，不再需要手动应用样式
        // 如果需要自定义样式，可以直接在XAML中设置或者选择性地调用辅助方法
        ApplyStylesToDropDowns();
    }

    private void ApplyStylesToDropDowns()
    {
        // 现在这些样式应用是可选的，用于演示不同的样式效果
        // 控件本身已经有合理的默认样式，无需这些调用也能正常工作

        // 默认样式 - 使用默认样式（可选）
        if (this.FindControl<Select>("DefaultStyleDropDown") is { } defaultDropDown)
        {
            // 这里可以选择不调用，让控件使用Generic.axaml中的默认样式
            // SelectHelper.ApplyDefaultItemStyle(defaultDropDown);
        }

        // 通过Value默认选中测试 - 也使用默认样式（可选）
        if (this.FindControl<Select>("DefaultStyleDropDown2") is { } defaultDropDown2)
        {
            // 同样可以选择不调用，让控件使用默认样式
            // SelectHelper.ApplyDefaultItemStyle(defaultDropDown2);
        }

        // 紧凑样式 - 使用辅助类演示自定义样式
        if (this.FindControl<Select>("CompactStyleDropDown") is { } compactDropDown)
        {
            SelectHelper.ApplyCompactItemStyle(compactDropDown);
        }

        // 宽松样式 - 使用辅助类演示自定义样式
        if (this.FindControl<Select>("SpacedStyleDropDown") is { } spacedDropDown)
        {
            SelectHelper.ApplySpacedItemStyle(spacedDropDown);
        }

        // 自定义颜色样式，样式已经在XAML中直接定义，不需要代码设置
    }

    #region 性能测试事件处理

    private void OnLoadSmallData(object? sender, RoutedEventArgs e)
    {
        LoadTestData(100);
    }

    private void OnLoadMediumData(object? sender, RoutedEventArgs e)
    {
        LoadTestData(1000);
    }

    private void OnLoadLargeData(object? sender, RoutedEventArgs e)
    {
        LoadTestData(10000);
    }

    private void OnLoadHugeData(object? sender, RoutedEventArgs e)
    {
        LoadTestData(50000);
    }

    private void LoadTestData(int count)
    {
        if (DataContext is SelectDemoViewModel viewModel)
        {
            // 显示加载状态
            if (this.FindControl<TextBlock>("DataCountText") is { } dataCountText)
            {
                dataCountText.Text = $"正在加载 {count:N0} 项数据...";
            }

            // 异步加载数据以避免UI阻塞
            _ = Task.Run(() =>
            {
                var testData = SelectHelper.CreateLargeDataSet(count);

                // 回到UI线程更新数据
                Dispatcher.UIThread.Post(() =>
                {
                    viewModel.Items = testData;

                    if (this.FindControl<TextBlock>("DataCountText") is { } dataCountTextFinal)
                    {
                        dataCountTextFinal.Text = $"当前数据量：{count:N0} 项";
                    }

                    // 重置选择
                    if (this.FindControl<Select>("PerformanceTestSingle") is { } singleSelect)
                    {
                        singleSelect.SelectedItem = null;
                    }

                    if (this.FindControl<Select>("PerformanceTestMulti") is { } multiSelect)
                    {
                        multiSelect.SelectedItems?.Clear();
                    }
                });
            });
        }
    }

    #endregion

    #region 自定义模板事件处理

    private void OnUseDefaultTemplate(object? sender, RoutedEventArgs e)
    {
        if (this.FindControl<Select>("DynamicTemplateSelect") is { } select)
        {
            select.ItemTemplate = null; // 使用默认模板
            if (DataContext is SelectDemoViewModel vm)
            {
                vm.CurrentTemplateType = "默认";
            }
        }
    }

    private void OnUseSimpleTemplate(object? sender, RoutedEventArgs e)
    {
        if (this.TryFindResource("SimpleItemTemplate", out var template) && 
            this.FindControl<Select>("DynamicTemplateSelect") is { } select)
        {
            select.ItemTemplate = template as IDataTemplate;
            if (DataContext is SelectDemoViewModel vm)
            {
                vm.CurrentTemplateType = "简洁";
            }
        }
    }

    private void OnUseIconTemplate(object? sender, RoutedEventArgs e)
    {
        if (this.TryFindResource("IconItemTemplate", out var template) && 
            this.FindControl<Select>("DynamicTemplateSelect") is { } select)
        {
            select.ItemTemplate = template as IDataTemplate;
            if (DataContext is SelectDemoViewModel vm)
            {
                vm.CurrentTemplateType = "图标";
            }
        }
    }

    private void OnUseCardTemplate(object? sender, RoutedEventArgs e)
    {
        if (this.TryFindResource("CardItemTemplate", out var template) && 
            this.FindControl<Select>("DynamicTemplateSelect") is { } select)
        {
            select.ItemTemplate = template as IDataTemplate;
            if (DataContext is SelectDemoViewModel vm)
            {
                vm.CurrentTemplateType = "卡片";
            }
        }
    }

    #endregion
}